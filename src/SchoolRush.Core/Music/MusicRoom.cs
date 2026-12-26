namespace SchoolRush.Core;

/// <summary>
/// The spare classroom at the east end of the hallway. The stage has the light at the far end, the audience faces it from
/// the south, and the corner by the door is for practising.
/// </summary>
public static class MusicRoom
{
    public static readonly WorldRect Stage = new(10f, 2f, 7f, 4f);

    /// <summary>Beside the microphone, looking out at the seats. Right behind it, the stand would hide whatever they play.</summary>
    public static readonly NpcPlacement OnStage = new(ZoneId.MusicRoom, 14.1f, 3.7f, Direction.S);

    /// <summary>At the keys, with their back to the audience, as an upright against a wall has it.</summary>
    private static readonly NpcPlacement AtThePiano = new(ZoneId.MusicRoom, 12f, 2.8f, Direction.N);

    private static readonly NpcPlacement BehindTheGlockenspiel = new(ZoneId.MusicRoom, 16f, 3.9f, Direction.S);

    /// <summary>Where the near legs of the glockenspiel stand.</summary>
    public const float GlockenspielFront = 5f;

    /// <summary>On the practice rug, facing out into the room.</summary>
    private static readonly NpcPlacement OnTheRug = new(ZoneId.MusicRoom, 3f, 9.6f, Direction.S);

    /// <summary>Where someone stands to play. A guitar goes wherever it is wanted; everything else stays on the stage.</summary>
    public static NpcPlacement SpotFor(InstrumentKind instrument, bool forRecital) => instrument switch
    {
        InstrumentKind.Guitar => forRecital ? OnStage : OnTheRug,
        InstrumentKind.Piano => AtThePiano,
        InstrumentKind.Glockenspiel => BehindTheGlockenspiel,
        InstrumentKind.Ensemble => OnStage,
        _ => throw new ArgumentOutOfRangeException(nameof(instrument), instrument, null)
    };

    /// <summary>By the practice rug, listening to whoever is on the stool.</summary>
    public static readonly NpcPlacement ByTheRug = new(ZoneId.MusicRoom, 7.2f, 8.4f, Direction.W);

    /// <summary>Julian's morning, over the sheet music at the top of the practice rug.</summary>
    public static readonly NpcPlacement PracticeCorner = new(ZoneId.MusicRoom, 5.6f, 8.2f, Direction.S);

    /// <summary>Julian's afternoon, tuning at the near corner of the stage, clear of the piano and of whoever plays it.</summary>
    public static readonly NpcPlacement TuningOnStage = new(ZoneId.MusicRoom, 10.7f, 4.8f, Direction.S);

    /// <summary>Off the end of the stage, where a music director watches a recital.</summary>
    public static readonly NpcPlacement InTheWings = new(ZoneId.MusicRoom, 8.7f, 3.9f, Direction.E);

    /// <summary>Three rows, with a clear aisle up the middle and room to walk along every row.</summary>
    private static readonly int[] SeatRows = [7, 9, 11];
    private static readonly int[] SeatColumns = [9, 10, 11, 14, 15, 16];

    public static int SeatsInARow => SeatColumns.Length;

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
                Scenery("music_lamp_w", PropKind.StageLamp, 10, 2, tiers: At(1, 2)),
                Scenery("music_lamp_e", PropKind.StageLamp, 16, 2, tiers: At(1, 2)),
                new ZoneProp { Id = "music_piano", Kind = PropKind.UprightPiano, Label = "Upright Piano", Hint = "One key sticks", TileX = 11, TileY = 2, Tiers = At(2) },
                new ZoneProp { Id = "music_trophy", Kind = PropKind.TrophyStand, Label = "Golden Music Trophy", Hint = "For playing anyway", TileX = 10, TileY = 2, Tiers = At(3) },
                new ZoneProp { Id = "music_drums", Kind = PropKind.DrumKit, Label = "Drum Kit", Hint = "The whole band starts here", TileX = 14, TileY = 2, Tiers = At(3) },
                new ZoneProp { Id = "music_glockenspiel", Kind = PropKind.GlockenspielRig, Label = "Glockenspiel", Hint = "Mind the wheels", TileX = 15, TileY = 4, Tiers = At(3) },
                .. from y in SeatRows from x in SeatColumns select Scenery($"music_chair_{x}_{y}", PropKind.HomeroomChair, x, y, Direction.N)
            ]
        };

        static PropTiers At(int from, int to = int.MaxValue) => new(CampusUpgradeKind.MusicRoom, from, to);

        static ZoneProp Scenery(string id, PropKind kind, int tileX, int tileY, Direction facing = Direction.S, PropTiers? tiers = null) =>
            new() { Id = id, Kind = kind, TileX = tileX, TileY = tileY, Facing = facing, Interactive = false, Tiers = tiers };
    }
}
