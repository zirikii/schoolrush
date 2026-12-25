using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// Draws the playtest tools. The status and key strips keep to the 16 pixels along the top and bottom that no part of the
/// game's own HUD uses, so they never cover it.
/// </summary>
public sealed class PlaytestView(SpriteBatch batch, ContentBank art, UiSkin skin)
{
    private const int StripHeight = HudLayout.SafeInset - 1;
    private const int StripTextTop = 3;
    private const int CircleSides = 32;

    private static readonly Color Gold = new(255, 214, 102);
    private static readonly Color StripBack = new(24, 14, 10);

    private readonly Texture2D _pixel = art.Pixel;

    public void DrawStatus(IEnumerable<string> words, string? notice)
    {
        skin.Fill(0, 0, HudLayout.DesignWidth, StripHeight, StripBack * 0.85f);
        skin.Text("PLAYTEST", 8, StripTextTop, 1, Gold);
        skin.Text(string.Join("  |  ", words), 88, StripTextTop, 1, UiSkin.Cream);
        if (notice == null) return;
        var text = UiSkin.Trim(notice, 130);
        var x = HudLayout.DesignWidth - 8 - UiSkin.TextWidth(text, 1);
        skin.Fill(x - 8, 0, HudLayout.DesignWidth - x + 8, StripHeight, StripBack);
        skin.Text(text, x, StripTextTop, 1, Gold);
    }

    public void DrawKeyHints() => DrawBottomStrip(PlaytestTools.KeyHints, UiSkin.Cream * 0.85f);

    /// <summary>The script's note, the key it presses, and a pointer that shows its clicks.</summary>
    public void DrawScript(ScriptPlayer script)
    {
        DrawBottomStrip(script.Note, UiSkin.Cream);
        if (script.KeyLabel is { } key)
        {
            var width = UiSkin.TextWidth(key, 1) + 16;
            var x = HudLayout.DesignWidth - 8 - width;
            skin.Fill(x, HudLayout.DesignHeight - StripHeight, width, StripHeight, Gold);
            skin.Text(key, x + 8, HudLayout.DesignHeight - StripHeight + StripTextTop, 1, UiSkin.Ink);
        }

        var pointer = script.Mouse;
        if (script.ButtonDown) Circle(pointer.X, pointer.Y, 16f, 3f, Gold);
        for (var i = 0; i < 16; i++)
        {
            skin.Fill(pointer.X - 1, pointer.Y + i - 1, Math.Min(i, 12) + 4, 3, UiSkin.Ink);
        }
        for (var i = 1; i < 15; i++) skin.Fill(pointer.X + 1, pointer.Y + i, Math.Min(i, 11), 1, Color.White);
    }

    public void DrawMenu(MenuPage page, int mouseX, int mouseY)
    {
        skin.Dim(0.55f);
        skin.Window(PlaytestMenu.Window);
        skin.Fill(PlaytestMenu.Window.Inset(10), UiSkin.Parchment);
        foreach (var card in page.Cards) skin.ParchmentPanel(card);
        foreach (var text in page.Texts)
        {
            var heading = text.Tone == MenuTextTone.Heading;
            skin.HudText(text.Text, text.X, text.Y, heading ? 2 : 1, text.Tone switch
            {
                MenuTextTone.Heading or MenuTextTone.Body => UiSkin.Ink,
                MenuTextTone.Faint => UiSkin.WoodDark,
                MenuTextTone.Good => UiSkin.Confirm,
                _ => throw new ArgumentOutOfRangeException(nameof(page), text.Tone, null)
            });
        }
        foreach (var control in page.Controls) DrawControl(control, control.Area.Contains(mouseX, mouseY));
    }

    private void DrawControl(MenuControl control, bool hover)
    {
        var area = control.Area;
        var usable = control.Click != null;
        var back = control.On ? UiSkin.Confirm : control.Suggested ? new Color(196, 140, 44) : usable ? UiSkin.WoodMid : new Color(150, 132, 112);
        if (hover && usable) back = Color.Lerp(back, Color.White, 0.22f);
        skin.Fill(area, UiSkin.Ink);
        skin.Fill(area.Inset(2), back);
        skin.Fill(area.X + 2, area.Y + 2, area.W - 4, 2, Color.White * 0.25f);
        skin.Fill(area.X + 2, area.Bottom - 4, area.W - 4, 2, Color.Black * 0.25f);
        if (hover && usable) skin.Stroke(area, UiSkin.WoodLite);
        skin.Text(control.Label, area.CenterX - UiSkin.TextWidth(control.Label, 1) / 2, area.CenterY - 7, 1, usable ? UiSkin.Cream : UiSkin.Cream * 0.7f, outline: usable);
    }

    /// <param name="camX">The left edge of the picture, in zone pixels.</param>
    /// <param name="camY">The top edge of the picture, in zone pixels.</param>
    public void DrawPhysics(IReadOnlyList<PhysicsMark> marks, float camX, float camY)
    {
        const float tile = Constants.TileSize * Constants.DefaultZoom;
        var (ox, oy) = (-MathF.Round(camX) * Constants.DefaultZoom, -MathF.Round(camY) * Constants.DefaultZoom);
        float X(float tiles) => ox + tiles * tile;
        float Y(float tiles) => oy + tiles * tile;
        foreach (var mark in marks)
        {
            var color = ColorOf(mark.Layer);
            switch (mark)
            {
                case PhysicsMark.Box box:
                    var area = new UiRect((int)X(box.Area.X), (int)Y(box.Area.Y), (int)MathF.Ceiling(box.Area.W * tile), (int)MathF.Ceiling(box.Area.H * tile));
                    skin.Fill(area, color * 0.22f);
                    skin.Stroke(area, color * 0.9f);
                    break;
                case PhysicsMark.Circle circle:
                    Circle(X(circle.X), Y(circle.Y), circle.Radius * tile, 2f, color);
                    break;
                case PhysicsMark.Line line:
                    Line(X(line.FromX), Y(line.FromY), X(line.ToX), Y(line.ToY), 2f, color);
                    if (line.Arrow) ArrowHead(X(line.FromX), Y(line.FromY), X(line.ToX), Y(line.ToY), color);
                    break;
                case PhysicsMark.Strike strike:
                    Strike(strike.Shape, color, X, Y, tile);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(marks), mark, null);
            }
        }
    }

    public void DrawLegend(GameState state)
    {
        const int width = 196;
        var numbers = PhysicsView.Numbers(state);
        var card = new UiRect(HudLayout.DesignWidth - HudLayout.SafeInset - width, 150, width, 24 + (PhysicsView.Legend.Count + numbers.Length) * 19);
        skin.Fill(card, StripBack * 0.85f);
        skin.Stroke(card, UiSkin.WoodLite);
        var y = card.Y + 10;
        foreach (var (layer, meaning) in PhysicsView.Legend)
        {
            skin.Fill(card.X + 12, y + 2, 12, 12, ColorOf(layer));
            skin.Text(meaning, card.X + 34, y, 1, UiSkin.Cream);
            y += 19;
        }
        y += 4;
        foreach (var line in numbers)
        {
            skin.Text(line, card.X + 12, y, 1, Gold);
            y += 19;
        }
    }

    private static Color ColorOf(PhysicsLayer layer) => layer switch
    {
        PhysicsLayer.Solid => new Color(255, 70, 70),
        PhysicsLayer.Feet => new Color(90, 225, 255),
        PhysicsLayer.Door => new Color(90, 255, 110),
        PhysicsLayer.Reach => new Color(255, 235, 90),
        PhysicsLayer.SortLine => new Color(255, 120, 245),
        PhysicsLayer.Facing => Color.White,
        PhysicsLayer.Path => new Color(255, 165, 60),
        PhysicsLayer.Strike => new Color(255, 30, 130),
        _ => throw new ArgumentOutOfRangeException(nameof(layer), layer, null)
    };

    private void DrawBottomStrip(string text, Color color)
    {
        const int y = HudLayout.DesignHeight - StripHeight;
        skin.Fill(0, y, HudLayout.DesignWidth, StripHeight, StripBack * 0.85f);
        skin.Text(text, 8, y + StripTextTop, 1, color);
    }

    private void Strike(StrikeShape shape, Color color, Func<float, float> x, Func<float, float> y, float tile)
    {
        var (cx, cy) = (x(shape.X), y(WorldGeometry.FootY(shape.Y)));
        var angle = MathF.Atan2(shape.DirY, shape.DirX);
        switch (shape.Kind)
        {
            case StrikeShapeKind.Circle:
                Circle(cx, cy, shape.Reach * tile, 3f, color);
                break;
            case StrikeShapeKind.Arc:
                Arc(cx, cy, shape.Reach * tile, angle - shape.HalfAngle, angle + shape.HalfAngle, 3f, color);
                foreach (var side in new[] { angle - shape.HalfAngle, angle + shape.HalfAngle })
                    Line(cx, cy, cx + MathF.Cos(side) * shape.Reach * tile, cy + MathF.Sin(side) * shape.Reach * tile, 3f, color);
                break;
            case StrikeShapeKind.Lane:
                var radius = shape.HalfWidth * tile;
                var (ex, ey) = (cx + shape.DirX * shape.Reach * tile, cy + shape.DirY * shape.Reach * tile);
                var (sx, sy) = (-shape.DirY * radius, shape.DirX * radius);
                Line(cx + sx, cy + sy, ex + sx, ey + sy, 3f, color);
                Line(cx - sx, cy - sy, ex - sx, ey - sy, 3f, color);
                Arc(cx, cy, radius, angle + MathF.PI / 2f, angle + MathF.PI * 1.5f, 3f, color);
                Arc(ex, ey, radius, angle - MathF.PI / 2f, angle + MathF.PI / 2f, 3f, color);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(shape), shape.Kind, null);
        }
    }

    private void Circle(float x, float y, float radius, float thickness, Color color) => Arc(x, y, radius, 0f, MathF.Tau, thickness, color);

    private void Arc(float x, float y, float radius, float from, float to, float thickness, Color color)
    {
        for (var i = 0; i < CircleSides; i++)
        {
            var (a, b) = (from + (to - from) * i / CircleSides, from + (to - from) * (i + 1) / CircleSides);
            Line(x + MathF.Cos(a) * radius, y + MathF.Sin(a) * radius, x + MathF.Cos(b) * radius, y + MathF.Sin(b) * radius, thickness, color);
        }
    }

    private void ArrowHead(float x0, float y0, float x1, float y1, Color color)
    {
        const float size = 10f;
        var angle = MathF.Atan2(y1 - y0, x1 - x0);
        foreach (var side in new[] { angle + 2.6f, angle - 2.6f }) Line(x1, y1, x1 + MathF.Cos(side) * size, y1 + MathF.Sin(side) * size, 3f, color);
    }

    private void Line(float x0, float y0, float x1, float y1, float thickness, Color color)
    {
        var (dx, dy) = (x1 - x0, y1 - y0);
        batch.Draw(_pixel, new Vector2(x0, y0), null, color, MathF.Atan2(dy, dx), new Vector2(0f, 0.5f), new Vector2(MathF.Sqrt(dx * dx + dy * dy), thickness), SpriteEffects.None, 0f);
    }
}
