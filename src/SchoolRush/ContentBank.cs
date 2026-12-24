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

    // 19 bespoke 32px props on act1-props.png (512x384)
    public static readonly Rectangle PropDormBed = new(0, 0, 64, 64);
    public static readonly Rectangle PropStudyDesk = new(64, 0, 64, 48);
    public static readonly Rectangle PropPunchingBag = new(128, 0, 32, 64);
    public static readonly Rectangle PropClueCorkboard = new(160, 0, 64, 48);
    public static readonly Rectangle PropSecretStash = new(224, 0, 48, 32);
    public static readonly Rectangle PropJanitorDoor = new(272, 0, 48, 64);
    public static readonly Rectangle PropMopBucket = new(320, 0, 32, 32);
    public static readonly Rectangle PropClubSignboard = new(352, 0, 64, 48);
    public static readonly Rectangle PropVendingMachine = new(416, 0, 48, 64);

    public static readonly Rectangle PropWillowTree = new(0, 64, 96, 112);
    public static readonly Rectangle PropFairgroundArch = new(96, 64, 128, 80);
    public static readonly Rectangle PropBleachersStash = new(224, 64, 96, 64);
    public static readonly Rectangle PropWaterTower = new(320, 64, 96, 96);
    public static readonly Rectangle PropAirVent = new(416, 64, 48, 48);

    public static readonly Rectangle PropBadgeLockbox = new(0, 176, 48, 48);
    public static readonly Rectangle PropBoilerFurnace = new(48, 176, 64, 80);
    public static readonly Rectangle PropWoodenCrates = new(112, 176, 64, 48);
    public static readonly Rectangle PropRedChalkBanner = new(176, 176, 64, 48);
    public static readonly Rectangle PropFairBoothTent = new(240, 176, 96, 80);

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
    public Texture2D Props { get; }
    public Texture2D Furniture { get; }
    public Texture2D Characters { get; }
    public Texture2D Ui { get; }
    public Texture2D UiKit { get; }
    public Texture2D Title { get; }
    public Texture2D Font { get; }
    public Texture2D BodyAtlas { get; }
    public BodyFont Body { get; }
    public Texture2D Pixel { get; }

    // Bespoke 32px Willow Creek Act 1 expansion sheets.
    public Texture2D? Act1Tiles { get; }
    public Texture2D? Act1Props { get; }
    public Texture2D? Act1Characters { get; }
    public Texture2D? Act1Vfx { get; }
    public Texture2D? Act1Ui { get; }
    public Texture2D? Act1Title { get; }

    public ContentBank(GraphicsDevice device)
    {
        Tiles = Load(device, "tiles.png");
        Props = Load(device, "props.png");
        Furniture = Load(device, "furniture.png");
        Characters = Load(device, "characters.png");
        Ui = Load(device, "ui.png");
        UiKit = Load(device, "ui-kit.png");
        Title = Load(device, "title.png");
        Font = Load(device, "font.png");
        BodyAtlas = Load(device, "body-font.png");
        Body = new BodyFont(BodyAtlas, File.ReadAllText(Path.Combine(ContentRoot, "body-font.json")));
        Pixel = new Texture2D(device, 1, 1);
        Pixel.SetData([Color.White]);

        Act1Tiles = TryLoad(device, "act1-tiles.png");
        Act1Props = TryLoad(device, "act1-props.png");
        Act1Characters = TryLoad(device, "act1-characters.png");
        Act1Vfx = TryLoad(device, "act1-vfx.png");
        Act1Ui = TryLoad(device, "act1-ui.png");
        Act1Title = TryLoad(device, "title-act1.png");
    }

    public static string ContentRoot
    {
        get
        {
            var baseDir = AppContext.BaseDirectory;
            var candidate = Path.Combine(baseDir, "Content");
            if (Directory.Exists(candidate)) return candidate;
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
        Props.Dispose();
        Furniture.Dispose();
        Characters.Dispose();
        Ui.Dispose();
        UiKit.Dispose();
        Title.Dispose();
        Font.Dispose();
        BodyAtlas.Dispose();
        Pixel.Dispose();
        Act1Tiles?.Dispose();
        Act1Props?.Dispose();
        Act1Characters?.Dispose();
        Act1Vfx?.Dispose();
        Act1Ui?.Dispose();
        Act1Title?.Dispose();
    }
}
