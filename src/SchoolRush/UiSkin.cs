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
    CaseBoard,
    Skills,
    People,
    Map,
    Dorm,
    Settings,
    Sidekick
}

public enum UiBar
{
    Energy,
    Stress,
    Gold,
    Prestige
}

/// <summary>
/// Draws Stardew-styled HUD chrome from Content/ui-kit.png and native-pixel text via BodyFont.
/// </summary>
public sealed class UiSkin
{
    public static readonly Color Ink = new(42, 24, 16);
    public static readonly Color Cream = new(255, 246, 228);
    public static readonly Color Parchment = new(246, 209, 154);
    /// <summary>A little lighter than parchment, for text that has to be easy to read.</summary>
    public static readonly Color Paper = new(252, 226, 180);
    public static readonly Color WoodDark = new(103, 42, 19);
    public static readonly Color WoodMid = new(168, 108, 54);
    public static readonly Color WoodLite = new(232, 184, 84);
    public static readonly Color Confirm = new(55, 121, 24);
    public static readonly Color AlertRed = new(196, 56, 48);

    private static readonly Rectangle WindowFrame = new(0, 0, 64, 64);
    private static readonly Rectangle TooltipFrame = new(64, 0, 48, 48);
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

    public ScreenView View { get; set; } = ScreenView.Fit(HudLayout.DesignWidth, HudLayout.DesignHeight);

    private readonly PlayerSprites _players;

    public UiSkin(SpriteBatch batch, ContentBank art, PlayerSprites players)
    {
        _batch = batch;
        _art = art;
        _players = players;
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

    /// <summary>Darkens the whole window, including any bars beside the canvas.</summary>
    public void Dim(float alpha) => Fill(View.Covered, Color.Black * alpha);

    public void WoodFrame(UiRect r) =>
        NineSlice(WindowFrame, 12, new Rectangle(r.X, r.Y, r.W, r.H), Color.White);

    public void ParchmentPanel(UiRect r)
    {
        Fill(r, Parchment);
        Stroke(r, WoodDark);
        Fill(r.X + 3, r.Y + 3, r.W - 6, 2, Cream);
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
        var text = Cream;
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
        Fill(r.Right - hw - 3, r.Bottom - 16, hw, 14, Ink * 0.78f);
        Text(hint, r.Right - hw, r.Bottom - 15, 1, Cream);
    }

    public void MiniBar(int x, int y, int w, int h, float ratio, UiBar bar)
    {
        Fill(x, y, w, h, WoodDark);
        DrawHorizontalBar(BarSrc(bar), new UiRect(x, y, w, h), ratio);
        Stroke(x, y, w, h, Ink);
    }

    public void ColorBar(int x, int y, int w, int h, float ratio, Color fill)
    {
        Fill(x, y, w, h, new Color(56, 32, 20));
        var clamped = Math.Clamp(ratio, 0f, 1f);
        var fw = (int)MathF.Round(w * clamped);
        if (fw > 0)
        {
            Fill(x, y, fw, h, fill);
            Fill(x, y + 1, fw, 2, Color.White * 0.25f);
        }
        Stroke(x, y, w, h, Ink);
    }

    /// <summary>A thick wooden frame around plain paper. The grain of the paper is left out, because words go on it.</summary>
    public void TalkFrame(UiRect r)
    {
        const int scale = 3, corner = 8, edge = 5;
        const int c = corner * scale;
        var f = TooltipFrame with { Height = 47 };
        Fill(r.X + 8, r.Y + 8, r.W, r.H, Ink * 0.35f);
        Fill(r.Inset(edge * scale - 2), Paper);
        for (var x = r.X + c; x < r.Right - c; x += (f.Width - corner * 2) * scale)
        {
            var w = Math.Min(f.Width - corner * 2, (r.Right - c - x) / scale + 1);
            DrawSlice(f.X + corner, f.Y, w, edge, x, r.Y, w * scale, edge * scale, Color.White);
            DrawSlice(f.X + corner, f.Bottom - edge, w, edge, x, r.Bottom - edge * scale, w * scale, edge * scale, Color.White);
        }
        for (var y = r.Y + c; y < r.Bottom - c; y += (f.Height - corner * 2) * scale)
        {
            var h = Math.Min(f.Height - corner * 2, (r.Bottom - c - y) / scale + 1);
            DrawSlice(f.X, f.Y + corner, edge, h, r.X, y, edge * scale, h * scale, Color.White);
            DrawSlice(f.Right - edge, f.Y + corner, edge, h, r.Right - edge * scale, y, edge * scale, h * scale, Color.White);
        }
        DrawSlice(f.X, f.Y, corner, corner, r.X, r.Y, c, c, Color.White);
        DrawSlice(f.Right - corner, f.Y, corner, corner, r.Right - c, r.Y, c, c, Color.White);
        DrawSlice(f.X, f.Bottom - corner, corner, corner, r.X, r.Bottom - c, c, c, Color.White);
        DrawSlice(f.Right - corner, f.Bottom - corner, corner, corner, r.Right - c, r.Bottom - c, c, c, Color.White);
    }

    /// <summary>A carved wooden sign, for a name.</summary>
    public void WoodPlate(UiRect r)
    {
        const int cap = 8, scale = 3;
        var src = ButtonGold;
        Fill(r.X + 4, r.Y + 5, r.W, r.H, Ink * 0.35f);
        for (var x = r.X + cap * scale; x < r.Right - cap * scale; x += (src.Width - cap * 2) * scale)
        {
            var w = Math.Min(src.Width - cap * 2, (r.Right - cap * scale - x) / scale + 1);
            DrawSlice(src.X + cap, src.Y, w, src.Height, x, r.Y, w * scale, r.H, Color.White);
        }
        DrawSlice(src.X, src.Y, cap, src.Height, r.X, r.Y, cap * scale, r.H, Color.White);
        DrawSlice(src.Right - cap, src.Y, cap, src.Height, r.Right - cap * scale, r.Y, cap * scale, r.H, Color.White);
    }

    /// <summary>Draws a cast member facing the camera. Rows 0 and 1 are the two players, in whatever they wear.</summary>
    public void Portrait(int row, int x, int y, int w, int h) => Portrait(new CastLook(CastSheet.Act1, row), x, y, w, h);

    /// <summary>Draws one frame of a player's walk row.</summary>
    public void Player(PlayerSheet sheet, Direction facing, int frame, int x, int y, int w, int h) =>
        _batch.Draw(sheet.Texture, new Rectangle(x, y, w, h), sheet.WalkFrame(facing, frame), Color.White);

    /// <summary>Draws a player's head and collar at a whole pixel scale. A dip lowers the head by that many art pixels.</summary>
    public void PlayerFace(PlayerSheet sheet, int x, int y, int scale, int dip = 0)
    {
        var src = sheet.WalkFrame(Direction.S, 0);
        _batch.Draw(sheet.Texture, new Rectangle(x, y + dip * scale, src.Width * scale, (HudLayout.FaceRows - dip) * scale), new Rectangle(src.X, src.Y + 1, src.Width, HudLayout.FaceRows - dip), Color.White);
    }

    public void Face(CastLook look, int x, int y, int scale, int dip = 0) => PlayerFace(_players.SheetOf(look), x, y, scale, dip);

    public void Portrait(CastLook look, int x, int y, int w, int h) => Player(_players.SheetOf(look), Direction.S, 0, x, y, w, h);

    public void Image(Texture2D texture, Rectangle src, int x, int y, int scale, Color? tint = null) =>
        _batch.Draw(texture, new Rectangle(x, y, src.Width * scale, src.Height * scale), src, tint ?? Color.White);

    public PlayerSheet SheetOf(CastLook look) => _players.SheetOf(look);

    /// <summary>The front gate in the evening, twice life size, with the path at the bottom of the frame.</summary>
    public void GateView(UiRect picture)
    {
        var gate = _art.Act1Title ?? _art.Title;
        var (w, h) = (picture.W / 2, picture.H / 2);
        _batch.Draw(gate, new Rectangle(picture.X, picture.Y, picture.W, picture.H), new Rectangle((gate.Width - w) / 2, gate.Height - h, w, h), Color.White);
    }

    /// <summary>A straight line of small squares, for string and chalk.</summary>
    public void Line(int x0, int y0, int x1, int y1, int thickness, Color color)
    {
        var steps = Math.Max(1, Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)) / Math.Max(1, thickness / 2));
        for (var i = 0; i <= steps; i++)
            Fill(x0 + (x1 - x0) * i / steps - thickness / 2, y0 + (y1 - y0) * i / steps - thickness / 2, thickness, thickness, color);
    }

    public void Act1Icon(Rectangle src, int x, int y, int w, int h, Color? tint = null)
    {
        if (_art.Act1Ui == null) return;
        _batch.Draw(_art.Act1Ui, new Rectangle(x, y, w, h), src, tint ?? Color.White);
    }

    public void SkillIcon(SkillId skill, int x, int y, int size = 24)
    {
        if (_art.Act1Ui != null)
        {
            _batch.Draw(_art.Act1Ui, new Rectangle(x, y, size, size), Act1Atlas.SkillIcon(skill), Color.White);
        }
    }

    public void Act1VfxIcon(int col, int row, int x, int y, int w, int h, Color? tint = null)
    {
        if (_art.Act1Vfx == null) return;
        _batch.Draw(_art.Act1Vfx, new Rectangle(x, y, w, h), Act1Atlas.VfxRect(col, row), tint ?? Color.White);
    }

    public void Heart(int x, int y, bool filled, int scale = 1)
    {
        var c = filled ? new Color(216, 66, 76) : new Color(176, 144, 114);
        Part(1, 0, 4, 3);
        Part(7, 0, 4, 3);
        Part(0, 2, 12, 4);
        Part(2, 6, 8, 2);
        Part(4, 8, 4, 2);

        void Part(int px, int py, int w, int h) => Fill(x + px * scale, y + py * scale, w * scale, h * scale, c);
    }

    /// <summary>The star that goes beside a name on the Dean's List.</summary>
    public void GoldStar(int x, int y, int scale)
    {
        var star = CozyArt.Cells["gold_star"];
        Image(_art.Cozy, new Rectangle(star.X, star.Y, star.W, star.H), x, y, scale);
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
                Text("?", x + size / 2 - 3, y + 4, 1, Ink);
                return;
            case UiGlyph.CaseBoard:
                Fill(x + 3, y + 3, size - 6, size - 6, Parchment);
                Stroke(x + 3, y + 3, size - 6, size - 6, Ink);
                Fill(x + 6, y + 6, 4, 4, AlertRed);
                Fill(x + size - 10, y + size - 10, 4, 4, AlertRed);
                Fill(x + 9, y + 9, size - 18, 2, AlertRed);
                return;
            case UiGlyph.Skills:
                KitIcon(IconPrestige, x, y, size);
                return;
            case UiGlyph.People:
                KitIcon(TabPeople, x, y, size);
                return;
            case UiGlyph.Map:
                KitIcon(TabMap, x, y, size);
                return;
            case UiGlyph.Dorm:
                KitIcon(TabBag, x, y, size);
                return;
            case UiGlyph.Settings:
                KitIcon(TabGear, x, y, size);
                return;
            case UiGlyph.Sidekick:
                KitIcon(TabPeople, x, y, size);
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(glyph), glyph, null);
        }
    }

    public static UiGlyph TabGlyph(MenuTab tab) => tab switch
    {
        MenuTab.CaseBoard => UiGlyph.CaseBoard,
        MenuTab.Skills => UiGlyph.Skills,
        MenuTab.Relationships => UiGlyph.People,
        MenuTab.Map => UiGlyph.Map,
        MenuTab.Dorm => UiGlyph.Dorm,
        MenuTab.Settings => UiGlyph.Settings,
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

    /// <summary>Body text at any size, in design pixels.</summary>
    public void Body(string text, int x, int y, int px, int advance, Color color) => _art.Body.Draw(_batch, text, x, y, color, View.Scale, px, advance);

    public void HudText(string text, int x, int y, int scale, Color color)
    {
        if (scale >= 2) Text(text, x + scale, y + scale, scale, Ink * 0.45f);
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
            _art.Body.Draw(_batch, text, x, y, color, View.Scale);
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
