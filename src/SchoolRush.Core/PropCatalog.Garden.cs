namespace SchoolRush.Core;

/// <summary>Cells of act1-garden.png, as printed by tools/build_garden_art.py.</summary>
public static class GardenArt
{
    public static readonly IReadOnlyDictionary<string, PropSprite> Cells = new Dictionary<string, PropSprite>
    {
        ["bed"] = new(PropSheet.Garden, 267, 0, 94, 67),
        ["fence_corner"] = new(PropSheet.Garden, 402, 132, 20, 28),
        ["fence_e"] = new(PropSheet.Garden, 122, 132, 8, 54),
        ["fence_s"] = new(PropSheet.Garden, 424, 132, 32, 28),
        ["gate_far_e"] = new(PropSheet.Garden, 186, 0, 31, 76),
        ["gate_near_e"] = new(PropSheet.Garden, 0, 0, 18, 130),
        ["gate_s"] = new(PropSheet.Garden, 116, 0, 68, 88),
        ["hay_trough"] = new(PropSheet.Garden, 340, 132, 60, 32),
        ["hen_coop"] = new(PropSheet.Garden, 20, 0, 94, 96),
        ["pen_gate"] = new(PropSheet.Garden, 222, 132, 116, 34),
        ["rabbit_hutch"] = new(PropSheet.Garden, 0, 132, 60, 58),
        ["scarecrow"] = new(PropSheet.Garden, 219, 0, 46, 68),
        ["seed_crate"] = new(PropSheet.Garden, 62, 132, 58, 56),
        ["staked_ground"] = new(PropSheet.Garden, 363, 0, 94, 62),
        ["straw"] = new(PropSheet.Garden, 0, 192, 94, 28),
        ["tool_rack"] = new(PropSheet.Garden, 132, 132, 58, 50),
        ["water_barrel"] = new(PropSheet.Garden, 192, 132, 28, 44)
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

            // Backs right up to a fence, with no gap behind it to get a foot caught in.
            PropKind.HayTrough => Floor(kind, false, S(Block(2, 1, 56, 0, Art("hay_trough"), Direction.S))),
            PropKind.StrawBedding => Flat(kind, S(Laid(3, 1, Art("straw"), -2))),
            PropKind.Scarecrow => Floor(kind, true, S(Block(1, 1, 10, 14, Art("scarecrow")))),
            _ => null
        };

        static PropSprite Art(string cell) => GardenArt.Cells[cell];
    }
}
