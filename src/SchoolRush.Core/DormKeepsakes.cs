namespace SchoolRush.Core;

public sealed record Keepsake(NpcId From, string ItemId, string Label, PropKind Kind, string BonusText);

/// <summary>
/// What each partner gives a player at 10 hearts, to stand in Dorm Room 204. There is one of each, all four can stand
/// there together, and each helps for as long as it is out where people can see it.
/// </summary>
public static class DormKeepsakes
{
    public const int CozyPoints = 3;
    public const float TeasetStamina = 15f;
    private const float Boost = 1.10f;
    /// <summary>One more of every tenth thing picked is a tenth more garden.</summary>
    private const int ExtraEvery = 10;

    public static readonly IReadOnlyList<Keepsake> All =
    [
        new(NpcId.MsMercer, "keepsake_inkwell", "Brass Inkwell & Red-Pen Notes", PropKind.InkwellTable, "+3 Cozy, +10% Academics XP"),
        new(NpcId.MrPembrook, "keepsake_teaset", "Rooftop Chamomile Teaset", PropKind.TeasetTable, "+3 Cozy, +15 Morning Stamina"),
        new(NpcId.Clara, "keepsake_herbarium", "Pressed Willow Herbarium", PropKind.HerbariumEasel, "+3 Cozy, +10% Garden Harvest"),
        new(NpcId.Julian, "keepsake_song_stand", "Signed Acoustic Sheet Stand", PropKind.SignedSongStand, "+3 Cozy, +10% Charm & Music XP")
    ];

    public static Keepsake? Of(PropKind kind) => All.FirstOrDefault(k => k.Kind == kind);

    public static Keepsake From(NpcId id) => All.First(k => k.From == id);

    public static bool IsOwned(GameState state, Keepsake keepsake) => state.Dorm.OwnedDecorIds.Contains(keepsake.ItemId);

    public static bool IsPlaced(GameState state, PropKind kind) => state.DormDecor.Any(d => d.Kind == kind);

    /// <summary>Hands over what goes with 10 hearts, and returns whether it is new. It is a present, so nobody asks for it back.</summary>
    internal static bool HandOver(GameState state, int playerId, NpcId id)
    {
        if (!RomanceSystem.IsPartner(state, playerId, id) || RomanceSystem.Hearts(state, playerId, id) < RomanceSystem.MaxHearts || IsOwned(state, From(id))) return false;
        state.Dorm.OwnedDecorIds.Add(From(id).ItemId);
        return true;
    }

    /// <summary>Why one of these can't be put down now, or null when it can, and for everything that isn't one.</summary>
    public static string? WhyNot(GameState state, PropKind kind) =>
        Of(kind) is not { } keepsake ? null
        : !IsOwned(state, keepsake) ? $"{NameOf(state, keepsake.From)} gives you that at {RomanceSystem.MaxHearts} hearts."
        : IsPlaced(state, kind) ? $"There is only one {keepsake.Label}, and it is already out."
        : null;

    private static string NameOf(GameState state, NpcId id) => state.Npcs.First(n => n.Id == id).Name;

    /// <summary>Lets a player look at something a partner gave them, or at the pot one of them thinks nobody knows about.</summary>
    internal static bool Interact(GameState state, PlayerState player, ZoneProp prop, List<SimSoundEvent> events)
    {
        var text = prop.Kind switch
        {
            PropKind.InkwellTable => "Every essay you ever handed her, tied up with ribbon. The red pen gets kinder towards the top. The last one only says \"See me. Any time.\"",
            PropKind.TeasetTable => "Two cups, one pot, and a card in very neat handwriting. \"Four minutes. Not three. I shall know. Yours, A.P.\"",
            PropKind.HerbariumEasel => "A willow twig, pressed flat, from the day you got caught in the rain. There is a thumbprint of mud in the corner. She has labelled that as well.",
            PropKind.SignedSongStand => "Your song, in pencil, with the chords rubbed out and put back four times. He has signed the bottom. Then he has signed it again, better.",
            PropKind.ChamomilePot => "The label says \"DRAINAGE EXPERIMENT. DO NOT TOUCH. A. PEMBROOK.\" It smells like bedtime.",
            _ => null
        };
        if (text == null) return false;
        RpgSimulation.Describe(state, player.PlayerId, prop.Label, WillowCreekWorld.GetZone(player.Zone).DisplayName, [text]);
        events.Add(SimSoundEvent.Interact);
        return true;
    }

    /// <summary>Experience with the help of whatever is standing in the dorm.</summary>
    internal static int Boosted(GameState state, SkillId skill, int xp) => skill switch
    {
        SkillId.Academics when IsPlaced(state, PropKind.InkwellTable) => (int)MathF.Round(xp * Boost),
        SkillId.Charm when IsPlaced(state, PropKind.SignedSongStand) => (int)MathF.Round(xp * Boost),
        _ => xp
    };

    internal static float MusicPoints(GameState state) => IsPlaced(state, PropKind.SignedSongStand) ? Boost : 1f;

    internal static float MorningStamina(GameState state) => IsPlaced(state, PropKind.TeasetTable) ? TeasetStamina : 0f;

    /// <summary>What a harvest is worth, for anything that puts a price on one.</summary>
    public static float HarvestValue(GameState state) => IsPlaced(state, PropKind.HerbariumEasel) ? Boost : 1f;

    /// <summary>How many of a crop come off the plant, given how many have been picked in all with this one.</summary>
    internal static int Yield(GameState state, int pickedInAll) => IsPlaced(state, PropKind.HerbariumEasel) && pickedInAll % ExtraEvery == 0 ? 2 : 1;
}
