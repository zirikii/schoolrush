namespace SchoolRush.Core;

public enum SettingKind
{
    Volume,
    Mute,
    WindowSize,
    FullScreen,
    Key
}

/// <param name="Action">What the key does, on a <see cref="SettingKind.Key"/> row only.</param>
public sealed record SettingRow(SettingKind Kind, MenuIcon Icon, string Label, GameAction? Action = null);

/// <summary>A titled run of rows in one of the two columns.</summary>
public sealed record SettingGroup(string Title, int Column, int FirstRow, int RowCount);

/// <summary>The rows of the Settings page, in the order the arrow keys go through them.</summary>
public static class SettingsPage
{
    public static readonly IReadOnlyList<SettingRow> Rows =
    [
        new(SettingKind.Volume, MenuIcon.Volume, "Volume"),
        new(SettingKind.Mute, MenuIcon.Mute, "Mute"),
        new(SettingKind.WindowSize, MenuIcon.WindowSize, "Window size"),
        new(SettingKind.FullScreen, MenuIcon.FullScreen, "Full screen"),
        .. GameSettings.BindableActions.Select(a => new SettingRow(SettingKind.Key, MenuIcons.For(a), GameSettings.ActionLabel(a), a))
    ];

    public static readonly IReadOnlyList<SettingGroup> Groups =
    [
        new("Sound", 0, 0, 2),
        new("Screen", 0, 2, 2),
        new("Walking keys", 0, 4, 4),
        new("Action keys", 1, 8, 7)
    ];

    public const string ListeningText = "Press a key...";

    /// <summary>What a row is set to, as shown at its right-hand end.</summary>
    public static string Value(SettingRow row, GameSettings settings, bool muted, GameAction? listeningFor) => row.Kind switch
    {
        SettingKind.Volume => $"{(int)MathF.Round(settings.Volume * 100)}%",
        SettingKind.Mute => muted ? "On" : "Off",
        SettingKind.WindowSize => $"{settings.WindowWidth} x {settings.WindowHeight}{(settings.Maximized ? " (maximized)" : "")}",
        SettingKind.FullScreen => settings.Fullscreen ? "On" : "Off",
        SettingKind.Key => listeningFor == row.Action ? ListeningText : settings.KeyName(row.Action!.Value),
        _ => throw new ArgumentOutOfRangeException(nameof(row), row.Kind, null)
    };
}
