using System.Text.Json;
using System.Text.Json.Serialization;

namespace SchoolRush.Core;

public static class SaveSystem
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static string DefaultSavePath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SchoolRush", "saves", "slot1.json");

    public static string Serialize(GameState state)
    {
        state.SaveVersion = Constants.SaveSchemaVersion;
        return JsonSerializer.Serialize(state, JsonOptions);
    }

    public static GameState? Deserialize(string json)
    {
        try
        {
            var loaded = JsonSerializer.Deserialize<GameState>(json, JsonOptions);
            if (loaded == null || loaded.Players.Count == 0 || loaded.CaseBoard.Milestones.Count == 0)
                return null;
            loaded.ActiveDialogueByPlayer = [];
            SkillSystem.SyncDerivedPlayerStats(loaded);
            return loaded;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static bool HasSave(string? path = null) => File.Exists(path ?? DefaultSavePath);

    public static bool Save(GameState state, string? path = null)
    {
        path ??= DefaultSavePath;
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, Serialize(state));
            File.Move(tmp, path, overwrite: true);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    public static GameState? Load(string? path = null)
    {
        path ??= DefaultSavePath;
        try
        {
            if (!File.Exists(path)) return null;
            return Deserialize(File.ReadAllText(path));
        }
        catch (IOException)
        {
            return null;
        }
    }
}
