namespace SchoolRush.Core;

/// <param name="FromTier">The tier of the garden this bed is built at.</param>
public readonly record struct GardenBedSpot(int TileX, int TileY, int FromTier);

/// <summary>
/// The kitchen garden west of the courtyard. One cobbled path runs in from the gate, with a branch up to the tools under
/// the school wall and one down between the beds. The animals have the sunny corner by the south hedge. Nothing people
/// use is in the top corners, where the HUD would cover it.
/// </summary>
public static class SchoolGarden
{
    public static readonly IReadOnlyList<GardenBedSpot> Beds = [new(3, 10, 1), new(8, 10, 1), new(3, 4, 2)];

    /// <summary>Where each animal on <see cref="AnimalSystem.Roster"/> starts out, inside the pen.</summary>
    public static readonly IReadOnlyList<ScenePoint> AnimalSpots = [new(18.8f, 12.3f), new(17.0f, 12.8f), new(19.6f, 13.2f), new(15.2f, 13.0f), new(16.2f, 11.6f), new(18.0f, 13.6f)];

    /// <summary>The open ground inside the pen's fence.</summary>
    public static readonly WorldRect Pen = new(14f, 10f, 9f, 5f);

    /// <summary>Between the beds and the pen, looking the rows over.</summary>
    public static readonly NpcPlacement TendingTheBeds = new(ZoneId.SchoolGarden, 12.0f, 10.4f, Direction.W);

    /// <summary>Clara's morning, on the grass between the path and the second bed.</summary>
    public static readonly NpcPlacement AboveTheBeds = new(ZoneId.SchoolGarden, 9.5f, 9.0f, Direction.S);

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
                new ZoneProp { Id = "garden_barrel", Kind = PropKind.WaterBarrel, Label = "Garden Water Barrel", Hint = "Fill the watering can", TileX = 12, TileY = 2 },
                Scenery("garden_tools", PropKind.ToolRack, 13, 1),
                .. Beds.Select((bed, i) => new ZoneProp
                {
                    Id = $"garden_bed_{i + 1}", Kind = PropKind.GardenBed, Label = "Garden Bed", Hint = "Six squares of good dark soil",
                    TileX = bed.TileX, TileY = bed.TileY, Tiers = bed.FromTier > 1 ? new(CampusUpgradeKind.GardenBeds, bed.FromTier) : null
                }),
                new ZoneProp { Id = "garden_staked_bed", Kind = PropKind.StakedGround, Label = "Staked-out Ground", Hint = "Room for a third bed", TileX = 3, TileY = 4, Tiers = new(CampusUpgradeKind.GardenBeds, 1, 1) },
                new ZoneProp { Id = "garden_scarecrow", Kind = PropKind.Scarecrow, Label = "Scarecrow", Hint = "On watch", TileX = 9, TileY = 13 },
                new ZoneProp { Id = "garden_bench", Kind = PropKind.TrainingBench, Label = "Garden Bench", Hint = "Catch your breath (+Stamina)", TileX = 15, TileY = 4 },
                Scenery("garden_tree", PropKind.WillowTree, 20, 4),
                Scenery("garden_planter", PropKind.FlowerPlanter, 22, 6),

                Scenery("pen_corner", PropKind.TimberFenceCorner, 13, 9),
                Scenery("pen_fence_n1", PropKind.TimberFence, 14, 9),
                Scenery("pen_gate", PropKind.PenGate, 15, 9),
                .. Enumerable.Range(17, 6).Select(x => Scenery($"pen_fence_n{x - 15}", PropKind.TimberFence, x, 9)),
                .. Enumerable.Range(10, 5).Select(y => Scenery($"pen_fence_w{y - 9}", PropKind.TimberFence, 13, y, Direction.E)),
                new ZoneProp { Id = "pen_trough", Kind = PropKind.HayTrough, Label = "Hay Trough", Hint = "Feed everyone", TileX = 17, TileY = 10 },
                new ZoneProp { Id = "pen_coop", Kind = PropKind.HenCoop, Label = "Hen Coop", Hint = "Cluckers and Pippin live here", TileX = 20, TileY = 10 },
                Scenery("pen_straw", PropKind.StrawBedding, 20, 12),
                new ZoneProp { Id = "pen_hutch", Kind = PropKind.RabbitHutch, Label = "Rabbit Hutch", Hint = "Clover and Mochi live here", TileX = 21, TileY = 13 }
            ]
        };

        void Pave(int x, int y, int width, int height) => WillowCreekWorld.PaintRect(tiles, w, x, y, width, height, ZoneTileKind.CobblePath);

        static ZoneProp Scenery(string id, PropKind kind, int tileX, int tileY, Direction facing = Direction.S) =>
            new() { Id = id, Kind = kind, TileX = tileX, TileY = tileY, Facing = facing, Interactive = false };
    }
}
