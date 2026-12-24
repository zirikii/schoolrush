namespace SchoolRush.Core;

/// <summary>Where to walk to move the story on, and who or what to press the talk key at. With neither, getting there is enough.</summary>
public readonly record struct StoryErrand(ZoneId Zone, NpcId? Person = null, string? Prop = null);

/// <summary>Turns the story goal into one thing to do, for bots and jumps that play the story by themselves.</summary>
public static class StoryErrands
{
    /// <summary>What to do next, or null when the story is over. With a choice of friends to train with, <paramref name="leftOut"/> is asked last.</summary>
    public static StoryErrand? Next(GameState state, NpcId leftOut)
    {
        if (CaseBoard.ActiveMilestone(state.CaseBoard).Completed) return null;
        if (CaseBoard.CanComplete(state, MilestoneId.TransferArrival)) return new(ZoneId.ClassroomsHallway);
        if (StoryPlan.EveningScene(state) != null) return Bed;

        var trainers = StoryPlan.Training.Select(t => t.Friend).Where(f => StoryPlan.TrainingWith(state, f) != null).OrderBy(f => f == leftOut).ToList();
        if (trainers.Count > 0) return GoTo(state, trainers[0]);

        if (StoryPlan.LeadsAreDue(state))
        {
            var (_, friend, zone) = StoryPlan.Leads.First(l => !StoryPlan.Played(state, l.Scene));
            // Danny may be following the player, but what he found is at the rail.
            return friend == NpcId.Danny ? new(zone, Prop: "roof_lookout") : GoTo(state, friend);
        }
        if (StoryPlan.PinIsDue(state)) return new(ZoneId.DormRoom, Prop: "dorm_corkboard");
        if (StoryPlan.LunchIsDue(state) || StoryPlan.BenchIsDue(state)) return new(ZoneId.Courtyard, Prop: "courtyard_bench");
        if (StoryPlan.IsReady(state, MilestoneId.SchoolFairFinale)) return new(ZoneId.Courtyard, Prop: "courtyard_fair_arch");

        var goal = StoryPlan.Next(state);
        if (goal.Who is { } who) return GoTo(state, who);
        if (goal.Zone == ZoneId.DormRoom) return Bed;
        throw new InvalidOperationException($"No way is known to do the goal \"{goal.Title}\". Add it to {nameof(StoryErrands)}.");
    }

    /// <summary>Where an errand's person or prop is, or null when they are not in the player's zone.</summary>
    public static (float X, float Y)? Find(GameState state, StoryErrand errand)
    {
        var zone = state.LocalPlayer.Zone;
        if (errand.Person == NpcId.Danny && IsFollowing(state)) return (state.Sidekick.WorldX, state.Sidekick.WorldY);
        if (errand.Person is { } person)
            return state.Npcs.FirstOrDefault(n => n.Id == person && n.Zone == zone) is { } npc ? (npc.WorldX, npc.WorldY) : null;
        return PropLayout.For(WillowCreekWorld.GetZone(zone), state).FirstOrDefault(p => p.Id == errand.Prop) is { } prop ? (prop.CenterX, prop.CenterY) : null;
    }

    public static bool InReach(GameState state, StoryErrand errand) =>
        RpgSimulation.FindNearbyInteractable(state, state.LocalPlayerId) is { } prompt
        && (errand.Person is { } person ? prompt.NpcId == person : prompt.PropId != null && prompt.PropId == errand.Prop);

    /// <summary>The door to go through next on the way to a zone.</summary>
    public static ZonePortal NextDoor(ZoneId from, ZoneId to)
    {
        var open = new Queue<(ZoneId Zone, ZonePortal First)>();
        var seen = new HashSet<ZoneId> { from };
        foreach (var portal in WillowCreekWorld.GetZone(from).Portals) open.Enqueue((portal.TargetZone, portal));
        while (open.TryDequeue(out var next))
        {
            if (next.Zone == to) return next.First;
            if (!seen.Add(next.Zone)) continue;
            foreach (var portal in WillowCreekWorld.GetZone(next.Zone).Portals) open.Enqueue((portal.TargetZone, next.First));
        }
        throw new InvalidOperationException($"There is no way from {from} to {to}.");
    }

    private static readonly StoryErrand Bed = new(ZoneId.DormRoom, Prop: "dorm_bed");

    private static StoryErrand GoTo(GameState state, NpcId id) =>
        id == NpcId.Danny && IsFollowing(state) ? new(state.LocalPlayer.Zone, id) : new(state.Npcs.First(n => n.Id == id).Zone, id);

    private static bool IsFollowing(GameState state) => state.Mode == MultiplayerMode.Solo && state.Sidekick is { Recruited: true, Following: true };
}
