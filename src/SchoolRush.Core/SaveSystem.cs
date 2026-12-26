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
        Path.Combine(UserData.Folder, "saves", "slot1.json");

    /// <summary>Where playtests save, so they never change the player's own game.</summary>
    public static string PlaytestSavePath => Path.Combine(Path.GetDirectoryName(DefaultSavePath)!, "playtest.json");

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
            // Left empty, so whoever was already a friend starts from that friendship.
            if (loaded.SaveVersion < 5) loaded.Romance = new RomanceState { Players = [] };
            CozyLife.Repair(loaded);
            SkillSystem.SyncDerivedPlayerStats(loaded);
            if (loaded.SaveVersion < 2) UpgradeToTurnableProps(loaded);
            if (loaded.SaveVersion < 3)
            {
                // Saves from before the customizer always showed the two drawn characters.
                foreach (var player in loaded.Players) player.Appearance = PlayerAppearance.DefaultFor(player.PlayerId);
            }
            if (loaded.SaveVersion < 4) UpgradeToCozyLife(loaded);
            WelcomeNewStaff(loaded);
            // Half a scene cannot be picked up again, because its people and lines are not all in the save.
            if (loaded.Scene is { } scene && !RomanceDates.Resume(loaded, scene))
            {
                // A heart event is between two people. When it was the other player's it waits for them instead.
                if (scene.LeaderId != 0 && RomanceEvents.OwnerOf(scene.Id) != null) loaded.Scene = null;
                else SceneDirector.Start(loaded, scene.Id, leaderId: 0);
            }
            loaded.SaveVersion = Math.Max(loaded.SaveVersion, Constants.SaveSchemaVersion);
            return loaded;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Version 1 saves predate turnable props. Dorm items may no longer fit where they were, and people
    /// may stand where furniture is now.
    /// </summary>
    private static void UpgradeToTurnableProps(GameState state)
    {
        DormCustomization.RefitPlacements(state);
        RpgSimulation.RefreshNpcSchedules(state);

        var sidekick = state.Sidekick;
        (sidekick.WorldX, sidekick.WorldY) = StepClear(state, sidekick.Zone, sidekick.WorldX, sidekick.WorldY);
        if (state.Combat is not { } combat) return;
        foreach (var enemy in combat.Enemies)
            (enemy.WorldX, enemy.WorldY) = StepClear(state, combat.Zone, enemy.WorldX, enemy.WorldY);
    }

    /// <summary>
    /// Version 3 saves predate the garden, the music room and report cards. Everyone starts those fresh, except for the
    /// last paper they had marked. A player may also have stopped where a new door is now, and would be through it at the
    /// first key press.
    /// </summary>
    private static void UpgradeToCozyLife(GameState state)
    {
        AcademicRecordSystem.CreditEarlierPapers(state);
        foreach (var player in state.Players)
        {
            var feet = WorldGeometry.FootBox(player.WorldX, player.WorldY);
            if (WillowCreekWorld.GetZone(player.Zone).Portals.FirstOrDefault(p => p.TargetZone is ZoneId.SchoolGarden or ZoneId.MusicRoom && feet.Intersects(p.TriggerRect)) is not { } door) continue;
            var back = WillowCreekWorld.GetZone(door.TargetZone).Portals.First(p => p.TargetZone == player.Zone);
            (player.WorldX, player.WorldY) = StepClear(state, player.Zone, back.TargetX, back.TargetY);
        }
    }

    /// <summary>
    /// Version 4 saves predate Clara Osei and Julian Brooks. They are wherever that hour has them, and a player who stopped
    /// on the same spot steps aside.
    /// </summary>
    private static void WelcomeNewStaff(GameState state)
    {
        foreach (var newcomer in WillowCreekWorld.CreateInitialNpcs().Where(n => state.Npcs.All(known => known.Id != n.Id)))
        {
            state.Npcs.Add(newcomer);
            NpcWalks.Settle(newcomer, WillowCreekWorld.ScheduledPlacement(newcomer.Id, state));
            var zone = WillowCreekWorld.GetZone(newcomer.Zone);
            var feet = WorldGeometry.FootBox(newcomer.WorldX, newcomer.WorldY);
            const float room = 0.4f;
            List<WorldRect> taken = [.. ZoneCollision.GetColliders(zone, state), new(feet.X - room, feet.Y - room, feet.W + room * 2f, feet.H + room * 2f)];
            foreach (var player in state.Players.Where(p => p.Zone == newcomer.Zone))
                (player.WorldX, player.WorldY) = ZoneCollision.NearestFree(zone, player.WorldX, player.WorldY, taken);
        }
    }

    private static (float X, float Y) StepClear(GameState state, ZoneId zoneId, float x, float y)
    {
        var zone = WillowCreekWorld.GetZone(zoneId);
        return ZoneCollision.NearestFree(zone, x, y, ZoneCollision.GetColliders(zone, state));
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
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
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
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
