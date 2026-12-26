namespace SchoolRush.Core;

/// <summary>A player with an instrument in their hands. The host keeps it, so a partner sees and hears them play.</summary>
public sealed class Performance
{
    public SongId Song { get; set; }
    public InstrumentKind Instrument { get; set; }
    public bool ForRecital { get; set; }
    /// <summary>They have walked to their instrument. The song waits for it.</summary>
    public bool InPlace { get; set; }
    /// <summary>Whether the song is under way, which in a recital is only between the hush and the applause.</summary>
    public bool Playing { get; set; }
    /// <summary>Where the song is, as in <see cref="RhythmSession.Seconds"/>.</summary>
    public float Seconds { get; set; }
    public float WalkingFor { get; set; }
    /// <summary>No two songs of a campaign have the same number, so the same one played twice is two songs.</summary>
    public int Take { get; set; }
}

/// <summary>Walks players to their instruments and keeps time for whoever is listening.</summary>
public static class Performers
{
    private const float LongestWalk = 8f;
    private const float Arrived = 0.06f;

    public static void Begin(GameState state, PlayerState player, SongId song, InstrumentKind instrument, bool forRecital) => player.Performance = new Performance
    {
        Song = song, Instrument = instrument, ForRecital = forRecital, Playing = !forRecital, Seconds = CountIn(song), Take = ++state.Music.TakesStarted
    };

    /// <summary>Starts the next song of a recital on the same spot, or a different one if it needs another instrument.</summary>
    public static void Play(GameState state, PlayerState player, SongId song, InstrumentKind instrument)
    {
        if (player.Performance is not { } performance) return;
        if (performance.Instrument != instrument) (performance.InPlace, performance.WalkingFor) = (false, 0f);
        (performance.Song, performance.Instrument, performance.Playing, performance.Seconds) = (song, instrument, true, CountIn(song));
        performance.Take = ++state.Music.TakesStarted;
    }

    private static float CountIn(SongId song) => -RhythmSession.CountInBeats * SongCharts.For(song).SecondsPerBeat;

    public static void Step(GameState state, PlayerState player, float dt)
    {
        if (player.Performance is not { } performance) return;
        if (player.Zone != ZoneId.MusicRoom)
        {
            player.Performance = null;
            return;
        }
        if (!performance.InPlace) WalkThere(state, player, performance, dt);
        else if (performance.Playing) performance.Seconds += dt;
    }

    private static void WalkThere(GameState state, PlayerState player, Performance performance, float dt)
    {
        var spot = MusicRoom.SpotFor(performance.Instrument, performance.ForRecital);
        performance.WalkingFor += dt;
        var (dx, dy) = (spot.X - player.WorldX, spot.Y - player.WorldY);
        if (CombatSystem.Hypot(dx, dy) < Arrived || performance.WalkingFor > LongestWalk)
        {
            (player.WorldX, player.WorldY, player.Facing, player.WalkPhase, performance.InPlace) = (spot.X, spot.Y, spot.Facing, 0f, true);
            return;
        }
        var zone = WillowCreekWorld.GetZone(player.Zone);
        var colliders = ZoneCollision.GetColliders(zone, state);
        var (toX, toY) = ZoneSweeps.CanWalkStraight(zone, player.WorldX, player.WorldY, spot.X, spot.Y, colliders)
            ? (spot.X, spot.Y)
            : ZoneCollision.NextWaypoint(zone, ZoneCollision.NavGrid(zone, colliders), player.WorldX, player.WorldY, spot.X, spot.Y);
        (dx, dy) = (toX - player.WorldX, toY - player.WorldY);
        var far = CombatSystem.Hypot(dx, dy);
        if (far < 0.001f) return;
        var step = Math.Min(far, Constants.PlayerWalkSpeed * dt);
        var (fromX, fromY) = (player.WorldX, player.WorldY);
        (player.WorldX, player.WorldY) = ZoneCollision.Move(zone, fromX, fromY, dx / far * step, dy / far * step, colliders);
        player.WalkPhase = ActorMotion.AdvanceWalk(player.WalkPhase, fromX, fromY, player.WorldX, player.WorldY);
        player.Facing = ActorMotion.FacingFor(dx, dy);
    }
}
