using SchoolRush.Core;

namespace SchoolRush.Tests;

/// <summary>
/// Fights Viper at the fair the way the card on screen says to: waits for the light or uses the tank, looks for the
/// one with a shadow, and gets him in front of the cannon. It dodges what it sees coming, a little late, like a person.
/// </summary>
public sealed class FairFighter(GameState state, int seed = 1)
{
    private const float ReactionSeconds = 0.24f;

    private readonly Random _dice = new(seed);
    private float _dodgeIn = -1f;
    private float _nextPress;
    private float _lookFor;
    private bool _saw;

    /// <summary>Stands there and takes it, for a fight that has to be lost.</summary>
    public bool GivesUp { get; set; }

    public RpgInputState Next(float dt)
    {
        if (state.Combat is not { Active: true, Fair: { } fair, FairMaze: { } maze } combat || GivesUp) return new RpgInputState();
        var me = state.LocalPlayer;
        var viper = combat.Enemies.First(e => e.IsBoss);
        var zone = WillowCreekWorld.GetZone(me.Zone);
        var colliders = ZoneCollision.GetColliders(zone, state);
        _nextPress -= dt;

        var danger = combat.Enemies.Any(e => e is { IsAlive: true, AiState: EnemyAiState.Windup or EnemyAiState.Dash } && CombatShapes.ForEnemy(e, zone, colliders).Contains(me.WorldX, me.WorldY));
        if (danger && !_saw) _dodgeIn = _dice.NextDouble() < 0.75 ? ReactionSeconds + _dice.NextSingle() * 0.12f : -1f;
        _saw = danger;
        if (_dodgeIn >= 0f && (_dodgeIn -= dt) < 0f && danger)
        {
            var side = _dice.Next(2) == 0;
            return new RpgInputState(Up: side, Down: !side, DodgePressed: true);
        }

        if (fair.BreakTimer > 0f) return Toward(zone, colliders, 13f, 8.8f, 0.3f);

        var guarded = FairRounds.IsGuarded(fair, viper);
        var nearTank = SceneStage.Distance(me, maze.DunkTankX, maze.DunkTankY) < 2.1f;
        var nearCannon = SceneStage.Distance(me, maze.ConfettiCannonX, maze.ConfettiCannonY) < 2.1f;
        if (guarded && _nextPress <= 0f)
        {
            var soaks = fair.Post == FairPost.Lights && nearTank && maze.DunkTankCooldown <= 0f && CombatSystem.Hypot(viper.WorldX - maze.DunkTankX, viper.WorldY - maze.DunkTankY) < 2.6f;
            var fires = fair.Post == FairPost.Cannon && nearCannon && maze.ConfettiTimer <= 0f && SchoolFairMaze.CannonReaches(maze, viper);
            if (soaks || fires)
            {
                _nextPress = 0.4f;
                return new RpgInputState(InteractPressed: true);
            }
        }

        var target = Target(combat, fair, viper, me, dt);
        if (target == null)
        {
            return fair.Post == FairPost.Cannon ? Toward(zone, colliders, 14.6f, 11.0f, 0.4f) : Toward(zone, colliders, 14.6f, 6.2f, 0.4f);
        }
        var (dx, dy) = (target.WorldX - me.WorldX, target.WorldY - me.WorldY);
        if (CombatSystem.Hypot(dx, dy) > 1.3f) return Toward(zone, colliders, target.WorldX, target.WorldY, 0.1f);

        var (fx, fy) = CombatSystem.DirectionVector(me.Facing);
        if (fx * dx + fy * dy < 0.6f * CombatSystem.Hypot(dx, dy))
        {
            var across = MathF.Abs(dx) > MathF.Abs(dy);
            return new RpgInputState(Up: !across && dy < 0f, Down: !across && dy >= 0f, Left: across && dx < 0f, Right: across && dx >= 0f);
        }
        if (_nextPress > 0f) return new RpgInputState();
        _nextPress = 0.24f + _dice.NextSingle() * 0.14f;
        var heavy = me.Stamina > 45f && _dice.NextDouble() < 0.25;
        return new RpgInputState(HeavyAttackPressed: heavy, LightAttackPressed: !heavy);
    }

    /// <summary>Whoever is worth hitting now, or null to wait for an opening.</summary>
    private CombatEnemy? Target(CombatState combat, FairRoundsState fair, CombatEnemy viper, PlayerState me, float dt)
    {
        if (fair.Post == FairPost.Mirrors)
        {
            // It takes a moment to see which one has a shadow.
            _lookFor = fair.Found || fair.MarkTimer > 0f ? 0f : _lookFor <= 0f ? 1.6f : _lookFor;
            if (_lookFor > 0f) _lookFor = Math.Max(0.01f, _lookFor - dt);
            return _lookFor > 0.02f ? combat.Enemies.Where(e => e.IsAlive).MinBy(e => SceneStage.Distance(me, e.WorldX, e.WorldY)) : viper;
        }
        if (!FairRounds.IsGuarded(fair, viper)) return viper;
        return combat.Enemies.Where(e => e is { IsAlive: true, IsBoss: false }).MinBy(e => SceneStage.Distance(me, e.WorldX, e.WorldY));
    }

    private RpgInputState Toward(ZoneDefinition zone, IReadOnlyList<WorldRect> colliders, float x, float y, float near)
    {
        var me = state.LocalPlayer;
        if (SceneStage.Distance(me, x, y) <= near) return new RpgInputState();
        var (toX, toY) = ZoneCollision.NextWaypoint(zone, ZoneCollision.NavGrid(zone, colliders), me.WorldX, me.WorldY, x, y);
        var (dx, dy) = (toX - me.WorldX, toY - me.WorldY);
        return new RpgInputState(Up: dy < -0.06f, Down: dy > 0.06f, Left: dx < -0.06f, Right: dx > 0.06f);
    }
}
