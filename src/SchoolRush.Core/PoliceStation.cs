namespace SchoolRush.Core;

/// <summary>
/// Chief Vance's end of the police station: her desk under the sign, evidence along the walls and one door. The floor
/// between the desk and the door is clear, because everybody in the scene there walks across it.
/// </summary>
public static class PoliceStation
{
    /// <summary>Behind the Chief's desk, and the way round it to whoever stands in front.</summary>
    public static readonly ScenePoint BehindTheDesk = new(7f, 3.5f);
    public static readonly ScenePoint[] RoundTheDesk = [new(4.9f, 3.6f), new(4.9f, 6.3f), new(7.4f, 6.3f)];

    public static readonly ScenePoint InFrontOfTheDesk = new(7f, 6.1f);
    public static readonly ScenePoint Doorway = new(18.2f, 6.9f);

    /// <summary>On the rug, side by side, where the Chief can look the players up and down.</summary>
    public static readonly ScenePoint OnTheRug = new(10f, 6.3f);
    public static readonly ScenePoint OnTheRugToo = new(12.6f, 6.6f);

    public static ZoneDefinition BuildZone()
    {
        const int w = 20, h = 12;
        var tiles = WillowCreekWorld.FillGrid(w, h, ZoneTileKind.ClassroomPlank, ZoneTileKind.IndoorWall, ZoneTileKind.IndoorWainscot);
        WillowCreekWorld.PaintRect(tiles, w, 6, 5, 8, 3, ZoneTileKind.DormRug);

        return new ZoneDefinition
        {
            Id = ZoneId.PoliceStation,
            DisplayName = "Willow Creek Police",
            Subtitle = "The Chief will see you now",
            Width = w,
            Height = h,
            IsIndoor = true,
            DefaultSpawnX = OnTheRug.X,
            DefaultSpawnY = OnTheRug.Y,
            Tiles = tiles,
            Props =
            [
                Fitting("station_desk", PropKind.StudyDesk, 6, 4) with { Tier = 3 },
                Fitting("station_case_board", PropKind.ClueCorkboard, 5, 1),
                Fitting("station_notices", PropKind.NoticeBoard, 13, 1),
                Fitting("station_files", PropKind.Wardrobe, 1, 2),
                Fitting("station_trophies", PropKind.TrophyCase, 9, 2),
                Fitting("station_lockers", PropKind.StudentLockers, 18, 3, Direction.W),
                Fitting("station_lost_property", PropKind.SecretStash, 2, 6),
                Fitting("station_second_desk", PropKind.TeacherPodium, 2, 8),
                Fitting("station_plant", PropKind.FlowerPlanter, 18, 9),
                Fitting("station_door", PropKind.SideDoor, 19, 6, Direction.W)
            ]
        };

        static ZoneProp Fitting(string id, PropKind kind, int tileX, int tileY, Direction facing = Direction.S) =>
            new() { Id = id, Kind = kind, TileX = tileX, TileY = tileY, Facing = facing, Interactive = false };
    }
}
