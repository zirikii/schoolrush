namespace SchoolRush.Core;

/// <summary>One fight an <see cref="AutoPlayer"/> has been through.</summary>
public readonly record struct FightResult(CombatEncounterId Id, bool Won, float Seconds, float HealthLeft);

/// <summary>
/// Plays the solo story from wherever it is, with key presses alone: it walks to the next goal, talks, answers, plays
/// the little games and really fights. Losing a fight means having another go, as it does for anyone.
/// </summary>
public sealed class AutoPlayer
{
    private const float TickSeconds = ScenePlayer.TickSeconds;
    private const int TicksBetweenPresses = 12;

    private readonly GameState _state;
    private readonly CombatBot _fighter;
    private ScenePlayer? _scenes;
    private DialogueState? _line;
    private float _lineAge;
    private float _pressAge;
    private CombatState? _fight;
    private float _fightSeconds;
    private float _healthBefore;
    private int _tick;

    public AutoPlayer(GameState state, BotSkill? skill = null, int seed = 0) => (_state, _fighter) = (state, new CombatBot(skill ?? BotSkill.Skilled, seed));

    public Func<DialogueState, int> Pick { get; init; } = _ => 0;

    public NpcId LeftOut { get; init; } = NpcId.Danny;

    /// <inheritdoc cref="ScenePlayer.LineSeconds"/>
    public float LineSeconds { get; init; }

    public List<FightResult> Fights { get; } = [];

    public float Seconds => _tick * TickSeconds;

    public bool PlayUntil(Func<GameState, bool> done, float seconds)
    {
        for (var i = 0; i < seconds / TickSeconds && !done(_state); i++) RpgSimulation.Step(_state, NextInputs(), TickSeconds, []);
        return done(_state);
    }

    /// <summary>What to press for the next tick.</summary>
    public Dictionary<int, RpgInputState> NextInputs()
    {
        _tick++;
        _pressAge += TickSeconds;
        NoteFight();
        if (_state.Scene != null)
        {
            _scenes ??= new ScenePlayer(_state) { Pick = Answer, LineSeconds = LineSeconds };
            return _scenes.NextInputs();
        }
        return new() { [_state.LocalPlayerId] = Play() };
    }

    private RpgInputState Play()
    {
        var player = _state.LocalPlayer;
        if (_state.Act1Victory is { Showing: true }) return Press(when: true);
        if (_state.Combat is { Active: true }) return _fighter.Next(_state, player.PlayerId, TickSeconds);
        if (RpgSimulation.GetDialogue(_state, player.PlayerId) is { } line)
        {
            _lineAge = _line == line ? _lineAge + TickSeconds : 0f;
            _line = line;
            return Press(_lineAge >= ScenePlayer.ReadingSeconds(line.CurrentText, LineSeconds) * (line.PageIndex + 1));
        }
        if (SchoolLifeSystems.HasActiveSession(_state, player.PlayerId)) SchoolLifeSystems.CloseSession(_state, player.PlayerId);
        if (StoryErrands.Next(_state, LeftOut) is not { } errand) return new RpgInputState(HotbarSelect: -1);
        if (player.Zone != errand.Zone)
        {
            var door = StoryErrands.NextDoor(player.Zone, errand.Zone);
            return WalkTo(player, door.TileX + door.TileW / 2f, door.TileY + door.TileH / 2f - 0.2f);
        }
        if (StoryErrands.InReach(_state, errand)) return Press(when: true);
        return StoryErrands.Find(_state, errand) is { } target ? WalkTo(player, target.X, target.Y) : new RpgInputState(HotbarSelect: -1);
    }

    /// <summary>An answer that puts a scene off would have it offered again for ever, so it gives the first one instead.</summary>
    private int Answer(DialogueState line)
    {
        var options = SceneDirector.Question(_state)!.Options;
        var pick = Math.Min(Pick(line), options.Length - 1);
        return options[pick].NotNow ? 0 : pick;
    }

    /// <summary>Taps the talk key, letting go in between.</summary>
    private RpgInputState Press(bool when)
    {
        if (!when || _pressAge < TicksBetweenPresses * TickSeconds) return new RpgInputState(HotbarSelect: -1);
        _pressAge = 0f;
        return new RpgInputState(InteractPressed: true, HotbarSelect: -1);
    }

    private RpgInputState WalkTo(PlayerState player, float x, float y)
    {
        var zone = WillowCreekWorld.GetZone(player.Zone);
        var bystanders = _state.Npcs.Where(n => n.Zone == player.Zone && (n.WorldX, n.WorldY) != (x, y)).Select(n => WorldGeometry.FootBox(n.WorldX, n.WorldY));
        var nav = ZoneCollision.NavGrid(zone, [.. ZoneCollision.GetColliders(zone, _state), .. bystanders]);
        var (toX, toY) = ZoneCollision.NextWaypoint(zone, nav, player.WorldX, player.WorldY, x, y);
        var (dx, dy) = (toX - player.WorldX, toY - player.WorldY);
        if (MathF.Abs(dx) + MathF.Abs(dy) < 0.06f) (dx, dy) = (x - player.WorldX, y - player.WorldY);
        return new RpgInputState(Up: dy < -0.05f, Down: dy > 0.05f, Left: dx < -0.05f, Right: dx > 0.05f, HotbarSelect: -1);
    }

    private void NoteFight()
    {
        if (_fight is { Active: false } over)
        {
            Fights.Add(new(over.EncounterId, over.LastOutcomeVictory, _fightSeconds, over.LastOutcomeVictory ? _healthBefore : 0f));
            _fight = null;
        }
        if (_state.Combat is not { Active: true } combat) return;
        if (_fight != combat) (_fight, _fightSeconds) = (combat, 0f);
        _fightSeconds += TickSeconds;
        if (_state.LocalPlayer.Hp > 0f) _healthBefore = _state.LocalPlayer.Hp / _state.LocalPlayer.MaxHp;
    }
}
