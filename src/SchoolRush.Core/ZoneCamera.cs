namespace SchoolRush.Core;

/// <summary>Where the top left corner of the picture belongs, in game pixels. Zones smaller than the screen sit in the middle of it.</summary>
public static class ZoneCamera
{
    public static (float X, float Y) Target(GameState state)
    {
        var player = state.LocalPlayer;
        var zone = WillowCreekWorld.GetZone(player.Zone);
        var x = Along(player.WorldX, zone.Width, Constants.LogicalWidth);
        var y = Along(player.WorldY, zone.Height, Constants.LogicalHeight);
        // Lifts the room so its bottom row clears the editor bar.
        if (SchoolLifeSystems.GetSession(state, state.LocalPlayerId)?.Kind == ActivityKind.DormEditor) y = -18f;
        return (x, y + SceneLayout.Lift(state, y));
    }

    private static float Along(float at, int tiles, int screen)
    {
        var map = tiles * WorldGeometry.Tile;
        return map <= screen ? (map - screen) * 0.5f : Math.Clamp(at * WorldGeometry.Tile - screen * 0.5f, 0f, map - screen);
    }
}
