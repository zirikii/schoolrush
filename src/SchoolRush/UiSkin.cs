using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

public enum UiGlyph
{
    Clock,
    Coin,
    Star,
    Energy,
    Stress,
    Walk,
    Dash,
    Help,
    Quiz,
    Rotate,
    Bell,
    Students,
    Forecast,
    Layout,
    Upgrades,
    Map,
    Rival,
    Settings,
    HelpTab,
    TraitStar,
    TraitHelp,
    TraitChat,
    TraitSleep,
    TraitClown
}

/// <summary>
/// Draws framed HUD chrome from the current ui atlas plus procedural wood/parchment.
/// Swap atlas rectangles and glyph blits here when new AI frame art lands.
/// </summary>
public sealed class UiSkin
{
    public static readonly Color Ink = new(42, 24, 16);
    public static readonly Color Cream = new(255, 246, 228);
    public static readonly Color Parchment = new(246, 230, 196);
    public static readonly Color WoodDark = new(92, 52, 26);
    public static readonly Color WoodMid = new(168, 108, 54);
    public static readonly Color WoodLite = new(212, 156, 78);
    public static readonly Color Confirm = new(47, 138, 82);

    private readonly SpriteBatch _batch;
    private readonly ContentBank _art;

    public UiSkin(SpriteBatch batch, ContentBank art)
    {
        _batch = batch;
        _art = art;
    }

    public void Fill(int x, int y, int w, int h, Color color) =>
        _batch.Draw(_art.Pixel, new Rectangle(x, y, w, h), color);

    public void Fill(UiRect r, Color color) => Fill(r.X, r.Y, r.W, r.H, color);

    public void Stroke(int x, int y, int w, int h, Color color)
    {
        Fill(x, y, w, 2, color);
        Fill(x, y + h - 2, w, 2, color);
        Fill(x, y, 2, h, color);
        Fill(x + w - 2, y, 2, h, color);
    }

    public void Stroke(UiRect r, Color color) => Stroke(r.X, r.Y, r.W, r.H, color);

    public void Dim(int width, int height, float alpha = 0.55f) =>
        Fill(0, 0, width, height, Color.Black * alpha);

    public void WoodFrame(UiRect r) => WoodFrame(r.X, r.Y, r.W, r.H);

    public void WoodFrame(int x, int y, int w, int h)
    {
        Fill(x, y, w, h, WoodDark);
        Fill(x + 3, y + 3, w - 6, h - 6, WoodMid);
        Fill(x + 6, y + 6, w - 12, h - 12, new Color(120, 72, 36));
        Corner(x, y);
        Corner(x + w - 10, y);
        Corner(x, y + h - 10);
        Corner(x + w - 10, y + h - 10);
    }

    public void ParchmentPanel(UiRect r) => ParchmentPanel(r.X, r.Y, r.W, r.H);

    public void ParchmentPanel(int x, int y, int w, int h)
    {
        Fill(x, y, w, h, Parchment);
        Stroke(x, y, w, h, new Color(120, 72, 40));
        Fill(x + 3, y + 3, w - 6, 2, Cream);
    }

    public void Window(UiRect outer)
    {
        WoodFrame(outer);
        ParchmentPanel(outer.Inset(12));
    }

    public void TooltipCard(UiRect r, bool selected)
    {
        Fill(r, selected ? new Color(232, 236, 196) : new Color(255, 246, 220));
        Stroke(r, selected ? Confirm : new Color(90, 50, 24));
        Fill(r.X + 3, r.Y + 3, r.W - 6, 2, new Color(255, 252, 236));
        Corner(r.X, r.Y);
        Corner(r.Right - 10, r.Y);
        Corner(r.X, r.Bottom - 10);
        Corner(r.Right - 10, r.Bottom - 10);
    }

    public void Button(UiRect r, string label, bool primary, bool hover, bool focused)
    {
        Fill(r, primary ? Confirm : new Color(181, 106, 52));
        Fill(r.X + 2, r.Y + 2, r.W - 4, 2, primary ? new Color(90, 180, 110) : new Color(214, 156, 86));
        var edge = focused || hover ? Cream : Ink;
        Stroke(r, edge);
        if (focused) Stroke(r.Inset(2), WoodLite);
        Text(label, r.X + 10, r.Y + r.H / 2 - 10, 2, primary ? Color.White : Cream);
    }

    public void IconTab(UiRect r, UiGlyph glyph, bool selected, bool hover)
    {
        Fill(r, selected ? Parchment : new Color(120, 72, 36));
        Fill(r.Inset(3), selected ? new Color(255, 246, 220) : new Color(168, 108, 54));
        Stroke(r, hover || selected ? Cream : Ink);
        Glyph(glyph, r.X + 12, r.Y + 12, 24, selected ? Ink : Cream);
        if (selected) Fill(r.X + 8, r.Bottom - 5, r.W - 16, 3, Confirm);
    }

    public void HotbarSlot(UiRect r, string keyHint, bool selected, bool hover)
    {
        Fill(r, selected ? new Color(232, 236, 196) : new Color(92, 52, 26));
        Fill(r.Inset(3), selected ? new Color(246, 230, 196) : new Color(168, 108, 54));
        Stroke(r, hover || selected ? Cream : Ink);
        var hint = Trim(keyHint, 5);
        var hw = TextWidth(hint, 1) + 6;
        Fill(r.Right - hw - 3, r.Bottom - 14, hw, 11, Ink * 0.72f);
        Text(hint, r.Right - hw, r.Bottom - 13, 1, Cream);
    }

    public void VerticalMeter(UiRect r, float ratio, Color fill)
    {
        WoodFrame(r.X - 3, r.Y - 3, r.W + 6, r.H + 6);
        Fill(r, new Color(42, 24, 16));
        var h = (int)MathF.Round(r.H * Math.Clamp(ratio, 0f, 1f));
        Fill(r.X, r.Bottom - h, r.W, h, fill);
    }

    public void HorizontalMeter(UiRect r, float ratio, Color fill)
    {
        Fill(r, new Color(90, 50, 24));
        Fill(r.X, r.Y, (int)MathF.Round(r.W * Math.Clamp(ratio, 0f, 1f)), r.H, fill);
        Stroke(r, Ink);
    }

    public void MiniBar(int x, int y, int w, int h, float ratio, Color fill)
    {
        Fill(x, y, w, h, new Color(90, 50, 24));
        Fill(x, y, (int)MathF.Round(w * Math.Clamp(ratio, 0f, 1f)), h, fill);
        Stroke(x, y, w, h, Ink);
    }

    public void DialogueBox(UiRect r, float opacity)
    {
        var fade = Math.Clamp(opacity, 0f, 1f);
        Fill(r, Parchment * fade);
        Stroke(r, Ink * fade);
        Fill(r.X + 8, r.Y + 8, r.W - 16, 2, Cream * fade);
        Corner(r.X, r.Y);
        Corner(r.Right - 10, r.Y);
        Corner(r.X, r.Bottom - 10);
        Corner(r.Right - 10, r.Bottom - 10);
    }

    public void Arrow(int fromX, int fromY, int toX, int toY)
    {
        var dx = toX - fromX;
        var dy = toY - fromY;
        var steps = Math.Max(4, (int)MathF.Sqrt(dx * dx + dy * dy) / 3);
        for (var i = 0; i <= steps; i++)
        {
            var t = i / (float)steps;
            Fill(fromX + (int)(dx * t), fromY + (int)(dy * t), 3, 3, WoodLite);
        }
        Fill(toX - 4, toY - 4, 8, 8, Confirm);
    }

    public void Blit(Texture2D tex, Rectangle dest, Rectangle? src) =>
        _batch.Draw(tex, dest, src, Color.White);

    public void Icon(int icon, int x, int y, int size = 16) =>
        _batch.Draw(_art.Ui, new Rectangle(x, y, size, size), new Rectangle(icon * 16, 40, 16, 16), Color.White);

    public void Portrait(int row, int x, int y, int w, int h) =>
        _batch.Draw(_art.Characters, new Rectangle(x, y, w, h), new Rectangle(2 * 7 * 16, row * 32, 16, 32), Color.White);

    public void StudentPortrait(string studentId, int x, int y, int w, int h)
    {
        var row = 0;
        for (var i = 0; i < Constants.StudentRoster.Length; i++)
        {
            if (Constants.StudentRoster[i].Id == studentId)
            {
                row = i;
                break;
            }
        }
        Portrait(row, x, y, w, h);
    }

    public void FurnitureIcon(FurnitureType type, int x, int y, int size)
    {
        var row = type switch
        {
            FurnitureType.Desk => 0,
            FurnitureType.Whiteboard => 1,
            FurnitureType.Bookshelf => 2,
            FurnitureType.Plant => 3,
            FurnitureType.Espresso => 4,
            FurnitureType.Fan => 5,
            FurnitureType.Divider => 6,
            FurnitureType.Bench => 7,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };
        _batch.Draw(_art.Furniture, new Rectangle(x, y, size, size), new Rectangle(2 * 16, row * 24, 16, 24), Color.White);
    }

    public void Glyph(UiGlyph glyph, int x, int y, int size = 16, Color? tint = null)
    {
        var mark = tint ?? Cream;
        switch (glyph)
        {
            case UiGlyph.Clock:
                Icon(0, x, y, size);
                return;
            case UiGlyph.Coin:
                Icon(2, x, y, size);
                return;
            case UiGlyph.Star:
                Icon(3, x, y, size);
                return;
            case UiGlyph.Energy:
                Fill(x + size / 2 - 2, y + 2, 4, size - 4, new Color(72, 168, 86));
                Fill(x + 4, y + size / 2 - 2, size - 8, 4, new Color(120, 210, 120));
                return;
            case UiGlyph.Stress:
                Fill(x + 3, y + 4, size - 6, size - 8, new Color(196, 84, 64));
                Fill(x + size / 2 - 2, y + 2, 4, 4, new Color(232, 140, 90));
                return;
            case UiGlyph.Walk:
                Fill(x + size / 2 - 3, y + 2, 6, 6, mark);
                Fill(x + size / 2 - 4, y + 9, 8, 7, mark);
                Fill(x + 4, y + size - 7, 4, 6, mark);
                Fill(x + size - 8, y + size - 7, 4, 6, mark);
                return;
            case UiGlyph.Dash:
                Fill(x + 3, y + size / 2 - 1, size - 10, 3, mark);
                Fill(x + size - 9, y + 5, 6, size - 10, mark);
                return;
            case UiGlyph.Help:
                Fill(x + 3, y + 3, size - 6, size - 8, mark);
                Text("?", x + size / 2 - 3, y + 5, 1, Ink);
                return;
            case UiGlyph.Quiz:
                Fill(x + 4, y + 3, size - 8, size - 6, Parchment);
                Stroke(x + 4, y + 3, size - 8, size - 6, Ink);
                Fill(x + 7, y + 8, size - 14, 2, Ink);
                Fill(x + 7, y + 12, size - 16, 2, Ink);
                return;
            case UiGlyph.Rotate:
                Stroke(x + 3, y + 3, size - 6, size - 6, mark);
                Fill(x + size - 8, y + 2, 5, 5, mark);
                return;
            case UiGlyph.Bell:
                Fill(x + 5, y + 4, size - 10, size - 10, new Color(240, 200, 80));
                Fill(x + 4, y + size - 7, size - 8, 3, WoodLite);
                return;
            case UiGlyph.Students:
                Fill(x + size / 2 - 4, y + 3, 8, 8, mark);
                Fill(x + 5, y + 13, size - 10, 8, mark);
                return;
            case UiGlyph.Forecast:
                Fill(x + 6, y + 6, size - 12, size - 12, new Color(240, 200, 80));
                Fill(x + size / 2 - 1, y + 2, 2, 4, new Color(240, 200, 80));
                Fill(x + size / 2 - 1, y + size - 6, 2, 4, new Color(240, 200, 80));
                return;
            case UiGlyph.Layout:
                Stroke(x + 4, y + 4, size - 8, size - 8, mark);
                Fill(x + 8, y + 8, 5, 5, mark);
                Fill(x + size - 13, y + size - 13, 5, 5, mark);
                return;
            case UiGlyph.Upgrades:
                Icon(1, x, y, size);
                return;
            case UiGlyph.Map:
                Fill(x + 4, y + 5, size - 8, size - 10, new Color(120, 168, 96));
                Stroke(x + 4, y + 5, size - 8, size - 10, Ink);
                Fill(x + 8, y + 9, 4, 4, new Color(70, 110, 60));
                return;
            case UiGlyph.Rival:
                Fill(x + size / 2 - 4, y + 3, 8, 8, new Color(232, 180, 140));
                Fill(x + 5, y + 13, size - 10, 8, new Color(80, 90, 140));
                return;
            case UiGlyph.Settings:
                Stroke(x + 5, y + 5, size - 10, size - 10, mark);
                Fill(x + size / 2 - 3, y + size / 2 - 3, 6, 6, mark);
                Fill(x + size / 2 - 1, y + 2, 2, 4, mark);
                Fill(x + size / 2 - 1, y + size - 6, 2, 4, mark);
                return;
            case UiGlyph.HelpTab:
                Text("?", x + size / 2 - 4, y + 4, 2, mark);
                return;
            case UiGlyph.TraitStar:
                Icon(1, x, y, size);
                return;
            case UiGlyph.TraitHelp:
                Fill(x + 2, y + 2, size - 4, size - 4, new Color(70, 120, 180));
                Text("?", x + 5, y + 3, 1, Cream);
                return;
            case UiGlyph.TraitChat:
                Fill(x + 1, y + 3, size - 4, size - 8, new Color(90, 70, 48));
                Fill(x + 3, y + size - 6, 5, 4, new Color(90, 70, 48));
                Fill(x + 4, y + 6, 3, 3, Cream);
                Fill(x + 9, y + 6, 3, 3, Cream);
                return;
            case UiGlyph.TraitSleep:
                Text("z", x + 3, y + 1, 1, new Color(90, 70, 150));
                Text("Z", x + 8, y + 6, 1, new Color(70, 50, 130));
                return;
            case UiGlyph.TraitClown:
                Fill(x + 3, y + 6, size - 6, size - 9, new Color(200, 64, 64));
                Fill(x + size / 2 - 2, y + 2, 5, 5, new Color(240, 200, 80));
                Fill(x + 5, y + 9, 2, 2, Cream);
                Fill(x + size - 8, y + 9, 2, 2, Cream);
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(glyph), glyph, null);
        }
    }

    public static UiGlyph TraitGlyph(StudentTrait trait) => trait switch
    {
        StudentTrait.Overachiever => UiGlyph.TraitStar,
        StudentTrait.Struggler => UiGlyph.TraitHelp,
        StudentTrait.Chatterbox => UiGlyph.TraitChat,
        StudentTrait.Sleepyhead => UiGlyph.TraitSleep,
        StudentTrait.ClassClown => UiGlyph.TraitClown,
        _ => throw new ArgumentOutOfRangeException(nameof(trait), trait, null)
    };

    public static UiGlyph TabGlyph(MenuTab tab) => tab switch
    {
        MenuTab.Students => UiGlyph.Students,
        MenuTab.Forecast => UiGlyph.Forecast,
        MenuTab.Layout => UiGlyph.Layout,
        MenuTab.Upgrades => UiGlyph.Upgrades,
        MenuTab.Map => UiGlyph.Map,
        MenuTab.Rival => UiGlyph.Rival,
        MenuTab.Settings => UiGlyph.Settings,
        MenuTab.Help => UiGlyph.HelpTab,
        _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
    };

    public void Text(string text, int x, int y, int scale, Color color, bool outline = false)
    {
        if (outline)
        {
            Raw(text, x - 1, y, scale, Ink);
            Raw(text, x + 1, y, scale, Ink);
            Raw(text, x, y - 1, scale, Ink);
            Raw(text, x, y + 1, scale, Ink);
        }
        Raw(text, x, y, scale, color);
    }

    public void HudText(string text, int x, int y, int scale, Color color)
    {
        Text(text, x + scale, y + scale, scale, Ink * 0.55f);
        Text(text, x, y, scale, color);
    }

    public void Wrapped(string text, int x, int y, int scale, Color color, int maxChars)
    {
        var words = text.Split(' ');
        var line = "";
        var cy = y;
        foreach (var word in words)
        {
            var next = line.Length == 0 ? word : line + " " + word;
            if (next.Length > maxChars && line.Length > 0)
            {
                HudText(line, x, cy, scale, color);
                cy += 12 * scale;
                line = word;
            }
            else line = next;
        }
        if (line.Length > 0) HudText(line, x, cy, scale, color);
    }

    public static string Trim(string text, int max) => text.Length <= max ? text : text[..Math.Max(0, max - 1)] + ".";

    public static int TextWidth(string text, int scale) => text.Length * 7 * scale;

    private void Corner(int x, int y)
    {
        Fill(x, y, 10, 10, WoodLite);
        Fill(x + 2, y + 2, 6, 6, new Color(138, 82, 40));
        Fill(x + 3, y + 3, 4, 4, new Color(240, 200, 120));
    }

    private void Raw(string text, int x, int y, int scale, Color color)
    {
        var cx = x;
        foreach (var ch in text)
        {
            var code = ch < 32 || ch > 127 ? 63 : ch;
            var i = code - 32;
            var src = new Rectangle((i % 16) * 8, (i / 16) * 10, 8, 10);
            _batch.Draw(_art.Font, new Rectangle(cx, y, 8 * scale, 10 * scale), src, color);
            cx += 7 * scale;
        }
    }
}
