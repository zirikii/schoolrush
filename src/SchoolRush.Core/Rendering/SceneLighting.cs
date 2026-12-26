using System.Numerics;

namespace SchoolRush.Core;

/// <summary>
/// The light over one place at one moment. Colours are linear, and 1 is what makes a surface look the way it was painted.
/// </summary>
public sealed record SceneLight
{
    public required ProbeKind ProbeA { get; init; }
    public required ProbeKind ProbeB { get; init; }
    /// <summary>How far it has gone from the first probe to the second.</summary>
    public required float ProbeMix { get; init; }
    /// <summary>What the probes give to a surface that faces straight up.</summary>
    public required Vector3 Ambient { get; init; }
    public required Vector3 Sun { get; init; }
    /// <summary>How far a shadow moves over the ground for every pixel of height: right, and towards the viewer.</summary>
    public required Vector2 ShadowSlope { get; init; }
    /// <summary>Whether sunlight only comes in where a window lets it.</summary>
    public required bool Indoors { get; init; }
    public required Vector3 Haze { get; init; }
    public required float HazeDensity { get; init; }
    public required float Shafts { get; init; }
    public required float Exposure { get; init; }
    /// <summary>How much lamps and lit windows matter, from 0 in full daylight to 1 at night.</summary>
    public required float Lamps { get; init; }
    public required Vector3 Shadows { get; init; }
    public required float Saturation { get; init; }
    public required float Bloom { get; init; }

    /// <summary>The direction to the sun or the moon.</summary>
    public Vector3 SunDirection => Vector3.Normalize(new Vector3(-ShadowSlope.X, -ShadowSlope.Y, 1f));
}

/// <summary>Turns the clock into light. Everything between two moments is a blend of them, so nothing ever jumps.</summary>
public static class SceneLighting
{
    private sealed record Moment(int Minute, ProbeKind Probe, Vector3 Ambient, Vector3 Sun, Vector2 Slope, Vector3 Haze, float HazeDensity, float Shafts, float Exposure, float Lamps, Vector3 Shadows, float Saturation, float Bloom);

    private static readonly Moment[] Outdoors =
    [
        new(5 * 60, ProbeKind.Night, new(0.26f, 0.32f, 0.57f), new(0.16f, 0.21f, 0.36f), new(-1.30f, -0.45f), new(0.20f, 0.26f, 0.46f), 0.10f, 0.30f, 1.06f, 1.00f, new(0.98f, 0.99f, 1.06f), 1.05f, 0.90f),
        new(6 * 60 + 45, ProbeKind.Morning, new(0.35f, 0.39f, 0.52f), new(1.14f, 0.80f, 0.46f), new(-1.45f, -0.50f), new(0.95f, 0.78f, 0.62f), 0.09f, 0.70f, 0.94f, 0.30f, new(1.00f, 0.99f, 1.03f), 1.06f, 0.80f),
        new(8 * 60 + 30, ProbeKind.Morning, new(0.40f, 0.46f, 0.56f), new(1.22f, 1.00f, 0.68f), new(-1.05f, -0.46f), new(0.90f, 0.86f, 0.76f), 0.07f, 0.55f, 0.96f, 0.00f, new(1.00f, 1.00f, 1.02f), 1.08f, 0.62f),
        new(12 * 60, ProbeKind.Midday, new(0.43f, 0.50f, 0.58f), new(1.20f, 1.08f, 0.84f), new(-0.40f, -0.44f), new(0.78f, 0.88f, 0.98f), 0.06f, 0.30f, 0.98f, 0.00f, new(1.00f, 1.00f, 1.01f), 1.08f, 0.55f),
        new(15 * 60, ProbeKind.Midday, new(0.48f, 0.52f, 0.57f), new(1.18f, 1.03f, 0.78f), new(0.70f, -0.44f), new(0.88f, 0.88f, 0.86f), 0.07f, 0.40f, 0.99f, 0.00f, new(1.00f, 1.00f, 1.01f), 1.08f, 0.58f),
        new(17 * 60 + 30, ProbeKind.GoldenHour, new(0.36f, 0.35f, 0.47f), new(1.60f, 0.98f, 0.42f), new(1.38f, -0.52f), new(1.22f, 0.74f, 0.40f), 0.10f, 1.00f, 0.94f, 0.30f, new(1.01f, 0.98f, 1.03f), 1.10f, 0.85f),
        new(19 * 60, ProbeKind.Dusk, new(0.42f, 0.37f, 0.54f), new(0.74f, 0.36f, 0.26f), new(1.80f, -0.55f), new(0.72f, 0.40f, 0.44f), 0.15f, 0.60f, 1.06f, 0.80f, new(1.00f, 0.97f, 1.07f), 1.08f, 0.95f),
        new(20 * 60 + 15, ProbeKind.Night, new(0.25f, 0.31f, 0.56f), new(0.19f, 0.26f, 0.46f), new(0.62f, -0.50f), new(0.18f, 0.24f, 0.46f), 0.10f, 0.35f, 1.08f, 1.00f, new(0.98f, 0.99f, 1.07f), 1.06f, 1.00f)
    ];

    // Indoors the sun comes through the windows in the north wall, so its light falls into the room.
    private static readonly Moment[] Inside =
    [
        new(5 * 60, ProbeKind.RoomByLamp, new(0.60f, 0.49f, 0.43f), new(0.20f, 0.28f, 0.50f), new(-0.60f, 1.05f), new(0.62f, 0.42f, 0.26f), 0.05f, 0.45f, 1.03f, 1.00f, new(1.00f, 0.99f, 1.03f), 1.12f, 0.85f),
        new(7 * 60 + 30, ProbeKind.RoomByDay, new(0.76f, 0.71f, 0.67f), new(2.05f, 1.50f, 0.90f), new(-0.95f, 1.25f), new(1.00f, 0.84f, 0.60f), 0.04f, 0.95f, 0.95f, 0.35f, new(1.00f, 0.99f, 1.02f), 1.13f, 0.70f),
        new(12 * 60, ProbeKind.RoomByDay, new(0.90f, 0.88f, 0.83f), new(1.70f, 1.52f, 1.15f), new(-0.20f, 0.95f), new(0.96f, 0.92f, 0.80f), 0.04f, 0.75f, 0.98f, 0.12f, new(1.00f, 1.00f, 1.01f), 1.13f, 0.60f),
        new(15 * 60 + 30, ProbeKind.RoomByDay, new(0.77f, 0.72f, 0.68f), new(2.20f, 1.60f, 0.92f), new(0.62f, 1.20f), new(1.05f, 0.86f, 0.58f), 0.05f, 1.00f, 1.00f, 0.25f, new(1.00f, 0.99f, 1.02f), 1.15f, 0.70f),
        new(17 * 60 + 45, ProbeKind.RoomByDay, new(0.74f, 0.63f, 0.56f), new(2.20f, 1.20f, 0.52f), new(1.05f, 1.45f), new(1.15f, 0.70f, 0.38f), 0.06f, 1.15f, 1.02f, 0.65f, new(1.00f, 0.98f, 1.04f), 1.15f, 0.85f),
        new(19 * 60, ProbeKind.RoomByLamp, new(0.67f, 0.56f, 0.52f), new(0.52f, 0.30f, 0.32f), new(1.20f, 1.35f), new(0.80f, 0.48f, 0.30f), 0.05f, 0.70f, 1.04f, 0.92f, new(1.00f, 0.98f, 1.05f), 1.13f, 0.92f),
        new(20 * 60 + 15, ProbeKind.RoomByLamp, new(0.50f, 0.43f, 0.43f), new(0.24f, 0.34f, 0.62f), new(0.55f, 1.05f), new(0.60f, 0.40f, 0.26f), 0.05f, 0.55f, 1.06f, 1.00f, new(1.00f, 0.99f, 1.05f), 1.13f, 0.95f)
    ];

    private const int Day = 24 * 60;

    public static SceneLight At(ZoneId zone, bool indoors, float minute)
    {
        var moments = indoors ? Inside : Outdoors;
        minute = ((minute % Day) + Day) % Day;
        var next = Array.FindIndex(moments, m => m.Minute > minute);
        var (from, to) = next < 0 ? (moments[^1], moments[0]) : next == 0 ? (moments[^1], moments[0]) : (moments[next - 1], moments[next]);
        var span = (to.Minute - from.Minute + Day) % Day;
        // The night is one long moment. It only turns into morning over its last hour.
        var since = (minute - from.Minute + Day) % Day;
        var turning = span > 6 * 60 ? 60f : span;
        var t = Math.Clamp((since - (span - turning)) / turning, 0f, 1f);
        t = t * t * (3f - 2f * t);

        // Nothing stands between the roof and the sky, and nothing gets into the boiler shed.
        var open = zone == ZoneId.Rooftop ? 1.12f : 1f;
        var dim = zone == ZoneId.GangHangout ? 0.80f : 1f;
        return new SceneLight
        {
            ProbeA = from.Probe,
            ProbeB = to.Probe,
            ProbeMix = t,
            Ambient = Vector3.Lerp(from.Ambient, to.Ambient, t) * dim,
            Sun = Vector3.Lerp(from.Sun, to.Sun, t) * open,
            ShadowSlope = Vector2.Lerp(from.Slope, to.Slope, t),
            Indoors = indoors,
            Haze = Vector3.Lerp(from.Haze, to.Haze, t),
            HazeDensity = Lerp(from.HazeDensity, to.HazeDensity, t),
            Shafts = Lerp(from.Shafts, to.Shafts, t),
            Exposure = Lerp(from.Exposure, to.Exposure, t),
            Lamps = Lerp(from.Lamps, to.Lamps, t),
            Shadows = Vector3.Lerp(from.Shadows, to.Shadows, t),
            Saturation = Lerp(from.Saturation, to.Saturation, t),
            Bloom = Lerp(from.Bloom, to.Bloom, t)
        };
    }

    private static float Lerp(float a, float b, float t) => a + (b - a) * t;

    /// <summary>Where on the ground the shadow of something above it falls.</summary>
    public static Vector2 ShadowOf(float x, float groundY, float height, Vector2 slope) => new(x + slope.X * height, groundY + slope.Y * height);
}

/// <summary>The settings and the arithmetic of the last steps, kept here so the shaders and the tests agree on them.</summary>
public static class PostProcess
{
    /// <summary>Frames before the sampling pattern repeats.</summary>
    public const int JitterLength = 16;
    /// <summary>How much of each new frame goes into the picture that is kept.</summary>
    public const float HistoryBlend = 0.10f;
    /// <summary>Light brighter than this blooms.</summary>
    public const float BloomThreshold = 1.15f;
    public const float BloomKnee = 0.45f;
    /// <summary>Anything slower than this, in art pixels a frame, stays perfectly sharp.</summary>
    public const float BlurFrom = 3.2f;
    /// <summary>How long the shutter is open, as part of a frame.</summary>
    public const float Shutter = 0.5f;
    public const float LongestBlur = 5f;

    /// <summary>Where in its pixel a frame samples, from -0.5 to 0.5 each way. Points of a Halton sequence spread out evenly.</summary>
    public static Vector2 Jitter(int frame)
    {
        var i = (frame % JitterLength + JitterLength) % JitterLength + 1;
        return new Vector2(Halton(i, 2) - 0.5f, Halton(i, 3) - 0.5f);
    }

    private static float Halton(int index, int radix)
    {
        var (result, part) = (0f, 1f);
        while (index > 0)
        {
            part /= radix;
            result += part * (index % radix);
            index /= radix;
        }
        return result;
    }

    /// <summary>How many pixels something moving this fast smears over.</summary>
    public static float BlurLength(float pixelsPerFrame) => Math.Clamp((pixelsPerFrame - BlurFrom) * Shutter, 0f, LongestBlur);

    /// <summary>The ACES filmic curve in Narkowicz's fit, for one linear channel.</summary>
    public static float Aces(float x) => Math.Clamp(x * (2.51f * x + 0.03f) / (x * (2.43f * x + 0.59f) + 0.14f), 0f, 1f);

    /// <summary>How much of a colour this bright goes into the bloom. It starts softly, so nothing flickers over the edge.</summary>
    public static float BloomShare(float brightness)
    {
        var soft = Math.Clamp(brightness - BloomThreshold + BloomKnee, 0f, 2f * BloomKnee);
        return Math.Max(soft * soft / (4f * BloomKnee), brightness - BloomThreshold) / Math.Max(brightness, 1e-4f);
    }
}
