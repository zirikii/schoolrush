namespace SchoolRush.Core;

public enum CropKind
{
    SweetRadish,
    SunBerry,
    WillowChamomile,
    GoldenMarigold,
    PeppermintLeaf,
    MoonlightLavender
}

public enum CropStage
{
    Seed,
    Sprout,
    Budding,
    Ready
}

/// <param name="Days">Watered days from seed to ready.</param>
/// <param name="RegrowDays">Watered days until it can be picked again, or null when picking takes the whole plant.</param>
public sealed record CropSpec(CropKind Kind, string Label, string SeedItemId, string ItemId, int Days, int? RegrowDays = null);

/// <summary>One square of soil. Its place in <see cref="GardenState.Plots"/> is its number.</summary>
public sealed class GardenPlot
{
    public CropKind? Crop { get; set; }
    public int DaysGrown { get; set; }
    public bool Watered { get; set; }
}

public sealed class GardenState
{
    public List<GardenPlot> Plots { get; set; } = GardenSystem.BarePlots();
    /// <summary>How many plots the can still has water for.</summary>
    public int WateringCan { get; set; }
    /// <summary>How many of each crop have been picked in all. A crop that isn't here has never been grown.</summary>
    public Dictionary<CropKind, int> Harvested { get; set; } = [];
}

public enum GardenAction
{
    Plant,
    Water,
    Harvest,
    PetAnimal,
    FillTrough
}

/// <summary>Something a player does in the garden. A co-op guest sends it to the host, who checks it.</summary>
public sealed class GardenRequest
{
    public GardenAction Action { get; set; }
    public int Plot { get; set; }
    public CropKind? Crop { get; set; }
    public string? AnimalId { get; set; }
}

/// <summary>The beds of the School Garden: what grows in them, how a plant ages, and planting, watering and picking.</summary>
public static class GardenSystem
{
    public const int PlotsPerBed = BedWidth * BedHeight;
    public const int BedWidth = 3;
    public const int BedHeight = 2;
    public const int FullCan = 12;

    public static readonly IReadOnlyList<CropSpec> Crops =
    [
        new(CropKind.SweetRadish, "Sweet Radish", "seed_sweet_radish", "sweet_radish", 2),
        new(CropKind.SunBerry, "Sun Berry", "seed_sun_berry", "sun_berry", 3, RegrowDays: 2),
        new(CropKind.WillowChamomile, "Willow Chamomile", "seed_willow_chamomile", "willow_chamomile", 3),
        new(CropKind.GoldenMarigold, "Golden Marigold", "seed_golden_marigold", "golden_marigold", 3),
        new(CropKind.PeppermintLeaf, "Peppermint Leaf", "seed_peppermint_leaf", "peppermint_leaf", 4),
        new(CropKind.MoonlightLavender, "Moonlight Lavender", "seed_moonlight_lavender", "moonlight_lavender", 5)
    ];

    /// <summary>Every plot the garden can ever have. The beds that aren't built yet keep theirs, bare.</summary>
    public static int PlotCount => SchoolGarden.Beds.Count * PlotsPerBed;

    public static CropSpec Spec(CropKind kind) => Crops.First(c => c.Kind == kind);

    public static List<GardenPlot> BarePlots() => [.. Enumerable.Range(0, PlotCount).Select(_ => new GardenPlot())];

    public static CropStage StageOf(GardenPlot plot)
    {
        if (plot.Crop is not { } crop) throw new ArgumentException("Nothing grows here.", nameof(plot));
        var days = Spec(crop).Days;
        return plot.DaysGrown >= days ? CropStage.Ready
            : plot.DaysGrown == 0 ? CropStage.Seed
            : plot.DaysGrown * 2 < days ? CropStage.Sprout
            : CropStage.Budding;
    }

    /// <summary>The tile a plot is on: row by row across its bed, one bed after another.</summary>
    public static (int X, int Y) TileOf(int plot)
    {
        var (bed, square) = Math.DivRem(plot, PlotsPerBed);
        return (SchoolGarden.Beds[bed].TileX + square % BedWidth, SchoolGarden.Beds[bed].TileY + square / BedWidth);
    }

    public static bool IsOpen(GameState state, int plot) =>
        plot >= 0 && plot < PlotCount && CampusUpgrades.TierOf(state, CampusUpgradeKind.GardenBeds) >= SchoolGarden.Beds[plot / PlotsPerBed].FromTier;

    /// <summary>Does what a player asked for, if they are there to do it, and returns whether anything happened.</summary>
    public static bool Apply(GameState state, int playerId, GardenRequest request, List<SimSoundEvent>? events = null)
    {
        if (state.Scene != null || state.Players.FirstOrDefault(p => p.PlayerId == playerId) is not { Zone: ZoneId.SchoolGarden } player) return false;
        var done = request.Action switch
        {
            GardenAction.Plant => IsInReach(state, player, request.Plot) && Plant(state, request.Plot, request.Crop),
            GardenAction.Water => IsInReach(state, player, request.Plot) && Water(state, request.Plot),
            GardenAction.Harvest => IsInReach(state, player, request.Plot) && Harvest(state, request.Plot),
            GardenAction.PetAnimal => AnimalSystem.Pet(state, player, request.AnimalId),
            GardenAction.FillTrough => AnimalSystem.FillTrough(state, player),
            _ => false
        };
        if (!done) return false;
        AcademicRecordSystem.Earn(state, SubjectId.Agriculture, request.Action == GardenAction.Harvest ? 2f : 0.75f);
        events?.Add(SimSoundEvent.Interact);
        return true;
    }

    /// <summary>Watered plants are a day older, and yesterday's water has dried.</summary>
    public static void StartNewDay(GameState state)
    {
        foreach (var plot in state.Garden.Plots)
        {
            if (plot is { Crop: { } crop, Watered: true }) plot.DaysGrown = Math.Min(Spec(crop).Days, plot.DaysGrown + 1);
            plot.Watered = false;
        }
    }

    /// <summary>Uses a prop of the garden, and returns whether it is one.</summary>
    internal static bool Interact(GameState state, PlayerState player, ZoneProp prop, List<SimSoundEvent> events)
    {
        switch (prop.Kind)
        {
            case PropKind.WaterBarrel:
                state.Garden.WateringCan = FullCan;
                RpgSimulation.AddCallout(state, player.Zone, prop.CenterX, prop.CenterY - 0.8f, "Can filled", "#7EC8E3");
                break;
            case PropKind.HayTrough when AnimalSystem.FillTrough(state, player):
                AcademicRecordSystem.Earn(state, SubjectId.Agriculture, 0.75f);
                RpgSimulation.AddCallout(state, player.Zone, prop.CenterX, prop.CenterY - 0.8f, "Trough filled", "#F2C46D");
                break;
            case PropKind.HayTrough:
                Say("Hay Trough", "Animal pen", "Full to the brim. Somebody has already nosed a perfect hole in the middle of it.");
                break;
            case PropKind.GardenBed:
                Say("Garden Bed", "School Garden", "Good dark soil, raked in straight lines. Six squares to a bed, and the lines are Ms. Mercer's. She grades those too.");
                break;
            case PropKind.StakedGround:
                Say("Staked-out Ground", "School Garden", "Four stakes and a length of string. A tag on one corner says: ROOM FOR ONE MORE BED. - Mercer");
                break;
            case PropKind.SeedCrate:
                Say("Seed & Produce Crate", "School Garden", "Seed packets along the back, yesterday's picking in front. The slate says PAY WHAT'S FAIR. Nobody has ever cheated it. Best evidence in town that this school is worth saving.");
                break;
            case PropKind.HenCoop:
                Say("Hen Coop", "Home of Cluckers and Pippin", "Two round shapes on the perch, fast asleep and leaning on each other. One of them opens an eye, decides you're no trouble, and shuts it again.");
                break;
            case PropKind.RabbitHutch:
                Say("Rabbit Hutch", "Home of Clover and Mochi", "Two warm lumps in the straw. Every so often a nose shows, works out who you are, and goes back to bed.");
                break;
            case PropKind.Scarecrow:
                Say("Scarecrow", "School Garden", "Trench coat. Hat pulled low. Hasn't moved in hours. You've worked stakeouts with men who were worse at it.");
                break;
            default:
                return false;
        }
        events.Add(SimSoundEvent.Interact);
        return true;

        void Say(string title, string place, string line) => RpgSimulation.Describe(state, player.PlayerId, title, place, [line]);
    }

    private static bool IsInReach(GameState state, PlayerState player, int plot)
    {
        if (!IsOpen(state, plot)) return false;
        var (x, y) = TileOf(plot);
        return CombatSystem.Hypot(x + 0.5f - player.WorldX, y + 0.5f - player.WorldY) <= Constants.InteractRadius;
    }

    private static bool Plant(GameState state, int number, CropKind? kind)
    {
        var plot = state.Garden.Plots[number];
        if (plot.Crop != null || kind is not { } crop || Crops.All(c => c.Kind != crop) || !SchoolLifeSystems.TakeInventoryItem(state, Spec(crop).SeedItemId)) return false;
        (plot.Crop, plot.DaysGrown) = (crop, 0);
        return true;
    }

    private static bool Water(GameState state, int number)
    {
        var plot = state.Garden.Plots[number];
        if (plot.Crop == null || plot.Watered || state.Garden.WateringCan <= 0) return false;
        plot.Watered = true;
        state.Garden.WateringCan--;
        return true;
    }

    private static bool Harvest(GameState state, int number)
    {
        var plot = state.Garden.Plots[number];
        if (plot.Crop is not { } crop || StageOf(plot) != CropStage.Ready) return false;
        var spec = Spec(crop);
        SchoolLifeSystems.AddInventoryItem(state, spec.ItemId, spec.Label, "Grown in the School Garden.", 1, isContraband: false);
        state.Garden.Harvested[crop] = state.Garden.Harvested.GetValueOrDefault(crop) + 1;
        if (spec.RegrowDays is { } again) plot.DaysGrown = spec.Days - again;
        else (plot.Crop, plot.DaysGrown) = (null, 0);
        return true;
    }

    /// <summary>Makes a loaded garden whole: the right number of plots, and nothing older than ripe.</summary>
    public static void Repair(GameState state)
    {
        var garden = state.Garden ??= new GardenState();
        garden.Harvested ??= [];
        garden.WateringCan = Math.Max(0, garden.WateringCan);
        garden.Plots = [.. (garden.Plots ?? []).Take(PlotCount).Select(p => p ?? new GardenPlot())];
        while (garden.Plots.Count < PlotCount) garden.Plots.Add(new GardenPlot());
        foreach (var plot in garden.Plots) plot.DaysGrown = plot.Crop is { } crop ? Math.Clamp(plot.DaysGrown, 0, Spec(crop).Days) : 0;
    }
}
