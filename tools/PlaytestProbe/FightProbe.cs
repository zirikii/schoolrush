using SchoolRush.Core;

namespace SchoolRush.PlaytestProbe;

/// <summary>
/// Plays every Act 1 fight many times with imperfect scripted players and prints win rates.
/// Uses only long-lived combat API, so the same file can be compiled against an older commit
/// to compare difficulty before and after a change.
/// </summary>
internal static class FightProbe
{
    private const float Dt = 1f / 60f;
    private const float TimeLimitSeconds = 180f;

    private readonly record struct Bot(string Name, float DodgeChance, float BlockChance, float ReactionSeconds, bool UsesGadgets);

    private static readonly Bot[] Bots =
    [
        new("brawler", 0f, 0f, 0f, false),
        new("average", 0.45f, 0.15f, 0.26f, true),
        new("skilled", 0.70f, 0.20f, 0.18f, true)
    ];

    private static readonly (CombatEncounterId Id, int CombatLevel)[] Fights =
    [
        (CombatEncounterId.EarlyBullyAmbush, 1),
        (CombatEncounterId.RooftopShowdown, 2),
        (CombatEncounterId.RooftopShowdown, 3),
        (CombatEncounterId.GangHangoutRaid, 3),
        (CombatEncounterId.GangHangoutRaid, 4),
        (CombatEncounterId.SchoolFairFinale, 4),
        (CombatEncounterId.SchoolFairFinale, 5)
    ];

    public static void Run(int rounds)
    {
        Console.WriteLine($"fight                lvl bot      win%  seconds  hp-left  enemy-hp-left   ({rounds} rounds each)");
        foreach (var (id, level) in Fights)
        {
            foreach (var bot in Bots)
            {
                var wins = 0;
                float seconds = 0f, hp = 0f, enemyHp = 0f;
                for (var seed = 0; seed < rounds; seed++)
                {
                    var r = Play(id, level, bot, seed);
                    if (r.Won) wins++;
                    seconds += r.Seconds;
                    hp += r.PlayerHp;
                    enemyHp += r.EnemyHp;
                }
                Console.WriteLine($"{id,-20} {level,3} {bot.Name,-8} {100f * wins / rounds,4:0}  {seconds / rounds,7:0.0}  {100f * hp / rounds,6:0}%  {100f * enemyHp / rounds,6:0}%");
            }
        }
    }

    private static (bool Won, float Seconds, float PlayerHp, float EnemyHp) Play(CombatEncounterId id, int level, Bot bot, int seed)
    {
        var rng = new Random(seed * 7919 + 17);
        var state = RpgSimulation.CreateNewCampaign();
        while (SkillSystem.GetLevel(state, SkillId.Combat) < level) SkillSystem.AwardXp(state, SkillId.Combat, 5);
        var events = new List<SimSoundEvent>();
        var combat = CombatSystem.StartEncounter(state, id, 0, events);
        var p = state.GetPlayer(0);
        p.Hp = p.MaxHp;

        var zone = WillowCreekWorld.GetZone(combat.Zone);
        var colliders = ZoneCollision.GetColliders(zone, state);
        var nav = ZoneCollision.NavGrid(zone, colliders);
        (p.WorldX, p.WorldY) = ZoneCollision.NearestFree(
            zone, p.WorldX + (float)(rng.NextDouble() - 0.5), p.WorldY + (float)(rng.NextDouble() - 0.5), colliders);

        var wasWinding = new Dictionary<string, bool>();
        var reactAt = -1f;
        var reaction = 0;
        var evadeUntil = -1f;
        var blockUntil = -1f;
        float evadeX = 0f, evadeY = 0f;
        var nextPress = 0f;
        var t = 0f;
        var lastPlayerHp = p.Hp;
        while (combat.Active && t < TimeLimitSeconds)
        {
            var target = combat.Enemies.Where(e => e.IsAlive)
                .OrderBy(e => CombatSystem.Hypot(e.WorldX - p.WorldX, e.WorldY - p.WorldY)).First();
            var dx = target.WorldX - p.WorldX;
            var dy = target.WorldY - p.WorldY;
            var dist = CombatSystem.Hypot(dx, dy);

            foreach (var e in combat.Enemies)
            {
                var winding = e.IsAlive && e.AiState == EnemyAiState.Windup;
                var before = wasWinding.GetValueOrDefault(e.Id);
                wasWinding[e.Id] = winding;
                if (!winding || before || CombatSystem.Hypot(e.WorldX - p.WorldX, e.WorldY - p.WorldY) > 4.4f) continue;
                var roll = rng.NextDouble();
                reaction = roll < bot.DodgeChance ? 1 : roll < bot.DodgeChance + bot.BlockChance ? 2 : 0;
                reactAt = reaction == 0 ? -1f : t + bot.ReactionSeconds + (float)rng.NextDouble() * 0.16f;
                var len = MathF.Max(0.01f, CombatSystem.Hypot(e.WorldX - p.WorldX, e.WorldY - p.WorldY));
                var side = rng.Next(2) == 0 ? 1f : -1f;
                evadeX = -(e.WorldY - p.WorldY) / len * side;
                evadeY = (e.WorldX - p.WorldX) / len * side;
            }

            var dodge = false;
            if (reactAt >= 0f && t >= reactAt)
            {
                if (reaction == 1) { dodge = true; evadeUntil = t + 0.30f; }
                else blockUntil = t + 0.40f;
                reactAt = -1f;
            }

            var mx = dx;
            var my = dy;
            var stop = 1.15f;
            if (t < evadeUntil) { mx = evadeX; my = evadeY; stop = 0f; }
            else if (dist > 1.5f)
            {
                var (wx, wy) = ZoneCollision.NextWaypoint(zone, nav, p.WorldX, p.WorldY, target.WorldX, target.WorldY);
                mx = wx - p.WorldX;
                my = wy - p.WorldY;
                stop = 0.05f;
            }
            var mlen = CombatSystem.Hypot(mx, my);
            var approach = mlen > stop && t >= blockUntil;
            var light = false;
            var heavy = false;
            if (t >= evadeUntil && t >= blockUntil && dist < 1.55f && t >= nextPress)
            {
                heavy = p.Stamina > 45f && rng.NextDouble() < 0.3;
                light = !heavy;
                nextPress = t + 0.17f + (float)rng.NextDouble() * 0.12f;
            }

            var face = !approach && t >= blockUntil && !Faces(p.Facing, dx, dy);
            var input = new RpgInputState(
                Up: approach && my < -0.38f * mlen || face && dy < 0f && MathF.Abs(dy) >= MathF.Abs(dx),
                Down: approach && my > 0.38f * mlen || face && dy > 0f && MathF.Abs(dy) >= MathF.Abs(dx),
                Left: approach && mx < -0.38f * mlen || face && dx < 0f && MathF.Abs(dx) > MathF.Abs(dy),
                Right: approach && mx > 0.38f * mlen || face && dx > 0f && MathF.Abs(dx) > MathF.Abs(dy),
                DodgePressed: dodge,
                LightAttackPressed: light,
                HeavyAttackPressed: heavy,
                BlockHeld: t < blockUntil,
                GadgetPressed: bot.UsesGadgets && dist < 2.4f && rng.NextDouble() < 0.004);
            if (p.Hp > 0f) lastPlayerHp = p.Hp;
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = input }, Dt, events, minutesPerSecond: 0f);
            events.Clear();
            t += Dt;
        }

        var enemyMax = combat.Enemies.Sum(e => e.MaxHp);
        var won = !combat.Active && combat.LastOutcomeVictory;
        return (won, t, won ? lastPlayerHp / p.MaxHp : 0f, combat.Enemies.Sum(e => e.Hp) / enemyMax);
    }

    private static bool Faces(Direction facing, float dx, float dy)
    {
        var (fx, fy) = CombatSystem.DirectionVector(facing);
        return fx * dx + fy * dy >= 0.7f * MathF.Max(0.01f, CombatSystem.Hypot(dx, dy));
    }
}
