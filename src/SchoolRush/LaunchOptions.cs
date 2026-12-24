using System.Globalization;

namespace SchoolRush;

public sealed class LaunchOptions
{
    public string? CaptureDir { get; init; }
    public string? CaptureSlice2Dir { get; init; }
    public string? CaptureCombatDir { get; init; }
    public string? CaptureFinalDir { get; init; }
    public string? SelfCheckDir { get; init; }
    public bool Mute { get; init; }
    public float CaptureViewScale { get; init; } = 1f;

    public static LaunchOptions Parse(string[] args)
    {
        string? capture = null;
        string? captureSlice2 = null;
        string? captureCombat = null;
        string? captureFinal = null;
        string? selfCheck = null;
        var mute = false;
        var viewScale = 1f;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--capture" when i + 1 < args.Length:
                    capture = args[++i];
                    break;
                case "--capture-slice2" when i + 1 < args.Length:
                    captureSlice2 = args[++i];
                    break;
                case "--capture-combat" when i + 1 < args.Length:
                    captureCombat = args[++i];
                    break;
                case "--capture-final" when i + 1 < args.Length:
                    captureFinal = args[++i];
                    break;
                case "--self-check" when i + 1 < args.Length:
                    selfCheck = args[++i];
                    break;
                case "--view-scale" when i + 1 < args.Length:
                    if (float.TryParse(args[++i], NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
                        viewScale = Math.Clamp(parsed, 0.5f, 2f);
                    break;
                case "--mute":
                    mute = true;
                    break;
                default:
                    break;
            }
        }
        return new LaunchOptions
        {
            CaptureDir = capture,
            CaptureSlice2Dir = captureSlice2,
            CaptureCombatDir = captureCombat,
            CaptureFinalDir = captureFinal,
            SelfCheckDir = selfCheck,
            Mute = mute,
            CaptureViewScale = viewScale
        };
    }
}
