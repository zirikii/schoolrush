namespace SchoolRush.Core;

/// <summary>
/// On-screen names for the shortcuts that differ on a Mac. macOS keeps F11 for Show Desktop and Ctrl+arrows for
/// switching spaces, so the game takes Ctrl+Cmd+F and Option there as well.
/// </summary>
public static class KeyHints
{
    public static string Sneak { get; } = OperatingSystem.IsMacOS() ? "[Ctrl] or [Option]" : "[Ctrl]";
    public static string FullScreen { get; } = OperatingSystem.IsMacOS() ? "[Ctrl+Cmd+F or Option+Enter]" : "[F11 or Alt+Enter]";
}
