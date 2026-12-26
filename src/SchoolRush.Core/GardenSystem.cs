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
    /// <summary>A bush that has been picked once and is growing its next crop. It never goes back to being a seedling.</summary>
    public bool Regrowing { get; set; }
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
    FillTrough,
    CollectEggs,
    CollectClover,
    ChooseSeed,
    BuySeeds,
    BuyHay,
    Sell,
    Eat,
    Give,
    OpenBasket,
    CloseWindow
}

/// <summary>Something a player does in the garden. A co-op guest sends it to the host, who checks it.</summary>
public sealed class GardenRequest
{
    public GardenAction Action { get; set; }
    public int Plot { get; set; }
    public CropKind? Crop { get; set; }
    public string? AnimalId { get; set; }
    public string? ItemId { get; set; }
    public int Quantity { get; set; } = 1;
    public NpcId? To { get; set; }
}

/// <summary>What pressing the button at a plot would do.</summary>
public enum PlotTask
{
    Plant,
    Water,
    Harvest,
    /// <summary>It wants water, but the can is empty.</summary>
    Thirsty,
    /// <summary>Nothing to do here now but look.</summary>
    Look
}

/// <summary>The beds of the School Garden: what grows in them, how a plant ages, and what a player does to a plot.</summary>
public static class GardenSystem
{
    public const int PlotsPerBed = BedWidth * BedHeight;
    public const int BedWidth = 3;
    public const int BedHeight = 2;
    public const int FullCan = 12;

    /// <summary>The tier with the brass pump, whose pressure waters a whole row at once.</summary>
    public const int PumpTier = 2;
    /// <summary>The tier with the greenhouse over the third bed and drip hoses on every bed.</summary>
    public const int DripTier = 3;

    /// <summary>How far a hand reaches over a bed: from one side of it to the far row.</summary>
    private const float PlotReach = 1.75f;
    /// <summary>The school credit for one small chore: planting, watering, petting somebody or filling the trough.</summary>
    internal const float ChoreCredit = 0.75f;
    private const float HarvestCredit = 2f;
    /// <summary>On top of the harvest, the first time a crop is grown.</summary>
    private const float FirstHarvestBonus = 1f;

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

    /// <summary>Whether a plot is under the greenhouse roof.</summary>
    public static bool IsUnderGlass(GameState state, int plot) =>
        plot / PlotsPerBed == SchoolGarden.GreenhouseBed && CampusUpgrades.TierOf(state, CampusUpgradeKind.GardenBeds) >= DripTier;

    /// <summary>Watered days a crop takes in a plot. It is always warm under glass, which saves one.</summary>
    public static int DaysNeeded(GameState state, int plot, CropKind crop) => Spec(crop).Days - (IsUnderGlass(state, plot) ? 1 : 0);

    public static CropStage StageOf(GameState state, int number)
    {
        var plot = state.Garden.Plots[number];
        if (plot.Crop is not { } crop) throw new ArgumentException("Nothing grows here.", nameof(number));
        var days = DaysNeeded(state, number, crop);
        if (plot.DaysGrown >= days) return CropStage.Ready;
        if (plot.Regrowing) return CropStage.Budding;
        if (plot.DaysGrown == 0) return CropStage.Seed;
        // A drink perks a plant up, so even the quickest crop is seen at every size.
        return plot.DaysGrown * 2 + (plot.Watered ? 1 : 0) <= days ? CropStage.Sprout : CropStage.Budding;
    }

    /// <summary>Watered nights still to go before a plot can be picked.</summary>
    public static int DaysLeft(GameState state, int number) =>
        state.Garden.Plots[number].Crop is { } crop ? Math.Max(0, DaysNeeded(state, number, crop) - state.Garden.Plots[number].DaysGrown) : 0;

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
        if (state.Scene != null || state.Players.FirstOrDefault(p => p.PlayerId == playerId) is not { } player) return false;
        // What is in the basket goes wherever its owner does.
        switch (request.Action)
        {
            case GardenAction.Eat:
                return Heard(GardenShop.Eat(state, player, request.ItemId), SimSoundEvent.HarvestPop);
            case GardenAction.Give:
                return GardenShop.Give(state, player, request.To, request.ItemId, events);
            case GardenAction.OpenBasket:
                return Heard(OpenWindow(state, playerId, ActivityKind.Basket), SimSoundEvent.Interact);
            case GardenAction.CloseWindow:
                if (SchoolLifeSystems.GetSession(state, playerId) is not { Kind: ActivityKind.SeedCrate or ActivityKind.Basket }) return false;
                SchoolLifeSystems.CloseSession(state, playerId);
                return true;
        }
        if (player.Zone != ZoneId.SchoolGarden) return false;
        return request.Action switch
        {
            GardenAction.Plant => Heard(CanReach(state, player, request.Plot) && Plant(state, request.Plot, request.Crop), SimSoundEvent.SeedPlanted),
            GardenAction.Water => Heard(CanReach(state, player, request.Plot) && Water(state, request.Plot), SimSoundEvent.WaterPour),
            GardenAction.Harvest => Heard(CanReach(state, player, request.Plot) && Harvest(state, player, request.Plot, events), SimSoundEvent.HarvestPop),
            GardenAction.ChooseSeed => Heard(ChooseSeed(state, player, request.Crop), SimSoundEvent.Interact),
            GardenAction.PetAnimal => AnimalSystem.Pet(state, player, request.AnimalId, events),
            GardenAction.FillTrough => Heard(AnimalSystem.FillTrough(state, player), SimSoundEvent.StrawRustle),
            GardenAction.CollectEggs => Heard(AnimalSystem.Collect(state, player, AnimalKind.Hen, events), SimSoundEvent.HarvestPop),
            GardenAction.CollectClover => Heard(AnimalSystem.Collect(state, player, AnimalKind.Bunny, events), SimSoundEvent.HarvestPop),
            GardenAction.BuySeeds => Heard(IsAtTheCrate(state, player) && GardenShop.BuySeeds(state, request.Crop, request.Quantity), SimSoundEvent.StrawRustle),
            GardenAction.BuyHay => Heard(IsAtTheCrate(state, player) && GardenShop.BuyHay(state, request.Quantity), SimSoundEvent.StrawRustle),
            GardenAction.Sell => Heard(IsAtTheCrate(state, player) && GardenShop.Sell(state, request.ItemId, request.Quantity), SimSoundEvent.QuizCorrect),
            _ => false
        };

        bool Heard(bool done, SimSoundEvent sound)
        {
            if (done) events?.Add(sound);
            return done;
        }
    }

    /// <summary>Watered plants are a day older, and yesterday's water has dried, except where the hoses have already been on.</summary>
    public static void StartNewDay(GameState state)
    {
        for (var i = 0; i < state.Garden.Plots.Count; i++)
        {
            var plot = state.Garden.Plots[i];
            if (plot is { Crop: { } crop, Watered: true }) plot.DaysGrown = Math.Min(DaysNeeded(state, i, crop), plot.DaysGrown + 1);
            plot.Watered = false;
        }
        RunDripHoses(state);
    }

    /// <summary>Waters every bed that has a hose on it. They come on at dawn, and once when they are first fitted.</summary>
    internal static void RunDripHoses(GameState state)
    {
        if (CampusUpgrades.TierOf(state, CampusUpgradeKind.GardenBeds) < DripTier) return;
        for (var i = 0; i < state.Garden.Plots.Count; i++) state.Garden.Plots[i].Watered = IsOpen(state, i);
    }

    /// <summary>The packet a player would plant next: the one they chose, or else the first they have.</summary>
    public static CropKind? SeedInHand(GameState state, PlayerState player)
    {
        if (player.SeedInHand is { } chosen && SchoolLifeSystems.HasItem(state, Spec(chosen).SeedItemId)) return chosen;
        return Crops.FirstOrDefault(c => SchoolLifeSystems.HasItem(state, c.SeedItemId))?.Kind;
    }

    internal static bool ChooseSeed(GameState state, PlayerState player, CropKind? kind)
    {
        if (Crops.FirstOrDefault(c => c.Kind == kind) is not { } crop || !SchoolLifeSystems.HasItem(state, crop.SeedItemId)) return false;
        player.SeedInHand = crop.Kind;
        return true;
    }

    public static PlotTask TaskAt(GameState state, PlayerState player, int number)
    {
        var plot = state.Garden.Plots[number];
        if (plot.Crop == null) return SeedInHand(state, player) != null ? PlotTask.Plant : PlotTask.Look;
        if (StageOf(state, number) == CropStage.Ready) return PlotTask.Harvest;
        if (plot.Watered) return PlotTask.Look;
        return state.Garden.WateringCan > 0 ? PlotTask.Water : PlotTask.Thirsty;
    }

    /// <summary>
    /// The plot a player is working on, with how it ranks against other things in reach; lower wins. It is the one
    /// straight ahead, unless one beside it has something to do and that one doesn't.
    /// </summary>
    internal static (int Plot, float Score)? PlotAhead(GameState state, PlayerState player)
    {
        if (player.Zone != ZoneId.SchoolGarden) return null;
        const float thirstyPenalty = 1f, idlePenalty = 2.2f, depthWeight = 0.35f;
        var (fx, fy) = CombatSystem.DirectionVector(player.Facing);
        (int Plot, float Score)? best = null;
        for (var i = 0; i < PlotCount; i++)
        {
            if (!CanReach(state, player, i)) continue;
            var (dx, dy) = FromHand(player, i);
            var ahead = dx * fx + dy * fy;
            if (ahead <= 0f) continue;
            var score = MathF.Abs(dx * fy - dy * fx) + ahead * depthWeight + TaskAt(state, player, i) switch
            {
                PlotTask.Look => idlePenalty,
                PlotTask.Thirsty => thirstyPenalty,
                _ => 0f
            };
            if (best == null || score < best.Value.Score) best = (i, score);
        }
        return best;
    }

    /// <summary>What the button does at a plot, in words.</summary>
    internal static string PromptFor(GameState state, PlayerState player, int number)
    {
        var name = state.Garden.Plots[number].Crop is { } crop ? Spec(crop).Label : "";
        return TaskAt(state, player, number) switch
        {
            PlotTask.Plant => $"[Space] Plant {Spec(SeedInHand(state, player)!.Value).Label}",
            PlotTask.Water => $"[Space] Water {name}",
            PlotTask.Harvest => $"[Space] Pick {name}",
            PlotTask.Thirsty => $"[Space] {name} (thirsty)",
            PlotTask.Look => name == "" ? "[Space] Bare Soil" : $"[Space] Look at {name}",
            _ => throw new ArgumentOutOfRangeException(nameof(number), number, null)
        };
    }

    /// <summary>Does whatever a plot needs next, or says how it is getting on.</summary>
    internal static void Tend(GameState state, PlayerState player, int number, List<SimSoundEvent> events)
    {
        GardenRequest? work = TaskAt(state, player, number) switch
        {
            PlotTask.Plant => new() { Action = GardenAction.Plant, Plot = number, Crop = SeedInHand(state, player) },
            PlotTask.Water => new() { Action = GardenAction.Water, Plot = number },
            PlotTask.Harvest => new() { Action = GardenAction.Harvest, Plot = number },
            _ => null
        };
        if (work != null) Apply(state, player.PlayerId, work, events);
        else
        {
            var (title, line) = Look(state, number);
            RpgSimulation.Describe(state, player.PlayerId, title, IsUnderGlass(state, number) ? "Greenhouse" : "School Garden", [line]);
            events.Add(SimSoundEvent.Interact);
        }
    }

    private static (string Title, string Line) Look(GameState state, int number)
    {
        var plot = state.Garden.Plots[number];
        if (plot.Crop is not { } crop) return ("Bare Soil", "Good dark soil, raked in straight lines. The lines are Ms. Mercer's. She grades those too. There are seed packets in the crate under the wall.");
        var left = DaysLeft(state, number);
        var looks = StageOf(state, number) switch
        {
            CropStage.Seed => "Nothing to see yet but a tidy little mound. You find yourself guarding it anyway.",
            CropStage.Sprout => "Two leaves and a lot of ambition.",
            CropStage.Budding when plot.Regrowing => "Picked once, and already busy with the next lot.",
            CropStage.Budding => "Full of buds. It leans toward the sun like it's listening for something.",
            CropStage.Ready => "Ready to pick.",
            _ => throw new ArgumentOutOfRangeException(nameof(number), number, null)
        };
        var next = !plot.Watered ? "The soil is dry and the can is empty. The water is under the school wall."
            : left == 1 ? "Watered, and ready in the morning."
            : $"Watered for today. Ready in {left} days if it's watered every day.";
        return (Spec(crop).Label, $"{looks} {next}");
    }

    /// <summary>A little ahead of its distance for a thing that has something waiting for the player today.</summary>
    internal static float Urgency(GameState state, ZoneProp prop) => prop.Kind switch
    {
        PropKind.HayTrough when !state.Animals.TroughFilled && state.Animals.HayBales > 0 => 1f,
        PropKind.EggBasket when state.Animals.EggsWaiting > 0 => 1f,
        PropKind.CloverBasket when state.Animals.CloverWaiting > 0 => 1f,
        _ => 0f
    };

    internal static bool OpenWindow(GameState state, int playerId, ActivityKind kind)
    {
        if (SchoolLifeSystems.HasActiveSession(state, playerId) || RpgSimulation.HasActiveDialogue(state, playerId) || state.Combat is { Active: true }) return false;
        state.SchoolLife.ActiveByPlayer[playerId] = new PlayerActivitySession { Kind = kind };
        return true;
    }

    private static bool IsAtTheCrate(GameState state, PlayerState player)
    {
        var zone = WillowCreekWorld.GetZone(ZoneId.SchoolGarden);
        var crate = PropLayout.For(zone, state).First(p => p.Kind == PropKind.SeedCrate);
        return CombatSystem.Hypot(crate.CenterX - player.WorldX, crate.CenterY - player.WorldY) <= Constants.InteractRadius + 0.5f;
    }

    /// <summary>Uses a prop of the garden, and returns whether it is one.</summary>
    internal static bool Interact(GameState state, PlayerState player, ZoneProp prop, List<SimSoundEvent> events)
    {
        switch (prop.Kind)
        {
            case PropKind.WaterBarrel or PropKind.BrassPump:
                state.Garden.WateringCan = FullCan;
                RpgSimulation.AddCallout(state, player.Zone, prop.CenterX, prop.CenterY - 0.8f, "Can filled", "#7EC8E3");
                events.Add(SimSoundEvent.WaterPour);
                return true;
            case PropKind.DripManifold:
                Say("Auto-Drip Manifold", "School Garden", "Brass taps, a clock, and a hose to every bed. It comes on at dawn. The label says DO NOT ADJUST in Ms. Mercer's hand, and somebody has already adjusted it, very slightly, for the better.");
                break;
            case PropKind.HayTrough when AnimalSystem.FillTrough(state, player):
                RpgSimulation.AddCallout(state, player.Zone, prop.CenterX, prop.CenterY - 0.8f, "Trough filled", "#F2C46D");
                events.Add(SimSoundEvent.StrawRustle);
                return true;
            case PropKind.HayTrough when !state.Animals.TroughFilled:
                Say("Hay Trough", "Animal pen", "Licked clean, and there's no hay left. The Seed & Produce Crate sells bales. Several small faces are waiting to hear your plan.");
                break;
            case PropKind.HayTrough:
                Say("Hay Trough", "Animal pen", "Full to the brim. Somebody has already nosed a perfect hole in the middle of it.");
                break;
            case PropKind.AutoFeeder:
                Say("Auto-Feeder Trough", "Willow Pavilion", "The hopper fills it every morning, so nobody waits for breakfast. They still look up when you come in. Turns out it was never only about the hay.");
                break;
            case PropKind.EggBasket when AnimalSystem.Collect(state, player, AnimalKind.Hen, events):
            case PropKind.CloverBasket when AnimalSystem.Collect(state, player, AnimalKind.Bunny, events):
                events.Add(SimSoundEvent.HarvestPop);
                return true;
            case PropKind.EggBasket:
                Say("Egg Basket", "Animal pen", "Lined with straw, and empty. Happy, well-fed hens leave something in it overnight.");
                break;
            case PropKind.CloverBasket:
                Say("Clover Basket", "Animal pen", "Empty, except for one tuft of fluff. Bunnies who really like you leave their best clover here in the morning.");
                break;
            case PropKind.StakedGround:
                Say("Staked-out Ground", "School Garden", "Four stakes and a length of string. A tag on one corner says: ROOM FOR ONE MORE BED. - Mercer");
                break;
            case PropKind.SeedCrate when BlossomPins.CanPress(state):
                RomanceTalk.OpenFlowerPress(state, player.PlayerId);
                break;
            case PropKind.SeedCrate:
                OpenWindow(state, player.PlayerId, ActivityKind.SeedCrate);
                break;
            case PropKind.HenCoop:
                Say("Hen Coop", "Home of Cluckers and Pippin", "A ramp, a perch and two dents in the straw, exactly hen-shaped. Someone has carved a tally of eggs into the doorframe. It goes back eleven years.");
                break;
            case PropKind.PaintedCoop:
                Say("Barn-Red Coop", "Home of Cluckers, Pippin and Button", "The paint is new and the name plates are hand-lettered. Button's is a little lower than the others, so she can read it.");
                break;
            case PropKind.PavilionCoop:
                Say("Willow Pavilion", "Home of Cluckers, Pippin and Button", "Oak posts, a shingle roof, and a weathervane shaped like a hen who has seen things. You came here to solve a case. You built a pavilion. Both can be true.");
                break;
            case PropKind.RabbitHutch:
                Say("Rabbit Hutch", "Home of Clover and Mochi", "Straw, a water bottle, and two warm hollows side by side. A chewed corner of the door shows where somebody has been working on an escape. They leave it open, so nobody has told them.");
                break;
            case PropKind.PaintedHutch:
                Say("Barn-Red Hutch", "Home of Clover, Mochi and Biscuit", "Three hollows in the straw now. Biscuit has the middle one. It looks like the kind of place where nobody has ever been suspected of anything.");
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

    /// <summary>From where a player's hands are, over their feet, to the middle of a plot.</summary>
    private static (float X, float Y) FromHand(PlayerState player, int plot)
    {
        var (x, y) = TileOf(plot);
        return (x + 0.5f - player.WorldX, y + 0.5f - (WorldGeometry.FootY(player.WorldY) - WorldGeometry.FootDepth * 0.5f));
    }

    /// <summary>Whether a player can get a hand to a plot: it is built, and close enough.</summary>
    public static bool CanReach(GameState state, PlayerState player, int plot)
    {
        if (player.Zone != ZoneId.SchoolGarden || !IsOpen(state, plot)) return false;
        var (dx, dy) = FromHand(player, plot);
        return CombatSystem.Hypot(dx, dy) <= PlotReach;
    }

    private static bool Plant(GameState state, int number, CropKind? kind)
    {
        var plot = state.Garden.Plots[number];
        if (plot.Crop != null || kind is not { } crop || Crops.All(c => c.Kind != crop) || !SchoolLifeSystems.TakeInventoryItem(state, Spec(crop).SeedItemId)) return false;
        (plot.Crop, plot.DaysGrown, plot.Regrowing) = (crop, 0, false);
        AcademicRecordSystem.Earn(state, SubjectId.Agriculture, ChoreCredit);
        return true;
    }

    /// <summary>One measure of water does one plot, or with the pump's long rose, everything in its row.</summary>
    private static bool Water(GameState state, int number)
    {
        if (state.Garden.Plots[number] is not { Crop: not null, Watered: false } || state.Garden.WateringCan <= 0) return false;
        foreach (var i in PouredOn(state, number)) state.Garden.Plots[i].Watered = true;
        state.Garden.WateringCan--;
        AcademicRecordSystem.Earn(state, SubjectId.Agriculture, ChoreCredit);
        return true;
    }

    /// <summary>The plots that get wet when one is watered.</summary>
    public static IEnumerable<int> PouredOn(GameState state, int number)
    {
        if (CampusUpgrades.TierOf(state, CampusUpgradeKind.GardenBeds) < PumpTier) return [number];
        var rowStart = number - number % BedWidth;
        return Enumerable.Range(rowStart, BedWidth);
    }

    private static bool Harvest(GameState state, PlayerState player, int number, List<SimSoundEvent>? events)
    {
        var plot = state.Garden.Plots[number];
        if (plot.Crop is not { } crop || StageOf(state, number) != CropStage.Ready) return false;
        var spec = Spec(crop);
        var isFirst = !state.Garden.Harvested.ContainsKey(crop);
        state.Garden.Harvested[crop] = state.Garden.Harvested.GetValueOrDefault(crop) + 1;
        var yield = DormKeepsakes.Yield(state, state.Garden.Harvested.Values.Sum());
        Store(state, spec.ItemId, yield);
        AcademicRecordSystem.Earn(state, SubjectId.Agriculture, HarvestCredit + (isFirst ? FirstHarvestBonus : 0f));
        SkillSystem.AwardXp(state, SkillId.Academics, isFirst ? 8 : 3, events);
        if (spec.RegrowDays is { } again) (plot.DaysGrown, plot.Regrowing) = (spec.Days - again, true);
        else (plot.Crop, plot.DaysGrown, plot.Regrowing) = (null, 0, false);
        var (x, y) = TileOf(number);
        RpgSimulation.AddCallout(state, player.Zone, x + 0.5f, y - 0.4f, $"+{yield} {spec.Label}", "#F2C46D");
        return true;
    }

    /// <summary>Puts something from the garden in the basket.</summary>
    internal static void Store(GameState state, string itemId, int quantity)
    {
        var good = GardenShop.Good(itemId) ?? throw new ArgumentException("The garden doesn't give that.", nameof(itemId));
        SchoolLifeSystems.AddInventoryItem(state, good.ItemId, good.Label, good.About, quantity, isContraband: false);
    }

    /// <summary>Makes a loaded garden whole: the right number of plots, and nothing older than ripe.</summary>
    public static void Repair(GameState state)
    {
        var garden = state.Garden ??= new GardenState();
        garden.Harvested ??= [];
        garden.WateringCan = Math.Max(0, garden.WateringCan);
        garden.Plots = [.. (garden.Plots ?? []).Take(PlotCount).Select(p => p ?? new GardenPlot())];
        while (garden.Plots.Count < PlotCount) garden.Plots.Add(new GardenPlot());
        foreach (var plot in garden.Plots)
        {
            if (plot.Crop is { } kind && Crops.All(c => c.Kind != kind)) plot.Crop = null;
            if (plot.Crop is { } crop) plot.DaysGrown = Math.Clamp(plot.DaysGrown, 0, Spec(crop).Days);
            else (plot.DaysGrown, plot.Regrowing) = (0, false);
        }
    }
}
