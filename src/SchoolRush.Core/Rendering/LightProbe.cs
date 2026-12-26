using System.Numerics;

namespace SchoolRush.Core;

public enum ProbeKind { Morning, Midday, GoldenHour, Dusk, Night, RoomByDay, RoomByLamp }

/// <summary>
/// The light from every direction around a place, as a high dynamic range panorama. These are worked out from a few colours
/// and the position of the sun, so there is no picture to ship and nothing to load. X is east, Y is towards the viewer
/// (south) and Z is up.
/// </summary>
public static class LightProbe
{
    public const int Width = 64, Height = 32;
    /// <summary>Each step blurs the panorama for a rougher surface.</summary>
    public const int RoughnessSteps = 5;
    /// <summary>One column of a neighbour on each side, so a smooth lookup across the seam finds the right colour.</summary>
    public const int Gutter = 1;
    public const int StripWidth = Width + 2 * Gutter;
    public static readonly int Count = Enum.GetValues<ProbeKind>().Length;

    private sealed record SkyLook(Vector3 Zenith, Vector3 Horizon, Vector3 Ground, Vector3 Sun, Vector3 SunDirection, float SunSize, Vector3 Cloud, float Cover);

    private static SkyLook LookOf(ProbeKind kind) => kind switch
    {
        ProbeKind.Morning => new(new(0.34f, 0.56f, 1.00f), new(1.05f, 0.92f, 0.74f), new(0.30f, 0.28f, 0.18f), new(26f, 19f, 11f), new(0.80f, 0.42f, 0.48f), 0.09f, new(1.5f, 1.3f, 1.1f), 0.40f),
        ProbeKind.Midday => new(new(0.30f, 0.56f, 1.12f), new(0.88f, 0.98f, 1.08f), new(0.34f, 0.34f, 0.22f), new(34f, 31f, 25f), new(0.08f, 0.38f, 0.92f), 0.08f, new(1.7f, 1.7f, 1.7f), 0.45f),
        ProbeKind.GoldenHour => new(new(0.42f, 0.46f, 0.78f), new(1.90f, 1.02f, 0.46f), new(0.36f, 0.22f, 0.12f), new(40f, 19f, 6f), new(-0.84f, 0.36f, 0.34f), 0.13f, new(2.3f, 1.2f, 0.7f), 0.50f),
        ProbeKind.Dusk => new(new(0.22f, 0.24f, 0.54f), new(1.15f, 0.48f, 0.42f), new(0.16f, 0.11f, 0.14f), new(6f, 2.2f, 1.2f), new(-0.92f, 0.34f, 0.12f), 0.20f, new(0.9f, 0.4f, 0.5f), 0.50f),
        ProbeKind.Night => new(new(0.10f, 0.14f, 0.34f), new(0.17f, 0.21f, 0.42f), new(0.06f, 0.07f, 0.12f), new(5.0f, 6.2f, 9.0f), new(-0.42f, 0.34f, 0.80f), 0.05f, new(0.18f, 0.20f, 0.34f), 0.35f),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    /// <summary>The light that comes from one direction.</summary>
    public static Vector3 Sample(ProbeKind kind, Vector3 direction)
    {
        var d = Vector3.Normalize(direction);
        return kind is ProbeKind.RoomByDay or ProbeKind.RoomByLamp ? Room(d, kind == ProbeKind.RoomByLamp) : Sky(LookOf(kind), d, kind == ProbeKind.Night);
    }

    private static Vector3 Sky(SkyLook look, Vector3 d, bool stars)
    {
        if (d.Z < 0f) return Vector3.Lerp(look.Horizon * 0.35f + look.Ground * 0.5f, look.Ground, MathF.Min(1f, -d.Z * 4f));
        var rise = MathF.Pow(d.Z, 0.55f);
        var light = Vector3.Lerp(look.Horizon, look.Zenith, rise);
        var sunward = MathF.Max(0f, Vector3.Dot(d, Vector3.Normalize(look.SunDirection)));
        light += look.Sun * 0.035f * MathF.Pow(sunward, 6f);
        if (d.Z > 0.05f)
        {
            // Clouds lie on a flat layer overhead, so they crowd together towards the horizon.
            var (u, v) = (d.X / (d.Z + 0.25f) * 1.7f, d.Y / (d.Z + 0.25f) * 1.7f);
            var puff = Noise(u, v) * 0.6f + Noise(u * 2.3f + 7f, v * 2.3f) * 0.4f;
            var cover = Math.Clamp((puff - (1f - look.Cover)) * 4f, 0f, 1f) * MathF.Min(1f, d.Z * 3f);
            light = Vector3.Lerp(light, look.Cloud * (0.75f + 0.5f * sunward), cover * 0.7f);
        }
        var disc = Math.Clamp((sunward - (1f - look.SunSize * 0.5f)) / (look.SunSize * 0.35f), 0f, 1f);
        light += look.Sun * disc;
        if (stars && Noise(d.X * 61f + 3f, d.Y * 61f + d.Z * 17f) > 0.93f) light += new Vector3(0.9f, 0.95f, 1.2f);
        return light;
    }

    /// <summary>A panelled room: pale walls over dark wood, tall windows on the north side, and lamps overhead.</summary>
    private static Vector3 Room(Vector3 d, bool lamps)
    {
        var wall = lamps ? new Vector3(0.62f, 0.40f, 0.22f) : new Vector3(0.74f, 0.60f, 0.42f);
        var light = d.Z switch
        {
            > 0.72f => lamps ? new Vector3(0.52f, 0.36f, 0.22f) : new Vector3(0.78f, 0.68f, 0.52f),
            > -0.10f => wall,
            > -0.35f => wall * new Vector3(0.52f, 0.40f, 0.32f),
            _ => wall * new Vector3(0.58f, 0.40f, 0.24f)
        };
        if (d.Y < -0.35f && d.Z is > 0.12f and < 0.66f)
        {
            // Three windows with a bar across the middle of each.
            var along = d.X / -d.Y;
            var pane = MathF.Abs(MathF.IEEERemainder(along, 0.8f)) < 0.27f && MathF.Abs(along) < 1.3f && MathF.Abs(d.Z - 0.4f) > 0.025f;
            if (pane) light = lamps ? new Vector3(0.10f, 0.13f, 0.32f) : new Vector3(1.7f, 1.55f, 1.25f);
        }
        if (d.Z > 0.55f)
        {
            foreach (var (x, y) in new[] { (-0.42f, 0.1f), (0.42f, 0.1f), (0f, -0.35f) })
            {
                var near = Vector3.Dot(d, Vector3.Normalize(new Vector3(x, y, 0.85f)));
                if (near > 0.985f) light += lamps ? new Vector3(15f, 9.6f, 4.8f) : new Vector3(2.4f, 2.0f, 1.4f);
            }
        }
        return light;
    }

    private static float Noise(float x, float y)
    {
        var (ix, iy) = ((int)MathF.Floor(x), (int)MathF.Floor(y));
        var (fx, fy) = (x - ix, y - iy);
        (fx, fy) = (fx * fx * (3f - 2f * fx), fy * fy * (3f - 2f * fy));
        return (Hash(ix, iy) * (1f - fx) + Hash(ix + 1, iy) * fx) * (1f - fy) + (Hash(ix, iy + 1) * (1f - fx) + Hash(ix + 1, iy + 1) * fx) * fy;
    }

    private static float Hash(int x, int y)
    {
        var h = unchecked((uint)(x * 374761393 + y * 668265263));
        h = unchecked((h ^ (h >> 13)) * 1274126177u);
        return (h ^ (h >> 16)) % 4096 / 4095f;
    }

    public static Vector3 DirectionOf(float u, float v)
    {
        var (turn, down) = (u * MathF.Tau, v * MathF.PI);
        return new Vector3(MathF.Cos(turn) * MathF.Sin(down), MathF.Sin(turn) * MathF.Sin(down), MathF.Cos(down));
    }

    /// <summary>The panorama itself, one colour for each of <see cref="Width"/> by <see cref="Height"/> directions.</summary>
    public static Vector3[] Panorama(ProbeKind kind)
    {
        var pixels = new Vector3[Width * Height];
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++) pixels[y * Width + x] = Sample(kind, DirectionOf((x + 0.5f) / Width, (y + 0.5f) / Height));
        return pixels;
    }

    /// <summary>
    /// How much light reaches a surface facing any way, as nine spherical harmonics with the cosine already in them. The
    /// result of <see cref="Irradiance"/> multiplies a surface's colour directly.
    /// </summary>
    public static Vector3[] IrradianceOf(Vector3[] panorama)
    {
        var result = new Vector3[9];
        Span<float> basis = stackalloc float[9];
        for (var y = 0; y < Height; y++)
        {
            var area = MathF.Tau / Width * (MathF.PI / Height) * MathF.Sin((y + 0.5f) / Height * MathF.PI);
            for (var x = 0; x < Width; x++)
            {
                Basis(DirectionOf((x + 0.5f) / Width, (y + 0.5f) / Height), basis);
                for (var i = 0; i < 9; i++) result[i] += panorama[y * Width + x] * (basis[i] * area);
            }
        }
        for (var i = 0; i < 9; i++) result[i] *= i == 0 ? 1f : i < 4 ? 2f / 3f : 1f / 4f;
        return result;
    }

    public static Vector3 Irradiance(IReadOnlyList<Vector3> harmonics, Vector3 normal)
    {
        Span<float> basis = stackalloc float[9];
        Basis(Vector3.Normalize(normal), basis);
        var sum = Vector3.Zero;
        for (var i = 0; i < 9; i++) sum += harmonics[i] * basis[i];
        return Vector3.Max(sum, Vector3.Zero);
    }

    private static void Basis(Vector3 n, Span<float> basis)
    {
        basis[0] = 0.282095f;
        basis[1] = 0.488603f * n.Y;
        basis[2] = 0.488603f * n.Z;
        basis[3] = 0.488603f * n.X;
        basis[4] = 1.092548f * n.X * n.Y;
        basis[5] = 1.092548f * n.Y * n.Z;
        basis[6] = 0.315392f * (3f * n.Z * n.Z - 1f);
        basis[7] = 1.092548f * n.X * n.Z;
        basis[8] = 0.546274f * (n.X * n.X - n.Y * n.Y);
    }

    /// <summary>
    /// The panorama as rougher and rougher surfaces see it, one below the other, with a gutter at each side. The first is
    /// the panorama itself.
    /// </summary>
    public static Vector3[] Prefilter(Vector3[] panorama)
    {
        var strip = new Vector3[StripWidth * Height * RoughnessSteps];
        Parallel.For(0, RoughnessSteps * Height, row =>
        {
            var (step, y) = Math.DivRem(row, Height);
            for (var x = 0; x < Width; x++)
            {
                var facing = DirectionOf((x + 0.5f) / Width, (y + 0.5f) / Height);
                strip[row * StripWidth + Gutter + x] = step == 0 ? panorama[y * Width + x] : Blur(panorama, facing, PowerOf(step));
            }
            strip[row * StripWidth] = strip[row * StripWidth + Width];
            strip[row * StripWidth + StripWidth - 1] = strip[row * StripWidth + Gutter];
        });
        return strip;
    }

    private static float PowerOf(int step) => step switch { 1 => 160f, 2 => 40f, 3 => 12f, _ => 3.5f };

    private static Vector3 Blur(Vector3[] panorama, Vector3 facing, float power)
    {
        var (sum, weight) = (Vector3.Zero, 0f);
        for (var y = 0; y < Height; y++)
        {
            var down = (y + 0.5f) / Height * MathF.PI;
            var area = MathF.Sin(down);
            for (var x = 0; x < Width; x++)
            {
                var along = Vector3.Dot(facing, DirectionOf((x + 0.5f) / Width, (y + 0.5f) / Height));
                if (along <= 0.05f) continue;
                var w = MathF.Pow(along, power) * area;
                sum += panorama[y * Width + x] * w;
                weight += w;
            }
        }
        return weight > 1e-6f ? sum / weight : panorama[0];
    }
}
