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
    Planner,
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
        GameAction.Planner,
        GameAction.Mute
    ];

    /// <summary>The full screen key. It cannot be bound to anything else.</summary>
    public const string ReservedKey = "F11";

    /// <summary>
    /// What an action gets when settings from an older version don't have it yet and its own key is already somebody
    /// else's. One more than there are actions, so there is always one left.
    /// </summary>
    private static readonly string[] SpareKeys = ["P", "N", "O", "U", "Y", "H", "I", "L", "K", "T", "X", "Z", "OemComma", "OemPeriod"];

    public float Volume { get; set; } = 0.8f;
    public bool Muted { get; set; }
    /// <summary>Size of the window when it is neither maximized nor full screen.</summary>
    public int WindowWidth { get; set; } = HudLayout.DesignWidth;
    public int WindowHeight { get; set; } = HudLayout.DesignHeight;
    public bool Maximized { get; set; }
    public bool Fullscreen { get; set; }
    public Dictionary<GameAction, string> Bindings { get; set; } = DefaultBindings();
    /// <summary>Story scenes played to the end on this computer. Only these offer to be skipped.</summary>
    public HashSet<SceneId> SeenScenes { get; set; } = [];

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
        [GameAction.Planner] = "J",
        [GameAction.Mute] = "M",
        [GameAction.Pause] = "Escape"
    };

    public void Clamp()
    {
        Volume = Math.Clamp(Volume, 0f, 1f);
        WindowWidth = Math.Max(WindowSizing.MinWidth, WindowWidth);
        WindowHeight = Math.Max(WindowSizing.MinHeight, WindowHeight);
        foreach (var action in DefaultBindings())
        {
            if (!Bindings.TryGetValue(action.Key, out var key) || string.IsNullOrWhiteSpace(key) || IsReserved(key))
            {
                Bindings.Remove(action.Key);
                Bindings[action.Key] = IsTaken(action.Value) ? SpareKeys.First(k => !IsTaken(k)) : action.Value;
            }
        }

        bool IsTaken(string name) => Bindings.Values.Contains(name, StringComparer.OrdinalIgnoreCase);
    }

    public void NudgeVolume(float delta)
    {
        Volume = Math.Clamp(Volume + delta, 0f, 1f);
        if (Volume > 0f) Muted = false;
    }

    public bool TryBind(GameAction action, string keyName)
    {
        if (string.IsNullOrWhiteSpace(keyName) || IsReserved(keyName)) return false;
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

    private static bool IsReserved(string keyName) => string.Equals(keyName, ReservedKey, StringComparison.OrdinalIgnoreCase);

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
        loaded.SeenScenes ??= [];
        loaded.Clamp();
        return loaded;
    }

    public static string DefaultPath =>
        Path.Combine(UserData.Folder, "settings.json");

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
        GameAction.Planner => "Student Planner",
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
