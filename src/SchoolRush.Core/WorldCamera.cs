namespace SchoolRush.Core;

/// <summary>Which part of a zone the 800x480 picture shows.</summary>
public static class WorldCamera
{
    /// <summary>How far under someone's feet their name reaches, with a little air below it.</summary>
    private const float NameBelowFeet = 26f;
    private const float WithinEarshot = 7f;

    /// <summary>The top left corner of the picture, in world pixels.</summary>
    public static (float X, float Y) Target(GameState state)
    {
        var player = state.LocalPlayer;
        var zone = WillowCreekWorld.GetZone(player.Zone);
        if (state.Scene is { Camera: { } shot }) return (Along(shot.X, zone.Width, Constants.LogicalWidth), Along(shot.Y, zone.Height, Constants.LogicalHeight));
        var x = Along(player.WorldX, zone.Width, Constants.LogicalWidth);
        // Lifts the room so its bottom row clears the editor bar.
        if (SchoolLifeSystems.GetSession(state, state.LocalPlayerId)?.Kind == ActivityKind.DormEditor) return (x, -18f);
        if (LiftForMusic(state) is { } lift) return (x, lift);
        var y = Along(player.WorldY, zone.Height, Constants.LogicalHeight);
        if (IsTalkingTime(state)) return (x, Math.Max(y, LiftFor(state, player)));
        if (CombatSystem.IsInActiveCombat(state, state.LocalPlayerId)) return (x, Math.Max(y, LiftAbove(DialogueLayout.FightClearAbove, player.WorldY)));
        return (x, y);
    }

    /// <summary>Where something in the local player's zone is on the HUD canvas once the picture has settled.</summary>
    public static UiRect OnScreen(GameState state, UiRect world)
    {
        var (x, y) = Target(state);
        return new((int)((world.X - x) * Constants.DefaultZoom), (int)((world.Y - y) * Constants.DefaultZoom), world.W * Constants.DefaultZoom, world.H * Constants.DefaultZoom);
    }

    /// <summary>
    /// The Music Room moves up for whoever is playing, so they stand above the sheet music, and in a recital the front
    /// row does too. The rest of the room keeps still, so nothing moves under a player who is reading notes.
    /// </summary>
    private static float? LiftForMusic(GameState state)
    {
        const float stageLift = -4f, rugLift = 44f;
        if (state.LocalPlayer.Performance is { } mine) return mine.ForRecital || mine.Instrument != InstrumentKind.Guitar ? stageLift : rugLift;
        return state.Music.Recital != null && state.LocalPlayer.Zone == ZoneId.MusicRoom ? stageLift : null;
    }

    /// <summary>
    /// In a scene the picture stays put from one line to the next, and only settles back when the players can walk again.
    /// </summary>
    private static bool IsTalkingTime(GameState state) => state.Scene is { } scene
        ? scene is { Backdrop: SceneBackdrop.World, Goal: null }
        // It stays up between his remarks too, or it would bob at every corner.
        : RpgSimulation.HasActiveDialogue(state, state.LocalPlayerId) || CurfewWalk.IsWalking(state);

    /// <summary>The highest the picture can sit with everyone in the talk standing above the words.</summary>
    private static float LiftFor(GameState state, PlayerState player)
    {
        var people = state.Scene is { } scene
            ? scene.Actors.Where(a => !a.Leaving && a.Look.Sheet is not (CastSheet.SetPiece or CastSheet.Unseen)).Select(a => (a.X, a.Y))
            : state.Npcs.Where(n => n.Zone == player.Zone).Select(n => (X: n.WorldX, Y: n.WorldY));
        var lowest = people
            .Where(p => CombatSystem.Hypot(p.X - player.WorldX, p.Y - player.WorldY) < WithinEarshot)
            .Select(p => p.Y).Append(player.WorldY).Max();
        return LiftAbove(DialogueLayout.ClearAbove, lowest);
    }

    private static float LiftAbove(int line, float worldY) => worldY * WorldGeometry.Tile + NameBelowFeet - (float)line / Constants.DefaultZoom;

    private static float Along(float at, int tiles, int view)
    {
        var length = tiles * WorldGeometry.Tile;
        return length <= view ? -(view - length) * 0.5f : Math.Clamp(at * WorldGeometry.Tile - view * 0.5f, 0f, length - view);
    }
}
