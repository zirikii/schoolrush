using System.Globalization;

namespace SchoolRush.Core;

/// <summary>One line of a scripted playtest.</summary>
public abstract record ScriptStep
{
    public sealed record Wait(float Seconds) : ScriptStep;

    /// <summary>Holds keys down together. Key names are the ones MonoGame uses, such as F9, D, Space or LeftShift.</summary>
    public sealed record Hold(string[] Keys, float Seconds) : ScriptStep;

    /// <summary>Holds the walking keys until the player is at a place on the map, going round whatever is in the way.</summary>
    public sealed record WalkTo(float X, float Y) : ScriptStep;

    /// <summary>Glides the mouse to a place on the 1600x960 picture and clicks, or just points when <paramref name="Click"/> is off.</summary>
    public sealed record PointAt(int X, int Y, bool Click) : ScriptStep;

    /// <summary>Glides the mouse to a named control of the playtest menu, such as jump:2.3.2, and clicks it.</summary>
    public sealed record ClickOn(string Name) : ScriptStep;

    /// <summary>Lets the auto-player have the controls.</summary>
    public sealed record AutoPlay(float Seconds) : ScriptStep;

    /// <summary>Plays the song that comes up next, with the keys a player would press. A skill of 1 never misses.</summary>
    public sealed record Perform(float Skill) : ScriptStep;

    /// <summary>Shows a note to whoever watches the recording. An empty one takes the last note away.</summary>
    public sealed record Say(string Text) : ScriptStep;
}

/// <summary>
/// Reads the scripts that drive the game for recorded playtests. A script is plain text with one step on each line, and
/// it presses the same keys and buttons a person would, so it runs the same on every system.
/// </summary>
public static class InputScript
{
    private const float TapSeconds = 0.08f;

    public const string Help =
        """
        wait 1.5            do nothing for a while
        press F9            tap a key
        hold D 2            hold a key; hold D+LeftShift 2 holds two
        walk 18 11.5        walk to a place on the map, in tiles
        click 800 400       glide the mouse there and click (the picture is 1600 x 960)
        point 800 400       glide the mouse there
        click jump:2.3.2    click a control of the playtest menu by its name
        play 20             let the auto-player take over for 20 seconds
        perform 0.9         play the next song of a practice or a recital; 1 never misses a note
        say Some words      show a note on the recording
        # a comment
        """;

    /// <summary>Reads a script. Throws a <see cref="FormatException"/> that names the line when one makes no sense.</summary>
    public static IReadOnlyList<ScriptStep> Parse(string text)
    {
        var steps = new List<ScriptStep>();
        var lines = text.ReplaceLineEndings("\n").Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            steps.Add(ParseLine(line) ?? throw new FormatException($"Line {i + 1} of the script makes no sense: \"{line}\". A script has lines like these:\n{Help}"));
        }
        return steps;
    }

    private static ScriptStep? ParseLine(string line)
    {
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words switch
        {
            ["wait", var time] when Number(time) is { } seconds => new ScriptStep.Wait(seconds),
            ["press", var key] => new ScriptStep.Hold([key], TapSeconds),
            ["hold", var keys, var time] when Number(time) is { } seconds => new ScriptStep.Hold(keys.Split('+'), seconds),
            ["walk", var x, var y] when Number(x) is { } tileX && Number(y) is { } tileY => new ScriptStep.WalkTo(tileX, tileY),
            ["click", var x, var y] when Pixels(x, y) is { } at => new ScriptStep.PointAt(at.X, at.Y, Click: true),
            ["point", var x, var y] when Pixels(x, y) is { } at => new ScriptStep.PointAt(at.X, at.Y, Click: false),
            ["click", _] => new ScriptStep.ClickOn(words[1]),
            ["click", var name, ..] when name.Contains(':') => new ScriptStep.ClickOn(line["click".Length..].Trim()),
            ["play", var time] when Number(time) is { } seconds => new ScriptStep.AutoPlay(seconds),
            ["perform", var skill] when Number(skill) is <= 1f and var hits => new ScriptStep.Perform(hits),
            ["say", ..] => new ScriptStep.Say(line["say".Length..].Trim()),
            _ => null
        };
    }

    private static float? Number(string word) =>
        float.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && number >= 0f ? number : null;

    private static (int X, int Y)? Pixels(string x, string y) =>
        int.TryParse(x, out var px) && int.TryParse(y, out var py) && HudLayout.FullView().Contains(px, py) ? (px, py) : null;
}
