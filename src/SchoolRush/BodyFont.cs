using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SchoolRush;

/// <summary>
/// HUD body text from Content/body-font.png: one pre-rasterized row per pixel
/// size, so text is drawn at the window's real output resolution instead of
/// being resampled with the 1600x960 canvas. Windows too large for the biggest
/// row use a smaller one enlarged by a whole number.
/// </summary>
public sealed class BodyFont
{
    public const int DesignPx = 13;
    public const int DesignAdvance = 8;
    public const int DesignBaseline = 9;
    public const int LineHeight = 15;

    private readonly Texture2D _atlas;
    private readonly int _first;
    private readonly int _count;
    private readonly SortedDictionary<int, Size> _sizes = new();

    private readonly record struct Size(int Y, int Advance, int CellW, int CellH, int Baseline, int Pad);

    public BodyFont(Texture2D atlas, string metricsJson)
    {
        _atlas = atlas;
        using var doc = JsonDocument.Parse(metricsJson);
        var root = doc.RootElement;
        _first = root.GetProperty("first").GetInt32();
        _count = root.GetProperty("count").GetInt32();
        foreach (var s in root.GetProperty("sizes").EnumerateArray())
        {
            _sizes[s.GetProperty("px").GetInt32()] = new Size(
                s.GetProperty("y").GetInt32(),
                s.GetProperty("advance").GetInt32(),
                s.GetProperty("cellW").GetInt32(),
                s.GetProperty("cellH").GetInt32(),
                s.GetProperty("baseline").GetInt32(),
                s.GetProperty("pad").GetInt32());
        }
    }

    public static int Width(string text) => text.Length * DesignAdvance;

    /// <summary>
    /// Draws <paramref name="text"/> with its top-left at design coordinates
    /// (x, y) while the batch applies <paramref name="viewScale"/>. The size and the
    /// width of a letter are in design pixels.
    /// </summary>
    public void Draw(SpriteBatch batch, string text, int x, int y, Color color, float viewScale, int px = DesignPx, int advance = DesignAdvance)
    {
        var (size, zoom) = Pick(px * viewScale);
        var inv = 1f / viewScale;
        var pitch = advance * viewScale;
        var baseline = (float)DesignBaseline * px / DesignPx;
        var top = MathF.Round((y + baseline) * viewScale) - size.Baseline * zoom;
        var left = MathF.Round(x * viewScale) - size.Pad * zoom;
        for (var i = 0; i < text.Length; i++)
        {
            var code = text[i] - _first;
            if (code < 0 || code >= _count) code = '?' - _first;
            var src = new Rectangle(code * size.CellW, size.Y, size.CellW, size.CellH);
            var ox = left + MathF.Round(i * pitch + (pitch - size.Advance * zoom) / 2);
            batch.Draw(_atlas, new Vector2(ox * inv, top * inv), src, color, 0f, Vector2.Zero, inv * zoom, SpriteEffects.None, 0f);
        }
    }

    private (Size Size, int Zoom) Pick(float px)
    {
        var zoom = Math.Max(1, (int)MathF.Ceiling(px / _sizes.Keys.Last()));
        var want = (int)MathF.Round(px / zoom);
        var best = _sizes.First();
        foreach (var pair in _sizes)
        {
            if (Math.Abs(pair.Key - want) < Math.Abs(best.Key - want)) best = pair;
        }
        return (best.Value, zoom);
    }
}
