namespace SchoolRush.Core;

/// <summary>Where the School Garden's own controls sit on the 1600x960 canvas.</summary>
public static class GardenLayout
{
    public const int CardsAcross = 2;
    public const int CardsDown = 4;

    /// <summary>The seed packets. They take the place of the usual bar while there is a bare square to plant.</summary>
    public static UiRect SeedBar => HudLayout.Hotbar(GardenSystem.Crops.Count);

    /// <summary>How much water is left in the can.</summary>
    public static UiRect CanPill => new(SeedBar.Right + 14, SeedBar.Y + 16, 124, 40);

    public static UiRect BasketPill => new(SeedBar.X - 14 - 168, SeedBar.Y + 16, 168, 40);

    public static readonly UiRect Window = new(240, 130, 1120, 676);

    public static readonly UiRect List = new(Window.X + 28, Window.Y + 152, Window.W - 56, 444);

    public static readonly UiRect Close = new(Window.Right - 188, Window.Bottom - 58, 160, 40);

    public static UiRect Tab(CrateTab tab) => new(Window.X + 28 + (int)tab * 316, Window.Y + 100, 300, 40);

    public static UiRect Card(int index) =>
        new(List.X + 12 + index % CardsAcross * 522, List.Y + 10 + index / CardsAcross * 107, 516, 100);

    public static UiRect CardButton(UiRect card, bool second) => new(card.Right - 122, card.Y + (second ? 54 : 10), 112, 36);

    /// <summary>One part of the garden that can be built up.</summary>
    public static UiRect ImproveCard(int index) => new(List.X + 12 + index * 522, List.Y + 10, 516, List.H - 20);

    public static UiRect ImproveButton(UiRect card) => new(card.X + 16, card.Bottom - 52, 196, 40);
}
