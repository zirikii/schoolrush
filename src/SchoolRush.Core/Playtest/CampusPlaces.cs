namespace SchoolRush.Core;

/// <summary>Puts a playtester straight on any map of the campus, without the walk there.</summary>
public static class CampusPlaces
{
    /// <summary>The shed is missing because walking in there starts its story.</summary>
    public static readonly IReadOnlyList<ZoneId> Zones =
        [ZoneId.DormRoom, ZoneId.ClassroomsHallway, ZoneId.MusicRoom, ZoneId.Courtyard, ZoneId.SchoolGarden, ZoneId.Rooftop];

    /// <summary>Scenes and fights belong to the map they are on.</summary>
    public static bool CanGo(GameState state) => state.Scene == null && state.Combat is not { Active: true };

    public static void Go(GameState state, ZoneId to)
    {
        if (!CanGo(state)) throw new InvalidOperationException("A scene or a fight is going on.");
        var zone = WillowCreekWorld.GetZone(to);
        MusicSystem.StopEverything(state);
        var player = state.LocalPlayer;
        SchoolLifeSystems.CloseSession(state, player.PlayerId);
        state.ActiveDialogueByPlayer.Remove(player.PlayerId);
        (player.Zone, player.PortalCooldown) = (to, Constants.PortalCooldownSeconds);
        (player.WorldX, player.WorldY) = ZoneCollision.NearestFree(zone, zone.DefaultSpawnX, zone.DefaultSpawnY, ZoneCollision.GetColliders(zone, state));
        RpgSimulation.RefreshNpcSchedules(state);
        state.ZoneTransitionCounter++;
    }
}
