using SchoolRush.Core;

namespace SchoolRush.Tests;

/// <summary>Plays story scenes with ordinary key presses, one tick at a time, like a person who reads quickly.</summary>
public sealed class ScenePlayer(GameState state)
{
    public const float TickSeconds = 1f / 60f;

    private const float FormSeconds = 0.2f;

    private int _ticks;

    /// <summary>Which answer to give. Past the end means the last one.</summary>
    public Func<DialogueState, int> Pick { get; init; } = _ => 0;

    /// <summary>Keeps reading the crib sheet even when the teacher looks.</summary>
    public bool Careless { get; init; }

    /// <summary>What everyone who is not leading holds down.</summary>
    public RpgInputState Follower { get; init; }

    public List<SimSoundEvent> Events { get; } = [];

    /// <summary>Every line that was shown, in order.</summary>
    public List<DialogueState> Lines { get; } = [];

    public float Seconds => _ticks * TickSeconds;

    /// <summary>Plays until the condition holds, and says whether it did within the time given.</summary>
    public bool PlayUntil(Func<GameState, bool> done, float seconds = 180f)
    {
        for (var i = 0; i < seconds / TickSeconds; i++)
        {
            if (done(state)) return true;
            Tick();
        }
        return done(state);
    }

    public bool PlayScene(SceneId id) => PlayUntil(s => s.Scene?.Id != id);

    public void Tick()
    {
        if (state.Scene is not { } scene) throw new InvalidOperationException("No scene is on.");
        foreach (var player in state.Players)
        {
            if (scene.BeatTime > FormSeconds && SchoolLifeSystems.HasActiveSession(state, player.PlayerId))
                CharacterCustomization.Apply(state, player.PlayerId, new AppearanceRequest { Action = AppearanceAction.Confirm, Look = player.Appearance, Alias = player.Name });
        }
        var line = RpgSimulation.GetDialogue(state, scene.LeaderId);
        if (line != null && (Lines.Count == 0 || !ReferenceEquals(Lines[^1], line))) Lines.Add(line);

        var inputs = state.Players.Where(p => p.IsConnected).ToDictionary(p => p.PlayerId, _ => Follower);
        inputs[scene.LeaderId] = line != null ? Answer(line) : scene.Goal != null ? Walk(scene) : default;
        RpgSimulation.Step(state, inputs, TickSeconds, Events);
        _ticks++;
    }

    private RpgInputState Answer(DialogueState line)
    {
        var press = _ticks % 12 == 0;
        return line.Choices.Count > 0 ? new RpgInputState(HotbarSelect: press ? Math.Min(Pick(line), line.Choices.Count - 1) : -1) : new RpgInputState(InteractPressed: press);
    }

    private RpgInputState Walk(SceneState scene)
    {
        if (SceneDirector.RhythmMarker(state) is { } marker)
            return new RpgInputState(InteractPressed: scene.BeatTime > FormSeconds && marker is > 0.4f and < 0.6f);
        if (scene.GoalProgress != null)
            return new RpgInputState(Down: scene.Id == SceneId.PopQuiz && (Careless || scene.Find(SceneCast.Mercer)!.Facing == Direction.N));
        var player = state.GetPlayer(scene.LeaderId);
        var (x, y) = scene.Id switch
        {
            SceneId.CivicDay when scene.Find(SceneCast.Thief) == null => (9.5f, 7.8f),
            SceneId.CivicDay => (50f, SlalomLane(player.WorldX)),
            SceneId.TheGate => player.WorldX < 12.8f ? (13.2f, 13.9f) : (13.2f, 13.4f),
            _ when SceneDirector.TalkTargets(state).FirstOrDefault() is { } target && SceneDirector.Prompt(state, player.PlayerId) == null => NextStepTo(player, target),
            _ => (player.WorldX, player.WorldY)
        };
        const float near = 0.05f;
        return new RpgInputState(
            Up: player.WorldY > y + near,
            Down: player.WorldY < y - near,
            Left: player.WorldX > x + near,
            Right: player.WorldX < x - near,
            Sprint: scene.Id == SceneId.CivicDay,
            InteractPressed: SceneDirector.Prompt(state, player.PlayerId) != null && _ticks % 12 == 0);
    }

    private (float X, float Y) NextStepTo(PlayerState player, SceneActor target)
    {
        var zone = WillowCreekWorld.GetZone(player.Zone);
        return ZoneCollision.NextWaypoint(zone, ZoneCollision.NavGrid(zone, ZoneCollision.GetColliders(zone, state)), player.WorldX, player.WorldY, target.X, target.Y);
    }

    /// <summary>The clear side of the path on Civic Day, given the stalls and crates ahead.</summary>
    private static float SlalomLane(float x) => x is > 19.2f and < 24f or > 31.2f ? 6.8f : 8.2f;
}
