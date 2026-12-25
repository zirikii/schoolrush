namespace SchoolRush.Core;

/// <summary>
/// The per-user folder for saves and settings: %LOCALAPPDATA%\SchoolRush on Windows, ~/.local/share/SchoolRush
/// (or under XDG_DATA_HOME) on Linux, and ~/Library/Application Support/SchoolRush on macOS.
/// </summary>
public static class UserData
{
    // Without DoNotVerify a new Linux account, which has no ~/.local/share yet, gets an empty path back
    // and its saves would land in whatever folder the game was started from.
    public static string Folder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), "SchoolRush");
}
