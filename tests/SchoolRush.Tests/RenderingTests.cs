using System.Numerics;
using System.Text;
using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

/// <summary>The parts of the lighting that need no graphics card. The self-check draws with the rest of it.</summary>
public class RenderingTests
{
    private const uint White = 0xFFFFFFFF, Clear = 0;
    private static readonly ProbeKind[] Probes = Enum.GetValues<ProbeKind>();
    private static readonly SurfaceMaterial Plain = new(0.5f);

    private static float Red(uint packed) => (packed & 255) / 255f * 2f - 1f;
    private static float Green(uint packed) => (packed >> 8 & 255) / 255f * 2f - 1f;
    private static float Blue(uint packed) => (packed >> 16 & 255) / 255f * 2f - 1f;
    private static float Brightness(Vector3 c) => c.X * 0.2126f + c.Y * 0.7152f + c.Z * 0.0722f;

    // Baking

    /// <summary>A white square of the given size in the middle of a clear picture.</summary>
    private static uint[] Square(int size, int side)
    {
        var art = new uint[size * size];
        var from = (size - side) / 2;
        for (var y = from; y < from + side; y++)
            for (var x = from; x < from + side; x++) art[y * size + x] = White;
        return art;
    }

    [Fact]
    public void ASquareCurvesAwayAtItsEdgesAndIsFlatInTheMiddle()
    {
        var (normals, _) = MaterialBaker.Bake(Square(32, 24), 32, 32, 32, 32, Plain);
        uint At(int x, int y) => normals[y * 32 + x];

        Assert.True(Red(At(4, 16)) < -0.2f, "the left edge doesn't face left");
        Assert.True(Red(At(27, 16)) > 0.2f, "the right edge doesn't face right");
        Assert.True(Green(At(16, 4)) < -0.2f, "the top edge doesn't face up the picture");
        Assert.True(Green(At(16, 27)) > 0.2f, "the bottom edge doesn't face down the picture");
        Assert.True(Blue(At(16, 16)) > 0.99f, "the middle isn't flat");
    }

    [Fact]
    public void BakedMapsKeepTheArtsOutline()
    {
        var (normals, materials) = MaterialBaker.Bake(Square(32, 20), 32, 32, 32, 32, Plain);
        Assert.Equal(32 * 32, normals.Length);
        Assert.Equal(32 * 32, materials.Length);
        var flat = MaterialBaker.PackNormal(0f, 0f, 1f);
        for (var y = 0; y < 32; y++)
            for (var x = 0; x < 32; x++)
                if (x is < 6 or > 25 || y is < 6 or > 25) Assert.Equal(flat, normals[y * 32 + x]);
    }

    [Fact]
    public void OnePictureOnASheetNeverShapesTheNext()
    {
        // The same picture has to come out the same whatever is beside it.
        var alone = Enumerable.Repeat(White, 16 * 16).ToArray();
        var pair = new uint[32 * 16];
        for (var y = 0; y < 16; y++)
            for (var x = 0; x < 32; x++) pair[y * 32 + x] = x < 16 ? White : (x + y) % 2 == 0 ? 0xFF000000 : Clear;
        var one = MaterialBaker.Bake(alone, 16, 16, 16, 16, Plain).Normals;
        var two = MaterialBaker.Bake(pair, 32, 16, 16, 16, Plain).Normals;
        for (var y = 0; y < 16; y++)
            for (var x = 0; x < 16; x++) Assert.Equal(one[y * 16 + x], two[y * 32 + x]);
    }

    [Fact]
    public void ATileThatFillsItsCellHasNoSeam()
    {
        var (normals, _) = MaterialBaker.Bake(Enumerable.Repeat(White, 32 * 32).ToArray(), 32, 32, 32, 32, Plain);
        Assert.All(normals, n => Assert.Equal(MaterialBaker.PackNormal(0f, 0f, 1f), n));
    }

    [Fact]
    public void MaterialsPackIntoFourBytes()
    {
        var packed = MaterialBaker.Pack(new SurfaceMaterial(1f, 1f, Translucency: 0.5f, Glow: 0.25f));
        Assert.Equal(255u, packed & 255);
        Assert.Equal(128u, packed >> 8 & 255);
        Assert.Equal(128u, packed >> 16 & 255);
        Assert.Equal(64u, packed >> 24);
        // Metal has the upper half of the green byte to itself.
        Assert.Equal(255u, MaterialBaker.Pack(MaterialCatalog.Brass) >> 8 & 255);
        Assert.True((MaterialBaker.Pack(MaterialCatalog.Water) >> 8 & 255) < 192);
    }

    [Fact]
    public void ColoursTellWhatPartsAreMadeOf()
    {
        static uint Rgb(int r, int g, int b, int a = 255) => (uint)(r | g << 8 | b << 16 | a << 24);
        var wood = MaterialCatalog.Wood;
        Assert.True(MaterialBaker.Classify(Rgb(230, 180, 70), wood, MaterialRule.BrassTrim).Metal);
        Assert.False(MaterialBaker.Classify(Rgb(120, 80, 50), wood, MaterialRule.BrassTrim).Metal);
        Assert.Equal(MaterialCatalog.Water, MaterialBaker.Classify(Rgb(70, 130, 190), wood, MaterialRule.Water));
        Assert.Equal(MaterialCatalog.Glass, MaterialBaker.Classify(Rgb(200, 210, 210, 90), wood, MaterialRule.Panes));
        Assert.True(MaterialBaker.Classify(Rgb(70, 140, 60), wood, MaterialRule.Leaves).Translucency > 0.5f);
        Assert.True(MaterialBaker.Classify(Rgb(255, 236, 170), wood, MaterialRule.LitBulbs).Glow > 0.5f);
        Assert.Equal(wood, MaterialBaker.Classify(Rgb(230, 180, 70), wood, MaterialRule.None));
    }

    // Materials

    [Fact]
    public void EveryFloorHasAMaterialAndWaxShinesMoreThanGrass()
    {
        foreach (var kind in Enum.GetValues<ZoneTileKind>()) AssertPlausible(kind.ToString(), MaterialCatalog.ForFloor(kind));
        var (wax, grass) = (MaterialCatalog.ForFloor(ZoneTileKind.HallwayTile), MaterialCatalog.ForFloor(ZoneTileKind.Grass));
        Assert.True(wax.Shine > grass.Shine + 0.5f && wax.Roughness < grass.Roughness - 0.5f);
    }

    [Fact]
    public void EverySpriteHasAMaterialInsideItsSheet()
    {
        var files = new Dictionary<PropSheet, string>
        {
            [PropSheet.Furniture] = "furniture.png", [PropSheet.Act1Props] = "act1-props.png", [PropSheet.Act1Facings] = "act1-prop-facings.png",
            [PropSheet.Act1Fixtures] = "act1-fixtures.png", [PropSheet.Garden] = "act1-garden.png", [PropSheet.Music] = "act1-music.png", [PropSheet.Cozy] = "act1-cozy-props.png",
            [PropSheet.Keepsakes] = "act1-keepsakes.png"
        };
        foreach (var sheet in Enum.GetValues<PropSheet>())
        {
            var image = PngImage.Load(files[sheet]);
            foreach (var region in MaterialCatalog.RegionsOf(sheet))
            {
                AssertPlausible($"{sheet} {region.X},{region.Y}", region.Material);
                Assert.True(region.X >= 0 && region.Y >= 0 && region.X + region.W <= image.Width && region.Y + region.H <= image.Height, $"{sheet} {region} is off the sheet");
            }
        }
    }

    [Fact]
    public void KnownThingsAreMadeOfTheRightStuff()
    {
        Assert.Equal(MaterialRule.Panes, MaterialCatalog.ForProp("greenhouse_front").Rule);
        Assert.Equal(MaterialRule.Water, MaterialCatalog.ForProp("water_barrel").Rule);
        Assert.Equal(MaterialRule.Canopy, MaterialCatalog.ForProp("willow_tree").Rule);
        Assert.Equal(MaterialRule.LitBulbs, MaterialCatalog.ForProp("stage_lamp").Rule);
        Assert.Equal(MaterialCatalog.Wood, MaterialCatalog.ForProp("something new").Material);
        // Gold cloth and yellow flowers are not brass.
        Assert.Equal((MaterialCatalog.Cloth, MaterialRule.None), MaterialCatalog.ForProp("cushion_gold"));
        Assert.Equal(MaterialRule.None, MaterialCatalog.ForProp("herbarium_easel").Rule);
        Assert.Equal(MaterialRule.BrassTrim, MaterialCatalog.ForProp("inkwell_table").Rule);
    }

    [Fact]
    public void EveryPropIsMadeOfSomething()
    {
        var known = MaterialCatalog.AllSprites().Select(s => s.Sprite with { Mirrored = false }).ToHashSet();
        foreach (var kind in Enum.GetValues<PropKind>())
        {
            var prop = PropCatalog.Get(kind);
            foreach (var view in prop.Views.Values.Concat(prop.HigherTiers.SelectMany(tier => tier.Values)))
                foreach (var part in view.Parts)
                    Assert.True(known.Contains(part.Sprite with { Mirrored = false }), $"{kind} draws {part.Sprite}, which no table in MaterialCatalog.AllSprites has");
        }
    }

    private static void AssertPlausible(string name, SurfaceMaterial m) => Assert.True(
        m.Roughness is > 0f and <= 1f && m.Shine is >= 0f and <= 1f && m.Translucency is >= 0f and <= 1f && m.Glow is >= 0f and <= 1f && m.Relief is >= 0f and <= 2f, $"{name}: {m}");

    // Light from all around

    [Fact]
    public void EvenLightGivesEverySurfaceItsOwnColour()
    {
        var even = Enumerable.Repeat(Vector3.One, LightProbe.Width * LightProbe.Height).ToArray();
        var harmonics = LightProbe.IrradianceOf(even);
        foreach (var way in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ, new Vector3(1f, -2f, 0.5f) })
            Assert.InRange(LightProbe.Irradiance(harmonics, way).X, 0.98f, 1.02f);
    }

    [Fact]
    public void TheSkyIsBrighterThanTheGroundAndTheSunIsBrightest()
    {
        foreach (var kind in new[] { ProbeKind.Morning, ProbeKind.Midday, ProbeKind.GoldenHour, ProbeKind.Dusk, ProbeKind.Night })
        {
            var panorama = LightProbe.Panorama(kind);
            var harmonics = LightProbe.IrradianceOf(panorama);
            Assert.True(Brightness(LightProbe.Irradiance(harmonics, Vector3.UnitZ)) > Brightness(LightProbe.Irradiance(harmonics, -Vector3.UnitZ)), $"{kind} is lit from below");
            Assert.True(panorama.Max(Brightness) > 1.5f, $"{kind} has nothing bright in it");
        }
    }

    [Fact]
    public void ProbesAreFiniteAndGoldenHourIsWarm()
    {
        foreach (var kind in Probes) Assert.All(LightProbe.Panorama(kind), c => Assert.True(float.IsFinite(c.X + c.Y + c.Z) && c.X >= 0f && c.Y >= 0f && c.Z >= 0f, $"{kind} {c}"));
        var golden = LightProbe.Irradiance(LightProbe.IrradianceOf(LightProbe.Panorama(ProbeKind.GoldenHour)), new Vector3(-1f, 0.4f, 0.4f));
        var night = LightProbe.Irradiance(LightProbe.IrradianceOf(LightProbe.Panorama(ProbeKind.Night)), Vector3.UnitZ);
        Assert.True(golden.X > golden.Z * 1.5f, $"golden hour is {golden}");
        Assert.True(night.Z > night.X * 1.5f, $"night is {night}");
    }

    [Fact]
    public void RougherReflectionsAreSmootherAndWrapAround()
    {
        var strip = LightProbe.Prefilter(LightProbe.Panorama(ProbeKind.GoldenHour));
        Assert.Equal(LightProbe.StripWidth * LightProbe.Height * LightProbe.RoughnessSteps, strip.Length);
        var brightest = Enumerable.Range(0, LightProbe.RoughnessSteps)
            .Select(step => strip.Skip(step * LightProbe.StripWidth * LightProbe.Height).Take(LightProbe.StripWidth * LightProbe.Height).Max(Brightness)).ToArray();
        for (var step = 1; step < brightest.Length; step++) Assert.True(brightest[step] < brightest[step - 1], $"step {step} is not smoother: {string.Join(", ", brightest)}");
        for (var row = 0; row < LightProbe.Height * LightProbe.RoughnessSteps; row++)
        {
            var from = row * LightProbe.StripWidth;
            Assert.Equal(strip[from + LightProbe.Width], strip[from]);
            Assert.Equal(strip[from + LightProbe.Gutter], strip[from + LightProbe.StripWidth - 1]);
        }
    }

    // The clock

    [Fact]
    public void LightNeverJumpsFromOneMinuteToTheNext()
    {
        CheckADay(indoors: false);
        CheckADay(indoors: true);
    }

    private static void CheckADay(bool indoors)
    {
        var last = SceneLighting.At(ZoneId.Courtyard, indoors, 0f);
        for (var minute = 1; minute <= 24 * 60; minute++)
        {
            var now = SceneLighting.At(ZoneId.Courtyard, indoors, minute);
            Assert.True(Vector3.Distance(now.Sun, last.Sun) < 0.04f && Vector3.Distance(now.Ambient, last.Ambient) < 0.02f && Vector2.Distance(now.ShadowSlope, last.ShadowSlope) < 0.07f, $"the light jumps at {minute / 60}:{minute % 60:00}");
            Assert.InRange(now.ProbeMix, 0f, 1f);
            Assert.InRange(now.Lamps, 0f, 1f);
            last = now;
        }
    }

    [Fact]
    public void ShadowsPointAwayFromTheSunAndGrowInTheEvening()
    {
        static SceneLight At(int hour) => SceneLighting.At(ZoneId.Courtyard, false, hour * 60f);
        Assert.True(At(8).ShadowSlope.X < 0f && At(18).ShadowSlope.X > 0f, "the sun doesn't cross the sky");
        Assert.True(At(18).ShadowSlope.Length() > At(12).ShadowSlope.Length() * 1.8f);
        for (var hour = 0; hour < 24; hour++)
        {
            var light = At(hour);
            Assert.InRange(light.SunDirection.Length(), 0.999f, 1.001f);
            Assert.True(light.SunDirection.X * light.ShadowSlope.X <= 0f && light.SunDirection.Z > 0f);
        }
        Assert.Equal(new Vector2(110f, 45f), SceneLighting.ShadowOf(100f, 50f, 10f, new Vector2(1f, -0.5f)));
    }

    [Fact]
    public void NightIsDarkerThanDayAndLampsComeOn()
    {
        var (noon, night) = (SceneLighting.At(ZoneId.Courtyard, false, 12 * 60f), SceneLighting.At(ZoneId.Courtyard, false, 22 * 60f));
        Assert.True(Brightness(night.Ambient + night.Sun) < Brightness(noon.Ambient + noon.Sun) * 0.5f);
        Assert.Equal(0f, noon.Lamps);
        Assert.Equal(1f, night.Lamps);
        Assert.True(night.Sun.Z > night.Sun.X, "moonlight isn't blue");
        // Windows are in the north wall, so what comes in falls towards the viewer.
        for (var hour = 0; hour < 24; hour++) Assert.True(SceneLighting.At(ZoneId.DormRoom, true, hour * 60f) is { Indoors: true, ShadowSlope.Y: > 0f });
    }

    // The last steps

    [Fact]
    public void JitterStaysInItsPixelAndEvensOut()
    {
        var points = Enumerable.Range(0, PostProcess.JitterLength).Select(PostProcess.Jitter).ToArray();
        Assert.All(points, p => Assert.True(MathF.Abs(p.X) <= 0.5f && MathF.Abs(p.Y) <= 0.5f));
        Assert.Equal(points.Length, points.Distinct().Count());
        Assert.InRange(points.Average(p => p.X), -0.05f, 0.05f);
        Assert.InRange(points.Average(p => p.Y), -0.05f, 0.05f);
        Assert.Equal(points[1], PostProcess.Jitter(PostProcess.JitterLength + 1));
    }

    [Fact]
    public void TheFilmCurveKeepsOrderAndNeverClipsHard()
    {
        Assert.Equal(0f, PostProcess.Aces(0f));
        for (var x = 0.01f; x < 4f; x += 0.01f) Assert.True(PostProcess.Aces(x) >= PostProcess.Aces(x - 0.01f));
        Assert.True(PostProcess.Aces(1f) < 0.85f && PostProcess.Aces(100f) <= 1f);
    }

    [Fact]
    public void OnlyBrightLightBlooms()
    {
        Assert.Equal(0f, PostProcess.BloomShare(PostProcess.BloomThreshold - PostProcess.BloomKnee));
        Assert.Equal(0f, PostProcess.BloomShare(0.5f));
        Assert.True(PostProcess.BloomShare(4f) > 0.6f);
        for (var x = 0.1f; x < 6f; x += 0.05f) Assert.True(PostProcess.BloomShare(x) - PostProcess.BloomShare(x - 0.05f) is >= -1e-4f and < 0.1f, $"bloom jumps at {x}");
    }

    [Fact]
    public void WalkingStaysSharpAndOnlySpeedBlurs()
    {
        const float pixelsPerFrame = WorldGeometry.Tile / 60f;
        // Less than half a pixel isn't drawn at all.
        Assert.Equal(0f, PostProcess.BlurLength(Constants.PlayerWalkSpeed * pixelsPerFrame));
        Assert.True(PostProcess.BlurLength(Constants.PlayerSprintSpeed * pixelsPerFrame) < 0.5f);
        Assert.InRange(PostProcess.BlurLength(9f), 1f, PostProcess.LongestBlur);
        Assert.Equal(PostProcess.LongestBlur, PostProcess.BlurLength(500f));
    }

    // Shaders for MonoGame

    [Fact]
    public void EffectsArePackedTheWayMonoGameReadsThem()
    {
        var effect = new EffectContainer
        {
            VertexSource = "vertex text", PixelSource = "pixel text", Values = ["uOne", "uTwo"], Textures = ["sArt"], Inputs = [("aPlace", 0, 0)]
        };
        var bytes = effect.ToBytes();
        Assert.Equal(bytes, effect.ToBytes());

        using var reader = new BinaryReader(new MemoryStream(bytes), Encoding.UTF8);
        Assert.Equal("MGFX", Encoding.ASCII.GetString(reader.ReadBytes(4)));
        Assert.Equal((10, 0), (reader.ReadByte(), reader.ReadByte()));
        reader.ReadInt32();
        Assert.Equal(2, reader.ReadInt32());
        foreach (var name in new[] { EffectContainer.VertexBlock, EffectContainer.PixelBlock })
        {
            Assert.Equal(name, reader.ReadString());
            Assert.Equal(32, reader.ReadInt16());
            Assert.Equal(2, reader.ReadInt32());
            Assert.Equal((0, 0), (reader.ReadInt32(), reader.ReadUInt16()));
            Assert.Equal((1, 16), (reader.ReadInt32(), reader.ReadUInt16()));
        }
        Assert.Equal(2, reader.ReadInt32());
        Assert.True(reader.ReadBoolean());
        Assert.Equal("vertex text", Encoding.ASCII.GetString(reader.ReadBytes(reader.ReadInt32())));
        Assert.Equal("MGFX", Encoding.ASCII.GetString(bytes[^4..]));
    }

    [Fact]
    public void ShaderValuesAreNamedByPlace()
    {
        var text = EffectContainer.Declare("block", ["uOne", "uTwo"], ["sArt"]);
        Assert.Contains("uniform vec4 block[2];", text);
        Assert.Contains("#define uTwo block[1]", text);
        Assert.Contains("uniform sampler2D sArt;", text);
        Assert.Equal("", EffectContainer.Declare("block", [], []));
    }

    // Comparing versions

    [Fact]
    public void ShowcasePlacesAreTheSameEveryTime()
    {
        Assert.Equal(RenderShowcase.Spots.Count, RenderShowcase.Spots.Select(s => s.Id).Distinct().Count());
        foreach (var spot in RenderShowcase.Spots)
        {
            var (one, two) = (RenderShowcase.SetUp(spot), RenderShowcase.SetUp(spot));
            Assert.Equal((spot.Zone, spot.X, spot.Y), (one.LocalPlayer.Zone, one.LocalPlayer.WorldX, one.LocalPlayer.WorldY));
            Assert.Equal(spot.Minute, (int)one.Clock.MinuteOfDay);
            Assert.Equal(one.Npcs.Select(n => (n.Id, n.Zone, n.WorldX, n.WorldY)), two.Npcs.Select(n => (n.Id, n.Zone, n.WorldX, n.WorldY)));
            Assert.Equal(WorldCamera.Target(one), WorldCamera.Target(two));
        }
    }

    [Fact]
    public void GraphicsCanBeChosen()
    {
        Assert.Equal(GraphicsMode.Auto, LaunchOptions.Parse([]).Graphics);
        Assert.Equal(GraphicsMode.Full, LaunchOptions.Parse(["--graphics", "full"]).Graphics);
        Assert.Equal(GraphicsMode.Classic, LaunchOptions.Parse(["--graphics", "classic"]).Graphics);
        Assert.Contains("auto, full or classic", LaunchOptions.Parse(["--graphics", "ultra"]).Problem ?? "");
        Assert.Equal("shots", LaunchOptions.Parse(["--capture-render", "shots"]).CaptureRenderDir ?? "");
    }
}
