using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// Lights what a <see cref="WorldBatch"/> has recorded. The art goes into a set of pictures that say what is where, light is
/// worked out from those at the size of the art, and the result is graded and written into the same 800x480 picture the
/// simple renderer fills. So every art pixel keeps its place and its edge, and the HUD never goes through any of it.
/// </summary>
public sealed class WorldPipeline : IDisposable
{
    private const int W = Constants.LogicalWidth, H = Constants.LogicalHeight;
    /// <summary>How far the shadow map goes past the screen, so what stands just outside still throws its shadow in.</summary>
    private const int MapMarginX = 192, MapMarginY = 128;
    private const int BloomLevels = 5;
    /// <summary>Quads one 16-bit index buffer can reach.</summary>
    private const int BlockQuads = 16384;
    /// <summary>Milliseconds the lighting may take. A frame has 16.7, and the rest of the game needs some of them.</summary>
    private const double FastEnough = 13, Hopeless = 150;
    private const int SpeedTries = 8;
    /// <summary>Higher than anything, which is how a room that no window lights starts out.</summary>
    private static readonly Vector4 Roofed = new(999f, 0f, 0f, 1f);

    private static readonly BlendState Highest = new()
    {
        ColorBlendFunction = BlendFunction.Max, AlphaBlendFunction = BlendFunction.Max,
        ColorSourceBlend = Blend.One, ColorDestinationBlend = Blend.One, AlphaSourceBlend = Blend.One, AlphaDestinationBlend = Blend.One
    };
    private static readonly BlendState AddLight = new()
    {
        ColorSourceBlend = Blend.One, ColorDestinationBlend = Blend.One, AlphaSourceBlend = Blend.Zero, AlphaDestinationBlend = Blend.One
    };

    private readonly GraphicsDevice _device;
    private readonly MaterialBank _materials;
    private readonly List<IDisposable> _owned = [];
    private readonly ShaderPass _surface, _shadow, _window, _mirror, _shade, _light, _lamp, _shaft, _settle, _develop, _air, _blur, _bright, _shrink, _grow, _print, _overlay;
    private readonly RenderTarget2D _art, _slope, _shape, _made, _map, _shades, _mirrored, _mirroredShape, _lit, _gloss, _shafts, _picture, _smeared;
    private readonly RenderTarget2D[] _bloom = new RenderTarget2D[BloomLevels];
    private readonly RenderTarget2D[] _litBefore = new RenderTarget2D[2], _glossBefore = new RenderTarget2D[2];
    private readonly RenderTargetBinding[] _surfaces, _mirrors, _lights;
    private readonly RenderTargetBinding[][] _histories = new RenderTargetBinding[2][];
    private readonly Texture2D _probes;
    private readonly Vector4[][] _irradiance;
    private readonly IndexBuffer _indices;
    private readonly VertexBuffer _screen;
    private readonly Vector4[] _values = new Vector4[WorldShaders.Values.Length];
    private readonly Texture2D?[] _none = [];
    private DynamicVertexBuffer _vertices;
    private WorldVertex[] _upload = new WorldVertex[8192];
    private int _frame;

    /// <summary>What the last frame took, for the self-check.</summary>
    public int DrawCalls { get; private set; }
    public int Quads { get; private set; }

    /// <summary>
    /// Sets everything up, or explains why this computer can't. A driver without OpenGL 3.2 gets the simple renderer.
    /// </summary>
    /// <param name="mustBeFast">Whether to turn it down when it would keep the game from reaching 60 frames a second.</param>
    public static WorldPipeline? TryCreate(GraphicsDevice device, MaterialBank materials, bool mustBeFast, out string? problem)
    {
        problem = null;
        if (!device.IsCoreProfile)
        {
            problem = "this driver has no OpenGL 3.2 core profile";
            return null;
        }
        WorldPipeline? pipeline = null;
        try
        {
            pipeline = new WorldPipeline(device, materials);
            var took = pipeline.TryEveryPass(mustBeFast ? SpeedTries : 1);
            if (!mustBeFast || took <= FastEnough) return pipeline;
            problem = $"the lighting takes {took:0} ms a frame here, which is too slow to play with; --graphics full turns it on anyway";
            pipeline.Dispose();
            return null;
        }
        catch (Exception reason) when (reason is not OutOfMemoryException)
        {
            problem = reason.Message;
            pipeline?.Dispose();
            device.SetRenderTarget(null);
            return null;
        }
    }

    private WorldPipeline(GraphicsDevice device, MaterialBank materials)
    {
        (_device, _materials) = (device, materials);

        _surface = Shader("surface", WorldShaders.WorldVertex, WorldShaders.SurfacePixel, WorldShaders.SurfaceTextures);
        _shadow = Shader("shadow", WorldShaders.ShadowVertex, WorldShaders.ShadowPixel, WorldShaders.SurfaceTextures);
        _window = Shader("window", WorldShaders.ShadowVertex, WorldShaders.WindowPixel, []);
        _mirror = Shader("mirror", WorldShaders.MirrorVertex, WorldShaders.MirrorPixel, WorldShaders.SurfaceTextures);
        _shade = Shader("shade", WorldShaders.WorldVertex, WorldShaders.ShadePixel, WorldShaders.SurfaceTextures);
        _light = Shader("light", WorldShaders.ScreenVertex, WorldShaders.LightPixel, WorldShaders.LightTextures);
        _lamp = Shader("lamp", WorldShaders.WorldVertex, WorldShaders.LampPixel, WorldShaders.LampTextures);
        _shaft = Shader("shaft", WorldShaders.ScreenVertex, WorldShaders.ShaftPixel, WorldShaders.ShaftTextures);
        _settle = Shader("settle", WorldShaders.ScreenVertex, WorldShaders.SettlePixel, WorldShaders.SettleTextures);
        _develop = Shader("develop", WorldShaders.ScreenVertex, WorldShaders.DevelopPixel, WorldShaders.DevelopTextures);
        _air = Shader("air", WorldShaders.WorldVertex, WorldShaders.AirPixel, WorldShaders.AirTextures);
        _blur = Shader("blur", WorldShaders.ScreenVertex, WorldShaders.BlurPixel, WorldShaders.BlurTextures);
        _bright = Shader("bright", WorldShaders.ScreenVertex, WorldShaders.BrightPixel, WorldShaders.OneTexture);
        _shrink = Shader("shrink", WorldShaders.ScreenVertex, WorldShaders.ShrinkPixel, WorldShaders.OneTexture);
        _grow = Shader("grow", WorldShaders.ScreenVertex, WorldShaders.GrowPixel, WorldShaders.OneTexture);
        _print = Shader("print", WorldShaders.ScreenVertex, WorldShaders.PrintPixel, WorldShaders.PrintTextures);
        _overlay = Shader("overlay", WorldShaders.WorldVertex, WorldShaders.OverlayPixel, WorldShaders.SurfaceTextures);

        _art = Target(W, H, SurfaceFormat.Color);
        _slope = Target(W, H, SurfaceFormat.Color);
        _shape = Target(W, H, SurfaceFormat.HalfVector4);
        _made = Target(W, H, SurfaceFormat.Color);
        _map = Target(W + MapMarginX * 2, H + MapMarginY * 2, SurfaceFormat.HalfSingle);
        _shades = Target(W, H, SurfaceFormat.Color);
        _mirrored = Target(W, H, SurfaceFormat.Color);
        _mirroredShape = Target(W, H, SurfaceFormat.Color);
        _lit = Target(W, H, SurfaceFormat.HalfVector4);
        _gloss = Target(W, H, SurfaceFormat.HalfVector4);
        _shafts = Target(W / 2, H / 2, SurfaceFormat.HalfSingle);
        _picture = Target(W, H, SurfaceFormat.HalfVector4);
        _smeared = Target(W, H, SurfaceFormat.HalfVector4);
        for (var i = 0; i < BloomLevels; i++) _bloom[i] = Target(W >> (i + 1), H >> (i + 1), SurfaceFormat.HalfVector4);
        for (var i = 0; i < 2; i++)
        {
            _litBefore[i] = Target(W, H, SurfaceFormat.HalfVector4);
            _glossBefore[i] = Target(W, H, SurfaceFormat.HalfVector4);
            _histories[i] = [new(_litBefore[i]), new(_glossBefore[i])];
        }
        _surfaces = [new(_art), new(_slope), new(_shape), new(_made)];
        _mirrors = [new(_mirrored), new(_mirroredShape)];
        _lights = [new(_lit), new(_gloss)];

        (_probes, _irradiance) = PaintProbes(device);
        _owned.Add(_probes);

        var indices = new ushort[BlockQuads * 6];
        for (var i = 0; i < BlockQuads; i++)
        {
            var (at, corner) = (i * 6, i * 4);
            (indices[at], indices[at + 1], indices[at + 2]) = ((ushort)corner, (ushort)(corner + 1), (ushort)(corner + 2));
            (indices[at + 3], indices[at + 4], indices[at + 5]) = ((ushort)(corner + 1), (ushort)(corner + 3), (ushort)(corner + 2));
        }
        _indices = new IndexBuffer(device, IndexElementSize.SixteenBits, indices.Length, BufferUsage.WriteOnly);
        _indices.SetData(indices);
        _owned.Add(_indices);

        var screen = new WorldVertex[4];
        for (var i = 0; i < 4; i++)
        {
            var (x, y) = (i & 1, i >> 1);
            screen[i] = new WorldVertex { Place = new Vector4(x * 2 - 1, 1 - y * 2, 0f, 0f), Uv = new Vector2(x, y) };
        }
        _screen = new VertexBuffer(device, WorldVertex.Declaration, 4, BufferUsage.WriteOnly);
        _screen.SetData(screen);
        _owned.Add(_screen);
        _vertices = new DynamicVertexBuffer(device, WorldVertex.Declaration, _upload.Length, BufferUsage.WriteOnly);
    }

    private ShaderPass Shader(string name, string vertex, string pixel, string[] textures)
    {
        var pass = new ShaderPass(_device, name, vertex, pixel, textures);
        _owned.Add(pass);
        return pass;
    }

    private RenderTarget2D Target(int width, int height, SurfaceFormat format)
    {
        var target = new RenderTarget2D(_device, width, height, false, format, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        _owned.Add(target);
        if (target.Format != format) throw new NotSupportedException($"this driver can't draw to {format} pictures");
        return target;
    }

    /// <summary>Puts all the surroundings side by side in one picture, and works out what each gives to a matt surface.</summary>
    private static (Texture2D Atlas, Vector4[][] Irradiance) PaintProbes(GraphicsDevice device)
    {
        const int stripW = LightProbe.StripWidth, stripH = LightProbe.Height * LightProbe.RoughnessSteps;
        var atlasW = stripW * LightProbe.Count;
        var pixels = new Microsoft.Xna.Framework.Graphics.PackedVector.HalfVector4[atlasW * stripH];
        var irradiance = new Vector4[LightProbe.Count][];
        for (var i = 0; i < LightProbe.Count; i++)
        {
            var panorama = LightProbe.Panorama((ProbeKind)i);
            irradiance[i] = [.. LightProbe.IrradianceOf(panorama).Select(c => new Vector4(c.X, c.Y, c.Z, 0f))];
            var strip = LightProbe.Prefilter(panorama);
            for (var y = 0; y < stripH; y++)
                for (var x = 0; x < stripW; x++)
                {
                    var c = strip[y * stripW + x];
                    pixels[y * atlasW + i * stripW + x] = new(c.X, c.Y, c.Z, 1f);
                }
        }
        var atlas = new Texture2D(device, atlasW, stripH, false, SurfaceFormat.HalfVector4);
        atlas.SetData(pixels);
        return (atlas, irradiance);
    }

    /// <summary>
    /// Draws one frame with something in every stream, which links every program. Then draws up to <paramref name="tries"/>
    /// more and returns the milliseconds of the fastest, because the first few are slow anywhere.
    /// </summary>
    /// <param name="tries">At least one, because the light is kept in two sets of targets that take turns, and MonoGame
    /// allocates when it first binds a set.</param>
    private double TryEveryPass(int tries)
    {
        using var sprites = new SpriteBatch(_device);
        using var dot = new Texture2D(_device, 1, 1);
        using var target = new RenderTarget2D(_device, W, H);
        dot.SetData([Color.White]);
        var batch = new WorldBatch(sprites);
        batch.Begin(Vector2.Zero, cut: true);
        batch.Draw(dot, new Rectangle(0, 0, W, H), Color.Gray);
        batch.Follow(1, 100f, 100f);
        batch.Surface = Surface.Standing(200f);
        batch.Draw(dot, new Rectangle(100, 100, 40, 100), Color.White);
        batch.Surface = Surface.Underfoot;
        batch.Draw(dot, new Rectangle(90, 190, 60, 20), Color.White * 0.5f);
        batch.Surface = Surface.InAir;
        batch.Draw(dot, new Rectangle(300, 100, 4, 4), Color.White);
        batch.Surface = Surface.OnTop;
        batch.Draw(dot, new Rectangle(300, 120, 4, 4), Color.White);
        batch.Windows.Add(new WindowLight(new Rectangle(300, 20, 60, 40), 64f));
        batch.AddLight(200f, 200f, 20f, 60f, Vector3.One);
        batch.HasReflections = true;
        batch.End();
        var scene = SceneLighting.At(ZoneId.DormRoom, true, 15 * 60f);
        Render(batch, scene, Vector2.Zero, new Vector2(W, H), 0f, cut: true, target, smear: true);

        var pixel = new Color[1];
        target.GetData(0, new Rectangle(W / 2, H / 2, 1, 1), pixel, 0, 1);
        if (pixel[0].R + pixel[0].G + pixel[0].B < 60) throw new InvalidOperationException("the light test came out black");

        var fastest = double.MaxValue;
        for (var i = 0; i < tries && fastest > FastEnough; i++)
        {
            var start = Stopwatch.GetTimestamp();
            Render(batch, scene, Vector2.Zero, new Vector2(W, H), 0f, cut: false, target);
            // Reading a pixel back waits until the graphics card is done.
            target.GetData(0, new Rectangle(0, 0, 1, 1), pixel, 0, 1);
            fastest = Math.Min(fastest, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            if (fastest > Hopeless) break;
        }
        _frame = 0;
        return fastest;
    }

    /// <param name="origin">Where the top left of the map is on screen.</param>
    /// <param name="size">The size of the map in pixels.</param>
    /// <param name="cut">Whether this frame has nothing to do with the one before.</param>
    public void Render(WorldBatch batch, SceneLight scene, Vector2 origin, Vector2 size, float time, bool cut, RenderTarget2D target, bool smear = false)
    {
        if (cut) _frame = 0;
        DrawCalls = 0;
        SetValues(batch, scene, origin, size, time, cut);
        var (solid, shade, air, overlay, windows, lamps) = Upload(batch, scene);

        _device.DepthStencilState = DepthStencilState.None;
        _device.RasterizerState = RasterizerState.CullNone;

        Begin(_surfaces, Vector4.Zero);
        DrawWorld(_surface, batch.Solid, solid, BlendState.AlphaBlend);

        Begin(_map, scene.Indoors ? Roofed : Vector4.Zero);
        if (batch.Windows.Count > 0)
        {
            _device.BlendState = BlendState.Opaque;
            _window.Apply(_values, _none);
            Quad4(windows, batch.Windows.Count);
        }
        DrawWorld(_shadow, batch.Solid, solid, Highest);

        Begin(_shades, Vector4.One);
        DrawWorld(_shade, batch.Shade, shade, BlendState.AlphaBlend);

        Begin(_mirrors, Vector4.Zero);
        if (batch.HasReflections) DrawWorld(_mirror, batch.Solid, solid, BlendState.Opaque);

        Begin(_lights, null);
        Points(9);
        _device.SamplerStates[4] = SamplerState.PointClamp;
        _device.SamplerStates[6] = SamplerState.LinearClamp;
        _device.SamplerStates[7] = SamplerState.LinearClamp;
        _device.SamplerStates[8] = SamplerState.LinearClamp;
        Screen(_light, BlendState.Opaque, [_art, _slope, _shape, _made, _map, _shades, _mirrored, _mirroredShape, _probes]);
        if (batch.Lights.Count > 0)
        {
            Points(5);
            _device.BlendState = AddLight;
            _lamp.Apply(_values, [_art, _slope, _shape, _made, _shades]);
            Quad4(lamps, batch.Lights.Count);
        }

        Begin(_shafts, null);
        Points(2);
        Screen(_shaft, BlendState.Opaque, [_shape, _map]);

        var (now, before) = (_frame & 1, (_frame + 1) & 1);
        Begin(_histories[now], null);
        Points(6);
        for (var i = 2; i < 6; i++) if (i != 4) _device.SamplerStates[i] = SamplerState.LinearClamp;
        Screen(_settle, BlendState.Opaque, [_lit, _gloss, _litBefore[before], _glossBefore[before], _shape, _shafts]);

        Begin(_picture, null);
        Points(5);
        Screen(_develop, BlendState.Opaque, [_art, _shape, _made, _litBefore[now], _glossBefore[now]]);
        DrawWorld(_air, batch.Air, air, BlendState.AlphaBlend);

        var picture = _picture;
        if (smear || !cut && batch.FastestMotion > PostProcess.BlurFrom)
        {
            Begin(_smeared, null);
            Points(2);
            _device.SamplerStates[0] = SamplerState.LinearClamp;
            Screen(_blur, BlendState.Opaque, [_picture, _shape]);
            picture = _smeared;
        }

        Bloom(picture);

        Begin(target, null);
        _device.SamplerStates[0] = SamplerState.PointClamp;
        _device.SamplerStates[1] = SamplerState.LinearClamp;
        Screen(_print, BlendState.Opaque, [picture, _bloom[0]]);
        DrawWorld(_overlay, batch.Overlay, overlay, BlendState.AlphaBlend);

        for (var i = 0; i < 9; i++) _device.Textures[i] = null;
        _device.SetRenderTarget(null);
        _frame++;
    }

    private void Bloom(RenderTarget2D picture)
    {
        _device.SamplerStates[0] = SamplerState.LinearClamp;
        Begin(_bloom[0], null);
        Texel(picture, PostProcess.BloomThreshold, PostProcess.BloomKnee);
        Screen(_bright, BlendState.Opaque, [picture]);
        for (var i = 1; i < BloomLevels; i++)
        {
            Begin(_bloom[i], null);
            Texel(_bloom[i - 1], 0f, 0f);
            Screen(_shrink, BlendState.Opaque, [_bloom[i - 1]]);
        }
        for (var i = BloomLevels - 1; i > 0; i--)
        {
            Begin(_bloom[i - 1], null);
            Texel(_bloom[i], 0.85f, 0f);
            Screen(_grow, AddLight, [_bloom[i]]);
        }
    }

    private void Texel(Texture2D source, float a, float b) => _values[Index("uTexel")] = new Vector4(1f / source.Width, 1f / source.Height, a, b);

    private static readonly Dictionary<string, int> Places = WorldShaders.Values.Select((name, i) => (name, i)).ToDictionary(p => p.name, p => p.i);
    private static int Index(string value) => Places[value];

    private void SetValues(WorldBatch batch, SceneLight scene, Vector2 origin, Vector2 size, float time, bool cut)
    {
        var jitter = PostProcess.Jitter(_frame);
        var sun = scene.SunDirection;
        Set("uView", new(W, H, 1f / W, 1f / H));
        Set("uFrame", new(jitter.X, jitter.Y, _frame % 1024, time % 3600f));
        Set("uMap", new(-MapMarginX, -MapMarginY, 1f / _map.Width, 1f / _map.Height));
        Set("uSlope", new(scene.ShadowSlope.X, scene.ShadowSlope.Y, scene.Indoors ? 1f : 0f, scene.Shafts * (scene.Indoors ? 0.42f : 0.17f)));
        Set("uSun", new(scene.Sun.X, scene.Sun.Y, scene.Sun.Z, scene.Lamps));
        Set("uSunDir", new(sun.X, sun.Y, sun.Z, 1f));
        Set("uAmbient", new(scene.Ambient.X, scene.Ambient.Y, scene.Ambient.Z, scene.Exposure));
        Set("uProbe", new((int)scene.ProbeA, (int)scene.ProbeB, scene.ProbeMix, LightProbe.Count));
        Set("uHaze", new(scene.Haze.X, scene.Haze.Y, scene.Haze.Z, scene.HazeDensity));
        Set("uGrade", new(scene.Shadows.X, scene.Shadows.Y, scene.Shadows.Z, scene.Saturation));
        Set("uPost", new(scene.Bloom * 0.11f, cut ? 1f : PostProcess.HistoryBlend, batch.HouseDown, PostProcess.BlurFrom));
        Set("uZone", new(origin.X, origin.Y, size.X, size.Y));

        // The surroundings give the ambient light its direction and colour, and the scene how strong it is overall.
        var (a, b) = (_irradiance[(int)scene.ProbeA], _irradiance[(int)scene.ProbeB]);
        var up = new Vector3(0f, 0f, 1f);
        var level = Vector3.Lerp(Facing(a, up), Facing(b, up), scene.ProbeMix);
        var scale = new Vector4(scene.Ambient.X / MathF.Max(level.X, 0.01f), scene.Ambient.Y / MathF.Max(level.Y, 0.01f), scene.Ambient.Z / MathF.Max(level.Z, 0.01f), 0f);
        for (var i = 0; i < 9; i++) _values[Index("uSh0") + i] = Vector4.Lerp(a[i], b[i], scene.ProbeMix) * scale;

        void Set(string name, Vector4 value) => _values[Index(name)] = value;
    }

    private static Vector3 Facing(Vector4[] harmonics, Vector3 n)
    {
        var sum = harmonics[0] * 0.282095f + (harmonics[1] * n.Y + harmonics[2] * n.Z + harmonics[3] * n.X) * 0.488603f + harmonics[6] * (0.315392f * (3f * n.Z * n.Z - 1f));
        return new Vector3(sum.X, sum.Y, sum.Z);
    }

    /// <summary>Everything the frame draws goes to the card once, and each pass reads its part of it.</summary>
    private (int Solid, int Shade, int Air, int Overlay, int Windows, int Lamps) Upload(WorldBatch batch, SceneLight scene)
    {
        Quads = batch.Solid.Quads + batch.Shade.Quads + batch.Air.Quads + batch.Overlay.Quads + batch.Windows.Count + batch.Lights.Count;
        if (_upload.Length < Quads * 4) _upload = new WorldVertex[Quads * 6];
        var at = 0;
        var solid = Copy(batch.Solid);
        var shade = Copy(batch.Shade);
        var air = Copy(batch.Air);
        var overlay = Copy(batch.Overlay);
        var windows = at;
        foreach (var window in batch.Windows)
        {
            for (var i = 0; i < 4; i++)
            {
                var (x, y) = (i & 1, i >> 1);
                _upload[at++] = new WorldVertex
                {
                    Place = new Vector4(window.Pane.X + x * window.Pane.Width, window.Pane.Y + y * window.Pane.Height, window.Foot, 0f),
                    Uv = new Vector2(x, y),
                    Motion = new Vector4(0f, 0f, 1f, 0f)
                };
            }
        }
        var lamps = at;
        foreach (var light in batch.Lights)
        {
            var middle = light.Ground - light.Height;
            for (var i = 0; i < 4; i++)
            {
                var (x, y) = ((i & 1) * 2 - 1, (i >> 1) * 2 - 1);
                _upload[at++] = new WorldVertex
                {
                    Place = new Vector4(MathF.Round(light.X + x * light.Radius), MathF.Round(middle + y * light.Radius * 1.42f), light.X, light.Ground),
                    Axes = new Vector4(light.Color, light.Radius),
                    Motion = new Vector4(light.Height, 0f, 0f, 0f)
                };
            }
        }
        if (_vertices.VertexCount < at)
        {
            _vertices.Dispose();
            _vertices = new DynamicVertexBuffer(_device, WorldVertex.Declaration, _upload.Length, BufferUsage.WriteOnly);
        }
        if (at > 0) _vertices.SetData(_upload, 0, at, SetDataOptions.Discard);
        return (solid / 4, shade / 4, air / 4, overlay / 4, windows / 4, lamps / 4);

        int Copy(QuadStream stream)
        {
            var from = at;
            Array.Copy(stream.Vertices, 0, _upload, at, stream.Quads * 4);
            at += stream.Quads * 4;
            return from;
        }
    }

    private void Begin(RenderTarget2D target, Vector4? clear)
    {
        _device.SetRenderTarget(target);
        if (clear is { } color) _device.Clear(ClearOptions.Target, color, 0f, 0);
    }

    private void Begin(RenderTargetBinding[] targets, Vector4? clear)
    {
        _device.SetRenderTargets(targets);
        if (clear is { } color) _device.Clear(ClearOptions.Target, color, 0f, 0);
    }

    private void Points(int slots)
    {
        for (var i = 0; i < slots; i++) _device.SamplerStates[i] = SamplerState.PointClamp;
    }

    private void Screen(ShaderPass pass, BlendState blend, ReadOnlySpan<Texture2D?> textures)
    {
        _device.BlendState = blend;
        pass.Apply(_values, textures);
        _device.SetVertexBuffer(_screen);
        _device.Indices = _indices;
        _device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, 2);
        DrawCalls++;
    }

    private void DrawWorld(ShaderPass pass, QuadStream stream, int first, BlendState blend)
    {
        if (stream.Quads == 0) return;
        Points(4);
        _device.BlendState = blend;
        pass.Apply(_values, [null, null, null, _map]);
        foreach (var run in CollectionsMarshal.AsSpan(stream.Runs))
        {
            var maps = _materials.For(run.Texture);
            _device.Textures[0] = run.Texture;
            _device.Textures[1] = maps.Normal;
            _device.Textures[2] = maps.Material;
            Quad4(first + run.First, run.Count);
        }
    }

    private void Quad4(int first, int count)
    {
        _device.SetVertexBuffer(_vertices);
        _device.Indices = _indices;
        while (count > 0)
        {
            var (block, start) = (first / BlockQuads, first % BlockQuads);
            var some = Math.Min(count, BlockQuads - start);
            _device.DrawIndexedPrimitives(PrimitiveType.TriangleList, block * BlockQuads * 4, start * 6, some * 2);
            DrawCalls++;
            first += some;
            count -= some;
        }
    }

    public void Dispose()
    {
        foreach (var thing in _owned) thing.Dispose();
        _vertices?.Dispose();
    }
}
