namespace SchoolRush.Core;

/// <summary>
/// The spare classroom at the east end of the hallway. The stage has the light at the far end, the audience faces it from
/// the south, and the corner by the door is for practising.
/// </summary>
public static class MusicRoom
{
    public static readonly WorldRect Stage = new(10f, 2f, 7f, 4f);

    /// <summary>Behind the microphone, looking out at the seats.</summary>
    public static readonly NpcPlacement OnStage = new(ZoneId.MusicRoom, 13.5f, 3.2f, Direction.S);

    /// <summary>By the practice rug, listening to whoever is on the stool.</summary>
    public static readonly NpcPlacement ByTheRug = new(ZoneId.MusicRoom, 7.2f, 8.4f, Direction.W);

    /// <summary>Julian's morning, over the sheet music at the top of the practice rug.</summary>
    public static readonly NpcPlacement PracticeCorner = new(ZoneId.MusicRoom, 5.6f, 8.2f, Direction.S);

    /// <summary>Julian's afternoon, tuning beside the microphone.</summary>
    public static readonly NpcPlacement TuningOnStage = new(ZoneId.MusicRoom, 12.2f, 3.8f, Direction.S);

    /// <summary>Three rows, with a clear aisle up the middle and room to walk along every row.</summary>
    private static readonly int[] SeatRows = [7, 9, 11];
    private static readonly int[] SeatColumns = [9, 10, 11, 14, 15, 16];

    /// <summary>Every seat in the audience, front row first.</summary>
    public static readonly IReadOnlyList<NpcPlacement> Seats =
    [
        .. from y in SeatRows from x in SeatColumns
           let seat = WillowCreekWorld.ChairSeat(x, y)
           select new NpcPlacement(ZoneId.MusicRoom, seat.X, seat.Y, Direction.N, Seated: true)
    ];

    public static ZoneDefinition BuildZone()
    {
        const int w = 18, h = 13;
        var tiles = WillowCreekWorld.FillGrid(w, h, ZoneTileKind.ClassroomPlank, ZoneTileKind.IndoorWall, ZoneTileKind.IndoorWainscot);
        WillowCreekWorld.PaintRect(tiles, w, (int)Stage.X, (int)Stage.Y, (int)Stage.W, (int)Stage.H, ZoneTileKind.StageBoards);
        WillowCreekWorld.PaintRect(tiles, w, 2, 9, 4, 2, ZoneTileKind.DormRug);
        WillowCreekWorld.PaintRect(tiles, w, 1, 6, 1, 2, ZoneTileKind.PortalMat);

        return new ZoneDefinition
        {
            Id = ZoneId.MusicRoom,
            DisplayName = "Music Room",
            Subtitle = "One guitar, one little stage, and Nadia's sign-up sheet",
            Width = w,
            Height = h,
            IsIndoor = true,
            IsSafeZone = true,
            DefaultSpawnX = 3.4f,
            DefaultSpawnY = 6.8f,
            Tiles = tiles,
            Portals =
            [
                new ZonePortal
                {
                    Id = "music_to_hall",
                    Label = "To Classrooms Hallway",
                    TileX = 1,
                    TileY = 6,
                    TileW = 1,
                    TileH = 2,
                    TargetZone = ZoneId.ClassroomsHallway,
                    TargetX = 23.2f,
                    TargetY = 11.5f,
                    TargetFacing = Direction.W
                }
            ],
            Props =
            [
                Scenery("music_exit_door", PropKind.SideDoor, 0, 6, Direction.E),
                new ZoneProp { Id = "music_ribbons", Kind = PropKind.RibbonShelf, Label = "Recital Ribbon Shelf", Hint = "One hook for every recital", TileX = 5, TileY = 1 },
                Scenery("music_cases", PropKind.InstrumentCases, 1, 2),
                new ZoneProp { Id = "music_guitar", Kind = PropKind.GuitarStand, Label = "Acoustic Guitar", Hint = "Older than the school and still in tune", TileX = 6, TileY = 10 },
                Scenery("music_stool", PropKind.MusicStool, 4, 10),
                new ZoneProp { Id = "music_sheets", Kind = PropKind.SheetMusicStand, Label = "Sheet Music Stand", Hint = "Read the songs", TileX = 4, TileY = 9 },
                new ZoneProp { Id = "music_mic", Kind = PropKind.MicStand, Label = "Stage Microphone", Hint = "Tap it. Everyone does", TileX = 13, TileY = 4 },
                Scenery("music_lamp_w", PropKind.StageLamp, 10, 2),
                Scenery("music_lamp_e", PropKind.StageLamp, 16, 2),
                .. from y in SeatRows from x in SeatColumns select Scenery($"music_chair_{x}_{y}", PropKind.HomeroomChair, x, y, Direction.N)
            ]
        };

        static ZoneProp Scenery(string id, PropKind kind, int tileX, int tileY, Direction facing = Direction.S) =>
            new() { Id = id, Kind = kind, TileX = tileX, TileY = tileY, Facing = facing, Interactive = false };
    }
}
