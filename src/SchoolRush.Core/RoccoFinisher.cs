namespace SchoolRush.Core;

public enum RoccoFinisherStage
{
    /// <summary>He shrugs everything off and says so. Players keep full control.</summary>
    Taunt,
    /// <summary>In the air, homing on the nearest player.</summary>
    Leap,
    /// <summary>Everyone is on the floor for a moment before the fight ends.</summary>
    Flattened
}

public sealed class RoccoFinisherState
{
    public RoccoFinisherStage Stage { get; set; }
    public float Elapsed { get; set; }
    public float FromX { get; set; }
    public float FromY { get; set; }

    public bool IsAirborne => Stage == RoccoFinisherStage.Leap;
    public float LeapProgress => IsAirborne ? Math.Clamp(Elapsed / RoccoFinisher.LeapSeconds, 0f, 1f) : 0f;
}

/// <summary>
/// The first Rocco fight is always lost: before he can be beaten he ends it with one leap that nothing
/// stops. It has no ground warning, because those mean "step out of here" everywhere else.
/// </summary>
public static class RoccoFinisher
{
    public const float HealthFloor = 0.30f;
    public const float FightTimeLimitSeconds = 30f;
    public const float TauntSeconds = 1.5f;
    public const float LeapSeconds = 0.55f;
    public const float FlattenedSeconds = 1.1f;
    public const string TauntLine = "ROCCO: \"Cute. That was my warm-up. Now watch how varsity does it!\"";

    private const float LandingGap = 0.75f;

    /// <summary>Health this enemy cannot be taken below by any source of damage.</summary>
    public static float MinimumHealth(CombatEnemy enemy) =>
        enemy.Archetype == EnemyArchetype.EarlyRocco ? enemy.MaxHp * HealthFloor : 0f;

    /// <summary>With a partner in the fight nobody is knocked out alone; the finisher takes both together.</summary>
    public static bool KeepsStanding(GameState state, CombatState combat, PlayerState player) =>
        combat.EncounterId == CombatEncounterId.EarlyBullyAmbush &&
        state.Players.Any(p => p.PlayerId != player.PlayerId && p.Zone == combat.Zone);

    public static void BeginIfDue(GameState state, CombatState combat, IReadOnlyList<PlayerState> players, List<SimSoundEvent> events)
    {
        if (combat.EncounterId != CombatEncounterId.EarlyBullyAmbush || combat.Finisher != null || combat.Lesson != null) return;
        if (!players.Any(p => IsStanding(combat, p))) return;

        var rocco = combat.Enemies[0];
        var partnerAboutToDrop = players.Count > 1 && players.Any(p => p.Hp <= 1f || !IsStanding(combat, p));
        if (rocco.Hp > MinimumHealth(rocco) && combat.ElapsedSeconds < FightTimeLimitSeconds && !partnerAboutToDrop) return;

        combat.Finisher = new RoccoFinisherState();
        rocco.Hp = Math.Max(1f, rocco.Hp);
        rocco.AiState = EnemyAiState.Chase;
        rocco.StunTimer = 0f;
        rocco.SlowTimer = 0f;
        rocco.KnockbackVx = 0f;
        rocco.KnockbackVy = 0f;
        rocco.WalkPhase = 0f;
        combat.BossBannerText = TauntLine;
        combat.BossBannerTimer = TauntSeconds + LeapSeconds + FlattenedSeconds;
        CombatSystem.AddTrauma(combat, 0.35f);
        RpgSimulation.AddCallout(state, combat.Zone, rocco.WorldX, rocco.WorldY - 1.1f, "PLAYTIME'S OVER!", "#F5C95B");
        events.Add(SimSoundEvent.SuspicionUp);
    }

    /// <summary>Runs in place of Rocco's normal AI. Returns true once the fight should end.</summary>
    public static bool Step(
        GameState state,
        CombatState combat,
        ZoneDefinition zone,
        IReadOnlyList<WorldRect> colliders,
        IReadOnlyList<PlayerState> players,
        float dt,
        List<SimSoundEvent> events)
    {
        var finisher = combat.Finisher!;
        var rocco = combat.Enemies[0];
        finisher.Elapsed += dt;
        switch (finisher.Stage)
        {
            case RoccoFinisherStage.Taunt:
                if (Nearest(combat, players, rocco) is not { } foe) return false;
                rocco.Facing = ActorMotion.FacingFor(foe.WorldX - rocco.WorldX, foe.WorldY - rocco.WorldY);
                if (finisher.Elapsed < TauntSeconds) return false;
                Enter(finisher, RoccoFinisherStage.Leap);
                (finisher.FromX, finisher.FromY) = (rocco.WorldX, rocco.WorldY);
                RpgSimulation.AddCallout(state, combat.Zone, rocco.WorldX, rocco.WorldY - 1.1f, "VARSITY MOONSAULT!", "#F28C52");
                CombatSystem.SpawnParticles(combat, rocco.WorldX, rocco.WorldY, 14, "#E6D2B5");
                events.Add(SimSoundEvent.AttackHeavy);
                return false;

            case RoccoFinisherStage.Leap:
                if (Nearest(combat, players, rocco) is not { } target) return false;
                var (landX, landY) = LandingSpot(zone, colliders, target, finisher);
                rocco.WorldX = finisher.FromX + (landX - finisher.FromX) * finisher.LeapProgress;
                rocco.WorldY = finisher.FromY + (landY - finisher.FromY) * finisher.LeapProgress;
                rocco.Facing = ActorMotion.FacingFor(target.WorldX - finisher.FromX, target.WorldY - finisher.FromY);
                if (finisher.LeapProgress < 1f) return false;
                Enter(finisher, RoccoFinisherStage.Flattened);
                foreach (var player in players) Flatten(state, combat, rocco, player);
                CombatSystem.TriggerHitStop(combat, 0.12f);
                CombatSystem.AddTrauma(combat, 0.9f);
                CombatSystem.SpawnParticles(combat, rocco.WorldX, rocco.WorldY, 24, "#E6D2B5");
                events.Add(SimSoundEvent.PlayerHurt);
                return false;

            case RoccoFinisherStage.Flattened:
                foreach (var player in players) Flatten(state, combat, rocco, player);
                return finisher.Elapsed >= FlattenedSeconds;

            default:
                throw new ArgumentOutOfRangeException(nameof(finisher.Stage), finisher.Stage, null);
        }
    }

    private static void Enter(RoccoFinisherState finisher, RoccoFinisherStage stage)
    {
        finisher.Stage = stage;
        finisher.Elapsed = 0f;
    }

    private static bool IsStanding(CombatState combat, PlayerState player) => !combat.GetOrCreatePlayerCombat(player.PlayerId).Downed;

    private static PlayerState? Nearest(CombatState combat, IReadOnlyList<PlayerState> players, CombatEnemy rocco) => players
        .Where(p => IsStanding(combat, p))
        .OrderBy(p => CombatSystem.Hypot(p.WorldX - rocco.WorldX, p.WorldY - rocco.WorldY))
        .FirstOrDefault();

    /// <summary>Beside the player, on the side he came from, and never inside a wall or prop.</summary>
    private static (float X, float Y) LandingSpot(ZoneDefinition zone, IReadOnlyList<WorldRect> colliders, PlayerState target, RoccoFinisherState finisher)
    {
        var dx = finisher.FromX - target.WorldX;
        var dy = finisher.FromY - target.WorldY;
        var len = CombatSystem.Hypot(dx, dy);
        var (nx, ny) = len > 0.01f ? (dx / len, dy / len) : (1f, 0f);
        return ZoneSweeps.Cast(zone, target.WorldX, target.WorldY, target.WorldX + nx * LandingGap, target.WorldY + ny * LandingGap, colliders);
    }

    /// <summary>Drops a player whatever they were doing, and says why their defence did not help.</summary>
    private static void Flatten(GameState state, CombatState combat, CombatEnemy rocco, PlayerState player)
    {
        var pc = combat.GetOrCreatePlayerCombat(player.PlayerId);
        if (pc.Downed && player.Hp <= 0f) return;

        var label = pc.IsBlocking ? "GUARD BROKEN!" : pc.InvulnTimer > 0f || pc.DodgeTimer > 0f ? "TOO SLOW!" : "FLATTENED!";
        RpgSimulation.AddCallout(state, combat.Zone, player.WorldX, player.WorldY - 0.9f, label, "#E85C54");
        CombatSystem.SpawnParticles(combat, player.WorldX, player.WorldY, 10, "#E85C54");

        var dx = player.WorldX - rocco.WorldX;
        var dy = player.WorldY - rocco.WorldY;
        var len = MathF.Max(0.01f, CombatSystem.Hypot(dx, dy));
        pc.KnockbackVx = dx / len * 5f;
        pc.KnockbackVy = dy / len * 5f;
        pc.IsBlocking = false;
        pc.DodgeTimer = 0f;
        pc.InvulnTimer = 0f;
        pc.AttackTimer = 0f;
        pc.ActiveAttack = AttackKind.None;
        pc.Downed = true;
        player.Hp = 0f;
    }
}
