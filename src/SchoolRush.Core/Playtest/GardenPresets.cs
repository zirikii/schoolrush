namespace SchoolRush.Core;

/// <param name="Id">Its name in input scripts, where the button is garden:Id.</param>
public sealed record GardenPreset(string Id, string Label, Action<GameState> Apply);

/// <summary>Sets the School Garden up as it would be after days of work, so any part of it can be looked at right away.</summary>
public static class GardenPresets
{
    public static readonly IReadOnlyList<GardenPreset> All =
    [
        new("fresh", "Day 1: bare beds", s => SetUp(s, 1, 1, seeds: 4)),
        new("pump", "Third bed and pump", s => SetUp(s, 2, 2, seeds: 6, hearts: 2)),
        new("stages", "Greenhouse, every stage", s =>
        {
            SetUp(s, 3, 3, seeds: 6, hearts: 3);
            for (var i = 0; i < s.Garden.Plots.Count; i++)
            {
                var crop = GardenSystem.Crops[i % GardenSystem.Crops.Count];
                // The first bed is just planted, the second is half way and the one under glass is nearly there.
                Grow(s, i, crop.Kind, (i / GardenSystem.PlotsPerBed) switch { 0 => 0, 1 => crop.Days / 2, _ => crop.Days - 2 });
            }
        }),
        new("ripe", "Everything ripe", s =>
        {
            for (var i = 0; i < s.Garden.Plots.Count; i++)
                if (GardenSystem.IsOpen(s, i)) Grow(s, i, GardenSystem.Crops[i % GardenSystem.Crops.Count].Kind, int.MaxValue);
        }),
        new("pavilion", "Happy pen, full baskets", s =>
        {
            CampusUpgrades.SetTier(s, CampusUpgradeKind.AnimalPen, AnimalSystem.AutoFeederTier);
            foreach (var animal in s.Animals.Animals) (animal.Happiness, animal.PettedToday, animal.AteToday) = (AnimalSystem.MaxHappiness, false, false);
            (s.Animals.EggsWaiting, s.Animals.CloverWaiting) = (3, 3);
        }),
        new("sleep", "Next morning, right here", s => RpgSimulation.Sleep(s, s.LocalPlayerId, []))
    ];

    private static void SetUp(GameState state, int beds, int pen, int seeds, int hearts = 0)
    {
        state.Garden.Plots = GardenSystem.BarePlots();
        CampusUpgrades.SetTier(state, CampusUpgradeKind.GardenBeds, beds);
        CampusUpgrades.SetTier(state, CampusUpgradeKind.AnimalPen, pen);
        state.Garden.WateringCan = 0;
        state.Money = Math.Max(state.Money, 250);
        state.Animals.HayBales = Math.Max(state.Animals.HayBales, AnimalSystem.StartingHay);
        foreach (var animal in state.Animals.Animals) (animal.Happiness, animal.PettedToday, animal.AteToday) = (hearts * AnimalSystem.HappinessPerHeart, false, false);
        if (pen < AnimalSystem.AutoFeederTier) state.Animals.TroughFilled = false;
        foreach (var crop in GardenSystem.Crops)
            if (seeds - GardenShop.CountOf(state, crop.SeedItemId) is > 0 and var missing) GardenShop.Stock(state, crop.Kind, missing);
    }

    private static void Grow(GameState state, int number, CropKind crop, int days)
    {
        var plot = state.Garden.Plots[number];
        (plot.Crop, plot.Regrowing) = (crop, false);
        plot.DaysGrown = Math.Clamp(days, 0, GardenSystem.DaysNeeded(state, number, crop));
    }
}
