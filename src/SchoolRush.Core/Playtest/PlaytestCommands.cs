namespace SchoolRush.Core;

public enum PlaytestCommand { Menu, GodMode, Heal, SkipBeat, Slower, Faster, AutoPlay, FreezeClock, Physics, Screenshot, Save, Load }

/// <summary>A playtest tool with its key, or null when it is only in the menu. Key names are the ones MonoGame uses.</summary>
public sealed record PlaytestTool(PlaytestCommand Command, string? Key, string Label, string About);

public static class PlaytestTools
{
    /// <summary>Opens the menu too, for keyboards whose function keys do something else, as on a Mac.</summary>
    public const string SecondMenuKey = "OemTilde";

    public static readonly PlaytestTool Menu = new(PlaytestCommand.Menu, "F9", "Menu", "Opens and closes this menu.");

    /// <summary>What the Assists page lists, in order.</summary>
    public static readonly IReadOnlyList<PlaytestTool> All =
    [
        new(PlaytestCommand.GodMode, "F2", "God mode", "Nothing hurts or tires you. The first Rocco fight is still lost, because the story needs that."),
        new(PlaytestCommand.Heal, "F3", "Heal", "Fills everyone's health and stamina."),
        new(PlaytestCommand.SkipBeat, "F4", "Skip beat", "Finishes the line, walk, round or fight you are in. A question gets the highlighted answer."),
        new(PlaytestCommand.AutoPlay, "F8", "Auto-play", "Walks, talks and fights for you by the same rules as a player, until you press F8 again."),
        new(PlaytestCommand.Slower, "F6", "Slower", "Down to a quarter of the usual speed."),
        new(PlaytestCommand.Faster, "F7", "Faster", "Up to four times the usual speed."),
        new(PlaytestCommand.FreezeClock, null, "Stop the clock", "Holds the time of day."),
        new(PlaytestCommand.Physics, "F10", "Physics view", "Shows what is solid, everyone's feet, doors, reach, sort lines, facing and paths."),
        new(PlaytestCommand.Screenshot, "F12", "Screenshot", "Saves a picture of the game without this menu, named by date and time."),
        new(PlaytestCommand.Save, "F5", "Save playtest", "Saves to a playtest file of its own. Your real save is never touched."),
        new(PlaytestCommand.Load, null, "Load playtest", "Goes back to the last playtest save.")
    ];

    /// <summary>What the strip along the bottom of the screen reminds of.</summary>
    public const string KeyHints = "F2 God  F3 Heal  F4 Skip beat  F5 Save  F6/F7 Speed  F8 Auto-play  F9 Menu  F10 Physics  F12 Screenshot";
}
