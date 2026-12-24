namespace SchoolRush.Core;

public enum CustomizerButton { TurnLeft, Walk, TurnRight, Random, Reset, Undo, Back, Done }

/// <summary>Where everything sits in the character customizer, on the 1600x960 HUD canvas.</summary>
public static class CustomizerLayout
{
    public const int PreviewScale = 8;
    public const int ThumbScale = 2;
    public const int LabelHeight = 22;
    private const int SwatchSize = 36;
    private const int SwatchRowHeight = 66;
    private const int ThumbRowHeight = 104;
    private const int Gap = 8;

    public static UiRect Window => new(170, 44, 1260, 872);
    public static UiRect PreviewPanel => new(202, 104, 336, 716);
    public static UiRect AliasBox => new(218, 138, 304, 36);
    public static UiRect Character => new(PreviewPanel.CenterX - 128, 196, 32 * PreviewScale, 64 * PreviewScale);
    public static UiRect OptionsPanel => new(554, 150, 844, 484);
    public static UiRect PresetsPanel => new(554, 646, 844, 174);

    public static UiRect Tab(AppearanceTab tab) => new(OptionsPanel.X + (int)tab * 176, 104, 168, 40);

    public static UiRect Row(AppearanceTab tab, int row)
    {
        var options = CustomizerState.OptionsIn(tab);
        var y = OptionsPanel.Y + 8;
        for (var i = 0; i < row; i++) y += RowHeight(options[i]);
        return new(OptionsPanel.X + 8, y, OptionsPanel.W - 16, RowHeight(options[row]) - 4);
    }

    public static UiRect Choice(AppearanceTab tab, int row, int index)
    {
        var area = Row(tab, row);
        var isSwatch = CustomizerState.OptionsIn(tab)[row].Swatch != null;
        var (w, h) = isSwatch ? (SwatchSize + 12, SwatchSize) : (32 * ThumbScale + 12, HudLayout.FaceRows * ThumbScale + 4);
        return new(area.X + 10 + index * (w + Gap), area.Y + LabelHeight, w, h);
    }

    public static UiRect Preset(int index)
    {
        const int w = 112;
        return new(PresetsPanel.X + 10 + index * (w + 6), PresetsPanel.Y + 30, w, 134);
    }

    public static UiRect Button(CustomizerButton button) => button switch
    {
        CustomizerButton.TurnLeft => new(218, 744, 60, 36),
        CustomizerButton.Walk => new(286, 744, 168, 36),
        CustomizerButton.TurnRight => new(462, 744, 60, 36),
        CustomizerButton.Random => new(202, 844, 170, 44),
        CustomizerButton.Reset => new(384, 844, 150, 44),
        CustomizerButton.Undo => new(546, 844, 150, 44),
        CustomizerButton.Back => new(1060, 844, 160, 44),
        CustomizerButton.Done => new(1232, 844, 166, 44),
        _ => throw new ArgumentOutOfRangeException(nameof(button), button, null)
    };

    private static int RowHeight(AppearanceOption option) => option.Swatch != null ? SwatchRowHeight : ThumbRowHeight;
}
