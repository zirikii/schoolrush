using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

public sealed class PlayHud
{
    private readonly UiSkin _skin;

    public PlayHud(UiSkin skin)
    {
        _skin = skin;
    }

    public void DrawWorldChrome(
        GameState state,
        GameSettings settings,
        RivalDialogueCue dialogue,
        RenderTarget2D world,
        int mouseX,
        int mouseY,
        string? selectedStudent,
        string? selectedFurniture,
        int? inventoryIndex,
        bool muted,
        bool menuOpen,
        bool tutorialVisible,
        int tutorialAnchorX,
        int tutorialAnchorY)
    {
        _ = world;
        DrawRaceBanner(state);
        DrawClock(state);
        DrawMeters(state, mouseX, mouseY);
        if (!menuOpen) DrawHotbar(state, settings, inventoryIndex, mouseX, mouseY);
        if (state.Phase == GamePhase.Layout && !menuOpen)
        {
            DrawLayoutToolbar(state, mouseX, mouseY, selectedFurniture);
            DrawWorldTooltip(state, mouseX, mouseY, selectedStudent, selectedFurniture);
        }
        if (tutorialVisible && !menuOpen)
            DrawTutorial(state, tutorialAnchorX, tutorialAnchorY, mouseX, mouseY);
        if (state.ToastMessage != null)
        {
            var toast = HudLayout.ToastBanner();
            _skin.ParchmentPanel(toast);
            _skin.HudText(UiSkin.Trim(state.ToastMessage, 62), toast.X + 10, toast.Y + 8, 1, UiSkin.Ink);
        }
        if (state.Phase == GamePhase.Rotation) DrawRotation(state);
        var hideDialogue = menuOpen || state.Phase is GamePhase.Exam or GamePhase.Finale;
        if (dialogue.Visible && state.Role == MultiplayerRole.Solo && !hideDialogue) DrawDialogue(state, dialogue);
        if (state.Phase == GamePhase.Exam && !menuOpen) DrawExamModal(state, mouseX, mouseY);
        if (state.Phase == GamePhase.Finale && !menuOpen) DrawFinaleModal(state, mouseX, mouseY);
        _ = muted;
    }

    public void DrawMenu(
        GameState state,
        GameMenuState menu,
        GameSettings settings,
        RenderTarget2D? world,
        int mouseX,
        int mouseY,
        string? selectedStudent)
    {
        _skin.Dim(HudLayout.DesignWidth, HudLayout.DesignHeight);
        var window = HudLayout.MenuWindow();
        _skin.Window(window);
        MenuTab? hovered = null;
        for (var i = 0; i < GameMenuState.Tabs.Length; i++)
        {
            var tab = GameMenuState.Tabs[i];
            var rect = HudLayout.MenuTab(i);
            var hover = rect.Contains(mouseX, mouseY);
            if (hover) hovered = tab;
            _skin.IconTab(rect, UiSkin.TabGlyph(tab), menu.Tab == tab, hover);
        }

        var body = HudLayout.MenuBody();
        switch (menu.Tab)
        {
            case MenuTab.Students:
                DrawStudentsTab(state, body, menu, selectedStudent);
                break;
            case MenuTab.Forecast:
                DrawForecastTab(state, body);
                break;
            case MenuTab.Layout:
                DrawLayoutTab(state, body);
                break;
            case MenuTab.Upgrades:
                DrawUpgradesTab(state, body);
                break;
            case MenuTab.Map:
                DrawMapTab(state, body, world);
                break;
            case MenuTab.Rival:
                DrawRivalTab(state, body);
                break;
            case MenuTab.Settings:
                DrawSettingsTab(settings, body, menu, mouseX, mouseY);
                break;
            case MenuTab.Help:
                DrawHelpTab(settings, body);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(menu.Tab), menu.Tab, null);
        }

        var close = HudLayout.MenuClose();
        var quit = HudLayout.MenuQuit();
        _skin.Button(close, "Close", true, close.Contains(mouseX, mouseY), false);
        _skin.Button(quit, "Title", false, quit.Contains(mouseX, mouseY), false);
        _skin.HudText("Esc / E / Tab close     LB/RB tabs     A / Enter confirm", window.X + 200, window.Bottom - 78, 1, UiSkin.Ink);

        if (hovered != null)
        {
            var idx = Array.IndexOf(GameMenuState.Tabs, hovered.Value);
            var tip = HudLayout.MenuTabTooltip(idx);
            _skin.TooltipCard(tip, true);
            _skin.HudText(GameMenuState.TabLabel(hovered.Value), tip.X + 8, tip.Y + 6, 1, UiSkin.Ink);
        }
    }

    private void DrawRaceBanner(GameState state)
    {
        var banner = HudLayout.RaceBanner();
        _skin.WoodFrame(banner);
        _skin.ParchmentPanel(banner.Inset(4));
        var local = state.LocalSide;
        var rival = local == RoomSide.Left ? RoomSide.Right : RoomSide.Left;
        var you = Engine.GetClassroomMasteryAverage(state, local);
        var them = Engine.GetClassroomMasteryAverage(state, rival);
        var rivalName = UiSkin.Trim(state.Teachers[rival].Name, 14);
        var line = $"You {you}   vs   {rivalName} {them}    {state.YearLeftWins}-{state.YearRightWins}";
        var tx = banner.CenterX - UiSkin.TextWidth(line, 1) / 2;
        _skin.HudText(line, tx, banner.Y + 10, 1, UiSkin.Ink);
    }

    private void DrawClock(GameState state)
    {
        var box = HudLayout.ClockBox();
        _skin.WoodFrame(box);
        _skin.ParchmentPanel(box.Inset(6));
        _skin.Glyph(UiGlyph.Clock, box.X + 10, box.Y + 10, 16);
        _skin.HudText($"Y{state.Year}  T{state.Term}/4  P{state.Period}/3", box.X + 30, box.Y + 12, 1, UiSkin.Ink);
        var time = state.Phase == GamePhase.Period ? $"{Math.Ceiling(state.TimeRemaining)}s" : PhaseLabel(state.Phase);
        _skin.HudText(time, box.X + 30, box.Y + 28, 2, UiSkin.Ink);
        _skin.HudText(UiSkin.Trim(state.Forecast.Title, 18), box.X + 10, box.Y + 48, 1, UiSkin.Ink);

        var gold = HudLayout.GoldChip();
        var prestige = HudLayout.PrestigeChip();
        _skin.WoodFrame(gold);
        _skin.WoodFrame(prestige);
        _skin.Glyph(UiGlyph.Coin, gold.X + 6, gold.Y + 4, 16);
        _skin.HudText(state.Teachers[state.LocalSide].Gold.ToString(), gold.X + 26, gold.Y + 6, 1, UiSkin.Cream);
        _skin.Glyph(UiGlyph.Star, prestige.X + 6, prestige.Y + 4, 16);
        _skin.HudText(state.SchoolPrestige.ToString(), prestige.X + 26, prestige.Y + 6, 1, UiSkin.Cream);
    }

    private void DrawMeters(GameState state, int mouseX, int mouseY)
    {
        var energyAvg = Engine.GetClassroomEnergyAverage(state, state.LocalSide);
        var stressAvg = Engine.GetClassroomStressAverage(state, state.LocalSide);
        var energy = HudLayout.EnergyBar();
        var stress = HudLayout.StressBar();
        _skin.Glyph(UiGlyph.Stress, HudLayout.StressIcon().X, HudLayout.StressIcon().Y, 20);
        _skin.Glyph(UiGlyph.Energy, HudLayout.EnergyIcon().X, HudLayout.EnergyIcon().Y, 20);
        _skin.VerticalMeter(stress, stressAvg / 100f, new Color(196, 84, 64));
        _skin.VerticalMeter(energy, energyAvg / 100f, new Color(72, 168, 86));
        if (stress.Contains(mouseX, mouseY) || HudLayout.StressIcon().Contains(mouseX, mouseY))
            DrawMeterTip(stress, "Stress " + stressAvg);
        if (energy.Contains(mouseX, mouseY) || HudLayout.EnergyIcon().Contains(mouseX, mouseY))
            DrawMeterTip(energy, "Energy " + energyAvg);
    }

    private void DrawMeterTip(UiRect bar, string label)
    {
        var tip = HudLayout.MeterHoverLabel(bar);
        _skin.TooltipCard(tip, false);
        _skin.HudText(label, tip.X + 6, tip.Y + 6, 1, UiSkin.Ink);
    }

    private void DrawHotbar(GameState state, GameSettings settings, int? inventoryIndex, int mouseX, int mouseY)
    {
        if (state.Phase == GamePhase.Layout)
        {
            var inv = state.Classrooms[state.LocalSide].Inventory;
            if (inv.Count == 0) return;
            var bar = HudLayout.Hotbar(inv.Count);
            _skin.WoodFrame(bar);
            for (var i = 0; i < inv.Count; i++)
            {
                var slot = HudLayout.HotbarSlotAt(bar, i);
                var hover = slot.Contains(mouseX, mouseY);
                _skin.HotbarSlot(slot, (i + 1).ToString(), inventoryIndex == i, hover);
                _skin.FurnitureIcon(inv[i], slot.X + 14, slot.Y + 8, 28);
                if (hover)
                {
                    var name = Constants.FurnitureCatalog[inv[i]].ShortName;
                    var tip = HudLayout.WorldTooltip(slot.CenterX, slot.Y - 8, name.Length * 8);
                    _skin.TooltipCard(tip, inventoryIndex == i);
                    _skin.HudText(name, tip.X + 8, tip.Y + 8, 1, UiSkin.Ink);
                }
            }
            return;
        }

        if (state.Phase != GamePhase.Period) return;
        var live = HudLayout.Hotbar(4);
        _skin.WoodFrame(live);
        var teacher = state.Teachers[state.LocalSide];
        DrawLiveSlot(live, 0, "WASD", UiGlyph.Walk, "Walk", mouseX, mouseY);
        DrawLiveSlot(live, 1, ShortKey(settings.KeyName(GameAction.Dash)), UiGlyph.Dash, "Dash", mouseX, mouseY);
        DrawLiveSlot(live, 2, ShortKey(settings.KeyName(GameAction.Interact)), UiGlyph.Help, "Help", mouseX, mouseY);
        DrawLiveSlot(live, 3, ShortKey(settings.KeyName(GameAction.PopQuiz)), UiGlyph.Quiz, teacher.PopQuizCooldown > 0 ? "Wait" : "Quiz", mouseX, mouseY);
        var dash = new UiRect(live.X + 8, live.Y - 8, live.W - 16, 5);
        _skin.HorizontalMeter(dash, Math.Max(0, 1 - teacher.DashCooldown / 2.6f), UiSkin.Confirm);
    }

    private void DrawLiveSlot(UiRect bar, int index, string key, UiGlyph glyph, string label, int mouseX, int mouseY)
    {
        var slot = HudLayout.HotbarSlotAt(bar, index);
        var hover = slot.Contains(mouseX, mouseY);
        _skin.HotbarSlot(slot, key, false, hover);
        _skin.Glyph(glyph, slot.X + 16, slot.Y + 12, 22);
        if (hover)
        {
            var tip = HudLayout.WorldTooltip(slot.CenterX, slot.Y - 8, label.Length * 8);
            _skin.TooltipCard(tip, false);
            _skin.HudText(label, tip.X + 8, tip.Y + 8, 1, UiSkin.Ink);
        }
    }

    private void DrawLayoutToolbar(GameState state, int mouseX, int mouseY, string? selectedFurniture)
    {
        var inv = state.Classrooms[state.LocalSide].Inventory.Count;
        var bar = HudLayout.LayoutToolbar(inv);
        _skin.WoodFrame(bar);
        var rotate = HudLayout.RotateButton(inv);
        var bell = HudLayout.BellButton(inv);
        _skin.Button(rotate, "Rotate", false, rotate.Contains(mouseX, mouseY), selectedFurniture != null);
        var bellLabel = state.Role == MultiplayerRole.Solo ? "Ring Bell" : state.Teachers[state.LocalSide].Ready ? "Waiting" : "Ready Up";
        _skin.Button(bell, bellLabel, true, bell.Contains(mouseX, mouseY), false);
    }

    private void DrawWorldTooltip(GameState state, int mouseX, int mouseY, string? selectedStudent, string? selectedFurniture)
    {
        string? text = null;
        if (selectedFurniture != null)
        {
            var item = state.Classrooms[state.LocalSide].Furniture.FirstOrDefault(f => f.Id == selectedFurniture);
            if (item != null) text = Constants.FurnitureCatalog[item.Type].Description;
        }
        else if (selectedStudent != null)
        {
            var stu = state.Students.FirstOrDefault(s => s.Id == selectedStudent);
            if (stu != null) text = stu.Name + ": " + Constants.Traits[stu.Trait].Tip;
        }
        if (text == null) return;
        var tip = HudLayout.WorldTooltip(mouseX, mouseY, Math.Min(48, text.Length) * 7);
        _skin.TooltipCard(tip, false);
        _skin.Wrapped(UiSkin.Trim(text, 90), tip.X + 8, tip.Y + 8, 1, UiSkin.Ink, 42);
    }

    private void DrawTutorial(GameState state, int anchorX, int anchorY, int mouseX, int mouseY)
    {
        var prompt = Simulation.TutorialPrompt(state);
        if (string.IsNullOrEmpty(prompt)) return;
        var tip = HudLayout.TutorialTooltip(anchorX, anchorY, Math.Min(42, prompt.Length) * 7);
        var fromX = tip.X > anchorX ? tip.X : tip.Right;
        var fromY = tip.CenterY;
        _skin.Arrow(fromX, fromY, anchorX, anchorY);
        _skin.TooltipCard(tip, tip.Contains(mouseX, mouseY));
        _skin.Wrapped(prompt, tip.X + 10, tip.Y + 12, 1, UiSkin.Ink, 36);
        var dismiss = HudLayout.TutorialDismiss(tip);
        _skin.HudText("x", dismiss.X + 4, dismiss.Y + 2, 1, dismiss.Contains(mouseX, mouseY) ? UiSkin.Confirm : UiSkin.Ink);
    }

    private void DrawDialogue(GameState state, RivalDialogueCue dialogue)
    {
        var box = HudLayout.DialogueBox();
        _skin.DialogueBox(box, dialogue.Opacity);
        var rival = state.LocalSide == RoomSide.Left ? state.Teachers[RoomSide.Right] : state.Teachers[RoomSide.Left];
        var row = rival.Side == RoomSide.Left ? 12 : 13;
        _skin.Portrait(row, box.X + 10, box.Y + 14, 32, 64);
        var ink = UiSkin.Ink * dialogue.Opacity;
        _skin.HudText(dialogue.Speaker, box.X + 50, box.Y + 14, 2, ink);
        _skin.Wrapped(dialogue.Line, box.X + 50, box.Y + 42, 1, ink, 42);
    }

    private void DrawRotation(GameState state)
    {
        var banner = HudLayout.RotationBanner();
        _skin.Window(banner);
        _skin.HudText("Hallway Rotation", banner.X + 24, banner.Y + 20, 2, UiSkin.Ink);
        _skin.HudText("Students carry leftover Energy and Stress across the hall.", banner.X + 24, banner.Y + 46, 1, UiSkin.Ink);
        var y = banner.Y + 68;
        foreach (var ripple in state.RotationRipples.Where(r => r.ArrivingSide == state.LocalSide).Take(4))
        {
            _skin.HudText(UiSkin.Trim(ripple.StudentName + " - " + ripple.Note, 70), banner.X + 24, y, 1, UiSkin.Ink);
            y += 16;
        }
    }

    private void DrawExamModal(GameState state, int mouseX, int mouseY)
    {
        if (state.ExamSummary == null) return;
        _skin.Dim(HudLayout.DesignWidth, HudLayout.DesignHeight, 0.45f);
        var modal = HudLayout.ExamModal();
        _skin.Window(modal);
        var revealDone = state.ExamRevealCount >= state.ExamSummary.StudentResults.Count || state.ExamRevealTimer > 2.4f;
        _skin.HudText("Exam Day", modal.X + 28, modal.Y + 22, 3, UiSkin.Ink);
        if (!revealDone)
        {
            _skin.HudText("Exam papers coming in...", modal.X + 28, modal.Y + 72, 2, UiSkin.Ink);
            return;
        }

        var revealed = Math.Max(1, state.ExamRevealCount);
        var leftShown = (int)MathF.Round(state.ExamSummary.LeftAvgScore * Math.Min(1f, revealed / (float)Math.Max(1, state.ExamSummary.StudentResults.Count)));
        var rightShown = (int)MathF.Round(state.ExamSummary.RightAvgScore * Math.Min(1f, revealed / (float)Math.Max(1, state.ExamSummary.StudentResults.Count)));
        var winner = state.ExamSummary.Winner == "tie"
            ? "It is a tie!"
            : state.Teachers[state.ExamSummary.Winner == "left" ? RoomSide.Left : RoomSide.Right].Name + " is Teacher of the Term!";
        _skin.HudText(winner, modal.X + 28, modal.Y + 64, 2, UiSkin.Ink);
        _skin.HudText($"{state.Teachers[RoomSide.Left].Name}: {leftShown}    {state.Teachers[RoomSide.Right].Name}: {rightShown}", modal.X + 28, modal.Y + 96, 2, UiSkin.Ink);
        _skin.HudText($"Honors {state.ExamSummary.LeftHonorsCount}-{state.ExamSummary.RightHonorsCount}   Prestige +{state.ExamSummary.SchoolPrestigeEarned}   Gold +{(state.LocalSide == RoomSide.Left ? state.ExamSummary.LeftGoldEarned : state.ExamSummary.RightGoldEarned)}", modal.X + 28, modal.Y + 128, 1, UiSkin.Ink);

        for (var i = 0; i < state.ExamSummary.UpgradeOptions.Count; i++)
        {
            var card = state.ExamSummary.UpgradeOptions[i];
            var rect = HudLayout.ExamCard(i);
            var selected = state.SelectedUpgradeBySide[state.LocalSide] == card.Id;
            _skin.TooltipCard(rect, selected || rect.Contains(mouseX, mouseY));
            _skin.HudText(UiSkin.Trim(card.Title, 22), rect.X + 12, rect.Y + 12, 2, UiSkin.Ink);
            _skin.HudText(card.Badge, rect.X + 12, rect.Y + 36, 1, new Color(120, 72, 40));
            _skin.Wrapped(card.Description, rect.X + 12, rect.Y + 56, 1, UiSkin.Ink, 34);
        }

        var reroll = HudLayout.ExamReroll();
        var gadget = HudLayout.ExamGadget();
        var next = HudLayout.ExamNext();
        _skin.Button(reroll, "Reroll 40g", false, reroll.Contains(mouseX, mouseY), false);
        _skin.Button(gadget, "Gadget 80g", false, gadget.Contains(mouseX, mouseY), false);
        var nextLabel = state.Term >= Constants.TermsPerYear ? "Year Finale" : "Start Term " + (state.Term + 1);
        _skin.Button(next, nextLabel, state.SelectedUpgradeBySide[state.LocalSide] != null, next.Contains(mouseX, mouseY), false);
    }

    private void DrawFinaleModal(GameState state, int mouseX, int mouseY)
    {
        _skin.Dim(HudLayout.DesignWidth, HudLayout.DesignHeight, 0.45f);
        var modal = HudLayout.FinaleModal();
        _skin.Window(modal);
        _skin.HudText("Year Finale", modal.X + 28, modal.Y + 28, 3, UiSkin.Ink);
        var yearWinner = state.YearSummary == null
            ? "Year complete."
            : state.YearSummary.Winner == "tie"
                ? "The year ends in a tie."
                : state.Teachers[state.YearSummary.Winner == "left" ? RoomSide.Left : RoomSide.Right].Name + " wins the year!";
        _skin.Wrapped(yearWinner, modal.X + 28, modal.Y + 80, 2, UiSkin.Ink, 36);
        if (state.YearSummary != null)
        {
            _skin.HudText($"Terms won {state.YearSummary.LeftWins}-{state.YearSummary.RightWins}", modal.X + 28, modal.Y + 140, 2, UiSkin.Ink);
            _skin.HudText($"Prestige {state.YearSummary.TotalPrestige}", modal.X + 28, modal.Y + 168, 1, UiSkin.Ink);
        }
        var next = HudLayout.FinaleNext();
        _skin.Button(next, "Start Year " + (state.Year + 1), true, next.Contains(mouseX, mouseY), false);
    }

    private void DrawStudentsTab(GameState state, UiRect body, GameMenuState menu, string? selectedStudent)
    {
        _skin.HudText("Students and traits", body.X, body.Y, 2, UiSkin.Ink);
        var kids = state.Students.Where(s => s.RoomSide == state.LocalSide).ToList();
        for (var i = 0; i < kids.Count; i++)
        {
            var s = kids[i];
            var y = body.Y + 32 + i * HudLayout.StudentRow;
            var focused = menu.FocusIndex == i || selectedStudent == s.Id;
            if (focused) _skin.Fill(body.X - 4, y - 2, body.W, HudLayout.StudentRow - 4, new Color(232, 236, 196));
            _skin.StudentPortrait(s.Id, body.X, y, 24, 48);
            _skin.HudText(s.Name, body.X + 32, y + 4, 2, focused ? UiSkin.Confirm : UiSkin.Ink);
            _skin.Glyph(UiSkin.TraitGlyph(s.Trait), body.X + 120, y + 6, 16);
            _skin.HudText(Constants.Traits[s.Trait].Label, body.X + 140, y + 8, 1, UiSkin.Ink);
            _skin.Glyph(UiGlyph.Energy, body.X + 280, y + 6, 14);
            _skin.MiniBar(body.X + 298, y + 10, 72, 8, s.Energy / 100f, new Color(72, 168, 86));
            _skin.Glyph(UiGlyph.Stress, body.X + 380, y + 6, 14);
            _skin.MiniBar(body.X + 398, y + 10, 72, 8, s.Stress / 100f, new Color(196, 84, 64));
            _skin.HudText(UiSkin.Trim(Constants.Traits[s.Trait].Tip, 78), body.X + 32, y + HudLayout.StudentTipOffset, 1, UiSkin.Ink);
        }
    }

    private void DrawForecastTab(GameState state, UiRect body)
    {
        _skin.HudText("Forecast and events", body.X, body.Y, 2, UiSkin.Ink);
        _skin.HudText(state.Forecast.Title, body.X, body.Y + 36, 2, UiSkin.Ink);
        _skin.Wrapped(state.Forecast.Description, body.X, body.Y + 64, 2, UiSkin.Ink, 52);
        _skin.HudText("Period goal", body.X, body.Y + 120, 2, UiSkin.Ink);
        _skin.Wrapped(state.PeriodGoal, body.X, body.Y + 148, 1, UiSkin.Ink, 70);
        if (state.ActiveEvent is { Resolved: false })
        {
            _skin.HudText("Live event: " + state.ActiveEvent.Title, body.X, body.Y + 190, 2, UiSkin.Ink);
            _skin.Wrapped(state.ActiveEvent.Description, body.X, body.Y + 218, 1, UiSkin.Ink, 70);
            _skin.HudText($"{Math.Ceiling(state.ActiveEvent.TimeRemaining)}s left", body.X, body.Y + 250, 1, UiSkin.Ink);
        }
        else
        {
            _skin.HudText("No live event right now.", body.X, body.Y + 190, 1, UiSkin.Ink);
        }
    }

    private void DrawLayoutTab(GameState state, UiRect body)
    {
        var kids = state.Students.Where(s => s.RoomSide == state.LocalSide).ToList();
        var analysis = LayoutEngine.AnalyzeClassroomLayout(state.LocalSide, state.Classrooms[state.LocalSide].Furniture, kids, state.Forecast);
        _skin.HudText("Layout synergy", body.X, body.Y, 2, UiSkin.Ink);
        _skin.HudText($"Synergy {analysis.SynergyScore}   Distraction {analysis.DistractionScore}   Net {analysis.NetScore}", body.X, body.Y + 32, 2, UiSkin.Ink);
        var y = body.Y + 68;
        foreach (var entry in analysis.Breakdown.Take(10))
        {
            _skin.HudText(UiSkin.Trim(entry.Label, 62) + $" ({(entry.Value > 0 ? "+" : "")}{entry.Value})", body.X, y, 1, UiSkin.Ink);
            y += 18;
        }
        if (analysis.Breakdown.Count == 0) _skin.HudText("No synergy lines yet. Seat kids and aim the board.", body.X, y, 1, UiSkin.Ink);
    }

    private void DrawUpgradesTab(GameState state, UiRect body)
    {
        _skin.HudText("Upgrades", body.X, body.Y, 2, UiSkin.Ink);
        var teacher = state.Teachers[state.LocalSide];
        _skin.HudText($"Gold {teacher.Gold}    Prestige {state.SchoolPrestige}", body.X, body.Y + 32, 2, UiSkin.Ink);
        _skin.HudText($"Campus cafeteria {state.CampusUpgrades.CafeteriaLevel}  library {state.CampusUpgrades.LibraryLevel}  courtyard {state.CampusUpgrades.CourtyardLevel}", body.X, body.Y + 60, 1, UiSkin.Ink);
        _skin.HudText($"Speed +{teacher.SpeedBonus:0.00}  Range +{teacher.InteractRangeBonus:0.00}  Combo +{teacher.ComboBonus:0.00}", body.X, body.Y + 82, 1, UiSkin.Ink);
        var inv = state.Classrooms[state.LocalSide].Inventory;
        _skin.HudText(inv.Count == 0 ? "No furniture waiting to place." : "Inventory: " + string.Join(", ", inv.Select(t => Constants.FurnitureCatalog[t].ShortName)), body.X, body.Y + 110, 1, UiSkin.Ink);
        if (state.ExamSummary != null)
        {
            _skin.HudText("Exam Day cards are in the centered upgrade window.", body.X, body.Y + 140, 1, UiSkin.Ink);
        }
        else
        {
            _skin.HudText("New cards arrive on Exam Day after period 3.", body.X, body.Y + 140, 1, UiSkin.Ink);
        }
    }

    private void DrawMapTab(GameState state, UiRect body, RenderTarget2D? world)
    {
        _skin.HudText("School map", body.X, body.Y, 2, UiSkin.Ink);
        if (world == null) return;
        var rival = state.LocalSide == RoomSide.Left ? RoomSide.Right : RoomSide.Left;
        var origin = Constants.RoomOrigins[rival];
        var src = new Rectangle(origin.X * 16 - 8, 0, 8 * 16 + 16, 12 * 16);
        _skin.WoodFrame(body.X, body.Y + 32, 280, 200);
        _skin.Blit(world, new Rectangle(body.X + 12, body.Y + 44, 256, 176), src);
        _skin.HudText("Rival room", body.X, body.Y + 240, 1, UiSkin.Ink);
        _skin.WoodFrame(body.X + 300, body.Y + 32, 520, 280);
        _skin.Blit(world, new Rectangle(body.X + 312, body.Y + 44, 496, 256), null);
        _skin.HudText("Full school", body.X + 300, body.Y + 320, 1, UiSkin.Ink);
    }

    private void DrawRivalTab(GameState state, UiRect body)
    {
        var rival = state.LocalSide == RoomSide.Left ? state.Teachers[RoomSide.Right] : state.Teachers[RoomSide.Left];
        _skin.HudText("Rival profile", body.X, body.Y, 2, UiSkin.Ink);
        var row = rival.Side == RoomSide.Left ? 12 : 13;
        _skin.Portrait(row, body.X, body.Y + 36, 48, 96);
        _skin.HudText(rival.Name, body.X + 64, body.Y + 40, 2, UiSkin.Ink);
        _skin.HudText(Constants.Subjects.First(s => s.Id == rival.Subject).Label, body.X + 64, body.Y + 68, 2, UiSkin.Ink);
        _skin.HudText(rival.IsAI ? "AI rival teacher" : "LAN partner", body.X + 64, body.Y + 96, 1, UiSkin.Ink);
        var rivalSide = rival.Side;
        _skin.HudText($"Mastery {Engine.GetClassroomMasteryAverage(state, rivalSide)}   Focus {Engine.GetClassroomFocusAverage(state, rivalSide)}", body.X, body.Y + 150, 2, UiSkin.Ink);
        _skin.HudText($"Hands {rival.HandsAnswered}  Wakes {rival.SleepersWoken}  Quizzes {rival.PopQuizzesUsed}", body.X, body.Y + 180, 1, UiSkin.Ink);
        _skin.Wrapped(AiRival.RivalSpeech(state), body.X, body.Y + 214, 2, UiSkin.Ink, 48);
    }

    private void DrawSettingsTab(GameSettings settings, UiRect body, GameMenuState menu, int mouseX, int mouseY)
    {
        _skin.HudText("Settings", body.X, body.Y, 2, UiSkin.Ink);
        DrawSettingRow(body, 0, menu, $"Volume  {(int)(settings.Volume * 100)}%", mouseX, mouseY, 0);
        DrawSettingRow(body, 1, menu, settings.Muted ? "Mute  On" : "Mute  Off", mouseX, mouseY, 0);
        DrawSettingRow(body, 2, menu, $"Window scale  {settings.WindowScale:0.00}x", mouseX, mouseY, 0);
        DrawSettingRow(body, 3, menu, settings.Fullscreen ? "Fullscreen  On" : "Fullscreen  Off", mouseX, mouseY, 0);
        DrawSettingRow(body, 4, menu, "Reset bindings", mouseX, mouseY, 0);
        DrawSettingRow(body, 5, menu, "Save settings", mouseX, mouseY, 0);
        for (var i = 0; i < GameSettings.BindableActions.Length; i++)
        {
            var action = GameSettings.BindableActions[i];
            var label = menu.WaitingForBind && menu.BindTarget == action
                ? GameSettings.ActionLabel(action) + "  press a key"
                : GameSettings.ActionLabel(action) + "  " + settings.KeyName(action);
            DrawSettingRow(body, 6 + i, menu, label, mouseX, mouseY, 1);
        }
    }

    private void DrawSettingRow(UiRect body, int index, GameMenuState menu, string label, int mouseX, int mouseY, int column)
    {
        var row = column == 0 ? index : index - 6;
        var x = body.X + column * (body.W / 2);
        var y = body.Y + 36 + row * 28;
        if (y > body.Bottom - 20) return;
        var rect = new UiRect(x, y, body.W / 2 - 8, 24);
        var focused = menu.FocusIndex == index || rect.Contains(mouseX, mouseY);
        _skin.HudText((focused ? "> " : "  ") + label, x, y, 1, focused ? UiSkin.Confirm : UiSkin.Ink);
    }

    private void DrawHelpTab(GameSettings settings, UiRect body)
    {
        _skin.HudText("Help", body.X, body.Y, 2, UiSkin.Ink);
        var lines = new[]
        {
            "Layout: drag furniture, click a student then a desk, Rotate, Ring Bell.",
            "Live: walk, dash, help raised hands, pop quiz.",
            "Menu: Esc, E, or Tab. Exam Day and upgrades open as a centered window.",
            $"Move {settings.KeyName(GameAction.MoveUp)}/{settings.KeyName(GameAction.MoveLeft)}/{settings.KeyName(GameAction.MoveDown)}/{settings.KeyName(GameAction.MoveRight)}",
            $"Dash {settings.KeyName(GameAction.Dash)}   Help {settings.KeyName(GameAction.Interact)}   Quiz {settings.KeyName(GameAction.PopQuiz)}",
            $"Rotate {settings.KeyName(GameAction.Rotate)}   Bell {settings.KeyName(GameAction.Bell)}   Menu {settings.KeyName(GameAction.Menu)}   Mute {settings.KeyName(GameAction.Mute)}",
            "Controller: left stick move, A help, X quiz, B dash, Start/Back menu, LB/RB tabs.",
            "LAN: Create Room shares a 4-letter code. Esc opens this menu instead of quitting."
        };
        for (var i = 0; i < lines.Length; i++)
        {
            _skin.Wrapped(lines[i], body.X, body.Y + 36 + i * 36, 1, UiSkin.Ink, 78);
        }
    }

    private static string PhaseLabel(GamePhase phase) => phase switch
    {
        GamePhase.Title => "Title",
        GamePhase.Layout => "Layout",
        GamePhase.Period => "Live",
        GamePhase.Rotation => "Hallway",
        GamePhase.Exam => "Exam Day",
        GamePhase.Finale => "Finale",
        _ => throw new ArgumentOutOfRangeException(nameof(phase), phase, null)
    };

    private static string ShortKey(string key) => key switch
    {
        "LeftShift" or "RightShift" => "Sh",
        "Space" => "Spc",
        "Enter" => "Ent",
        _ => key.Length <= 4 ? key : key[..4]
    };
}
