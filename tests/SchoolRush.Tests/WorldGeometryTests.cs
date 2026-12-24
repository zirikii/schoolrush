using System.Text.Json;
using SchoolRush.Core;

namespace SchoolRush.Tests;

public class WorldGeometryTests
{
    private const int T = WorldGeometry.Tile;
    private static readonly Direction[] Facings = [Direction.N, Direction.E, Direction.S, Direction.W];

    private static GameState PeriodState()
    {
        var state = Engine.CreateInitialGameState(new CreateGameOptions
        {
            PlayerName = "Ms. Harper",
            PlayerSubject = SubjectId.Math,
            ConnectionMode = ConnectionMode.Solo,
            Role = MultiplayerRole.Solo,
            PeriodDuration = 60
        });
        Simulation.ResetPositionsForPeriodStart(state, () => 0.5);
        state.ActiveEvent = null;
        return state;
    }

    private static List<WorldRect> FurnitureColliders(GameState state) =>
        state.Classrooms.SelectMany(room => room.Value.Furniture.Select(f =>
        {
            var w = Constants.LocalToWorld(room.Key, f.X, f.Y);
            return WorldGeometry.FurnitureCollider(f.Type, f.Facing, w.X, w.Y);
        })).ToList();

    [Fact]
    public void SeatAnchorsSitInsideTheDeskTileWithTheStandPointBehindTheChair()
    {
        var seat = WorldGeometry.Seat(3, 6, Direction.N);
        Assert.Equal(3.5f, seat.SeatX);
        Assert.Equal(6 + 31 / 32f, seat.SeatBase);
        Assert.Equal(6.5f, seat.DeskBase);
        Assert.Equal((3, 7), WorldCollision.FootTile(seat.StandX, seat.StandWorldY));

        foreach (var facing in Facings)
        {
            var s = WorldGeometry.Seat(3, 6, facing);
            Assert.InRange(s.SeatX, 3f, 4f);
            Assert.InRange(s.SeatBase, 6f, 7f);
            var (dx, dy) = Constants.DirectionVector(facing);
            // The student walks up from the chair side, the opposite of where they face.
            Assert.Equal((3 - dx, 6 - dy), WorldCollision.FootTile(s.StandX, s.StandWorldY));
            var desk = WorldGeometry.FurnitureCollider(FurnitureType.Desk, facing, 3, 6);
            Assert.False(desk.Intersects(WorldGeometry.FootBox(s.StandX, s.StandWorldY)));
        }
    }

    [Fact]
    public void SeatedCellBottomSitsOnTheChairBaseLine()
    {
        foreach (var facing in Facings)
        {
            var seat = WorldGeometry.Seat(5, 8, facing);
            var cell = WorldGeometry.ActorRect(seat.SeatX, seat.SeatWorldY);
            Assert.Equal((int)MathF.Round(seat.ChairBase * T), cell.Bottom);
            Assert.Equal(WorldGeometry.ChairRect(seat).Bottom, cell.Bottom);
            Assert.Equal((int)MathF.Round(seat.SeatX * T), cell.X + cell.W / 2);
        }
    }

    [Fact]
    public void SeatedStudentLayersBetweenChairBackAndDesk()
    {
        foreach (var facing in Facings)
        {
            var layers = WorldGeometry.SeatLayers(facing);
            Assert.Equal(3, layers.Length);
            Assert.Equal(SeatLayer.Student, layers[1]);
            Assert.Contains(SeatLayer.Chair, layers);
            Assert.Contains(SeatLayer.Desk, layers);
        }
        // Facing the camera: chair back first, then the student, then the desk in front.
        Assert.Equal([SeatLayer.Chair, SeatLayer.Student, SeatLayer.Desk], WorldGeometry.SeatLayers(Direction.S));
        // Facing the board: the desk is beyond the student and the chair back is nearest the camera.
        Assert.Equal([SeatLayer.Desk, SeatLayer.Student, SeatLayer.Chair], WorldGeometry.SeatLayers(Direction.N));
    }

    [Fact]
    public void SeatedBodyShowsAboveTheChairBackAndTheDeskHidesTheLapWhenFacingTheCamera()
    {
        var art = LoadArtBounds();
        var board = WorldGeometry.Seat(4, 6, Direction.N);
        var body = WorldGeometry.ActorBodyRect(board.SeatX, board.SeatWorldY, seated: true);
        var chairArt = ArtRect(art, "Chair", Direction.N, WorldGeometry.ChairRect(board));
        Assert.InRange(chairArt.Y, body.Y + 12, body.Bottom);

        var camera = WorldGeometry.Seat(4, 6, Direction.S);
        var frontBody = WorldGeometry.ActorBodyRect(camera.SeatX, camera.SeatWorldY, seated: true);
        var deskArt = ArtRect(art, "Desk", Direction.S, WorldGeometry.DeskRect(camera));
        Assert.True(deskArt.Y <= frontBody.Bottom + 2, $"desk top {deskArt.Y} should cover the lap at {frontBody.Bottom}");
        Assert.True(deskArt.Y > frontBody.Y + 16, "the head and chest stay visible above the desk");
    }

    [Fact]
    public void ActorsSortOnTheirFootLineAgainstFurnitureBaseLines()
    {
        var desk = WorldGeometry.FurnitureSortY(6);
        var behind = WorldGeometry.Seat(4, 5, Direction.N);
        Assert.True(WorldGeometry.ActorSortY(behind.StandWorldY - 1) < desk);
        var inFront = WorldGeometry.Seat(4, 6, Direction.N);
        Assert.True(WorldGeometry.ActorSortY(inFront.StandWorldY) > desk);
        Assert.Equal(WorldGeometry.ActorRect(4.5f, 6f).Bottom, (int)MathF.Round(WorldGeometry.ActorSortY(6f) * T));
    }

    [Fact]
    public void FurnitureCollidersMatchTheFurnitureArt()
    {
        var art = LoadArtBounds();
        foreach (var type in Enum.GetValues<FurnitureType>())
        {
            foreach (var facing in Facings)
            {
                var fp = WorldGeometry.FurnitureFootprint(type, facing);
                Assert.Equal(0, fp.X % 8);
                Assert.Equal(0, fp.Y % 8);
                Assert.Equal(0, fp.W % 8);
                Assert.Equal(0, fp.H % 8);
                Assert.Equal(T, fp.Y + fp.H);
                UiRect visible;
                if (type == FurnitureType.Desk)
                {
                    var seat = WorldGeometry.Seat(0, 0, facing);
                    visible = Union(ArtRect(art, "Desk", facing, WorldGeometry.DeskRect(seat)), ArtRect(art, "Chair", facing, WorldGeometry.ChairRect(seat)));
                }
                else
                {
                    visible = ArtRect(art, type.ToString(), facing, WorldGeometry.FurnitureRect(0, 0));
                }
                var label = $"{type} {facing}";
                Assert.True(Math.Abs(visible.Bottom - fp.Bottom) <= 2, $"{label}: base line {visible.Bottom} vs footprint {fp.Bottom}");
                Assert.True(fp.X >= visible.X - 2 && fp.Right <= visible.Right + 2, $"{label}: footprint {fp} outside art {visible}");
                Assert.True(fp.W * 2 >= visible.W, $"{label}: footprint {fp.W}px is too narrow for {visible.W}px of art");
            }
        }
    }

    [Fact]
    public void TeacherCannotWalkIntoADeskTile()
    {
        var state = PeriodState();
        var teacher = state.Teachers[RoomSide.Left];
        var desk = state.Classrooms[RoomSide.Left].Furniture.First(f => f.Type == FurnitureType.Desk && f.Y == 3 && f.X == 4);
        var w = Constants.LocalToWorld(RoomSide.Left, desk.X, desk.Y);
        var collider = WorldGeometry.FurnitureCollider(desk.Type, desk.Facing, w.X, w.Y);
        teacher.WorldX = w.X + 0.5f;
        teacher.WorldY = WorldGeometry.WorldYForFoot(w.Y + 1.6f);
        var events = new List<SimSoundEvent>();
        for (var i = 0; i < 40; i++)
        {
            Simulation.StepTeacherMovement(state, RoomSide.Left, new InputState { Up = true, DashPressed = i == 0 }, 1 / 30f, events);
            Assert.False(collider.Intersects(WorldGeometry.FootBox(teacher.WorldX, teacher.WorldY)), $"step {i}: teacher feet entered the desk");
        }
        Assert.InRange(WorldGeometry.FootY(teacher.WorldY), collider.Bottom, collider.Bottom + 0.3f);

        // Sliding sideways still works while pressed against the desk.
        var x = teacher.WorldX;
        for (var i = 0; i < 10; i++) Simulation.StepTeacherMovement(state, RoomSide.Left, new InputState { Up = true, Right = true }, 1 / 30f, events);
        Assert.True(teacher.WorldX > x + 0.5f);
    }

    [Fact]
    public void TeacherCollidesWithEveryFootprintInTheRoom()
    {
        var state = PeriodState();
        var colliders = WorldCollision.Colliders(state);
        var teacher = state.Teachers[RoomSide.Right];
        var events = new List<SimSoundEvent>();
        var inputs = new[]
        {
            new InputState { Up = true }, new InputState { Left = true }, new InputState { Down = true },
            new InputState { Right = true }, new InputState { Up = true, Left = true }, new InputState { Down = true, Right = true }
        };
        for (var i = 0; i < 600; i++)
        {
            Simulation.StepTeacherMovement(state, RoomSide.Right, inputs[i / 25 % inputs.Length], 1 / 20f, events);
            Assert.False(WorldCollision.FeetBlocked(teacher.WorldX, teacher.WorldY, colliders), $"step {i}: teacher feet overlap a footprint at {teacher.WorldX},{teacher.WorldY}");
        }
    }

    [Fact]
    public void WallsDoorwaysAndLockersShapeTheWalkableGrid()
    {
        var state = PeriodState();
        var grid = WorldCollision.NavGrid(WorldCollision.Colliders(state));
        foreach (var door in Constants.Doorways.Values)
        {
            for (var y = door.MinY; y <= door.MaxY; y++)
            {
                Assert.True(grid[door.WallX, y], $"doorway {door.WallX},{y}");
                Assert.True(grid[door.WallX == 9 ? 10 : 13, y], "lockers must not block a doorway");
            }
        }
        Assert.False(grid[9, 10]);
        Assert.False(grid[14, 12]);
        Assert.False(grid[11, 1]);
        foreach (var (x, y) in WorldCollision.LockerTiles) Assert.False(grid[x, y], $"locker {x},{y}");
        foreach (var f in state.Classrooms[RoomSide.Left].Furniture)
        {
            var w = Constants.LocalToWorld(RoomSide.Left, f.X, f.Y);
            Assert.False(grid[w.X, w.Y], $"{f.Type} at {w.X},{w.Y}");
        }
    }

    [Fact]
    public void StudentsPathAroundFurnitureToTheirChairsAndSitDownSmoothly()
    {
        var state = PeriodState();
        var colliders = WorldCollision.Colliders(state);
        var previous = state.Students.ToDictionary(s => s.Id, s => (s.WorldX, s.WorldY, s.SeatBlend));
        const float dt = 1 / 30f;
        for (var step = 0; step < 30 * 14 && state.Students.Any(s => s.SeatBlend < 1); step++)
        {
            Simulation.StepPeriodSimulation(state, dt, () => 0.99);
            foreach (var stu in state.Students)
            {
                var before = previous[stu.Id];
                var jump = MathF.Sqrt((stu.WorldX - before.WorldX) * (stu.WorldX - before.WorldX) + (stu.WorldY - before.WorldY) * (stu.WorldY - before.WorldY));
                Assert.True(jump <= 0.4f, $"{stu.Name} popped {jump} tiles at step {step}");
                if (stu.SeatDeskId == null)
                    Assert.False(WorldCollision.FeetBlocked(stu.WorldX, stu.WorldY, colliders), $"{stu.Name} walked through a footprint at {stu.WorldX},{stu.WorldY}");
                Assert.True(stu.SeatBlend >= before.SeatBlend, $"{stu.Name} seat blend went backwards while sitting");
                previous[stu.Id] = (stu.WorldX, stu.WorldY, stu.SeatBlend);
            }
        }
        foreach (var stu in state.Students)
        {
            Assert.True(stu.Seated, $"{stu.Name} never reached a chair: at {stu.WorldX},{stu.WorldY} target {stu.TargetX},{stu.TargetY} desk {stu.DeskId} side {stu.RoomSide}");
            Assert.Equal(1f, stu.SeatBlend);
            var desk = state.Classrooms[stu.RoomSide].Furniture.First(f => f.Id == stu.DeskId);
            var w = Constants.LocalToWorld(stu.RoomSide, desk.X, desk.Y);
            var seat = WorldGeometry.Seat(w.X, w.Y, desk.Facing);
            Assert.Equal(seat.SeatX, stu.WorldX, 3);
            Assert.Equal(seat.SeatWorldY, stu.WorldY, 3);
            Assert.Equal(desk.Facing, stu.Facing);
        }
    }

    [Fact]
    public void StudentsStandUpBeforeWalkingOutAtRotation()
    {
        var state = PeriodState();
        for (var step = 0; step < 30 * 14 && state.Students.Any(s => s.SeatBlend < 1); step++)
            Simulation.StepPeriodSimulation(state, 1 / 30f, () => 0.99);
        var seats = state.Students.ToDictionary(s => s.Id, s => (s.WorldX, s.WorldY));
        Simulation.TriggerHallwayRotation(state, () => 0.5);
        const float dt = 1 / 30f;
        var standFrames = (int)MathF.Ceiling(Simulation.SitSeconds / dt);
        for (var step = 0; step < standFrames + 2; step++)
        {
            Simulation.StepRotationAnimation(state, dt);
            foreach (var stu in state.Students)
            {
                var expected = Math.Max(0, 1 - (step + 1) * dt / Simulation.SitSeconds);
                Assert.Equal(expected, stu.SeatBlend, 3);
                if (stu.SeatBlend > 0) Assert.Equal(stu.SeatFacing, stu.Facing);
            }
        }
        foreach (var stu in state.Students)
        {
            Assert.True(stu.SeatDeskId == null, $"{stu.Name} is still marked as in a chair");
            var moved = MathF.Abs(stu.WorldX - seats[stu.Id].WorldX) + MathF.Abs(stu.WorldY - seats[stu.Id].WorldY);
            Assert.True(moved < 1.2f, $"{stu.Name} left the chair before standing up");
        }
    }

    [Fact]
    public void HitTestingFollowsTheVisibleBody()
    {
        var seat = WorldGeometry.Seat(4, 6, Direction.N);
        var head = (X: seat.SeatX, Y: seat.SeatBase - 40f / T);
        Assert.True(WorldGeometry.ActorHit(seat.SeatX, seat.SeatWorldY, true, head.X, head.Y));
        var chairLegs = (X: seat.SeatX, Y: seat.SeatBase - 4f / T);
        Assert.False(WorldGeometry.ActorHit(seat.SeatX, seat.SeatWorldY, true, chairLegs.X, chairLegs.Y));
        Assert.False(WorldGeometry.ActorHit(seat.SeatX, seat.SeatWorldY, true, seat.SeatX, seat.SeatBase - 56f / T));

        var standing = (X: 12f, Y: 8f);
        var foot = WorldGeometry.FootY(standing.Y);
        Assert.True(WorldGeometry.ActorHit(standing.X, standing.Y, false, standing.X, foot - 2f / T));
        Assert.True(WorldGeometry.ActorHit(standing.X, standing.Y, false, standing.X, foot - 50f / T));
        Assert.False(WorldGeometry.ActorHit(standing.X, standing.Y, false, standing.X, foot - 58f / T));
        Assert.False(WorldGeometry.ActorHit(standing.X, standing.Y, false, standing.X + 0.45f, foot - 0.5f));
    }

    private static UiRect ArtRect(Dictionary<(string, Direction), UiRect> art, string type, Direction facing, UiRect cell)
    {
        var a = art[(type, facing)];
        return new UiRect(cell.X + a.X, cell.Y + a.Y, a.W, a.H);
    }

    private static UiRect Union(UiRect a, UiRect b)
    {
        var x = Math.Min(a.X, b.X);
        var y = Math.Min(a.Y, b.Y);
        return new UiRect(x, y, Math.Max(a.Right, b.Right) - x, Math.Max(a.Bottom, b.Bottom) - y);
    }

    private static Dictionary<(string, Direction), UiRect> LoadArtBounds()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "SchoolRush.sln"))) dir = dir.Parent;
        Assert.True(dir != null, "repository root not found");
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir!.FullName, "src", "SchoolRush", "Content", "art-bounds.json")));
        var result = new Dictionary<(string, Direction), UiRect>();
        foreach (var e in doc.RootElement.GetProperty("furniture").EnumerateArray())
        {
            var facing = Enum.Parse<Direction>(e.GetProperty("facing").GetString()!);
            result[(e.GetProperty("type").GetString()!, facing)] = new UiRect(
                e.GetProperty("x").GetInt32(), e.GetProperty("y").GetInt32(), e.GetProperty("w").GetInt32(), e.GetProperty("h").GetInt32());
        }
        return result;
    }
}
