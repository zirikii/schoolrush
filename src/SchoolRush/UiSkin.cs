using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// Draws framed HUD chrome from the current ui atlas plus procedural wood/parchment.
/// Swap atlas rectangles here when new AI frame art lands.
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
        Fill(x + 4, y + 4, w - 8, h - 8, WoodMid);
        Fill(x + 8, y + 8, w - 16, h - 16, new Color(120, 72, 36));
        Corner(x, y);
        Corner(x + w - 12, y);
        Corner(x, y + h - 12);
        Corner(x + w - 12, y + h - 12);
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
        Corner(r.Right - 12, r.Y);
        Corner(r.X, r.Bottom - 12);
        Corner(r.Right - 12, r.Bottom - 12);
    }

    public void Button(UiRect r, string label, bool primary, bool hover, bool focused)
    {
        Fill(r, primary ? Confirm : new Color(181, 106, 52));
        Fill(r.X + 2, r.Y + 2, r.W - 4, 2, primary ? new Color(90, 180, 110) : new Color(214, 156, 86));
        var edge = focused ? Cream : hover ? Cream : Ink;
        Stroke(r, edge);
        if (focused) Stroke(r.Inset(2), WoodLite);
        Text(label, r.X + 10, r.Y + r.H / 2 - 10, 2, primary ? Color.White : Cream);
    }

    public void Tab(UiRect r, string label, bool selected, bool focused)
    {
        Fill(r, selected ? Parchment : new Color(120, 72, 36));
        Stroke(r, focused ? Cream : Ink);
        Text(label, r.X + 6, r.Y + 10, 1, selected ? Ink : Cream);
    }

    public void HotbarSlot(UiRect r, string keyHint, string label, bool selected, bool hover)
    {
        Fill(r, selected ? new Color(232, 236, 196) : new Color(92, 52, 26));
        Fill(r.Inset(3), selected ? new Color(246, 230, 196) : new Color(168, 108, 54));
        Stroke(r, hover || selected ? Cream : Ink);
        Text(Trim(keyHint, 7), r.X + 6, r.Y + 8, 1, selected ? Ink : Cream);
        Text(Trim(label, 8), r.X + 6, r.Y + 38, 1, selected ? Ink : Cream);
    }

    public void VerticalMeter(UiRect r, float ratio, Color fill, string caption)
    {
        WoodFrame(r.X - 4, r.Y - 4, r.W + 8, r.H + 8);
        Fill(r, new Color(42, 24, 16));
        var h = (int)MathF.Round(r.H * Math.Clamp(ratio, 0f, 1f));
        Fill(r.X, r.Bottom - h, r.W, h, fill);
        Text(caption, r.X + 4, r.Y - 16, 1, Cream);
    }

    public void HorizontalMeter(UiRect r, float ratio, Color fill)
    {
        Fill(r, new Color(90, 50, 24));
        Fill(r.X, r.Y, (int)MathF.Round(r.W * Math.Clamp(ratio, 0f, 1f)), r.H, fill);
        Stroke(r, Ink);
    }

    public void DialogueBox(UiRect r, float opacity)
    {
        var fade = Math.Clamp(opacity, 0f, 1f);
        Fill(r, Parchment * fade);
        Stroke(r, Ink * fade);
        Fill(r.X + r.W / 2 - 6, r.Bottom - 2, 12, 10, Parchment * fade);
        Fill(r.X + 8, r.Y + 8, r.W - 16, 2, Cream * fade);
    }

    public void Blit(Texture2D tex, Rectangle dest, Rectangle? src) =>
        _batch.Draw(tex, dest, src, Color.White);

    public void Icon(int icon, int x, int y, int size = 16) =>
        _batch.Draw(_art.Ui, new Rectangle(x, y, size, size), new Rectangle(icon * 16, 40, 16, 16), Color.White);

    public void Portrait(int row, int x, int y, int w, int h) =>
        _batch.Draw(_art.Characters, new Rectangle(x, y, w, h), new Rectangle(2 * 7 * 16, row * 32, 16, 32), Color.White);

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
        Fill(x, y, 12, 12, WoodLite);
        Fill(x + 2, y + 2, 8, 8, new Color(138, 82, 40));
        Fill(x + 4, y + 4, 4, 4, new Color(240, 200, 120));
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
