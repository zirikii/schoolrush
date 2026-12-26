using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// Exact pixel regions for the bespoke 32px Willow Creek Act 1 atlases
/// (synced with Content/act1-art-bounds.json and Content/act1-art-manifest.md).
/// </summary>
public static class Act1Atlas
{
    public const int Tile = 32;

    public static Rectangle TileRect(int col, int row) => new(col * Tile, row * Tile, Tile, Tile);
    public static Rectangle VfxRect(int col, int row) => new(col * Tile, row * Tile, Tile, Tile);

    // UI icons & HUD panels on act1-ui.png (256x128)
    public static readonly Rectangle UiSkillAcademics = new(0, 0, 16, 16);
    public static readonly Rectangle UiSkillCombat = new(16, 0, 16, 16);
    public static readonly Rectangle UiSkillStealth = new(32, 0, 16, 16);
    public static readonly Rectangle UiSkillInvestigation = new(48, 0, 16, 16);
    public static readonly Rectangle UiSkillCharm = new(64, 0, 16, 16);
    public static readonly Rectangle UiSuspicionCalm = new(80, 0, 16, 16);
    public static readonly Rectangle UiSuspicionAlert = new(96, 0, 16, 16);
    public static readonly Rectangle UiMayorsStarBadge = new(112, 0, 16, 16);
    public static readonly Rectangle UiPinRed = new(128, 0, 16, 16);
    public static readonly Rectangle UiPinGold = new(144, 0, 16, 16);
    public static readonly Rectangle UiRedStringKnot = new(160, 0, 16, 16);
    public static readonly Rectangle UiDormValid = new(176, 0, 16, 16);
    public static readonly Rectangle UiDormRotate = new(192, 0, 16, 16);
    public static readonly Rectangle UiDormLocked = new(208, 0, 16, 16);
    public static readonly Rectangle UiDormRemove = new(224, 0, 16, 16);
    public static readonly Rectangle UiRedChalkEmblem = new(240, 0, 16, 16);

    public static readonly Rectangle UiMayorsStarBadgeLg = new(0, 16, 32, 32);
    public static readonly Rectangle UiCork = new(96, 48, 48, 48);
    public static readonly Rectangle UiMagnifyingGlassLg = new(32, 16, 32, 32);
    public static readonly Rectangle UiPinRedLg = new(64, 16, 32, 32);
    public static readonly Rectangle UiPinGoldLg = new(96, 16, 32, 32);
    public static readonly Rectangle UiSuspicionCalmLg = new(128, 16, 32, 32);
    public static readonly Rectangle UiSuspicionAlertLg = new(160, 16, 32, 32);
    public static readonly Rectangle UiRedChalkEmblemLg = new(192, 16, 32, 32);
    public static readonly Rectangle UiRedStringKnotLg = new(224, 16, 32, 32);

    public static Rectangle SkillIcon(SkillId skill) => skill switch
    {
        SkillId.Academics => UiSkillAcademics,
        SkillId.Combat => UiSkillCombat,
        SkillId.Stealth => UiSkillStealth,
        SkillId.Investigation => UiSkillInvestigation,
        SkillId.Charm => UiSkillCharm,
        _ => throw new ArgumentOutOfRangeException(nameof(skill), skill, null)
    };
}

public sealed class ContentBank : IDisposable
{
    public Texture2D Tiles { get; }
    public Texture2D Furniture { get; }
    public Texture2D Characters { get; }
    public Texture2D Ui { get; }
    public Texture2D UiKit { get; }
    public Texture2D MenuIcons { get; }
    public MenuIconSheet MenuIconSheet { get; }
    public Texture2D Title { get; }
    public Texture2D Font { get; }
    public Texture2D BodyAtlas { get; }
    public BodyFont Body { get; }
    public Texture2D Pixel { get; }

    // Bespoke 32px Willow Creek Act 1 expansion sheets.
    public Texture2D? Act1Tiles { get; }
    public Texture2D? Act1Props { get; }
    public Texture2D? Act1Facings { get; }
    public Texture2D Fixtures { get; }
    public Texture2D Garden { get; }
    public Texture2D Crops { get; }
    public Texture2D Animals { get; }
    public Texture2D Cozy { get; }
    public Texture2D Music { get; }
    public Texture2D? Act1Characters { get; }
    public PlayerLayers PlayerLayers { get; }
    public Texture2D? Act1Vfx { get; }
    public Texture2D? Act1Ui { get; }
    public Texture2D? Act1Title { get; }
    /// <summary>People who only appear in story scenes, in the cast layout, with the set pieces in the last row.</summary>
    public Texture2D Act1Story { get; }
    /// <summary>Viper's crew in the cast layout: everyone's walk rows, then everyone's fighting rows.</summary>
    public Texture2D Act1Crew { get; }
    /// <summary>Clara Osei and Julian Brooks in the cast layout.</summary>
    public Texture2D Act1Romance { get; }
    public Texture2D Keepsakes { get; }

    public ContentBank(GraphicsDevice device)
    {
        Tiles = Load(device, "tiles.png");
        Furniture = Load(device, "furniture.png");
        Characters = Load(device, "characters.png");
        Ui = Load(device, "ui.png");
        UiKit = Load(device, "ui-kit.png");
        MenuIcons = Load(device, "menu-icons.png");
        MenuIconSheet = new MenuIconSheet(File.ReadAllText(Path.Combine(ContentRoot, "menu-icons.json")));
        Title = Load(device, "title.png");
        Font = Load(device, "font.png");
        BodyAtlas = Load(device, "body-font.png");
        Body = new BodyFont(BodyAtlas, File.ReadAllText(Path.Combine(ContentRoot, "body-font.json")));
        Pixel = new Texture2D(device, 1, 1);
        Pixel.SetData([Color.White]);

        Act1Tiles = TryLoad(device, "act1-tiles.png");
        Act1Props = TryLoad(device, "act1-props.png");
        Act1Facings = TryLoad(device, "act1-prop-facings.png");
        Fixtures = Load(device, "act1-fixtures.png");
        Garden = Load(device, "act1-garden.png");
        Crops = Load(device, "act1-crops.png");
        Animals = Load(device, "act1-animals.png");
        Music = Load(device, "act1-music.png");
        Cozy = Load(device, "act1-cozy-props.png");
        Act1Characters = TryLoad(device, "act1-characters.png");
        PlayerLayers = new PlayerLayers(LoadPixels(device, PlayerLayers.BodyFile), LoadPixels(device, PlayerLayers.HeadsFile));
        Act1Vfx = TryLoad(device, "act1-vfx.png");
        Act1Ui = TryLoad(device, "act1-ui.png");
        Act1Title = TryLoad(device, "title-act1.png");
        Act1Story = Load(device, "act1-story.png");
        Act1Crew = Load(device, "act1-crew.png");
        Act1Romance = Load(device, "act1-romance-cast.png");
        Keepsakes = Load(device, "act1-keepsakes.png");
    }

    public static string ContentRoot
    {
        get
        {
            var baseDir = AppContext.BaseDirectory;
            var candidate = Path.Combine(baseDir, "Content");
            if (Directory.Exists(candidate)) return candidate;
            // In a macOS app the program is in Contents/MacOS and its files are in Contents/Resources.
            var bundled = Path.Combine(baseDir, "..", "Resources", "Content");
            if (Directory.Exists(bundled)) return Path.GetFullPath(bundled);
            var walk = new DirectoryInfo(baseDir);
            while (walk != null)
            {
                var nested = Path.Combine(walk.FullName, "Content");
                if (Directory.Exists(nested) && File.Exists(Path.Combine(nested, "tiles.png"))) return nested;
                var src = Path.Combine(walk.FullName, "src", "SchoolRush", "Content");
                if (Directory.Exists(src)) return src;
                walk = walk.Parent;
            }
            return candidate;
        }
    }

    private static Texture2D Load(GraphicsDevice device, string name)
    {
        var path = Path.Combine(ContentRoot, name);
        using var stream = File.OpenRead(path);
        return Texture2D.FromStream(device, stream);
    }

    private static uint[] LoadPixels(GraphicsDevice device, string name)
    {
        using var texture = Load(device, name);
        var pixels = new uint[texture.Width * texture.Height];
        texture.GetData(pixels);
        return pixels;
    }

    private static Texture2D? TryLoad(GraphicsDevice device, string name)
    {
        var path = Path.Combine(ContentRoot, name);
        if (!File.Exists(path)) return null;
        using var stream = File.OpenRead(path);
        return Texture2D.FromStream(device, stream);
    }

    public void Dispose()
    {
        Tiles.Dispose();
        Furniture.Dispose();
        Characters.Dispose();
        Ui.Dispose();
        UiKit.Dispose();
        MenuIcons.Dispose();
        Title.Dispose();
        Font.Dispose();
        BodyAtlas.Dispose();
        Pixel.Dispose();
        Act1Tiles?.Dispose();
        Act1Props?.Dispose();
        Act1Facings?.Dispose();
        Fixtures.Dispose();
        Garden.Dispose();
        Crops.Dispose();
        Animals.Dispose();
        Music.Dispose();
        Cozy.Dispose();
        Act1Characters?.Dispose();
        Act1Vfx?.Dispose();
        Act1Ui?.Dispose();
        Act1Title?.Dispose();
        Act1Story.Dispose();
        Act1Crew.Dispose();
        Act1Romance.Dispose();
        Keepsakes.Dispose();
    }
}
