using System.Text.Json;
using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class HudLayoutTests
{
    private const int BodyDesignPx = 13;
    private const int BodyDesignAdvance = 8;

    [Fact]
    public void RpgHudWidgetsFitAndAvoidOverlapOn1600x960Canvas()
    {
        var view = HudLayout.FullView();
        Assert.Equal(1600, view.W);
        Assert.Equal(960, view.H);
        Assert.True(HudLayout.HudWidgetsFitAndAvoidOverlap(), "RPG HUD widgets must stay inside canvas without overlap");
        Assert.False(HudLayout.ClockPlaque().Overlaps(HudLayout.MoneyChip()));
        Assert.False(HudLayout.ClockPlaque().Overlaps(HudLayout.ClueChip()));
        Assert.False(HudLayout.VitalsPanel().Overlaps(HudLayout.ObjectivePin()));
    }

    [Fact]
    public void MenuTabsAndTooltipsStayClearOfMenuBody()
    {
        Assert.Equal(HudLayout.TabCount, GameMenuState.Tabs.Length);
        for (var i = 0; i < HudLayout.TabCount; i++)
        {
            var tab = HudLayout.MenuTab(i);
            var tip = HudLayout.MenuTabTooltip(i);
            Assert.True(tip.Bottom <= tab.Y);
            Assert.False(tip.Overlaps(HudLayout.MenuWindow()));
            Assert.False(tip.Overlaps(HudLayout.MenuBody()));
        }
    }

    [Fact]
    public void BodyFontCoversEveryWindowSizeUpTo5K()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "SchoolRush.sln"))) dir = dir.Parent;
        Assert.True(dir != null, "repository root not found");
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir!.FullName, "src", "SchoolRush", "Content", "body-font.json")));
        var sizes = doc.RootElement.GetProperty("sizes").EnumerateArray()
            .ToDictionary(s => s.GetProperty("px").GetInt32(), s => s.GetProperty("advance").GetInt32());

        var smallest = ScreenView.Fit(WindowSizing.MinWidth, WindowSizing.MinHeight).Scale;
        var largest = ScreenView.Fit(5120, 2880).Scale;
        for (var step = smallest; step <= largest; step += 0.05f)
        {
            var px = (int)MathF.Round(BodyDesignPx * step);
            Assert.True(sizes.ContainsKey(px), $"no {px}px body font for window scale {step}");
            Assert.True(sizes[px] <= MathF.Round(BodyDesignAdvance * step) + 1);
        }
    }

    [Fact]
    public void SettingsKeybindingPersistenceRoundTrip()
    {
        var s = new GameSettings();
        Assert.True(s.TryBind(GameAction.Interact, "F"));
        Assert.Equal("F", s.KeyName(GameAction.Interact));

        var loaded = GameSettings.FromJson(s.ToJson());
        Assert.Equal("F", loaded.KeyName(GameAction.Interact));
    }
}
