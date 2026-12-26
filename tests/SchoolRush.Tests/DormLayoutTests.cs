using System.Text.Json.Nodes;
using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class DormLayoutTests
{
    private static readonly ZoneDefinition Dorm = WillowCreekWorld.GetZone(ZoneId.DormRoom);

    private static GameState NewRoom() => RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);

    private static ZoneProp Prop(GameState state, string id) => PropLayout.For(Dorm, state).Single(p => p.Id == id);

    private static void AssertRoomWorks(GameState state, string when)
    {
        var colliders = ZoneCollision.GetColliders(Dorm, state);
        var door = Dorm.Portals[0];
        var reach = ZoneCollision.Distances(Dorm, ZoneCollision.NavGrid(Dorm, colliders), (door.TileX, door.TileY));
        Assert.True(reach[(int)Dorm.DefaultSpawnX, (int)WorldGeometry.FootY(Dorm.DefaultSpawnY)] >= 0, $"{when}: the door is cut off");
        foreach (var prop in PropLayout.For(Dorm, state).Where(p => p.Interactive))
            Assert.True(DormCustomization.CanBeUsed(prop, reach), $"{when}: can't get to {prop.Id}");
        foreach (var player in state.Players.Where(p => p.Zone == ZoneId.DormRoom))
            Assert.False(ZoneCollision.FeetBlocked(Dorm, player.WorldX, player.WorldY, colliders), $"{when}: a player is stuck inside furniture");
        var props = PropLayout.For(Dorm, state);
        foreach (var a in props)
        {
            foreach (var b in props)
            {
                if (ReferenceEquals(a, b) || (a.Definition.Mount == PropMount.Flat) != (b.Definition.Mount == PropMount.Flat)) continue;
                Assert.False(a.Footprint.Intersects(b.Footprint), $"{when}: {a.Id} overlaps {b.Id}");
            }
        }
    }

    [Fact]
    public void TurningFurnitureTurnsItsArtFootprintAndSolidBoxTogether()
    {
        var state = NewRoom();
        var front = Prop(state, "dorm_wardrobe");
        Assert.True(DormCustomization.TryTurnPlacement(state, "starter_wardrobe", out var message), message);

        var side = Prop(state, "dorm_wardrobe");
        Assert.Equal(Direction.W, side.Facing);
        Assert.Equal((2, 1), (front.TileW, front.TileH));
        Assert.Equal((1, 2), (side.TileW, side.TileH));
        Assert.NotEqual(front.View.Parts[0].Sprite, side.View.Parts[0].Sprite);

        var colliders = ZoneCollision.GetColliders(Dorm, state);
        Assert.Contains(side.Colliders.Single(), colliders);
        Assert.DoesNotContain(front.Colliders.Single(), colliders);
        AssertRoomWorks(state, "after turning the wardrobe");
    }

    [Fact]
    public void BuiltInFurnitureMovesAndIsUsedWhereItNowStands()
    {
        var state = NewRoom();
        Assert.True(DormCustomization.TryMovePlacement(state, "starter_stash", 8, 8, Direction.N, out var message), message);
        var trunk = Prop(state, "dorm_stash");
        Assert.Equal((8, 8, Direction.N), (trunk.TileX, trunk.TileY, trunk.Facing));

        var player = state.LocalPlayer;
        (player.Zone, player.WorldX, player.WorldY) = (ZoneId.DormRoom, trunk.CenterX, trunk.TileY - 0.8f);
        Assert.True(RpgSimulation.FindNearbyInteractable(state, 0)?.PropId == "dorm_stash", "the trunk should be usable where it stands");
        (player.WorldX, player.WorldY) = (3f, 5.6f);
        Assert.False(RpgSimulation.FindNearbyInteractable(state, 0)?.PropId == "dorm_stash", "the trunk should not be usable from its old spot");
    }

    [Fact]
    public void BuiltInFurnitureCannotBeRemovedButExtrasCan()
    {
        var state = NewRoom();
        Assert.False(DormCustomization.RemovePlacement(state, "starter_bed"));
        Assert.True(DormCustomization.TryPlaceItem(state, PropKind.DormLamp, 6, 4, out _));
        var lamp = DormCustomization.PlacementAt(state, 6, 4)!;
        Assert.True(DormCustomization.RemovePlacement(state, lamp.Id));
        Assert.True(DormCustomization.PlacementAt(state, 6, 4) == null);
        Assert.Equal(7, state.DormDecor.Count);
    }

    [Fact]
    public void WallItemsOnlyHangOnFreeWallAndFaceTheRoom()
    {
        var state = NewRoom();
        Assert.False(DormCustomization.CanPlaceAt(state, PropKind.DormPoster, 6, 1, out _), "over the window");
        Assert.False(DormCustomization.CanPlaceAt(state, PropKind.DormPoster, 9, 1, out _), "over the corkboard");
        Assert.False(DormCustomization.CanPlaceAt(state, PropKind.DormPoster, 15, 5, out _), "over the door");
        Assert.False(DormCustomization.CanPlaceAt(state, PropKind.DormPoster, 6, 5, out _), "in mid-air");

        Assert.True(DormCustomization.TryPlaceItem(state, PropKind.DormPoster, 0, 6, out var message, null, Direction.S), message);
        Assert.Equal(Direction.E, DormCustomization.PlacementAt(state, 0, 6)!.Facing);
        Assert.True(DormCustomization.TryPlaceItem(state, PropKind.DormPoster, 15, 3, out message), message);
        Assert.Equal(Direction.W, DormCustomization.PlacementAt(state, 15, 3)!.Facing);
    }

    [Fact]
    public void FurnitureCannotLandOnSomeoneOrShutThemIn()
    {
        var state = NewRoom();
        var player = state.LocalPlayer;
        (player.Zone, player.WorldX, player.WorldY) = (ZoneId.DormRoom, 8.5f, 8.0f);
        Assert.False(DormCustomization.CanPlaceAt(state, PropKind.StudyDesk, 8, 8, out var reason));
        Assert.Equal("Someone is standing there.", reason);

        foreach (var (x, y) in new[] { (7, 8), (9, 8), (8, 7) })
            Assert.True(DormCustomization.TryPlaceItem(state, PropKind.PunchingBag, x, y, out var message), message);
        Assert.False(DormCustomization.CanPlaceAt(state, PropKind.PunchingBag, 8, 9, out reason), "closing the last way out should be refused");
        Assert.Equal("That would shut someone in.", reason);
        AssertRoomWorks(state, "after trying to box the player in");
    }

    [Fact]
    public void RandomRearrangingNeverBreaksTheRoom()
    {
        var random = new Random(1204);
        var state = NewRoom();
        state.Dorm.OwnedDecorIds = [.. DormCustomization.PlaceableSpecs.Select(s => s.ItemId)];
        var done = 0;
        for (var i = 0; i < 1500; i++)
        {
            int x = random.Next(0, 16), y = random.Next(1, 11);
            var facing = (Direction)random.Next(0, 4);
            var item = state.DormDecor[random.Next(state.DormDecor.Count)];
            var spec = DormCustomization.PlaceableSpecs[random.Next(DormCustomization.PlaceableSpecs.Count)];
            var changed = random.Next(8) switch
            {
                0 => DormCustomization.TryPlaceItem(state, spec.Kind, x, y, out _, null, facing),
                1 => DormCustomization.RemovePlacement(state, item.Id),
                2 or 3 => DormCustomization.TryTurnPlacement(state, item.Id, out _),
                _ => DormCustomization.TryMovePlacement(state, item.Id, x, y, facing, out _)
            };
            if (!changed) continue;
            done++;
            AssertRoomWorks(state, $"after change {i}");
        }
        Assert.True(done > 200, $"only {done} changes were accepted, so this checked too little");
    }

    [Fact]
    public void ArrangedRoomSurvivesSavingAndLoading()
    {
        var state = NewRoom();
        Assert.True(DormCustomization.TryMovePlacement(state, "starter_wardrobe", 9, 3, Direction.E, out var message), message);
        Assert.True(DormCustomization.TryPlaceItem(state, PropKind.StudyDesk, 6, 8, out message, null, Direction.N), message);

        var loaded = SaveSystem.Deserialize(SaveSystem.Serialize(state))!;
        Assert.Equal(
            state.DormDecor.Select(d => (d.Id, d.Kind, d.TileX, d.TileY, d.Facing)).ToList(),
            loaded.DormDecor.Select(d => (d.Id, d.Kind, d.TileX, d.TileY, d.Facing)).ToList());
    }

    [Fact]
    public void VersionOneSaveIsRefittedToTheNewRooms()
    {
        var state = NewRoom();
        state.Money = 321;
        var player = state.LocalPlayer;
        (player.Zone, player.WorldX, player.WorldY) = (ZoneId.DormRoom, 3.0f, 4.3f);
        var json = JsonNode.Parse(SaveSystem.Serialize(state))!;
        json["saveVersion"] = 1;
        json["dormDecor"] = JsonNode.Parse("""
            [
              { "id": "starter_bed", "kind": "bed", "tileX": 2, "tileY": 2, "facing": "s" },
              { "id": "starter_desk", "kind": "studyDesk", "tileX": 5, "tileY": 2, "facing": "s" },
              { "id": "starter_corkboard", "kind": "clueCorkboard", "tileX": 8, "tileY": 2, "facing": "s" },
              { "id": "custom_dormposter_0", "kind": "dormPoster", "tileX": 11, "tileY": 6, "facing": "s" },
              { "id": "custom_dormlamp_1", "kind": "dormLamp", "tileX": 3, "tileY": 4, "facing": "s" },
              { "id": "custom_dormrug_2", "kind": "dormRug", "tileX": 9, "tileY": 6, "facing": "s" }
            ]
            """);
        foreach (var npc in json["npcs"]!.AsArray()) npc!.AsObject().Remove("seated");

        var loaded = SaveSystem.Deserialize(json.ToJsonString())!;
        Assert.Equal(321, loaded.Money);
        Assert.Equal(Constants.SaveSchemaVersion, loaded.SaveVersion);
        Assert.Equal(10, loaded.DormDecor.Count);
        var cork = loaded.DormDecor.Single(d => d.Id == "starter_corkboard");
        Assert.Equal((8, 1), (cork.TileX, cork.TileY));
        Assert.Equal(PropMount.Wall, PropCatalog.Get(PropKind.DormPoster).Mount);
        var poster = Prop(loaded, "custom_dormposter_0");
        Assert.True(poster.TileY == 1 || poster.TileX is 0 or 15, "the poster should hang on a wall");
        var rug = Prop(loaded, "custom_dormrug_2");
        Assert.Equal((9, 6), (rug.TileX, rug.TileY));
        AssertRoomWorks(loaded, "after loading a version 1 save");
    }

    [Fact]
    public void GuestEditsGoThroughTheHostWhichChecksThem()
    {
        var host = RpgSimulation.CreateNewCampaign(MultiplayerMode.Host, "Sam", "Jules");
        host.GetPlayer(1).IsConnected = true;
        host.GetPlayer(1).Zone = ZoneId.DormRoom;
        var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");

        void Send(DormRequest request)
        {
            var arrived = Protocol.Decode(Protocol.Encode(new NetMessage { Type = "dorm_request", PlayerId = 1, Dorm = request }))!;
            DormCustomization.Apply(host, 1, arrived.Dorm!);
            var reply = Protocol.Decode(Protocol.Encode(new NetMessage { Type = "state_snapshot", Snapshot = RpgSnapshot.Pack(host) }))!;
            reply.Snapshot!.ApplyToGuest(guest);
        }

        Send(new DormRequest { Action = DormAction.OpenEditor });
        var session = SchoolLifeSystems.GetSession(guest, 1);
        Assert.Equal(ActivityKind.DormEditor, session?.Kind);
        session!.DormCursorX = 9;
        session.DormHeldId = "starter_desk";

        Send(new DormRequest { Action = DormAction.Move, PlacementId = "starter_desk", TileX = 9, TileY = 3, Facing = Direction.N });
        var desk = Prop(host, "dorm_desk");
        Assert.Equal((9, 3, Direction.N), (desk.TileX, desk.TileY, desk.Facing));
        Assert.Equal((9, 3), (Prop(guest, "dorm_desk").TileX, Prop(guest, "dorm_desk").TileY));
        Assert.Equal(9, SchoolLifeSystems.GetSession(guest, 1)?.DormCursorX);
        Assert.True(SchoolLifeSystems.GetSession(guest, 1)?.DormHeldId == "starter_desk", "the carried item should stay with the guest");

        Send(new DormRequest { Action = DormAction.Move, PlacementId = "starter_desk", TileX = 13, TileY = 5, Facing = Direction.N });
        Assert.Equal((9, 3), (Prop(host, "dorm_desk").TileX, Prop(host, "dorm_desk").TileY));

        Send(new DormRequest { Action = DormAction.CloseEditor });
        Assert.True(SchoolLifeSystems.GetSession(guest, 1) == null, "the host closed the editor");

        host.GetPlayer(1).Zone = ZoneId.Courtyard;
        Send(new DormRequest { Action = DormAction.Turn, PlacementId = "starter_bed" });
        Assert.Equal(Direction.S, Prop(host, "dorm_bed").Facing);
    }

    [Fact]
    public void StarterFurnitureKeepsTheOldCozyRating()
    {
        Assert.Equal(2, DormCustomization.ComputeCozyRating(NewRoom()));
    }
}
