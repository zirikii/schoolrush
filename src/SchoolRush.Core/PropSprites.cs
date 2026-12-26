namespace SchoolRush.Core;

public enum PropSheet { Furniture, Act1Props, Act1Facings, Act1Fixtures, Garden, Music, Cozy, Keepsakes }

/// <summary>One view's cell in a sprite sheet, trimmed to its opaque pixels.</summary>
public readonly record struct PropSprite(PropSheet Sheet, int X, int Y, int W, int H, bool Mirrored = false);

/// <summary>
/// Prop sprite cells by view name. Facing cells are printed into act1-art-bounds.json by
/// tools/process_act1_art.py, and a test keeps this table equal to that file.
/// </summary>
public static class PropSprites
{
    public static readonly IReadOnlyDictionary<string, PropSprite> Facings = new Dictionary<string, PropSprite>
    {
        ["air_vent_e"] = new(PropSheet.Act1Facings, 352, 198, 30, 56),
        ["air_vent_s"] = new(PropSheet.Act1Facings, 0, 318, 46, 44),
        ["banner_e"] = new(PropSheet.Act1Facings, 42, 262, 10, 52),
        ["bed_e"] = new(PropSheet.Act1Facings, 384, 198, 64, 56),
        ["bed_n"] = new(PropSheet.Act1Facings, 257, 0, 58, 82),
        ["bed_s"] = new(PropSheet.Act1Facings, 381, 0, 58, 78),
        ["bleachers_e"] = new(PropSheet.Act1Facings, 0, 0, 36, 122),
        ["bleachers_n"] = new(PropSheet.Act1Facings, 136, 198, 82, 60),
        ["confetti_cannon_e"] = new(PropSheet.Act1Facings, 48, 318, 62, 44),
        ["confetti_cannon_n"] = new(PropSheet.Act1Facings, 356, 124, 38, 62),
        ["confetti_cannon_s"] = new(PropSheet.Act1Facings, 450, 198, 46, 56),
        ["corkboard_disguised_s"] = new(PropSheet.Act1Facings, 360, 262, 58, 48),
        ["corkboard_e"] = new(PropSheet.Act1Facings, 204, 124, 14, 66),
        ["corkboard_s"] = new(PropSheet.Act1Facings, 420, 262, 58, 48),
        ["door_e"] = new(PropSheet.Act1Facings, 241, 0, 14, 86),
        ["door_s"] = new(PropSheet.Act1Facings, 396, 124, 36, 62),
        ["dunk_tank_s"] = new(PropSheet.Act1Facings, 290, 124, 64, 63),
        ["fair_arch_e"] = new(PropSheet.Act1Facings, 53, 0, 38, 112),
        ["fair_arch_s"] = new(PropSheet.Act1Facings, 93, 0, 126, 112),
        ["fence_e"] = new(PropSheet.Act1Facings, 38, 0, 13, 118),
        ["fence_s"] = new(PropSheet.Act1Facings, 399, 318, 96, 33),
        ["funhouse_mirror_e"] = new(PropSheet.Act1Facings, 0, 124, 26, 72),
        ["funhouse_mirror_s"] = new(PropSheet.Act1Facings, 76, 124, 46, 70),
        ["lamp"] = new(PropSheet.Act1Facings, 480, 262, 24, 46),
        ["lockbox_e"] = new(PropSheet.Act1Facings, 220, 198, 28, 60),
        ["lockbox_s"] = new(PropSheet.Act1Facings, 0, 262, 40, 54),
        ["locker_e"] = new(PropSheet.Act1Facings, 264, 124, 24, 64),
        ["locker_s"] = new(PropSheet.Act1Facings, 220, 124, 30, 66),
        ["notice_board_e"] = new(PropSheet.Act1Facings, 252, 124, 10, 66),
        ["poster_e"] = new(PropSheet.Act1Facings, 112, 318, 7, 44),
        ["poster_s"] = new(PropSheet.Act1Facings, 121, 318, 30, 42),
        ["punching_bag_e"] = new(PropSheet.Act1Facings, 250, 198, 34, 58),
        ["rug_e"] = new(PropSheet.Act1Facings, 434, 124, 62, 62),
        ["rug_s"] = new(PropSheet.Act1Facings, 0, 198, 62, 62),
        ["school_desk_e"] = new(PropSheet.Act1Facings, 153, 318, 24, 40),
        ["school_desk_n"] = new(PropSheet.Act1Facings, 243, 318, 30, 36),
        ["school_desk_s"] = new(PropSheet.Act1Facings, 275, 318, 30, 36),
        ["shed_gate_e"] = new(PropSheet.Act1Facings, 221, 0, 18, 96),
        ["shed_gate_s"] = new(PropSheet.Act1Facings, 286, 198, 64, 57),
        ["sparring_mat_e"] = new(PropSheet.Act1Facings, 64, 198, 38, 62),
        ["sparring_mat_s"] = new(PropSheet.Act1Facings, 179, 318, 62, 38),
        ["study_desk_e"] = new(PropSheet.Act1Facings, 317, 0, 30, 80),
        ["study_desk_n"] = new(PropSheet.Act1Facings, 54, 262, 60, 52),
        ["study_desk_s"] = new(PropSheet.Act1Facings, 116, 262, 60, 52),
        ["teacher_desk_e"] = new(PropSheet.Act1Facings, 349, 0, 30, 80),
        ["teacher_desk_n"] = new(PropSheet.Act1Facings, 234, 262, 60, 50),
        ["teacher_desk_s"] = new(PropSheet.Act1Facings, 296, 262, 62, 49),
        ["trophy_case_e"] = new(PropSheet.Act1Facings, 104, 198, 30, 62),
        ["trophy_case_s"] = new(PropSheet.Act1Facings, 178, 262, 54, 52),
        ["trunk_e"] = new(PropSheet.Act1Facings, 176, 124, 26, 68),
        ["trunk_n"] = new(PropSheet.Act1Facings, 307, 318, 44, 34),
        ["trunk_s"] = new(PropSheet.Act1Facings, 353, 318, 44, 34),
        ["vending_e"] = new(PropSheet.Act1Facings, 473, 0, 28, 74),
        ["vending_s"] = new(PropSheet.Act1Facings, 28, 124, 46, 72),
        ["wardrobe_e"] = new(PropSheet.Act1Facings, 441, 0, 30, 76),
        ["wardrobe_s"] = new(PropSheet.Act1Facings, 124, 124, 50, 70)
    };

    /// <summary>Single-view art on the older sheets, named as in act1-art-bounds.json.</summary>
    public static readonly IReadOnlyDictionary<string, PropSprite> Act1 = new Dictionary<string, PropSprite>
    {
        ["punching_bag"] = new(PropSheet.Act1Props, 128, 19, 32, 45),
        ["mop_bucket"] = new(PropSheet.Act1Props, 325, 0, 21, 32),
        ["club_signboard"] = new(PropSheet.Act1Props, 355, 0, 58, 48),
        ["willow_tree"] = new(PropSheet.Act1Props, 0, 76, 96, 100),
        ["bleachers_stash"] = new(PropSheet.Act1Props, 231, 64, 81, 64),
        ["boiler_furnace"] = new(PropSheet.Act1Props, 51, 176, 57, 80),
        ["wooden_crates"] = new(PropSheet.Act1Props, 122, 176, 43, 48),
        ["red_chalk_banner"] = new(PropSheet.Act1Props, 189, 176, 37, 48),
        ["fair_booth_tent"] = new(PropSheet.Act1Props, 246, 176, 83, 80)
    };

    public static readonly PropSprite Planter = new(PropSheet.Furniture, 64, 152, 32, 40);

    /// <summary>The platform from the props sheet with its tank on top, from tools/build_world_fixtures.py.</summary>
    public static readonly PropSprite WaterTower = new(PropSheet.Act1Fixtures, 420, 40, 83, 136);

    public static PropSprite Chair(Direction facing) => facing switch
    {
        Direction.N => new(PropSheet.Furniture, 7, 402, 17, 30),
        Direction.E => new(PropSheet.Furniture, 39, 402, 18, 30),
        Direction.S => new(PropSheet.Furniture, 71, 402, 17, 30),
        Direction.W => new(PropSheet.Furniture, 103, 402, 18, 30),
        _ => throw new ArgumentOutOfRangeException(nameof(facing), facing, null)
    };
}
