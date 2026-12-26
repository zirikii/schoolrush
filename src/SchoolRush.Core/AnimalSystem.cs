namespace SchoolRush.Core;

public enum AnimalKind
{
    Hen,
    Bunny
}

/// <param name="FromTier">The tier of the animal pen this one moves in with.</param>
public sealed record AnimalSpec(string Id, string Name, AnimalKind Kind, int FromTier);

public sealed class SchoolAnimal : IWalker
{
    public string Id { get; set; } = "";
    /// <summary>From 0 to 100. A heart is worth 20.</summary>
    public int Happiness { get; set; }
    public bool PettedToday { get; set; }
    public ZoneId Zone { get; set; } = ZoneId.SchoolGarden;
    public float WorldX { get; set; }
    public float WorldY { get; set; }
    public Direction Facing { get; set; } = Direction.S;
    public float WalkPhase { get; set; }
    public float WalkSeconds { get; set; }
}

public sealed class AnimalPenState
{
    public List<SchoolAnimal> Animals { get; set; } = AnimalSystem.Everyone();
    public bool TroughFilled { get; set; }
    /// <summary>In the baskets by the coop and the hutch, waiting to be collected.</summary>
    public int EggsWaiting { get; set; }
    public int CloverWaiting { get; set; }
}

/// <summary>The hens and bunnies in the School Garden's pen: who they are, feeding and petting.</summary>
public static class AnimalSystem
{
    public const int MaxHappiness = 100;
    public const int HappinessPerHeart = 20;
    public const int HappinessPerPet = 15;

    public static readonly IReadOnlyList<AnimalSpec> Roster =
    [
        new("hen_cluckers", "Cluckers", AnimalKind.Hen, 1),
        new("hen_pippin", "Pippin", AnimalKind.Hen, 1),
        new("bunny_clover", "Clover", AnimalKind.Bunny, 1),
        new("bunny_mochi", "Mochi", AnimalKind.Bunny, 1),
        new("hen_button", "Button", AnimalKind.Hen, 2),
        new("bunny_biscuit", "Biscuit", AnimalKind.Bunny, 2)
    ];

    public static AnimalSpec Spec(string id) => Roster.First(a => a.Id == id);

    public static int Hearts(SchoolAnimal animal) => animal.Happiness / HappinessPerHeart;

    /// <summary>Everyone who lives in the pen at its tier.</summary>
    public static IEnumerable<SchoolAnimal> Residents(GameState state)
    {
        var tier = CampusUpgrades.TierOf(state, CampusUpgradeKind.AnimalPen);
        return state.Animals.Animals.Where(a => Spec(a.Id).FromTier <= tier);
    }

    public static List<SchoolAnimal> Everyone() => [.. Roster.Select((spec, i) => AtHome(spec, i))];

    private static SchoolAnimal AtHome(AnimalSpec spec, int number)
    {
        var (x, y) = SchoolGarden.AnimalSpots[number];
        return new SchoolAnimal { Id = spec.Id, WorldX = x, WorldY = y };
    }

    public static bool Pet(GameState state, PlayerState player, string? animalId)
    {
        if (Residents(state).FirstOrDefault(a => a.Id == animalId) is not { PettedToday: false } animal) return false;
        if (CombatSystem.Hypot(animal.WorldX - player.WorldX, animal.WorldY - player.WorldY) > Constants.InteractRadius) return false;
        animal.PettedToday = true;
        animal.Happiness = Math.Min(MaxHappiness, animal.Happiness + HappinessPerPet);
        return true;
    }

    public static bool FillTrough(GameState state, PlayerState player)
    {
        var zone = WillowCreekWorld.GetZone(ZoneId.SchoolGarden);
        var trough = PropLayout.For(zone, state).First(p => p.Kind == PropKind.HayTrough);
        if (state.Animals.TroughFilled || !PropLayout.IsWithinReach(zone, trough, player.WorldX, player.WorldY)) return false;
        if (CombatSystem.Hypot(trough.CenterX - player.WorldX, trough.CenterY - player.WorldY) > Constants.InteractRadius) return false;
        return state.Animals.TroughFilled = true;
    }

    public static void StartNewDay(GameState state)
    {
        state.Animals.TroughFilled = false;
        foreach (var animal in state.Animals.Animals) animal.PettedToday = false;
    }

    /// <summary>Makes a loaded pen whole: one of everybody on the roster, and nobody else.</summary>
    public static void Repair(GameState state)
    {
        var pen = state.Animals ??= new AnimalPenState();
        var saved = (pen.Animals ?? []).Where(a => a != null).ToLookup(a => a.Id);
        pen.Animals = [.. Roster.Select((spec, i) => saved[spec.Id].FirstOrDefault() ?? AtHome(spec, i))];
        foreach (var animal in pen.Animals) animal.Happiness = Math.Clamp(animal.Happiness, 0, MaxHappiness);
        (pen.EggsWaiting, pen.CloverWaiting) = (Math.Max(0, pen.EggsWaiting), Math.Max(0, pen.CloverWaiting));
    }
}
