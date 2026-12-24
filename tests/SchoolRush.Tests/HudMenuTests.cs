using System.Text.Json;
using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class HudMenuTests
{
    private const int BodyDesignPx = 13;
    private const int BodyDesignAdvance = 8;

    [Fact]
    public void BodyFontHasANativeSizeForEveryWindowScale()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "SchoolRush.sln"))) dir = dir.Parent;
        Assert.True(dir != null, "repository root not found");
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir!.FullName, "src", "SchoolRush", "Content", "body-font.json")));
        var sizes = doc.RootElement.GetProperty("sizes").EnumerateArray()
            .ToDictionary(s => s.GetProperty("px").GetInt32(), s => s.GetProperty("advance").GetInt32());
        // 0.625 covers fitting the window onto a 1280x720 display.
        foreach (var step in GameSettings.ScaleSteps.Append(0.625f))
        {
            var px = (int)MathF.Round(BodyDesignPx * step);
            Assert.True(sizes.ContainsKey(px), $"no {px}px body font for window scale {step}");
            Assert.True(sizes[px] <= MathF.Round(BodyDesignAdvance * step) + 1, $"{px}px glyphs overflow the {step}x text pitch");
        }
        Assert.True(BodyDesignPx >= 12, "HUD body text must stay at least 12px on the 1600x960 canvas");
    }

    [Fact]
    public void FullScreenViewCoversTheDesignCanvas()
    {
        var view = HudLayout.FullView();
        Assert.Equal(0, view.X);
        Assert.Equal(0, view.Y);
        Assert.Equal(HudLayout.DesignWidth, view.W);
        Assert.Equal(HudLayout.DesignHeight, view.H);
        Assert.True(HudLayout.HudWidgetsFitAndAvoidOverlap());
        Assert.False(HudLayout.ClockBox().Overlaps(HudLayout.GoldChip()));
        Assert.False(HudLayout.ToastBanner().Overlaps(HudLayout.ClockBox()));
        Assert.False(HudLayout.ToastBanner().Overlaps(HudLayout.RaceBanner()));
        Assert.True(HudLayout.ClockBox().W <= 200);
        Assert.True(HudLayout.ClockBox().H <= 72);
        Assert.True(HudLayout.GoldChip().Y >= HudLayout.ClockBox().Bottom);
        Assert.Equal(HudLayout.SafeInset, HudLayout.DialogueBox().X);
        Assert.False(HudLayout.DialogueBox().Overlaps(HudLayout.PlayerRoomFocus()));
        Assert.False(HudLayout.DialogueBox().Overlaps(HudLayout.Hotbar(4)));
        Assert.False(HudLayout.DialogueBox().Overlaps(HudLayout.LayoutToolbar()));
        Assert.True(HudLayout.MenuTab(0).W == HudLayout.MenuTabSize);
        Assert.True(HudLayout.MenuTab(0).Y < HudLayout.MenuWindow().Y);
        for (var i = 0; i < HudLayout.TabCount; i++)
        {
            var tabTip = HudLayout.MenuTabTooltip(i);
            Assert.True(tabTip.Bottom <= HudLayout.MenuTab(i).Y);
            Assert.False(tabTip.Overlaps(HudLayout.MenuWindow()));
            Assert.False(tabTip.Overlaps(HudLayout.MenuBody()));
            Assert.True(tabTip.Y >= HudLayout.SafeInset);
        }
        var tip = HudLayout.TutorialTooltip(400, 420, 220);
        Assert.True(tip.W <= 360 && tip.H <= 84);
        Assert.True(HudLayout.StudentTipOffset >= 22);
        Assert.True(HudLayout.StudentRow >= HudLayout.StudentTipOffset + 12);
    }

    [Fact]
    public void PlayZoomKeepsTheSameWorldFramingAtDoubleDensity()
    {
        foreach (var phase in Enum.GetValues<GamePhase>())
        {
            Assert.Equal(2, HudLayout.PlayZoom(phase));
            // One 32 px tile still covers 64 screen pixels, as 16 px at 4x did.
            Assert.Equal(64, Constants.TileSize * HudLayout.PlayZoom(phase));
        }
    }

    [Fact]
    public void MenuOpensOnStudentsAndCyclesTabs()
    {
        var menu = new GameMenuState();
        Assert.False(menu.Open);
        menu.Show();
        Assert.True(menu.Open);
        Assert.Equal(MenuTab.Students, menu.Tab);
        Assert.Equal(0, menu.FocusIndex);
        menu.NextTab();
        Assert.Equal(MenuTab.Forecast, menu.Tab);
        menu.PrevTab();
        menu.PrevTab();
        Assert.Equal(MenuTab.Help, menu.Tab);
        menu.Close();
        Assert.False(menu.Open);
    }

    [Fact]
    public void MenuFocusWrapsInsideTheCurrentTab()
    {
        var menu = new GameMenuState();
        menu.Show(MenuTab.Settings);
        menu.MoveFocus(-1, 4);
        Assert.Equal(3, menu.FocusIndex);
        menu.MoveFocus(1, 4);
        Assert.Equal(0, menu.FocusIndex);
        menu.SetFocus(9, 4);
        Assert.Equal(3, menu.FocusIndex);
    }

    [Fact]
    public void SettingsClampVolumeScaleAndRoundTripJson()
    {
        var settings = new GameSettings { Volume = 1.8f, WindowScale = 0.9f };
        settings.Clamp();
        Assert.Equal(1f, settings.Volume);
        Assert.Equal(1f, settings.WindowScale);
        settings.NudgeVolume(-0.3f);
        Assert.Equal(0.7f, settings.Volume, 3);
        settings.CycleScale(1);
        Assert.Equal(1.25f, settings.WindowScale);
        Assert.True(settings.TryBind(GameAction.PopQuiz, "F"));
        Assert.Equal("F", settings.KeyName(GameAction.PopQuiz));
        var loaded = GameSettings.FromJson(settings.ToJson());
        Assert.Equal(0.7f, loaded.Volume, 3);
        Assert.Equal("F", loaded.KeyName(GameAction.PopQuiz));
        Assert.Equal("W", loaded.KeyName(GameAction.MoveUp));
    }

    [Fact]
    public void RebindingSwapsConflictingKeys()
    {
        var settings = new GameSettings();
        settings.Clamp();
        Assert.True(settings.TryBind(GameAction.PopQuiz, "Space"));
        Assert.Equal("Space", settings.KeyName(GameAction.PopQuiz));
        Assert.Equal("Q", settings.KeyName(GameAction.Interact));
    }

    [Fact]
    public void RivalDialogueAppearsThenFades()
    {
        var cue = new RivalDialogueCue();
        cue.Tick(0.1f, "Prof. Barnaby", "Close race.");
        Assert.True(cue.Visible);
        Assert.Equal(1f, cue.Opacity);
        cue.Tick(RivalDialogueCue.HoldSeconds + 0.4f, "Prof. Barnaby", "Close race.");
        Assert.True(cue.Opacity < 1f);
        cue.Tick(RivalDialogueCue.FadeSeconds + 0.2f, "Prof. Barnaby", "Close race.");
        Assert.False(cue.Visible);
        cue.Tick(0.1f, "Prof. Barnaby", "Hallway rush.");
        Assert.True(cue.Visible);
        cue.Dismiss();
        Assert.False(cue.Visible);
    }

    [Fact]
    public void ClassroomEnergyAndStressAveragesMatchRoster()
    {
        var state = Engine.CreateInitialGameState(new CreateGameOptions
        {
            PlayerName = "Ms. Harper",
            PlayerSubject = SubjectId.Math,
            ConnectionMode = ConnectionMode.Solo,
            Role = MultiplayerRole.Solo
        });
        var kids = state.Students.Where(s => s.RoomSide == RoomSide.Left).ToList();
        Assert.Equal((int)MathF.Round(kids.Average(s => s.Energy)), Engine.GetClassroomEnergyAverage(state, RoomSide.Left));
        Assert.Equal((int)MathF.Round(kids.Average(s => s.Stress)), Engine.GetClassroomStressAverage(state, RoomSide.Left));
    }

    [Fact]
    public void TutorialNoLongerPointsAtTheSidebar()
    {
        var state = Engine.CreateInitialGameState(new CreateGameOptions
        {
            PlayerName = "Ms. Harper",
            PlayerSubject = SubjectId.Math,
            ConnectionMode = ConnectionMode.Solo,
            Role = MultiplayerRole.Solo
        });
        state.TutorialStep = 4;
        var prompt = Simulation.TutorialPrompt(state);
        Assert.DoesNotContain("sidebar", prompt, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("banner", prompt, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TutorialHintPointsAtTheCurrentStepTarget()
    {
        var state = Engine.CreateInitialGameState(new CreateGameOptions
        {
            PlayerName = "Ms. Harper",
            PlayerSubject = SubjectId.Math,
            ConnectionMode = ConnectionMode.Solo,
            Role = MultiplayerRole.Solo
        });
        Assert.Equal(TutorialTarget.Chatterbox, TutorialHint.TargetFor(state));
        Assert.False(string.IsNullOrEmpty(TutorialHint.ChatterboxId(state)));
        state.TutorialStep = 2;
        Assert.Equal(TutorialTarget.Bell, TutorialHint.TargetFor(state));
        state.TutorialStep = 4;
        Assert.Equal(TutorialTarget.RaceBanner, TutorialHint.TargetFor(state));
        state.TutorialActive = false;
        Assert.Null(TutorialHint.TargetFor(state));
    }
}
