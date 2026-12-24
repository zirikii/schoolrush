namespace SchoolRush.Core;

/// <summary>How well a scripted player fights: how often it answers a swing with a dodge or a guard, and how quickly.</summary>
public readonly record struct BotSkill(string Name, float DodgeChance, float BlockChance, float ReactionSeconds, bool UsesGadgets)
{
    public static readonly BotSkill Brawler = new("brawler", 0f, 0f, 0f, false);
    public static readonly BotSkill Average = new("average", 0.45f, 0.15f, 0.26f, true);
    public static readonly BotSkill Skilled = new("skilled", 0.70f, 0.20f, 0.18f, true);

    public static readonly IReadOnlyList<BotSkill> All = [Brawler, Average, Skilled];
}

/// <summary>
/// Fights with key presses, imperfectly, like a person would: it walks round furniture, swings when it is close, and
/// only sometimes sees a hit coming. The same seed always fights the same way.
/// </summary>
public sealed class CombatBot(BotSkill skill, int seed)
{
    private const float NoticesWithin = 4.4f;
    private const float SwingsWithin = 1.55f;

    private enum Reaction { None, Dodge, Block }

    private readonly Random _rng = new(seed * 7919 + 17);
    private readonly Dictionary<string, bool> _wasWinding = [];
    private CombatState? _fight;
    private bool[,]? _nav;
    private Reaction _reaction;
    private float _time;
    private float _reactAt = -1f;
    private float _evadeUntil = -1f;
    private float _blockUntil = -1f;
    private float _nextPress;
    private float _evadeX;
    private float _evadeY;

    public RpgInputState Next(GameState state, int playerId, float dt)
    {
        if (state.Combat is not { Active: true } combat) return new RpgInputState(HotbarSelect: -1);
        if (_fight != combat) Forget(combat);
        var player = state.GetPlayer(playerId);
        var zone = WillowCreekWorld.GetZone(combat.Zone);
        _nav ??= ZoneCollision.NavGrid(zone, ZoneCollision.GetColliders(zone, state));

        var target = combat.Enemies.Where(e => e.IsAlive).MinBy(e => Distance(e, player));
        if (target == null) return new RpgInputState(HotbarSelect: -1);
        var (dx, dy, distance) = (target.WorldX - player.WorldX, target.WorldY - player.WorldY, Distance(target, player));

        foreach (var enemy in combat.Enemies) Notice(combat, enemy, player);

        var dodge = false;
        if (_reactAt >= 0f && _time >= _reactAt)
        {
            if (_reaction == Reaction.Dodge) (dodge, _evadeUntil) = (true, _time + 0.30f);
            else _blockUntil = _time + (combat.Lesson == null ? 0.40f : 0.90f);
            _reactAt = -1f;
        }

        var (evading, blocking) = (_time < _evadeUntil, _time < _blockUntil);
        var (moveX, moveY, stop) = (dx, dy, 1.15f);
        if (evading) (moveX, moveY, stop) = (_evadeX, _evadeY, 0f);
        else if (distance > 1.5f)
        {
            var (wayX, wayY) = ZoneCollision.NextWaypoint(zone, _nav, player.WorldX, player.WorldY, target.WorldX, target.WorldY);
            (moveX, moveY, stop) = (wayX - player.WorldX, wayY - player.WorldY, 0.05f);
        }
        var length = CombatSystem.Hypot(moveX, moveY);
        var walking = length > stop && !blocking;

        var (light, heavy) = (false, false);
        if (!evading && !blocking && distance < SwingsWithin && _time >= _nextPress)
        {
            heavy = player.Stamina > 45f && _rng.NextDouble() < 0.3;
            light = !heavy;
            _nextPress = _time + 0.17f + (float)_rng.NextDouble() * 0.12f;
        }

        var turning = !walking && !blocking && !Faces(player.Facing, dx, dy);
        var upright = MathF.Abs(dy) >= MathF.Abs(dx);
        _time += dt;
        return new RpgInputState(
            Up: walking && moveY < -0.38f * length || turning && upright && dy < 0f,
            Down: walking && moveY > 0.38f * length || turning && upright && dy > 0f,
            Left: walking && moveX < -0.38f * length || turning && !upright && dx < 0f,
            Right: walking && moveX > 0.38f * length || turning && !upright && dx > 0f,
            DodgePressed: dodge,
            LightAttackPressed: light,
            HeavyAttackPressed: heavy,
            BlockHeld: blocking,
            GadgetPressed: skill.UsesGadgets && distance < 2.4f && _rng.NextDouble() < 0.004,
            HotbarSelect: -1);
    }

    /// <summary>Decides, the moment someone nearby starts to swing, whether to do anything about it.</summary>
    private void Notice(CombatState combat, CombatEnemy enemy, PlayerState player)
    {
        var winding = enemy is { IsAlive: true, AiState: EnemyAiState.Windup };
        var before = _wasWinding.GetValueOrDefault(enemy.Id);
        _wasWinding[enemy.Id] = winding;
        if (!winding || before || Distance(enemy, player) > NoticesWithin) return;

        var roll = _rng.NextDouble();
        _reaction = combat.Lesson?.Step switch
        {
            LessonStep.Guard => Reaction.Block,
            LessonStep.Dodge => Reaction.Dodge,
            _ => roll < skill.DodgeChance ? Reaction.Dodge : roll < skill.DodgeChance + skill.BlockChance ? Reaction.Block : Reaction.None
        };
        _reactAt = _reaction == Reaction.None ? -1f : _time + skill.ReactionSeconds + (float)_rng.NextDouble() * 0.16f;
        // The lesson's swings are slow, and a roll only helps just before one lands.
        if (combat.Lesson != null && _reaction == Reaction.Dodge) _reactAt = _time + enemy.WindupDuration * 0.75f;
        var length = MathF.Max(0.01f, Distance(enemy, player));
        var side = _rng.Next(2) == 0 ? 1f : -1f;
        (_evadeX, _evadeY) = (-(enemy.WorldY - player.WorldY) / length * side, (enemy.WorldX - player.WorldX) / length * side);
    }

    private void Forget(CombatState combat)
    {
        (_fight, _nav, _time, _nextPress) = (combat, null, 0f, 0f);
        (_reactAt, _evadeUntil, _blockUntil) = (-1f, -1f, -1f);
        _wasWinding.Clear();
    }

    private static float Distance(CombatEnemy enemy, PlayerState player) =>
        CombatSystem.Hypot(enemy.WorldX - player.WorldX, enemy.WorldY - player.WorldY);

    private static bool Faces(Direction facing, float dx, float dy)
    {
        var (fx, fy) = CombatSystem.DirectionVector(facing);
        return fx * dx + fy * dy >= 0.7f * MathF.Max(0.01f, CombatSystem.Hypot(dx, dy));
    }
}
