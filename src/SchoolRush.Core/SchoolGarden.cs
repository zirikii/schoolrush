namespace SchoolRush.Core;

/// <param name="FromTier">The tier of the garden this bed is built at.</param>
public readonly record struct GardenBedSpot(int TileX, int TileY, int FromTier);

/// <summary>Where one animal goes for something, and which way it faces there.</summary>
public readonly record struct AnimalPlace(float X, float Y, Direction Facing);

/// <summary>
/// The kitchen garden west of the courtyard. One cobbled path runs in from the gate, with a branch up to the tools under
/// the school wall and one down between the beds. The animals have the sunny corner by the south hedge. Nothing people
/// use is in the top corners, where the HUD would cover it. The greenhouse leans on the school wall over the bed in the
/// north-west, with its door on the end of the path.
/// </summary>
public static class SchoolGarden
{
    public static readonly IReadOnlyList<GardenBedSpot> Beds = [new(3, 10, 1), new(8, 10, 1), new(3, 4, 2)];

    /// <summary>The bed that ends up under glass.</summary>
    public const int GreenhouseBed = 2;

    /// <summary>The floor inside the greenhouse, from wall to wall.</summary>
    public static readonly WorldRect Greenhouse = new(2f, 2f, 5f, 5f);

    /// <summary>Where the front of the greenhouse stands, for sorting what hangs under its roof.</summary>
    public const float GreenhouseFrontY = 7.6f;

    /// <summary>The middle of the greenhouse door, which is always open.</summary>
    public const float GreenhouseDoorX = 4.5f;

    /// <summary>Where each animal on <see cref="AnimalSystem.Roster"/> starts out, inside the pen.</summary>
    public static readonly IReadOnlyList<ScenePoint> AnimalSpots = [new(18.8f, 12.3f), new(17.0f, 12.8f), new(19.6f, 13.2f), new(15.2f, 13.0f), new(16.2f, 11.6f), new(18.0f, 13.6f)];

    /// <summary>Along the front of the trough, and one at its end. There is room for all of them at once.</summary>
    public static readonly IReadOnlyList<AnimalPlace> TroughPlaces =
        [new(17.1f, 10.8f, Direction.N), new(17.7f, 10.8f, Direction.N), new(18.3f, 10.8f, Direction.N), new(18.9f, 10.8f, Direction.N), new(16.55f, 10.4f, Direction.E), new(19.5f, 10.95f, Direction.W)];

    /// <summary>The hens settle on the straw by the coop, and the bunnies in front of their hutch.</summary>
    public static readonly IReadOnlyList<AnimalPlace> SleepingPlaces =
        [new(20.6f, 12.22f, Direction.E), new(21.3f, 12.28f, Direction.W), new(21.25f, 13.9f, Direction.E), new(21.9f, 13.95f, Direction.W), new(22.1f, 12.22f, Direction.W), new(22.55f, 13.9f, Direction.W)];

    /// <summary>The open ground inside the pen's fence.</summary>
    public static readonly WorldRect Pen = new(14f, 10f, 9f, 5f);

    /// <summary>Between the beds and the pen, looking the rows over.</summary>
    public static readonly NpcPlacement TendingTheBeds = new(ZoneId.SchoolGarden, 12.0f, 10.4f, Direction.W);

    /// <summary>Clara's morning, looking along the rows from the end of the second bed. Every square stays free to work on.</summary>
    public static readonly NpcPlacement BesideTheBeds = new(ZoneId.SchoolGarden, 12.0f, 9.0f, Direction.W);

    /// <summary>Clara's afternoon, looking in over the fence. She leaves the gate itself and half the path free.</summary>
    public static readonly NpcPlacement ByThePen = new(ZoneId.SchoolGarden, 14.4f, 8.4f, Direction.S);

    public static ZoneDefinition BuildZone()
    {
        const int w = 24, h = 16;
        var tiles = WillowCreekWorld.FillGrid(w, h, ZoneTileKind.Grass, ZoneTileKind.HedgeWall, ZoneTileKind.BrickWall);
        for (var x = 0; x < w; x++) tiles[x] = ZoneTileKind.BrickWall;
        Pave(4, 7, 20, 2);
        Pave(8, 2, 6, 2);
        Pave(10, 4, 2, 3);
        Pave(6, 9, 2, 4);
        Pave(15, 9, 2, 1);
        WillowCreekWorld.PaintRect(tiles, w, 19, 4, 4, 2, ZoneTileKind.GrassLeaves);

        return new ZoneDefinition
        {
            Id = ZoneId.SchoolGarden,
            DisplayName = "School Garden",
            Subtitle = "Raised beds, a warm coop, and dirt under the badge",
            Width = w,
            Height = h,
            DefaultSpawnX = 20.4f,
            DefaultSpawnY = 7.8f,
            Tiles = tiles,
            Portals =
            [
                new ZonePortal
                {
                    Id = "garden_to_courtyard",
                    Label = "Garden Gate",
                    TileX = 22,
                    TileY = 7,
                    TileW = 2,
                    TileH = 2,
                    TargetZone = ZoneId.Courtyard,
                    TargetX = 2.6f,
                    TargetY = 7.8f,
                    TargetFacing = Direction.E
                }
            ],
            Props =
            [
                Scenery("garden_gate", PropKind.GardenGate, 23, 7, Direction.W),
                new ZoneProp { Id = "garden_crate", Kind = PropKind.SeedCrate, Label = "Seed & Produce Crate", Hint = "Seeds, feed, and what the kitchen will buy", TileX = 9, TileY = 2 },
                new ZoneProp { Id = "garden_barrel", Kind = PropKind.WaterBarrel, Label = "Garden Water Barrel", Hint = "Fill the watering can", TileX = 12, TileY = 2, Tiers = new(CampusUpgradeKind.GardenBeds, 1, 1) },
                new ZoneProp { Id = "garden_pump", Kind = PropKind.BrassPump, Label = "Brass Pump", Hint = "Fill the watering can", TileX = 12, TileY = 2, Tiers = new(CampusUpgradeKind.GardenBeds, 2, 2) },
                new ZoneProp { Id = "garden_manifold", Kind = PropKind.DripManifold, Label = "Auto-Drip Manifold", Hint = "Waters every bed at dawn", TileX = 12, TileY = 2, Tiers = new(CampusUpgradeKind.GardenBeds, 3) },
                Scenery("garden_tools", PropKind.ToolRack, 13, 1),
                .. Beds.Select((bed, i) => new ZoneProp
                {
                    Id = $"garden_bed_{i + 1}", Kind = PropKind.GardenBed, Label = "Garden Bed", Hint = "Six squares of good dark soil",
                    // Players work on its plots, one at a time, and not on the bed as a whole.
                    Interactive = false, TileX = bed.TileX, TileY = bed.TileY, Tiers = bed.FromTier > 1 ? new(CampusUpgradeKind.GardenBeds, bed.FromTier) : null
                }),
                new ZoneProp { Id = "garden_staked_bed", Kind = PropKind.StakedGround, Label = "Staked-out Ground", Hint = "Room for a third bed", TileX = 3, TileY = 4, Tiers = new(CampusUpgradeKind.GardenBeds, 1, 1) },
                Glass("greenhouse_west", PropKind.GreenhouseSide, 1, 2, Direction.E),
                Glass("greenhouse_east", PropKind.GreenhouseSide, 7, 2, Direction.W),
                Glass("greenhouse_front", PropKind.GreenhouseFront, 1, 7),
                new ZoneProp { Id = "garden_scarecrow", Kind = PropKind.Scarecrow, Label = "Scarecrow", Hint = "On watch", TileX = 9, TileY = 13 },
                new ZoneProp { Id = "garden_bench", Kind = PropKind.TrainingBench, Label = "Garden Bench", Hint = "Catch your breath (+Stamina)", TileX = 15, TileY = 4 },
                Scenery("garden_tree", PropKind.WillowTree, 20, 4),
                Scenery("garden_planter", PropKind.FlowerPlanter, 22, 6),

                Scenery("pen_corner", PropKind.TimberFenceCorner, 13, 9),
                Scenery("pen_fence_n1", PropKind.TimberFence, 14, 9),
                Scenery("pen_gate", PropKind.PenGate, 15, 9),
                .. Enumerable.Range(17, 6).Select(x => Scenery($"pen_fence_n{x - 15}", PropKind.TimberFence, x, 9)),
                .. Enumerable.Range(10, 5).Select(y => Scenery($"pen_fence_w{y - 9}", PropKind.TimberFence, 13, y, Direction.E)),
                InThePen("pen_trough", PropKind.HayTrough, "Hay Trough", "Feed everyone", 17, 10, 1, 2),
                InThePen("pen_feeder", PropKind.AutoFeeder, "Auto-Feeder Trough", "Fills itself every morning", 17, 10, 3),
                InThePen("pen_coop", PropKind.HenCoop, "Hen Coop", "Cluckers and Pippin live here", 20, 10, 1, 1),
                InThePen("pen_coop_painted", PropKind.PaintedCoop, "Barn-Red Coop", "Cluckers, Pippin and Button live here", 20, 10, 2, 2),
                InThePen("pen_coop_pavilion", PropKind.PavilionCoop, "Willow Pavilion", "Cluckers, Pippin and Button live here", 20, 10, 3),
                new ZoneProp { Id = "pen_eggs", Kind = PropKind.EggBasket, Label = "Egg Basket", Hint = "This morning's eggs", TileX = 19, TileY = 10 },
                Scenery("pen_straw", PropKind.StrawBedding, 20, 12),
                new ZoneProp { Id = "pen_clover_patch", Kind = PropKind.CloverPatch, TileX = 14, TileY = 13, Interactive = false, Tiers = new(CampusUpgradeKind.AnimalPen, 2) },
                InThePen("pen_hutch", PropKind.RabbitHutch, "Rabbit Hutch", "Clover and Mochi live here", 21, 13, 1, 1),
                InThePen("pen_hutch_painted", PropKind.PaintedHutch, "Barn-Red Hutch", "Clover, Mochi and Biscuit live here", 21, 13, 2),
                new ZoneProp { Id = "pen_clover", Kind = PropKind.CloverBasket, Label = "Clover Basket", Hint = "What the bunnies left", TileX = 20, TileY = 13 }
            ]
        };

        void Pave(int x, int y, int width, int height) => WillowCreekWorld.PaintRect(tiles, w, x, y, width, height, ZoneTileKind.CobblePath);

        static ZoneProp Scenery(string id, PropKind kind, int tileX, int tileY, Direction facing = Direction.S) =>
            new() { Id = id, Kind = kind, TileX = tileX, TileY = tileY, Facing = facing, Interactive = false };

        static ZoneProp Glass(string id, PropKind kind, int tileX, int tileY, Direction facing = Direction.S) =>
            new() { Id = id, Kind = kind, TileX = tileX, TileY = tileY, Facing = facing, Interactive = false, Tiers = new(CampusUpgradeKind.GardenBeds, GardenSystem.DripTier) };

        static ZoneProp InThePen(string id, PropKind kind, string label, string hint, int tileX, int tileY, int fromTier, int toTier = int.MaxValue) =>
            new() { Id = id, Kind = kind, Label = label, Hint = hint, TileX = tileX, TileY = tileY, Tiers = new(CampusUpgradeKind.AnimalPen, fromTier, toTier) };
    }
}
