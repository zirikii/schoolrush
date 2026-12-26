namespace SchoolRush.Core;

/// <summary>Cells of act1-music.png, as printed by tools/build_music_art.py.</summary>
public static class MusicArt
{
    public static readonly IReadOnlyDictionary<string, PropSprite> Cells = new Dictionary<string, PropSprite>
    {
        ["cedar_panel"] = new(PropSheet.Music, 308, 0, 32, 50),
        ["curtain"] = new(PropSheet.Music, 86, 0, 40, 64),
        ["drum_kit"] = new(PropSheet.Music, 242, 0, 64, 54),
        ["glockenspiel_rig"] = new(PropSheet.Music, 100, 70, 60, 42),
        ["guitar_held"] = new(PropSheet.Music, 288, 70, 34, 22),
        ["guitar_stand"] = new(PropSheet.Music, 342, 0, 24, 50),
        ["guitar_stand_empty"] = new(PropSheet.Music, 368, 0, 24, 50),
        ["instrument_cases"] = new(PropSheet.Music, 0, 0, 58, 68),
        ["mic_stand"] = new(PropSheet.Music, 222, 0, 18, 58),
        ["music_banner"] = new(PropSheet.Music, 426, 0, 24, 44),
        ["music_board"] = new(PropSheet.Music, 0, 70, 98, 44),
        ["pelmet"] = new(PropSheet.Music, 450, 70, 32, 18),
        ["ribbon_bronze"] = new(PropSheet.Music, 346, 70, 11, 19),
        ["ribbon_bronze_medley"] = new(PropSheet.Music, 359, 70, 11, 19),
        ["ribbon_gold"] = new(PropSheet.Music, 372, 70, 11, 19),
        ["ribbon_gold_medley"] = new(PropSheet.Music, 385, 70, 11, 19),
        ["ribbon_ovation"] = new(PropSheet.Music, 398, 70, 11, 19),
        ["ribbon_ovation_medley"] = new(PropSheet.Music, 411, 70, 11, 19),
        ["ribbon_rail"] = new(PropSheet.Music, 34, 116, 62, 9),
        ["ribbon_shelf"] = new(PropSheet.Music, 162, 70, 60, 40),
        ["ribbon_silver"] = new(PropSheet.Music, 424, 70, 11, 19),
        ["ribbon_silver_medley"] = new(PropSheet.Music, 437, 70, 11, 19),
        ["sheet_stand"] = new(PropSheet.Music, 394, 0, 30, 48),
        ["spotlight"] = new(PropSheet.Music, 324, 70, 20, 20),
        ["stage_boards"] = new(PropSheet.Music, 224, 70, 32, 32),
        ["stage_front"] = new(PropSheet.Music, 0, 116, 32, 12),
        ["stage_lamp"] = new(PropSheet.Music, 60, 0, 24, 66),
        ["stage_side"] = new(PropSheet.Music, 258, 70, 4, 32),
        ["stool"] = new(PropSheet.Music, 264, 70, 22, 24),
        ["trophy_stand"] = new(PropSheet.Music, 128, 0, 26, 62),
        ["upright_piano"] = new(PropSheet.Music, 156, 0, 64, 60)
    };

    /// <summary>The rosette for a medal. A medley has a third tail on it.</summary>
    public static string RibbonCell(RecitalMedal medal, bool medley) => "ribbon_" + medal switch
    {
        RecitalMedal.Bronze => "bronze",
        RecitalMedal.Silver => "silver",
        RecitalMedal.Gold => "gold",
        RecitalMedal.StandingOvation => "ovation",
        _ => throw new ArgumentOutOfRangeException(nameof(medal), medal, null)
    } + (medley ? "_medley" : "");
}

public static partial class PropCatalog
{
    private static PropDefinition? BuildMusicProp(PropKind kind)
    {
        return kind switch
        {
            // Everything on thin legs is solid to just above the middle of its tile. With less than that, someone who stands
            // against the back of it is nearer to the tile in front, and routes would send them straight through.
            PropKind.GuitarStand => Floor(kind, false, S(Block(1, 1, 20, 14, Art("guitar_stand")))),
            PropKind.MusicStool => Floor(kind, false, S(Block(1, 1, 16, 14, Art("stool")))),
            PropKind.SheetMusicStand => Floor(kind, false, S(Block(1, 1, 18, 14, Art("sheet_stand")))),
            PropKind.MicStand => Floor(kind, false, S(Block(1, 1, 16, 14, Art("mic_stand")))),
            PropKind.StageLamp => Floor(kind, true, S(Block(1, 1, 20, 14, Art("stage_lamp")))),
            PropKind.RibbonShelf => Define(kind, PropMount.Wall, false, [S(Hung(2, 1, Art("ribbon_shelf"), -6))]),
            PropKind.InstrumentCases => Floor(kind, true, S(Block(2, 1, 54, 8, Art("instrument_cases"), Direction.S))),
            PropKind.UprightPiano => Floor(kind, true, S(Block(2, 1, 60, 4, Art("upright_piano"), Direction.S))),
            PropKind.DrumKit => Floor(kind, true, S(Block(2, 1, 58, 6, Art("drum_kit")))),
            PropKind.GlockenspielRig => Floor(kind, false, S(Block(2, 1, 54, 14, Art("glockenspiel_rig")))),
            PropKind.TrophyStand => Floor(kind, true, S(Block(1, 1, 24, 10, Art("trophy_stand")))),
            _ => null
        };

        static PropSprite Art(string cell) => MusicArt.Cells[cell];
    }
}
