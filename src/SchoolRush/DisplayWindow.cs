using Microsoft.Xna.Framework;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// Owns the size and mode of the game window. Full screen is a borderless window at the desktop resolution,
/// so switching is quick and Alt+Tab behaves.
/// </summary>
public sealed class DisplayWindow
{
    /// <summary>Room for a title bar before the real one can be measured.</summary>
    private const int TitleBarGuess = 40;

    private readonly GameWindow _window;
    private readonly GraphicsDeviceManager _graphics;
    private readonly GameSettings _settings;
    private readonly WindowMemory _memory;
    private readonly bool _fixedSize;
    private bool _shown;

    /// <param name="fixedSize">Set for screenshot runs, which ignore the player's own window settings.</param>
    public DisplayWindow(GameWindow window, GraphicsDeviceManager graphics, GameSettings settings, (int W, int H)? fixedSize)
    {
        _window = window;
        _graphics = graphics;
        _settings = settings;
        _memory = new WindowMemory(settings);
        _fixedSize = fixedSize != null;

        var free = UsableBounds(display: 0);
        SetPreferredSize(fixedSize ?? WindowSizing.FitInside(settings.WindowWidth, settings.WindowHeight, free.W, free.H - TitleBarGuess));
        if (_fixedSize) return;
        _window.AllowUserResizing = true;
        _graphics.HardwareModeSwitch = false;
        _graphics.IsFullScreen = settings.Fullscreen;
    }

    public ScreenView View
    {
        get
        {
            var screen = _graphics.GraphicsDevice.PresentationParameters;
            return ScreenView.Fit(screen.BackBufferWidth, screen.BackBufferHeight);
        }
    }

    public void Update(float dt)
    {
        if (_fixedSize) return;
        var flags = SdlNative.GetFlags(_window.Handle);
        if (!_shown)
        {
            if (!flags.HasFlag(SdlNative.WindowFlags.Shown)) return;
            _shown = true;
            SdlNative.SetMinimumSize(_window.Handle, WindowSizing.MinWidth, WindowSizing.MinHeight);
            if (_settings is { Maximized: true, Fullscreen: false }) SdlNative.Maximize(_window.Handle);
        }

        var mode = _settings.Fullscreen ? WindowMode.Fullscreen
            : flags.HasFlag(SdlNative.WindowFlags.Minimized) ? WindowMode.Minimized
            : flags.HasFlag(SdlNative.WindowFlags.Maximized) ? WindowMode.Maximized
            : WindowMode.Normal;
        _memory.Observe(dt, mode, _window.ClientBounds.Width, _window.ClientBounds.Height);
    }

    public void ToggleFullscreen()
    {
        if (_fixedSize) return;
        _settings.Fullscreen = !_settings.Fullscreen;
        if (_settings.Fullscreen)
        {
            // MonoGame sets the size again on the way back, which a window that is still maximized would mishandle.
            _settings.Maximized = LeaveMaximized();
            _graphics.IsFullScreen = true;
            _graphics.ApplyChanges();
            return;
        }

        SetPreferredSize(FitOnDisplay(_settings.WindowWidth, _settings.WindowHeight));
        _graphics.IsFullScreen = false;
        _graphics.ApplyChanges();
        if (_settings.Maximized) SdlNative.Maximize(_window.Handle);
    }

    /// <summary>Moves to the next preset window size. In full screen this is the size to come back to.</summary>
    public void StepSize(int direction)
    {
        if (_fixedSize) return;
        var room = WindowRoom();
        (_settings.WindowWidth, _settings.WindowHeight) = WindowSizing.Step(_settings.WindowWidth, direction, room.W, room.H);
        if (_settings.Fullscreen)
        {
            _settings.Maximized = false;
            return;
        }

        LeaveMaximized();
        _settings.Maximized = false;
        SetPreferredSize((_settings.WindowWidth, _settings.WindowHeight));
        _graphics.ApplyChanges();
        _window.Position = new Point(room.X + (room.W - _settings.WindowWidth) / 2, room.Y + (room.H - _settings.WindowHeight) / 2);
    }

    private bool LeaveMaximized()
    {
        if (!SdlNative.GetFlags(_window.Handle).HasFlag(SdlNative.WindowFlags.Maximized)) return false;
        SdlNative.Restore(_window.Handle);
        return true;
    }

    private (int W, int H) FitOnDisplay(int w, int h)
    {
        var room = WindowRoom();
        return WindowSizing.FitInside(w, h, room.W, room.H);
    }

    /// <summary>Where the inside of a window can go on its display without covering the taskbar or losing its title bar.</summary>
    private SdlNative.Rect WindowRoom()
    {
        var free = UsableBounds(SdlNative.GetDisplayIndex(_window.Handle));
        if (_settings.Fullscreen || SdlNative.GetBorders(_window.Handle, out var top, out var left, out var bottom, out var right) != 0 || top == 0)
            (top, left, bottom, right) = (TitleBarGuess, 0, 0, 0);
        return new SdlNative.Rect { X = free.X + left, Y = free.Y + top, W = free.W - left - right, H = free.H - top - bottom };
    }

    private static SdlNative.Rect UsableBounds(int display) =>
        SdlNative.GetUsableBounds(Math.Max(0, display), out var rect) == 0 && rect is { W: > 0, H: > 0 }
            ? rect
            : new SdlNative.Rect { W = HudLayout.DesignWidth, H = HudLayout.DesignHeight + TitleBarGuess };

    private void SetPreferredSize((int W, int H) size)
    {
        _graphics.PreferredBackBufferWidth = size.W;
        _graphics.PreferredBackBufferHeight = size.H;
    }
}
