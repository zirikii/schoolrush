namespace SchoolRush.Core;

/// <summary>
/// Plays story scenes with ordinary key presses, one tick at a time, like a person who reads quickly. The tests, the
/// probes and the auto-play in developer mode all use it.
/// </summary>
public sealed class ScenePlayer(GameState state)
{
    public const float TickSeconds = 1f / 60f;

    private const float FormSeconds = 0.2f;
    private const float SecondsPerLetter = 0.03f;

    private int _ticks;

    /// <summary>Which answer to give. Past the end means the last one.</summary>
    public Func<DialogueState, int> Pick { get; init; } = _ => 0;

    /// <summary>Keeps reading the crib sheet even when the teacher looks.</summary>
    public bool Careless { get; init; }

    /// <summary>What everyone who is not leading holds down.</summary>
    public RpgInputState Follower { get; init; }

    /// <summary>How long every line stays up before it is answered or closed, on top of the time it takes to read. Zero is as fast as the game allows.</summary>
    public float LineSeconds { get; init; }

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

    public void Tick() => RpgSimulation.Step(state, NextInputs(), TickSeconds, Events);

    /// <summary>What everyone presses for the next tick.</summary>
    public Dictionary<int, RpgInputState> NextInputs()
    {
        if (state.Scene is not { } scene) throw new InvalidOperationException("No scene is on.");
        foreach (var player in state.Players)
        {
            if (scene.BeatTime > FormSeconds + LineSeconds && SchoolLifeSystems.HasActiveSession(state, player.PlayerId))
                CharacterCustomization.Apply(state, player.PlayerId, new AppearanceRequest { Action = AppearanceAction.Confirm, Look = player.Appearance, Alias = player.Name });
        }
        var line = RpgSimulation.GetDialogue(state, scene.LeaderId);
        if (line != null && (Lines.Count == 0 || !ReferenceEquals(Lines[^1], line))) Lines.Add(line);

        var inputs = state.Players.Where(p => p.IsConnected).ToDictionary(p => p.PlayerId, _ => Follower);
        inputs[scene.LeaderId] = line != null ? Answer(line) : scene.Goal != null ? Walk(scene) : default;
        _ticks++;
        return inputs;
    }

    /// <summary>How long a bot leaves some words on screen: a moment, and then as long as they take to read.</summary>
    public static float ReadingSeconds(string text, float lineSeconds) =>
        lineSeconds <= 0f ? 0f : lineSeconds + text.Length * SecondsPerLetter;

    private RpgInputState Answer(DialogueState line)
    {
        var press = _ticks % 12 == 0 && state.Scene!.BeatTime >= ReadingSeconds(line.CurrentText, LineSeconds);
        return line.Choices.Count > 0 ? new RpgInputState(HotbarSelect: press ? Math.Min(Pick(line), line.Choices.Count - 1) : -1) : new RpgInputState(InteractPressed: press);
    }

    private RpgInputState Walk(SceneState scene)
    {
        if (SceneDirector.RhythmMarker(state) is { } marker)
            return new RpgInputState(InteractPressed: scene.BeatTime > FormSeconds && (Careless || marker is > 0.4f and < 0.6f));
        if (scene.Sponge != null) return StepOutOf(scene.Sponge.Value);
        if (SceneLibrary.Get(scene.Id).Beats[scene.Beat] is Creep creep && !Careless && scene.Find(creep.Watcher)!.Facing != Direction.N) return default;
        if (SceneLibrary.Get(scene.Id).Beats[scene.Beat] is SlipPast slip) return Sneak(scene.Find(slip.Spot)!);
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

    private RpgInputState StepOutOf(ScenePoint ring)
    {
        if (Careless) return default;
        var player = state.GetPlayer(state.Scene!.LeaderId);
        if (SceneStage.Distance(player, ring.X, ring.Y) > SceneDirector.SplashRadius + 0.3f) return default;
        return ring.X > 9.5f ? new RpgInputState(Left: true) : new RpgInputState(Right: true);
    }

    /// <summary>Creeps along behind Mr. Pembrook and stands still whenever he looks this way.</summary>
    private RpgInputState Sneak(SceneActor spot)
    {
        var (player, patrol) = (state.GetPlayer(state.Scene!.LeaderId), state.CurfewPatrol);
        var (dx, dy) = (player.WorldX - patrol.WorldX, player.WorldY - patrol.WorldY);
        var away = CombatSystem.Hypot(dx, dy);
        var facingHere = (MathF.Cos(patrol.FacingAngleRad) * dx + MathF.Sin(patrol.FacingAngleRad) * dy) / Math.Max(0.1f, away) > 0.4f;
        if (!Careless && (away < 2f || facingHere && away < 6f)) return new RpgInputState(Sneak: true);
        var (x, y) = NextStepTo(player, spot);
        const float near = 0.05f;
        return new RpgInputState(Up: player.WorldY > y + near, Down: player.WorldY < y - near, Left: player.WorldX > x + near, Right: player.WorldX < x - near, Sneak: !Careless);
    }

    private (float X, float Y) NextStepTo(PlayerState player, SceneActor target)
    {
        var zone = WillowCreekWorld.GetZone(player.Zone);
        return ZoneCollision.NextWaypoint(zone, ZoneCollision.NavGrid(zone, ZoneCollision.GetColliders(zone, state)), player.WorldX, player.WorldY, target.X, target.Y);
    }

    /// <summary>The clear side of the path on Civic Day, given the stalls and crates ahead.</summary>
    private static float SlalomLane(float x) => x is > 19.2f and < 24f or > 31.2f ? 6.8f : 8.2f;
}
