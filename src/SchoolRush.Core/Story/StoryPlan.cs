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
        MilestoneId.EarlyBullyBeatdown => FirstNightIsDue(state),
        MilestoneId.RooftopShowdown or MilestoneId.GangLeaderLead or MilestoneId.SchoolFairFinale => ReachedToday(state, id),
        MilestoneId.TransferArrival or MilestoneId.HandlerBriefing or MilestoneId.CaughtCheating
            or MilestoneId.CoverForSidekick or MilestoneId.TrainAndLevelUp => false,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
    };

    /// <summary>The first night comes after Danny takes the heat. Saves that are already past it never go back.</summary>
    public static bool FirstNightIsDue(GameState state) =>
        !Played(state, SceneId.FirstNight)
        && CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.CoverForSidekick)
        && !CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.EarlyBullyBeatdown);

    public static StoryGoal Next(GameState state)
    {
        var active = CaseBoard.ActiveMilestone(state.CaseBoard);
        if (active.Completed) return new(active.Title, active.ObjectiveText, active.TargetZone);
        if (FirstNightIsDue(state))
            return new("First Night", "The rest of the day is yours. When you're done, go to bed in Dorm Room 204.", ZoneId.DormRoom);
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

    private static bool ReachedToday(GameState state, MilestoneId id) =>
        CaseBoard.GetMilestone(state.CaseBoard, id) is { Completed: false, RequiredPrevious: { } previous }
        && CaseBoard.GetMilestone(state.CaseBoard, previous) is { Completed: true, CompletedDay: { } day }
        && day >= state.Clock.DayNumber;
}
