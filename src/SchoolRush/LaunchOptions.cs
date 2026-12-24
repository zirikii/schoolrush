using System.Globalization;

namespace SchoolRush;

public sealed class LaunchOptions
{
    public float PeriodSeconds { get; init; } = 65f;
    public string? CaptureDir { get; init; }
    public bool Mute { get; init; }
    public bool HudCapture { get; init; }
    public float CaptureViewScale { get; init; } = 1f;

    public static LaunchOptions Parse(string[] args)
    {
        float period = 65f;
        string? capture = null;
        var mute = false;
        var hudCapture = false;
        var viewScale = 1f;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--period-seconds" when i + 1 < args.Length:
                    period = SchoolRush.Core.Constants.ParsePeriodSeconds(args[++i]);
                    break;
                case "--capture" when i + 1 < args.Length:
                    capture = args[++i];
                    break;
                case "--hud-capture":
                    hudCapture = true;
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
        return new LaunchOptions { PeriodSeconds = period, CaptureDir = capture, Mute = mute, HudCapture = hudCapture, CaptureViewScale = viewScale };
    }
}
