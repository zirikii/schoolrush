namespace SchoolRush.Core;

/// <summary>Sizes, in screen pixels, for the inside of the game window.</summary>
public static class WindowSizing
{
    /// <summary>Below this the body text has no legible size left.</summary>
    public const int MinWidth = 960;
    public const int MinHeight = 576;

    private static readonly float[] ScaleSteps = [0.75f, 1f, 1.25f, 1.5f, 2f, 2.5f];

    /// <summary>Shrinks a size to the space available, keeping its shape.</summary>
    public static (int W, int H) FitInside(int w, int h, int maxW, int maxH)
    {
        var shrink = Math.Min(1f, Math.Min(maxW / (float)w, maxH / (float)h));
        return ((int)(w * shrink), (int)(h * shrink));
    }

    /// <summary>The next preset wider or narrower than the current window, going round at the ends.</summary>
    public static (int W, int H) Step(int currentW, int direction, int maxW, int maxH)
    {
        var sizes = Presets(maxW, maxH);
        return direction >= 0
            ? sizes.Find(s => s.W > currentW) is { W: > 0 } wider ? wider : sizes[0]
            : sizes.FindLast(s => s.W < currentW) is { W: > 0 } narrower ? narrower : sizes[^1];
    }

    private static List<(int W, int H)> Presets(int maxW, int maxH)
    {
        var sizes = ScaleSteps
            .Select(s => (W: (int)(HudLayout.DesignWidth * s), H: (int)(HudLayout.DesignHeight * s)))
            .Where(s => s.W <= maxW && s.H <= maxH)
            .ToList();
        if (sizes.Count == 0) sizes.Add(FitInside(HudLayout.DesignWidth, HudLayout.DesignHeight, maxW, maxH));
        return sizes;
    }
}

public enum WindowMode { Normal, Maximized, Fullscreen, Minimized }

/// <summary>
/// Notes the size the player leaves the window at, so the next launch can restore it. A size only counts once
/// it has held still, because a window that is being maximized reports its new size before its new mode.
/// </summary>
public sealed class WindowMemory(GameSettings settings)
{
    public const float SettleSeconds = 0.4f;

    private (WindowMode Mode, int W, int H) _seen;
    private float _held;

    public void Observe(float dt, WindowMode mode, int w, int h)
    {
        if (_seen != (mode, w, h))
        {
            _seen = (mode, w, h);
            _held = 0f;
            return;
        }
        _held += dt;
        if (_held < SettleSeconds) return;

        switch (mode)
        {
            case WindowMode.Normal:
                settings.Maximized = false;
                settings.WindowWidth = w;
                settings.WindowHeight = h;
                break;
            case WindowMode.Maximized:
                settings.Maximized = true;
                break;
            case WindowMode.Fullscreen:
            case WindowMode.Minimized:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(mode), mode, null);
        }
    }
}

/// <summary>Spots the full screen key (F11, or its stand-in on a Mac) and Alt+Enter, and says when the game must not also see that Enter.</summary>
public sealed class FullscreenShortcut
{
    private bool _wasDown;
    private bool _enterWasDown;

    /// <summary>True from the chord until Enter is let go, even if Alt is let go first.</summary>
    public bool HidesEnter { get; private set; }

    /// <summary>Call once a frame. Returns true on the frame the shortcut goes down.</summary>
    public bool Update(bool f11, bool alt, bool enter)
    {
        // Enter pressed on its own and then joined by Alt is still an ordinary Enter.
        var chord = enter && (HidesEnter || alt && !_enterWasDown);
        _enterWasDown = enter;
        HidesEnter = chord;
        var down = f11 || chord;
        var pressed = down && !_wasDown;
        _wasDown = down;
        return pressed;
    }
}
