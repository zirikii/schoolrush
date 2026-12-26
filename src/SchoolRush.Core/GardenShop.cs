namespace SchoolRush.Core;

/// <summary>What eating or brewing something from the garden does for whoever has it.</summary>
/// <param name="Calm">How much Suspicion it takes off.</param>
public sealed record FarmUse(string Verb, int Stamina = 0, int Hp = 0, int Knowledge = 0, int Calm = 0)
{
    public string Effects => string.Join(", ", new[]
    {
        Stamina > 0 ? $"+{Stamina} Stamina" : null,
        Hp > 0 ? $"+{Hp} HP" : null,
        Knowledge > 0 ? $"+{Knowledge} Knowledge" : null,
        Calm > 0 ? $"-{Calm} Suspicion" : null
    }.OfType<string>());
}

/// <summary>Something the garden or the pen gives.</summary>
/// <param name="Price">What the kitchen pays for one at the crate.</param>
/// <param name="Use">What it does when eaten or brewed, or null when it is only good for selling and giving away.</param>
public sealed record FarmGood(string ItemId, string Label, int Price, string About, FarmUse? Use = null);

public sealed record SeedPacket(CropKind Crop, int Price, string About);

public enum CrateTab
{
    Buy,
    Sell,
    Improve
}

/// <summary>The Seed &amp; Produce Crate, and what everything that grows is good for: its price, its use and who loves it.</summary>
public static class GardenShop
{
    public const int HayPrice = 5;
    /// <summary>The most bales that fit beside the crate.</summary>
    public const int MostHay = 20;
    public const int MostAtOnce = 20;

    public const string EggId = "fresh_egg";
    public const string CloverId = "soft_clover_bundle";

    private const int LovedGift = 25;
    private const int NiceGift = 15;
    private const int LavenderCalm = 12;

    public static readonly IReadOnlyList<SeedPacket> Packets =
    [
        new(CropKind.SweetRadish, 5, "Quick and crunchy. Hard to get wrong."),
        new(CropKind.SunBerry, 14, "One bush, picked again and again."),
        new(CropKind.WillowChamomile, 12, "Smells like a rooftop somebody won't talk about."),
        new(CropKind.GoldenMarigold, 12, "Bright as a gold star on a test."),
        new(CropKind.PeppermintLeaf, 14, "Makes a tea that finishes homework."),
        new(CropKind.MoonlightLavender, 20, "Slow, and worth it. Calms a whole room.")
    ];

    public static readonly IReadOnlyList<FarmGood> Goods =
    [
        new("sweet_radish", "Sweet Radish", 14, "Crunchy, with a kick.", new("Eat", Stamina: 20)),
        new("sun_berry", "Sun Berry", 12, "Still warm from the bush.", new("Eat", Stamina: 45)),
        new("willow_chamomile", "Willow Chamomile", 32, "For tea, or for somebody who grows his own in secret.", new("Brew", Stamina: 20, Calm: 4)),
        new("golden_marigold", "Golden Marigold", 30, "Not for eating. It brightens any desk."),
        new("peppermint_leaf", "Peppermint Leaf", 46, "One cup and the page stops swimming.", new("Brew", Stamina: 60, Knowledge: 10)),
        new("moonlight_lavender", "Moonlight Lavender", 68, "It is hard to suspect anyone who smells like this.", new("Brew", Calm: LavenderCalm)),
        new(EggId, "Fresh Egg", 18, "Laid this morning, by somebody proud of it.", new("Cook", Stamina: 30, Hp: 10)),
        new(CloverId, "Soft Clover Bundle", 35, "Tied up with shed bunny fluff. Lucky, probably.", new("Nibble", Stamina: 10))
    ];

    /// <summary>The one thing from the garden each person would pick for themselves.</summary>
    private static readonly IReadOnlyDictionary<NpcId, string> Favourites = new Dictionary<NpcId, string>
    {
        [NpcId.MrPembrook] = "willow_chamomile",
        [NpcId.Nadia] = "sun_berry",
        [NpcId.Danny] = "sun_berry",
        [NpcId.MsMercer] = "golden_marigold",
        [NpcId.Rocco] = EggId,
        [NpcId.UncleLou] = "peppermint_leaf",
        [NpcId.Tessa] = "moonlight_lavender"
    };

    public static SeedPacket Packet(CropKind crop) => Packets.First(p => p.Crop == crop);

    public static FarmGood? Good(string? itemId) => Goods.FirstOrDefault(g => g.ItemId == itemId);

    public static int CountOf(GameState state, string itemId) => state.Inventory.Where(i => i.ItemId == itemId).Sum(i => i.Quantity);

    /// <summary>The friendship a gift is worth to someone. Chamomile is worth more to Mr. Pembrook than he would ever say.</summary>
    public static int GiftPoints(NpcId to, string itemId) =>
        itemId is "mint_gift_box" or "cafeteria_bento" ? LovedGift
        : Favourites.GetValueOrDefault(to) != itemId ? NiceGift
        : to == NpcId.MrPembrook ? 35
        : LovedGift;

    public static bool BuySeeds(GameState state, CropKind? kind, int quantity)
    {
        if (kind is not { } crop || Packets.All(p => p.Crop != crop) || !Pay(state, Packet(crop).Price, quantity)) return false;
        Stock(state, crop, quantity);
        return true;
    }

    internal static void Stock(GameState state, CropKind crop, int quantity)
    {
        var spec = GardenSystem.Spec(crop);
        SchoolLifeSystems.AddInventoryItem(state, spec.SeedItemId, $"{spec.Label} Seeds", $"Ready {spec.Days} watered days after planting.", quantity, isContraband: false);
    }

    public static bool BuyHay(GameState state, int quantity)
    {
        if (state.Animals.HayBales + quantity > MostHay || !Pay(state, HayPrice, quantity)) return false;
        state.Animals.HayBales += quantity;
        return true;
    }

    /// <summary>Sells some of one thing, or as many as there are when fewer are left.</summary>
    public static bool Sell(GameState state, string? itemId, int quantity)
    {
        if (Good(itemId) is not { } good || quantity <= 0) return false;
        var sold = 0;
        while (sold < quantity && SchoolLifeSystems.TakeInventoryItem(state, good.ItemId)) sold++;
        state.Money += sold * good.Price;
        return sold > 0;
    }

    public static bool Eat(GameState state, PlayerState player, string? itemId)
    {
        if (Good(itemId) is not { Use: { } use } good || !SchoolLifeSystems.TakeInventoryItem(state, good.ItemId)) return false;
        player.Stamina = Math.Min(player.MaxStamina, player.Stamina + use.Stamina);
        player.Hp = Math.Min(player.MaxHp, player.Hp + use.Hp);
        state.SchoolLife.Knowledge = Math.Min(100, state.SchoolLife.Knowledge + use.Knowledge);
        SuspicionSystem.Reduce(state, use.Calm);
        (state.ToastMessage, state.ToastTimer) = ($"{good.Label}: {use.Effects}.", 3f);
        return true;
    }

    /// <summary>Hands something over to a person in reach, who says what they think of it.</summary>
    public static bool Give(GameState state, PlayerState player, NpcId? to, string? itemId, List<SimSoundEvent>? events)
    {
        if (Good(itemId) is not { } good || Nearby(state, player) is not { } npc || npc.Id != to) return false;
        if (!SchoolLifeSystems.GiveGift(state, player.PlayerId, npc.Id, good.ItemId, events)) return false;
        if (good.ItemId == "moonlight_lavender") SuspicionSystem.Reduce(state, LavenderCalm);
        SchoolLifeSystems.CloseSession(state, player.PlayerId);
        var (name, role, look) = SceneCast.KnownAs(state, npc);
        RpgSimulation.OpenDialogue(state, player.PlayerId, SceneCast.KeyOf(state, npc.Id), new(name, role, look, npc.Id), [Thanks(npc.Id, good)]);
        return true;
    }

    /// <summary>The person a player could hand something to now, or null when nobody is close.</summary>
    public static NpcState? Nearby(GameState state, PlayerState player)
    {
        var zone = WillowCreekWorld.GetZone(player.Zone);
        return state.Npcs
            .Select(npc => (Npc: npc, At: ActorBodies.IsFollowing(state, npc.Id) ? (state.Sidekick.Zone, state.Sidekick.WorldX, state.Sidekick.WorldY) : (npc.Zone, npc.WorldX, npc.WorldY)))
            .Where(n => n.At.Zone == player.Zone && CombatSystem.Hypot(n.At.WorldX - player.WorldX, n.At.WorldY - player.WorldY) <= Constants.InteractRadius
                                                 && ZoneSweeps.HasClearLine(zone, player.WorldX, player.WorldY, n.At.WorldX, n.At.WorldY, []))
            .OrderBy(n => CombatSystem.Hypot(n.At.WorldX - player.WorldX, n.At.WorldY - player.WorldY))
            .Select(n => n.Npc)
            .FirstOrDefault();
    }

    private static bool Pay(GameState state, int each, int quantity)
    {
        if (quantity is < 1 or > MostAtOnce || state.Money < each * quantity) return false;
        state.Money -= each * quantity;
        return true;
    }

    private static string Thanks(NpcId who, FarmGood good) => (who, Favourites.GetValueOrDefault(who) == good.ItemId) switch
    {
        (NpcId.MrPembrook, true) => "Is that... from the school garden? Hm. Good colour. Picked at the right hour. You did not get this advice from me, and I did not tear up just now.",
        (NpcId.MrPembrook, false) => "A gift. For the warden. In thirty years nobody has tried that one. Thank you. Lights out is still at ten.",
        (NpcId.Nadia, true) => "Sun Berries! My grandmother grew these. Okay. You're officially on the good-snacks list, and that list is two people long.",
        (NpcId.Nadia, false) => "You grew this? With dirt and everything? I'm putting it on my music stand. Next to the metronome, where the important things go.",
        (NpcId.Danny, true) => "Are these the ones from the garden? I've been walking past that bush for three days being SO strong about it.",
        (NpcId.Danny, false) => "For me? Hang on, I'm taking a picture of it. Every good investigation needs a nice page.",
        (NpcId.MsMercer, true) => "Marigolds. The exact yellow of a perfect score. They're going on my desk, and no, it doesn't change your grade. It does change my morning.",
        (NpcId.MsMercer, false) => "Homegrown? Show your work. No, really, show me. I'd like to see how those rows are coming along.",
        (NpcId.Rocco, true) => "A fresh egg. That's six grams of protein, and somebody warm made it. Tell the hen Rocco says thanks. By name.",
        (NpcId.Rocco, false) => "You're giving me a plant. ...Nobody's ever given me a plant. I'm going to name it. Don't tell the guys.",
        (NpcId.UncleLou, true) => "Peppermint! My old partner used to put this in my thermos on long nights. Kid, that's the nicest thing in this whole mop closet.",
        (NpcId.UncleLou, false) => "Look at you, up to the elbows in dirt. I'm writing 'agricultural expenses' on the form and nobody can stop me.",
        (NpcId.Tessa, true) => "Moonlight Lavender? That goes for a fortune in town, and you're just handing it to me. Bad for business. Lovely, though.",
        (NpcId.Tessa, false) => "Free, fresh, and no strings. I keep looking for the strings. Fine. Thank you. Don't make it weird.",
        (NpcId.ViperCrane, _) => "Oh! That's really thoughtful. People don't usually bring me things. I'm the one who carries them.",
        _ => throw new ArgumentOutOfRangeException(nameof(who), who, null)
    };
}
