namespace SchoolRush.Core;

/// <summary>Cells of act1-music.png, as printed by tools/build_music_art.py.</summary>
public static class MusicArt
{
    public static readonly IReadOnlyDictionary<string, PropSprite> Cells = new Dictionary<string, PropSprite>
    {
        ["guitar_stand"] = new(PropSheet.Music, 106, 0, 24, 50),
        ["instrument_cases"] = new(PropSheet.Music, 0, 0, 58, 68),
        ["mic_stand"] = new(PropSheet.Music, 86, 0, 18, 58),
        ["music_board"] = new(PropSheet.Music, 164, 0, 98, 44),
        ["ribbon_shelf"] = new(PropSheet.Music, 264, 0, 60, 40),
        ["sheet_stand"] = new(PropSheet.Music, 132, 0, 30, 48),
        ["stage_boards"] = new(PropSheet.Music, 326, 0, 32, 32),
        ["stage_front"] = new(PropSheet.Music, 390, 0, 32, 12),
        ["stage_lamp"] = new(PropSheet.Music, 60, 0, 24, 66),
        ["stage_side"] = new(PropSheet.Music, 360, 0, 4, 32),
        ["stool"] = new(PropSheet.Music, 366, 0, 22, 24)
    };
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
            _ => null
        };

        static PropSprite Art(string cell) => MusicArt.Cells[cell];
    }
}
