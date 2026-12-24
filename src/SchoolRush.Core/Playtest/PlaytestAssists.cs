namespace SchoolRush.Core;

/// <summary>Ways to bend the rules while testing. They change how time passes and what hurts, never the story.</summary>
public sealed class PlaytestAssists
{
    private static readonly float[] Speeds = [0.25f, 0.5f, 1f, 2f, 4f];
    private const int NormalSpeed = 2;

    private int _speed = NormalSpeed;

    public bool GodMode { get; set; }

    /// <summary>Holds the time of day, so a test is not interrupted by the evening.</summary>
    public bool FreezeClock { get; set; }

    public float Speed => Speeds[_speed];

    public void ChangeSpeed(int by) => _speed = Math.Clamp(_speed + by, 0, Speeds.Length - 1);

    public void ResetSpeed() => _speed = NormalSpeed;

    /// <summary>
    /// Runs one frame of the game. Slow motion takes a smaller step, and fast forward takes several ordinary ones, so
    /// physics and timing are the same as at normal speed.
    /// </summary>
    public void Step(GameState state, Func<float, Dictionary<int, RpgInputState>> inputs, float dt, List<SimSoundEvent> events)
    {
        var steps = Math.Max(1, (int)Speed);
        var stepSeconds = dt * Math.Min(1f, Speed);
        for (var i = 0; i < steps; i++)
        {
            if (GodMode) KeepStanding(state);
            RpgSimulation.Step(state, inputs(stepSeconds), stepSeconds, events, FreezeClock ? 0f : Constants.DefaultMinutesPerSecond);
            if (GodMode) KeepStanding(state);
        }
    }

    public static void Heal(GameState state)
    {
        foreach (var player in state.Players) (player.Hp, player.Stamina) = (player.MaxHp, player.MaxStamina);
    }

    /// <summary>Rocco's ending move still lands. The story needs that fight lost.</summary>
    private static void KeepStanding(GameState state)
    {
        if (state.Combat is not { Active: true, Finisher: not null }) Heal(state);
    }
}
