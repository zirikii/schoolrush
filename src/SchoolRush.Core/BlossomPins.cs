namespace SchoolRush.Core;

/// <summary>
/// Where the pin comes from that asks somebody the question. Tessa can always get one, and the garden crate has a flower
/// press for anyone who would rather make it. One pin asks one person, and nobody can stock up on more than there are
/// people left to ask.
/// </summary>
public static class BlossomPins
{
    public const int PressCost = 80;
    public const int ShopPrice = 180;
    public static readonly IReadOnlyList<string> Pressed = ["willow_chamomile", "moonlight_lavender"];

    private const int BedsWithAPress = 2;

    public static int InTheBag(GameState state) => state.Inventory.FirstOrDefault(i => i.ItemId == RomanceSystem.ConfessionItemId)?.Quantity ?? 0;

    /// <summary>Whether another pin would have somebody to go to. In co-op both players take pins from one bag.</summary>
    public static bool IsNeeded(GameState state) => InTheBag(state) < state.Players.Sum(p => RomanceSystem.Candidates.Count(id => !RomanceSystem.IsPartner(state, p.PlayerId, id)));

    /// <summary>The press comes with the third bed, or as soon as anybody has a use for it.</summary>
    public static bool IsPressOut(GameState state) => IsNeeded(state) &&
        (CampusUpgrades.TierOf(state, CampusUpgradeKind.GardenBeds) >= BedsWithAPress ||
         state.Players.Any(p => RomanceSystem.Candidates.Any(id => RomanceSystem.Hearts(state, p.PlayerId, id) >= RomanceSystem.ConfessionHearts)));

    /// <summary>What is still missing to press one, or null when it can be done now.</summary>
    public static string? Missing(GameState state)
    {
        var missing = Pressed.Where(id => !state.Inventory.Any(i => i.ItemId == id && i.Quantity > 0)).Select(id => $"one {RomanceCatalog.Describe(id).Label}").ToList();
        if (state.Money < PressCost) missing.Add($"${PressCost} for the brass");
        return missing.Count == 0 ? null : string.Join(" and ", missing);
    }

    /// <summary>Presses one blossom onto a pin. Returns whether it was made.</summary>
    public static bool Press(GameState state, List<SimSoundEvent>? events = null)
    {
        if (!IsPressOut(state) || Missing(state) != null) return false;
        foreach (var id in Pressed) SchoolLifeSystems.TakeInventoryItem(state, id);
        state.Money -= PressCost;
        Pack(state, 1);
        events?.Add(SimSoundEvent.RomanceHeart);
        return true;
    }

    internal static void Pack(GameState state, int quantity)
    {
        var (label, description) = RomanceCatalog.Describe(RomanceSystem.ConfessionItemId);
        SchoolLifeSystems.AddInventoryItem(state, RomanceSystem.ConfessionItemId, label, description, quantity, isContraband: false);
    }
}
