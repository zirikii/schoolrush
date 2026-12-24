using Microsoft.Xna.Framework.Graphics;

namespace SchoolRush;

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
        Pixel.SetData([Microsoft.Xna.Framework.Color.White]);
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
    }
}
