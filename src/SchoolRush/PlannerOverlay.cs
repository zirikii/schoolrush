using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>What the player asked of the open planner that the planner can't do by itself.</summary>
public enum PlannerRequest
{
    None,
    Close,
    /// <summary>The journal, where it was left.</summary>
    Journal,
    /// <summary>The journal's page about friends.</summary>
    People,
    /// <summary>A change to who calls in the morning. The planner stays open.</summary>
    Mornings
}

/// <summary>The student planner on screen: the open book, its badge under the clock, and the keys, mouse and controller for both.</summary>
public sealed class PlannerOverlay(UiSkin skin, ContentBank art)
{
    private const float GlowSeconds = 2.4f;

    private static readonly Color RedPen = new(186, 44, 40);
    private static readonly Color GoldPen = new(164, 104, 8);
    private static readonly Color Page = new(255, 246, 222);
    private static readonly Color Card = new(247, 226, 184);
    private static readonly Color CardEdge = new(196, 152, 98);
    private static readonly Color DrySoil = new(166, 118, 76);
    private static readonly Color WetSoil = new(98, 62, 42);

    private (int Day, int Done) _lastSeen;
    private float _glowUntil;

    public PlannerRequest Update(GameState state, PlannerState planner, KeyboardState keys, KeyboardState before, GamePadState pad, GamePadState padBefore, GameSettings settings, bool clicked, Point mouse)
    {
        if (Hit(Keys.Escape) || Bound(GameAction.Planner) || Pad(Buttons.B) || Pad(Buttons.Y) || clicked && PlannerLayout.Close.Contains(mouse.X, mouse.Y)) return PlannerRequest.Close;
        if (Bound(GameAction.Menu)) return PlannerRequest.Journal;

        if (Bound(GameAction.MoveLeft) || Pad(Buttons.LeftShoulder) || Pad(Buttons.DPadLeft)) planner.StepTab(-1);
        if (Bound(GameAction.MoveRight) || Pad(Buttons.RightShoulder) || Pad(Buttons.DPadRight)) planner.StepTab(1);
        for (var i = 0; i < PlannerState.Tabs.Length; i++)
            if (Hit(Keys.D1 + i) || clicked && PlannerLayout.Tab(i).Contains(mouse.X, mouse.Y)) planner.SelectTab(PlannerState.Tabs[i]);
        var rows = StudentPlanner.RowsOn(state, state.LocalPlayerId, planner.Tab);
        if (rows == 0) return PlannerRequest.None;

        if (Bound(GameAction.MoveUp) || Pad(Buttons.DPadUp)) planner.MoveRow(-1, rows);
        if (Bound(GameAction.MoveDown) || Pad(Buttons.DPadDown)) planner.MoveRow(1, rows);
        var go = Bound(GameAction.Interact) || Pad(Buttons.A);
        planner.MoveRow(0, rows);
        for (var i = 0; clicked && i < rows; i++)
        {
            if (!(planner.Tab == PlannerTab.Hearts ? PlannerLayout.Person(i) : PlannerLayout.Task(i)).Contains(mouse.X, mouse.Y)) continue;
            planner.SelectRow(i, rows);
            go = planner.Tab == PlannerTab.Today;
        }
        if (planner.Tab == PlannerTab.Hearts)
        {
            go |= clicked && PlannerLayout.Mornings.Contains(mouse.X, mouse.Y);
            return go && MorningHelp.CanChoose(state, state.LocalPlayerId, RomanceSystem.Candidates[planner.Row]) ? PlannerRequest.Mornings : PlannerRequest.None;
        }
        if (!go) return PlannerRequest.None;
        if (StudentPlanner.PageFor(planner.Row) is not { } page) return PlannerRequest.People;
        planner.SelectTab(page, page == PlannerTab.Hearts && StudentPlanner.Reminder(state, state.LocalPlayerId) is { } about ? Array.IndexOf([.. RomanceSystem.Candidates], about.With) : 0);
        return PlannerRequest.None;

        bool Hit(Keys key) => keys.IsKeyDown(key) && before.IsKeyUp(key);
        bool Bound(GameAction action) => InputMap.Pressed(keys, before, settings, action);
        bool Pad(Buttons button) => pad.IsButtonDown(button) && padBefore.IsButtonUp(button);
    }

    /// <summary>The badge under the clock. It lights up for a moment when something on the list gets done.</summary>
    public void DrawBadge(GameState state, GameSettings settings, int mouseX, int mouseY, float time)
    {
        var badge = StudentPlanner.Badge(state, state.LocalPlayerId);
        if (_lastSeen.Day == state.Clock.DayNumber && badge.Done > _lastSeen.Done) _glowUntil = time + GlowSeconds;
        _lastSeen = (state.Clock.DayNumber, badge.Done);

        var area = HudLayout.PlannerBadge();
        skin.Window(area);
        var isOver = area.Contains(mouseX, mouseY) && StudentPlanner.CanOpen(state, state.LocalPlayerId);
        if (isOver || time < _glowUntil && (int)(time * 5f) % 2 == 0) skin.Stroke(area.Inset(3), isOver ? UiSkin.WoodLite : UiSkin.Confirm);

        var key = UiSkin.ShortKey(settings.KeyName(GameAction.Planner));
        var count = $"{badge.Done}/{badge.Total}";
        var (title, cap, tally) = (PlannerLayout.Badge.Title(area), PlannerLayout.Badge.Key(area, key), PlannerLayout.Badge.Count(area, count));
        skin.Icon(MenuIcon.Planner, PlannerLayout.Badge.Icon(area));
        skin.HudText("Planner", title.X, title.Y, 1, UiSkin.Ink);
        skin.KeyCap(cap, key, isOver);
        skin.HudText(count, tally.X, tally.Y, 1, badge.IsAllDone ? UiSkin.Confirm : UiSkin.Ink);

        Sign(0, MenuIcon.ReportCard, badge.Letter, UiSkin.Ink);
        Sign(1, MenuIcon.Garden, badge.Garden, ColorOf(badge.GardenTone));
        Sign(2, MenuIcon.MusicRoom, badge.Music, ColorOf(badge.MusicTone));

        void Sign(int index, MenuIcon icon, string text, Color color)
        {
            var at = PlannerLayout.Badge.SignText(area, index, text);
            skin.Icon(icon, PlannerLayout.Badge.Sign(area, index));
            skin.HudText(text, at.X, at.Y, 1, color);
        }
    }

    public void Draw(GameState state, PlannerState planner, GameSettings settings, int mouseX, int mouseY)
    {
        skin.Dim(0.55f);
        for (var i = 0; i < PlannerState.Tabs.Length; i++) if (PlannerState.Tabs[i] != planner.Tab) DrawTab(i);
        skin.Window(PlannerLayout.Window);
        DrawTab(Array.IndexOf(PlannerState.Tabs, planner.Tab));
        DrawPaper(PlannerLayout.LeftPage);
        DrawPaper(PlannerLayout.RightPage);
        DrawRings();
        foreach (var mark in PlannerPages.Build(state, state.LocalPlayerId, planner.Tab, planner.Row)) Draw(state, mark);
        DrawKeys(state, planner, settings);
        skin.Button(PlannerLayout.Close, "Close", false, PlannerLayout.Close.Contains(mouseX, mouseY), false, MenuIcon.Close);

        void DrawTab(int index)
        {
            var (tab, area) = (PlannerState.Tabs[index], PlannerLayout.Tab(index));
            skin.Button(area, PlannerState.Label(tab), planner.Tab == tab, area.Contains(mouseX, mouseY) || planner.Tab == tab, false, MenuIcons.For(tab));
        }
    }

    private void DrawPaper(UiRect page)
    {
        skin.Fill(page.X + 4, page.Y + 4, page.W, page.H, UiSkin.Ink * 0.25f);
        skin.Fill(page, Page);
        skin.Stroke(page, UiSkin.WoodDark);
        skin.Stroke(page.Inset(1), CardEdge);
    }

    /// <summary>The wire that holds the two pages together.</summary>
    private void DrawRings()
    {
        var (from, to) = (PlannerLayout.LeftPage.Right - 8, PlannerLayout.RightPage.X + 8);
        for (var y = PlannerLayout.LeftPage.Y + 34; y < PlannerLayout.LeftPage.Bottom - 30; y += 52)
        {
            skin.Fill(from - 3, y - 2, 8, 10, UiSkin.Ink);
            skin.Fill(to - 5, y - 2, 8, 10, UiSkin.Ink);
            skin.Fill(from, y, to - from, 6, new Color(92, 88, 96));
            skin.Fill(from, y + 1, to - from, 2, new Color(196, 194, 202));
        }
    }

    private void DrawKeys(GameState state, PlannerState planner, GameSettings settings)
    {
        var x = PlannerLayout.Keys.X + 10;
        var y = PlannerLayout.Keys.Y + 14;
        Key(settings.KeyName(GameAction.MoveLeft));
        Key(settings.KeyName(GameAction.MoveRight));
        Say("turn the page");
        if (planner.Tab == PlannerTab.Today)
        {
            Key(settings.KeyName(GameAction.MoveUp));
            Key(settings.KeyName(GameAction.MoveDown));
            Say("pick a line");
            Key(settings.KeyName(GameAction.Interact));
            Say("more about it");
        }
        if (planner.Tab == PlannerTab.Hearts)
        {
            Key(settings.KeyName(GameAction.MoveUp));
            Key(settings.KeyName(GameAction.MoveDown));
            Say("pick a person");
            if (MorningHelp.CanChoose(state, state.LocalPlayerId, RomanceSystem.Candidates[planner.Row]))
            {
                Key(settings.KeyName(GameAction.Interact));
                Say("choose mornings");
            }
        }
        Key(settings.KeyName(GameAction.Planner));
        Say("put it away");

        void Key(string name)
        {
            var text = UiSkin.Trim(name, 9);
            var area = new UiRect(x, y, UiSkin.TextWidth(text, 1), 15);
            skin.KeyCap(area, text, false);
            x = area.Right + 22;
        }

        void Say(string text)
        {
            x -= 6;
            skin.HudText(text, x, y, 1, UiSkin.WoodDark);
            x += UiSkin.TextWidth(text, 1) + 30;
        }
    }

    private void Draw(GameState state, PlannerMark mark)
    {
        var at = mark.Area;
        switch (mark)
        {
            case PanelMark { Lit: var lit }:
                skin.Fill(at, lit ? new Color(255, 236, 172) : Card);
                skin.Stroke(at, lit ? UiSkin.Confirm : CardEdge);
                if (lit) skin.Stroke(at.Inset(1), UiSkin.Confirm);
                break;
            case TextMark text:
                Write(text);
                break;
            case IconMark icon:
                skin.Icon(icon.Icon, at, icon.Faded ? Color.White * 0.4f : null);
                break;
            case BarMark bar:
                skin.ColorBar(at.X, at.Y, at.W, at.H, bar.Ratio, BarColor(bar.Ink));
                if (bar.Notch is not { } notch) break;
                var line = at.X + (int)MathF.Round(at.W * notch);
                skin.Fill(line - 2, at.Y - 4, 4, at.H + 8, UiSkin.Ink);
                skin.Fill(line - 1, at.Y - 3, 2, at.H + 6, UiSkin.Cream);
                break;
            case TickMark tick:
                DrawTick(at, tick.IsDone);
                break;
            case SubjectMark subject:
                skin.SkillIcon(ReportCardScreen.IconOf(subject.Subject), at.X, at.Y, at.W);
                break;
            case PlotMark plot:
                DrawPlot(plot);
                break;
            case PacketMark packet:
                skin.Image(art.Crops, CropArt.Packet(packet.Crop), at.X, at.Y, at.W / CropArt.CellW, packet.Faded ? Color.White * 0.45f : null);
                break;
            case GoodMark good:
                skin.Image(art.Crops, CropArt.Good(good.ItemId), at.X, at.Y, at.W / CropArt.CellW);
                break;
            case ToolMark tool:
                skin.Image(art.Crops, tool.Tool switch
                {
                    GardenTool.WateringCan => CropArt.WateringCan,
                    GardenTool.Hay => CropArt.Hay,
                    _ => throw new ArgumentOutOfRangeException(nameof(mark), tool.Tool, null)
                }, at.X, at.Y, at.W / CropArt.CellW);
                break;
            case AnimalMark animal:
                skin.Image(art.Animals, AnimalArt.Frame(new SchoolAnimal { Id = animal.AnimalId, Facing = Direction.S }, 0f).Source, at.X, at.Y, at.W / AnimalArt.Cell);
                break;
            case HeartsMark hearts:
                for (var i = 0; i < hearts.Most; i++) skin.Heart(at.X + i * HeartsMark.Step * hearts.Scale, at.Y, i < hearts.Filled, hearts.Scale, hearts.IsFriendship);
                break;
            case FaceMark face:
                skin.Face(face.Look, at.X, at.Y, at.W / WorldGeometry.ActorWidth);
                break;
            case StarsMark stars:
                var star = CozyArt.Cells["gold_star"];
                for (var i = 0; i < stars.Most; i++)
                    skin.Image(art.Cozy, new Rectangle(star.X, star.Y, star.W, star.H), at.X + i * StarsMark.Step, at.Y, 2, i < stars.Filled ? null : Color.Black * 0.22f);
                break;
            case RibbonMark ribbon:
                var cell = MusicArt.Cells[MusicArt.RibbonCell(ribbon.Medal, ribbon.Medley)];
                skin.Image(art.Music, new Rectangle(cell.X, cell.Y, cell.W, cell.H), at.X, at.Y, at.W / cell.W);
                break;
            case PipsMark pips:
                for (var i = 0; i < pips.Most; i++)
                {
                    var pip = new UiRect(at.X + i * PipsMark.Step + PipsMark.Step - 14, at.Y, 14, 14);
                    skin.Fill(pip, UiSkin.WoodDark);
                    skin.Fill(pip.Inset(2), i < pips.Filled ? BarColor(PlannerInk.Gold) : Card);
                }
                break;
            case PlaqueMark:
                DrawPlaque(state, at);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(mark), mark, null);
        }
    }

    private void Write(TextMark text)
    {
        var (at, color) = (text.Area, ColorOf(text.Ink));
        var advance = TextMark.Advance(text.Type);
        switch (text.Type)
        {
            case PlannerType.Small: skin.Body(text.Text, at.X, at.Y, BodyFont.DesignPx, advance, color); break;
            case PlannerType.Note: skin.Body(text.Text, at.X, at.Y, 16, advance, color); break;
            case PlannerType.Head: skin.Body(text.Text, at.X, at.Y, 18, advance, color); break;
            case PlannerType.Title: skin.HudText(text.Text, at.X, at.Y, 2, color); break;
            case PlannerType.Huge: skin.Text(text.Text, at.X, at.Y, 4, color); break;
            default: throw new ArgumentOutOfRangeException(nameof(text), text.Type, null);
        }
    }

    private void DrawTick(UiRect box, bool isDone)
    {
        skin.Fill(box, UiSkin.WoodDark);
        skin.Fill(box.Inset(box.W > 20 ? 2 : 1), Page);
        if (!isDone) return;
        // Three small squares down and six up, whatever the size of the box.
        var unit = box.W / 8;
        for (var i = 0; i < 6; i++)
        {
            var step = i < 2 ? i : 4 - i;
            skin.Fill(box.X + (i + 1) * unit, box.Y + (3 + step) * unit, unit, unit * 2, UiSkin.Confirm);
        }
    }

    private void DrawPlot(PlotMark plot)
    {
        var at = plot.Area;
        var soil = new UiRect(at.X, at.Bottom - 26, at.W, 26);
        skin.Fill(soil, plot.IsWatered ? WetSoil : DrySoil);
        skin.Fill(soil.X, soil.Y, soil.W, 3, Color.White * 0.16f);
        skin.Fill(soil.X, soil.Bottom - 4, soil.W, 4, Color.Black * 0.22f);
        for (var i = 0; i < 5; i++) skin.Fill(soil.X + 8 + i * 15, soil.Y + 9 + i % 2 * 7, 6, 2, Color.Black * 0.18f);
        if (plot.Crop is { } crop) skin.Image(art.Crops, CropArt.Plant(crop, plot.Stage), at.X + (at.W - CropArt.CellW * 2) / 2, soil.Y + 14 - CropArt.Ground * 2, 2);
    }

    /// <summary>The same plaque that hangs in the hallway, three times as large, with the same names on it.</summary>
    private void DrawPlaque(GameState state, UiRect at)
    {
        const int scale = PlaqueMark.Scale;
        var plaque = CozyArt.Cells["honor_plaque"];
        skin.Image(art.Cozy, new Rectangle(plaque.X, plaque.Y, plaque.W, plaque.H), at.X, at.Y, scale);
        foreach (var strip in HallwayFittings.StripsOf(state))
        {
            ZoneRenderer.Engrave(strip.Text, (letter, x) => skin.Image(art.Cozy, letter, at.X + (strip.X + x) * scale, at.Y + (strip.Y + 3) * scale, scale, ZoneRenderer.Brass));
            if (strip.HasStar) skin.GoldStar(at.X + HallwayFittings.StarX * scale, at.Y + strip.Y * scale, scale);
        }
    }

    private static Color ColorOf(PlannerInk ink) => ink switch
    {
        PlannerInk.Ink => UiSkin.Ink,
        PlannerInk.Soft => new Color(112, 70, 40),
        PlannerInk.Good => new Color(38, 104, 40),
        PlannerInk.Waiting => new Color(158, 78, 10),
        PlannerInk.Bad => RedPen,
        PlannerInk.Gold => GoldPen,
        _ => throw new ArgumentOutOfRangeException(nameof(ink), ink, null)
    };

    private static Color BarColor(PlannerInk ink) => ink switch
    {
        PlannerInk.Ink or PlannerInk.Soft => new Color(150, 132, 116),
        PlannerInk.Good => new Color(92, 156, 70),
        PlannerInk.Waiting => new Color(214, 158, 54),
        PlannerInk.Bad => new Color(200, 88, 62),
        PlannerInk.Gold => new Color(236, 188, 62),
        _ => throw new ArgumentOutOfRangeException(nameof(ink), ink, null)
    };

    private static Color ColorOf(PlannerTone tone) => tone switch
    {
        PlannerTone.Quiet => UiSkin.WoodDark,
        PlannerTone.Good => ColorOf(PlannerInk.Good),
        PlannerTone.Waiting => ColorOf(PlannerInk.Waiting),
        PlannerTone.Calling => RedPen,
        _ => throw new ArgumentOutOfRangeException(nameof(tone), tone, null)
    };
}
