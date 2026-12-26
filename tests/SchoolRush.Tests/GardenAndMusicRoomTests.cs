using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

/// <summary>The two places off the old map: getting there and back, at every size they are built to, and who else goes.</summary>
public class GardenAndMusicRoomTests
{
    private const float Dt = 1f / 60f;

    private static GameState At(ZoneId zone, float x, float y, Direction facing = Direction.S)
    {
        var state = RpgSimulation.CreateNewCampaign();
        state.Scene = null;
        (state.LocalPlayer.Zone, state.LocalPlayer.WorldX, state.LocalPlayer.WorldY, state.LocalPlayer.Facing) = (zone, x, y, facing);
        return state;
    }

    private static void Hold(GameState state, RpgInputState keys, float seconds, Func<bool>? until = null)
    {
        for (var t = 0f; t < seconds && until?.Invoke() != true; t += Dt) RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = keys }, Dt, []);
    }

    [Fact]
    public void BothDoorsAreWalkedThroughAndBackWithoutBouncing()
    {
        var left = new RpgInputState(Left: true, HotbarSelect: -1);
        var right = new RpgInputState(Right: true, HotbarSelect: -1);
        foreach (var (from, to, x, rows, there, back) in new[]
        {
            (ZoneId.Courtyard, ZoneId.SchoolGarden, 3.5f, new[] { 7.0f, 7.6f, 8.2f }, left, right),
            (ZoneId.ClassroomsHallway, ZoneId.MusicRoom, 22.5f, new[] { 11.0f, 11.6f, 12.2f }, right, left)
        })
        {
            foreach (var y in rows)
            {
                var state = At(from, x, y);
                var player = state.LocalPlayer;
                Hold(state, there, 4f, () => player.Zone == to);
                Assert.True(player.Zone == to, $"walking from ({x}, {y}) in {from} never got to {to}");
                var arrivedAt = player.WorldX;
                Hold(state, there, 1f);
                Assert.Equal(to, player.Zone);
                Assert.True(MathF.Abs(player.WorldX - arrivedAt) > 1f, $"the way into {to} is blocked at y {y}");
                Hold(state, back, 5f, () => player.Zone == from);
                Assert.True(player.Zone == from, $"walking back out of {to} at y {y} never got to {from}");
                Hold(state, back, 1f);
                Assert.Equal(from, player.Zone);
            }
        }
    }

    [Fact]
    public void EverythingStaysInReachAtEveryTierOfEveryUpgrade()
    {
        foreach (var kind in Enum.GetValues<CampusUpgradeKind>())
        {
            for (var tier = 1; tier <= CampusUpgrades.TopTier(kind); tier++)
            {
                var state = RpgSimulation.CreateNewCampaign();
                CampusUpgrades.SetTier(state, kind, tier);
                foreach (var id in WillowCreekWorld.AllZones.Except([ZoneId.DormRoom]))
                {
                    var zone = WillowCreekWorld.GetZone(id);
                    var reach = ZoneCollision.Distances(zone, ZoneCollision.NavGrid(zone, ZoneCollision.GetColliders(zone, state)), ZoneCollision.FootTile(zone, zone.DefaultSpawnX, zone.DefaultSpawnY));
                    foreach (var prop in PropLayout.For(zone, state).Where(p => p.Interactive))
                        Assert.True(DormCustomization.CanBeUsed(prop, reach), $"{kind} tier {tier}: can't get to {prop.Id}");
                }
            }
        }
    }

    [Fact]
    public void SomeoneOnTheStakedGroundIsMovedWhenTheBedIsBuilt()
    {
        var bed = SchoolGarden.Beds[2];
        var state = At(ZoneId.SchoolGarden, bed.TileX + 1.5f, bed.TileY + 0.9f);
        var zone = WillowCreekWorld.GetZone(ZoneId.SchoolGarden);
        var player = state.LocalPlayer;
        Assert.False(ZoneCollision.FeetBlocked(zone, player.WorldX, player.WorldY, ZoneCollision.GetColliders(zone, state)));
        CampusUpgrades.SetTier(state, CampusUpgradeKind.GardenBeds, 2);
        Assert.Contains(PropLayout.For(zone, state), p => p.Id == "garden_bed_3");
        Assert.DoesNotContain(PropLayout.For(zone, state), p => p.Id == "garden_staked_bed");
        Assert.False(ZoneCollision.FeetBlocked(zone, player.WorldX, player.WorldY, ZoneCollision.GetColliders(zone, state)));
    }

    [Fact]
    public void EveryAnimalStartsOnOpenGroundInsideThePen()
    {
        var state = RpgSimulation.CreateNewCampaign();
        var zone = WillowCreekWorld.GetZone(ZoneId.SchoolGarden);
        var colliders = ZoneCollision.GetColliders(zone, state);
        Assert.Equal(AnimalSystem.Roster.Count, SchoolGarden.AnimalSpots.Count);
        foreach (var animal in state.Animals.Animals)
        {
            Assert.True(WorldGeometry.FootBox(animal.WorldX, animal.WorldY) is var feet && feet.X >= SchoolGarden.Pen.X && feet.Right <= SchoolGarden.Pen.Right && feet.Y >= SchoolGarden.Pen.Y && feet.Bottom <= SchoolGarden.Pen.Bottom, $"{animal.Id} is outside the pen");
            Assert.False(ZoneCollision.FeetBlocked(zone, animal.WorldX, animal.WorldY, colliders), $"{animal.Id} is inside something");
        }
    }

    [Fact]
    public void EveryPlotLiesOnItsBed()
    {
        var zone = WillowCreekWorld.GetZone(ZoneId.SchoolGarden);
        var tiles = Enumerable.Range(0, GardenSystem.PlotCount).Select(GardenSystem.TileOf).ToList();
        Assert.Equal(tiles.Count, tiles.Distinct().Count());
        for (var i = 0; i < tiles.Count; i++)
        {
            var bed = zone.Props.Single(p => p.Id == $"garden_bed_{i / GardenSystem.PlotsPerBed + 1}");
            Assert.True(bed.Footprint.Intersects(new WorldRect(tiles[i].X + 0.4f, tiles[i].Y + 0.4f, 0.2f, 0.2f)), $"plot {i} is off its bed");
        }
    }

    [Fact]
    public void TheAudienceSitsOnChairsLookingAtTheStage()
    {
        var zone = WillowCreekWorld.GetZone(ZoneId.MusicRoom);
        var chairs = zone.Props.Where(p => p.Kind == PropKind.HomeroomChair).ToList();
        Assert.Equal(chairs.Count, MusicRoom.Seats.Count);
        foreach (var seat in MusicRoom.Seats)
        {
            Assert.Equal((ZoneId.MusicRoom, Direction.N, true), (seat.Zone, seat.Facing, seat.Seated));
            Assert.Equal(1, chairs.Count(c => MathF.Abs(c.CenterX - seat.X) < 0.1f && seat.Y > c.TileY - 0.5f && seat.Y < c.TileY + 1f));
            Assert.True(seat.Y > MusicRoom.Stage.Bottom, "the seats are in front of the stage");
        }
        var colliders = ZoneCollision.GetColliders(zone, null);
        Assert.False(ZoneCollision.FeetBlocked(zone, MusicRoom.OnStage.X, MusicRoom.OnStage.Y, colliders));
        var reach = ZoneCollision.Distances(zone, ZoneCollision.NavGrid(zone, colliders), ZoneCollision.FootTile(zone, zone.DefaultSpawnX, zone.DefaultSpawnY));
        var stage = ZoneCollision.FootTile(zone, MusicRoom.OnStage.X, MusicRoom.OnStage.Y);
        Assert.True(reach[stage.X, stage.Y] >= 0, "nobody can get up on the stage");
    }

    [Fact]
    public void NadiaWalksInFromTheHallwayAndOutAgain()
    {
        var state = At(ZoneId.MusicRoom, 8f, 5f);
        state.Clock.DayOfWeek = DayOfWeekId.Tue;
        WalksIn(state, NpcId.Nadia, 18, x => x < 3.5f);
        Assert.Equal((MusicRoom.ByTheRug.Zone, MusicRoom.ByTheRug.X, MusicRoom.ByTheRug.Y), Place(state, NpcId.Nadia));
        WalksOut(state, NpcId.Nadia, 21, x => x < 3.5f);
    }

    [Fact]
    public void MsMercerSpendsHerWeekendsInTheGarden()
    {
        var state = At(ZoneId.SchoolGarden, 12f, 5f);
        CaseBoard.GetMilestone(state.CaseBoard, MilestoneId.CaughtCheating)!.Completed = true;
        state.Clock.DayOfWeek = DayOfWeekId.Sat;
        WalksIn(state, NpcId.MsMercer, 9, x => x > 20.5f);
        Assert.Equal((SchoolGarden.TendingTheBeds.Zone, SchoolGarden.TendingTheBeds.X, SchoolGarden.TendingTheBeds.Y), Place(state, NpcId.MsMercer));
        WalksOut(state, NpcId.MsMercer, 17, x => x > 20.5f);
    }

    [Fact]
    public void ThePlaytestMenuGoesToEachPlaceButNotOutOfAFight()
    {
        var state = At(ZoneId.DormRoom, 4.5f, 5.8f);
        foreach (var id in CampusPlaces.Zones)
        {
            CampusPlaces.Go(state, id);
            var player = state.LocalPlayer;
            Assert.Equal(id, player.Zone);
            Hold(state, new RpgInputState(HotbarSelect: -1), 2f);
            Assert.True(player.Zone == id, $"{id} was left again at once");
            var zone = WillowCreekWorld.GetZone(id);
            Assert.False(ZoneCollision.FeetBlocked(zone, player.WorldX, player.WorldY, ZoneCollision.GetColliders(zone, state)));
        }
        CombatSystem.StartEncounter(state, CombatEncounterId.EarlyBullyAmbush, 0);
        Assert.False(CampusPlaces.CanGo(state));
        Assert.Throws<InvalidOperationException>(() => CampusPlaces.Go(state, ZoneId.DormRoom));
    }

    [Fact]
    public void EverythingInBothRoomsHasSomethingToSay()
    {
        foreach (var id in new[] { ZoneId.SchoolGarden, ZoneId.MusicRoom })
        {
            var zone = WillowCreekWorld.GetZone(id);
            foreach (var prop in zone.Props.Where(p => p.Interactive && p.Kind is not (PropKind.TrainingBench or PropKind.WaterBarrel or PropKind.BrassPump or PropKind.HayTrough or PropKind.SeedCrate)))
            {
                var state = At(id, 0f, 0f);
                if (prop.Tiers is { } tiers) CampusUpgrades.SetTier(state, tiers.Upgrade, tiers.From);
                Stand(state, zone, prop);
                Hold(state, new RpgInputState(InteractPressed: true, HotbarSelect: -1), Dt);
                var said = SchoolLifeSystems.GetSession(state, 0)?.Songs?.Note ?? RpgSimulation.GetDialogue(state, 0)?.Pages[0];
                Assert.True(said?.Length > 20, $"{prop.Id} says nothing");
            }
        }
    }

    private static void Stand(GameState state, ZoneDefinition zone, ZoneProp prop)
    {
        var colliders = ZoneCollision.GetColliders(zone, state);
        for (var y = prop.TileY - 1f; y < prop.TileY + prop.TileH + 1f; y += 0.25f)
        {
            for (var x = prop.TileX - 1f; x < prop.TileX + prop.TileW + 1f; x += 0.25f)
            {
                foreach (var facing in Enum.GetValues<Direction>())
                {
                    if (ZoneCollision.FeetBlocked(zone, x, y, colliders)) continue;
                    (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY, state.LocalPlayer.Facing) = (x, y, facing);
                    if (RpgSimulation.FindNearbyInteractable(state, 0)?.PropId == prop.Id) return;
                }
            }
        }
        throw new InvalidOperationException($"{prop.Id} can't be chosen from anywhere.");
    }

    private static GameState AtHour(GameState state, int hour)
    {
        state.Clock.MinuteOfDay = hour * 60;
        return state;
    }

    private static (ZoneId, float, float) Place(GameState state, NpcId id) => state.Npcs.Single(n => n.Id == id) is var npc ? (npc.Zone, npc.WorldX, npc.WorldY) : default;

    private static void WalksIn(GameState state, NpcId id, int hour, Func<float, bool> byTheDoor)
    {
        AtHour(state, hour).Clock.MinuteOfDay -= 1;
        RpgSimulation.RefreshNpcSchedules(state);
        var here = state.LocalPlayer.Zone;
        Assert.NotEqual(here, Place(state, id).Item1);
        var npc = state.Npcs.Single(n => n.Id == id);
        Hold(state, new RpgInputState(HotbarSelect: -1), 40f, () => npc.Zone == here);
        Assert.True(npc.Zone == here && byTheDoor(npc.WorldX), $"{id} appeared at ({npc.WorldX}, {npc.WorldY}) instead of at the door");
        Hold(state, new RpgInputState(HotbarSelect: -1), 30f, () => npc.WalkSeconds == 0f);
    }

    private static void WalksOut(GameState state, NpcId id, int hour, Func<float, bool> byTheDoor)
    {
        AtHour(state, hour).Clock.MinuteOfDay -= 1;
        var here = state.LocalPlayer.Zone;
        var npc = state.Npcs.Single(n => n.Id == id);
        var last = npc.WorldX;
        Hold(state, new RpgInputState(HotbarSelect: -1), 40f, () =>
        {
            if (npc.Zone != here) return true;
            last = npc.WorldX;
            return false;
        });
        Assert.True(npc.Zone != here && byTheDoor(last), $"{id} vanished at x {last}");
    }
}
