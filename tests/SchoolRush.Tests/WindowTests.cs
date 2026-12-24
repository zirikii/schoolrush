using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public sealed class WindowTests
{
    private static readonly (int W, int H)[] WindowSizes =
    [
        (1600, 960), (960, 576), (1000, 900), (1700, 600), (1333, 777),
        (1366, 768), (1920, 1080), (1920, 1200), (2560, 1440), (3440, 1440), (3840, 2160)
    ];

    [Fact]
    public void CanvasIsCentredAndFillsTheWindowOneWayWithoutStretching()
    {
        foreach (var (w, h) in WindowSizes)
        {
            var view = ScreenView.Fit(w, h);
            var canvasW = HudLayout.DesignWidth * view.Scale;
            var canvasH = HudLayout.DesignHeight * view.Scale;

            Assert.True(MathF.Abs(canvasW - w) < 0.01f || MathF.Abs(canvasH - h) < 0.01f);
            Assert.InRange(canvasW, 0, w + 0.01f);
            Assert.InRange(canvasH, 0, h + 0.01f);
            Assert.InRange(MathF.Abs(w - canvasW - view.OffsetX * 2), 0, 1.51f);
            Assert.InRange(MathF.Abs(h - canvasH - view.OffsetY * 2), 0, 1.51f);
        }
    }

    [Fact]
    public void ButtonEdgesAreClickableToTheExactPixelAtEverySize()
    {
        foreach (var (w, h) in WindowSizes)
        {
            var view = ScreenView.Fit(w, h);
            UiRect[] targets =
            [
                HudLayout.MenuTab(5), HudLayout.MenuClose(), CustomizerLayout.Preset(6),
                CustomizerLayout.Button(CustomizerButton.Done), new(0, 0, 40, 40),
                new(HudLayout.DesignWidth - 40, HudLayout.DesignHeight - 40, 40, 40)
            ];

            foreach (var target in targets)
            {
                CheckEdge(target.X, view.OffsetX, p => view.ToCanvas(p, 0).X);
                CheckEdge(target.Right, view.OffsetX, p => view.ToCanvas(p, 0).X);
                CheckEdge(target.Y, view.OffsetY, p => view.ToCanvas(0, p).Y);
                CheckEdge(target.Bottom, view.OffsetY, p => view.ToCanvas(0, p).Y);
            }

            // Walks the window pixels around one edge of a button. A pixel belongs to the side its centre is on.
            void CheckEdge(int edge, int offset, Func<int, int> toCanvas)
            {
                var onScreen = offset + edge * view.Scale;
                for (var pixel = (int)onScreen - 3; pixel <= (int)onScreen + 3; pixel++)
                {
                    var past = pixel + 0.5f - onScreen;
                    if (MathF.Abs(past) < 0.01f) continue;
                    Assert.True(past > 0f == toCanvas(pixel) >= edge, $"edge {edge}, pixel {pixel} at {w}x{h}");
                }
            }
        }
    }

    [Fact]
    public void CoveredAreaReachesEveryCornerOfTheWindow()
    {
        foreach (var (w, h) in WindowSizes)
        {
            var view = ScreenView.Fit(w, h);
            var (x0, y0) = view.ToCanvas(0, 0);
            var (x1, y1) = view.ToCanvas(w - 1, h - 1);

            Assert.True(view.Covered.Contains(x0, y0));
            Assert.True(view.Covered.Contains(x1, y1));
        }
    }

    [Fact]
    public void WorldIsEnlargedOnlyWhenArtPixelsWouldBeUneven()
    {
        Assert.Equal(1, ScreenView.Fit(1600, 960).WorldPrescale);
        Assert.Equal(1, ScreenView.Fit(2560, 1440).WorldPrescale);
        Assert.Equal(3, ScreenView.Fit(1920, 1080).WorldPrescale);
        Assert.Equal(2, ScreenView.Fit(1366, 768).WorldPrescale);
        Assert.Equal(5, ScreenView.Fit(3840, 2160).WorldPrescale);
        Assert.Equal(1, ScreenView.Fit(7680, 4320).WorldPrescale);
        Assert.Equal(5, ScreenView.Fit(7000, 4200).WorldPrescale);
    }

    [Fact]
    public void AWindowWithNoSizeStillGivesAUsableView() => Assert.True(ScreenView.Fit(0, 0).Scale > 0f);

    [Fact]
    public void WindowSizePresetsStayOnTheScreenAndGoRound()
    {
        Assert.Equal((1600, 960), WindowSizing.Step(1200, 1, 1918, 1010));
        Assert.Equal((1200, 720), WindowSizing.Step(1600, 1, 1918, 1010));
        Assert.Equal((1600, 960), WindowSizing.Step(1200, -1, 1918, 1010));
        Assert.Equal((1600, 960), WindowSizing.Step(1333, 1, 1918, 1010));
        Assert.Equal((1200, 720), WindowSizing.Step(1333, -1, 1918, 1010));

        var (w, h) = WindowSizing.Step(1000, 1, 1024, 700);
        Assert.InRange(w, 1, 1024);
        Assert.InRange(h, 1, 700);
    }

    [Fact]
    public void AWindowTooBigForTheScreenShrinksInProportion()
    {
        Assert.Equal((1200, 720), WindowSizing.FitInside(1600, 960, 1366, 720));
        Assert.Equal((1600, 960), WindowSizing.FitInside(1600, 960, 2560, 1400));
    }

    [Fact]
    public void TheWindowSizeIsRememberedOnlyOnceItHoldsStill()
    {
        var settings = new GameSettings();
        var memory = new WindowMemory(settings);

        memory.Observe(0.1f, WindowMode.Normal, 1200, 800);
        memory.Observe(0.1f, WindowMode.Normal, 1200, 800);
        Assert.Equal(1600, settings.WindowWidth);

        memory.Observe(WindowMemory.SettleSeconds, WindowMode.Normal, 1200, 800);
        Assert.Equal((1200, 800), (settings.WindowWidth, settings.WindowHeight));
    }

    [Fact]
    public void MaximizedAndFullScreenSizesDoNotReplaceTheWindowSize()
    {
        var settings = new GameSettings { WindowWidth = 1200, WindowHeight = 800 };
        var memory = new WindowMemory(settings);

        // A window being maximized reports the new size first and the new mode a moment later.
        memory.Observe(0.1f, WindowMode.Normal, 1920, 1017);
        Hold(WindowMode.Maximized, 1920, 1017);
        Assert.True(settings.Maximized);
        Hold(WindowMode.Fullscreen, 1920, 1080);
        Hold(WindowMode.Minimized, 160, 28);

        Assert.True(settings.Maximized);
        Assert.Equal((1200, 800), (settings.WindowWidth, settings.WindowHeight));

        Hold(WindowMode.Normal, 1200, 800);
        Assert.False(settings.Maximized);

        void Hold(WindowMode mode, int w, int h)
        {
            memory.Observe(0.1f, mode, w, h);
            memory.Observe(WindowMemory.SettleSeconds, mode, w, h);
        }
    }

    [Fact]
    public void HoldingTheFullScreenKeysTogglesOnce()
    {
        var shortcut = new FullscreenShortcut();
        Assert.True(shortcut.Update(f11: true, alt: false, enter: false));
        Assert.False(shortcut.Update(f11: true, alt: false, enter: false));
        Assert.False(shortcut.Update(f11: false, alt: false, enter: false));
        Assert.False(shortcut.Update(f11: false, alt: true, enter: false));
        Assert.True(shortcut.Update(f11: false, alt: true, enter: true));
        Assert.False(shortcut.Update(f11: false, alt: true, enter: true));
    }

    [Fact]
    public void EnterStaysHiddenUntilItIsReleased()
    {
        var shortcut = new FullscreenShortcut();
        shortcut.Update(f11: false, alt: true, enter: true);
        Assert.True(shortcut.HidesEnter);
        shortcut.Update(f11: false, alt: false, enter: true);
        Assert.True(shortcut.HidesEnter);
        shortcut.Update(f11: false, alt: false, enter: false);
        Assert.False(shortcut.HidesEnter);
    }

    [Fact]
    public void APlainEnterIsNotAShortcut()
    {
        var shortcut = new FullscreenShortcut();
        Assert.False(shortcut.Update(f11: false, alt: false, enter: true));
        Assert.False(shortcut.HidesEnter);
        Assert.False(shortcut.Update(f11: false, alt: true, enter: true));
        Assert.False(shortcut.HidesEnter);
    }

    [Fact]
    public void WindowSettingsSurviveARoundTrip()
    {
        var saved = new GameSettings { WindowWidth = 1333, WindowHeight = 777, Maximized = true, Fullscreen = true };
        var loaded = GameSettings.FromJson(saved.ToJson());

        Assert.Equal((1333, 777), (loaded.WindowWidth, loaded.WindowHeight));
        Assert.True(loaded.Maximized);
        Assert.True(loaded.Fullscreen);
    }

    [Fact]
    public void OlderAndDamagedWindowSettingsLoadSafely()
    {
        var older = GameSettings.FromJson("""{ "Volume": 0.5, "WindowScale": 1.25, "Fullscreen": true }""");
        Assert.Equal((1600, 960), (older.WindowWidth, older.WindowHeight));
        Assert.True(older.Fullscreen);

        var damaged = GameSettings.FromJson("""{ "WindowWidth": -5, "WindowHeight": 0 }""");
        Assert.Equal((WindowSizing.MinWidth, WindowSizing.MinHeight), (damaged.WindowWidth, damaged.WindowHeight));
    }

    [Fact]
    public void TheFullScreenKeyCannotBeBoundToAnythingElse()
    {
        var settings = new GameSettings();
        Assert.False(settings.TryBind(GameAction.Dash, "F11"));

        settings.Bindings[GameAction.Dash] = "F11";
        Assert.Equal("LeftShift", GameSettings.FromJson(settings.ToJson()).KeyName(GameAction.Dash));
    }
}
