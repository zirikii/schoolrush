using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

/// <summary>People get to the next place in their day on foot whenever a player could see them do it.</summary>
public class NpcWalkTests
{
    private const float Dt = 1f / 30f;
    private static readonly Dictionary<int, RpgInputState> NoKeys = new() { [0] = new RpgInputState(HotbarSelect: -1) };
    private static readonly MilestoneId[] Story = Enum.GetValues<MilestoneId>();

    /// <summary>A moment before the hour, with the player standing in one map.</summary>
    private static GameState JustBefore(int hour, ZoneId watched, int stepsDone = 0)
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo, "Sam");
        state.Scene = null;
        for (var i = 0; i < stepsDone; i++) CaseBoard.CompleteMilestone(state, Story[i], 0);
        state.Clock.DayOfWeek = DayOfWeekId.Tue;
        state.Clock.MinuteOfDay = hour * 60 - 1;
        var zone = WillowCreekWorld.GetZone(watched);
        (state.LocalPlayer.Zone, state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (watched, zone.DefaultSpawnX, zone.DefaultSpawnY);
        RpgSimulation.RefreshNpcSchedules(state);
        while (state.Clock.Hour < hour) RpgSimulation.Step(state, NoKeys, Dt, []);
        return state;
    }

    private static bool IsByADoor(ZoneId zone, float x, float y) =>
        zone == ZoneId.Courtyard && y > 13.5f && x is > 10f and < 14f ||
        WillowCreekWorld.GetZone(zone).Portals.Any(p => CombatSystem.Hypot(p.TriggerRect.X + p.TriggerRect.W / 2f - x, p.TriggerRect.Y + p.TriggerRect.H / 2f - y) < 3f);

    [Fact]
    public void NobodyAppearsVanishesOrJumpsWhileAPlayerIsLooking()
    {
        var walks = 0;
        foreach (var watched in new[] { ZoneId.ClassroomsHallway, ZoneId.Courtyard, ZoneId.Rooftop, ZoneId.MusicRoom, ZoneId.SchoolGarden })
        foreach (var stepsDone in new[] { 0, 5, 7, Story.Length - 1 })
        for (var hour = 8; hour < 22; hour++)
        {
            var state = JustBefore(hour, watched, stepsDone);
            var zone = WillowCreekWorld.GetZone(watched);
            var before = state.Npcs.ToDictionary(n => n.Id, n => (n.Zone, n.WorldX, n.WorldY));
            var seconds = 0f;
            for (; state.Npcs.Any(n => n.WalkSeconds != 0f) || state.Passersby.Count > 0; seconds += Dt)
            {
                var where = $"{watched} at {hour}:00 after {stepsDone} steps";
                Assert.True(seconds < NpcWalks.LongestWalk - 5f, $"{where}: {string.Join(", ", state.Npcs.Where(n => n.WalkSeconds != 0f).Select(n => $"{n.Id} at {n.Zone} ({n.WorldX:0.0}, {n.WorldY:0.0})"))} never got there");
                RpgSimulation.Step(state, NoKeys, Dt, []);
                var colliders = ZoneCollision.GetColliders(zone, state);
                foreach (var npc in state.Npcs)
                {
                    var (oldZone, oldX, oldY) = before[npc.Id];
                    before[npc.Id] = (npc.Zone, npc.WorldX, npc.WorldY);
                    if (oldZone == watched && npc.Zone == watched)
                        Assert.True(CombatSystem.Hypot(npc.WorldX - oldX, npc.WorldY - oldY) < 0.25f, $"{where}: {npc.Id} jumped from ({oldX}, {oldY}) to ({npc.WorldX}, {npc.WorldY})");
                    else if (oldZone == watched)
                        Assert.True(IsByADoor(watched, oldX, oldY), $"{where}: {npc.Id} vanished at ({oldX}, {oldY})");
                    else if (npc.Zone == watched)
                        Assert.True(IsByADoor(watched, npc.WorldX, npc.WorldY), $"{where}: {npc.Id} appeared at ({npc.WorldX}, {npc.WorldY})");
                    if (npc.Zone == watched && npc.WalkSeconds != 0f)
                    {
                        walks++;
                        Assert.False(ZoneCollision.FeetBlocked(zone, npc.WorldX, npc.WorldY, colliders), $"{where}: {npc.Id} walked into something at ({npc.WorldX}, {npc.WorldY})");
                    }
                }
            }
            foreach (var npc in state.Npcs)
            {
                var slot = WillowCreekWorld.ScheduledPlacement(npc.Id, state);
                Assert.Equal((slot.Zone, slot.X, slot.Y, slot.Facing), (npc.Zone, npc.WorldX, npc.WorldY, npc.Facing));
            }
        }
        Assert.True(walks > 1000, "the test should see people walking");
    }

    /// <summary>The beds, the pen and the planters are built up one at a time, so any mix of them can be standing.</summary>
    [Fact]
    public void EverybodyGetsThroughTheirDayWithAnyMixOfUpgradesBuilt()
    {
        var mixes = from beds in Enumerable.Range(1, 3) from pen in Enumerable.Range(1, 3) select (ZoneId.SchoolGarden, new[] { (CampusUpgradeKind.GardenBeds, beds), (CampusUpgradeKind.AnimalPen, pen) });
        mixes = mixes.Concat(Enumerable.Range(1, CampusUpgrades.TopTier(CampusUpgradeKind.MusicRoom)).Select(tier => (ZoneId.MusicRoom, new[] { (CampusUpgradeKind.MusicRoom, tier) })))
            .Append((ZoneId.ClassroomsHallway, new[] { (CampusUpgradeKind.HallwayPlanters, 2) }));
        foreach (var (watched, built) in mixes)
        {
            var state = JustBefore(8, watched, stepsDone: 7);
            var zone = WillowCreekWorld.GetZone(watched);
            var plain = ZoneCollision.GetColliders(zone, state);
            foreach (var (kind, tier) in built) CampusUpgrades.SetTier(state, kind, tier);
            var colliders = ZoneCollision.GetColliders(zone, state);
            var walks = 0;
            for (var hour = 9; hour < 22; hour++)
            {
                state.Clock.MinuteOfDay = hour * 60 - 1;
                while (state.Clock.Hour < hour || state.Npcs.Any(n => n.WalkSeconds != 0f))
                {
                    RpgSimulation.Step(state, NoKeys, Dt, []);
                    foreach (var npc in state.Npcs.Where(n => n.Zone == watched))
                    {
                        var where = $"{watched} with {string.Join(" and ", built)} at {hour}:00: {npc.Id} at ({npc.WorldX:0.0}, {npc.WorldY:0.0})";
                        // Somebody in a chair is inside it, but that is so without the upgrades too.
                        var sits = npc.WalkSeconds == 0f && ZoneCollision.FeetBlocked(zone, npc.WorldX, npc.WorldY, plain);
                        Assert.True(sits || !ZoneCollision.FeetBlocked(zone, npc.WorldX, npc.WorldY, colliders), $"{where} is inside something");
                        Assert.True(npc.WalkSeconds < NpcWalks.LongestWalk - 5f, $"{where} is stuck");
                        if (npc.WalkSeconds != 0f) walks++;
                    }
                }
            }
            Assert.True(walks > 30, $"nobody walked in the {watched}");
        }
    }

    [Fact]
    public void ClassGetsUpAndLeavesByTheDoor()
    {
        var state = JustBefore(13, ZoneId.ClassroomsHallway);
        Assert.Equal(WillowCreekWorld.Homeroom.Count, state.Passersby.Count);
        foreach (var passer in state.Passersby)
            Assert.Contains(WillowCreekWorld.Homeroom, s => s.SpriteRow == passer.SpriteRow && CombatSystem.Hypot(s.WorldX - passer.WorldX, s.WorldY - passer.WorldY) < 1.2f);

        var last = (X: 0f, Y: 0f);
        for (var t = 0f; t < 25f && state.Passersby.Count > 0; t += Dt)
        {
            if (state.Passersby[0] is { Zone: ZoneId.ClassroomsHallway } leaving) last = (leaving.WorldX, leaving.WorldY);
            RpgSimulation.Step(state, NoKeys, Dt, []);
        }
        Assert.Empty(state.Passersby);
        Assert.InRange(last.X, 14.5f, 18.5f);
        Assert.InRange(last.Y, 12.5f, 14.5f);
    }

    [Fact]
    public void WalkersGoRoundPeopleStandingInTheirWay()
    {
        var state = JustBefore(13, ZoneId.Courtyard);
        var rocco = state.Npcs.First(n => n.Id == NpcId.Rocco);
        state.Passersby.Add(new Passerby { Zone = ZoneId.Courtyard, WorldX = 12f, WorldY = 4f });
        var closest = float.MaxValue;
        for (var t = 0f; t < 15f && state.Passersby is [var passer, ..]; t += Dt)
        {
            closest = Math.Min(closest, CombatSystem.Hypot(passer.WorldX - rocco.WorldX, passer.WorldY - rocco.WorldY));
            RpgSimulation.Step(state, NoKeys, Dt, []);
        }
        Assert.Empty(state.Passersby);
        Assert.InRange(closest, 0.45f, 3f);
    }

    [Fact]
    public void WalksNobodySeesTakeNoTime()
    {
        var state = JustBefore(13, ZoneId.DormRoom);
        Assert.Empty(state.Passersby);
        Assert.All(state.Npcs, n => Assert.Equal(0f, n.WalkSeconds));
    }

    [Fact]
    public void SomeoneSpokenToOnTheWayStopsToTalk()
    {
        var state = JustBefore(14, ZoneId.ClassroomsHallway);
        var nadia = state.Npcs.First(n => n.Id == NpcId.Nadia);
        for (var i = 0; i < 20; i++) RpgSimulation.Step(state, NoKeys, Dt, []);
        Assert.True(nadia.WalkPhase > 0f);

        (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (nadia.WorldX - 1f, nadia.WorldY);
        state.ActiveDialogueByPlayer[0] = new DialogueState { Speaker = "Nadia", Pages = ["Walk with me."] };
        var (x, y) = (nadia.WorldX, nadia.WorldY);
        for (var i = 0; i < 30; i++) RpgSimulation.Step(state, NoKeys, Dt, []);
        Assert.Equal((x, y, 0f), (nadia.WorldX, nadia.WorldY, nadia.WalkPhase));
    }

    [Fact]
    public void DannyWalksOffFromBesideThePlayerWhenToldToGo()
    {
        var state = JustBefore(15, ZoneId.Courtyard, stepsDone: 7);
        state.Sidekick.Recruited = true;
        if (!state.Sidekick.Following) RpgSimulation.ToggleSidekickFollow(state);
        (state.Sidekick.Zone, state.Sidekick.WorldX, state.Sidekick.WorldY) = (ZoneId.Courtyard, 13f, 7.8f);
        RpgSimulation.ToggleSidekickFollow(state);

        var danny = state.Npcs.First(n => n.Id == NpcId.Danny);
        Assert.Equal((ZoneId.Courtyard, 13f, 7.8f), (danny.Zone, danny.WorldX, danny.WorldY));
        for (var i = 0; i < 15; i++) RpgSimulation.Step(state, NoKeys, Dt, []);
        Assert.True(danny.WalkPhase > 0f);
        Assert.InRange(CombatSystem.Hypot(danny.WorldX - 13f, danny.WorldY - 7.8f), 0.3f, 2.5f);
    }
}
