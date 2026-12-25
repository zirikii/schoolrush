namespace SchoolRush.Core;

/// <summary>
/// Where speech goes on the 1600x960 HUD canvas: always along the bottom, whoever is talking and wherever they stand.
/// Story scenes and ordinary talks use the full panel. In a fight a smaller one sits in the same place, beside the hotbar.
/// </summary>
public static class DialogueLayout
{
    public const int TextPx = 22;
    public const int TextAdvance = 13;
    public const int LineStep = 30;

    /// <summary>What fits in the full panel: characters across, and lines down.</summary>
    public const int TextChars = 75;
    public const int TextLines = 4;
    public const int RemarkChars = 55;
    public const int RemarkLines = 2;

    public const int ChoicePx = 18;
    public const int ChoiceAdvance = 11;
    public const int ChoiceChars = 50;
    public const int ChoiceTextX = 48;

    public const int PortraitScale = 5;
    public const int RemarkPortraitScale = 3;
    public const int PlateOverhang = 30;
    public const int PlateH = 48;

    private const int Width = 1240;
    private const int Left = (HudLayout.DesignWidth - Width) / 2;
    private const int Bottom = HudLayout.DesignHeight - HudLayout.SafeInset;
    private const int FrameEdge = 6;
    private const int ChoiceH = 46;
    private const int ChoiceStep = 52;

    public static UiRect Panel => new(Left, Bottom - 212, Width, 212);

    /// <summary>The panel for something said in the middle of a fight. The gadget hotbar keeps its place to the right of it.</summary>
    public static UiRect RemarkPanel => new(Left, Bottom - 132, Width - CombatHotbar.W - 14, 132);

    /// <summary>The top of what a remark covers, name included. A fight stays above this line whether or not anyone is talking.</summary>
    public static int FightClearAbove => RemarkPanel.Y - PlateOverhang;

    public static UiRect CombatHotbar
    {
        get
        {
            var bar = HudLayout.Hotbar();
            return bar with { X = Left + Width - bar.W };
        }
    }

    public static UiRect ControlsPill => new(Left, Bottom - 30, RemarkPanel.W, 30);

    /// <summary>The picture frame at the left end of a panel. The face fills it at a whole pixel scale.</summary>
    public static UiRect Frame(UiRect panel, int scale)
    {
        var (w, h) = (WorldGeometry.ActorWidth * scale + FrameEdge * 2, HudLayout.FaceRows * scale + FrameEdge * 2);
        var margin = (panel.H - h) / 2;
        return new(panel.X + margin + 8, panel.Y + margin, w, h);
    }

    public static UiRect Face(UiRect frame) => frame.Inset(FrameEdge);

    /// <summary>Where the words start. A thing that is only described has no picture, so its words start further left.</summary>
    public static int TextX(UiRect panel, int scale, bool hasPortrait) => hasPortrait ? Frame(panel, scale).Right + 24 : panel.X + 40;

    public static int TextY(UiRect panel) => panel.Y + 36;

    /// <summary>The name on the top edge of the panel, right above the words. It is as wide as what is written on it.</summary>
    public static UiRect Plate(UiRect panel, int textX, int textWidth) => new(textX - 16, panel.Y - PlateOverhang, textWidth + 48, PlateH);

    /// <summary>Answers stack up from the panel, on the side away from the portrait.</summary>
    public static UiRect Choice(int index, int count)
    {
        const int w = ChoiceTextX + ChoiceChars * ChoiceAdvance + 16;
        return new(Panel.Right - w, Panel.Y - PlateOverhang - 10 - (count - index) * ChoiceStep, w, ChoiceH);
    }

    /// <summary>The top of everything a full panel covers, name included. The camera keeps people above this line.</summary>
    public static int ClearAbove => Panel.Y - PlateOverhang;

    /// <summary>
    /// Breaks a text into lines of whole words, as places in the text itself, so a half-revealed line already breaks
    /// where the finished one will.
    /// </summary>
    public static List<(int Start, int Length)> Wrap(string text, int maxChars)
    {
        var lines = new List<(int Start, int Length)>();
        var start = 0;
        while (text.Length - start > maxChars)
        {
            var space = text.LastIndexOf(' ', start + maxChars, maxChars + 1);
            if (space <= start)
            {
                lines.Add((start, maxChars));
                start += maxChars;
                continue;
            }
            lines.Add((start, space - start));
            start = space + 1;
        }
        lines.Add((start, text.Length - start));
        return lines;
    }
}
