using Microsoft.Xna.Framework.Input;
using SchoolRush.Core;
using Key = Microsoft.Xna.Framework.Input.Keys;

namespace SchoolRush;

/// <summary>Works the keyboard and mouse from an <see cref="InputScript"/>, in place of the real ones.</summary>
public sealed class ScriptPlayer
{
    private const float GlideSeconds = 0.5f;
    private const float RestSeconds = 0.15f;
    private const float ClickSeconds = 0.12f;
    /// <summary>Keys come up in between, or pressing the same one twice would look like holding it.</summary>
    private const float ReleaseSeconds = 0.05f;
    private const float LabelSeconds = 1.2f;
    private const float LongestWalk = 20f;
    private const float NoteSeconds = 0.06f;
    /// <summary>A recital fills the room before it starts.</summary>
    private const float LongestWaitForSong = 60f;

    private readonly IReadOnlyList<ScriptStep> _steps;
    private int _index;
    private float _time;
    private (float X, float Y) _from = (HudLayout.DesignWidth / 2f, HudLayout.DesignHeight / 2f);
    private (float X, float Y) _pointer = (HudLayout.DesignWidth / 2f, HudLayout.DesignHeight / 2f);
    private (float X, float Y)? _target;
    private float _labelLeft;
    private bool _playing;
    private float _keyLeft;
    private Key _noteKey;

    private ScriptPlayer(IReadOnlyList<ScriptStep> steps) => _steps = steps;

    public bool Done => _index >= _steps.Count;

    public KeyboardState Keys { get; private set; }

    public bool ButtonDown { get; private set; }

    public MouseState Mouse => new((int)_pointer.X, (int)_pointer.Y, 0, ButtonDown ? ButtonState.Pressed : ButtonState.Released, default, default, default, default);

    public bool AutoPlay => !Done && _steps[_index] is ScriptStep.AutoPlay;

    /// <summary>The note on screen for whoever watches.</summary>
    public string Note { get; private set; } = "";

    /// <summary>The keys being pressed, or pressed a moment ago.</summary>
    public string? KeyLabel { get; private set; }

    public static ScriptPlayer Load(string path)
    {
        try
        {
            var steps = InputScript.Parse(File.ReadAllText(path));
            foreach (var key in steps.OfType<ScriptStep.Hold>().SelectMany(h => h.Keys))
                if (!InputMap.TryParse(key, out _)) throw new PlaytestException($"The script presses \"{key}\", which is not the name of a key.");
            return new ScriptPlayer(steps);
        }
        catch (Exception e) when (e is IOException or FormatException or UnauthorizedAccessException)
        {
            throw new PlaytestException($"The script {path} could not be used. {e.Message}");
        }
    }

    /// <param name="find">Gives the place of a named control of the playtest menu.</param>
    /// <param name="route">Gives the keys that take the player towards a place on the map, or null once they are there.</param>
    /// <param name="song">The song the player has in their hands, or null.</param>
    public void Step(float dt, Func<string, UiRect> find, Func<float, float, Keys[]?> route, RhythmSession? song)
    {
        _labelLeft -= dt;
        if (_labelLeft <= 0f) KeyLabel = null;
        Keys = default;
        ButtonDown = false;
        while (!Done && Run(_steps[_index], find, route, song, dt)) Next();
        _time += dt;
    }

    private void Next() => (_index, _time, _target, _from) = (_index + 1, 0f, null, _pointer);

    /// <summary>Returns true once the step is over.</summary>
    private bool Run(ScriptStep step, Func<string, UiRect> find, Func<float, float, Keys[]?> route, RhythmSession? song, float dt)
    {
        switch (step)
        {
            case ScriptStep.Wait wait:
                return _time >= wait.Seconds;
            case ScriptStep.AutoPlay play:
                return _time >= play.Seconds;
            case ScriptStep.Say say:
                Note = say.Text;
                return true;
            case ScriptStep.Hold hold:
                if (_time >= hold.Seconds) return _time >= hold.Seconds + ReleaseSeconds;
                Keys = new KeyboardState([.. hold.Keys.Select(k => InputMap.TryParse(k, out var key) ? key : throw new ArgumentOutOfRangeException(nameof(step), k, null))]);
                (KeyLabel, _labelLeft) = (string.Join(" + ", hold.Keys), LabelSeconds);
                return false;
            case ScriptStep.WalkTo walk:
                if (route(walk.X, walk.Y) is not { } keys) return true;
                if (_time > LongestWalk) throw new PlaytestException($"The script walks to ({walk.X}, {walk.Y}), but the player never got there.");
                Keys = new KeyboardState(keys);
                return false;
            case ScriptStep.Perform perform:
                return Perform(perform.Skill, song, dt);
            case ScriptStep.PointAt point:
                _target ??= (point.X, point.Y);
                return Glide(point.Click);
            case ScriptStep.ClickOn control:
                if (_target == null)
                {
                    var area = find(control.Name);
                    _target = (area.CenterX, area.CenterY);
                }
                return Glide(click: true);
            default:
                throw new ArgumentOutOfRangeException(nameof(step), step, null);
        }
    }

    private bool Perform(float skill, RhythmSession? song, float dt)
    {
        if (song is not { Finished: false })
        {
            // The song is over, unless it has not begun.
            if (!_playing) return _time > LongestWaitForSong ? throw new PlaytestException("The script performs a song, but nobody started one.") : false;
            _playing = false;
            return true;
        }
        _playing = true;
        _keyLeft -= dt;
        var lane = RhythmBot.LaneToPress(song, skill);
        if (lane < 0)
        {
            if (_keyLeft > 0f) Keys = new KeyboardState(_noteKey);
            return false;
        }
        // One frame with nothing down, so the same key twice is two presses.
        if (_keyLeft > 0f && _noteKey == KeyFor(lane, song.Easy))
        {
            _keyLeft = 0f;
            return false;
        }
        (_noteKey, _keyLeft) = (KeyFor(lane, song.Easy), NoteSeconds);
        Keys = new KeyboardState(_noteKey);
        (KeyLabel, _labelLeft) = (_noteKey.ToString(), 0.3f);
        return false;
    }

    private static Key KeyFor(int lane, bool easy) =>
        easy ? Key.Space : lane switch { 0 => Key.A, 1 => Key.S, _ => Key.D };

    private bool Glide(bool click)
    {
        var (x, y) = _target!.Value;
        var t = Math.Clamp(_time / GlideSeconds, 0f, 1f);
        var eased = t * t * (3f - 2f * t);
        _pointer = (_from.X + (x - _from.X) * eased, _from.Y + (y - _from.Y) * eased);
        const float down = GlideSeconds + RestSeconds;
        ButtonDown = click && _time is >= down and < down + ClickSeconds;
        return _time >= down + ClickSeconds + RestSeconds;
    }
}
