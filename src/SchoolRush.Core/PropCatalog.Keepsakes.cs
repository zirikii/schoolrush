namespace SchoolRush.Core;

/// <summary>Cells of act1-keepsakes.png, as printed by tools/build_keepsake_art.py.</summary>
public static class KeepsakeArt
{
    public static readonly IReadOnlyDictionary<string, PropSprite> Cells = new Dictionary<string, PropSprite>
    {
        ["camp_stool"] = new(PropSheet.Keepsakes, 96, 62, 24, 20),
        ["chamomile_pot"] = new(PropSheet.Keepsakes, 224, 0, 30, 42),
        ["cushion_gold"] = new(PropSheet.Keepsakes, 122, 62, 28, 14),
        ["cushion_sage"] = new(PropSheet.Keepsakes, 152, 62, 28, 14),
        ["herbarium_easel"] = new(PropSheet.Keepsakes, 128, 0, 30, 58),
        ["inkwell_table"] = new(PropSheet.Keepsakes, 192, 0, 30, 46),
        ["picnic_basket"] = new(PropSheet.Keepsakes, 66, 62, 28, 28),
        ["picnic_blanket"] = new(PropSheet.Keepsakes, 0, 0, 126, 60),
        ["song_stand"] = new(PropSheet.Keepsakes, 160, 0, 30, 56),
        ["tea_crate"] = new(PropSheet.Keepsakes, 32, 62, 32, 40),
        ["teaset_table"] = new(PropSheet.Keepsakes, 0, 62, 30, 42)
    };
}

public static partial class PropCatalog
{
    /// <summary>What people bring on a date, and what they give a player to keep.</summary>
    private static PropDefinition? BuildKeepsake(PropKind kind)
    {
        return kind switch
        {
            PropKind.InkwellTable => Floor(kind, false, S(Block(1, 1, 26, 12, Art("inkwell_table"), Direction.S))),
            PropKind.TeasetTable => Floor(kind, false, S(Block(1, 1, 26, 12, Art("teaset_table"), Direction.S))),
            PropKind.HerbariumEasel => Floor(kind, true, S(Block(1, 1, 26, 14, Art("herbarium_easel"), Direction.S))),
            PropKind.SignedSongStand => Floor(kind, true, S(Block(1, 1, 24, 14, Art("song_stand"), Direction.S))),
            PropKind.ChamomilePot => Floor(kind, false, S(Block(1, 1, 18, 14, Art("chamomile_pot")))),
            PropKind.TeaCrate => Floor(kind, false, S(Block(1, 1, 30, 12, Art("tea_crate")))),
            PropKind.PicnicBasket => Floor(kind, false, S(Block(1, 1, 26, 14, Art("picnic_basket")))),
            // People sit on these, so nothing about them is in anybody's way.
            PropKind.CampStool => Floor(kind, false, S(Soft("camp_stool"))),
            PropKind.GoldCushion => Floor(kind, false, S(Soft("cushion_gold"))),
            PropKind.SageCushion => Floor(kind, false, S(Soft("cushion_sage"))),
            PropKind.PicnicBlanket => Flat(kind, S(Laid(4, 2, Art("picnic_blanket"), -2))),
            _ => null
        };

        static PropSprite Art(string cell) => KeepsakeArt.Cells[cell];
        static PropView Soft(string cell) => new(1, 1, [], [new(Art(cell), 1)], null);
    }
}
