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

    public static bool Played(GameState state, SceneId id) => state.SceneDays.ContainsKey(id);

    /// <summary>Whether a milestone can be played right now, today.</summary>
    public static bool IsReady(GameState state, MilestoneId id) =>
        CaseBoard.CanComplete(state, id) && !WaitsForTomorrow(state, id);

    /// <summary>Whether a milestone is next, but only once the players have slept.</summary>
    public static bool WaitsForTomorrow(GameState state, MilestoneId id) => id switch
    {
        MilestoneId.EarlyBullyBeatdown => FirstNightIsDue(state) || LunchIsDue(state) || BandPracticeIsDue(state) || PlayedToday(state, SceneId.BandPractice),
        MilestoneId.RooftopShowdown or MilestoneId.GangLeaderLead or MilestoneId.SchoolFairFinale => ReachedToday(state, id),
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

    /// <summary>The scene that going to bed, or being home in the evening, starts instead of sleeping.</summary>
    public static SceneId? EveningScene(GameState state) =>
        FirstNightIsDue(state) ? SceneId.FirstNight : LateNightIsDue(state) ? SceneId.AfterCurfew : null;

    /// <summary>Whether someone gets the mark over their head, because the story goes on with them.</summary>
    public static bool IsWaitingToTalk(GameState state, NpcId id) => Next(state).Who == id || TrainingWith(state, id) != null;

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
        if (WaitsForTomorrow(state, active.Id))
            return new(active.Title, "That's for tomorrow. Enjoy the rest of the day, then sleep in Dorm Room 204.", ZoneId.DormRoom);
        return new(active.Title, active.ObjectiveText, active.TargetZone, active.Id switch
        {
            MilestoneId.HandlerBriefing => NpcId.UncleLou,
            MilestoneId.CaughtCheating => NpcId.MsMercer,
            MilestoneId.CoverForSidekick => NpcId.Danny,
            MilestoneId.EarlyBullyBeatdown or MilestoneId.RooftopShowdown => NpcId.Rocco,
            MilestoneId.SchoolFairFinale => NpcId.ViperCrane,
            MilestoneId.TransferArrival or MilestoneId.TrainAndLevelUp or MilestoneId.GangLeaderLead => null,
            _ => throw new ArgumentOutOfRangeException(nameof(state), active.Id, null)
        });
    }

    private static bool IsBeforeRocco(GameState state) =>
        CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.CoverForSidekick)
        && !CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.EarlyBullyBeatdown);

    private static bool IsTraining(GameState state) =>
        CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.EarlyBullyBeatdown)
        && !CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.TrainAndLevelUp);

    private static bool CanTrainNow(GameState state) =>
        IsTraining(state) && SessionsDone(state) < SessionsNeeded && state.Clock.Hour < EveningHour
        && !PlayedToday(state, SceneId.IcePack) && !Training.Any(t => PlayedToday(state, t.Scene));

    private static string FriendsLeft(GameState state)
    {
        var names = Training.Where(t => !Played(state, t.Scene)).Select(t => FirstName(t.Friend)).ToList();
        return $"{string.Join(", ", names[..^1])} or {names[^1]}";
    }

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
