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

public enum UiBar
{
    Energy,
    Stress,
    Gold,
    Prestige
}

/// <summary>
/// Draws HUD chrome from Content/ui-kit.png. Slice rectangles match ui-kit.README.md.
/// </summary>
public sealed class UiSkin
{
    public static readonly Color Ink = new(42, 24, 16);
    public static readonly Color Cream = new(255, 246, 228);
    public static readonly Color Parchment = new(246, 209, 154);
    public static readonly Color WoodDark = new(103, 42, 19);
    public static readonly Color WoodMid = new(168, 108, 54);
    public static readonly Color WoodLite = new(232, 184, 84);
    public static readonly Color Confirm = new(55, 121, 24);

    private static readonly Rectangle WindowFrame = new(0, 0, 64, 64);
    private static readonly Rectangle TooltipFrame = new(64, 0, 48, 48);
    private static readonly Rectangle DialogueFrame = new(112, 0, 80, 48);
    private static readonly Rectangle BarEnergy = new(192, 0, 64, 12);
    private static readonly Rectangle BarStress = new(192, 12, 64, 12);
    private static readonly Rectangle BarGold = new(192, 24, 64, 12);
    private static readonly Rectangle BarPrestige = new(192, 36, 64, 12);
    private static readonly Rectangle IconEnergy = new(0, 64, 16, 16);
    private static readonly Rectangle IconStress = new(16, 64, 16, 16);
    private static readonly Rectangle IconGold = new(32, 64, 16, 16);
    private static readonly Rectangle IconPrestige = new(48, 64, 16, 16);
    private static readonly Rectangle TabMap = new(64, 64, 16, 16);
    private static readonly Rectangle TabBag = new(80, 64, 16, 16);
    private static readonly Rectangle TabPeople = new(96, 64, 16, 16);
    private static readonly Rectangle TabGear = new(112, 64, 16, 16);
    private static readonly Rectangle TabIdle = new(0, 80, 32, 16);
    private static readonly Rectangle TabSelected = new(32, 80, 32, 16);
    private static readonly Rectangle SlotIdle = new(64, 80, 24, 24);
    private static readonly Rectangle SlotHot = new(88, 80, 24, 24);
    private static readonly Rectangle ButtonGreen = new(112, 80, 48, 16);
    private static readonly Rectangle ButtonRed = new(160, 80, 48, 16);
    private static readonly Rectangle ButtonGold = new(208, 80, 48, 16);
    private static readonly Rectangle CornerTl = new(0, 112, 16, 16);
    private static readonly Rectangle CornerTr = new(16, 112, 16, 16);
    private static readonly Rectangle CornerBl = new(32, 112, 16, 16);
    private static readonly Rectangle CornerBr = new(48, 112, 16, 16);

    private readonly SpriteBatch _batch;
    private readonly ContentBank _art;

    /// <summary>Output pixels per design pixel; set by the game whenever the window scale changes.</summary>
    public float ViewScale { get; set; } = 1f;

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

    public void WoodFrame(int x, int y, int w, int h) =>
        NineSlice(WindowFrame, 12, new Rectangle(x, y, w, h), Color.White);

    public void ParchmentPanel(UiRect r) => ParchmentPanel(r.X, r.Y, r.W, r.H);

    public void ParchmentPanel(int x, int y, int w, int h)
    {
        Fill(x, y, w, h, Parchment);
        Stroke(x, y, w, h, WoodDark);
        Fill(x + 3, y + 3, w - 6, 2, Cream);
    }

    public void Window(UiRect outer)
    {
        NineSlice(WindowFrame, 12, new Rectangle(outer.X, outer.Y, outer.W, outer.H), Color.White);
        DressCorners(outer);
    }

    public void TooltipCard(UiRect r, bool selected)
    {
        NineSlice(TooltipFrame, 10, new Rectangle(r.X, r.Y, r.W, r.H), selected ? new Color(255, 244, 196) : Color.White);
        if (selected) Stroke(r.Inset(2), Confirm);
    }

    public void Button(UiRect r, string label, bool primary, bool hover, bool focused)
    {
        var src = primary ? ButtonGreen : ButtonGold;
        ThreeSliceH(src, 8, new Rectangle(r.X, r.Y, r.W, r.H), hover || focused ? Color.White : new Color(236, 220, 196));
        if (focused) Stroke(r.Inset(2), WoodLite);
        var text = primary ? Cream : Ink;
        var tx = r.X + Math.Max(8, (r.W - TextWidth(label, 2)) / 2);
        Text(label, tx, r.Y + r.H / 2 - 10, 2, text);
    }

    public void DangerButton(UiRect r, string label, bool hover)
    {
        ThreeSliceH(ButtonRed, 8, new Rectangle(r.X, r.Y, r.W, r.H), hover ? Color.White : new Color(236, 220, 196));
        var tx = r.X + Math.Max(8, (r.W - TextWidth(label, 2)) / 2);
        Text(label, tx, r.Y + r.H / 2 - 10, 2, Cream);
    }

    public void IconTab(UiRect r, UiGlyph glyph, bool selected, bool hover)
    {
        var src = selected ? TabSelected : TabIdle;
        _batch.Draw(_art.UiKit, new Rectangle(r.X, r.Y, r.W, r.H), src, hover || selected ? Color.White : new Color(230, 210, 180));
        Glyph(glyph, r.X + 12, r.Y + 12, 24, selected ? Ink : Cream);
        if (selected) Fill(r.X + 10, r.Bottom - 6, r.W - 20, 3, Confirm);
    }

    public void HotbarSlot(UiRect r, string keyHint, bool selected, bool hover)
    {
        var src = selected || hover ? SlotHot : SlotIdle;
        _batch.Draw(_art.UiKit, new Rectangle(r.X, r.Y, r.W, r.H), src, Color.White);
        var hint = Trim(keyHint, 5);
        var hw = TextWidth(hint, 1) + 6;
        Fill(r.Right - hw - 3, r.Bottom - 14, hw, 11, Ink * 0.72f);
        Text(hint, r.Right - hw, r.Bottom - 13, 1, Cream);
    }

    public void VerticalMeter(UiRect r, float ratio, UiBar bar)
    {
        WoodFrame(r.X - 4, r.Y - 4, r.W + 8, r.H + 8);
        Fill(r, WoodDark);
        DrawVerticalBar(BarSrc(bar), r, ratio);
    }

    public void HorizontalMeter(UiRect r, float ratio, UiBar bar)
    {
        Fill(r, WoodDark);
        DrawHorizontalBar(BarSrc(bar), r, ratio);
        Stroke(r, Ink);
    }

    public void MiniBar(int x, int y, int w, int h, float ratio, UiBar bar)
    {
        Fill(x, y, w, h, WoodDark);
        DrawHorizontalBar(BarSrc(bar), new UiRect(x, y, w, h), ratio);
        Stroke(x, y, w, h, Ink);
    }

    public void DialogueBox(UiRect r, float opacity)
    {
        var fade = Math.Clamp(opacity, 0f, 1f);
        NineSlice(DialogueFrame, 10, new Rectangle(r.X, r.Y, r.W, r.H), Color.White * fade);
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

    public void Portrait(int row, int x, int y, int w, int h) =>
        _batch.Draw(_art.Characters, new Rectangle(x, y, w, h), new Rectangle(2 * 7 * WorldGeometry.ActorWidth, row * WorldGeometry.ActorHeight, WorldGeometry.ActorWidth, WorldGeometry.ActorHeight), Color.White);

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
        // Furniture cells are 2:3, so fit the icon to the slot height and centre it.
        var w = size * WorldGeometry.FurnitureWidth / WorldGeometry.FurnitureHeight;
        var src = new Rectangle(2 * WorldGeometry.FurnitureWidth, row * WorldGeometry.FurnitureHeight, WorldGeometry.FurnitureWidth, WorldGeometry.FurnitureHeight);
        _batch.Draw(_art.Furniture, new Rectangle(x + (size - w) / 2, y, w, size), src, Color.White);
    }

    public void Glyph(UiGlyph glyph, int x, int y, int size = 16, Color? tint = null)
    {
        var mark = tint ?? Cream;
        switch (glyph)
        {
            case UiGlyph.Clock:
                Stroke(x + 2, y + 2, size - 4, size - 4, mark);
                Fill(x + size / 2 - 1, y + 5, 2, size / 2 - 4, mark);
                Fill(x + size / 2 - 1, y + size / 2 - 1, size / 2 - 5, 2, mark);
                return;
            case UiGlyph.Coin:
                KitIcon(IconGold, x, y, size);
                return;
            case UiGlyph.Star:
                KitIcon(IconPrestige, x, y, size);
                return;
            case UiGlyph.Energy:
                KitIcon(IconEnergy, x, y, size);
                return;
            case UiGlyph.Stress:
                KitIcon(IconStress, x, y, size);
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
                Fill(x + 5, y + 4, size - 10, size - 10, WoodLite);
                Fill(x + 4, y + size - 7, size - 8, 3, WoodMid);
                return;
            case UiGlyph.Students:
                KitIcon(TabPeople, x, y, size);
                return;
            case UiGlyph.Forecast:
                Fill(x + 6, y + 6, size - 12, size - 12, WoodLite);
                Fill(x + size / 2 - 1, y + 2, 2, 4, WoodLite);
                Fill(x + size / 2 - 1, y + size - 6, 2, 4, WoodLite);
                return;
            case UiGlyph.Layout:
                KitIcon(TabBag, x, y, size);
                return;
            case UiGlyph.Upgrades:
                KitIcon(TabBag, x, y, size);
                return;
            case UiGlyph.Map:
                KitIcon(TabMap, x, y, size);
                return;
            case UiGlyph.Rival:
                Fill(x + size / 2 - 4, y + 3, 8, 8, new Color(232, 180, 140));
                Fill(x + 5, y + 13, size - 10, 8, new Color(80, 90, 140));
                return;
            case UiGlyph.Settings:
                KitIcon(TabGear, x, y, size);
                return;
            case UiGlyph.HelpTab:
                Text("?", x + size / 2 - 4, y + 4, 2, mark);
                return;
            case UiGlyph.TraitStar:
                KitIcon(IconPrestige, x, y, size);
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
                Fill(x + size / 2 - 2, y + 2, 5, 5, WoodLite);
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
                cy += LineStep(scale);
                line = word;
            }
            else line = next;
        }
        if (line.Length > 0) HudText(line, x, cy, scale, color);
    }

    public static string Trim(string text, int max) => text.Length <= max ? text : text[..Math.Max(0, max - 1)] + ".";

    public static int TextWidth(string text, int scale) => scale == 1 ? BodyFont.Width(text) : text.Length * 7 * scale;

    public static int LineStep(int scale) => scale == 1 ? BodyFont.LineHeight : 12 * scale;

    private void KitIcon(Rectangle src, int x, int y, int size) =>
        _batch.Draw(_art.UiKit, new Rectangle(x, y, size, size), src, Color.White);

    private static Rectangle BarSrc(UiBar bar) => bar switch
    {
        UiBar.Energy => BarEnergy,
        UiBar.Stress => BarStress,
        UiBar.Gold => BarGold,
        UiBar.Prestige => BarPrestige,
        _ => throw new ArgumentOutOfRangeException(nameof(bar), bar, null)
    };

    private void DrawHorizontalBar(Rectangle src, UiRect r, float ratio)
    {
        var fill = Math.Clamp(ratio, 0f, 1f);
        if (fill <= 0f) return;
        var w = Math.Max(1, (int)MathF.Round(r.W * fill));
        var srcW = Math.Max(1, (int)MathF.Round(src.Width * fill));
        _batch.Draw(_art.UiKit, new Rectangle(r.X, r.Y, w, r.H), new Rectangle(src.X, src.Y, srcW, src.Height), Color.White);
    }

    private void DrawVerticalBar(Rectangle src, UiRect r, float ratio)
    {
        var fill = Math.Clamp(ratio, 0f, 1f);
        if (fill <= 0f) return;
        var h = Math.Max(1, (int)MathF.Round(r.H * fill));
        _batch.Draw(_art.UiKit, new Rectangle(r.X, r.Bottom - h, r.W, h), src, Color.White);
    }

    private void DressCorners(UiRect r)
    {
        if (r.W < 48 || r.H < 48) return;
        const int s = 16;
        _batch.Draw(_art.UiKit, new Rectangle(r.X, r.Y, s, s), CornerTl, Color.White);
        _batch.Draw(_art.UiKit, new Rectangle(r.Right - s, r.Y, s, s), CornerTr, Color.White);
        _batch.Draw(_art.UiKit, new Rectangle(r.X, r.Bottom - s, s, s), CornerBl, Color.White);
        _batch.Draw(_art.UiKit, new Rectangle(r.Right - s, r.Bottom - s, s, s), CornerBr, Color.White);
    }

    private void NineSlice(Rectangle src, int inset, Rectangle dest, Color tint)
    {
        var corner = Math.Max(2, Math.Min(inset, Math.Min(dest.Width, dest.Height) / 3));
        var srcInset = Math.Min(inset, Math.Min(src.Width, src.Height) / 3);
        DrawSlice(src.X, src.Y, srcInset, srcInset, dest.X, dest.Y, corner, corner, tint);
        DrawSlice(src.Right - srcInset, src.Y, srcInset, srcInset, dest.Right - corner, dest.Y, corner, corner, tint);
        DrawSlice(src.X, src.Bottom - srcInset, srcInset, srcInset, dest.X, dest.Bottom - corner, corner, corner, tint);
        DrawSlice(src.Right - srcInset, src.Bottom - srcInset, srcInset, srcInset, dest.Right - corner, dest.Bottom - corner, corner, corner, tint);
        DrawSlice(src.X + srcInset, src.Y, src.Width - srcInset * 2, srcInset, dest.X + corner, dest.Y, dest.Width - corner * 2, corner, tint);
        DrawSlice(src.X + srcInset, src.Bottom - srcInset, src.Width - srcInset * 2, srcInset, dest.X + corner, dest.Bottom - corner, dest.Width - corner * 2, corner, tint);
        DrawSlice(src.X, src.Y + srcInset, srcInset, src.Height - srcInset * 2, dest.X, dest.Y + corner, corner, dest.Height - corner * 2, tint);
        DrawSlice(src.Right - srcInset, src.Y + srcInset, srcInset, src.Height - srcInset * 2, dest.Right - corner, dest.Y + corner, corner, dest.Height - corner * 2, tint);
        DrawSlice(src.X + srcInset, src.Y + srcInset, src.Width - srcInset * 2, src.Height - srcInset * 2, dest.X + corner, dest.Y + corner, dest.Width - corner * 2, dest.Height - corner * 2, tint);
    }

    private void ThreeSliceH(Rectangle src, int inset, Rectangle dest, Color tint)
    {
        var cap = Math.Max(2, Math.Min(inset, dest.Width / 3));
        var srcCap = Math.Min(inset, src.Width / 3);
        DrawSlice(src.X, src.Y, srcCap, src.Height, dest.X, dest.Y, cap, dest.Height, tint);
        DrawSlice(src.Right - srcCap, src.Y, srcCap, src.Height, dest.Right - cap, dest.Y, cap, dest.Height, tint);
        DrawSlice(src.X + srcCap, src.Y, src.Width - srcCap * 2, src.Height, dest.X + cap, dest.Y, dest.Width - cap * 2, dest.Height, tint);
    }

    private void DrawSlice(int sx, int sy, int sw, int sh, int dx, int dy, int dw, int dh, Color tint)
    {
        if (sw <= 0 || sh <= 0 || dw <= 0 || dh <= 0) return;
        _batch.Draw(_art.UiKit, new Rectangle(dx, dy, dw, dh), new Rectangle(sx, sy, sw, sh), tint);
    }

    private void Raw(string text, int x, int y, int scale, Color color)
    {
        if (scale == 1)
        {
            _art.Body.Draw(_batch, text, x, y, color, ViewScale);
            return;
        }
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
