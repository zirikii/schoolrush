using System.Text;

namespace SchoolRush.Core;

public readonly record struct Rgb(byte R, byte G, byte B)
{
    /// <summary>Packed the way MonoGame stores a colour: red in the lowest byte.</summary>
    public uint Packed => 0xFF000000u | (uint)B << 16 | (uint)G << 8 | R;

    public static Rgb Lerp(Rgb a, Rgb b, float t) => new(Mix(a.R, b.R, t), Mix(a.G, b.G, t), Mix(a.B, b.B, t));

    private static byte Mix(byte a, byte b, float t) => (byte)MathF.Round(a + (b - a) * t);
}

/// <summary>A material in three tones. The darkest folds go below the shadow tone.</summary>
public readonly record struct ColorRamp(Rgb Shadow, Rgb Midtone, Rgb Highlight)
{
    private const int Steps = 12;

    public Rgb At(byte shade)
    {
        // Banded, so shading stays in flat pixel-art clusters.
        var t = MathF.Round(shade / 255f * Steps) / Steps * 3f;
        if (t < 1f) return Rgb.Lerp(new Rgb((byte)(Shadow.R * 0.52f), (byte)(Shadow.G * 0.52f), (byte)(Shadow.B * 0.52f)), Shadow, t);
        return t < 2f ? Rgb.Lerp(Shadow, Midtone, t - 1f) : Rgb.Lerp(Midtone, Highlight, t - 2f);
    }

    public static ColorRamp From(uint shadow, uint midtone, uint highlight) => new(Hex(shadow), Hex(midtone), Hex(highlight));

    private static Rgb Hex(uint value) => new((byte)(value >> 16), (byte)(value >> 8), (byte)value);
}

public enum AppearanceTab { Face, Uniform, Extras }

/// <summary>One row of the customizer: a set of named choices for a single part of the look.</summary>
public sealed class AppearanceOption
{
    public required AppearanceTab Tab { get; init; }
    public required string Label { get; init; }
    /// <summary>The field name in saves and network messages.</summary>
    public required string Key { get; init; }
    /// <summary>The stored value of each choice.</summary>
    public required IReadOnlyList<string> Values { get; init; }
    /// <summary>The name shown for each choice.</summary>
    public required IReadOnlyList<string> Names { get; init; }
    public required Func<PlayerAppearance, int> Get { get; init; }
    /// <summary>The look with another choice. An index past either end means the last choice on that side.</summary>
    public required Func<PlayerAppearance, int, PlayerAppearance> With { get; init; }
    /// <summary>The colour of each choice, or null when the choices are shapes.</summary>
    public Func<int, ColorRamp>? Swatch { get; init; }
    /// <summary>The check lines woven over a choice's colour, if it has any.</summary>
    public Func<int, ColorRamp?>? Lines { get; init; }
    /// <summary>The pose that shows a shape choice best on its thumbnail, and the first pixel row to show.</summary>
    public (PlayerPose Pose, int Top) Thumbnail { get; init; }

    public int IndexOf(string value)
    {
        for (var i = 0; i < Values.Count; i++)
        {
            if (string.Equals(Values[i], value, StringComparison.OrdinalIgnoreCase)) return i;
        }
        return -1;
    }

    public PlayerAppearance Step(PlayerAppearance look, int delta) =>
        With(look, ((Get(look) + delta) % Names.Count + Names.Count) % Names.Count);
}

public sealed record AppearancePreset(string Name, PlayerAppearance Look);

/// <summary>Every customizer choice: its name, colours and place on the screen.</summary>
public static class AppearanceCatalog
{
    public static readonly IReadOnlyList<AppearanceOption> Options =
    [
        Choice<SkinTone>(AppearanceTab.Face, "Skin Tone", "skin", a => (int)a.Skin, (a, i) => a with { Skin = (SkinTone)i }, i => Skin((SkinTone)i)),
        Choice<HairStyle>(AppearanceTab.Face, "Hairstyle", "hair", a => (int)a.Hair, (a, i) => a with { Hair = (HairStyle)i }, thumbnail: (PlayerPose.Front, 1)),
        Choice<HairColor>(AppearanceTab.Face, "Hair Color", "hairColor", a => (int)a.HairColor, (a, i) => a with { HairColor = (HairColor)i }, i => Hair((HairColor)i)),
        Choice<EyeColor>(AppearanceTab.Face, "Eye Color", "eyes", a => (int)a.Eyes, (a, i) => a with { Eyes = (EyeColor)i }, i => Eyes((EyeColor)i)),
        Choice<UniformStyle>(AppearanceTab.Uniform, "Uniform", "uniform", a => (int)a.Uniform, (a, i) => a with { Uniform = (UniformStyle)i }, thumbnail: (PlayerPose.Front, 15)),
        Choice<ClothColor>(AppearanceTab.Uniform, "Uniform Color", "uniformColor", a => (int)a.UniformColor, (a, i) => a with { UniformColor = (ClothColor)i }, i => Cloth((ClothColor)i)),
        Choice<ClothColor>(AppearanceTab.Uniform, "Tie & Trim", "accentColor", a => (int)a.AccentColor, (a, i) => a with { AccentColor = (ClothColor)i }, i => Cloth((ClothColor)i)),
        Choice<BottomsStyle>(AppearanceTab.Uniform, "Bottoms", "bottoms", a => (int)a.Bottoms, (a, i) => a with { Bottoms = (BottomsStyle)i }, thumbnail: (PlayerPose.Front, 28)),
        Choice<BottomsColor>(AppearanceTab.Uniform, "Bottoms Color", "bottomsColor", a => (int)a.BottomsColor, (a, i) => a with { BottomsColor = (BottomsColor)i }, i => Bottoms((BottomsColor)i), lines: i => Plaid((BottomsColor)i)),
        Choice<ShoeStyle>(AppearanceTab.Uniform, "Shoes", "shoes", a => (int)a.Shoes, (a, i) => a with { Shoes = (ShoeStyle)i }, i => Shoes((ShoeStyle)i)),
        Choice<Accessory>(AppearanceTab.Extras, "Accessory", "accessory", a => (int)a.Accessory, (a, i) => a with { Accessory = (Accessory)i }, thumbnail: (PlayerPose.Front, 1)),
        Choice<ClothColor>(AppearanceTab.Extras, "Accessory Color", "accessoryColor", a => (int)a.AccessoryColor, (a, i) => a with { AccessoryColor = (ClothColor)i }, i => Cloth((ClothColor)i)),
        Choice<BackpackStyle>(AppearanceTab.Extras, "Backpack", "backpack", a => (int)a.Backpack, (a, i) => a with { Backpack = (BackpackStyle)i }, thumbnail: (PlayerPose.Back, 15)),
        Choice<ClothColor>(AppearanceTab.Extras, "Backpack Color", "backpackColor", a => (int)a.BackpackColor, (a, i) => a with { BackpackColor = (ClothColor)i }, i => Cloth((ClothColor)i))
    ];

    public static readonly IReadOnlyList<AppearancePreset> Presets =
    [
        new("Sam Classic", PlayerAppearance.Sam),
        new("Jules Classic", PlayerAppearance.Jules),
        new("Prep Scholar", new PlayerAppearance
        {
            Skin = SkinTone.Porcelain, Hair = HairStyle.SidePart, HairColor = HairColor.Auburn, Eyes = EyeColor.Green,
            Uniform = UniformStyle.PrepCardigan, UniformColor = ClothColor.Forest, AccentColor = ClothColor.Cream,
            BottomsColor = BottomsColor.Khaki, Shoes = ShoeStyle.BrownLoafers,
            Accessory = Accessory.Glasses, AccessoryColor = ClothColor.Black, Backpack = BackpackStyle.MessengerBag
        }),
        new("Hallway Rebel", new PlayerAppearance
        {
            Skin = SkinTone.Peach, Hair = HairStyle.Spiky, HairColor = HairColor.HotPink, Eyes = EyeColor.Violet,
            Uniform = UniformStyle.OpenHoodie, UniformColor = ClothColor.Charcoal, AccentColor = ClothColor.Crimson,
            BottomsColor = BottomsColor.CrimsonPlaid, Shoes = ShoeStyle.BlackBoots,
            Accessory = Accessory.CheekBandAid, AccessoryColor = ClothColor.Cream, Backpack = BackpackStyle.StreetPack, BackpackColor = ClothColor.Black
        }),
        new("Varsity Captain", new PlayerAppearance
        {
            Skin = SkinTone.Umber, Hair = HairStyle.Curly, HairColor = HairColor.Black, Eyes = EyeColor.Amber,
            Uniform = UniformStyle.VarsityJacket, UniformColor = ClothColor.Crimson, AccentColor = ClothColor.Mustard,
            Bottoms = BottomsStyle.Shorts, BottomsColor = BottomsColor.Navy, Shoes = ShoeStyle.RedHighTops,
            Accessory = Accessory.Headband, AccessoryColor = ClothColor.Mustard
        }),
        new("Art Club", new PlayerAppearance
        {
            Skin = SkinTone.Bronze, Hair = HairStyle.Bob, HairColor = HairColor.Teal, Eyes = EyeColor.Hazel,
            Uniform = UniformStyle.VestAndShirt, UniformColor = ClothColor.Mustard, AccentColor = ClothColor.Plum,
            Bottoms = BottomsStyle.Skirt, BottomsColor = BottomsColor.GreyPlaid, Shoes = ShoeStyle.WhiteTrainers,
            Accessory = Accessory.Beanie, AccessoryColor = ClothColor.Plum, Backpack = BackpackStyle.ClassicPack, BackpackColor = ClothColor.Teal
        }),
        new("Night Owl", new PlayerAppearance
        {
            Skin = SkinTone.Rose, Hair = HairStyle.LongWaves, HairColor = HairColor.Violet, Eyes = EyeColor.Grey,
            Uniform = UniformStyle.OpenHoodie, UniformColor = ClothColor.Plum, AccentColor = ClothColor.Black,
            BottomsColor = BottomsColor.Black, Shoes = ShoeStyle.BlueHighTops,
            Accessory = Accessory.Headphones, AccessoryColor = ClothColor.Teal
        })
    ];

    public static ColorRamp Skin(SkinTone tone) => tone switch
    {
        SkinTone.Porcelain => ColorRamp.From(0xC08468, 0xF8D3B4, 0xFFEBD6),
        SkinTone.Rose => ColorRamp.From(0xB87058, 0xF2B898, 0xFFD8C0),
        SkinTone.Peach => ColorRamp.From(0xB07048, 0xF4C088, 0xFFDCB0),
        SkinTone.Honey => ColorRamp.From(0xA6622F, 0xECA45E, 0xFAC280),
        SkinTone.Bronze => ColorRamp.From(0x8A4E26, 0xC98248, 0xE2A468),
        SkinTone.Sienna => ColorRamp.From(0x6E3A1E, 0xA8683A, 0xC68852),
        SkinTone.Umber => ColorRamp.From(0x562C1A, 0x864C2C, 0xA86A42),
        SkinTone.Ebony => ColorRamp.From(0x3E2016, 0x623626, 0x84503A),
        _ => throw new ArgumentOutOfRangeException(nameof(tone), tone, null)
    };

    public static ColorRamp Hair(HairColor color) => color switch
    {
        HairColor.Espresso => ColorRamp.From(0x362116, 0x543421, 0x7C4F33),
        HairColor.Black => ColorRamp.From(0x1E1C24, 0x34323E, 0x5E6070),
        HairColor.Chestnut => ColorRamp.From(0x562C19, 0x7C4224, 0xA86A3C),
        HairColor.Auburn => ColorRamp.From(0x6A2618, 0x983E22, 0xC8683A),
        HairColor.Ginger => ColorRamp.From(0x98401A, 0xD06A28, 0xF49C4C),
        HairColor.Blonde => ColorRamp.From(0xA8702C, 0xE0AC4C, 0xFADC88),
        HairColor.Platinum => ColorRamp.From(0xA89878, 0xDCD0B0, 0xFAF4E0),
        HairColor.Silver => ColorRamp.From(0x6E7484, 0xA4ACBC, 0xDCE2EC),
        HairColor.HotPink => ColorRamp.From(0x942A62, 0xDC5494, 0xFA96C0),
        HairColor.RebelRed => ColorRamp.From(0x7A1420, 0xBE2A32, 0xEC6050),
        HairColor.Teal => ColorRamp.From(0x145A64, 0x26929A, 0x6CD0C8),
        HairColor.Violet => ColorRamp.From(0x46287A, 0x7446B4, 0xAE84E4),
        _ => throw new ArgumentOutOfRangeException(nameof(color), color, null)
    };

    public static ColorRamp Eyes(EyeColor color) => color switch
    {
        EyeColor.DarkBrown => ColorRamp.From(0x1E100A, 0x3A2014, 0x5C3620),
        EyeColor.Hazel => ColorRamp.From(0x5A3A18, 0x8E6428, 0xBE9448),
        EyeColor.Amber => ColorRamp.From(0x964C0C, 0xDA8A1C, 0xFABE4C),
        EyeColor.Green => ColorRamp.From(0x185428, 0x2E9048, 0x66C878),
        EyeColor.Blue => ColorRamp.From(0x1C4A96, 0x347CD2, 0x7CB8F4),
        EyeColor.Grey => ColorRamp.From(0x4A5664, 0x788898, 0xB0BECA),
        EyeColor.Violet => ColorRamp.From(0x56289A, 0x8C50D8, 0xC090F8),
        _ => throw new ArgumentOutOfRangeException(nameof(color), color, null)
    };

    public static ColorRamp Cloth(ClothColor color) => color switch
    {
        ClothColor.Navy => ColorRamp.From(0x1E223A, 0x283050, 0x3A4A74),
        ClothColor.RoyalBlue => ColorRamp.From(0x1C3A86, 0x2C58BC, 0x5C8CE4),
        ClothColor.Teal => ColorRamp.From(0x14525A, 0x228088, 0x58B8B4),
        ClothColor.Forest => ColorRamp.From(0x1A4026, 0x2A6238, 0x529258),
        ClothColor.Crimson => ColorRamp.From(0x741618, 0xA82C28, 0xDC5C48),
        ClothColor.Burgundy => ColorRamp.From(0x481222, 0x702034, 0x9C4452),
        ClothColor.Plum => ColorRamp.From(0x40245A, 0x643C88, 0x966CB8),
        ClothColor.Rose => ColorRamp.From(0xA04060, 0xD87090, 0xF8A8BC),
        ClothColor.Mustard => ColorRamp.From(0x9A5E14, 0xD69624, 0xF8CC5C),
        ClothColor.Tan => ColorRamp.From(0x8C6840, 0xC09C68, 0xE4CA9C),
        ClothColor.Leather => ColorRamp.From(0x5A301A, 0x8E5630, 0xBC8450),
        ClothColor.Cream => ColorRamp.From(0xA89070, 0xE4D0A8, 0xFCF0D4),
        ClothColor.Charcoal => ColorRamp.From(0x34323A, 0x504E58, 0x7C7A84),
        ClothColor.Black => ColorRamp.From(0x1A181E, 0x2C2A32, 0x4C4A56),
        _ => throw new ArgumentOutOfRangeException(nameof(color), color, null)
    };

    public static ColorRamp Bottoms(BottomsColor color) => color switch
    {
        BottomsColor.Charcoal => ColorRamp.From(0x3B2F2A, 0x52413A, 0x6A564E),
        BottomsColor.Black => ColorRamp.From(0x1C1A20, 0x2E2C34, 0x4A4852),
        BottomsColor.Navy => ColorRamp.From(0x1E243C, 0x2C3656, 0x44527C),
        BottomsColor.Khaki => ColorRamp.From(0x86683E, 0xB89660, 0xDCC08C),
        BottomsColor.Olive => ColorRamp.From(0x3C4420, 0x5C6634, 0x868F54),
        BottomsColor.Cream => ColorRamp.From(0xA89274, 0xDCC8A4, 0xF8ECD0),
        BottomsColor.GreyPlaid => ColorRamp.From(0x4A4A54, 0x6E6E7A, 0x9494A0),
        BottomsColor.CrimsonPlaid => ColorRamp.From(0x641418, 0x962428, 0xC24840),
        _ => throw new ArgumentOutOfRangeException(nameof(color), color, null)
    };

    /// <summary>The line colour of a checked fabric, or null for plain ones.</summary>
    public static ColorRamp? Plaid(BottomsColor color) => color switch
    {
        BottomsColor.GreyPlaid => ColorRamp.From(0x2C2C36, 0x3E3E4A, 0x565664),
        BottomsColor.CrimsonPlaid => ColorRamp.From(0x200C12, 0x34141C, 0x542430),
        BottomsColor.Charcoal or BottomsColor.Black or BottomsColor.Navy or BottomsColor.Khaki or BottomsColor.Olive or BottomsColor.Cream => null,
        _ => throw new ArgumentOutOfRangeException(nameof(color), color, null)
    };

    public static ColorRamp Shoes(ShoeStyle shoes) => shoes switch
    {
        ShoeStyle.CreamTrainers => ColorRamp.From(0x8C755C, 0xD8BD94, 0xF8E4BA),
        ShoeStyle.WhiteTrainers => ColorRamp.From(0x8C92A0, 0xD8DCE4, 0xFFFFFF),
        ShoeStyle.RedHighTops => ColorRamp.From(0x7C1618, 0xC4302C, 0xF07058),
        ShoeStyle.BlueHighTops => ColorRamp.From(0x1C3A86, 0x3464C8, 0x74A4F0),
        ShoeStyle.BlackBoots => ColorRamp.From(0x1A181C, 0x32303A, 0x5C5A68),
        ShoeStyle.BrownLoafers => ColorRamp.From(0x4A2414, 0x7C4424, 0xAE7040),
        ShoeStyle.BlackLoafers => ColorRamp.From(0x18161C, 0x2C2A34, 0x74727E),
        ShoeStyle.MustardKicks => ColorRamp.From(0x9A5E14, 0xD69624, 0xF8CC5C),
        _ => throw new ArgumentOutOfRangeException(nameof(shoes), shoes, null)
    };

    /// <summary>Whether the shoe also covers the ankle.</summary>
    public static bool IsTall(ShoeStyle shoes) => shoes switch
    {
        ShoeStyle.RedHighTops or ShoeStyle.BlueHighTops or ShoeStyle.BlackBoots => true,
        ShoeStyle.CreamTrainers or ShoeStyle.WhiteTrainers or ShoeStyle.BrownLoafers or ShoeStyle.BlackLoafers or ShoeStyle.MustardKicks => false,
        _ => throw new ArgumentOutOfRangeException(nameof(shoes), shoes, null)
    };

    private static AppearanceOption Choice<T>(
        AppearanceTab tab,
        string label,
        string key,
        Func<PlayerAppearance, int> get,
        Func<PlayerAppearance, int, PlayerAppearance> with,
        Func<int, ColorRamp>? swatch = null,
        Func<int, ColorRamp?>? lines = null,
        (PlayerPose Pose, int Top) thumbnail = default) where T : struct, Enum
    {
        var values = Enum.GetNames<T>();
        return new AppearanceOption
        {
            Tab = tab,
            Label = label,
            Key = key,
            Values = values,
            Names = values.Select(DisplayName).ToArray(),
            Get = get,
            With = (look, index) => with(look, Math.Clamp(index, 0, values.Length - 1)),
            Swatch = swatch,
            Lines = lines,
            Thumbnail = thumbnail
        };
    }

    private static string DisplayName(string value) => value switch
    {
        nameof(Accessory.CheekBandAid) => "Cheek Band-Aid",
        nameof(UniformStyle.VestAndShirt) => "Vest & Shirt",
        _ => SplitWords(value)
    };

    private static string SplitWords(string value)
    {
        var text = new StringBuilder();
        foreach (var c in value)
        {
            if (char.IsUpper(c) && text.Length > 0) text.Append(' ');
            text.Append(c);
        }
        return text.ToString();
    }
}
