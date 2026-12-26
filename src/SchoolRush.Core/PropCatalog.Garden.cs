namespace SchoolRush.Core;

/// <summary>Cells of act1-garden.png, as printed by tools/build_garden_art.py.</summary>
public static class GardenArt
{
    public static readonly IReadOnlyDictionary<string, PropSprite> Cells = new Dictionary<string, PropSprite>
    {
        ["auto_feeder"] = new(PropSheet.Garden, 343, 235, 60, 64),
        ["bed"] = new(PropSheet.Garden, 151, 235, 94, 67),
        ["brass_pump"] = new(PropSheet.Garden, 252, 325, 30, 56),
        ["clover_basket_full"] = new(PropSheet.Garden, 394, 387, 26, 24),
        ["clover_patch"] = new(PropSheet.Garden, 32, 325, 94, 58),
        ["drip_hoses"] = new(PropSheet.Garden, 247, 235, 94, 67),
        ["drip_manifold"] = new(PropSheet.Garden, 0, 325, 30, 60),
        ["egg_basket"] = new(PropSheet.Garden, 422, 387, 26, 24),
        ["egg_basket_full"] = new(PropSheet.Garden, 450, 387, 26, 24),
        ["fence_corner"] = new(PropSheet.Garden, 242, 387, 20, 28),
        ["fence_e"] = new(PropSheet.Garden, 344, 325, 8, 54),
        ["fence_s"] = new(PropSheet.Garden, 264, 387, 32, 28),
        ["gate_far_e"] = new(PropSheet.Garden, 70, 235, 31, 76),
        ["gate_near_e"] = new(PropSheet.Garden, 201, 0, 18, 130),
        ["gate_s"] = new(PropSheet.Garden, 0, 235, 68, 88),
        ["greenhouse_front"] = new(PropSheet.Garden, 0, 0, 187, 233),
        ["greenhouse_side"] = new(PropSheet.Garden, 189, 0, 10, 164),
        ["hay_trough"] = new(PropSheet.Garden, 118, 387, 60, 32),
        ["hay_trough_empty"] = new(PropSheet.Garden, 180, 387, 60, 32),
        ["hen_coop"] = new(PropSheet.Garden, 317, 0, 94, 96),
        ["mist_pipe"] = new(PropSheet.Garden, 78, 423, 94, 14),
        ["painted_coop"] = new(PropSheet.Garden, 413, 0, 94, 96),
        ["painted_hutch"] = new(PropSheet.Garden, 128, 325, 60, 58),
        ["pavilion"] = new(PropSheet.Garden, 221, 0, 94, 124),
        ["pen_gate"] = new(PropSheet.Garden, 0, 387, 116, 34),
        ["rabbit_hutch"] = new(PropSheet.Garden, 190, 325, 60, 58),
        ["scarecrow"] = new(PropSheet.Garden, 103, 235, 46, 68),
        ["seed_crate"] = new(PropSheet.Garden, 284, 325, 58, 56),
        ["staked_ground"] = new(PropSheet.Garden, 405, 235, 94, 62),
        ["straw"] = new(PropSheet.Garden, 298, 387, 94, 28),
        ["tool_rack"] = new(PropSheet.Garden, 354, 325, 58, 50),
        ["vane_0"] = new(PropSheet.Garden, 478, 387, 24, 20),
        ["vane_1"] = new(PropSheet.Garden, 0, 423, 24, 20),
        ["vane_2"] = new(PropSheet.Garden, 26, 423, 24, 20),
        ["vane_3"] = new(PropSheet.Garden, 52, 423, 24, 20),
        ["water_barrel"] = new(PropSheet.Garden, 414, 325, 28, 44)
    };
}

public static partial class PropCatalog
{
    private static PropDefinition? BuildGardenProp(PropKind kind)
    {
        return kind switch
        {
            // Two posts with a rose arch over them. From the side, people walk between the far post, which has the open
            // gate folded back along the path from it, and the near one.
            PropKind.GardenGate => Floor(kind, false,
                S(new PropView(2, 1, [new WorldRect(0, 20 * Px, 8 * Px, 12 * Px), new WorldRect(56 * Px, 20 * Px, 8 * Px, 12 * Px)], [new(Art("gate_s"), 1)], null)),
                Sides(new PropView(1, 2, [new WorldRect(2 * Px, 0, 30 * Px, 8 * Px), new WorldRect(2 * Px, 56 * Px, 8 * Px, 8 * Px)],
                    [new(Art("gate_far_e"), 0.25f, 1, -56), new(Art("gate_near_e"), 2, -10)], null))),

            // The fence is solid from just above the middle of its tile, so nobody who plans a way tile by tile walks into it.
            PropKind.TimberFence => Floor(kind, false,
                S(new PropView(1, 1, [new WorldRect(0, 14 * Px, 32 * Px, 18 * Px)], [new(Art("fence_s"), 31 * Px, 0, 1)], null)),
                Sides(Block(1, 1, 8, 0, Art("fence_e")))),

            // Joins a fence running east to one running south.
            PropKind.TimberFenceCorner => Floor(kind, false,
                S(new PropView(1, 1, [new WorldRect(12 * Px, 14 * Px, 20 * Px, 18 * Px)], [new(Art("fence_corner"), 1, 6)], null))),

            // It stands open, with a leaf folded back in front of the fence on each side, so only the posts are in the way.
            PropKind.PenGate => Floor(kind, false,
                S(new PropView(2, 1, [new WorldRect(0, 14 * Px, 6 * Px, 18 * Px), new WorldRect(58 * Px, 14 * Px, 6 * Px, 18 * Px)], [new(Art("pen_gate"), 1)], null))),

            PropKind.GardenBed => Floor(kind, false, S(Deep(3, 2, 94, Art("bed")))),
            PropKind.StakedGround => Flat(kind, S(Laid(3, 2, Art("staked_ground"), -1))),
            PropKind.SeedCrate => Floor(kind, false, S(Block(2, 1, 56, 8, Art("seed_crate"), Direction.S))),
            PropKind.WaterBarrel => Floor(kind, false, S(Block(1, 1, 26, 14, Art("water_barrel")))),
            PropKind.ToolRack => Define(kind, PropMount.Wall, false, [S(Hung(2, 1, Art("tool_rack"), -4))]),
            PropKind.HenCoop => Floor(kind, true, S(Deep(3, 2, 90, Art("hen_coop"), Direction.S))),
            PropKind.RabbitHutch => Floor(kind, true, S(Block(2, 1, 56, 8, Art("rabbit_hutch"), Direction.S))),

            // This, the feeder and the egg basket back right up to a fence, with no gap behind them to get a foot caught in.
            PropKind.HayTrough => Floor(kind, false, S(Block(2, 1, 56, 0, Art("hay_trough"), Direction.S))),
            PropKind.StrawBedding => Flat(kind, S(Laid(3, 1, Art("straw"), -2))),
            PropKind.BrassPump => Floor(kind, false, S(Block(1, 1, 28, 12, Art("brass_pump")))),
            PropKind.DripManifold => Floor(kind, false, S(Block(1, 1, 28, 12, Art("drip_manifold")))),
            PropKind.PaintedCoop => Floor(kind, true, S(Deep(3, 2, 90, Art("painted_coop"), Direction.S))),
            PropKind.PavilionCoop => Floor(kind, true, S(Deep(3, 2, 90, Art("pavilion"), Direction.S))),
            PropKind.PaintedHutch => Floor(kind, true, S(Block(2, 1, 56, 8, Art("painted_hutch"), Direction.S))),
            PropKind.AutoFeeder => Floor(kind, false, S(Block(2, 1, 56, 0, Art("auto_feeder"), Direction.S))),
            PropKind.EggBasket => Floor(kind, false, S(Block(1, 1, 20, 0, Art("egg_basket"), Direction.S))),
            PropKind.CloverBasket => Floor(kind, false, S(Block(1, 1, 20, 14, Art("egg_basket")))),
            PropKind.CloverPatch => Flat(kind, S(Laid(3, 2, Art("clover_patch"), -3))),

            // The front and the roof are one picture, which clears for whoever is inside. Its walls reach the middle of
            // their tiles, so anyone planning a way tile by tile goes round to the door.
            PropKind.GreenhouseFront => Floor(kind, true,
                S(new PropView(7, 1, [new WorldRect(0.7f, 0.2f, 2.2f, 0.4f), new WorldRect(4.1f, 0.2f, 2.2f, 0.4f)], [new(Art("greenhouse_front"), 0.6f, 0, -13)], null))),
            PropKind.GreenhouseSide => Floor(kind, false, S(GlassWall()), Sides(GlassWall())),

            PropKind.Scarecrow => Floor(kind, true, S(Block(1, 1, 10, 14, Art("scarecrow")))),
            _ => null
        };

        static PropSprite Art(string cell) => GardenArt.Cells[cell];

        static PropView GlassWall() => new(1, 5, [new WorldRect(0.7f, 0, 0.3f, 5)], [new(Art("greenhouse_side"), 5, 11)], null);
    }
}
