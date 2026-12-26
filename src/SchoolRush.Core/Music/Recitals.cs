namespace SchoolRush.Core;

public enum RecitalPhase
{
    /// <summary>Everyone is on their way in.</summary>
    Gathering,
    /// <summary>The lights go down and Nadia says what is coming.</summary>
    Hush,
    Playing,
    Applause,
    /// <summary>The medal is out, until the player takes a bow.</summary>
    Medal
}

/// <summary>Something a friend says out loud while the show goes on.</summary>
public sealed class RecitalRemark
{
    public NpcId Who { get; set; }
    public string Text { get; set; } = "";
    public float SecondsLeft { get; set; }
}

/// <summary>A recital that is under way. It lives with the rest of the music, so a co-op partner sees all of it.</summary>
public sealed class RecitalState
{
    public int PerformerId { get; set; }
    /// <summary>One song, or two for a medley.</summary>
    public List<SongId> Songs { get; set; } = [];
    public InstrumentKind Instrument { get; set; }
    public int SongIndex { get; set; }
    public RecitalPhase Phase { get; set; }
    public float Seconds { get; set; }
    /// <summary>How well each song so far went, from 0 to 1.</summary>
    public List<float> Accuracies { get; set; } = [];
    /// <summary>Everyone who came, in the order they come in.</summary>
    public List<NpcId> Audience { get; set; } = [];
    /// <summary>Which of <see cref="MusicRoom.Seats"/> each of them has.</summary>
    public Dictionary<NpcId, int> Seats { get; set; } = [];
    /// <summary>The players' partners among them, who have the front row.</summary>
    public List<NpcId> Cheering { get; set; } = [];
    public float Forgiveness => RecitalCheering.Forgiveness(Cheering.Count);
    public List<RecitalRemark> Remarks { get; set; } = [];
    /// <summary>Goes up with every remark, so two that read the same still count as two.</summary>
    public int RemarksMade { get; set; }
    /// <summary>He was following the player, and will be again afterwards.</summary>
    public bool DannyWasFollowing { get; set; }
    public int BestStreak { get; set; }
    public RecitalMedal Medal { get; set; }
    public int Money { get; set; }
    public int Hearts { get; set; }
    public SongId Song => Songs[Math.Min(SongIndex, Songs.Count - 1)];
    public float Accuracy => Accuracies.Count == 0 ? 0f : Accuracies.Average();
}

/// <summary>
/// The End-of-Term Recital. It runs inside the ordinary world, so friends walk in through the real door, sit on the real
/// chairs and walk out again. It can be held again whenever the band has practised enough.
/// </summary>
public static class Recitals
{
    public const int OpensAtHour = 15;
    public const int LastStartHour = 21;
    public const int EveningHour = 17;
    public const float ApplauseSeconds = 5f;
    private const float HushSeconds = 4.6f;
    private const float BetweenSongsSeconds = 3.6f;
    private const float LongestBow = 20f;
    /// <summary>However late the last guest is, the show goes on.</summary>
    private const float LongestGathering = 34f;
    /// <summary>Past the end of the song by this much, the result is never going to come.</summary>
    private const float LostResultSeconds = 12f;
    private const float BetweenGuests = 1.15f;
    private const float StepForward = 0.55f;
    private const float StandUpSpeed = 2.4f;
    private const float RemarkSeconds = 4.4f;
    private const int MedleyBonus = 15;

    /// <summary>Who always comes, with the front row seat each likes.</summary>
    private static readonly (NpcId Who, int Seat)[] Regulars =
    [
        (NpcId.Rocco, 5), (NpcId.MsMercer, 4), (NpcId.UncleLou, 3), (NpcId.Tessa, 0), (NpcId.Danny, 1), (NpcId.Nadia, 2)
    ];

    /// <summary>What a medal is worth in dollars, and in friendship from everyone who came.</summary>
    public static (int Money, int Hearts) RewardFor(RecitalMedal medal, int songs)
    {
        var medley = songs > 1 ? MedleyBonus : 0;
        return medal switch
        {
            RecitalMedal.None => (0, 0),
            RecitalMedal.Bronze => (45 + medley, 15),
            RecitalMedal.Silver => (60 + medley, 18),
            RecitalMedal.Gold => (80 + medley, 22),
            RecitalMedal.StandingOvation => (95 + medley, 25),
            _ => throw new ArgumentOutOfRangeException(nameof(medal), medal, null)
        };
    }

    public static string Label(RecitalMedal medal) => medal switch
    {
        RecitalMedal.None => "No medal",
        RecitalMedal.Bronze => "Bronze",
        RecitalMedal.Silver => "Silver",
        RecitalMedal.Gold => "Gold",
        RecitalMedal.StandingOvation => "Standing Ovation",
        _ => throw new ArgumentOutOfRangeException(nameof(medal), medal, null)
    };

    /// <summary>Fridays and Saturdays, when the week is over and people want to hear something.</summary>
    public static bool IsRecitalNight(GameState state) =>
        state.Clock.DayOfWeek is DayOfWeekId.Fri or DayOfWeekId.Sat && state.Clock.IsBetween(EveningHour, LastStartHour);

    /// <summary>Whether Nadia and the microphone should catch the player's eye.</summary>
    public static bool IsCalling(GameState state) => IsRecitalNight(state) && WhyNot(state) == null;

    /// <summary>What is in the way of a recital right now, or null when the stage is free.</summary>
    public static string? WhyNot(GameState state)
    {
        if (state.Music.Recital != null) return "The recital is already on.";
        if (state.Combat is { Active: true }) return "Not in the middle of a fight.";
        if (StoryPlan.FairIsHoldingOut(state)) return "Everyone is still at the fair.";
        if (state.Music.Readiness < MusicSystem.ReadyForRecital) return $"The band needs {MusicSystem.ReadyForRecital:0} readiness. It has {state.Music.Readiness:0}.";
        if (state.Clock.Hour < OpensAtHour) return $"Everyone is busy until {OpensAtHour}:00.";
        return state.Clock.Hour >= LastStartHour ? "It's too late tonight. Try tomorrow." : null;
    }

    /// <summary>Where a friend sits while the recital is on, or null for everyone else.</summary>
    public static NpcPlacement? SeatFor(GameState state, NpcId id) =>
        state.Music.Recital is { } recital && recital.Seats.TryGetValue(id, out var seat) ? MusicRoom.Seats[seat] : null;

    /// <summary>Where the recital has someone: in their seat, or in the wings for Julian, who runs the room unless he has come to cheer.</summary>
    public static NpcPlacement? PlaceFor(GameState state, NpcId id) =>
        SeatFor(state, id) ?? (state.Music.Recital != null && id == NpcId.Julian ? MusicRoom.InTheWings : null);

    public static bool IsInAudience(GameState state, NpcId id) => SeatFor(state, id) != null;

    /// <summary>Whether it is dark over the seats and bright over the stage.</summary>
    public static bool LightsAreDown(GameState state) => state.Music.Recital is { Phase: not RecitalPhase.Gathering };

    internal static bool Begin(GameState state, PlayerState performer, SongId song, InstrumentKind instrument, bool medley)
    {
        if (WhyNot(state) != null) return false;
        var songs = new List<SongId> { song };
        if (medley && MusicSystem.SecondSong(state, song) is { } second) songs.Add(second);
        var recital = new RecitalState { PerformerId = performer.PlayerId, Songs = songs, Instrument = instrument };
        if (ActorBodies.IsFollowing(state, NpcId.Danny))
        {
            recital.DannyWasFollowing = true;
            RpgSimulation.LetDannyGo(state);
        }
        recital.Cheering = [.. RecitalCheering.WhoComes(state)];
        recital.Seats = RecitalCheering.SeatEveryone(recital.Cheering, Regulars.Where(r => IsComing(state, r.Who)));
        recital.Audience = [.. recital.Seats.OrderBy(s => s.Value / MusicRoom.SeatsInARow).ThenByDescending(s => FromTheAisle(s.Value)).Select(s => s.Key)];
        state.Music.Recital = recital;
        SchoolLifeSystems.OpenRhythm(state, performer.PlayerId);
        Performers.Begin(state, performer, song, instrument, forRecital: true);
        SendThemOff(state, recital.Audience.Union([NpcId.Julian]));
        if (recital.Audience.Contains(NpcId.Nadia)) Say(recital, NpcId.Nadia, "It's happening! It's HAPPENING! Everyone, find a chair! Not that one, Rocco, that one's got the wobble!", 5.2f);
        if (recital.Audience.Contains(NpcId.UncleLou)) Then(recital, NpcId.UncleLou, "I'm only here to check the floor wax. In the front row. With a program.", 4.6f);
        if (recital.Cheering.Count > 0)
        {
            // Somebody different says hello each time.
            var first = recital.Cheering[state.Music.Ribbons.Count % recital.Cheering.Count];
            Then(recital, first, RecitalCheering.HelloFrom(first)!, 4.8f);
        }
        return true;
    }

    /// <summary>The first to come in goes furthest, so nobody has to climb over anybody. The far side fills up before the near one.</summary>
    private static int FromTheAisle(int seat) => seat % MusicRoom.SeatsInARow is var place && place >= MusicRoom.SeatsInARow / 2 ? 10 + place : MusicRoom.SeatsInARow / 2 - place;

    private static bool IsComing(GameState state, NpcId who) => who switch
    {
        NpcId.Danny => !StoryPlan.DannyIsAway(state),
        NpcId.Tessa => !StoryPlan.TessaIsCross(state),
        _ => true
    };

    /// <summary>One after the other, so nobody walks in on top of anybody.</summary>
    private static void SendThemOff(GameState state, IEnumerable<NpcId> who)
    {
        var turn = 1;
        foreach (var npc in who.Select(id => state.Npcs.First(n => n.Id == id)))
        {
            NpcWalks.Leave(npc);
            npc.WalkSeconds = -BetweenGuests * turn++;
        }
    }

    public static void Step(GameState state, float dt, List<SimSoundEvent> events)
    {
        if (state.Music.Recital is not { } recital) return;
        var performer = state.Players.FirstOrDefault(p => p.PlayerId == recital.PerformerId);
        if (performer is not { IsConnected: true, Zone: ZoneId.MusicRoom, Performance: { } performance })
        {
            End(state);
            return;
        }

        StepRemarks(recital, dt);
        if (recital.Medal == RecitalMedal.StandingOvation) StandUp(state, recital, dt);
        recital.Seconds += dt;
        switch (recital.Phase)
        {
            case RecitalPhase.Gathering:
                if (performance.InPlace && recital.Remarks.Count == 0 && EveryoneIsReady(state, recital) || recital.Seconds > LongestGathering) Hush(state, recital);
                break;
            case RecitalPhase.Hush:
                if (recital.Seconds < HushSeconds) break;
                Enter(recital, RecitalPhase.Playing);
                Performers.Play(state, performer, recital.Song, MusicSystem.InstrumentFor(state, recital.Song, recital.Instrument));
                break;
            case RecitalPhase.Playing:
                if (performance.Seconds > SongCharts.For(recital.Song).Seconds + LostResultSeconds) FinishSong(state, 0f);
                break;
            case RecitalPhase.Applause when recital.SongIndex + 1 < recital.Songs.Count:
                if (recital.Seconds < BetweenSongsSeconds) break;
                recital.SongIndex++;
                Hush(state, recital);
                break;
            case RecitalPhase.Applause:
                if (recital.Seconds >= ApplauseSeconds) Award(state, recital, performer, events);
                break;
            case RecitalPhase.Medal:
                if (recital.Seconds >= LongestBow) End(state);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(state), recital.Phase, null);
        }
    }

    private static void Enter(RecitalState recital, RecitalPhase phase) => (recital.Phase, recital.Seconds) = (phase, 0f);

    private static IEnumerable<NpcState> Guests(GameState state, RecitalState recital) => state.Npcs.Where(n => recital.Audience.Contains(n.Id));

    private static bool EveryoneIsReady(GameState state, RecitalState recital) =>
        Guests(state, recital).All(n => n is { Zone: ZoneId.MusicRoom, Seated: true }) && Julian(state).WalkSeconds == 0f;

    private static NpcState Julian(GameState state) => state.Npcs.First(n => n.Id == NpcId.Julian);

    private static void Hush(GameState state, RecitalState recital)
    {
        foreach (var npc in Guests(state, recital).Where(n => !n.Seated)) NpcWalks.Settle(npc, SeatFor(state, npc.Id)!.Value);
        NpcWalks.Settle(Julian(state), PlaceFor(state, NpcId.Julian)!.Value);
        Enter(recital, RecitalPhase.Hush);
        var name = SceneCast.NameOf(state, state.GetPlayer(recital.PerformerId));
        var title = MusicSystem.Spec(recital.Song).Title;
        Say(recital, NpcId.Nadia, recital.SongIndex > 0
            ? $"And they're not DONE! One more, everybody. This is \"{title}\"."
            : $"Good evening, Willow Creek! Tonight, on our very own stage: {name}, with \"{title}\"!", HushSeconds);
    }

    /// <summary>Everyone sits down at once, behind a short fade, for a player who has seen people find chairs before.</summary>
    internal static bool Hurry(GameState state, int playerId)
    {
        if (state.Music.Recital is not { Phase: RecitalPhase.Gathering } recital || recital.PerformerId != playerId || state.GetPlayer(playerId).Performance is not { } performance) return false;
        performance.WalkingFor = float.MaxValue;
        recital.Remarks.Clear();
        state.ZoneTransitionCounter++;
        Hush(state, recital);
        return true;
    }

    /// <summary>How the song is going, a few times on the way through, so the room can answer.</summary>
    internal static bool Report(GameState state, int playerId, float accuracy, int streak)
    {
        if (state.Music.Recital is not { Phase: RecitalPhase.Playing } recital || recital.PerformerId != playerId) return false;
        recital.BestStreak = Math.Max(recital.BestStreak, streak);
        var coming = Reactions.Where(r => recital.Audience.Contains(r.Who)).ToList();
        if (coming.Count == 0) return true;
        var mood = accuracy >= 0.85f ? 0 : accuracy >= 0.55f ? 1 : 2;
        // A different friend each time, and not the same ones as at the last recital.
        var (who, lines) = coming[(state.Music.Ribbons.Count * 2 + recital.RemarksMade) % coming.Count];
        Say(recital, who, lines[mood], RemarkSeconds);
        return true;
    }

    /// <summary>What each friend says when it goes well, when it goes all right, and when it needs a friend.</summary>
    private static readonly (NpcId Who, string[] Lines)[] Reactions =
    [
        (NpcId.Danny, ["That's my ROOMMATE'S best friend! That's ME! I'm the best friend!", "Keep going! I'm taking pictures! They're all of my thumb, but keep going!", "You're doing great! That one was jazz! I think that one was jazz!"]),
        (NpcId.Rocco, ["I'm not crying. It's allergies. It's the CELLO.", "Hey. That bit's good. Do that bit again.", "It's fine. I dropped a whole haiku once. In front of everybody."]),
        (NpcId.MsMercer, ["Every note in its place. I may have to raise somebody's grade.", "Steady. Count. There, you see? It's only fractions with a tune.", "Breathe, dear. The next bar doesn't know about the last one."]),
        (NpcId.Tessa, ["I could sell tickets to this. I SHOULD have sold tickets to this.", "Not bad. I've got four people humming, and one of them's Lou.", "Don't stop. A good crowd pays for nerve."]),
        (NpcId.UncleLou, ["Thirty years on the job, and nobody ever played ME anything.", "That's it, kid. Nice and easy. Nobody's chasing you in here.", "Chin up, kid. I've heard worse from a squad car."]),
        (NpcId.Nadia, ["YES! That's the part! That's the part we PRACTICED!", "Listen to the room. They're with you. Slow down and let them sing.", "It's okay! Find the beat, it's still there! It waited for you!"]),
        (NpcId.MrPembrook, ["I have confiscated a great many guitars in my time. I should like to apologise to every one.", "Good posture. Good tempo. I am tapping one foot. I would ask you not to tell the students.", "No rush at all. The kettle takes four minutes, and nobody shouts at the kettle."]),
        (NpcId.Clara, ["Oh, that's LOVELY! The beans have to hear this! Can you do it again tomorrow, by the beans?", "That's it! Dig in! Lovely deep roots on that one!", "Doesn't matter! Bit of rain! Everything grows back! Keep going!"]),
        (NpcId.Julian, ["That's it. That's the thing I can't teach. You're not counting any more.", "Hear that? That's you, listening. Stay there. It's nice there.", "It's okay. Leave that one behind. Here comes the good bit. I'll breathe with you."])
    ];

    /// <summary>Takes the result of one song. After the last there is only applause, and then the medal.</summary>
    internal static bool FinishSong(GameState state, float accuracy, int? playerId = null)
    {
        if (state.Music.Recital is not { Phase: RecitalPhase.Playing } recital || playerId is { } from && from != recital.PerformerId) return false;
        recital.Accuracies.Add(accuracy);
        if (state.GetPlayer(recital.PerformerId).Performance is { } performance) performance.Playing = false;
        Enter(recital, RecitalPhase.Applause);
        if (recital.SongIndex + 1 < recital.Songs.Count) return true;
        recital.Medal = MusicSystem.MedalFor(recital.Accuracy);
        var (who, words) = recital.Medal switch
        {
            RecitalMedal.StandingOvation => (NpcId.Rocco, "UP! Everybody UP! I'm standing! I'm the FIRST one standing! Somebody write that down!"),
            RecitalMedal.Gold => (NpcId.Danny, "THAT WAS SO GOOD! I clapped so hard I dropped my camera! It's fine! It landed on Lou!"),
            RecitalMedal.Silver => (NpcId.MsMercer, "Very nicely done. I counted three wrong notes, and I enjoyed two of them."),
            RecitalMedal.Bronze => (NpcId.UncleLou, "You got up there and you got to the end. That's most of police work, kid."),
            RecitalMedal.None => (NpcId.Nadia, "You know what? Nobody left. Do you know how RARE that is? We go again next time."),
            _ => throw new ArgumentOutOfRangeException(nameof(state), recital.Medal, null)
        };
        Say(recital, who, words, ApplauseSeconds);
        RecitalCheering.Cheer(state, recital);
        return true;
    }

    /// <summary>An ovation is only standing if they stand, a step in front of their chairs where everyone can see it.</summary>
    private static void StandUp(GameState state, RecitalState recital, float dt)
    {
        foreach (var npc in Guests(state, recital))
        {
            npc.Seated = false;
            npc.WorldY = Math.Max(SeatFor(state, npc.Id)!.Value.Y - StepForward, npc.WorldY - StandUpSpeed * dt);
        }
    }

    private static void Award(GameState state, RecitalState recital, PlayerState performer, List<SimSoundEvent> events)
    {
        Enter(recital, RecitalPhase.Medal);
        (recital.Money, recital.Hearts) = RewardFor(recital.Medal, recital.Songs.Count);
        MusicSystem.Award(state, recital);
        RecitalCheering.Thank(state, recital, events);
        if (recital.Medal == RecitalMedal.None) return;
        state.Money += recital.Money;
        foreach (var id in recital.Audience) SchoolLifeSystems.AddFriendship(state, id, recital.Hearts, events);
        SkillSystem.AwardXp(state, SkillId.Charm, 20 + (int)recital.Medal * 5, events);
        AcademicRecordSystem.AddCredit(state, SubjectId.Music, 4f + 2f * (int)recital.Medal);
        events.Add(SimSoundEvent.MilestoneComplete);
        Say(recital, NpcId.Nadia, "This goes on the wall, and it's never coming down. I've brought my own hammer.", 6f);
    }

    internal static bool TakeABow(GameState state, int playerId)
    {
        if (state.Music.Recital is not { Phase: RecitalPhase.Medal } recital || recital.PerformerId != playerId) return false;
        End(state);
        return true;
    }

    /// <summary>Everyone goes back to their day by the door. Also the way out when a recital can't go on.</summary>
    public static void End(GameState state)
    {
        if (state.Music.Recital is not { } recital) return;
        state.Music.Recital = null;
        if (state.Players.FirstOrDefault(p => p.PlayerId == recital.PerformerId) is { } performer) performer.Performance = null;
        SchoolLifeSystems.CloseSession(state, recital.PerformerId);
        if (recital.DannyWasFollowing) RpgSimulation.CallDanny(state);
        SendThemOff(state, recital.Audience.Where(id => !ActorBodies.IsFollowing(state, id)).Reverse().Union([NpcId.Julian]));
    }

    /// <summary>Tells players on Fridays and Saturdays that tonight would be a good night for it.</summary>
    internal static void AnnounceNight(GameState state)
    {
        if (state.Clock.Hour != EveningHour || !IsCalling(state)) return;
        (state.ToastMessage, state.ToastTimer) = ("It's recital night! The stage in the Music Room is yours.", 6f);
    }

    /// <summary>What a friend is saying to the players in the Music Room, or null.</summary>
    public static DialogueState? LineFor(GameState state)
    {
        if (state.Music.Recital?.Remarks.FirstOrDefault() is not { } remark || state.LocalPlayer.Zone != ZoneId.MusicRoom) return null;
        var (name, role, look) = SceneCast.KnownAs(state, state.Npcs.First(n => n.Id == remark.Who));
        return new DialogueState { Who = SceneCast.KeyOf(state, remark.Who), Speaker = name, Role = role, Look = look, Pages = [remark.Text] };
    }

    private static void Say(RecitalState recital, NpcId who, string text, float seconds)
    {
        recital.Remarks.Clear();
        Then(recital, recital.Audience.Contains(who) ? who : recital.Audience.LastOrDefault(NpcId.Nadia), text, seconds);
    }

    private static void Then(RecitalState recital, NpcId who, string text, float seconds)
    {
        if (recital.Remarks.Count == 0) recital.RemarksMade++;
        recital.Remarks.Add(new RecitalRemark { Who = who, Text = text, SecondsLeft = seconds });
    }

    private static void StepRemarks(RecitalState recital, float dt)
    {
        if (recital.Remarks.Count == 0) return;
        recital.Remarks[0].SecondsLeft -= dt;
        if (recital.Remarks[0].SecondsLeft > 0f) return;
        recital.Remarks.RemoveAt(0);
        if (recital.Remarks.Count > 0) recital.RemarksMade++;
    }
}
