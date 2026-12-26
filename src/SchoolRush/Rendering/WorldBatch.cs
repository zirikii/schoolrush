using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>What a picture in the world is for, which decides when and how it is drawn.</summary>
public enum WorldLayer
{
    /// <summary>Things light falls on, drawn back to front.</summary>
    Solid,
    /// <summary>Soft dark patches where something meets the ground. They only take light away.</summary>
    Shade,
    /// <summary>Glows, dust and beams, added to the lit picture before it is developed.</summary>
    Air,
    /// <summary>Names, marks and gauges. They go on last, so no light or blur touches them.</summary>
    Overlay
}

/// <summary>
/// How the next pictures stand in the world. The camera looks down at an angle that shows a wall and the floor before it at
/// the same scale, so the row of a pixel is where it is on the ground less how high it is above it.
/// </summary>
public struct Surface
{
    public WorldLayer Layer;
    /// <summary>Whether it stands up from <see cref="Foot"/>. If not, it lies flat at <see cref="Lift"/>.</summary>
    public bool Upright;
    /// <summary>The screen row where it meets the ground.</summary>
    public float Foot;
    /// <summary>How high above the ground something flat lies.</summary>
    public float Lift;
    /// <summary>How much of an upright picture, from its bottom up, is its front. The rest is its top. 0 when all of it is front.</summary>
    public float Front;
    public bool Casts;
    /// <summary>Used in place of the baked material when it is set.</summary>
    public SurfaceMaterial? Material;
    /// <summary>Added to what the material gives off by itself.</summary>
    public float Glow;

    public static Surface Floor(SurfaceMaterial? material = null, float glow = 0f) => new() { Material = material, Glow = glow };
    public static Surface Standing(float foot, float front = 0f, float glow = 0f) => new() { Upright = true, Foot = foot, Front = front, Casts = true, Glow = glow };
    public static Surface Raised(float lift) => new() { Lift = lift, Casts = true };
    public static readonly Surface InAir = new() { Layer = WorldLayer.Air };
    public static readonly Surface OnTop = new() { Layer = WorldLayer.Overlay };
    public static readonly Surface Underfoot = new() { Layer = WorldLayer.Shade };
}

/// <summary>One corner of a picture, with everything any pass needs to know about it.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct WorldVertex : IVertexType
{
    /// <summary>Screen position, the row it stands on, and its lift.</summary>
    public Vector4 Place;
    public Vector2 Uv;
    public Color Tint;
    /// <summary>Which way right and down in the art point on screen.</summary>
    public Vector4 Axes;
    /// <summary>Pixels moved since the last frame, kind (1 upright, plus 2 when it casts no shadow), and glow.</summary>
    public Vector4 Motion;
    /// <summary>Roughness, shine, translucency, and 1 where they replace the baked ones.</summary>
    public Color Finish;

    public static readonly VertexDeclaration Declaration = new(
        new VertexElement(0, VertexElementFormat.Vector4, VertexElementUsage.Position, 0),
        new VertexElement(16, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
        new VertexElement(24, VertexElementFormat.Color, VertexElementUsage.Color, 0),
        new VertexElement(28, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1),
        new VertexElement(44, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 2),
        new VertexElement(60, VertexElementFormat.Color, VertexElementUsage.Color, 1));

    readonly VertexDeclaration IVertexType.VertexDeclaration => Declaration;
}

/// <summary>Quads that are drawn together, split where the texture changes. Its arrays are kept from frame to frame.</summary>
public sealed class QuadStream
{
    public readonly record struct Run(Texture2D Texture, int First, int Count);

    public WorldVertex[] Vertices = new WorldVertex[4096];
    public readonly List<Run> Runs = [];
    public int Quads { get; private set; }

    public void Clear()
    {
        Runs.Clear();
        Quads = 0;
    }

    public Span<WorldVertex> Add(Texture2D texture)
    {
        if ((Quads + 1) * 4 > Vertices.Length) Array.Resize(ref Vertices, Vertices.Length * 2);
        if (Runs.Count > 0 && ReferenceEquals(Runs[^1].Texture, texture)) Runs[^1] = Runs[^1] with { Count = Runs[^1].Count + 1 };
        else Runs.Add(new Run(texture, Quads, 1));
        return Vertices.AsSpan(Quads++ * 4, 4);
    }
}

/// <summary>A lamp, a lit window or anything else that lights up what is near it. Positions are in screen pixels.</summary>
public readonly record struct PointLight(float X, float Ground, float Height, float Radius, Vector3 Color);

/// <summary>A window that lets the sun in, by its place on the wall.</summary>
public readonly record struct WindowLight(Rectangle Pane, float Foot);

/// <summary>
/// Takes the same calls as a SpriteBatch. While a frame is being recorded it keeps what it is given, with how it stands in
/// the world, for <see cref="WorldPipeline"/> to light. At any other time, and always with simple graphics, it passes
/// everything straight on.
/// </summary>
public sealed class WorldBatch(SpriteBatch batch)
{
    private readonly Dictionary<int, (float X, float Y)> _places = [], _placesNow = [];
    private Vector2 _still, _motion;
    private Vector2 _lastOrigin;

    public readonly QuadStream Solid = new(), Shade = new(), Air = new(), Overlay = new();
    public readonly List<PointLight> Lights = [];
    public readonly List<WindowLight> Windows = [];

    public SpriteBatch Sprites => batch;
    public GraphicsDevice GraphicsDevice => batch.GraphicsDevice;
    public bool Recording { get; private set; }
    public Surface Surface;
    /// <summary>The fastest thing in the picture, in pixels a frame.</summary>
    public float FastestMotion { get; private set; }
    /// <summary>Extra darkness when the lights in a hall go down, from 0 to 1.</summary>
    public float HouseDown { get; set; }
    /// <summary>Whether anything in this frame is shiny enough to look for its reflection.</summary>
    public bool HasReflections { get; set; }

    /// <param name="origin">Where the top left of the map is on screen, to know how far the view has moved.</param>
    /// <param name="cut">Whether this frame has nothing to do with the last, as after going through a door.</param>
    public void Begin(Vector2 origin, bool cut)
    {
        Recording = true;
        Solid.Clear();
        Shade.Clear();
        Air.Clear();
        Overlay.Clear();
        Lights.Clear();
        Windows.Clear();
        _still = cut ? Vector2.Zero : origin - _lastOrigin;
        _lastOrigin = origin;
        _motion = _still;
        FastestMotion = _still.Length();
        HouseDown = 0f;
        HasReflections = false;
        _places.Clear();
        if (!cut) foreach (var (key, place) in _placesNow) _places[key] = place;
        _placesNow.Clear();
        Surface = Surface.Floor();
    }

    public void End() => Recording = false;

    /// <summary>From here on everything belongs to one moving thing, until <see cref="Rest"/>. Its position tells how fast it goes.</summary>
    public void Follow(int key, float x, float y)
    {
        if (!Recording) return;
        _motion = _places.TryGetValue(key, out var before) ? new Vector2(x - before.X, y - before.Y) : _still;
        // Somebody who is suddenly elsewhere was moved there and didn't run.
        if (_motion.LengthSquared() > 60f * 60f) _motion = _still;
        FastestMotion = MathF.Max(FastestMotion, _motion.Length());
        _placesNow[key] = (x, y);
    }

    public void Rest() => _motion = _still;

    public void AddLight(float x, float ground, float height, float radius, Vector3 color)
    {
        if (Recording && color.X + color.Y + color.Z > 0.004f) Lights.Add(new PointLight(x, ground, height, radius, color));
    }

    public void Draw(Texture2D texture, Rectangle dest, Color color) => Draw(texture, dest, null, color);

    public void Draw(Texture2D texture, Rectangle dest, Rectangle? source, Color color)
    {
        if (!Recording) batch.Draw(texture, dest, source, color);
        else Record(texture, new Vector2(dest.X, dest.Y), new Vector2(dest.Width, dest.Height), source, color, 0f, Vector2.Zero, SpriteEffects.None);
    }

    public void Draw(Texture2D texture, Vector2 at, Rectangle? source, Color color)
    {
        if (!Recording) batch.Draw(texture, at, source, color);
        else Record(texture, at, SizeOf(texture, source), source, color, 0f, Vector2.Zero, SpriteEffects.None);
    }

    public void Draw(Texture2D texture, Rectangle dest, Rectangle? source, Color color, float turn, Vector2 origin, SpriteEffects effects, float depth)
    {
        if (!Recording) batch.Draw(texture, dest, source, color, turn, origin, effects, depth);
        else Record(texture, new Vector2(dest.X, dest.Y), new Vector2(dest.Width, dest.Height), source, color, turn, origin, effects);
    }

    public void Draw(Texture2D texture, Vector2 at, Rectangle? source, Color color, float turn, Vector2 origin, float scale, SpriteEffects effects, float depth)
    {
        if (!Recording) batch.Draw(texture, at, source, color, turn, origin, scale, effects, depth);
        else Record(texture, at, SizeOf(texture, source) * scale, source, color, turn, origin, effects);
    }

    public void Draw(Texture2D texture, Vector2 at, Rectangle? source, Color color, float turn, Vector2 origin, Vector2 scale, SpriteEffects effects, float depth)
    {
        if (!Recording) batch.Draw(texture, at, source, color, turn, origin, scale, effects, depth);
        else Record(texture, at, SizeOf(texture, source) * scale, source, color, turn, origin, effects);
    }

    private static Vector2 SizeOf(Texture2D texture, Rectangle? source) =>
        source is { } s ? new Vector2(s.Width, s.Height) : new Vector2(texture.Width, texture.Height);

    private void Record(Texture2D texture, Vector2 at, Vector2 size, Rectangle? source, Color color, float turn, Vector2 origin, SpriteEffects effects)
    {
        var s = source ?? new Rectangle(0, 0, texture.Width, texture.Height);
        var top = Surface is { Layer: WorldLayer.Solid, Upright: true, Front: > 0f } && turn == 0f ? size.Y - (Surface.Front - (Surface.Foot - (at.Y + size.Y))) : 0f;
        if (top <= 1f || top >= size.Y)
        {
            Quad(texture, at, size, new Vector4(s.X, s.Y, s.Right, s.Bottom), color, turn, origin, effects, Surface);
            return;
        }
        // The front stands up and the top lies flat as high as the front goes, so its shadow is as long as it is tall.
        top = MathF.Floor(top);
        var share = top / size.Y * s.Height;
        var flipped = (effects & SpriteEffects.FlipVertically) != 0;
        var (upper, lower) = flipped
            ? (new Vector4(s.X, s.Bottom - share, s.Right, s.Bottom), new Vector4(s.X, s.Y, s.Right, s.Bottom - share))
            : (new Vector4(s.X, s.Y, s.Right, s.Y + share), new Vector4(s.X, s.Y + share, s.Right, s.Bottom));
        Quad(texture, at, new Vector2(size.X, top), upper, color, 0f, origin, effects, Surface with { Upright = false, Lift = Surface.Foot - at.Y - top });
        Quad(texture, new Vector2(at.X, at.Y + top), new Vector2(size.X, size.Y - top), lower, color, 0f, origin, effects, Surface);
    }

    private void Quad(Texture2D texture, Vector2 at, Vector2 size, Vector4 source, Color color, float turn, Vector2 origin, SpriteEffects effects, in Surface surface)
    {
        var stream = surface.Layer switch
        {
            WorldLayer.Solid => Solid,
            WorldLayer.Shade => Shade,
            WorldLayer.Air => Air,
            WorldLayer.Overlay => Overlay,
            _ => throw new ArgumentOutOfRangeException(nameof(surface), surface.Layer, null)
        };
        var corners = stream.Add(texture);
        var (cos, sin) = turn == 0f ? (1f, 0f) : (MathF.Cos(turn), MathF.Sin(turn));
        var pivot = origin * new Vector2(size.X / (source.Z - source.X), size.Y / (source.W - source.Y));
        var (flipX, flipY) = ((effects & SpriteEffects.FlipHorizontally) != 0, (effects & SpriteEffects.FlipVertically) != 0);
        var axes = new Vector4(flipX ? -cos : cos, flipX ? -sin : sin, flipY ? sin : -sin, flipY ? -cos : cos);
        var uv = source / new Vector4(texture.Width, texture.Height, texture.Width, texture.Height);
        if (flipX) (uv.X, uv.Z) = (uv.Z, uv.X);
        if (flipY) (uv.Y, uv.W) = (uv.W, uv.Y);
        var motion = new Vector4(_motion.X, _motion.Y, (surface.Upright ? 1f : 0f) + (surface.Casts ? 0f : 2f), surface.Glow);
        var finish = surface.Material is { } m ? new Color(m.Roughness, m.Metal ? 1f : m.Shine * 0.5f, m.Translucency, 1f) : Color.Transparent;
        for (var i = 0; i < 4; i++)
        {
            var (right, bottom) = (i is 1 or 3, i >= 2);
            var x = (right ? size.X : 0f) - pivot.X;
            var y = (bottom ? size.Y : 0f) - pivot.Y;
            ref var corner = ref corners[i];
            corner.Place = new Vector4(at.X + x * cos - y * sin, at.Y + x * sin + y * cos, surface.Foot, surface.Lift);
            corner.Uv = new Vector2(right ? uv.Z : uv.X, bottom ? uv.W : uv.Y);
            corner.Tint = color;
            corner.Axes = axes;
            corner.Motion = motion;
            corner.Finish = finish;
        }
    }
}
