namespace SchoolRush.Core;

public sealed class ZonePortal
{
    public string Id { get; init; } = "";
    public string Label { get; init; } = "";
    public int TileX { get; init; }
    public int TileY { get; init; }
    public int TileW { get; init; } = 1;
    public int TileH { get; init; } = 1;
    public ZoneId TargetZone { get; init; }
    public float TargetX { get; init; }
    public float TargetY { get; init; }
    public Direction TargetFacing { get; init; } = Direction.S;
    public string? RequiredFlag { get; init; }
    public string? LockedMessage { get; init; }

    public WorldRect TriggerRect => new(TileX, TileY, TileW, TileH);
}

public sealed record ZoneProp
{
    public string Id { get; init; } = "";
    public PropKind Kind { get; init; }
    public string Label { get; init; } = "";
    public string Hint { get; init; } = "";
    public int TileX { get; init; }
    public int TileY { get; init; }
    public Direction Facing { get; init; } = Direction.S;
    public bool Interactive { get; init; } = true;
    public string? UnlocksOnFlag { get; init; }
    /// <summary>The upgrade tiers it stands there for, or null when it always does.</summary>
    public PropTiers? Tiers { get; init; }
    /// <summary>How far this one has been upgraded, which picks its art.</summary>
    public int Tier { get; init; } = 1;

    public PropDefinition Definition => PropCatalog.Get(Kind);
    public PropView View => Definition.View(Facing, Tier);
    public int TileW => View.TileW;
    public int TileH => View.TileH;
    public bool Solid => View.Solids.Count > 0;
    public float CenterX => TileX + TileW * 0.5f;
    public float CenterY => TileY + TileH * 0.5f;
    public WorldRect Footprint => new(TileX, TileY, TileW, TileH);

    public IEnumerable<WorldRect> Colliders =>
        View.Solids.Select(s => s with { X = TileX + s.X, Y = TileY + s.Y });

    public float SortY(PropPart part) => TileY + part.Anchor;

    /// <summary>Where a part is drawn, in zone pixels.</summary>
    public UiRect PartRect(PropPart part) => new(
        TileX * Constants.TileSize + (TileW * Constants.TileSize - part.Sprite.W) / 2 + part.OffsetX,
        (TileY + TileH) * Constants.TileSize - part.Sprite.H + part.OffsetY,
        part.Sprite.W,
        part.Sprite.H);

    public ZoneProp MovedTo(int tileX, int tileY, Direction facing) => this with { TileX = tileX, TileY = tileY, Facing = facing };
}

public sealed class ZoneDefinition
{
    public ZoneId Id { get; init; }
    public string DisplayName { get; init; } = "";
    public string Subtitle { get; init; } = "";
    public int Width { get; init; }
    public int Height { get; init; }
    public bool IsIndoor { get; init; }
    public bool IsSafeZone { get; init; }
    public float DefaultSpawnX { get; init; }
    public float DefaultSpawnY { get; init; }
    public ZoneTileKind[] Tiles { get; init; } = [];
    public List<ZonePortal> Portals { get; init; } = [];
    public List<ZoneProp> Props { get; init; } = [];

    public ZoneTileKind TileAt(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height) return ZoneTileKind.IndoorWall;
        return Tiles[y * Width + x];
    }
}

public readonly record struct NpcPlacement(ZoneId Zone, float X, float Y, Direction Facing, bool Seated = false);

/// <summary>
/// Authoritative map and schedule definitions for Act 1: Willow Creek Boarding High.
/// </summary>
public readonly record struct FairPoster(string Flag, float WallX, float WallY, float StandX, float StandY);

public static class WillowCreekWorld
{
    /// <summary>The campus players walk between. The places that only story scenes use are not on it.</summary>
    public static readonly ZoneId[] AllZones =
    [
        ZoneId.DormRoom,
        ZoneId.ClassroomsHallway,
        ZoneId.Courtyard,
        ZoneId.Rooftop,
        ZoneId.GangHangout,
        ZoneId.SchoolGarden,
        ZoneId.MusicRoom
    ];

    private static readonly Dictionary<ZoneId, ZoneDefinition> Zones = new()
    {
        [ZoneId.DormRoom] = BuildDormRoom(),
        [ZoneId.ClassroomsHallway] = BuildClassroomsHallway(),
        [ZoneId.Courtyard] = BuildCourtyard(),
        [ZoneId.Rooftop] = BuildRooftop(),
        [ZoneId.GangHangout] = BuildGangHangout(),
        [ZoneId.SchoolFairMaze] = SchoolFairMaze.BuildZone(),
        [ZoneId.CivicDay] = BuildCivicDay(),
        [ZoneId.SchoolGate] = BuildSchoolGate(),
        [ZoneId.PoliceStation] = PoliceStation.BuildZone(),
        [ZoneId.SchoolGarden] = SchoolGarden.BuildZone(),
        [ZoneId.MusicRoom] = MusicRoom.BuildZone()
    };

    /// <summary>Where players come back to when they leave the School Fair: on the path, just north of the arch.</summary>
    public static (float X, float Y) FairArchFront => (12.0f, 10.8f);

    /// <summary>World point of someone sitting on a homeroom chair that faces north.</summary>
    internal static (float X, float Y) ChairSeat(int tileX, int tileY) =>
        (tileX + 0.5f, WorldGeometry.WorldYForFoot(tileY + 0.7f));

    private static readonly (float X, float Y) DannySeat = ChairSeat(9, 8);

    public const int ClassEndsHour = 13;

    public static readonly IReadOnlyList<SeatedStudent> Homeroom =
    [
        Classmate(6, 3, 6), Classmate(0, 6, 6), Classmate(7, 9, 6), Classmate(5, 3, 8), Classmate(1, 6, 8)
    ];

    private static SeatedStudent Classmate(int spriteRow, int tileX, int tileY)
    {
        var seat = ChairSeat(tileX, tileY);
        return new SeatedStudent(spriteRow, seat.X, seat.Y, Direction.N);
    }

    /// <summary>
    /// Homeroom students at their desks on weekday mornings. They leave at 13:00, when Danny does. In a class scene they
    /// are there at any hour, except where a player has taken the seat.
    /// </summary>
    public static IReadOnlyList<SeatedStudent> SeatedClassmates(ZoneId zone, GameState state)
    {
        if (zone != ZoneId.ClassroomsHallway) return [];
        if (state.Scene is { PlayersSeated: true })
            return Homeroom.Where(c => !state.Players.Any(p => SceneStage.Distance(p, c.WorldX, c.WorldY) < 0.5f)).ToList();
        return !state.Clock.IsWeekend && state.Clock.Hour < ClassEndsHour ? Homeroom : [];
    }

    /// <summary>The two seats left of Danny, for the player leading a class scene and for their partner.</summary>
    public static (ScenePoint Leader, ScenePoint Partner) PlayerSeats
    {
        get
        {
            var (leader, partner) = (ChairSeat(6, 8), ChairSeat(3, 8));
            return (new(leader.X, leader.Y), new(partner.X, partner.Y));
        }
    }

    /// <summary>Where Victor's fair posters go up in the hallway: the flag that shows one, its middle on the wall, and where to stand.</summary>
    public static readonly IReadOnlyList<FairPoster> FairPosters =
    [
        new("fair_poster_homeroom", 4.5f, 10.0f, 4.5f, 11.6f),
        new("fair_poster_door", 11.5f, 10.0f, 11.5f, 11.6f),
        new("fair_poster_stairs", 21.4f, 1.0f, 21.4f, 2.7f)
    ];

    public static ZoneDefinition GetZone(ZoneId id) => Zones[id];

    public static bool IsWallTile(ZoneTileKind kind) => kind switch
    {
        ZoneTileKind.DormWall or
        ZoneTileKind.IndoorWall or
        ZoneTileKind.IndoorWainscot or
        ZoneTileKind.BrickWall or
        ZoneTileKind.HedgeWall or
        ZoneTileKind.RoofParapet or
        ZoneTileKind.ShedWall or
        ZoneTileKind.MirrorWall or
        ZoneTileKind.PaintedWall => true,
        ZoneTileKind.DormFloor or
        ZoneTileKind.DormRug or
        ZoneTileKind.ClassroomPlank or
        ZoneTileKind.HallwayTile or
        ZoneTileKind.Grass or
        ZoneTileKind.GrassLeaves or
        ZoneTileKind.CobblePath or
        ZoneTileKind.RoofConcrete or
        ZoneTileKind.RoofSparringLine or
        ZoneTileKind.ShedConcrete or
        ZoneTileKind.StairsUp or
        ZoneTileKind.StairsDown or
        ZoneTileKind.PortalMat or
        ZoneTileKind.FairGround or
        ZoneTileKind.StageBoards or
        ZoneTileKind.PaintedGround => false,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    public static List<NpcState> CreateInitialNpcs() =>
    [
        MakeNpc(NpcId.UncleLou, "Uncle Lou", "Handler / Janitor", 2, ZoneId.ClassroomsHallway, 15.0f, 4.0f, Direction.S),
        MakeNpc(NpcId.MsMercer, "Ms. Mercer", "Homeroom Teacher", 3, ZoneId.ClassroomsHallway, 6.0f, 3.6f, Direction.S),
        MakeNpc(NpcId.Danny, "Danny Okafor", "Photo Club / Sidekick", 4, ZoneId.ClassroomsHallway, DannySeat.X, DannySeat.Y, Direction.N, seated: true),
        MakeNpc(NpcId.Rocco, "Rocco Kowalski", "Varsity Bully", 5, ZoneId.Courtyard, 12.0f, 9.2f, Direction.N),
        MakeNpc(NpcId.MrPembrook, "Mr. Pembrook", "Dorm Warden", 6, ZoneId.ClassroomsHallway, 5.5f, 12.2f, Direction.E),
        MakeNpc(NpcId.Tessa, "Tessa Nguyen", "Supply Exchange", 7, ZoneId.Courtyard, 5.6f, 4.6f, Direction.S),
        MakeNpc(NpcId.Nadia, "Nadia Al-Mansoor", "Music & Fair Lead", 8, ZoneId.ClassroomsHallway, 20.0f, 4.2f, Direction.S),
        MakeNpc(NpcId.ViperCrane, "Viper Crane", "Red Chalk Boss", 9, ZoneId.Courtyard, 18.2f, 12.2f, Direction.W),
        MakeNpc(NpcId.Clara, "Clara Osei", "School Garden Keeper", 0, SchoolGarden.BesideTheBeds),
        MakeNpc(NpcId.Julian, "Julian Brooks", "Music Director", 1, MusicRoom.PracticeCorner)
    ];

    /// <summary>Mr. Pembrook's break, up on the roof with the drainage experiment, where the wind can't hear him talk to it.</summary>
    public static readonly NpcPlacement ByTheChamomile = new(ZoneId.Rooftop, 17.2f, 6.9f, Direction.E);

    /// <summary>The front gate, which nobody can walk to. It is where people are while the story keeps them out of sight.</summary>
    public static readonly NpcPlacement OutOfSight = new(ZoneId.SchoolGate, 3.5f, 13.9f, Direction.S);

    private static bool IsRoofWaitingForRocco(GameState state) =>
        CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.TrainAndLevelUp) && !CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.RooftopShowdown);

    /// <summary>The roof is no place for a song or a teapot while it is waiting for a fight, or for Danny's photographs.</summary>
    public static bool IsRoofTaken(GameState state) =>
        IsRoofWaitingForRocco(state) || StoryPlan.LeadWith(state, NpcId.Danny) != null || state.Combat is { Active: true, Zone: ZoneId.Rooftop };

    public static NpcPlacement ScheduledPlacement(NpcId id, GameState state)
    {
        if (RooftopRounds.CrowdSpot(state, id) is { } watching) return watching;
        if (Recitals.PlaceFor(state, id) is { } listening) return listening;
        if (RomanceDates.WaitsAt(state, id) is { } meeting) return meeting;
        var hour = state.Clock.Hour;
        var finaleReady = CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.GangLeaderLead) &&
                          !CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.SchoolFairFinale) &&
                          !StoryPlan.WaitsForTomorrow(state, MilestoneId.SchoolFairFinale);
        var rooftopReady = IsRoofWaitingForRocco(state);

        return id switch
        {
            NpcId.UncleLou or NpcId.Danny or NpcId.Nadia or NpcId.Rocco when StoryPlan.FairIsHoldingOut(state) => OutOfSight,
            NpcId.UncleLou => hour is >= 13 and < 19 && CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.HandlerBriefing)
                ? new(ZoneId.Courtyard, 10.2f, 4.2f, Direction.S)
                : new(ZoneId.ClassroomsHallway, 15.0f, 4.0f, Direction.S),
            NpcId.MsMercer when StoryPlan.MercerIsDue(state) || StoryPlan.TermExamIsDue(state) => new(ZoneId.ClassroomsHallway, 6.0f, 3.6f, Direction.S),
            NpcId.MsMercer when state.Clock.IsWeekend && hour is >= 9 and < 17 && CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.CaughtCheating) => SchoolGarden.TendingTheBeds,
            NpcId.MsMercer => hour >= 17 && CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.CaughtCheating)
                ? new(ZoneId.Courtyard, 7.0f, 9.8f, Direction.S)
                : new(ZoneId.ClassroomsHallway, 6.0f, 3.6f, Direction.S),
            NpcId.Danny when StoryPlan.LunchIsDue(state) => new(ZoneId.Courtyard, 8.6f, 12.8f, Direction.S),
            NpcId.Danny when StoryPlan.BenchIsDue(state) => new(ZoneId.Courtyard, 8.3f, 12.7f, Direction.S),
            NpcId.Danny when StoryPlan.DannyIsAway(state) => OutOfSight,
            NpcId.Danny when StoryPlan.LeadWith(state, id) != null => new(ZoneId.Rooftop, 12.2f, 3.4f, Direction.N),
            NpcId.Danny => hour < 13 || !CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.CoverForSidekick)
                ? new(ZoneId.ClassroomsHallway, DannySeat.X, DannySeat.Y, Direction.N, Seated: true)
                : hour < 19
                    ? new(ZoneId.Courtyard, 8.5f, 6.5f, Direction.E)
                    : new(ZoneId.Rooftop, 6.5f, 9.5f, Direction.E),
            NpcId.Rocco when StoryPlan.ShedIsDue(state) => state.Combat is { Active: true, EncounterId: CombatEncounterId.GangHangoutRaid }
                ? new(ZoneId.GangHangout, 2.6f, 5.0f, Direction.E)
                : new(ZoneId.Courtyard, 19.6f, 8.6f, Direction.W),
            NpcId.Rocco => rooftopReady || hour is >= 15 and < 17 && CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.EarlyBullyBeatdown)
                ? new(ZoneId.Rooftop, 11.0f, 5.6f, Direction.S)
                : new(ZoneId.Courtyard, 12.0f, 9.2f, Direction.N),
            NpcId.MrPembrook => hour >= 20
                ? new(ZoneId.ClassroomsHallway, CurfewStealth.PatrolWaypoints[0].X, CurfewStealth.PatrolWaypoints[0].Y, Direction.E)
                : hour is >= 16 and < 19 && !IsRoofTaken(state) ? ByTheChamomile
                : new(ZoneId.ClassroomsHallway, 7.2f, 12.2f, Direction.S),
            NpcId.Tessa => hour >= 21 && StoryPlan.LeadWith(state, id) == null
                ? new(ZoneId.Rooftop, 16.0f, 9.0f, Direction.W)
                : new(ZoneId.Courtyard, 5.6f, 4.6f, Direction.S),
            NpcId.Nadia when StoryPlan.BandPracticeIsDue(state) => new(ZoneId.ClassroomsHallway, 14.2f, 7.4f, Direction.S),
            NpcId.Nadia when hour is >= 18 and < 21 && !finaleReady && !StoryPlan.SettingUpIsDue(state) && StoryPlan.LeadWith(state, id) == null => MusicRoom.ByTheRug,
            NpcId.Nadia => (hour >= 14 || finaleReady || StoryPlan.SettingUpIsDue(state)) && StoryPlan.LeadWith(state, id) == null
                ? new(ZoneId.Courtyard, 15.4f, 11.4f, Direction.W)
                : new(ZoneId.ClassroomsHallway, 20.0f, 4.2f, Direction.S),
            NpcId.ViperCrane => !SceneCast.IsViperUnmasked(state) && hour is >= 7 and < 19
                ? new(ZoneId.Courtyard, 18.2f, 12.2f, Direction.W)
                : OutOfSight,
            NpcId.Clara => hour switch
            {
                >= 7 and < 12 => SchoolGarden.BesideTheBeds,
                >= 12 and < 17 => SchoolGarden.ByThePen,
                >= 17 and < 20 => new(ZoneId.Courtyard, 14.2f, 4.4f, Direction.S),
                >= 20 and < 22 => new(ZoneId.ClassroomsHallway, 10.5f, 13.0f, Direction.N),
                _ => OutOfSight
            },
            NpcId.Julian => hour switch
            {
                >= 7 and < 12 => MusicRoom.PracticeCorner,
                >= 12 and < 17 => MusicRoom.TuningOnStage,
                >= 17 and < 20 when IsRoofTaken(state) => MusicRoom.TuningOnStage,
                >= 17 and < 20 => new(ZoneId.Rooftop, 7.6f, 5.2f, Direction.S),
                >= 20 and < 22 => new(ZoneId.Courtyard, 5.2f, 11.4f, Direction.E),
                _ => OutOfSight
            },
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
        };
    }

    private static NpcState MakeNpc(NpcId id, string name, string role, int spriteRow, NpcPlacement at) =>
        MakeNpc(id, name, role, spriteRow, at.Zone, at.X, at.Y, at.Facing, at.Seated);

    private static NpcState MakeNpc(NpcId id, string name, string role, int spriteRow, ZoneId zone, float x, float y, Direction facing, bool seated = false) => new()
    {
        Id = id,
        Name = name,
        Role = role,
        SpriteRow = spriteRow,
        Zone = zone,
        WorldX = x,
        WorldY = y,
        Facing = facing,
        Seated = seated
    };

    internal static ZoneTileKind[] FillGrid(int w, int h, ZoneTileKind floor, ZoneTileKind wall, ZoneTileKind topTrim)
    {
        var tiles = new ZoneTileKind[w * h];
        for (var y = 0; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                if (y == 0) tiles[y * w + x] = wall;
                else if (y == 1) tiles[y * w + x] = topTrim;
                else if (y == h - 1 || x == 0 || x == w - 1) tiles[y * w + x] = wall;
                else tiles[y * w + x] = floor;
            }
        }
        return tiles;
    }

    internal static void PaintRect(ZoneTileKind[] tiles, int w, int x0, int y0, int rw, int rh, ZoneTileKind kind)
    {
        for (var y = y0; y < y0 + rh; y++)
            for (var x = x0; x < x0 + rw; x++)
                tiles[y * w + x] = kind;
    }

    private static ZoneDefinition BuildDormRoom()
    {
        const int w = 16, h = 12;
        var tiles = FillGrid(w, h, ZoneTileKind.DormFloor, ZoneTileKind.DormWall, ZoneTileKind.IndoorWainscot);
        PaintRect(tiles, w, 5, 5, 6, 3, ZoneTileKind.DormRug);
        PaintRect(tiles, w, 14, 5, 1, 2, ZoneTileKind.PortalMat);
        return new ZoneDefinition
        {
            Id = ZoneId.DormRoom,
            DisplayName = "Dorm Room 204",
            Subtitle = "Safe house & disguised case room",
            Width = w,
            Height = h,
            IsIndoor = true,
            IsSafeZone = true,
            DefaultSpawnX = 4.5f,
            DefaultSpawnY = 5.8f,
            Tiles = tiles,
            Portals =
            [
                new ZonePortal
                {
                    Id = "dorm_to_hall",
                    Label = "To Classrooms Hallway",
                    TileX = 14,
                    TileY = 5,
                    TileW = 1,
                    TileH = 2,
                    TargetZone = ZoneId.ClassroomsHallway,
                    TargetX = 2.6f,
                    TargetY = 12.6f,
                    TargetFacing = Direction.E
                }
            ],
            Props =
            [
                new ZoneProp { Id = "dorm_bed", Kind = PropKind.Bed, Label = "Dorm Bed", Hint = "Sleep to 07:00 (+HP/Stamina, -Suspicion)", TileX = 2, TileY = 2 },
                new ZoneProp { Id = "dorm_desk", Kind = PropKind.StudyDesk, Label = "Study Desk", Hint = "Study algebra & prep cover (+Academics)", TileX = 5, TileY = 2 },
                new ZoneProp { Id = "dorm_corkboard", Kind = PropKind.ClueCorkboard, Label = "Clue Corkboard", Hint = "Review Act 1 Case Board & leads", TileX = 8, TileY = 1 },
                new ZoneProp { Id = "dorm_wardrobe", Kind = PropKind.Wardrobe, Label = "Wardrobe (Customize)", Hint = "Change your look and tidy up (-Suspicion)", TileX = 11, TileY = 2 },
                new ZoneProp { Id = "dorm_bag", Kind = PropKind.PunchingBag, Label = "Punching Bag", Hint = "Train slapstick combos (+Combat)", TileX = 2, TileY = 8 },
                new ZoneProp { Id = "dorm_stash", Kind = PropKind.SecretStash, Label = "Secret Stash Trunk", Hint = "Inspect undercover gear & contraband", TileX = 2, TileY = 4 },
                new ZoneProp { Id = "dorm_poster", Kind = PropKind.DormPoster, Label = "Poster Slot", Hint = "Swap band posters & decor in Dorm Editor [B]", TileX = 13, TileY = 1 },
                new ZoneProp { Id = "dorm_exit_door", Kind = PropKind.SideDoor, TileX = 15, TileY = 5, Facing = Direction.W, Interactive = false }
            ]
        };
    }

    private static ZoneDefinition BuildClassroomsHallway()
    {
        const int w = 26, h = 16;
        var tiles = FillGrid(w, h, ZoneTileKind.HallwayTile, ZoneTileKind.IndoorWall, ZoneTileKind.IndoorWainscot);
        PaintRect(tiles, w, 1, 2, 11, 8, ZoneTileKind.ClassroomPlank);
        // Partition walls around Homeroom 2B with two wide 2-tile doors. Like the back wall, the one along the hallway
        // is two tiles tall, so the notice board fits on it.
        PaintRect(tiles, w, 12, 2, 1, 9, ZoneTileKind.IndoorWainscot);
        PaintRect(tiles, w, 12, 5, 1, 2, ZoneTileKind.HallwayTile);
        PaintRect(tiles, w, 1, 9, 12, 2, ZoneTileKind.IndoorWainscot);
        PaintRect(tiles, w, 6, 9, 2, 2, ZoneTileKind.HallwayTile);

        PaintRect(tiles, w, 1, 12, 1, 2, ZoneTileKind.PortalMat);
        PaintRect(tiles, w, 22, 2, 2, 2, ZoneTileKind.StairsUp);
        PaintRect(tiles, w, 15, 14, 3, 1, ZoneTileKind.PortalMat);
        PaintRect(tiles, w, 24, 11, 1, 2, ZoneTileKind.PortalMat);

        return new ZoneDefinition
        {
            Id = ZoneId.ClassroomsHallway,
            DisplayName = "Classrooms & Hallway",
            Subtitle = "Homeroom 2B, lockers, and stairwell",
            Width = w,
            Height = h,
            IsIndoor = true,
            IsSafeZone = false,
            DefaultSpawnX = 16.5f,
            DefaultSpawnY = 8.5f,
            Tiles = tiles,
            Portals =
            [
                new ZonePortal
                {
                    Id = "hall_to_dorm",
                    Label = "To Dorm Room 204",
                    TileX = 1,
                    TileY = 12,
                    TileW = 1,
                    TileH = 2,
                    TargetZone = ZoneId.DormRoom,
                    TargetX = 12.6f,
                    TargetY = 5.8f,
                    TargetFacing = Direction.W
                },
                new ZonePortal
                {
                    Id = "hall_to_roof",
                    Label = "Stairs to Rooftop",
                    TileX = 22,
                    TileY = 2,
                    TileW = 2,
                    TileH = 2,
                    TargetZone = ZoneId.Rooftop,
                    TargetX = 4.2f,
                    TargetY = 10.6f,
                    TargetFacing = Direction.E
                },
                new ZonePortal
                {
                    Id = "hall_to_courtyard",
                    Label = "Doors to Courtyard",
                    TileX = 15,
                    TileY = 14,
                    TileW = 3,
                    TileH = 1,
                    TargetZone = ZoneId.Courtyard,
                    TargetX = 12.0f,
                    TargetY = 4.0f,
                    TargetFacing = Direction.S
                },
                new ZonePortal
                {
                    Id = "hall_to_music",
                    Label = "To Music Room",
                    TileX = 24,
                    TileY = 11,
                    TileW = 1,
                    TileH = 2,
                    TargetZone = ZoneId.MusicRoom,
                    TargetX = 2.6f,
                    TargetY = 6.8f,
                    TargetFacing = Direction.E
                }
            ],
            Props =
            [
                new ZoneProp { Id = "homeroom_podium", Kind = PropKind.TeacherPodium, Label = "Homeroom Board", Hint = "Attend study session (+Academics)", TileX = 5, TileY = 2 },
                new ZoneProp { Id = "homeroom_desk_1", Kind = PropKind.HomeroomDesk, Label = "Student Desk", Hint = "Practice quiz notes (+Academics)", TileX = 3, TileY = 5, Facing = Direction.N },
                new ZoneProp { Id = "homeroom_desk_2", Kind = PropKind.HomeroomDesk, Label = "Student Desk", Hint = "Check desk drawer (+Investigation)", TileX = 6, TileY = 5, Facing = Direction.N },
                new ZoneProp { Id = "homeroom_desk_3", Kind = PropKind.HomeroomDesk, Label = "Student Desk", Hint = "Student seat", TileX = 9, TileY = 5, Facing = Direction.N, Interactive = false },
                new ZoneProp { Id = "homeroom_desk_4", Kind = PropKind.HomeroomDesk, Label = "Student Desk", Hint = "Student seat", TileX = 3, TileY = 7, Facing = Direction.N, Interactive = false },
                new ZoneProp { Id = "homeroom_desk_5", Kind = PropKind.HomeroomDesk, Label = "Student Desk", Hint = "Student seat", TileX = 6, TileY = 7, Facing = Direction.N, Interactive = false },
                new ZoneProp { Id = "homeroom_desk_6", Kind = PropKind.HomeroomDesk, Label = "Student Desk", Hint = "Student seat", TileX = 9, TileY = 7, Facing = Direction.N, Interactive = false },
                new ZoneProp { Id = "homeroom_chair_1", Kind = PropKind.HomeroomChair, TileX = 3, TileY = 6, Facing = Direction.N, Interactive = false },
                new ZoneProp { Id = "homeroom_chair_2", Kind = PropKind.HomeroomChair, TileX = 6, TileY = 6, Facing = Direction.N, Interactive = false },
                new ZoneProp { Id = "homeroom_chair_3", Kind = PropKind.HomeroomChair, TileX = 9, TileY = 6, Facing = Direction.N, Interactive = false },
                new ZoneProp { Id = "homeroom_chair_4", Kind = PropKind.HomeroomChair, TileX = 3, TileY = 8, Facing = Direction.N, Interactive = false },
                new ZoneProp { Id = "homeroom_chair_5", Kind = PropKind.HomeroomChair, TileX = 6, TileY = 8, Facing = Direction.N, Interactive = false },
                new ZoneProp { Id = "homeroom_chair_6", Kind = PropKind.HomeroomChair, TileX = 9, TileY = 8, Facing = Direction.N, Interactive = false },
                new ZoneProp { Id = "hall_janitor", Kind = PropKind.JanitorCloset, Label = "Janitor Closet", Hint = "Uncle Lou's mop-bucket drop", TileX = 14, TileY = 1 },
                new ZoneProp { Id = "hall_mop_bucket", Kind = PropKind.MopBucket, TileX = 15, TileY = 2, Interactive = false },
                new ZoneProp { Id = "hall_trophy", Kind = PropKind.TrophyCase, Label = "Trophy Case", Hint = "Empty velvet stand where Chief Vance's badge sat!", TileX = 17, TileY = 2 },
                new ZoneProp { Id = "hall_clubs", Kind = PropKind.ClubSignboard, Label = "Club Signboard", Hint = "Music, Martial Arts, Photo & Cooking clubs (+Charm)", TileX = 19, TileY = 1 },
                new ZoneProp { Id = "hall_lockers_1", Kind = PropKind.StudentLockers, Label = "North Lockers", Hint = "Snoop locker notes (+Stealth / +Investigation)", TileX = 24, TileY = 5, Facing = Direction.W },
                new ZoneProp { Id = "hall_lockers_2", Kind = PropKind.StudentLockers, Label = "South Lockers", Hint = "Check red-chalk drop (+Investigation)", TileX = 24, TileY = 8, Facing = Direction.W },
                new ZoneProp { Id = "hall_notice", Kind = PropKind.NoticeBoard, Label = "Hallway Notice Board", Hint = "School Fair flyer & curfew hours (22:00)", TileX = 9, TileY = 10 },
                new ZoneProp { Id = "hall_honors", Kind = PropKind.HonorPlaque, Label = "Honor Roll Plaque", Hint = "Your standing and grade average", TileX = 2, TileY = 10 },
                .. HallwayPlanter(1, PropKind.MarigoldPlanter, 5, 11),
                .. HallwayPlanter(2, PropKind.MarigoldPlanter, 8, 11),
                .. HallwayPlanter(3, PropKind.LavenderPlanter, 14, 14),
                .. HallwayPlanter(4, PropKind.LavenderPlanter, 18, 14),
                new ZoneProp { Id = "hall_dorm_door", Kind = PropKind.SideDoor, TileX = 0, TileY = 12, Facing = Direction.E, Interactive = false },
                new ZoneProp { Id = "hall_music_door", Kind = PropKind.SideDoor, TileX = 25, TileY = 11, Facing = Direction.W, Interactive = false }
            ]
        };
    }

    /// <summary>One planter in the hallway: bare soil until the garden has filled it, then in flower on the same spot.</summary>
    private static ZoneProp[] HallwayPlanter(int number, PropKind flowers, int tileX, int tileY) =>
    [
        new() { Id = $"hall_planter_{number}", Kind = PropKind.BarePlanter, Label = "Empty Planter", Hint = "Leave a harvest from the School Garden", TileX = tileX, TileY = tileY, Tiers = new(CampusUpgradeKind.HallwayPlanters, 1, 1) },
        new() { Id = $"hall_planter_{number}_flowers", Kind = flowers, Label = flowers == PropKind.MarigoldPlanter ? "Autumn Marigolds" : "Moonlight Lavender", Hint = "Grown in the School Garden", TileX = tileX, TileY = tileY, Tiers = new(CampusUpgradeKind.HallwayPlanters, 2) }
    ];

    private static ZoneDefinition BuildCourtyard()
    {
        const int w = 24, h = 16;
        var tiles = FillGrid(w, h, ZoneTileKind.Grass, ZoneTileKind.HedgeWall, ZoneTileKind.BrickWall);
        for (var x = 0; x < w; x++) tiles[x] = ZoneTileKind.BrickWall;
        PaintRect(tiles, w, 10, 2, 4, 13, ZoneTileKind.CobblePath);
        PaintRect(tiles, w, 2, 7, 21, 3, ZoneTileKind.CobblePath);
        PaintRect(tiles, w, 0, 7, 2, 2, ZoneTileKind.CobblePath);
        // Paving along the school wall, under the doors, the notice board and the vending machine.
        PaintRect(tiles, w, 3, 2, 14, 2, ZoneTileKind.CobblePath);
        // Leaves lie where they fall, round the foot of each willow.
        PaintRect(tiles, w, 1, 5, 4, 2, ZoneTileKind.GrassLeaves);
        PaintRect(tiles, w, 17, 4, 4, 2, ZoneTileKind.GrassLeaves);
        PaintRect(tiles, w, 2, 12, 4, 2, ZoneTileKind.GrassLeaves);
        PaintRect(tiles, w, 11, 2, 2, 1, ZoneTileKind.PortalMat);
        // Hedge on both sides of the shed gate, so the padlocked gate is the only way through.
        PaintRect(tiles, w, 21, 2, 2, 5, ZoneTileKind.HedgeWall);
        PaintRect(tiles, w, 21, 9, 2, 6, ZoneTileKind.HedgeWall);
        PaintRect(tiles, w, 22, 7, 1, 2, ZoneTileKind.CobblePath);

        return new ZoneDefinition
        {
            Id = ZoneId.Courtyard,
            DisplayName = "Willow Courtyard",
            Subtitle = "Autumn quad, black-market vending, and Fairground Arch",
            Width = w,
            Height = h,
            IsIndoor = false,
            IsSafeZone = false,
            DefaultSpawnX = 12.0f,
            DefaultSpawnY = 7.8f,
            Tiles = tiles,
            Portals =
            [
                new ZonePortal
                {
                    Id = "courtyard_to_hall",
                    Label = "To Classrooms Hallway",
                    TileX = 11,
                    TileY = 2,
                    TileW = 2,
                    TileH = 1,
                    TargetZone = ZoneId.ClassroomsHallway,
                    TargetX = 16.5f,
                    TargetY = 12.4f,
                    TargetFacing = Direction.N
                },
                new ZonePortal
                {
                    Id = "courtyard_to_gang",
                    Label = "Hedge Gate to Gang Hangout",
                    TileX = 22,
                    TileY = 7,
                    TileW = 1,
                    TileH = 2,
                    TargetZone = ZoneId.GangHangout,
                    TargetX = 3.0f,
                    TargetY = 6.8f,
                    TargetFacing = Direction.E,
                    RequiredFlag = "shed_gate_unlocked",
                    LockedMessage = "Locked iron gate! Beat Rocco on the Rooftop (or bring Stealth Lv 3) to unlock."
                },
                new ZonePortal
                {
                    Id = "courtyard_to_garden",
                    Label = "Garden Gate",
                    TileX = 0,
                    TileY = 7,
                    TileW = 2,
                    TileH = 2,
                    TargetZone = ZoneId.SchoolGarden,
                    TargetX = 21.0f,
                    TargetY = 7.8f,
                    TargetFacing = Direction.W
                }
            ],
            Props =
            [
                new ZoneProp { Id = "courtyard_vending", Kind = PropKind.VendingStash, Label = "Vending Stash", Hint = "Tessa's under-the-bleachers supply exchange", TileX = 3, TileY = 2 },
                new ZoneProp { Id = "courtyard_notice", Kind = PropKind.NoticeBoard, Label = "Campus Bulletin", Hint = "Odd jobs & Autumn School Fair map", TileX = 6, TileY = 1 },
                new ZoneProp { Id = "courtyard_planter_1", Kind = PropKind.FlowerPlanter, Label = "Planter", Hint = "Autumn marigolds", TileX = 9, TileY = 2, Interactive = false },
                new ZoneProp { Id = "courtyard_planter_2", Kind = PropKind.FlowerPlanter, Label = "Planter", Hint = "Autumn marigolds", TileX = 15, TileY = 2, Interactive = false },
                new ZoneProp { Id = "courtyard_tree_nw", Kind = PropKind.WillowTree, Label = "Weeping Willow", Hint = "Golden willow shade", TileX = 2, TileY = 5, Interactive = false },
                new ZoneProp { Id = "courtyard_tree_ne", Kind = PropKind.WillowTree, Label = "Weeping Willow", Hint = "Golden willow shade", TileX = 18, TileY = 4, Interactive = false },
                new ZoneProp { Id = "courtyard_tree_sw", Kind = PropKind.WillowTree, Label = "Weeping Willow", Hint = "Golden willow shade", TileX = 3, TileY = 12, Interactive = false },
                new ZoneProp { Id = "courtyard_bench", Kind = PropKind.TrainingBench, Label = "Courtyard Bench", Hint = "Catch your breath (+Stamina / +Charm)", TileX = 6, TileY = 11 },
                new ZoneProp { Id = "courtyard_fair_arch", Kind = PropKind.FairgroundArch, Label = "School Fair Arch", Hint = "Autumn School Fair Maze entrance (Act 1 Finale)", TileX = 10, TileY = 12 },
                new ZoneProp { Id = "courtyard_shed_gate", Kind = PropKind.ShedGate, Label = "Locked Shed Gate", Hint = "Inspect padlock (Stealth Lv 3 or Rocco's key)", TileX = 21, TileY = 7, Facing = Direction.W, UnlocksOnFlag = "shed_gate_unlocked" },
                new ZoneProp { Id = "courtyard_garden_gate", Kind = PropKind.GardenGate, TileX = 0, TileY = 7, Facing = Direction.E, Interactive = false }
            ]
        };
    }

    private static ZoneDefinition BuildRooftop()
    {
        const int w = 20, h = 14;
        var tiles = FillGrid(w, h, ZoneTileKind.RoofConcrete, ZoneTileKind.RoofParapet, ZoneTileKind.RoofParapet);
        PaintRect(tiles, w, 8, 5, 6, 5, ZoneTileKind.RoofSparringLine);
        PaintRect(tiles, w, 9, 6, 4, 3, ZoneTileKind.RoofConcrete);
        PaintRect(tiles, w, 1, 10, 2, 2, ZoneTileKind.StairsDown);

        return new ZoneDefinition
        {
            Id = ZoneId.Rooftop,
            DisplayName = "School Rooftop",
            Subtitle = "Breezy lookout & chalk sparring ring",
            Width = w,
            Height = h,
            IsIndoor = false,
            IsSafeZone = false,
            DefaultSpawnX = 4.2f,
            DefaultSpawnY = 10.6f,
            Tiles = tiles,
            Portals =
            [
                new ZonePortal
                {
                    Id = "roof_to_hall",
                    Label = "Stairs to Hallway",
                    TileX = 1,
                    TileY = 10,
                    TileW = 2,
                    TileH = 2,
                    TargetZone = ZoneId.ClassroomsHallway,
                    TargetX = 22.5f,
                    TargetY = 5.0f,
                    TargetFacing = Direction.S
                }
            ],
            Props =
            [
                new ZoneProp { Id = "roof_tower", Kind = PropKind.WaterTower, Label = "Water Tower", Hint = "Old Willow Creek water tower", TileX = 2, TileY = 2, Interactive = false },
                new ZoneProp { Id = "roof_vent", Kind = PropKind.AirVent, Label = "Roof Air Vent", Hint = "Listen in on hallway gossip (+Stealth / +Investigation)", TileX = 7, TileY = 2 },
                new ZoneProp { Id = "roof_marigolds", Kind = PropKind.FlowerPlanter, Label = "Marigolds", Hint = "Officially", TileX = 10, TileY = 2, Interactive = false },
                new ZoneProp { Id = "roof_lookout", Kind = PropKind.LookoutRail, Label = "East Lookout Rail", Hint = "Scout the hedge shed (+Investigation)", TileX = 13, TileY = 1 },
                new ZoneProp { Id = "roof_sparring", Kind = PropKind.SparringMat, Label = "Chalk Sparring Ring", Hint = "Spar & challenge Rocco (+Combat / Showdown)", TileX = 10, TileY = 7 },
                new ZoneProp { Id = "roof_bag", Kind = PropKind.PunchingBag, Tier = 2, Label = "Heavy Bag", Hint = "Rooftop workout (+Combat)", TileX = 16, TileY = 4 },
                new ZoneProp { Id = "roof_bench", Kind = PropKind.TrainingBench, Label = "Rooftop Bench", Hint = "Quiet breeze (-Suspicion, +Stamina)", TileX = 17, TileY = 8, Facing = Direction.W },
                new ZoneProp { Id = "roof_chamomile", Kind = PropKind.ChamomilePot, Label = "Drainage Experiment", Hint = "It smells a great deal like chamomile", TileX = 18, TileY = 6 }
            ]
        };
    }

    private static ZoneDefinition BuildGangHangout()
    {
        const int w = 20, h = 14;
        var tiles = FillGrid(w, h, ZoneTileKind.ShedConcrete, ZoneTileKind.ShedWall, ZoneTileKind.ShedWall);

        return new ZoneDefinition
        {
            Id = ZoneId.GangHangout,
            DisplayName = "Red Chalk Hangout",
            Subtitle = "Abandoned boiler shed behind the courtyard hedge",
            Width = w,
            Height = h,
            IsIndoor = true,
            IsSafeZone = false,
            DefaultSpawnX = 3.0f,
            DefaultSpawnY = 6.8f,
            Tiles = tiles,
            Portals =
            [
                new ZonePortal
                {
                    Id = "gang_to_courtyard",
                    Label = "Back to Courtyard",
                    TileX = 1,
                    TileY = 6,
                    TileW = 1,
                    TileH = 2,
                    TargetZone = ZoneId.Courtyard,
                    TargetX = 20.0f,
                    TargetY = 7.8f,
                    TargetFacing = Direction.W
                }
            ],
            Props =
            [
                new ZoneProp { Id = "gang_boiler", Kind = PropKind.BoilerConsole, Label = "Old Boiler", Hint = "Humming pipes mask footsteps (+Stealth)", TileX = 3, TileY = 2 },
                new ZoneProp { Id = "gang_graffiti", Kind = PropKind.RedChalkGraffiti, Label = "Red Chalk Tag", Hint = "Examine syndicate symbol (+Investigation)", TileX = 8, TileY = 1 },
                new ZoneProp { Id = "gang_lockbox", Kind = PropKind.BadgeLockbox, Label = "Viper's Lockbox", Hint = "Inspect for Chief Vance's badge & fairground ledger", TileX = 15, TileY = 2 },
                new ZoneProp { Id = "gang_crates_1", Kind = PropKind.CrateBarricade, Label = "Supply Crates", Hint = "Cover barricade", TileX = 6, TileY = 6, Interactive = false },
                new ZoneProp { Id = "gang_crates_2", Kind = PropKind.CrateBarricade, Label = "Supply Crates", Hint = "Cover barricade", TileX = 10, TileY = 9, Interactive = false },
                new ZoneProp { Id = "gang_crates_3", Kind = PropKind.CrateBarricade, Label = "Supply Crates", Hint = "Cover barricade", TileX = 14, TileY = 10, Interactive = false },
                new ZoneProp { Id = "gang_exit_door", Kind = PropKind.SideDoor, TileX = 0, TileY = 6, Facing = Direction.E, Interactive = false }
            ]
        };
    }

    /// <summary>
    /// A long lawn dressed for Civic Day. The path swings south round two old willows and ends at a gap in the hedge. Stalls
    /// and benches stand back from it with their fronts to the crowd, so the way along it is always clear.
    /// </summary>
    private static ZoneDefinition BuildCivicDay()
    {
        const int w = 72, h = 15;
        var tiles = FillGrid(w, h, ZoneTileKind.Grass, ZoneTileKind.HedgeWall, ZoneTileKind.BrickWall);
        for (var x = 0; x < w; x++) tiles[x] = ZoneTileKind.BrickWall;
        foreach (var x in new[] { 4, 13, 27, 34, 45, 54, 63 }) PaintRect(tiles, w, x, 12, 4, 2, ZoneTileKind.GrassLeaves);
        for (var x = 1; x < w; x++)
        {
            var south = x switch { < 21 => 0, < 24 => 1, < 38 => 2, < 41 => 1, _ => 0 };
            PaintRect(tiles, w, x, 6 + south, 1, 4, ZoneTileKind.CobblePath);
        }

        return new ZoneDefinition
        {
            Id = ZoneId.CivicDay,
            DisplayName = "Civic Day",
            Subtitle = "One badge, one dog suit",
            Width = w,
            Height = h,
            DefaultSpawnX = 3.5f,
            DefaultSpawnY = 8.0f,
            Tiles = tiles,
            Props =
            [
                Scenery("civic_bench_1", PropKind.TrainingBench, 4, 3),
                Scenery("civic_planter_1", PropKind.FlowerPlanter, 8, 4),
                Scenery("civic_planter_2", PropKind.FlowerPlanter, 11, 4),
                Scenery("civic_stall_1", PropKind.CottonCandyStall, 16, 4),
                Scenery("civic_crates_1", PropKind.CrateBarricade, 19, 4),
                Scenery("civic_bench_2", PropKind.TrainingBench, 23, 3),
                Scenery("civic_tree_1", PropKind.WillowTree, 26, 6),
                Scenery("civic_planter_3", PropKind.FlowerPlanter, 29, 6),
                Scenery("civic_planter_4", PropKind.FlowerPlanter, 32, 6),
                Scenery("civic_tree_2", PropKind.WillowTree, 34, 6),
                Scenery("civic_bench_3", PropKind.TrainingBench, 38, 3),
                Scenery("civic_stall_2", PropKind.CottonCandyStall, 45, 4),
                Scenery("civic_crates_2", PropKind.CrateBarricade, 48, 4),
                Scenery("civic_bench_4", PropKind.TrainingBench, 54, 3),
                Scenery("civic_planter_5", PropKind.FlowerPlanter, 67, 4),
                Scenery("civic_planter_6", PropKind.FlowerPlanter, 69, 4),
                Scenery("civic_tree_3", PropKind.WillowTree, 7, 12),
                Scenery("civic_tree_4", PropKind.WillowTree, 47, 12),
                Scenery("civic_tree_5", PropKind.WillowTree, 65, 12)
            ]
        };

        static ZoneProp Scenery(string id, PropKind kind, int tileX, int tileY) =>
            new() { Id = id, Kind = kind, TileX = tileX, TileY = tileY, Interactive = false };
    }

    /// <summary>The front gate. Its floor is the title picture, so only the road and the path up to the gate are open.</summary>
    private static ZoneDefinition BuildSchoolGate()
    {
        const int w = 25, h = 15;
        var tiles = new ZoneTileKind[w * h];
        PaintRect(tiles, w, 0, 0, w, h, ZoneTileKind.PaintedWall);
        PaintRect(tiles, w, 0, 14, w, 1, ZoneTileKind.PaintedGround);
        PaintRect(tiles, w, 9, 13, 7, 1, ZoneTileKind.PaintedGround);
        PaintRect(tiles, w, 10, 12, 5, 1, ZoneTileKind.PaintedGround);

        return new ZoneDefinition
        {
            Id = ZoneId.SchoolGate,
            DisplayName = "Willow Creek Gate",
            Subtitle = "Golden hour, one trunk",
            Width = w,
            Height = h,
            DefaultSpawnX = 2.4f,
            DefaultSpawnY = 13.9f,
            Tiles = tiles
        };
    }
}
