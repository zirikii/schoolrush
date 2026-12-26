using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

/// <summary>Clara Osei and Julian Brooks have a whole day at Willow Creek, and every step of it is on open ground.</summary>
public class RomanceWorldTests
{
    private const float Dt = 1f / 30f;
    private static readonly NpcId[] Newcomers = [NpcId.Clara, NpcId.Julian];

    private static GameState On(DayOfWeekId day, int hour, int stepsDone = 0)
    {
        var state = RpgSimulation.CreateNewCampaign();
        state.Scene = null;
        for (var i = 0; i < stepsDone; i++) CaseBoard.CompleteMilestone(state, Enum.GetValues<MilestoneId>()[i], 0);
        (state.Clock.DayOfWeek, state.Clock.MinuteOfDay) = (day, hour * 60);
        RpgSimulation.RefreshNpcSchedules(state);
        return state;
    }

    private static NpcState Find(GameState state, NpcId id) => state.Npcs.Single(n => n.Id == id);

    [Fact]
    public void TheyWorkInTheGardenAndTheMusicRoom()
    {
        foreach (var hour in new[] { 8, 11, 13, 16 })
        {
            var state = On(DayOfWeekId.Tue, hour);
            Assert.Equal((ZoneId.SchoolGarden, ZoneId.MusicRoom), (Find(state, NpcId.Clara).Zone, Find(state, NpcId.Julian).Zone));
        }
    }

    [Fact]
    public void TheyStandOnOpenGroundWithRoomAroundThemAtEveryTier()
    {
        foreach (var tier in new[] { 1, 2, 3 })
        foreach (var stepsDone in new[] { 0, 5, 9 })
        foreach (var day in new[] { DayOfWeekId.Tue, DayOfWeekId.Sat })
        for (var hour = 7; hour < 22; hour++)
        {
            var state = On(day, hour, stepsDone);
            foreach (var kind in Enum.GetValues<CampusUpgradeKind>()) CampusUpgrades.SetTier(state, kind, Math.Min(tier, CampusUpgrades.TopTier(kind)));
            foreach (var id in Newcomers)
            {
                var npc = Find(state, id);
                if (npc.Zone == WillowCreekWorld.OutOfSight.Zone) continue;
                var where = $"{id} on {day} at {hour}:00, tier {tier}, step {stepsDone}: {npc.Zone} ({npc.WorldX}, {npc.WorldY})";
                var zone = WillowCreekWorld.GetZone(npc.Zone);
                var colliders = ZoneCollision.GetColliders(zone, state);
                Assert.False(ZoneCollision.FeetBlocked(zone, npc.WorldX, npc.WorldY, colliders), $"{where} is inside something");
                Assert.False(zone.Portals.Any(p => CombatSystem.Hypot(p.TriggerRect.X + p.TriggerRect.W / 2f - npc.WorldX, p.TriggerRect.Y + p.TriggerRect.H / 2f - npc.WorldY) < 1.5f), $"{where} is in a doorway");
                foreach (var other in state.Npcs.Where(n => n.Id != id && n.Zone == npc.Zone))
                    Assert.True(CombatSystem.Hypot(other.WorldX - npc.WorldX, other.WorldY - npc.WorldY) > 1f, $"{where} is on top of {other.Id}");
                (state.LocalPlayer.Zone, state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (npc.Zone, zone.DefaultSpawnX, zone.DefaultSpawnY);
                RomancePresets.Visit(state, id);
                Assert.True(CombatSystem.Hypot(state.LocalPlayer.WorldX - npc.WorldX, state.LocalPlayer.WorldY - npc.WorldY) < 2f, $"{where} can't be reached");
            }
        }
    }

    /// <summary>Every map they pass through is watched for a whole day, so each walk is seen from the door to the spot.</summary>
    [Fact]
    public void TheyWalkTheirWholeDayThroughRealDoors()
    {
        foreach (var tier in new[] { 1, 2, 3 })
        foreach (var watched in new[] { ZoneId.SchoolGarden, ZoneId.MusicRoom, ZoneId.Courtyard, ZoneId.ClassroomsHallway, ZoneId.Rooftop })
        {
            var state = On(DayOfWeekId.Tue, 7);
            foreach (var kind in Enum.GetValues<CampusUpgradeKind>()) CampusUpgrades.SetTier(state, kind, Math.Min(tier, CampusUpgrades.TopTier(kind)));
            var zone = WillowCreekWorld.GetZone(watched);
            (state.LocalPlayer.Zone, state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (watched, zone.DefaultSpawnX, zone.DefaultSpawnY);
            var colliders = ZoneCollision.GetColliders(zone, state);
            var before = Newcomers.ToDictionary(id => id, id => (Find(state, id).Zone, Find(state, id).WorldX, Find(state, id).WorldY));
            var steps = 0;
            for (var hour = 8; hour <= 21; hour++)
            {
                state.Clock.MinuteOfDay = hour * 60 - 1;
                while (state.Clock.Hour < hour || state.Npcs.Any(n => n.WalkSeconds != 0f))
                {
                    RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = new(HotbarSelect: -1) }, Dt, []);
                    foreach (var id in Newcomers)
                    {
                        var npc = Find(state, id);
                        var (oldZone, oldX, oldY) = before[id];
                        before[id] = (npc.Zone, npc.WorldX, npc.WorldY);
                        if (npc.Zone != watched || oldZone != watched) continue;
                        var moved = CombatSystem.Hypot(npc.WorldX - oldX, npc.WorldY - oldY);
                        Assert.True(moved < 0.25f, $"{id} jumped from ({oldX}, {oldY}) to ({npc.WorldX}, {npc.WorldY}) in {watched} at {hour}:00");
                        Assert.True(npc.WalkSeconds < NpcWalks.LongestWalk - 5f, $"{id} is stuck in {watched} at ({npc.WorldX}, {npc.WorldY})");
                        Assert.False(ZoneCollision.FeetBlocked(zone, npc.WorldX, npc.WorldY, colliders), $"{id} walked into something in {watched} at ({npc.WorldX}, {npc.WorldY})");
                        if (moved > 0f) steps++;
                    }
                }
            }
            Assert.True(steps > 30, $"nobody walked in the {watched}");
        }
    }

    [Fact]
    public void TheyHaveTheirOwnFacesAndAWarmVoice()
    {
        var state = On(DayOfWeekId.Tue, 9);
        foreach (var (id, name, row) in new[] { (NpcId.Clara, "Clara Osei", 0), (NpcId.Julian, "Julian Brooks", 1) })
        {
            var (known, role, look) = SceneCast.KnownAs(state, Find(state, id));
            Assert.Equal((name, new CastLook(CastSheet.Romance, row)), (known, look));
            Assert.True(role.Length > 0);
            Assert.Equal(TalkTone.Warm, TalkVoice.For(new DialogueState { Who = SceneCast.KeyOf(state, id) }, 0).Tone);
        }
    }
}
