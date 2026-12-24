using System.Text.Json;
using System.Text.Json.Serialization;

namespace SchoolRush.Core;

public enum SkinTone { Porcelain, Rose, Peach, Honey, Bronze, Sienna, Umber, Ebony }

/// <summary>Hairstyles, in the row order of Content/act1-player-heads.png.</summary>
public enum HairStyle { ClassicSam, Spiky, SidePart, Curly, Quiff, SlickBack, Bob, Ponytail, LongWaves }

public enum HairColor { Espresso, Black, Chestnut, Auburn, Ginger, Blonde, Platinum, Silver, HotPink, RebelRed, Teal, Violet }

public enum EyeColor { DarkBrown, Hazel, Amber, Green, Blue, Grey, Violet }

/// <summary>Uniform cuts, in the row order of Content/act1-player-body.png.</summary>
public enum UniformStyle { ClassicBlazer, VestAndShirt, OpenHoodie, PrepCardigan, VarsityJacket }

/// <summary>Fabric dyes shared by uniforms, ties, accessories and bags.</summary>
public enum ClothColor { Navy, RoyalBlue, Teal, Forest, Crimson, Burgundy, Plum, Rose, Mustard, Tan, Leather, Cream, Charcoal, Black }

/// <summary>Leg wear, in the row order of Content/act1-player-body.png.</summary>
public enum BottomsStyle { Slacks, Skirt, Shorts }

public enum BottomsColor { Charcoal, Black, Navy, Khaki, Olive, Cream, GreyPlaid, CrimsonPlaid }

public enum ShoeStyle { CreamTrainers, WhiteTrainers, RedHighTops, BlueHighTops, BlackBoots, BrownLoafers, BlackLoafers, MustardKicks }

/// <summary>Everything up to <see cref="Beanie"/> is headwear, in the column order of Content/act1-player-heads.png.</summary>
public enum Accessory { None, Glasses, CoolShades, Headphones, CheekBandAid, Headband, Beanie, Scarf }

public enum BackpackStyle { None, ClassicPack, MessengerBag, StreetPack }

/// <summary>What a player looks like. The default is Sam Reyes as drawn on the cast sheet.</summary>
[JsonConverter(typeof(PlayerAppearanceJsonConverter))]
public sealed record PlayerAppearance
{
    public SkinTone Skin { get; init; } = SkinTone.Honey;
    public HairStyle Hair { get; init; } = HairStyle.ClassicSam;
    public HairColor HairColor { get; init; } = HairColor.Espresso;
    public EyeColor Eyes { get; init; } = EyeColor.DarkBrown;
    public UniformStyle Uniform { get; init; } = UniformStyle.ClassicBlazer;
    public ClothColor UniformColor { get; init; } = ClothColor.Navy;
    public ClothColor AccentColor { get; init; } = ClothColor.Crimson;
    public BottomsStyle Bottoms { get; init; } = BottomsStyle.Slacks;
    public BottomsColor BottomsColor { get; init; } = BottomsColor.Charcoal;
    public ShoeStyle Shoes { get; init; } = ShoeStyle.CreamTrainers;
    public Accessory Accessory { get; init; } = Accessory.None;
    public ClothColor AccessoryColor { get; init; } = ClothColor.Crimson;
    public BackpackStyle Backpack { get; init; } = BackpackStyle.None;
    public ClothColor BackpackColor { get; init; } = ClothColor.Leather;

    public static readonly PlayerAppearance Sam = new();

    public static readonly PlayerAppearance Jules = new()
    {
        Skin = SkinTone.Peach,
        Hair = HairStyle.Bob,
        HairColor = HairColor.Chestnut,
        Bottoms = BottomsStyle.Skirt,
        BottomsColor = BottomsColor.Navy,
        Shoes = ShoeStyle.BrownLoafers,
        Backpack = BackpackStyle.MessengerBag
    };

    /// <summary>Player 2 starts as Jules Park, so a co-op pair never looks alike by accident.</summary>
    public static PlayerAppearance DefaultFor(int playerId) => playerId == 1 ? Jules : Sam;

    /// <summary>The cast sheet row that already shows this exact look, or null when it has to be composed.</summary>
    [JsonIgnore]
    public int? CastRow => this == Sam ? 0 : this == Jules ? 1 : null;

    public static PlayerAppearance Random(Random rng)
    {
        var look = Sam;
        foreach (var option in AppearanceCatalog.Options) look = option.With(look, rng.Next(option.Names.Count));
        if (look.AccentColor == look.UniformColor)
            look = look with { AccentColor = look.UniformColor == ClothColor.Cream ? ClothColor.Crimson : ClothColor.Cream };
        return look;
    }
}

/// <summary>
/// Stores a look as one name per option. A missing, misspelt or newer value falls back to Sam's,
/// so one odd field never costs a player their save.
/// </summary>
public sealed class PlayerAppearanceJsonConverter : JsonConverter<PlayerAppearance>
{
    public override bool HandleNull => true;

    public override PlayerAppearance Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var json = JsonDocument.ParseValue(ref reader);
        var look = PlayerAppearance.Sam;
        if (json.RootElement.ValueKind != JsonValueKind.Object) return look;
        foreach (var option in AppearanceCatalog.Options)
        {
            if (!json.RootElement.TryGetProperty(option.Key, out var value) || value.ValueKind != JsonValueKind.String) continue;
            var index = option.IndexOf(value.GetString()!);
            if (index >= 0) look = option.With(look, index);
        }
        return look;
    }

    public override void Write(Utf8JsonWriter writer, PlayerAppearance? value, JsonSerializerOptions options)
    {
        var look = value ?? PlayerAppearance.Sam;
        writer.WriteStartObject();
        foreach (var option in AppearanceCatalog.Options) writer.WriteString(option.Key, option.Values[option.Get(look)]);
        writer.WriteEndObject();
    }
}

/// <summary>The name on the student ID and above the player's head. People in story scenes use it too.</summary>
public static class PlayerAlias
{
    public const int MaxLength = 16;

    public static string DefaultFor(int playerId) => playerId == 1 ? "Jules Park" : "Sam Reyes";

    public static bool IsAllowed(char c) => char.IsAsciiLetterOrDigit(c) || c is ' ' or '-' or '\'' or '.' or '!';

    /// <summary>The name after one typed character, with each word capitalised. Characters that do not fit are ignored.</summary>
    public static string Append(string name, char c)
    {
        if (!IsAllowed(c) || name.Length >= MaxLength) return name;
        var wordStart = name.Length == 0 || name[^1] == ' ';
        if (c == ' ' && wordStart) return name;
        return name + (wordStart ? char.ToUpperInvariant(c) : c);
    }

    /// <summary>Keeps only drawable characters and collapses spaces. An empty name becomes the character's own.</summary>
    public static string Clean(string? raw, int playerId = 0)
    {
        var words = new string((raw ?? "").Where(IsAllowed).ToArray()).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var name = string.Join(' ', words);
        if (name.Length > MaxLength) name = name[..MaxLength].TrimEnd();
        return name.Length == 0 ? DefaultFor(playerId) : name;
    }
}
