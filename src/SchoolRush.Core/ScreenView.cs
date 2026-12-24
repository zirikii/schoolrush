namespace SchoolRush.Core;

/// <summary>
/// Where the design canvas sits in a window of any shape: as large as fits, centred, never stretched.
/// Drawing and mouse hit-testing both go through this, so they cannot disagree.
/// </summary>
public readonly record struct ScreenView(int WindowW, int WindowH, float Scale, int OffsetX, int OffsetY)
{
    /// <summary>Keeps the enlarged world within the 4096 pixels any graphics card can hold.</summary>
    private const int MaxWorldPrescale = 5;

    public static ScreenView Fit(int windowW, int windowH)
    {
        var w = Math.Max(1, windowW);
        var h = Math.Max(1, windowH);
        var scale = Math.Min(w / (float)HudLayout.DesignWidth, h / (float)HudLayout.DesignHeight);
        return new ScreenView(w, h, scale,
            (w - (int)MathF.Round(HudLayout.DesignWidth * scale)) / 2,
            (h - (int)MathF.Round(HudLayout.DesignHeight * scale)) / 2);
    }

    /// <summary>The whole window in canvas units, including the bars beside the canvas.</summary>
    public UiRect Covered
    {
        get
        {
            var left = (int)MathF.Ceiling(OffsetX / Scale) + 1;
            var top = (int)MathF.Ceiling(OffsetY / Scale) + 1;
            return new UiRect(-left, -top, HudLayout.DesignWidth + left * 2, HudLayout.DesignHeight + top * 2);
        }
    }

    /// <summary>
    /// Whole multiple the world is enlarged by before it is fitted to the window. One means it can be drawn
    /// straight to the window, because every art pixel already covers a whole number of screen pixels.
    /// </summary>
    public int WorldPrescale
    {
        get
        {
            var zoom = Scale * Constants.DefaultZoom;
            return MathF.Abs(zoom - MathF.Round(zoom)) < 0.001f ? 1 : Math.Clamp((int)MathF.Ceiling(zoom), 1, MaxWorldPrescale);
        }
    }

    /// <summary>
    /// The canvas point under the centre of a window pixel, which is also the point that decides what gets drawn there.
    /// Points on the bars land outside the canvas.
    /// </summary>
    public (int X, int Y) ToCanvas(int windowX, int windowY) =>
        ((int)MathF.Floor((windowX + 0.5f - OffsetX) / Scale), (int)MathF.Floor((windowY + 0.5f - OffsetY) / Scale));
}
