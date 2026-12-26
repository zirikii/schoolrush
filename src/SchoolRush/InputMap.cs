using Microsoft.Xna.Framework.Input;
using SchoolRush.Core;

namespace SchoolRush;

public static class InputMap
{
    public static bool Down(KeyboardState keys, GameSettings settings, GameAction action) =>
        TryParse(settings.KeyName(action), out var key) && keys.IsKeyDown(key)
        || AlternateDown(keys, action);

    public static bool Pressed(KeyboardState keys, KeyboardState prev, GameSettings settings, GameAction action)
    {
        if (TryParse(settings.KeyName(action), out var key) && keys.IsKeyDown(key) && prev.IsKeyUp(key)) return true;
        return AlternatePressed(keys, prev, action);
    }

    /// <summary>Ctrl, and also Option on a Mac, where Ctrl with an arrow key switches spaces instead.</summary>
    public static bool SneakDown(KeyboardState keys) =>
        keys.IsKeyDown(Keys.LeftControl) || keys.IsKeyDown(Keys.RightControl)
        || OperatingSystem.IsMacOS() && (keys.IsKeyDown(Keys.LeftAlt) || keys.IsKeyDown(Keys.RightAlt));

    /// <summary>Ctrl+Cmd+F, the usual full screen shortcut on a Mac. SDL reports Cmd as the Windows key.</summary>
    public static bool MacFullScreenDown(KeyboardState keys) =>
        OperatingSystem.IsMacOS() && keys.IsKeyDown(Keys.F)
        && (keys.IsKeyDown(Keys.LeftControl) || keys.IsKeyDown(Keys.RightControl))
        && (keys.IsKeyDown(Keys.LeftWindows) || keys.IsKeyDown(Keys.RightWindows));

    public static string? FirstPressedKeyName(KeyboardState keys, KeyboardState prev)
    {
        foreach (var key in keys.GetPressedKeys())
        {
            if (prev.IsKeyDown(key)) continue;
            if (key is Keys.Escape or Keys.Tab) continue;
            return key.ToString();
        }
        return null;
    }

    /// <summary>The name characters whose keys went down this frame. Letters are lower case unless Shift is held.</summary>
    public static IEnumerable<char> TypedChars(KeyboardState keys, KeyboardState prev)
    {
        var shift = keys.IsKeyDown(Keys.LeftShift) || keys.IsKeyDown(Keys.RightShift);
        foreach (var key in keys.GetPressedKeys())
        {
            if (prev.IsKeyDown(key)) continue;
            if (key is >= Keys.A and <= Keys.Z) yield return (char)((shift ? 'A' : 'a') + (key - Keys.A));
            else if (key == Keys.D1 && shift) yield return '!';
            else if (key is >= Keys.D0 and <= Keys.D9 && !shift) yield return (char)('0' + (key - Keys.D0));
            else if (key is >= Keys.NumPad0 and <= Keys.NumPad9) yield return (char)('0' + (key - Keys.NumPad0));
            else if (key == Keys.Space) yield return ' ';
            else if (key is Keys.OemMinus or Keys.Subtract && !shift) yield return '-';
            else if (key == Keys.OemQuotes && !shift) yield return '\'';
            else if (key is Keys.OemPeriod or Keys.Decimal && !shift) yield return '.';
        }
    }

    public static bool TryParse(string name, out Keys key) => Enum.TryParse(name, true, out key);

    private static bool AlternateDown(KeyboardState keys, GameAction action) => action switch
    {
        GameAction.MoveUp => keys.IsKeyDown(Keys.Up),
        GameAction.MoveDown => keys.IsKeyDown(Keys.Down),
        GameAction.MoveLeft => keys.IsKeyDown(Keys.Left),
        GameAction.MoveRight => keys.IsKeyDown(Keys.Right),
        GameAction.Dash => keys.IsKeyDown(Keys.RightShift),
        GameAction.Interact => keys.IsKeyDown(Keys.Enter),
        GameAction.Menu => keys.IsKeyDown(Keys.Tab),
        GameAction.Pause => keys.IsKeyDown(Keys.Escape),
        GameAction.Bell => false,
        GameAction.PopQuiz => false,
        GameAction.Rotate => false,
        GameAction.Mute => false,
        GameAction.Planner => false,
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, null)
    };

    private static bool AlternatePressed(KeyboardState keys, KeyboardState prev, GameAction action) => action switch
    {
        GameAction.MoveUp => PressedKey(keys, prev, Keys.Up),
        GameAction.MoveDown => PressedKey(keys, prev, Keys.Down),
        GameAction.MoveLeft => PressedKey(keys, prev, Keys.Left),
        GameAction.MoveRight => PressedKey(keys, prev, Keys.Right),
        GameAction.Dash => PressedKey(keys, prev, Keys.RightShift),
        GameAction.Interact => PressedKey(keys, prev, Keys.Enter),
        GameAction.Menu => PressedKey(keys, prev, Keys.Tab),
        GameAction.Pause => PressedKey(keys, prev, Keys.Escape),
        GameAction.Bell => false,
        GameAction.PopQuiz => false,
        GameAction.Rotate => false,
        GameAction.Mute => false,
        GameAction.Planner => false,
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, null)
    };

    private static bool PressedKey(KeyboardState keys, KeyboardState prev, Keys key) =>
        keys.IsKeyDown(key) && prev.IsKeyUp(key);
}
