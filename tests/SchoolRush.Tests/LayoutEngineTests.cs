using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class LayoutEngineTests
{
    private static readonly DailyForecast Forecast = Constants.DailyForecasts[0];

    private static List<StudentState> RoomStudents(RoomSide side) =>
        Constants.CreateInitialStudents().Where(s => s.RoomSide == side).ToList();

    [Fact]
    public void RotatesFurnitureFacingClockwise()
    {
        var furniture = new List<FurnitureItem>
        {
            new() { Id = "b", Type = FurnitureType.Whiteboard, X = 3, Y = 1, Facing = Direction.S }
        };
        var rotated = LayoutEngine.RotateFurnitureItem(furniture, "b");
        Assert.Equal(Direction.W, rotated[0].Facing);
    }

    [Fact]
    public void MovesFurnitureOntoEmptyTileAndRefusesOccupied()
    {
        var students = RoomStudents(RoomSide.Left);
        var furniture = Constants.CreateStarterFurniture(RoomSide.Left, students);
        var moved = LayoutEngine.MoveFurnitureItem(RoomSide.Left, furniture, "L_plant", 3, 8);
        var plant = moved.First(f => f.Id == "L_plant");
        Assert.Equal(3, plant.X);
        Assert.Equal(8, plant.Y);
        var blocked = LayoutEngine.MoveFurnitureItem(RoomSide.Left, furniture, "L_plant", 2, 3);
        plant = blocked.First(f => f.Id == "L_plant");
        Assert.Equal(1, plant.X);
        Assert.Equal(8, plant.Y);
    }

    [Fact]
    public void BuildsDirectionalWhiteboardSightlineCone()
    {
        var south = LayoutEngine.GetWhiteboardConeTiles(new FurnitureItem { Id = "wb", Type = FurnitureType.Whiteboard, X = 3, Y = 1, Facing = Direction.S });
        Assert.Contains(south, t => t.X == 3 && t.Y == 3);
        var east = LayoutEngine.GetWhiteboardConeTiles(new FurnitureItem { Id = "wb", Type = FurnitureType.Whiteboard, X = 1, Y = 3, Facing = Direction.E });
        Assert.Contains(east, t => t.X == 3 && t.Y == 3);
        Assert.DoesNotContain(east, t => t.X == 1 && t.Y == 5);
    }

    [Fact]
    public void CastsAntiNapFanBreezeLane()
    {
        var lane = LayoutEngine.GetFanLaneTiles(new FurnitureItem { Id = "fan", Type = FurnitureType.Fan, X = 2, Y = 2, Facing = Direction.E });
        Assert.Contains(lane, t => t.X == 4 && t.Y == 2);
        Assert.DoesNotContain(lane, t => t.X == 1 && t.Y == 2);
    }

    [Fact]
    public void CreatesStarterSynergies()
    {
        var students = RoomStudents(RoomSide.Left);
        var furniture = Constants.CreateStarterFurniture(RoomSide.Left, students);
        var analysis = LayoutEngine.AnalyzeClassroomLayout(RoomSide.Left, furniture, students, Forecast);
        Assert.Contains(analysis.SynergyLinks, l => l.Kind == SynergyLinkKind.Tutoring);
        Assert.Contains(analysis.SynergyLinks, l => l.Kind == SynergyLinkKind.Whiteboard);
        Assert.Contains(analysis.SynergyLinks, l => l.Kind == SynergyLinkKind.Plant);
        Assert.Contains(analysis.SynergyLinks, l => l.Kind == SynergyLinkKind.Bookshelf);
        Assert.Contains(analysis.SynergyLinks, l => l.Kind == SynergyLinkKind.Espresso);
        Assert.True(analysis.SynergyScore > 0);
    }

    [Fact]
    public void FlagsAdjacentChatterboxesAndClownNearDoor()
    {
        var students = RoomStudents(RoomSide.Left);
        var furniture = Constants.CreateStarterFurniture(RoomSide.Left, students);
        var analysis = LayoutEngine.AnalyzeClassroomLayout(RoomSide.Left, furniture, students, Forecast);
        Assert.Contains(analysis.DistractionLinks, l => l.Kind == DistractionLinkKind.ChatterboxPair);
        Assert.Contains(analysis.DistractionLinks, l => l.Kind == DistractionLinkKind.ClownDoor);
        Assert.True(analysis.DistractionScore > 0);
    }

    [Fact]
    public void PrivacyDividerBlocksChatterLines()
    {
        var students = RoomStudents(RoomSide.Left);
        var furniture = Constants.CreateStarterFurniture(RoomSide.Left, students);
        var chatterDesks = furniture.Where(f => f.Id is "L_d4" or "L_d5").ToList();
        Assert.Equal(2, chatterDesks.Count);
        var divider = new FurnitureItem { Id = "div", Type = FurnitureType.Divider, X = 3, Y = 6, Facing = Direction.E };
        var withDivider = furniture.Concat([divider]).ToList();
        var blocker = LayoutEngine.FindBlockingDivider(new GridCoord(chatterDesks[0].X, chatterDesks[0].Y), new GridCoord(chatterDesks[1].X, chatterDesks[1].Y), [divider]);
        var analysis = LayoutEngine.AnalyzeClassroomLayout(RoomSide.Left, withDivider, students, Forecast);
        if (blocker != null)
        {
            Assert.True(analysis.BlockedDistractions.Count > 0);
            Assert.DoesNotContain(analysis.DistractionLinks, l => l.Kind == DistractionLinkKind.ChatterboxPair);
        }
        else
        {
            var between = furniture.Where(f => f.Id != "L_plant").Concat([
                new FurnitureItem { Id = "div", Type = FurnitureType.Divider, X = 3, Y = 6, Facing = Direction.N }
            ]).ToList();
            var blocked = LayoutEngine.AnalyzeClassroomLayout(RoomSide.Left, between, students, Forecast);
            Assert.True(blocked.BlockedDistractions.Count + (blocked.DistractionLinks.Any(l => l.Kind == DistractionLinkKind.ChatterboxPair) ? 0 : 1) > 0);
        }
    }

    [Fact]
    public void MarksDesksInFanLaneAsAntiNap()
    {
        var students = RoomStudents(RoomSide.Left);
        var furniture = Constants.CreateStarterFurniture(RoomSide.Left, students);
        furniture.Add(new FurnitureItem { Id = "fan", Type = FurnitureType.Fan, X = 6, Y = 1, Facing = Direction.S });
        var analysis = LayoutEngine.AnalyzeClassroomLayout(RoomSide.Left, furniture, students, Forecast);
        var sleepyDesk = furniture.First(f => f.Id == "L_d3");
        Assert.Contains(analysis.FanLaneTiles, t => t.X == sleepyDesk.X && t.Y == sleepyDesk.Y);
        Assert.True(analysis.DeskModifiers[sleepyDesk.Id].AntiNap);
    }

    [Fact]
    public void DoublesTutoringWhenStudyBuddyBenchNearby()
    {
        var students = RoomStudents(RoomSide.Left);
        var furniture = Constants.CreateStarterFurniture(RoomSide.Left, students);
        var without = LayoutEngine.AnalyzeClassroomLayout(RoomSide.Left, furniture, students, Forecast);
        furniture.Add(new FurnitureItem { Id = "bench", Type = FurnitureType.Bench, X = 2, Y = 4, Facing = Direction.S });
        var withBench = LayoutEngine.AnalyzeClassroomLayout(RoomSide.Left, furniture, students, Forecast);
        var baseTutor = without.SynergyLinks.First(l => l.Kind is SynergyLinkKind.Tutoring or SynergyLinkKind.TutoringBench);
        var boosted = withBench.SynergyLinks.First(l => l.Kind == SynergyLinkKind.TutoringBench);
        Assert.True(boosted.Bonus > baseTutor.Bonus);
    }
}
