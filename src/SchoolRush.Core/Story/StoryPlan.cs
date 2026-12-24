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

    public static StoryGoal Next(GameState state)
    {
        var active = CaseBoard.ActiveMilestone(state.CaseBoard);
        if (active.Completed) return new(active.Title, active.ObjectiveText, active.TargetZone);
        if (FirstNightIsDue(state))
            return new("First Night", "The rest of the day is yours. When you're done, go to bed in Dorm Room 204.", ZoneId.DormRoom);
        if (LunchIsDue(state))
            return new("Lunch on the Bleachers", "Danny has photos and most of a sandwich. Talk to him, or sit on the Courtyard bleachers.", ZoneId.Courtyard, NpcId.Danny);
        if (BandPracticeIsDue(state))
            return new("Band Practice", "Nadia needs a hand with the band. She's waiting outside Homeroom 2B.", ZoneId.ClassroomsHallway, NpcId.Nadia);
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

    private static bool PlayedToday(GameState state, SceneId id) =>
        state.SceneDays.TryGetValue(id, out var day) && day >= state.Clock.DayNumber;

    private static bool ReachedToday(GameState state, MilestoneId id) =>
        CaseBoard.GetMilestone(state.CaseBoard, id) is { Completed: false, RequiredPrevious: { } previous }
        && CaseBoard.GetMilestone(state.CaseBoard, previous) is { Completed: true, CompletedDay: { } day }
        && day >= state.Clock.DayNumber;
}
