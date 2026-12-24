using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class WillowCreekWorldTests
{
    [Fact]
    public void AllFiveZonesAreConnectedByBidirectionalPortalsWithUnblockedSpawns()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        state.WorldFlags.Add("shed_gate_unlocked");

        // BFS from DormRoom across portals must reach all 5 Willow Creek zones.
        var visited = new HashSet<ZoneId> { ZoneId.DormRoom };
        var queue = new Queue<ZoneId>();
        queue.Enqueue(ZoneId.DormRoom);
        while (queue.Count > 0)
        {
            var cur = WillowCreekWorld.GetZone(queue.Dequeue());
            var curColliders = ZoneCollision.GetColliders(cur, state);
            Assert.False(ZoneCollision.FeetBlocked(cur, cur.DefaultSpawnX, cur.DefaultSpawnY, curColliders),
                $"Default spawn in {cur.Id} is blocked");

            foreach (var portal in cur.Portals)
            {
                var target = WillowCreekWorld.GetZone(portal.TargetZone);
                var targetColliders = ZoneCollision.GetColliders(target, state);
                Assert.False(ZoneCollision.FeetBlocked(target, portal.TargetX, portal.TargetY, targetColliders),
                    $"Portal {portal.Id} destination ({portal.TargetX},{portal.TargetY}) in {target.Id} is blocked");
                Assert.True(target.Portals.Any(back => back.TargetZone == cur.Id),
                    $"Zone {target.Id} has no return portal to {cur.Id}");

                if (visited.Add(portal.TargetZone)) queue.Enqueue(portal.TargetZone);
            }
        }

        Assert.Equal(5, visited.Count);
        foreach (var zid in WillowCreekWorld.AllZones) Assert.Contains(zid, visited);
    }

    [Fact]
    public void PlayerCannotWalkThroughZoneWallsOrPropFootprints()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        var dorm = WillowCreekWorld.GetZone(ZoneId.DormRoom);
        var colliders = ZoneCollision.GetColliders(dorm, state);

        // Try pushing straight north into the top wall.
        var (_, ny) = ZoneCollision.Move(dorm, 4.5f, 5.8f, 0f, -10f, colliders);
        Assert.False(ZoneCollision.FeetBlocked(dorm, 4.5f, ny, colliders));
        Assert.True(WorldGeometry.FootY(ny) >= 2f, "Player walked through Dorm north wall");

        // Try walking into the Dorm Bed footprint at (2..4, 2..4).
        var bed = dorm.Props.First(p => p.Id == "dorm_bed");
        var (bx, by) = ZoneCollision.Move(dorm, 4.5f, 3.0f, -3f, 0f, colliders);
        Assert.False(bed.Colliders.Any(c => WorldGeometry.FootBox(bx, by).Intersects(c)), "Player clipped into Dorm Bed collider");
    }

    [Fact]
    public void LockedShedGateBlocksEntryUntilRoccoShowdownOrStealthLevel3()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        var p = state.GetPlayer(0);
        p.Zone = ZoneId.Courtyard;
        var courtyard = WillowCreekWorld.GetZone(ZoneId.Courtyard);
        var gatePortal = courtyard.Portals.First(pt => pt.TargetZone == ZoneId.GangHangout);
        var events = new List<SimSoundEvent>();

        var enteredLocked = RpgSimulation.TryTransferZone(state, p, gatePortal, events);
        Assert.False(enteredLocked);
        Assert.Equal(ZoneId.Courtyard, p.Zone);
        Assert.Contains(SimSoundEvent.Error, events);

        // Level Stealth to 3 -> lockpicks gate!
        SkillSystem.AwardXp(state, SkillId.Stealth, 160, events);
        Assert.True(SkillSystem.GetLevel(state, SkillId.Stealth) >= 3);
        var enteredUnlocked = RpgSimulation.TryTransferZone(state, p, gatePortal, events);
        Assert.True(enteredUnlocked);
        Assert.Equal(ZoneId.GangHangout, p.Zone);
        Assert.Contains("shed_gate_unlocked", state.WorldFlags);
    }

    [Fact]
    public void WalkingIntoPortalTransitionsZoneAndUpdatesCounter()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        var p = state.GetPlayer(0);
        p.Zone = ZoneId.DormRoom;
        p.WorldX = 12.8f;
        p.WorldY = 5.6f;
        var before = state.ZoneTransitionCounter;
        var events = new List<SimSoundEvent>();

        for (var i = 0; i < 40 && p.Zone == ZoneId.DormRoom; i++)
        {
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = new(Right: true) }, 0.05f, events);
        }

        Assert.Equal(ZoneId.ClassroomsHallway, p.Zone);
        Assert.True(state.ZoneTransitionCounter > before);
        Assert.Contains(SimSoundEvent.DoorTransition, events);
    }

    [Fact]
    public void ActorsAndPropsSortByFootAndBaseLineAndHitTestingMatchesBody()
    {
        var desk = new ZoneProp { Id = "desk", Kind = PropKind.StudyDesk, TileX = 5, TileY = 5 };
        var propSort = desk.SortY(desk.View.Parts[0]);
        Assert.True(WorldGeometry.ActorSortY(4.2f) < propSort, "Actor behind prop should sort before it");
        Assert.True(WorldGeometry.ActorSortY(5.8f) > propSort, "Actor in front of prop should sort after it");

        Assert.True(WorldGeometry.ActorHit(6f, 6f, seated: false, 6.0f, 5.5f));
        Assert.False(WorldGeometry.ActorHit(6f, 6f, seated: false, 8.5f, 5.5f));
    }

    [Fact]
    public void NpcSchedulesRelocateCharactersAcrossZonesByHour()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        CaseBoard.CompleteMilestone(state, MilestoneId.TransferArrival, 0);
        CaseBoard.AddClue(state, "badge_stolen", "Badge", "Stolen", ZoneId.ClassroomsHallway, 0);
        CaseBoard.CompleteMilestone(state, MilestoneId.HandlerBriefing, 0);

        state.Clock.MinuteOfDay = 9 * 60;
        RpgSimulation.RefreshNpcSchedules(state);
        Assert.Equal(ZoneId.ClassroomsHallway, state.Npcs.First(n => n.Id == NpcId.UncleLou).Zone);

        state.Clock.MinuteOfDay = 15 * 60;
        RpgSimulation.RefreshNpcSchedules(state);
        Assert.Equal(ZoneId.Courtyard, state.Npcs.First(n => n.Id == NpcId.UncleLou).Zone);
    }
}
