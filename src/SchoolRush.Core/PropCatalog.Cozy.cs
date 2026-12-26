namespace SchoolRush.Core;

/// <summary>Cells of act1-cozy-props.png, as printed by tools/build_cozy_art.py.</summary>
public static class CozyArt
{
    public static readonly IReadOnlyDictionary<string, PropSprite> Cells = new Dictionary<string, PropSprite>
    {
        ["bag_1_e"] = new(PropSheet.Cozy, 73, 84, 34, 56),
        ["bag_1_s"] = new(PropSheet.Cozy, 109, 84, 36, 56),
        ["bag_2_e"] = new(PropSheet.Cozy, 242, 0, 34, 62),
        ["bag_2_s"] = new(PropSheet.Cozy, 278, 0, 36, 62),
        ["bag_3_e"] = new(PropSheet.Cozy, 96, 0, 40, 68),
        ["bag_3_s"] = new(PropSheet.Cozy, 138, 0, 40, 68),
        ["bunny_cushion"] = new(PropSheet.Cozy, 98, 144, 32, 28),
        ["chamomile_pot"] = new(PropSheet.Cozy, 459, 84, 28, 40),
        ["desk_1_e"] = new(PropSheet.Cozy, 64, 0, 30, 76),
        ["desk_1_n"] = new(PropSheet.Cozy, 253, 84, 60, 46),
        ["desk_1_s"] = new(PropSheet.Cozy, 315, 84, 60, 46),
        ["desk_2_e"] = new(PropSheet.Cozy, 32, 0, 30, 80),
        ["desk_2_n"] = new(PropSheet.Cozy, 0, 84, 60, 58),
        ["desk_2_s"] = new(PropSheet.Cozy, 180, 0, 60, 66),
        ["desk_3_e"] = new(PropSheet.Cozy, 0, 0, 30, 82),
        ["desk_3_n"] = new(PropSheet.Cozy, 380, 0, 62, 60),
        ["desk_3_s"] = new(PropSheet.Cozy, 316, 0, 62, 62),
        ["fairy_lights_e"] = new(PropSheet.Cozy, 62, 84, 9, 58),
        ["fairy_lights_s"] = new(PropSheet.Cozy, 132, 144, 62, 20),
        ["gold_star"] = new(PropSheet.Cozy, 196, 144, 9, 9),
        ["honor_plaque"] = new(PropSheet.Cozy, 187, 84, 64, 48),
        ["honor_shelf_e"] = new(PropSheet.Cozy, 444, 0, 8, 60),
        ["honor_shelf_s"] = new(PropSheet.Cozy, 0, 144, 60, 40),
        ["letters"] = new(PropSheet.Cozy, 207, 144, 160, 5),
        ["planter_bare"] = new(PropSheet.Cozy, 62, 144, 34, 38),
        ["planter_lavender"] = new(PropSheet.Cozy, 147, 84, 38, 50),
        ["planter_marigold"] = new(PropSheet.Cozy, 377, 84, 38, 44),
        ["recital_poster_e"] = new(PropSheet.Cozy, 417, 84, 8, 42),
        ["recital_poster_s"] = new(PropSheet.Cozy, 427, 84, 30, 42)
    };

    /// <summary>The letters in the "letters" cell, in order. Each is 3 px wide and 5 tall, one every 4 px.</summary>
    public const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.-'!";
}

public static partial class PropCatalog
{
    /// <summary>
    /// Every tier of the desk and the bag stands on the same floor, so an upgrade never shuts anybody in and a room
    /// that was fine before it is fine after it.
    /// </summary>
    private static PropDefinition Desk() => Tiered(PropKind.StudyDesk, tier =>
    [
        S(Block(2, 1, 58, 8, Cozy($"desk_{tier}_s"), Direction.S)),
        N(Block(2, 1, 58, 8, Cozy($"desk_{tier}_n"), Direction.N)),
        Sides(Deep(1, 2, 28, Cozy($"desk_{tier}_e"), Direction.E))
    ]);

    private static PropDefinition Bag() => Tiered(PropKind.PunchingBag, tier =>
    [
        S(Block(1, 1, 32, 12, Cozy($"bag_{tier}_s"))),
        Sides(Block(1, 1, 32, 12, Cozy($"bag_{tier}_e")))
    ]);

    private static PropDefinition Tiered(PropKind kind, Func<int, IEnumerable<(Direction, PropView)>[]> viewsOf) =>
        Floor(kind, false, viewsOf(1)) with
        {
            HigherTiers = [.. Enumerable.Range(2, DormCustomization.TopTier - 1).Select(tier => Floor(kind, false, viewsOf(tier)).Views)]
        };

    private static PropDefinition? BuildCozyProp(PropKind kind) => kind switch
    {
        PropKind.HonorPlaque => Define(kind, PropMount.Wall, false, [S(Hung(2, 1, Cozy("honor_plaque"), -8))]),
        PropKind.BarePlanter => Floor(kind, false, S(Block(1, 1, 30, 14, Cozy("planter_bare")))),
        PropKind.MarigoldPlanter => Floor(kind, false, S(Block(1, 1, 30, 14, Cozy("planter_marigold")))),
        PropKind.LavenderPlanter => Floor(kind, false, S(Block(1, 1, 30, 14, Cozy("planter_lavender")))),
        PropKind.ChamomilePot => Floor(kind, false, S(Block(1, 1, 18, 14, Cozy("chamomile_pot")))),
        PropKind.BunnyCushion => Floor(kind, false, S(Block(1, 1, 24, 14, Cozy("bunny_cushion")))),
        PropKind.RecitalPoster => Wall(kind, Hung(1, 1, Cozy("recital_poster_s"), -10), HungSide(1, Cozy("recital_poster_e"), -8)),
        PropKind.HonorRibbonShelf => Wall(kind, Hung(2, 1, Cozy("honor_shelf_s"), -8), HungSide(2, Cozy("honor_shelf_e"), -6)),
        PropKind.FairyLights => Wall(kind, Hung(2, 1, Cozy("fairy_lights_s"), -34), HungSide(2, Cozy("fairy_lights_e"), -8)),
        _ => null
    };

    private static PropSprite Cozy(string cell) => CozyArt.Cells[cell];
}
