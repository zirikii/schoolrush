using System.Text.Json;
using System.Text.Json.Serialization;

namespace SchoolRush.Core;

public enum GameAction
{
    MoveUp,
    MoveDown,
    MoveLeft,
    MoveRight,
    Dash,
    Interact,
    PopQuiz,
    Rotate,
    Bell,
    Menu,
    Mute,
    Pause
}

public sealed class GameSettings
{
    public static readonly GameAction[] BindableActions =
    [
        GameAction.MoveUp,
        GameAction.MoveDown,
        GameAction.MoveLeft,
        GameAction.MoveRight,
        GameAction.Dash,
        GameAction.Interact,
        GameAction.PopQuiz,
        GameAction.Rotate,
        GameAction.Bell,
        GameAction.Menu,
        GameAction.Mute
    ];

    public static readonly float[] ScaleSteps = [0.75f, 1f, 1.25f];

    public float Volume { get; set; } = 0.8f;
    public bool Muted { get; set; }
    public float WindowScale { get; set; } = 1f;
    public bool Fullscreen { get; set; }
    public Dictionary<GameAction, string> Bindings { get; set; } = DefaultBindings();

    public static Dictionary<GameAction, string> DefaultBindings() => new()
    {
        [GameAction.MoveUp] = "W",
        [GameAction.MoveDown] = "S",
        [GameAction.MoveLeft] = "A",
        [GameAction.MoveRight] = "D",
        [GameAction.Dash] = "LeftShift",
        [GameAction.Interact] = "Space",
        [GameAction.PopQuiz] = "Q",
        [GameAction.Rotate] = "R",
        [GameAction.Bell] = "C",
        [GameAction.Menu] = "E",
        [GameAction.Mute] = "M",
        [GameAction.Pause] = "Escape"
    };

    public void Clamp()
    {
        Volume = Math.Clamp(Volume, 0f, 1f);
        WindowScale = ScaleSteps.OrderBy(step => Math.Abs(step - WindowScale)).First();
        foreach (var action in DefaultBindings())
        {
            if (!Bindings.ContainsKey(action.Key) || string.IsNullOrWhiteSpace(Bindings[action.Key]))
            {
                Bindings[action.Key] = action.Value;
            }
        }
    }

    public void NudgeVolume(float delta)
    {
        Volume = Math.Clamp(Volume + delta, 0f, 1f);
        if (Volume > 0f) Muted = false;
    }

    public void CycleScale(int direction)
    {
        var idx = Array.IndexOf(ScaleSteps, WindowScale);
        if (idx < 0) idx = 1;
        idx = Math.Clamp(idx + Math.Sign(direction), 0, ScaleSteps.Length - 1);
        WindowScale = ScaleSteps[idx];
    }

    public bool TryBind(GameAction action, string keyName)
    {
        if (string.IsNullOrWhiteSpace(keyName)) return false;
        if (action == GameAction.Pause) return false;
        foreach (var pair in Bindings)
        {
            if (pair.Key != action && string.Equals(pair.Value, keyName, StringComparison.OrdinalIgnoreCase))
            {
                Bindings[pair.Key] = Bindings[action];
                break;
            }
        }
        Bindings[action] = keyName;
        return true;
    }

    public string KeyName(GameAction action) =>
        Bindings.TryGetValue(action, out var name) ? name : DefaultBindings()[action];

    public string ToJson()
    {
        Clamp();
        return JsonSerializer.Serialize(this, JsonOptions);
    }

    public static GameSettings FromJson(string json)
    {
        var loaded = JsonSerializer.Deserialize<GameSettings>(json, JsonOptions) ?? new GameSettings();
        loaded.Bindings ??= DefaultBindings();
        loaded.Clamp();
        return loaded;
    }

    public static string DefaultPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SchoolRush", "settings.json");

    public static GameSettings Load(string? path = null)
    {
        path ??= DefaultPath;
        try
        {
            if (File.Exists(path)) return FromJson(File.ReadAllText(path));
        }
        catch (Exception)
        {
            // Keep defaults when the settings file is missing or unreadable.
        }
        var fresh = new GameSettings();
        fresh.Clamp();
        return fresh;
    }

    public void Save(string? path = null)
    {
        path ??= DefaultPath;
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path, ToJson());
        }
        catch (Exception)
        {
            // Settings stay in memory if the disk write fails.
        }
    }

    public static string ActionLabel(GameAction action) => action switch
    {
        GameAction.MoveUp => "Move up",
        GameAction.MoveDown => "Move down",
        GameAction.MoveLeft => "Move left",
        GameAction.MoveRight => "Move right",
        GameAction.Dash => "Sprint / Dodge",
        GameAction.Interact => "Interact / Talk",
        GameAction.PopQuiz => "Use Gadget / Action",
        GameAction.Rotate => "Toggle Sidekick",
        GameAction.Bell => "Quick Case Board",
        GameAction.Menu => "Journal Menu",
        GameAction.Mute => "Mute",
        GameAction.Pause => "Pause / Menu",
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, null)
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };
}
