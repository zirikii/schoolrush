namespace SchoolRush.Core;

/// <summary>
/// Plays one voice line at a time. A story line cuts off whatever is playing; a bark is only used to fill
/// silence and is dropped otherwise.
/// </summary>
public sealed class VoiceChannel(Func<VoiceLine, float> secondsOf)
{
    /// <summary>Fade on a line that is cut off, so it does not click. The next line waits for it.</summary>
    public const float CutSeconds = 0.08f;

    private readonly Dictionary<VoiceLine, float> _cooldowns = [];
    private VoiceLine? _next;
    private float _remaining;

    public VoiceLine? Current { get; private set; }

    /// <summary>Counts lines started, so a player can tell a repeat of the same line from one still running.</summary>
    public int StartCount { get; private set; }

    public float Gain { get; private set; }

    public static bool IsBark(VoiceLine line) => line switch
    {
        VoiceLine.SamCombat or VoiceLine.SamClue or VoiceLine.SamCover => true,
        VoiceLine.SamIntro or VoiceLine.LouBriefing or VoiceLine.LouCase or VoiceLine.RoccoTaunt or VoiceLine.RoccoDefeat or
            VoiceLine.ViperTaunt or VoiceLine.ViperDefeat or VoiceLine.MercerPopQuiz or VoiceLine.MercerBackToClass => false,
        _ => throw new ArgumentOutOfRangeException(nameof(line), line, null)
    };

    /// <summary>Seconds after a line starts before it may be heard again.</summary>
    public static float CooldownSeconds(VoiceLine line) => line switch
    {
        VoiceLine.SamCombat => 18f,
        VoiceLine.SamClue => 25f,
        VoiceLine.SamCover => 45f,
        VoiceLine.RoccoTaunt or VoiceLine.ViperTaunt => 20f,
        VoiceLine.MercerPopQuiz or VoiceLine.MercerBackToClass => 30f,
        VoiceLine.SamIntro or VoiceLine.LouBriefing or VoiceLine.LouCase or VoiceLine.RoccoDefeat or VoiceLine.ViperDefeat => 10f,
        _ => throw new ArgumentOutOfRangeException(nameof(line), line, null)
    };

    /// <summary>Returns false when the line is dropped: still cooling down, no recording, or a bark while someone is speaking.</summary>
    public bool Request(VoiceLine line)
    {
        if (_cooldowns.ContainsKey(line) || secondsOf(line) <= 0f) return false;
        if (Current == null)
        {
            Start(line);
            return true;
        }
        if (IsBark(line)) return false;
        if (_next == null) _remaining = Math.Min(_remaining, CutSeconds);
        _next = line;
        return true;
    }

    public void Update(float dt)
    {
        foreach (var line in _cooldowns.Keys.ToList())
        {
            _cooldowns[line] -= dt;
            if (_cooldowns[line] <= 0f) _cooldowns.Remove(line);
        }

        if (Current == null) return;
        _remaining -= dt;
        if (_remaining > 0f)
        {
            if (_next != null) Gain = _remaining / CutSeconds;
            return;
        }

        if (_next is { } next) Start(next);
        else Silence();
    }

    public void Reset()
    {
        _cooldowns.Clear();
        Silence();
    }

    private void Start(VoiceLine line)
    {
        _next = null;
        Current = line;
        Gain = 1f;
        StartCount++;
        _remaining = secondsOf(line);
        _cooldowns[line] = CooldownSeconds(line);
    }

    private void Silence()
    {
        _next = null;
        Current = null;
        Gain = 0f;
        _remaining = 0f;
    }
}

/// <summary>
/// Decides who should speak by comparing the campaign with how it looked a moment ago. It reads state
/// rather than sound events because a LAN guest only receives snapshots, and it hears the same story.
/// </summary>
public sealed class VoiceDirector
{
    /// <summary>Lets the opening bell ring first.</summary>
    public const float IntroDelaySeconds = 1.4f;

    /// <summary>Suspicion lost at once that counts as a close call. Ordinary decay is a tiny fraction of this.</summary>
    private const float ReliefDrop = 5f;

    private sealed record Glimpse(
        int Day,
        float Suspicion,
        bool HighAlert,
        int SlipsPast,
        int SamClues,
        bool Briefed,
        CombatEncounterId? Fight,
        float FightSeconds,
        float SamAttackTimer,
        ExamSession? Exam,
        bool ExamCompleted);

    private GameState? _state;
    private Glimpse? _last;
    private float _introDelay;
    private bool _louHasMore;

    public void Begin(GameState state, bool newCampaign)
    {
        _state = state;
        _last = Look(state);
        _introDelay = newCampaign ? IntroDelaySeconds : 0f;
        _louHasMore = false;
    }

    /// <summary>Lines to request this frame, most important first.</summary>
    public List<VoiceLine> Observe(GameState? state, float dt)
    {
        var lines = new List<VoiceLine>();
        if (state == null)
        {
            _state = null;
            _last = null;
            return lines;
        }
        if (_last is not { } last || !ReferenceEquals(state, _state))
        {
            Begin(state, newCampaign: false);
            return lines;
        }

        var now = Look(state);
        _last = now;

        AddFightLines(state, last, now, lines);
        AddLouLines(state, last, now, lines);

        if (now.Exam != null && !ReferenceEquals(now.Exam, last.Exam)) lines.Add(VoiceLine.MercerPopQuiz);
        else if (now.ExamCompleted && !last.ExamCompleted) lines.Add(VoiceLine.MercerBackToClass);

        AddSamBarks(state, last, now, lines);

        if (_introDelay <= 0f) return lines;
        // The introduction gives way to anything that happens before he gets to it.
        _introDelay = lines.Count > 0 ? 0f : _introDelay - dt;
        if (lines.Count == 0 && _introDelay <= 0f) lines.Add(VoiceLine.SamIntro);
        return lines;
    }

    private static void AddFightLines(GameState state, Glimpse last, Glimpse now, List<VoiceLine> lines)
    {
        var started = now.Fight != null && (now.Fight != last.Fight || now.FightSeconds < last.FightSeconds);
        if (started)
        {
            lines.Add(now.Fight switch
            {
                CombatEncounterId.EarlyBullyAmbush or CombatEncounterId.RooftopShowdown => VoiceLine.RoccoTaunt,
                CombatEncounterId.GangHangoutRaid or CombatEncounterId.SchoolFairFinale => VoiceLine.ViperTaunt,
                _ => throw new ArgumentOutOfRangeException(nameof(now), now.Fight, null)
            });
        }

        if (!Won(state, last, now)) return;
        switch (last.Fight)
        {
            case CombatEncounterId.RooftopShowdown:
                lines.Add(VoiceLine.RoccoDefeat);
                break;
            case CombatEncounterId.SchoolFairFinale:
                lines.Add(VoiceLine.ViperDefeat);
                break;
            case CombatEncounterId.EarlyBullyAmbush:
            case CombatEncounterId.GangHangoutRaid:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(last), last.Fight, null);
        }
    }

    /// <summary>The briefing has one recording per dialogue page, heard by whichever player is talking to him.</summary>
    private void AddLouLines(GameState state, Glimpse last, Glimpse now, List<VoiceLine> lines)
    {
        var page = LouPage(state);
        if (now.Briefed && !last.Briefed && page != null)
        {
            lines.Add(VoiceLine.LouBriefing);
            _louHasMore = true;
        }
        if (page == null) _louHasMore = false;
        if (!_louHasMore || page < 1) return;
        lines.Add(VoiceLine.LouCase);
        _louHasMore = false;
    }

    private static int? LouPage(GameState state)
    {
        var dialogue = RpgSimulation.GetDialogue(state, state.LocalPlayerId);
        return dialogue != null && dialogue.Speaker == state.Npcs.FirstOrDefault(n => n.Id == NpcId.UncleLou)?.Name
            ? dialogue.PageIndex
            : null;
    }

    private static void AddSamBarks(GameState state, Glimpse last, Glimpse now, List<VoiceLine> lines)
    {
        // Sam is always player 0. A guest playing Jules hears him only when they are together.
        if (state.LocalPlayer.Zone != state.GetPlayer(0).Zone) return;

        if (now.Fight != null && now.SamAttackTimer > last.SamAttackTimer) lines.Add(VoiceLine.SamCombat);

        var change = now.Suspicion - last.Suspicion;
        var lostFight = last.Fight != null && now.Fight == null && !Won(state, last, now);
        var inTrouble = change >= ReliefDrop || lostFight;
        if (now.SamClues > last.SamClues && !inTrouble) lines.Add(VoiceLine.SamClue);

        // A new day also lowers suspicion, but nothing was dodged.
        if (now.Day != last.Day) return;
        if (change <= -ReliefDrop || (last.HighAlert && !now.HighAlert) || now.SlipsPast > last.SlipsPast) lines.Add(VoiceLine.SamCover);
    }

    private static bool Won(GameState state, Glimpse last, Glimpse now) =>
        last.Fight != null && now.Fight == null && state.Combat is { Active: false, LastOutcomeVictory: true };

    private static Glimpse Look(GameState state)
    {
        var fight = CombatSystem.IsInActiveCombat(state, state.LocalPlayerId) ? state.Combat : null;
        var sam = fight?.PlayerStates.GetValueOrDefault(0);
        var exam = SchoolLifeSystems.GetSession(state, state.LocalPlayerId)?.Exam;
        return new Glimpse(
            state.Clock.DayNumber,
            state.Suspicion,
            SuspicionSystem.IsHighAlert(state),
            state.CurfewPatrol.SlipsPastCount,
            state.CaseBoard.Clues.Count(c => c.DiscoveredByPlayerId == 0),
            CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.HandlerBriefing),
            fight?.EncounterId,
            fight?.ElapsedSeconds ?? 0f,
            sam is { ActiveAttack: AttackKind.Heavy or AttackKind.Light3 } ? sam.AttackTimer : 0f,
            exam,
            exam is { Completed: true });
    }
}
