using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// The character customizer window. It edits a <see cref="CustomizerState"/> and reports when the player is done,
/// so the title screen and the wardrobe share it.
/// </summary>
public sealed class CustomizerScreen : IDisposable
{
    private const int MaxThumbs = 16;
    private static readonly AppearanceTab[] Tabs = Enum.GetValues<AppearanceTab>();
    private static readonly CustomizerButton[] Buttons = Enum.GetValues<CustomizerButton>();
    private static readonly Color FocusBand = new(255, 240, 188);
    private static readonly Color ThumbBack = new(226, 186, 132);

    private readonly UiSkin _skin;
    private readonly ContentBank _art;
    private readonly PlayerSprites _players;
    private readonly Random _rng = new();

    private readonly Texture2D _thumbs;
    private readonly uint[] _thumbPixels = new uint[MaxThumbs * PlayerSpriteCompositor.CellWidth * PlayerSpriteCompositor.CellHeight];
    private (PlayerAppearance Look, AppearanceTab Tab)? _thumbsShow;
    private readonly Texture2D _presets;

    public CustomizerScreen(GraphicsDevice device, ContentBank art, UiSkin skin, PlayerSprites players)
    {
        _art = art;
        _skin = skin;
        _players = players;
        _thumbs = new Texture2D(device, MaxThumbs * PlayerSpriteCompositor.CellWidth, PlayerSpriteCompositor.CellHeight);

        var count = AppearanceCatalog.Presets.Count;
        var pixels = new uint[count * PlayerSpriteCompositor.CellWidth * PlayerSpriteCompositor.CellHeight];
        for (var i = 0; i < count; i++)
            PlayerSpriteCompositor.ComposePose(art.PlayerLayers, AppearanceCatalog.Presets[i].Look, PlayerPose.Front, pixels, count, i);
        _presets = new Texture2D(device, count * PlayerSpriteCompositor.CellWidth, PlayerSpriteCompositor.CellHeight);
        _presets.SetData(pixels);
    }

    /// <summary>Returns <see cref="AppearanceAction.Confirm"/> or <see cref="AppearanceAction.Cancel"/> once the player leaves, else null.</summary>
    public AppearanceAction? Update(CustomizerState draft, KeyboardState keys, KeyboardState prevKeys, bool clicked, Point mouse, List<SimSoundEvent> events)
    {
        if (clicked)
        {
            var overAlias = CustomizerLayout.AliasBox.Contains(mouse.X, mouse.Y);
            if (overAlias) draft.BeginAlias();
            else draft.EndAlias(keep: true);
            if (!overAlias) return Click(draft, mouse, events);
        }
        if (draft.EditingAlias)
        {
            TypeAlias(draft, keys, prevKeys);
            return null;
        }
        return PressKeys(draft, keys, prevKeys, events);
    }

    private static void TypeAlias(CustomizerState draft, KeyboardState keys, KeyboardState prevKeys)
    {
        if (Pressed(keys, prevKeys, Keys.Escape)) draft.EndAlias(keep: false);
        else if (Pressed(keys, prevKeys, Keys.Enter) || Pressed(keys, prevKeys, Keys.Tab)) draft.EndAlias(keep: true);
        else if (Pressed(keys, prevKeys, Keys.Back)) draft.EraseAlias();
        else foreach (var c in InputMap.TypedChars(keys, prevKeys)) draft.TypeAlias(c);
    }

    private AppearanceAction? PressKeys(CustomizerState draft, KeyboardState keys, KeyboardState prevKeys, List<SimSoundEvent> events)
    {
        bool Hit(Keys a, Keys? b = null) => Pressed(keys, prevKeys, a) || b is { } other && Pressed(keys, prevKeys, other);

        if (Hit(Keys.Escape)) return Press(draft, CustomizerButton.Back, events);
        if (Hit(Keys.Enter)) return Press(draft, CustomizerButton.Done, events);
        if (Hit(Keys.Q)) return Press(draft, CustomizerButton.TurnLeft, events);
        if (Hit(Keys.E)) return Press(draft, CustomizerButton.TurnRight, events);
        if (Hit(Keys.Space)) return Press(draft, CustomizerButton.Walk, events);
        if (Hit(Keys.R)) return Press(draft, CustomizerButton.Random, events);
        if (Hit(Keys.X)) return Press(draft, CustomizerButton.Reset, events);
        if (Hit(Keys.Z)) return Press(draft, CustomizerButton.Undo, events);
        if (Hit(Keys.N)) { draft.BeginAlias(); return null; }

        if (Hit(Keys.Tab)) draft.StepTab(keys.IsKeyDown(Keys.LeftShift) || keys.IsKeyDown(Keys.RightShift) ? -1 : 1);
        else if (Hit(Keys.Up, Keys.W)) draft.MoveRow(-1);
        else if (Hit(Keys.Down, Keys.S)) draft.MoveRow(1);
        else if (Hit(Keys.Left, Keys.A)) draft.StepChoice(-1);
        else if (Hit(Keys.Right, Keys.D)) draft.StepChoice(1);
        else return null;
        events.Add(SimSoundEvent.DialogueAdvance);
        return null;
    }

    private AppearanceAction? Click(CustomizerState draft, Point mouse, List<SimSoundEvent> events)
    {
        foreach (var button in Buttons)
        {
            if (CustomizerLayout.Button(button).Contains(mouse.X, mouse.Y)) return Press(draft, button, events);
        }
        foreach (var tab in Tabs)
        {
            if (!CustomizerLayout.Tab(tab).Contains(mouse.X, mouse.Y)) continue;
            draft.SelectTab(tab);
            events.Add(SimSoundEvent.DialogueAdvance);
            return null;
        }
        if (ChoiceAt(draft.Tab, mouse.X, mouse.Y) is { } choice)
        {
            draft.Choose(choice.Row, choice.Index);
            events.Add(SimSoundEvent.DialogueAdvance);
        }
        else if (PresetAt(mouse.X, mouse.Y) is { } preset)
        {
            draft.ApplyPreset(preset);
            events.Add(SimSoundEvent.DialogueAdvance);
        }
        return null;
    }

    private AppearanceAction? Press(CustomizerState draft, CustomizerButton button, List<SimSoundEvent> events)
    {
        events.Add(SimSoundEvent.DialogueAdvance);
        switch (button)
        {
            case CustomizerButton.TurnLeft: draft.Turn(-1); return null;
            case CustomizerButton.TurnRight: draft.Turn(1); return null;
            case CustomizerButton.Walk: draft.ToggleWalk(); return null;
            case CustomizerButton.Random: draft.Randomize(_rng); return null;
            case CustomizerButton.Reset: draft.Reset(); return null;
            case CustomizerButton.Undo: draft.Undo(); return null;
            case CustomizerButton.Back: return AppearanceAction.Cancel;
            case CustomizerButton.Done: return AppearanceAction.Confirm;
            default: throw new ArgumentOutOfRangeException(nameof(button), button, null);
        }
    }

    private static (int Row, int Index)? ChoiceAt(AppearanceTab tab, int x, int y)
    {
        var options = CustomizerState.OptionsIn(tab);
        for (var row = 0; row < options.Count; row++)
        {
            for (var i = 0; i < options[row].Names.Count; i++)
            {
                if (CustomizerLayout.Choice(tab, row, i).Contains(x, y)) return (row, i);
            }
        }
        return null;
    }

    private static int? PresetAt(int x, int y)
    {
        for (var i = 0; i < AppearanceCatalog.Presets.Count; i++)
        {
            if (CustomizerLayout.Preset(i).Contains(x, y)) return i;
        }
        return null;
    }

    /// <summary>Draws the window. The opening scene shows it as the student ID form, which cannot be backed out of but can be left as it is.</summary>
    public void Draw(CustomizerState draft, int mx, int my, float time, bool asForm = false)
    {
        _skin.Dim(0.6f);
        var window = CustomizerLayout.Window;
        _skin.Window(window);
        _skin.HudText(asForm ? "Willow Creek Boarding High: Student ID Form" : "Student Wardrobe", window.X + 32, window.Y + 24, 2, UiSkin.Ink);

        DrawPreview(draft, mx, my, time);
        DrawOptions(draft, mx, my);
        DrawPresets(draft, mx, my);
        foreach (var button in Buttons) DrawButton(draft, button, mx, my, asForm);

        const string help = "Arrows or WASD choose   Tab next page";
        _skin.HudText(help, 710, CustomizerLayout.Button(CustomizerButton.Undo).Y + 15, 1, UiSkin.WoodDark);
    }

    private void DrawPreview(CustomizerState draft, int mx, int my, float time)
    {
        var panel = CustomizerLayout.PreviewPanel;
        _skin.ParchmentPanel(panel);

        var box = CustomizerLayout.AliasBox;
        _skin.HudText(draft.EditingAlias ? "Alias: Enter to keep, Esc to undo" : "Alias on your student ID [N]", box.X + 2, panel.Y + 12, 1, UiSkin.WoodDark);
        _skin.Fill(box, draft.EditingAlias || box.Contains(mx, my) ? UiSkin.Cream : FocusBand);
        _skin.Stroke(box, draft.EditingAlias ? UiSkin.Confirm : UiSkin.WoodMid);
        _skin.HudText(draft.Alias + (draft.EditingAlias && (int)(time * 2.5f) % 2 == 0 ? "_" : ""), box.X + 12, box.Y + 9, 2, UiSkin.Ink);

        var body = CustomizerLayout.Character;
        _skin.Fill(body.X + 48, body.Bottom - 40, body.W - 96, 32, UiSkin.WoodDark * 0.25f);
        _players.Wear(PlayerSprites.DraftSlot, draft.Look);
        var frame = draft.Walking ? 2 + (int)(time * 7f) % 4 : (int)(time * 1.5f) % 2;
        _skin.Player(_players.Sheet(PlayerSprites.DraftSlot), draft.Facing, frame, body.X, body.Y, body.W, body.H);
    }

    private void DrawOptions(CustomizerState draft, int mx, int my)
    {
        foreach (var tab in Tabs)
        {
            var r = CustomizerLayout.Tab(tab);
            _skin.Button(r, tab.ToString(), draft.Tab == tab, r.Contains(mx, my), draft.Tab == tab);
        }
        _skin.ParchmentPanel(CustomizerLayout.OptionsPanel);
        PaintThumbs(draft);

        var options = draft.TabOptions;
        var hover = ChoiceAt(draft.Tab, mx, my);
        var thumb = 0;
        for (var row = 0; row < options.Count; row++)
        {
            var option = options[row];
            var area = CustomizerLayout.Row(draft.Tab, row);
            if (draft.Row == row) DrawFocus(area);

            var picked = option.Get(draft.Look);
            var hovered = hover is { } h && h.Row == row ? h.Index : (int?)null;
            _skin.HudText(option.Label, area.X + 12, area.Y + 4, 1, UiSkin.WoodDark);
            _skin.HudText(option.Names[hovered ?? picked], area.X + 150, area.Y + 4, 1, hovered == null || hovered == picked ? UiSkin.Ink : UiSkin.Confirm);

            for (var i = 0; i < option.Names.Count; i++)
            {
                var r = CustomizerLayout.Choice(draft.Tab, row, i);
                if (option.Swatch is { } swatch) DrawSwatch(r, swatch(i), option.Lines?.Invoke(i));
                else
                {
                    _skin.Fill(r, ThumbBack);
                    _skin.Image(_thumbs, new Rectangle(thumb++ * PlayerSpriteCompositor.CellWidth, option.Thumbnail.Top, PlayerSpriteCompositor.CellWidth, HudLayout.FaceRows),
                        r.X + 6, r.Y + 2, CustomizerLayout.ThumbScale);
                }
                DrawChoiceEdge(r, i == picked, i == hovered);
            }
        }
    }

    private void DrawPresets(CustomizerState draft, int mx, int my)
    {
        var panel = CustomizerLayout.PresetsPanel;
        _skin.ParchmentPanel(panel);
        if (draft.OnPresets) DrawFocus(panel.Inset(6));
        _skin.HudText("Style Presets", panel.X + 20, panel.Y + 10, 1, UiSkin.WoodDark);

        var hovered = PresetAt(mx, my);
        for (var i = 0; i < AppearanceCatalog.Presets.Count; i++)
        {
            var r = CustomizerLayout.Preset(i);
            _skin.Fill(r, ThumbBack);
            _skin.Image(_presets, new Rectangle(i * PlayerSpriteCompositor.CellWidth, 1, PlayerSpriteCompositor.CellWidth, 46), r.CenterX - 32, r.Y + 2, CustomizerLayout.ThumbScale);
            _skin.Fill(r.X, r.Bottom - 38, r.W, 38, UiSkin.Cream);
            var words = AppearanceCatalog.Presets[i].Name.Split(' ');
            for (var line = 0; line < words.Length; line++)
                _skin.HudText(words[line], r.CenterX - UiSkin.TextWidth(words[line], 1) / 2, r.Bottom - 35 + line * 16, 1, UiSkin.Ink);
            DrawChoiceEdge(r, i == draft.PresetIndex, i == hovered);
        }
    }

    private void DrawButton(CustomizerState draft, CustomizerButton button, int mx, int my, bool asForm)
    {
        var r = CustomizerLayout.Button(button);
        var hover = r.Contains(mx, my);
        switch (button)
        {
            case CustomizerButton.TurnLeft: _skin.Button(r, "<Q", false, hover, false); return;
            case CustomizerButton.TurnRight: _skin.Button(r, "E>", false, hover, false); return;
            case CustomizerButton.Walk: _skin.Button(r, draft.Walking ? "Stand" : "Walk", false, hover, false); return;
            case CustomizerButton.Random: _skin.Button(r, "Random [R]", false, hover, false); return;
            case CustomizerButton.Reset: _skin.Button(r, "Reset [X]", false, hover, false); return;
            case CustomizerButton.Undo: _skin.Button(r, "Undo [Z]", false, hover && draft.CanUndo, false); return;
            case CustomizerButton.Back: _skin.DangerButton(r, asForm ? "Skip [Esc]" : "Back [Esc]", hover); return;
            case CustomizerButton.Done: _skin.Button(r, "Done", true, hover, false); return;
            default: throw new ArgumentOutOfRangeException(nameof(button), button, null);
        }
    }

    private void DrawFocus(UiRect r)
    {
        _skin.Fill(r, FocusBand);
        _skin.Fill(r.X, r.Y, 4, r.H, UiSkin.Confirm);
    }

    private void DrawSwatch(UiRect r, ColorRamp ramp, ColorRamp? lines)
    {
        _skin.Fill(r, ToColor(ramp.Midtone));
        if (lines is { } check)
        {
            for (var x = r.X + 10; x < r.Right; x += 16) _skin.Fill(x, r.Y, 4, r.H, ToColor(check.Midtone));
            for (var y = r.Y + 8; y < r.Bottom; y += 16) _skin.Fill(r.X, y, r.W, 4, ToColor(check.Midtone));
        }
        _skin.Fill(r.X, r.Y, r.W, 8, ToColor(ramp.Highlight));
        _skin.Fill(r.X, r.Bottom - 8, r.W, 8, ToColor(ramp.Shadow));
    }

    private void DrawChoiceEdge(UiRect r, bool picked, bool hovered)
    {
        _skin.Stroke(r, UiSkin.Ink);
        if (picked)
        {
            _skin.Stroke(r.Inset(-4), UiSkin.Confirm);
            _skin.Stroke(r.Inset(-2), UiSkin.Confirm);
        }
        else if (hovered) _skin.Stroke(r.Inset(-2), UiSkin.WoodLite);
    }

    /// <summary>Repaints the little pictures when the draft or the page changes. Each shows the draft with one choice swapped.</summary>
    private void PaintThumbs(CustomizerState draft)
    {
        if (_thumbsShow is { } shown && shown.Tab == draft.Tab && shown.Look == draft.Look) return;
        _thumbsShow = (draft.Look, draft.Tab);
        Array.Clear(_thumbPixels);
        var at = 0;
        foreach (var option in draft.TabOptions)
        {
            if (option.Swatch != null) continue;
            // Hairstyles are pictured bare-headed, since a beanie makes most of them look the same.
            var look = option.Key == "hair" ? draft.Look with { Accessory = Accessory.None } : draft.Look;
            for (var i = 0; i < option.Names.Count; i++)
                PlayerSpriteCompositor.ComposePose(_art.PlayerLayers, option.With(look, i), option.Thumbnail.Pose, _thumbPixels, MaxThumbs, at++);
        }
        _thumbs.SetData(_thumbPixels);
    }

    private static Color ToColor(Rgb c) => new(c.R, c.G, c.B);

    private static bool Pressed(KeyboardState keys, KeyboardState prevKeys, Keys key) => keys.IsKeyDown(key) && prevKeys.IsKeyUp(key);

    public void Dispose()
    {
        _thumbs.Dispose();
        _presets.Dispose();
    }
}
