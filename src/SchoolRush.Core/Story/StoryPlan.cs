namespace SchoolRush.Core;

/// <summary>What the players should do next, where, and with whom.</summary>
public readonly record struct StoryGoal(string Title, string Text, ZoneId Zone, NpcId? Who = null);

/// <summary>
/// The order and the days of the story. Big moments wait for the next morning, but nothing is ever missed: whatever is
/// ready stays ready for as long as the players like.
/// </summary>
public static class StoryPlan
{
    /// <summary>From this hour, being in the dorm is enough to start the first night.</summary>
    public const int EveningHour = 20;

    /// <summary>How many afternoons with friends come before the rematch. There are four friends, so somebody is always left out.</summary>
    public const int SessionsNeeded = 3;

    public static readonly IReadOnlyList<(SceneId Scene, NpcId Friend)> Training =
    [
        (SceneId.TrainWithLou, NpcId.UncleLou),
        (SceneId.TrainWithNadia, NpcId.Nadia),
        (SceneId.TrainWithTessa, NpcId.Tessa),
        (SceneId.TrainWithDanny, NpcId.Danny)
    ];

    /// <summary>The loose ends after the roof, in any order. Each one belongs to a different friend.</summary>
    public static readonly IReadOnlyList<(SceneId Scene, NpcId Friend, ZoneId Zone)> Leads =
    [
        (SceneId.FairKeyLead, NpcId.Nadia, ZoneId.ClassroomsHallway),
        (SceneId.TubaCaseLead, NpcId.Tessa, ZoneId.Courtyard),
        (SceneId.ChalkCuffLead, NpcId.Danny, ZoneId.Rooftop)
    ];

    public static bool Played(GameState state, SceneId id) => state.SceneDays.ContainsKey(id);

    /// <summary>Whether a milestone can be played right now, today.</summary>
    public static bool IsReady(GameState state, MilestoneId id) =>
        CaseBoard.CanComplete(state, id) && !WaitsForTomorrow(state, id);

    /// <summary>Whether a milestone is next, but only once the players have slept.</summary>
    public static bool WaitsForTomorrow(GameState state, MilestoneId id) => id switch
    {
        MilestoneId.EarlyBullyBeatdown => FirstNightIsDue(state) || LunchIsDue(state) || BandPracticeIsDue(state) || PlayedToday(state, SceneId.BandPractice),
        MilestoneId.RooftopShowdown => ReachedToday(state, id),
        MilestoneId.GangLeaderLead => IsOnTheCase(state) && !ShedIsDue(state),
        MilestoneId.SchoolFairFinale => ReachedToday(state, id) || Played(state, SceneId.ViperGetsAway) && !Played(state, SceneId.LanternNight) || PlayedToday(state, SceneId.LanternNight),
        MilestoneId.TransferArrival or MilestoneId.HandlerBriefing or MilestoneId.CaughtCheating
            or MilestoneId.CoverForSidekick or MilestoneId.TrainAndLevelUp => false,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
    };

    /// <summary>The first night comes after Danny takes the heat. Saves that are already past it never go back.</summary>
    public static bool FirstNightIsDue(GameState state) =>
        !Played(state, SceneId.FirstNight) && IsBeforeRocco(state);

    /// <summary>Tuesday is lunch with Danny, then band practice. Both come before Rocco, and wait as long as it takes.</summary>
    public static bool LunchIsDue(GameState state) =>
        Played(state, SceneId.FirstNight) && !Played(state, SceneId.BleachersLunch) && IsBeforeRocco(state);

    public static bool BandPracticeIsDue(GameState state) =>
        Played(state, SceneId.BleachersLunch) && !Played(state, SceneId.BandPractice) && IsBeforeRocco(state);

    public static int SessionsDone(GameState state) => Training.Count(t => Played(state, t.Scene));

    /// <summary>The training scene this friend has to offer right now. It is one friend an afternoon, and nobody twice.</summary>
    public static SceneId? TrainingWith(GameState state, NpcId friend)
    {
        if (!CanTrainNow(state)) return null;
        foreach (var (scene, who) in Training)
            if (who == friend && !Played(state, scene)) return scene;
        return null;
    }

    /// <summary>After the last session, the next night is the one when Rocco sneaks out.</summary>
    public static bool LateNightIsDue(GameState state) =>
        IsTraining(state) && SessionsDone(state) >= SessionsNeeded && !Played(state, SceneId.TheHaiku);

    /// <summary>The morning after the roof, there are three things to look into before anyone goes near the shed.</summary>
    public static bool LeadsAreDue(GameState state) =>
        IsOnTheCase(state) && !ReachedToday(state, MilestoneId.GangLeaderLead) && Leads.Any(l => !Played(state, l.Scene));

    /// <summary>What this friend has found, if nobody has asked them yet.</summary>
    public static SceneId? LeadWith(GameState state, NpcId friend)
    {
        if (!LeadsAreDue(state)) return null;
        foreach (var (scene, who, _) in Leads)
            if (who == friend && !Played(state, scene)) return scene;
        return null;
    }

    /// <summary>With all three leads in, the corkboard is waiting for a name.</summary>
    public static bool PinIsDue(GameState state) =>
        IsOnTheCase(state) && !Played(state, SceneId.PinTheSuspect) && Leads.All(l => Played(state, l.Scene));

    public static bool MercerIsDue(GameState state) =>
        IsOnTheCase(state) && Played(state, SceneId.PinTheSuspect) && !PlayedToday(state, SceneId.PinTheSuspect) && !Played(state, SceneId.MercerKnows);

    /// <summary>The day after Ms. Mercer's talk, Rocco waits at the shed gate, for as many tries as it takes.</summary>
    public static bool ShedIsDue(GameState state) =>
        IsOnTheCase(state) && Played(state, SceneId.MercerKnows) && !PlayedToday(state, SceneId.MercerKnows);

    /// <summary>Danny is hurt that evening, and goes looking for a plaster.</summary>
    public static bool BadgeNightIsDue(GameState state) =>
        Played(state, SceneId.ViperGetsAway) && !Played(state, SceneId.DannyFindsTheBadge);

    public static bool TermExamIsDue(GameState state) =>
        Played(state, SceneId.DannyFindsTheBadge) && !Played(state, SceneId.EmptySeat);

    public static bool BenchIsDue(GameState state) =>
        Played(state, SceneId.EmptySeat) && !Played(state, SceneId.FullBench);

    /// <summary>The evening after the bench, the fairground needs lanterns, a cannon that works, and somebody at every post.</summary>
    public static bool SettingUpIsDue(GameState state) =>
        Played(state, SceneId.FullBench) && !Played(state, SceneId.LanternNight)
        && !CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.SchoolFairFinale);

    /// <summary>What the arch leads to right now: the evening before, the fair itself, or another go at Viper after a loss.</summary>
    public static SceneId? FairScene(GameState state) =>
        SettingUpIsDue(state) ? SceneId.SettingUp
        : IsReady(state, MilestoneId.SchoolFairFinale) && !Played(state, SceneId.VipersShow) ? SceneId.FairOpens
        : null;

    /// <summary>Viper has shown himself and is still at it. Between tries, everyone stays at their post except Tessa, who has a shop to run.</summary>
    public static bool FairIsHoldingOut(GameState state) =>
        Played(state, SceneId.VipersShow) && !CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.SchoolFairFinale);

    /// <summary>Danny knows, and nobody has talked to him about it yet. He follows nobody, and helps nobody.</summary>
    public static bool DannyIsAway(GameState state) =>
        Played(state, SceneId.DannyFindsTheBadge) && !Played(state, SceneId.FullBench);

    /// <summary>Pinning it on Tessa shuts her shop for the rest of the day.</summary>
    public static bool TessaIsCross(GameState state) =>
        state.WorldFlags.Contains(SceneLibrary.SuspectTessaFlag) && PlayedToday(state, SceneId.PinTheSuspect);

    /// <summary>The scene that going to bed, or being home in the evening, starts instead of sleeping.</summary>
    public static SceneId? EveningScene(GameState state) =>
        FirstNightIsDue(state) ? SceneId.FirstNight : LateNightIsDue(state) ? SceneId.AfterCurfew : BadgeNightIsDue(state) ? SceneId.DannyFindsTheBadge : null;

    /// <summary>Whether someone gets the mark over their head, because the story goes on with them.</summary>
    public static bool IsWaitingToTalk(GameState state, NpcId id) => Next(state).Who == id || TrainingWith(state, id) != null || LeadWith(state, id) != null;

    public static StoryGoal Next(GameState state)
    {
        var active = CaseBoard.ActiveMilestone(state.CaseBoard);
        if (active.Completed) return new(active.Title, active.ObjectiveText, active.TargetZone);
        if (FirstNightIsDue(state))
            return new("First Night", "The rest of the day is yours. When you're done, go to bed in Dorm Room 204.", ZoneId.DormRoom);
        if (LunchIsDue(state))
            return new("Lunch on the Bleachers", "Danny has photos and most of a sandwich. Meet him at the Courtyard bleachers.", ZoneId.Courtyard, NpcId.Danny);
        if (BandPracticeIsDue(state))
            return new("Band Practice", "Nadia needs a hand with the band. She's waiting outside Homeroom 2B.", ZoneId.ClassroomsHallway, NpcId.Nadia);
        if (LateNightIsDue(state))
            return new("After Curfew", "You're ready, and Rocco is up to something. Go to bed in Dorm Room 204 and wait for lights out.", ZoneId.DormRoom);
        if (IsTraining(state))
        {
            var done = $"{SessionsDone(state)} of {SessionsNeeded}";
            return CanTrainNow(state)
                ? new("Training Days", $"Spend the afternoon with a friend ({done} done): {FriendsLeft(state)}.", ZoneId.Courtyard)
                : new("Training Days", $"That's enough for today ({done} done). Sleep in Dorm Room 204, then find another friend.", ZoneId.DormRoom);
        }
        if (LeadsAreDue(state))
        {
            var left = Leads.Where(l => !Played(state, l.Scene)).ToList();
            return new("Follow the Chalk", $"Loose ends ({Leads.Count - left.Count} of {Leads.Count} done): {string.Join(", ", left.Select(l => WhereToAsk(l.Friend)))}.", left[0].Zone);
        }
        if (PinIsDue(state))
            return new("Who Is Viper?", "Three clues and four faces. Pin your suspect on the corkboard in Dorm Room 204.", ZoneId.DormRoom);
        if (MercerIsDue(state))
            return new("A Word After Class", "Ms. Mercer wants to see you in Homeroom 2B, after class. She didn't say why.", ZoneId.ClassroomsHallway, NpcId.MsMercer);
        if (state.Combat is { Active: true, EncounterId: CombatEncounterId.GangHangoutRaid })
            return new(active.Title, "Viper got away, and his crew are in the way. Rocco has the door. You have the rest!", ZoneId.GangHangout);
        if (ShedIsDue(state))
            return new(active.Title, Played(state, SceneId.InsideTheShed)
                ? "Viper's crew are still in the shed. Talk to Rocco at the gate when you want another go."
                : "Rocco is waiting at the shed gate, on the east side of the Courtyard. Time to go in.", ZoneId.Courtyard, NpcId.Rocco);
        if (BadgeNightIsDue(state))
            return new("Plasters", "The rest of the day is yours. Danny needs a plaster, so go home to Dorm Room 204 tonight.", ZoneId.DormRoom);
        if (TermExamIsDue(state))
            return new("The Term Exam", "It's exam day, and there's no sign of Danny. See Ms. Mercer in Homeroom 2B.", ZoneId.ClassroomsHallway, NpcId.MsMercer);
        if (BenchIsDue(state))
            return new("An Empty Seat", "Find Danny at the Courtyard bleachers, and tell him the truth.", ZoneId.Courtyard, NpcId.Danny);
        if (SettingUpIsDue(state))
            return new("Setting Up the Fair", "There are lanterns to hang. Meet everyone at the Fairground Arch in the Courtyard.", ZoneId.Courtyard, NpcId.Nadia);
        if (state.Combat is { Active: true, Fair: { } fair })
            return new(active.Title, $"Round {fair.Round + 1} of {FairRounds.Count}. Everybody is at their post. Get the badge back!", ZoneId.SchoolFairMaze);
        if (active.Id == MilestoneId.SchoolFairFinale && IsReady(state, active.Id))
            return new(active.Title, Played(state, SceneId.VipersShow)
                ? "Viper is still in there, and your friends are holding on. Go back in through the Fairground Arch!"
                : "The fair is open! Go in through the Fairground Arch in the Courtyard, and keep your eyes open.", ZoneId.Courtyard);
        if (WaitsForTomorrow(state, active.Id))
            return new(active.Title, "That's for tomorrow. Enjoy the rest of the day, then sleep in Dorm Room 204.", ZoneId.DormRoom);
        return new(active.Title, active.ObjectiveText, active.TargetZone, active.Id switch
        {
            MilestoneId.HandlerBriefing => NpcId.UncleLou,
            MilestoneId.CaughtCheating => NpcId.MsMercer,
            MilestoneId.CoverForSidekick => NpcId.Danny,
            MilestoneId.EarlyBullyBeatdown or MilestoneId.RooftopShowdown => NpcId.Rocco,
            MilestoneId.TransferArrival or MilestoneId.TrainAndLevelUp or MilestoneId.GangLeaderLead or MilestoneId.SchoolFairFinale => null,
            _ => throw new ArgumentOutOfRangeException(nameof(state), active.Id, null)
        });
    }

    private static bool IsBeforeRocco(GameState state) =>
        CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.CoverForSidekick)
        && !CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.EarlyBullyBeatdown);

    private static bool IsTraining(GameState state) =>
        CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.EarlyBullyBeatdown)
        && !CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.TrainAndLevelUp);

    private static bool IsOnTheCase(GameState state) =>
        CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.RooftopShowdown)
        && !CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.GangLeaderLead);

    private static bool CanTrainNow(GameState state) =>
        IsTraining(state) && SessionsDone(state) < SessionsNeeded && state.Clock.Hour < EveningHour
        && !PlayedToday(state, SceneId.IcePack) && !Training.Any(t => PlayedToday(state, t.Scene));

    private static string FriendsLeft(GameState state)
    {
        var names = Training.Where(t => !Played(state, t.Scene)).Select(t => FirstName(t.Friend)).ToList();
        return $"{string.Join(", ", names[..^1])} or {names[^1]}";
    }

    private static string WhereToAsk(NpcId friend) => friend switch
    {
        NpcId.Nadia => "Nadia in the Hallway",
        NpcId.Tessa => "Tessa in the Courtyard",
        NpcId.Danny => "Danny on the Rooftop",
        _ => throw new ArgumentOutOfRangeException(nameof(friend), friend, null)
    };

    private static string FirstName(NpcId friend) => friend switch
    {
        NpcId.UncleLou => "Lou",
        NpcId.Nadia => "Nadia",
        NpcId.Tessa => "Tessa",
        NpcId.Danny => "Danny",
        _ => throw new ArgumentOutOfRangeException(nameof(friend), friend, null)
    };

    private static bool PlayedToday(GameState state, SceneId id) =>
        state.SceneDays.TryGetValue(id, out var day) && day >= state.Clock.DayNumber;

    private static bool ReachedToday(GameState state, MilestoneId id) =>
        CaseBoard.GetMilestone(state.CaseBoard, id) is { Completed: false, RequiredPrevious: { } previous }
        && CaseBoard.GetMilestone(state.CaseBoard, previous) is { Completed: true, CompletedDay: { } day }
        && day >= state.Clock.DayNumber;
}
