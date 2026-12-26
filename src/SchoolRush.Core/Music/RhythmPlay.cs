namespace SchoolRush.Core;

/// <summary>How a practice piece went, for the card that shows it.</summary>
public sealed record TakeResult(SongId Song, float Accuracy, int Perfects, int Goods, int Misses, int BestStreak, bool IsBest, bool Counted, float MasteryBefore);

/// <summary>
/// Plays whatever this player has in their hands. It lives outside <see cref="GameState"/> and on the player's own
/// machine, because a round trip to the host would spoil the timing. What happens in the room is the host's to say, so
/// this only sends requests.
/// </summary>
public sealed class RhythmPlay
{
    private static readonly float[] ReportsAt = [0.25f, 0.5f, 0.75f];

    private readonly List<NoteSound> _sounds = [];
    private readonly List<MusicRequest> _requests = [];
    private (int PlayerId, int Take, SongId Song)? _heardTake;
    private int _take = -1;
    private int _reports;
    private RecitalPhase? _phase;

    /// <summary>The song this player is playing, or null.</summary>
    public RhythmSession? Session { get; private set; }

    /// <summary>The song a co-op partner is playing in the same room, which goes by itself.</summary>
    public RhythmSession? Heard { get; private set; }

    /// <summary>The last practice piece, until the player has seen it.</summary>
    public TakeResult? Result { get; private set; }

    public IReadOnlyList<NoteSound> Sounds => _sounds;

    /// <summary>What to ask of the host this frame.</summary>
    public IReadOnlyList<MusicRequest> Requests => _requests;

    public void DismissResult() => Result = null;

    public void Reset() => (Session, Heard, Result, _take, _heardTake, _phase) = (null, null, null, -1, null, null);

    /// <summary>Call once for each step of the world, after it. Presses are lanes, and any lane does in Cozy Easy.</summary>
    public void Update(GameState? state, float dt, IReadOnlyCollection<int> presses)
    {
        _sounds.Clear();
        _requests.Clear();
        if (state == null)
        {
            Reset();
            return;
        }
        PlayMine(state, dt, presses);
        HearPartner(state, dt);
        Clap(state);
    }

    private void PlayMine(GameState state, float dt, IReadOnlyCollection<int> presses)
    {
        var mine = state.LocalPlayer.Performance;
        if (mine is not { InPlace: true, Playing: true })
        {
            Session = null;
            return;
        }
        if (_take != mine.Take)
        {
            Session = new RhythmSession(mine.Song, mine.Instrument, state.Music.EasyMode, state.Music.Recital?.SongIndex ?? 0, mine.ForRecital, mine.ForRecital ? state.Music.Recital?.Forgiveness ?? 0f : 0f);
            (_take, _reports, Result) = (mine.Take, 0, null);
        }
        if (Session is not { Finished: false } session) return;
        session.Step(dt);
        _sounds.AddRange(session.Sounds);
        var before = session.Sounds.Count;
        foreach (var lane in presses) session.Press(lane);
        _sounds.AddRange(session.Sounds.Skip(before));

        if (session.ForRecital && _reports < ReportsAt.Length && session.Progress >= ReportsAt[_reports])
        {
            _reports++;
            _requests.Add(Ask(MusicAction.Report, session));
        }
        if (!session.Finished) return;
        if (!session.ForRecital)
        {
            var progress = MusicSystem.ProgressOf(state, session.Chart.Song);
            Result = new TakeResult(session.Chart.Song, session.Accuracy, session.Perfects, session.Goods, session.Misses, session.BestStreak,
                session.Accuracy > progress.BestAccuracy, !state.Music.PracticedToday, progress.Mastery);
        }
        _requests.Add(Ask(session.ForRecital ? MusicAction.FinishRecital : MusicAction.FinishPractice, session));
    }

    private static MusicRequest Ask(MusicAction action, RhythmSession session) => new()
    {
        Action = action, Song = session.Chart.Song, Instrument = session.Instrument, Accuracy = session.Accuracy, Streak = session.BestStreak
    };

    private void HearPartner(GameState state, float dt)
    {
        var partner = state.Players.FirstOrDefault(p => p.PlayerId != state.LocalPlayerId && p.Zone == state.LocalPlayer.Zone && p.Performance is { InPlace: true, Playing: true });
        if (partner?.Performance is not { } theirs)
        {
            (Heard, _heardTake) = (null, null);
            return;
        }
        if (_heardTake != (partner.PlayerId, theirs.Take, theirs.Song))
        {
            // One button, so the bot only has to be on time.
            Heard = new RhythmSession(theirs.Song, theirs.Instrument, easy: true);
            _heardTake = (partner.PlayerId, theirs.Take, theirs.Song);
            // Someone who walks in halfway hears it from there.
            while (Heard.Seconds < theirs.Seconds - 0.5f) StepHeard(Heard, 0.05f);
        }
        StepHeard(Heard!, dt);
        _sounds.AddRange(Heard!.Sounds);
    }

    private static void StepHeard(RhythmSession session, float dt)
    {
        session.Step(dt);
        if (RhythmBot.LaneToPress(session, 1f) is >= 0 and var lane) session.Press(lane);
    }

    /// <summary>The room claps on the way into the applause, and louder for a better show.</summary>
    private void Clap(GameState state)
    {
        var recital = state.LocalPlayer.Zone == ZoneId.MusicRoom ? state.Music.Recital : null;
        if (recital?.Phase == RecitalPhase.Applause && _phase == RecitalPhase.Playing)
            _sounds.Add(recital.Accuracy >= 0.85f ? new NoteSound(InstrumentVoice.WildApplause, 0, 0.9f) : new NoteSound(InstrumentVoice.PoliteApplause, 0, 0.8f));
        _phase = recital?.Phase;
    }
}
