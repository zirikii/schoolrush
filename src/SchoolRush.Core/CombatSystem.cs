namespace SchoolRush.Core;

public enum CombatEncounterId
{
    EarlyBullyAmbush,
    RooftopShowdown,
    GangHangoutRaid,
    SchoolFairFinale
}

public enum GadgetKind
{
    ChalkCloud = 0,
    WalkieDecoy = 1,
    StinkPellet = 2,
    HallPassFlash = 3,
    GingerFizz = 4
}

public enum AttackKind
{
    None,
    Light1,
    Light2,
    Light3,
    Heavy
}

public enum EnemyArchetype
{
    EarlyRocco,
    RooftopRocco,
    RedChalkGoon,
    RedChalkLieutenant,
    ViperCraneBoss
}

public enum EnemyAiState
{
    Chase,
    Windup,
    Recover,
    Stunned,
    Dash
}

public enum EnemyMoveKind
{
    BasicSwing,
    ChargeTackle,
    WillowSuplex,
    ShieldBash,
    CaneWhip,
    ChalkBombToss,
    MirrorDash
}

public enum AreaEffectKind
{
    ChalkCloud,
    WalkieDecoy,
    StinkPellet,
    HallPassPulse,
    ConfettiBurst,
    DunkSplash,
    EnemyChalkBomb
}

public sealed class PlayerCombatState
{
    public int PlayerId { get; set; }
    public int ComboStep { get; set; }
    public float ComboWindowTimer { get; set; }
    public AttackKind ActiveAttack { get; set; }
    public float AttackTimer { get; set; }
    public float AttackCooldown { get; set; }
    public float DodgeTimer { get; set; }
    public float DodgeCooldown { get; set; }
    public float DodgeDirX { get; set; }
    public float DodgeDirY { get; set; }
    public float InvulnTimer { get; set; }
    public bool IsBlocking { get; set; }
    public float BlockHeldTime { get; set; }
    public float ParryFlashTimer { get; set; }
    public float HurtFlashTimer { get; set; }
    public float KnockbackVx { get; set; }
    public float KnockbackVy { get; set; }
    public bool Downed { get; set; }
    public float ReviveProgress { get; set; }
    public Dictionary<GadgetKind, float> GadgetCooldowns { get; set; } = new();

    // Seconds each remembered press stays usable. See CombatInputBuffer.
    public float BufferedLight { get; set; }
    public float BufferedHeavy { get; set; }
    public float BufferedDodge { get; set; }
    public float BufferedDodgeX { get; set; }
    public float BufferedDodgeY { get; set; }
    public float BufferedGadget { get; set; }
    public float BufferedInteract { get; set; }
}

public sealed class CombatEnemy
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public EnemyArchetype Archetype { get; set; }
    public int SpriteRow { get; set; }
    /// <summary>The sheet the row is on: the cast, or Viper's crew.</summary>
    public CastSheet Sheet { get; set; } = CastSheet.Act1;
    public bool IsBoss { get; set; }
    /// <summary>One of Viper's reflections. It walks like him, but it cannot hurt anyone and any hit pops it. See FairRounds.</summary>
    public bool IsDecoy { get; set; }
    public float WorldX { get; set; }
    public float WorldY { get; set; }
    public Direction Facing { get; set; } = Direction.S;
    public float WalkPhase { get; set; }
    public float Hp { get; set; }
    public float MaxHp { get; set; }
    public float MoveSpeed { get; set; } = 3.0f;
    public float AttackRange { get; set; } = 1.45f;
    public float BaseDamage { get; set; } = 14f;
    public int BossPhase { get; set; } = 1;
    public EnemyAiState AiState { get; set; } = EnemyAiState.Chase;
    public EnemyMoveKind PendingMove { get; set; } = EnemyMoveKind.BasicSwing;
    public float StateTimer { get; set; }
    public float AttackCooldown { get; set; } = 0.6f;
    public float WindupDuration { get; set; } = 0.55f;
    public float TargetX { get; set; }
    public float TargetY { get; set; }
    public float DashFromX { get; set; }
    public float DashFromY { get; set; }
    public float DashToX { get; set; }
    public float DashToY { get; set; }
    /// <summary>Players this charge has already met, so one charge is one hit or one dodge.</summary>
    public List<int> DashMetPlayerIds { get; set; } = [];
    public float StunTimer { get; set; }
    public float SlowTimer { get; set; }
    public float VulnerableTimer { get; set; }
    public float HurtFlashTimer { get; set; }
    public float KnockbackVx { get; set; }
    public float KnockbackVy { get; set; }
    public int LastHitByPlayerId { get; set; } = -1;
    public float LastHitTimer { get; set; }
    public int MoveCycle { get; set; }

    public bool IsAlive => Hp > 0.01f;
    public float WindupProgress => AiState == EnemyAiState.Windup && WindupDuration > 0.01f
        ? Math.Clamp(1f - StateTimer / WindupDuration, 0f, 1f)
        : 0f;
}

public sealed class CombatSlashArc
{
    public float WorldX { get; set; }
    public float WorldY { get; set; }
    public Direction Facing { get; set; }
    public AttackKind Kind { get; set; }
    public float Remaining { get; set; }
    public float Duration { get; set; }
    public float Radius { get; set; }
}

public sealed class CombatAreaEffect
{
    public AreaEffectKind Kind { get; set; }
    public float WorldX { get; set; }
    public float WorldY { get; set; }
    public float Radius { get; set; }
    public float Remaining { get; set; }
    public float Duration { get; set; }
    public float TickTimer { get; set; }
    public int OwnerPlayerId { get; set; }
}

public sealed class CombatParticle
{
    public float WorldX { get; set; }
    public float WorldY { get; set; }
    public float Vx { get; set; }
    public float Vy { get; set; }
    public float Remaining { get; set; }
    public float Duration { get; set; }
    public string ColorHex { get; set; } = "#FFF6E4";
    public float SizePx { get; set; } = 5f;
}

public sealed class CombatState
{
    public bool Active { get; set; }
    public CombatEncounterId EncounterId { get; set; }
    public string EncounterTitle { get; set; } = "";
    public ZoneId Zone { get; set; }
    public List<CombatEnemy> Enemies { get; set; } = [];
    public Dictionary<int, PlayerCombatState> PlayerStates { get; set; } = new();
    public List<CombatSlashArc> SlashArcs { get; set; } = [];
    public List<CombatAreaEffect> AreaEffects { get; set; } = [];
    public List<CombatParticle> Particles { get; set; } = [];
    public FairMazeState? FairMaze { get; set; }
    /// <summary>Set once Rocco starts ending the first fight. See RoccoFinisher.</summary>
    public RoccoFinisherState? Finisher { get; set; }
    /// <summary>What Rocco is teaching before the first fight begins, or null once it is a fight. See FightLesson.</summary>
    public FightLessonState? Lesson { get; set; }
    /// <summary>The three rounds of the rooftop fight, or null in every other fight. See RooftopRounds.</summary>
    public RooftopRoundsState? Rounds { get; set; }
    /// <summary>The three rounds at the fair and who is helping, or null in every other fight. See FairRounds.</summary>
    public FairRoundsState? Fair { get; set; }
    public float HitStopTimer { get; set; }
    public float Trauma { get; set; }
    public float ElapsedSeconds { get; set; }
    public float SidekickAssistTimer { get; set; } = 4.5f;
    public int TotalEnemiesDefeated { get; set; }
    public int TotalGadgetsUsed { get; set; }
    public int TagTeamAssists { get; set; }
    public int ParriesLanded { get; set; }
    public bool LastOutcomeVictory { get; set; }
    public string? BossBannerText { get; set; }
    public float BossBannerTimer { get; set; }
    /// <summary>What is being said, first, and what will be said after it. See <see cref="CombatRemarks"/>.</summary>
    public List<CombatRemark> Remarks { get; set; } = [];
    /// <summary>Counts remarks as they come up, so the same words said twice are two remarks.</summary>
    public int RemarksMade { get; set; }

    public PlayerCombatState GetOrCreatePlayerCombat(int playerId)
    {
        if (!PlayerStates.TryGetValue(playerId, out var pc))
        {
            pc = new PlayerCombatState { PlayerId = playerId };
            PlayerStates[playerId] = pc;
        }
        return pc;
    }

    public CombatEnemy? PrimaryBoss => Enemies.FirstOrDefault(e => e.IsBoss && e.IsAlive) ?? Enemies.FirstOrDefault(e => e.IsBoss);
}

/// <summary>
/// Real-time top-down slapstick action combat system for Act 1:
/// 3-hit combos, lunch-tray heavy slam, dodge roll with i-frames, textbook block/parry,
/// chalk-cloud stun & black-market gadgets, enemy AI, 2P co-op tag-team/revive,
/// Solo Danny camera-flash support, hit-stop, and trauma screen shake.
/// </summary>
public static class CombatSystem
{
    public const float ParryWindowSeconds = 0.26f;
    public const float BlockDamageMultiplier = 0.25f;
    public const float DodgeDurationSeconds = 0.26f;
    public const float DodgeIFrameSeconds = 0.30f;
    public const float DodgeCooldownSeconds = 0.38f;
    public const float DodgeSpeedTilesPerSec = 11.2f;
    public const float DodgeStaminaCost = 16f;
    public const float HeavyStaminaCost = 20f;
    public const float TraumaDecayPerSec = 2.4f;
    public const float EnemyDashSeconds = 0.18f;
    /// <summary>Enemies follow their target while winding up, then commit for this long before the hit.</summary>
    public const float EnemyAimLockSeconds = 0.20f;

    public static readonly GadgetKind[] HotbarGadgets =
    [
        GadgetKind.ChalkCloud,
        GadgetKind.WalkieDecoy,
        GadgetKind.StinkPellet,
        GadgetKind.HallPassFlash,
        GadgetKind.GingerFizz
    ];

    public static string GadgetLabel(GadgetKind kind) => kind switch
    {
        GadgetKind.ChalkCloud => "Chalk Cloud",
        GadgetKind.WalkieDecoy => "Walkie Decoy",
        GadgetKind.StinkPellet => "Stink Pellet",
        GadgetKind.HallPassFlash => "Hall Pass",
        GadgetKind.GingerFizz => "Ginger Fizz",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    public static string GadgetShortTag(GadgetKind kind) => kind switch
    {
        GadgetKind.ChalkCloud => "CHALK",
        GadgetKind.WalkieDecoy => "DECOY",
        GadgetKind.StinkPellet => "STINK",
        GadgetKind.HallPassFlash => "PASS",
        GadgetKind.GingerFizz => "FIZZ",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    public static float GadgetCooldownFor(GadgetKind kind) => kind switch
    {
        GadgetKind.ChalkCloud => 4.5f,
        GadgetKind.WalkieDecoy => 7.5f,
        GadgetKind.StinkPellet => 6.5f,
        GadgetKind.HallPassFlash => 7.0f,
        GadgetKind.GingerFizz => 8.0f,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    public static bool IsInActiveCombat(GameState state, int playerId) =>
        state.Combat is { Active: true } c && state.GetPlayer(playerId).Zone == c.Zone;

    /// <summary>Doors and paths out of a zone do nothing while a fight is on there.</summary>
    public static bool ExitsClosed(GameState state, ZoneId zone) => state.Combat is { Active: true } c && c.Zone == zone;

    public static float ComputeLightDamage(GameState state, int comboStep)
    {
        var combatLv = SkillSystem.GetLevel(state, SkillId.Combat);
        var baseAtk = 10f + (combatLv - 1) * 4.5f;
        var mult = comboStep switch
        {
            1 => 1.0f,
            2 => 1.18f,
            _ => 1.42f
        };
        return baseAtk * mult;
    }

    public static float ComputeHeavyDamage(GameState state)
    {
        var combatLv = SkillSystem.GetLevel(state, SkillId.Combat);
        var invLv = SkillSystem.GetLevel(state, SkillId.Investigation);
        return (18f + (combatLv - 1) * 6.5f) * (1f + (invLv - 1) * 0.05f);
    }

    public static float ComputeStaminaRegen(GameState state)
    {
        var combatLv = SkillSystem.GetLevel(state, SkillId.Combat);
        return 19f + (combatLv - 1) * 2.5f;
    }

    public static float ComputeTagTeamMultiplier(GameState state)
    {
        var charmLv = SkillSystem.GetLevel(state, SkillId.Charm);
        return 1.25f + (charmLv - 1) * 0.04f;
    }

    public static void AddTrauma(CombatState combat, float amount)
    {
        if (amount <= 0f) return;
        combat.Trauma = Math.Clamp(combat.Trauma + amount, 0f, 1f);
    }

    /// <summary>Single shared hit-stop deadline: never stacks during an active stop, never restores early.</summary>
    public static void TriggerHitStop(CombatState combat, float duration)
    {
        if (duration <= 0f || combat.HitStopTimer > 0f) return;
        combat.HitStopTimer = Math.Min(0.14f, duration);
    }

    public static (float OffsetX, float OffsetY) GetCameraShakeOffset(CombatState? combat, float time, float strength = 1f)
    {
        if (combat == null || combat.Trauma <= 0.001f || strength <= 0f) return (0f, 0f);
        var shake = combat.Trauma * combat.Trauma * Math.Clamp(strength, 0f, 1f);
        var ox = MathF.Sin(time * 52f) * 9f * shake;
        var oy = MathF.Sin(time * 67f) * 7f * shake;
        return (ox, oy);
    }

    public static CombatState StartEncounter(
        GameState state,
        CombatEncounterId encounterId,
        int initiatorPlayerId,
        List<SimSoundEvent>? events = null)
    {
        events ??= [];
        var initiator = state.GetPlayer(initiatorPlayerId);
        var prevStats = state.Combat;

        var combat = new CombatState
        {
            Active = true,
            EncounterId = encounterId,
            TotalEnemiesDefeated = prevStats?.TotalEnemiesDefeated ?? 0,
            TotalGadgetsUsed = prevStats?.TotalGadgetsUsed ?? 0,
            TagTeamAssists = prevStats?.TagTeamAssists ?? 0,
            ParriesLanded = prevStats?.ParriesLanded ?? 0
        };

        switch (encounterId)
        {
            case CombatEncounterId.EarlyBullyAmbush:
                combat.Zone = ZoneId.Courtyard;
                combat.EncounterTitle = "Courtyard Ambush: Rocco 'Brick' Kowalski";
                combat.BossBannerText = "ROCCO 'BRICK' KOWALSKI - Lv.4 Varsity Bully";
                combat.BossBannerTimer = 3.2f;
                combat.Enemies.Add(CreateEnemy("rocco_early", "Rocco 'Brick' Kowalski", EnemyArchetype.EarlyRocco, 5, true, 12.2f, 8.2f));
                PositionForEncounter(state, ZoneId.Courtyard, 9.6f, 8.2f, initiatorPlayerId, bringPartner: false);
                break;

            case CombatEncounterId.RooftopShowdown:
                combat.Zone = ZoneId.Rooftop;
                combat.EncounterTitle = "Rooftop Showdown: Rocco Kowalski";
                combat.Enemies.Add(CreateEnemy("rocco_roof", "Rocco 'Brick' Kowalski", EnemyArchetype.RooftopRocco, 5, true, 11.4f, 6.8f));
                RooftopRounds.Begin(state, combat, prevStats);
                PositionForEncounter(state, ZoneId.Rooftop, 8.4f, 6.8f, initiatorPlayerId, bringPartner: false);
                break;

            case CombatEncounterId.GangHangoutRaid:
                combat.Zone = ZoneId.GangHangout;
                combat.EncounterTitle = "Red Chalk Shed Raid";
                // Whoever walked in with Rocco has one fewer to deal with. He has taken Boulder outside.
                var boulderIsOutside = state.WorldFlags.Contains(SceneLibrary.ShedFrontDoorFlag);
                combat.BossBannerText = $"VIPER'S CREW - {(boulderIsOutside ? "Two" : "Three")} of them, and they're all in the book!";
                combat.BossBannerTimer = 3.2f;
                if (!boulderIsOutside)
                    combat.Enemies.Add(CreateCrew("goon_1", SceneCast.Boulder, EnemyArchetype.RedChalkGoon, isBoss: false, 11.5f, 5.2f));
                combat.Enemies.Add(CreateCrew("goon_2", SceneCast.Flash, EnemyArchetype.RedChalkGoon, isBoss: false, 12.8f, 9.4f));
                combat.Enemies.Add(CreateCrew("lt_1", SceneCast.Ledger, EnemyArchetype.RedChalkLieutenant, isBoss: true, 15.2f, 7.0f));
                PositionForEncounter(state, ZoneId.GangHangout, 6.2f, 7.0f, initiatorPlayerId, bringPartner: false);
                break;

            case CombatEncounterId.SchoolFairFinale:
                combat.Zone = ZoneId.SchoolFairMaze;
                combat.EncounterTitle = "School Fair Maze Finale: Victor 'Viper' Crane";
                combat.FairMaze = SchoolFairMaze.CreateInitialState();
                CombatRemarks.Say(combat, SceneCast.Danny, "The shortcut lanes are lit! Follow the arrows!", 3f);
                CombatRemarks.Then(combat, SceneCast.Lou, "And nobody touch that big red cannon button!", 3f);
                combat.Enemies.Add(CreateEnemy("viper_boss", "Victor 'Viper' Crane", EnemyArchetype.ViperCraneBoss, 9, true, 12.8f, 7.5f));
                PositionForEncounter(state, ZoneId.SchoolFairMaze, 13.0f, 14.2f, initiatorPlayerId, bringPartner: true);
                // After the players are in place, because he never steps out of a mirror right next to one.
                FairRounds.Begin(state, combat, prevStats);
                state.ZoneTransitionCounter++;
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(encounterId), encounterId, null);
        }

        foreach (var p in state.Players)
        {
            var pc = combat.GetOrCreatePlayerCombat(p.PlayerId);
            pc.Downed = false;
            pc.InvulnTimer = 0.35f;
            // Another go at a fight that was lost starts from full health, not from what was left over.
            if (p.Hp < p.MaxHp * 0.6f || prevStats is { Active: false, LastOutcomeVictory: false } && prevStats.EncounterId == encounterId) p.Hp = p.MaxHp;
            p.Stamina = p.MaxStamina;
        }

        // Clear dialogue so combat controls respond immediately
        state.ActiveDialogueByPlayer[initiatorPlayerId] = null;
        state.Combat = combat;
        state.ActiveEncounterId = encounterId.ToString();
        state.ToastMessage = combat.EncounterTitle;
        state.ToastTimer = 3.5f;
        RpgSimulation.RefreshNpcSchedules(state);
        events.Add(SimSoundEvent.SuspicionUp);
        return combat;
    }

    public static void Step(
        GameState state,
        IReadOnlyDictionary<int, RpgInputState> inputs,
        float dt,
        List<SimSoundEvent> events)
    {
        var combat = state.Combat;
        if (combat == null || !combat.Active) return;

        var clampedDt = Math.Clamp(dt, 0f, 0.1f);

        // Real-time decay for game-feel channels (even during hit-stop, per game-feel skill)
        if (combat.Trauma > 0f)
        {
            combat.Trauma = Math.Max(0f, combat.Trauma - TraumaDecayPerSec * clampedDt);
        }
        CombatRemarks.Step(combat, clampedDt);
        if (combat.BossBannerTimer > 0f)
        {
            combat.BossBannerTimer = Math.Max(0f, combat.BossBannerTimer - clampedDt);
            if (combat.BossBannerTimer <= 0f) combat.BossBannerText = null;
        }

        // Presses count even while the picture is frozen on a hit
        foreach (var player in state.Players)
        {
            if (player.Zone == combat.Zone && inputs.TryGetValue(player.PlayerId, out var pressed))
                CombatInputBuffer.Record(combat.GetOrCreatePlayerCombat(player.PlayerId), player, pressed);
        }

        if (combat.HitStopTimer > 0f)
        {
            combat.HitStopTimer = Math.Max(0f, combat.HitStopTimer - clampedDt);
            return;
        }

        if (combat.Lesson == null) combat.ElapsedSeconds += clampedDt;
        var zone = WillowCreekWorld.GetZone(combat.Zone);
        var colliders = ZoneCollision.GetColliders(zone, state);

        // Update VFX timers
        StepVisualEffects(combat, clampedDt);

        // Step players currently inside the combat zone
        var activePlayers = state.Players.Where(p => p.Zone == combat.Zone).ToList();
        foreach (var player in activePlayers)
        {
            inputs.TryGetValue(player.PlayerId, out var input);
            StepCombatPlayer(state, combat, zone, colliders, player, input, clampedDt, events);
            CombatInputBuffer.Decay(combat.GetOrCreatePlayerCombat(player.PlayerId), clampedDt);
        }

        // Handle 2P co-op downed partner revival
        if (activePlayers.Count > 1 && combat.Finisher == null)
        {
            StepCoopRevives(state, combat, activePlayers, clampedDt, events);
        }

        // Step Solo Danny sidekick camera-flash support
        var dannyIsCoaching = combat.Rounds is { } rounds && (RooftopRounds.HoldsBack(combat) || RooftopRounds.Coach(rounds) == NpcId.Danny);
        if (combat.Finisher == null && combat.Lesson == null && combat.Fair == null && !dannyIsCoaching && state.Mode == MultiplayerMode.Solo && state.Sidekick.Recruited && state.Sidekick.Following && state.Sidekick.Zone == combat.Zone)
        {
            StepSoloSidekickAssist(state, combat, clampedDt, events);
        }

        // Step Area Effects (Chalk Cloud, Walkie Decoy, Stink Pellet, Hall Pass, Enemy Chalk Bomb)
        StepAreaEffects(state, combat, clampedDt, events);

        // Step Fair Maze dynamic hazards & cameos (marching band, dunk tank, Uncle Lou confetti cannon, Rocco)
        if (combat.EncounterId == CombatEncounterId.SchoolFairFinale && combat.FairMaze != null)
        {
            SchoolFairMaze.Step(state, combat, clampedDt, events);
        }

        if (combat.Finisher != null)
        {
            var finished = RoccoFinisher.Step(state, combat, zone, colliders, activePlayers, clampedDt, events);
            if (combat.Finisher.Stage == RoccoFinisherStage.Taunt) ActorBodies.SeparateFighters(combat, activePlayers, zone, colliders);
            if (finished) ResolveDefeat(state, combat, activePlayers, events);
            return;
        }

        // Step Enemy AI
        var nav = new Lazy<bool[,]>(() => ZoneCollision.NavGrid(zone, colliders));
        foreach (var enemy in combat.Enemies)
        {
            if (!enemy.IsAlive) continue;
            StepEnemy(state, combat, zone, colliders, nav, enemy, activePlayers, clampedDt, events);
        }

        ActorBodies.SeparateFighters(combat, activePlayers, zone, colliders);
        FightLesson.Step(state, combat, activePlayers, clampedDt, events);
        RooftopRounds.Step(state, combat, activePlayers, clampedDt, events);
        FairRounds.Step(state, combat, activePlayers, clampedDt, events);
        RoccoFinisher.BeginIfDue(state, combat, activePlayers, events);

        // Check Victory or Defeat
        CheckEncounterOutcome(state, combat, activePlayers, events);
    }

    public static int HotbarSlotForItemId(string itemId) => itemId switch
    {
        "chalk_smoke_bomb" => 0,
        "walkie_talkie" => 1,
        "stink_pellet" => 2,
        "fake_hall_pass" => 3,
        "espresso_soda" or "cafeteria_bento" => 4,
        _ => -1
    };

    public static int GetGadgetStockCount(GameState state, GadgetKind kind) => kind switch
    {
        GadgetKind.ChalkCloud => CountItem(state, "chalk_smoke_bomb"),
        GadgetKind.WalkieDecoy => CountItem(state, "walkie_talkie"),
        GadgetKind.StinkPellet => CountItem(state, "stink_pellet"),
        GadgetKind.HallPassFlash => CountItem(state, "fake_hall_pass"),
        GadgetKind.GingerFizz => CountItem(state, "espresso_soda") + CountItem(state, "cafeteria_bento"),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    private static int CountItem(GameState state, string itemId) =>
        state.Inventory.Where(i => i.ItemId == itemId && i.Quantity > 0).Sum(i => i.Quantity);

    private static bool TryConsumeOneItem(GameState state, params string[] itemIds)
    {
        foreach (var id in itemIds)
        {
            var stack = state.Inventory.FirstOrDefault(i => i.ItemId == id && i.Quantity > 0);
            if (stack == null) continue;
            stack.Quantity--;
            if (stack.Quantity <= 0) state.Inventory.Remove(stack);
            return true;
        }
        return false;
    }

    public static bool UseGadget(
        GameState state,
        CombatState combat,
        PlayerState player,
        GadgetKind kind,
        List<SimSoundEvent> events)
    {
        var pc = combat.GetOrCreatePlayerCombat(player.PlayerId);
        if (pc.Downed) return false;
        if (pc.GadgetCooldowns.TryGetValue(kind, out var cd) && cd > 0f)
        {
            events.Add(SimSoundEvent.Error);
            return false;
        }

        // Black Market gear stocks overcharged charges on top of the always-usable precinct starter kit.
        var stocked = kind switch
        {
            GadgetKind.ChalkCloud => TryConsumeOneItem(state, "chalk_smoke_bomb"),
            GadgetKind.WalkieDecoy => CountItem(state, "walkie_talkie") > 0, // reusable gear
            GadgetKind.StinkPellet => TryConsumeOneItem(state, "stink_pellet"),
            GadgetKind.HallPassFlash => TryConsumeOneItem(state, "fake_hall_pass"),
            GadgetKind.GingerFizz => TryConsumeOneItem(state, "cafeteria_bento", "espresso_soda"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };

        var cdMult = stocked ? 0.7f : 1.0f;
        var powerMult = stocked ? 1.35f : 1.0f;
        pc.GadgetCooldowns[kind] = GadgetCooldownFor(kind) * cdMult * RooftopRounds.CooldownScale(combat);
        combat.TotalGadgetsUsed++;
        var (fx, fy) = DirectionVector(player.Facing);
        var throwX = player.WorldX + fx * 1.6f;
        var throwY = player.WorldY + fy * 1.6f;

        switch (kind)
        {
            case GadgetKind.ChalkCloud:
                var chalkRadius = 2.55f * powerMult;
                combat.AreaEffects.Add(new CombatAreaEffect
                {
                    Kind = AreaEffectKind.ChalkCloud,
                    WorldX = throwX,
                    WorldY = throwY,
                    Radius = chalkRadius,
                    Remaining = 3.2f * powerMult,
                    Duration = 3.2f * powerMult,
                    OwnerPlayerId = player.PlayerId
                });
                SpawnParticles(combat, throwX, throwY, stocked ? 14 : 10, "#FFF6E4");
                ApplyInstantChalkStun(state, combat, throwX, throwY, chalkRadius + 0.15f, player.PlayerId, events);
                if (stocked) RpgSimulation.AddCallout(state, combat.Zone, throwX, throwY - 0.75f, "TESSA CHALK BOMB!", "#F5C95B");
                AddTrauma(combat, 0.28f);
                events.Add(SimSoundEvent.GadgetThrow);
                return true;

            case GadgetKind.WalkieDecoy:
                combat.AreaEffects.Add(new CombatAreaEffect
                {
                    Kind = AreaEffectKind.WalkieDecoy,
                    WorldX = throwX,
                    WorldY = throwY,
                    Radius = 7.5f * powerMult,
                    Remaining = 5.0f * powerMult,
                    Duration = 5.0f * powerMult,
                    OwnerPlayerId = player.PlayerId
                });
                RpgSimulation.AddCallout(state, combat.Zone, throwX, throwY - 0.6f, stocked ? "WALKIE OVERDRIVE!" : "WALKIE DECOY!", "#E8B854");
                events.Add(SimSoundEvent.GadgetThrow);
                return true;

            case GadgetKind.StinkPellet:
                combat.AreaEffects.Add(new CombatAreaEffect
                {
                    Kind = AreaEffectKind.StinkPellet,
                    WorldX = throwX,
                    WorldY = throwY,
                    Radius = 2.35f * powerMult,
                    Remaining = 5.0f * powerMult,
                    Duration = 5.0f * powerMult,
                    TickTimer = 0.1f,
                    OwnerPlayerId = player.PlayerId
                });
                SpawnParticles(combat, throwX, throwY, stocked ? 12 : 8, "#7FD87E");
                RpgSimulation.AddCallout(state, combat.Zone, throwX, throwY - 0.6f, stocked ? "MEGA STINK CLOUD!" : "STINK CLOUD!", "#7FD87E");
                events.Add(SimSoundEvent.GadgetThrow);
                return true;

            case GadgetKind.HallPassFlash:
                var passRadius = 4.4f * powerMult;
                combat.AreaEffects.Add(new CombatAreaEffect
                {
                    Kind = AreaEffectKind.HallPassPulse,
                    WorldX = player.WorldX,
                    WorldY = player.WorldY,
                    Radius = passRadius,
                    Remaining = 0.65f,
                    Duration = 0.65f,
                    OwnerPlayerId = player.PlayerId
                });
                foreach (var enemy in combat.Enemies)
                {
                    if (!enemy.IsAlive) continue;
                    if (Hypot(enemy.WorldX - player.WorldX, enemy.WorldY - player.WorldY) <= passRadius)
                    {
                        var dur = (enemy.IsBoss ? 1.25f : 3.0f) * powerMult;
                        if (!TryStun(state, combat, enemy, dur)) continue;
                        RpgSimulation.AddCallout(state, combat.Zone, enemy.WorldX, enemy.WorldY - 0.7f, stocked ? "FORGED PASS STUN!" : "FREEZE! HALL PASS!", "#7EC8E3");
                    }
                }
                AddTrauma(combat, 0.24f);
                events.Add(SimSoundEvent.GadgetThrow);
                return true;

            case GadgetKind.GingerFizz:
                var hpHeal = MathF.Round(40f * powerMult);
                var stHeal = MathF.Round(45f * powerMult);
                player.Hp = Math.Min(player.MaxHp, player.Hp + hpHeal);
                player.Stamina = Math.Min(player.MaxStamina, player.Stamina + stHeal);
                SpawnParticles(combat, player.WorldX, player.WorldY, 8, "#7FD87E");
                RpgSimulation.AddCallout(state, combat.Zone, player.WorldX, player.WorldY - 0.6f, $"+{hpHeal} HP / +{stHeal} ST", "#7FD87E");
                events.Add(SimSoundEvent.SkillUp);
                return true;

            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
        }
    }

    private static void StepCombatPlayer(
        GameState state,
        CombatState combat,
        ZoneDefinition zone,
        IReadOnlyList<WorldRect> colliders,
        PlayerState player,
        RpgInputState input,
        float dt,
        List<SimSoundEvent> events)
    {
        var pc = combat.GetOrCreatePlayerCombat(player.PlayerId);

        // Tick cooldowns
        if (pc.ComboWindowTimer > 0f)
        {
            pc.ComboWindowTimer = Math.Max(0f, pc.ComboWindowTimer - dt);
            if (pc.ComboWindowTimer <= 0f) pc.ComboStep = 0;
        }
        if (pc.AttackTimer > 0f)
        {
            pc.AttackTimer = Math.Max(0f, pc.AttackTimer - dt);
            if (pc.AttackTimer <= 0f) pc.ActiveAttack = AttackKind.None;
        }
        if (pc.AttackCooldown > 0f) pc.AttackCooldown = Math.Max(0f, pc.AttackCooldown - dt);
        if (pc.DodgeCooldown > 0f) pc.DodgeCooldown = Math.Max(0f, pc.DodgeCooldown - dt);
        if (pc.InvulnTimer > 0f) pc.InvulnTimer = Math.Max(0f, pc.InvulnTimer - dt);
        if (pc.ParryFlashTimer > 0f) pc.ParryFlashTimer = Math.Max(0f, pc.ParryFlashTimer - dt);
        if (pc.HurtFlashTimer > 0f) pc.HurtFlashTimer = Math.Max(0f, pc.HurtFlashTimer - dt);

        foreach (var g in HotbarGadgets)
        {
            if (pc.GadgetCooldowns.TryGetValue(g, out var cd) && cd > 0f)
            {
                pc.GadgetCooldowns[g] = Math.Max(0f, cd - dt);
            }
        }

        // Apply decaying knockback velocity safely through ZoneCollision
        (player.WorldX, player.WorldY, pc.KnockbackVx, pc.KnockbackVy) = ActorMotion.StepKnockback(
            zone, colliders, player.WorldX, player.WorldY, pc.KnockbackVx, pc.KnockbackVy, 10f, dt);

        if (pc.Downed)
        {
            pc.IsBlocking = false;
            pc.BlockHeldTime = 0f;
            return;
        }

        var dx = (input.Right ? 1f : 0f) - (input.Left ? 1f : 0f);
        var dy = (input.Down ? 1f : 0f) - (input.Up ? 1f : 0f);
        if (dx != 0f || dy != 0f)
        {
            var len = Hypot(dx, dy);
            dx /= len;
            dy /= len;
            player.Facing = ActorMotion.FacingFor(dx, dy);
        }

        // Ongoing dodge roll
        if (pc.DodgeTimer > 0f)
        {
            pc.DodgeTimer = Math.Max(0f, pc.DodgeTimer - dt);
            var (nx, ny) = ZoneCollision.Move(zone, player.WorldX, player.WorldY, pc.DodgeDirX * DodgeSpeedTilesPerSec * dt, pc.DodgeDirY * DodgeSpeedTilesPerSec * dt, colliders);
            player.WalkPhase = ActorMotion.AdvanceWalk(player.WalkPhase, player.WorldX, player.WorldY, nx, ny);
            player.WorldX = nx;
            player.WorldY = ny;
            return;
        }

        // Start dodge roll (Space / LShift burst)
        if (pc.BufferedDodge > 0f && pc.DodgeCooldown <= 0f && player.Stamina >= DodgeStaminaCost)
        {
            player.Stamina -= DodgeStaminaCost;
            var pressLen = Hypot(pc.BufferedDodgeX, pc.BufferedDodgeY);
            var (fx, fy) = dx != 0f || dy != 0f ? (dx, dy)
                : pressLen > 0f ? (pc.BufferedDodgeX / pressLen, pc.BufferedDodgeY / pressLen)
                : DirectionVector(player.Facing);
            pc.BufferedDodge = 0f;
            pc.DodgeDirX = fx;
            pc.DodgeDirY = fy;
            pc.DodgeTimer = DodgeDurationSeconds;
            pc.InvulnTimer = Math.Max(pc.InvulnTimer, DodgeIFrameSeconds);
            pc.DodgeCooldown = DodgeCooldownSeconds;
            pc.IsBlocking = false;
            pc.BlockHeldTime = 0f;
            SpawnParticles(combat, player.WorldX, player.WorldY + 0.1f, 6, "#E6D2B5");
            events.Add(SimSoundEvent.DodgeRoll);
            return;
        }

        // Textbook Block / Timed Parry
        if (input.BlockHeld && pc.AttackTimer <= 0f)
        {
            if (!pc.IsBlocking)
            {
                pc.IsBlocking = true;
                pc.BlockHeldTime = 0f;
            }
            else
            {
                pc.BlockHeldTime += dt;
            }
        }
        else
        {
            pc.IsBlocking = false;
            pc.BlockHeldTime = 0f;
        }

        // Gadget throw (F / ActionPressed)
        if (pc.BufferedGadget > 0f)
        {
            pc.BufferedGadget = 0f;
            var gadget = HotbarGadgets[Math.Clamp(player.HotbarIndex, 0, HotbarGadgets.Length - 1)];
            UseGadget(state, combat, player, gadget, events);
        }

        // Fair Maze interactive props (Dunk Tank / Confetti Cannon) via InteractPressed
        if (pc.BufferedInteract > 0f && combat.EncounterId == CombatEncounterId.SchoolFairFinale && combat.FairMaze != null)
        {
            pc.BufferedInteract = 0f;
            if (Hypot(player.WorldX - combat.FairMaze.ConfettiCannonX, player.WorldY - combat.FairMaze.ConfettiCannonY) < 2.2f)
            {
                SchoolFairMaze.FireConfettiCannon(state, combat, events, manual: true);
            }
            else if (Hypot(player.WorldX - combat.FairMaze.DunkTankX, player.WorldY - combat.FairMaze.DunkTankY) < 2.2f)
            {
                SchoolFairMaze.TriggerDunkTank(state, combat, events);
            }
        }

        // Heavy Attack (K / RMB) - Lunch-Tray Smash
        if (pc.BufferedHeavy > 0f && pc.AttackCooldown <= 0f && player.Stamina >= HeavyStaminaCost)
        {
            pc.BufferedHeavy = 0f;
            player.Stamina -= HeavyStaminaCost;
            pc.IsBlocking = false;
            pc.ActiveAttack = AttackKind.Heavy;
            pc.AttackTimer = 0.28f;
            pc.AttackCooldown = 0.44f;
            pc.ComboStep = 0;
            if (dx == 0f && dy == 0f) FaceNearestEnemy(combat, zone, colliders, player, AttackKind.Heavy);
            ExecutePlayerAttack(state, combat, zone, colliders, player, AttackKind.Heavy, ComputeHeavyDamage(state), 9.5f, events);
            return;
        }

        // Light Attack (J / LMB) - 3-hit slapstick combo
        if (pc.BufferedLight > 0f && pc.AttackCooldown <= 0f)
        {
            pc.BufferedLight = 0f;
            pc.IsBlocking = false;
            pc.ComboStep = (pc.ComboStep % 3) + 1;
            pc.ComboWindowTimer = 0.78f;
            var kind = pc.ComboStep switch
            {
                1 => AttackKind.Light1,
                2 => AttackKind.Light2,
                _ => AttackKind.Light3
            };
            pc.ActiveAttack = kind;
            pc.AttackTimer = kind == AttackKind.Light3 ? 0.24f : 0.16f;
            pc.AttackCooldown = kind == AttackKind.Light3 ? 0.34f : 0.20f;
            var kb = kind == AttackKind.Light3 ? 6.5f : 3.8f;
            if (dx == 0f && dy == 0f) FaceNearestEnemy(combat, zone, colliders, player, kind);
            ExecutePlayerAttack(state, combat, zone, colliders, player, kind, ComputeLightDamage(state, pc.ComboStep), kb, events);
            return;
        }

        // Movement & Stamina Regeneration
        var moveMult = pc.IsBlocking ? 0.42f : (pc.AttackTimer > 0f ? 0.5f : 1.0f);
        var speed = Constants.PlayerWalkSpeed * moveMult;
        if (dx != 0f || dy != 0f)
        {
            var (nx, ny) = ZoneCollision.Move(zone, player.WorldX, player.WorldY, dx * speed * dt, dy * speed * dt, colliders);
            player.WalkPhase = ActorMotion.AdvanceWalk(player.WalkPhase, player.WorldX, player.WorldY, nx, ny);
            player.WorldX = nx;
            player.WorldY = ny;
        }
        else
        {
            player.WalkPhase = 0f;
        }

        var regenRate = pc.IsBlocking ? ComputeStaminaRegen(state) * 0.4f : ComputeStaminaRegen(state);
        player.Stamina = Math.Min(player.MaxStamina, player.Stamina + regenRate * dt);
    }

    /// <summary>Someone attacking without holding a direction turns toward the closest enemy they could hit.</summary>
    private static void FaceNearestEnemy(CombatState combat, ZoneDefinition zone, IReadOnlyList<WorldRect> colliders, PlayerState player, AttackKind kind)
    {
        var bestDist = CombatShapes.ForPlayer(kind, player.WorldX, player.WorldY, player.Facing).Reach;
        CombatEnemy? best = null;
        foreach (var enemy in combat.Enemies)
        {
            if (!enemy.IsAlive) continue;
            var dist = Hypot(enemy.WorldX - player.WorldX, enemy.WorldY - player.WorldY);
            if (dist > bestDist || !ZoneSweeps.HasClearLine(zone, player.WorldX, player.WorldY, enemy.WorldX, enemy.WorldY, colliders)) continue;
            bestDist = dist;
            best = enemy;
        }
        if (best != null) player.Facing = ActorMotion.FacingFor(best.WorldX - player.WorldX, best.WorldY - player.WorldY);
    }

    private static void ExecutePlayerAttack(
        GameState state,
        CombatState combat,
        ZoneDefinition zone,
        IReadOnlyList<WorldRect> colliders,
        PlayerState player,
        AttackKind kind,
        float rawDamage,
        float knockback,
        List<SimSoundEvent> events)
    {
        var strike = CombatShapes.ForPlayer(kind, player.WorldX, player.WorldY, player.Facing);

        // The swoosh is centred half way out and spans the full reach
        combat.SlashArcs.Add(new CombatSlashArc
        {
            WorldX = strike.X + strike.DirX * strike.Reach * 0.5f,
            WorldY = strike.Y + strike.DirY * strike.Reach * 0.5f,
            Facing = player.Facing,
            Kind = kind,
            Remaining = kind == AttackKind.Heavy ? 0.24f : 0.16f,
            Duration = kind == AttackKind.Heavy ? 0.24f : 0.16f,
            Radius = strike.Reach * 0.5f
        });
        events.Add(kind == AttackKind.Heavy ? SimSoundEvent.AttackHeavy : SimSoundEvent.AttackLight);

        var anyHit = false;
        foreach (var enemy in combat.Enemies)
        {
            if (!enemy.IsAlive) continue;
            if (!strike.Contains(enemy.WorldX, enemy.WorldY)) continue;
            if (!ZoneSweeps.HasClearLine(zone, player.WorldX, player.WorldY, enemy.WorldX, enemy.WorldY, colliders)) continue;

            if (combat.Finisher != null)
            {
                if (combat.Finisher.IsAirborne) continue;
                RpgSimulation.AddCallout(state, combat.Zone, enemy.WorldX, enemy.WorldY - 0.7f, "NO EFFECT!", "#F5C95B");
                SpawnParticles(combat, enemy.WorldX, enemy.WorldY - 0.2f, 4, "#FFF6E4");
                events.Add(SimSoundEvent.BlockParry);
                continue;
            }

            anyHit = true;
            var damage = rawDamage;
            var isTagTeam = state.Mode != MultiplayerMode.Solo
                && enemy.LastHitByPlayerId >= 0
                && enemy.LastHitByPlayerId != player.PlayerId
                && enemy.LastHitTimer > 0f;

            if (isTagTeam)
            {
                damage *= ComputeTagTeamMultiplier(state);
                combat.TagTeamAssists++;
                RpgSimulation.AddCallout(state, combat.Zone, enemy.WorldX, enemy.WorldY - 1.15f, "TAG-TEAM!", "#F5C95B");
            }

            if (enemy.VulnerableTimer > 0f)
            {
                damage *= 1.6f;
            }
            else if (enemy.StunTimer > 0f)
            {
                damage *= 1.25f;
            }

            // Early Rocco's tough varsity armor resists low-level hits to sell the training arc
            if (enemy.Archetype == EnemyArchetype.EarlyRocco && SkillSystem.GetLevel(state, SkillId.Combat) <= 1)
            {
                damage *= 0.65f;
            }

            var (gotThrough, open) = combat.Fair != null ? FairRounds.Weigh(combat, enemy) : RooftopRounds.Weigh(combat, enemy, player, kind);
            var finalDmg = MathF.Round(damage * gotThrough);
            DamageEnemy(combat, enemy, finalDmg);
            enemy.HurtFlashTimer = 0.18f;
            enemy.LastHitByPlayerId = player.PlayerId;
            enemy.LastHitTimer = 2.2f;

            var dirX = enemy.WorldX - player.WorldX;
            var dirY = enemy.WorldY - player.WorldY;
            var dlen = MathF.Max(0.01f, Hypot(dirX, dirY));
            var kbScale = enemy.IsBoss ? 0.65f : 1.0f;
            enemy.KnockbackVx += (dirX / dlen) * knockback * kbScale;
            enemy.KnockbackVy += (dirY / dlen) * knockback * kbScale;

            if (kind == AttackKind.Heavy && enemy.AiState == EnemyAiState.Windup && !enemy.IsBoss)
            {
                enemy.StunTimer = Math.Max(enemy.StunTimer, 1.1f);
                enemy.AiState = EnemyAiState.Stunned;
            }

            SpawnParticles(combat, enemy.WorldX, enemy.WorldY - 0.2f, kind == AttackKind.Heavy ? 12 : 6, "#F5C95B");
            if (enemy.IsDecoy) continue;
            var label = open || combat.Rounds == null && enemy.VulnerableTimer > 0f ? $"-{finalDmg} CRIT!"
                : combat.Rounds != null || gotThrough < 1f ? $"-{finalDmg} guarded"
                : $"-{finalDmg}";
            RpgSimulation.AddCallout(state, combat.Zone, enemy.WorldX, enemy.WorldY - 0.7f, label,
                kind == AttackKind.Heavy ? "#F28C52" : "#FFF6E4");

            if (!enemy.IsAlive)
            {
                combat.TotalEnemiesDefeated++;
                SpawnParticles(combat, enemy.WorldX, enemy.WorldY, 18, "#E8B854");
                RpgSimulation.AddCallout(state, combat.Zone, enemy.WorldX, enemy.WorldY - 0.9f, "KO!", "#7FD87E");
                events.Add(SimSoundEvent.EnemyKo);
            }
            else if (enemy.Archetype == EnemyArchetype.ViperCraneBoss)
            {
                FairRounds.NoteFound(state, combat, enemy);
            }
        }

        if (anyHit)
        {
            FightLesson.NoteStrike(combat);
            var heavy = kind is AttackKind.Heavy or AttackKind.Light3;
            TriggerHitStop(combat, heavy ? 0.08f : 0.045f);
            AddTrauma(combat, heavy ? 0.45f : 0.24f);
            events.Add(SimSoundEvent.EnemyHit);
        }
    }

    private static void StepEnemy(
        GameState state,
        CombatState combat,
        ZoneDefinition zone,
        IReadOnlyList<WorldRect> colliders,
        Lazy<bool[,]> nav,
        CombatEnemy enemy,
        List<PlayerState> activePlayers,
        float dt,
        List<SimSoundEvent> events)
    {
        if (enemy.HurtFlashTimer > 0f) enemy.HurtFlashTimer = Math.Max(0f, enemy.HurtFlashTimer - dt);
        if (enemy.SlowTimer > 0f) enemy.SlowTimer = Math.Max(0f, enemy.SlowTimer - dt);
        if (enemy.VulnerableTimer > 0f) enemy.VulnerableTimer = Math.Max(0f, enemy.VulnerableTimer - dt);
        if (enemy.LastHitTimer > 0f) enemy.LastHitTimer = Math.Max(0f, enemy.LastHitTimer - dt);
        if (enemy.AttackCooldown > 0f) enemy.AttackCooldown = Math.Max(0f, enemy.AttackCooldown - dt);

        // Apply decaying knockback
        (enemy.WorldX, enemy.WorldY, enemy.KnockbackVx, enemy.KnockbackVy) = ActorMotion.StepKnockback(
            zone, colliders, enemy.WorldX, enemy.WorldY, enemy.KnockbackVx, enemy.KnockbackVy, 9f, dt);

        // Stunned
        if (enemy.StunTimer > 0f)
        {
            enemy.StunTimer = Math.Max(0f, enemy.StunTimer - dt);
            enemy.AiState = enemy.StunTimer > 0f ? EnemyAiState.Stunned : EnemyAiState.Chase;
            enemy.WalkPhase = 0f;
            return;
        }

        if (RooftopRounds.HoldsBack(combat) || FairRounds.HoldsBack(combat))
        {
            enemy.WalkPhase = 0f;
            return;
        }

        // Target selection: Walkie Decoy pulls aggro first!
        var decoy = combat.AreaEffects.FirstOrDefault(a =>
            a.Kind == AreaEffectKind.WalkieDecoy &&
            Hypot(a.WorldX - enemy.WorldX, a.WorldY - enemy.WorldY) <= a.Radius);

        PlayerState? targetPlayer = null;
        float tx, ty;
        if (decoy != null)
        {
            tx = decoy.WorldX;
            ty = decoy.WorldY;
        }
        else
        {
            targetPlayer = activePlayers
                .Where(p => !combat.GetOrCreatePlayerCombat(p.PlayerId).Downed)
                .OrderBy(p => Hypot(p.WorldX - enemy.WorldX, p.WorldY - enemy.WorldY))
                .FirstOrDefault();
            if (targetPlayer == null) return;
            tx = targetPlayer.WorldX;
            ty = targetPlayer.WorldY;
        }

        var distToTarget = Hypot(tx - enemy.WorldX, ty - enemy.WorldY);
        var slowMult = enemy.SlowTimer > 0f ? 0.55f : 1.0f;

        switch (enemy.AiState)
        {
            case EnemyAiState.Chase:
                var inSight = ZoneSweeps.HasClearLine(zone, enemy.WorldX, enemy.WorldY, tx, ty, colliders);
                if (distToTarget > 0.1f)
                {
                    enemy.Facing = ActorMotion.Turn(enemy.Facing, tx - enemy.WorldX, ty - enemy.WorldY);
                    if (distToTarget > enemy.AttackRange * 0.85f || !inSight)
                    {
                        WalkEnemyToward(zone, colliders, nav, enemy, tx, ty, enemy.MoveSpeed * slowMult * dt);
                    }
                    else
                    {
                        enemy.WalkPhase = 0f;
                    }
                }

                if (enemy.AttackCooldown <= 0f && !enemy.IsDecoy && !FightLesson.HoldsBack(combat) && inSight && distToTarget <= AttackTriggerRange(enemy))
                {
                    BeginEnemyWindup(state, combat, enemy, tx, ty);
                }
                break;

            case EnemyAiState.Windup:
                enemy.StateTimer -= dt;
                enemy.WalkPhase = 0f;
                if (enemy.StateTimer > EnemyAimLockSeconds && enemy.PendingMove != EnemyMoveKind.ChalkBombToss)
                {
                    enemy.TargetX = tx;
                    enemy.TargetY = ty;
                    if (distToTarget > 0.1f) enemy.Facing = ActorMotion.Turn(enemy.Facing, tx - enemy.WorldX, ty - enemy.WorldY);
                }
                if (enemy.StateTimer > 0f) break;
                if (CombatShapes.IsDash(enemy.PendingMove))
                {
                    BeginEnemyDash(combat, zone, colliders, enemy);
                    events.Add(SimSoundEvent.EnemyDash);
                }
                else
                {
                    ExecuteEnemyMove(state, combat, zone, colliders, enemy, activePlayers, events);
                    BeginEnemyRecovery(enemy);
                }
                break;

            case EnemyAiState.Dash:
                StepEnemyDash(state, combat, zone, colliders, enemy, activePlayers, dt, events);
                break;

            case EnemyAiState.Recover:
                enemy.StateTimer -= dt;
                if (enemy.StateTimer <= 0f) enemy.AiState = EnemyAiState.Chase;
                break;

            case EnemyAiState.Stunned:
                enemy.AiState = EnemyAiState.Chase;
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(enemy.AiState), enemy.AiState, null);
        }
    }

    private static void WalkEnemyToward(
        ZoneDefinition zone,
        IReadOnlyList<WorldRect> colliders,
        Lazy<bool[,]> nav,
        CombatEnemy enemy,
        float tx,
        float ty,
        float step)
    {
        var (wx, wy) = ZoneSweeps.CanWalkStraight(zone, enemy.WorldX, enemy.WorldY, tx, ty, colliders)
            ? (tx, ty)
            : ZoneCollision.NextWaypoint(zone, nav.Value, enemy.WorldX, enemy.WorldY, tx, ty);
        var dx = wx - enemy.WorldX;
        var dy = wy - enemy.WorldY;
        var len = Hypot(dx, dy);
        if (len < 0.001f)
        {
            enemy.WalkPhase = 0f;
            return;
        }
        step = Math.Min(step, len);
        var (mx, my) = ZoneCollision.Move(zone, enemy.WorldX, enemy.WorldY, dx / len * step, dy / len * step, colliders);
        enemy.WalkPhase = ActorMotion.AdvanceWalk(enemy.WalkPhase, enemy.WorldX, enemy.WorldY, mx, my);
        enemy.WorldX = mx;
        enemy.WorldY = my;
    }

    private static void BeginEnemyRecovery(CombatEnemy enemy)
    {
        enemy.AiState = EnemyAiState.Recover;
        enemy.StateTimer = enemy.Archetype == EnemyArchetype.EarlyRocco ? 0.25f : 0.48f;
        enemy.AttackCooldown = enemy.Archetype == EnemyArchetype.EarlyRocco ? 0.42f : 0.85f;
    }

    private static void BeginEnemyDash(CombatState combat, ZoneDefinition zone, IReadOnlyList<WorldRect> colliders, CombatEnemy enemy)
    {
        var lane = CombatShapes.ForEnemy(enemy, zone, colliders);
        enemy.DashFromX = lane.X;
        enemy.DashFromY = lane.Y;
        enemy.DashToX = lane.X + lane.DirX * lane.Reach;
        enemy.DashToY = lane.Y + lane.DirY * lane.Reach;
        enemy.DashMetPlayerIds.Clear();
        enemy.AiState = EnemyAiState.Dash;
        enemy.StateTimer = EnemyDashSeconds;
        enemy.KnockbackVx = 0f;
        enemy.KnockbackVy = 0f;
        SpawnParticles(combat, enemy.WorldX, enemy.WorldY, 6, "#E6D2B5");
    }

    /// <summary>Carries a charge along its lane and hits the first unprotected player it runs into.</summary>
    private static void StepEnemyDash(
        GameState state,
        CombatState combat,
        ZoneDefinition zone,
        IReadOnlyList<WorldRect> colliders,
        CombatEnemy enemy,
        List<PlayerState> activePlayers,
        float dt,
        List<SimSoundEvent> events)
    {
        enemy.StateTimer = Math.Max(0f, enemy.StateTimer - dt);
        var progress = 1f - enemy.StateTimer / EnemyDashSeconds;
        var x = enemy.DashFromX + (enemy.DashToX - enemy.DashFromX) * progress;
        var y = enemy.DashFromY + (enemy.DashToY - enemy.DashFromY) * progress;
        var swept = CombatShapes.Lane(enemy.WorldX, enemy.WorldY, x, y);
        enemy.WalkPhase = ActorMotion.AdvanceWalk(enemy.WalkPhase, enemy.WorldX, enemy.WorldY, x, y);
        enemy.WorldX = x;
        enemy.WorldY = y;

        var lane = CombatShapes.ForEnemy(enemy, zone, colliders);
        var stopped = false;
        foreach (var player in activePlayers)
        {
            var pc = combat.GetOrCreatePlayerCombat(player.PlayerId);
            if (pc.Downed || enemy.DashMetPlayerIds.Contains(player.PlayerId)) continue;
            if (!swept.Contains(player.WorldX, player.WorldY)) continue;
            if (!ZoneSweeps.HasClearLine(zone, x, y, player.WorldX, player.WorldY, colliders)) continue;

            enemy.DashMetPlayerIds.Add(player.PlayerId);
            stopped |= pc.InvulnTimer <= 0f;
            ApplyDamageToPlayer(state, combat, player, enemy, EnemyDamage(enemy), lane.DirX, lane.DirY, events);
        }

        // A parry has already stunned the enemy; do not overwrite that with an ordinary recovery
        if (enemy.AiState == EnemyAiState.Dash && (stopped || enemy.StateTimer <= 0f)) BeginEnemyRecovery(enemy);
    }

    private static float EnemyDamage(CombatEnemy enemy) => enemy.PendingMove switch
    {
        EnemyMoveKind.WillowSuplex => enemy.BaseDamage * 1.55f,
        EnemyMoveKind.ShieldBash or EnemyMoveKind.CaneWhip => enemy.BaseDamage * 1.25f,
        EnemyMoveKind.ChargeTackle or EnemyMoveKind.MirrorDash => enemy.BaseDamage * 1.15f,
        EnemyMoveKind.BasicSwing or EnemyMoveKind.ChalkBombToss => enemy.BaseDamage,
        _ => throw new ArgumentOutOfRangeException(nameof(enemy.PendingMove), enemy.PendingMove, null)
    };

    private static float AttackTriggerRange(CombatEnemy enemy) => enemy.Archetype switch
    {
        EnemyArchetype.EarlyRocco => 2.8f,
        EnemyArchetype.RooftopRocco => 3.2f,
        EnemyArchetype.ViperCraneBoss => 4.2f,
        EnemyArchetype.RedChalkLieutenant => 2.2f,
        EnemyArchetype.RedChalkGoon => 1.65f,
        _ => throw new ArgumentOutOfRangeException(nameof(enemy.Archetype), enemy.Archetype, null)
    };

    private static void BeginEnemyWindup(GameState state, CombatState combat, CombatEnemy enemy, float tx, float ty)
    {
        enemy.MoveCycle++;
        enemy.TargetX = tx;
        enemy.TargetY = ty;
        enemy.AiState = EnemyAiState.Windup;

        switch (enemy.Archetype)
        {
            case EnemyArchetype.EarlyRocco:
                enemy.PendingMove = enemy.MoveCycle % 2 == 0 ? EnemyMoveKind.WillowSuplex : EnemyMoveKind.ChargeTackle;
                enemy.WindupDuration = enemy.PendingMove == EnemyMoveKind.WillowSuplex ? 0.46f : 0.34f;
                if (combat.Lesson is { } lesson) (enemy.PendingMove, enemy.WindupDuration) = FightLesson.MoveFor(lesson.Step);
                break;

            case EnemyArchetype.RooftopRocco:
                enemy.PendingMove = (enemy.MoveCycle % 3) switch
                {
                    0 => EnemyMoveKind.WillowSuplex,
                    1 => EnemyMoveKind.BasicSwing,
                    _ => EnemyMoveKind.ChargeTackle
                };
                enemy.WindupDuration = enemy.PendingMove == EnemyMoveKind.WillowSuplex ? 0.65f : 0.50f;
                if (enemy.PendingMove == EnemyMoveKind.WillowSuplex)
                {
                    RpgSimulation.AddCallout(state, combat.Zone, enemy.WorldX, enemy.WorldY - 0.9f, "WILLOW SUPLEX!", "#F28C52");
                }
                break;

            case EnemyArchetype.RedChalkLieutenant:
                enemy.PendingMove = enemy.MoveCycle % 2 == 0 ? EnemyMoveKind.ShieldBash : EnemyMoveKind.BasicSwing;
                enemy.WindupDuration = 0.56f;
                break;

            case EnemyArchetype.ViperCraneBoss:
                enemy.PendingMove = enemy.BossPhase switch
                {
                    1 => (enemy.MoveCycle % 3) switch
                    {
                        0 => EnemyMoveKind.ChalkBombToss,
                        1 => EnemyMoveKind.CaneWhip,
                        _ => EnemyMoveKind.ChargeTackle
                    },
                    2 => enemy.MoveCycle % 2 == 0 ? EnemyMoveKind.CaneWhip : EnemyMoveKind.MirrorDash,
                    _ => (enemy.MoveCycle % 3) switch
                    {
                        0 => EnemyMoveKind.ChalkBombToss,
                        1 => EnemyMoveKind.MirrorDash,
                        _ => EnemyMoveKind.CaneWhip
                    }
                };
                enemy.WindupDuration = enemy.PendingMove == EnemyMoveKind.ChalkBombToss ? 0.62f : 0.52f;
                break;

            case EnemyArchetype.RedChalkGoon:
                enemy.PendingMove = EnemyMoveKind.BasicSwing;
                enemy.WindupDuration = 0.48f;
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(enemy.Archetype), enemy.Archetype, null);
        }

        enemy.StateTimer = enemy.WindupDuration;
    }

    private static void ExecuteEnemyMove(
        GameState state,
        CombatState combat,
        ZoneDefinition zone,
        IReadOnlyList<WorldRect> colliders,
        CombatEnemy enemy,
        List<PlayerState> activePlayers,
        List<SimSoundEvent> events)
    {
        var strike = CombatShapes.ForEnemy(enemy, zone, colliders);
        if (enemy.PendingMove == EnemyMoveKind.ChalkBombToss)
        {
            combat.AreaEffects.Add(new CombatAreaEffect
            {
                Kind = AreaEffectKind.EnemyChalkBomb,
                WorldX = enemy.TargetX,
                WorldY = enemy.TargetY,
                Radius = strike.Reach,
                Remaining = 1.6f,
                Duration = 1.6f,
                TickTimer = 0.05f
            });
            SpawnParticles(combat, enemy.TargetX, enemy.TargetY, 10, "#C83E3B");
            RpgSimulation.AddCallout(state, combat.Zone, enemy.TargetX, enemy.TargetY - 0.6f, "RED CHALK BOMB!", "#E85C54");
            events.Add(SimSoundEvent.GadgetThrow);
            return;
        }

        var damage = EnemyDamage(enemy);
        foreach (var player in activePlayers)
        {
            var pc = combat.GetOrCreatePlayerCombat(player.PlayerId);
            if (pc.Downed || !strike.Contains(player.WorldX, player.WorldY)) continue;
            if (!ZoneSweeps.HasClearLine(zone, enemy.WorldX, enemy.WorldY, player.WorldX, player.WorldY, colliders)) continue;
            ApplyDamageToPlayer(state, combat, player, enemy, damage, strike.DirX, strike.DirY, events);
        }
    }

    private static void ApplyDamageToPlayer(
        GameState state,
        CombatState combat,
        PlayerState player,
        CombatEnemy? source,
        float rawDamage,
        float dirX,
        float dirY,
        List<SimSoundEvent> events)
    {
        var pc = combat.GetOrCreatePlayerCombat(player.PlayerId);
        if (pc.Downed) return;

        // Dodge i-frames completely evade damage!
        if (pc.InvulnTimer > 0f)
        {
            RpgSimulation.AddCallout(state, combat.Zone, player.WorldX, player.WorldY - 0.7f, "DODGED!", "#7EC8E3");
            return;
        }

        if (combat.Lesson != null) rawDamage *= FightLesson.DamageScale;
        rawDamage *= FairRounds.DamageScale(combat);

        // Textbook Block / Timed Parry
        if (pc.IsBlocking)
        {
            FightLesson.NoteBlocked(combat);
            RooftopRounds.NoteStruck(combat);
            if (pc.BlockHeldTime <= ParryWindowSeconds)
            {
                pc.ParryFlashTimer = 0.35f;
                pc.InvulnTimer = 0.35f;
                player.Stamina = Math.Min(player.MaxStamina, player.Stamina + 16f);
                combat.ParriesLanded++;
                if (source != null)
                {
                    source.StunTimer = Math.Max(source.StunTimer, 2.0f);
                    source.AiState = EnemyAiState.Stunned;
                    source.KnockbackVx -= dirX * 5.5f;
                    source.KnockbackVy -= dirY * 5.5f;
                    RooftopRounds.NoteParried(state, combat, source);
                }
                TriggerHitStop(combat, 0.09f);
                AddTrauma(combat, 0.55f);
                SpawnParticles(combat, player.WorldX, player.WorldY - 0.2f, 12, "#F5C95B");
                RpgSimulation.AddCallout(state, combat.Zone, player.WorldX, player.WorldY - 0.8f, "PARRIED!", "#F5C95B");
                events.Add(SimSoundEvent.BlockParry);
                return;
            }

            var blockedDmg = MathF.Max(2f, MathF.Round(rawDamage * BlockDamageMultiplier));
            player.Hp = Math.Max(0f, player.Hp - blockedDmg);
            player.Stamina = Math.Max(0f, player.Stamina - 8f);
            pc.InvulnTimer = 0.28f;
            pc.KnockbackVx += dirX * 3.0f;
            pc.KnockbackVy += dirY * 3.0f;
            AddTrauma(combat, 0.18f);
            RpgSimulation.AddCallout(state, combat.Zone, player.WorldX, player.WorldY - 0.7f, $"BLOCKED -{blockedDmg}", "#7EC8E3");
            events.Add(SimSoundEvent.BlockParry);
        }
        else
        {
            FightLesson.NoteHurt(combat);
            RooftopRounds.NoteStruck(combat);
            var finalDmg = MathF.Round(rawDamage);
            player.Hp = Math.Max(0f, player.Hp - finalDmg);
            pc.HurtFlashTimer = 0.25f;
            pc.InvulnTimer = 0.36f;
            pc.KnockbackVx += dirX * 6.5f;
            pc.KnockbackVy += dirY * 6.5f;
            TriggerHitStop(combat, 0.055f);
            AddTrauma(combat, 0.42f);
            SpawnParticles(combat, player.WorldX, player.WorldY, 8, "#E85C54");
            RpgSimulation.AddCallout(state, combat.Zone, player.WorldX, player.WorldY - 0.7f, $"-{finalDmg}", "#E85C54");
            events.Add(SimSoundEvent.PlayerHurt);
        }

        if (player.Hp <= 0.01f && (combat.Lesson != null || RoccoFinisher.KeepsStanding(state, combat, player))) player.Hp = 1f;
        if (player.Hp <= 0.01f && FairRounds.CatchFall(state, combat, player, events)) return;
        if (player.Hp <= 0.01f)
        {
            player.Hp = 0f;
            pc.Downed = true;
            pc.ReviveProgress = 0f;
            RpgSimulation.AddCallout(state, combat.Zone, player.WorldX, player.WorldY - 0.9f, "DOWNED!", "#E85C54");
        }
    }

    private static void StepAreaEffects(GameState state, CombatState combat, float dt, List<SimSoundEvent> events)
    {
        for (var i = combat.AreaEffects.Count - 1; i >= 0; i--)
        {
            var fx = combat.AreaEffects[i];
            fx.Remaining -= dt;
            if (fx.Remaining <= 0f)
            {
                combat.AreaEffects.RemoveAt(i);
                continue;
            }

            if (fx.Kind == AreaEffectKind.StinkPellet && combat.Finisher == null)
            {
                fx.TickTimer -= dt;
                if (fx.TickTimer <= 0f)
                {
                    fx.TickTimer = 0.6f;
                    foreach (var enemy in combat.Enemies)
                    {
                        if (!enemy.IsAlive) continue;
                        if (Hypot(enemy.WorldX - fx.WorldX, enemy.WorldY - fx.WorldY) <= fx.Radius)
                        {
                            enemy.SlowTimer = Math.Max(enemy.SlowTimer, 1.2f);
                            DamageEnemy(combat, enemy, 7f);
                            RpgSimulation.AddCallout(state, combat.Zone, enemy.WorldX, enemy.WorldY - 0.6f, "-7 STINK", "#7FD87E");
                            if (!enemy.IsAlive)
                            {
                                combat.TotalEnemiesDefeated++;
                                events.Add(SimSoundEvent.EnemyKo);
                            }
                        }
                    }
                }
            }
            else if (fx.Kind == AreaEffectKind.EnemyChalkBomb)
            {
                fx.TickTimer -= dt;
                if (fx.TickTimer <= 0f)
                {
                    fx.TickTimer = 0.7f;
                    foreach (var p in state.Players)
                    {
                        if (p.Zone != combat.Zone) continue;
                        if (Hypot(p.WorldX - fx.WorldX, p.WorldY - fx.WorldY) <= fx.Radius)
                        {
                            ApplyDamageToPlayer(state, combat, p, null, 14f, 0f, 1f, events);
                        }
                    }
                }
            }
        }
    }

    private static void StepCoopRevives(
        GameState state,
        CombatState combat,
        List<PlayerState> activePlayers,
        float dt,
        List<SimSoundEvent> events)
    {
        foreach (var downed in activePlayers)
        {
            var dpc = combat.GetOrCreatePlayerCombat(downed.PlayerId);
            if (!dpc.Downed) continue;

            var helper = activePlayers.FirstOrDefault(p =>
                p.PlayerId != downed.PlayerId &&
                !combat.GetOrCreatePlayerCombat(p.PlayerId).Downed &&
                Hypot(p.WorldX - downed.WorldX, p.WorldY - downed.WorldY) <= 1.8f);

            if (helper != null)
            {
                dpc.ReviveProgress += dt / 1.15f;
                if (dpc.ReviveProgress >= 1f)
                {
                    dpc.Downed = false;
                    dpc.ReviveProgress = 0f;
                    dpc.InvulnTimer = 1.2f;
                    downed.Hp = MathF.Round(downed.MaxHp * 0.45f);
                    downed.Stamina = MathF.Round(downed.MaxStamina * 0.5f);
                    RpgSimulation.AddCallout(state, combat.Zone, downed.WorldX, downed.WorldY - 0.8f, "REVIVED!", "#7FD87E");
                    events.Add(SimSoundEvent.SkillUp);
                }
            }
            else
            {
                dpc.ReviveProgress = Math.Max(0f, dpc.ReviveProgress - dt * 0.5f);
            }
        }
    }

    private static void StepSoloSidekickAssist(GameState state, CombatState combat, float dt, List<SimSoundEvent> events)
    {
        var charmLv = SkillSystem.GetLevel(state, SkillId.Charm);
        combat.SidekickAssistTimer -= dt;
        if (combat.SidekickAssistTimer > 0f) return;

        combat.SidekickAssistTimer = Math.Max(4.2f, 7.2f - (charmLv - 1) * 0.4f);
        var nearest = combat.Enemies.FirstOrDefault(e => e.IsAlive && e.StunTimer <= 0f);
        if (nearest == null) return;

        nearest.StunTimer = Math.Max(nearest.StunTimer, 1.5f);
        nearest.AiState = EnemyAiState.Stunned;
        SpawnParticles(combat, nearest.WorldX, nearest.WorldY - 0.3f, 8, "#FFF6E4");
        RpgSimulation.AddCallout(state, combat.Zone, nearest.WorldX, nearest.WorldY - 0.9f, "DANNY FLASH! STUNNED!", "#F5C95B");
        events.Add(SimSoundEvent.GadgetThrow);
    }

    private static bool TryStun(GameState state, CombatState combat, CombatEnemy enemy, float seconds)
    {
        if (combat.Finisher != null)
        {
            RpgSimulation.AddCallout(state, combat.Zone, enemy.WorldX, enemy.WorldY - 0.8f, "SHRUGGED OFF!", "#F5C95B");
            return false;
        }
        enemy.StunTimer = Math.Max(enemy.StunTimer, seconds);
        enemy.AiState = EnemyAiState.Stunned;
        return true;
    }

    internal static void DamageEnemy(CombatState combat, CombatEnemy enemy, float amount)
    {
        var floor = Math.Min(enemy.Hp, Math.Max(RoccoFinisher.MinimumHealth(enemy), Math.Max(RooftopRounds.MinimumHealth(combat, enemy), FairRounds.MinimumHealth(combat, enemy))));
        enemy.Hp = Math.Max(floor, enemy.Hp - amount);
    }

    private static void ApplyInstantChalkStun(
        GameState state,
        CombatState combat,
        float cx,
        float cy,
        float radius,
        int playerId,
        List<SimSoundEvent> events)
    {
        var hit = 0;
        foreach (var enemy in combat.Enemies)
        {
            if (!enemy.IsAlive) continue;
            if (Hypot(enemy.WorldX - cx, enemy.WorldY - cy) <= radius)
            {
                if (!TryStun(state, combat, enemy, 2.6f)) continue;
                enemy.LastHitByPlayerId = playerId;
                enemy.LastHitTimer = 2.5f;
                hit++;
                RpgSimulation.AddCallout(state, combat.Zone, enemy.WorldX, enemy.WorldY - 0.8f, "STUNNED!", "#FFF6E4");
            }
        }
        if (hit > 0) events.Add(SimSoundEvent.EnemyHit);
    }

    private static void CheckEncounterOutcome(
        GameState state,
        CombatState combat,
        List<PlayerState> activePlayers,
        List<SimSoundEvent> events)
    {
        // Nobody carries on for Viper once he is down.
        var anyEnemyAlive = combat is { Fair: not null, PrimaryBoss: { } viper } ? viper.IsAlive : combat.Enemies.Any(e => e.IsAlive);
        var anyPlayerStanding = activePlayers.Any(p => !combat.GetOrCreatePlayerCombat(p.PlayerId).Downed);

        if (!anyEnemyAlive)
        {
            ResolveVictory(state, combat, activePlayers, events);
            return;
        }

        if (activePlayers.Count > 0 && !anyPlayerStanding)
        {
            ResolveDefeat(state, combat, activePlayers, events);
        }
    }

    private static void ResolveVictory(
        GameState state,
        CombatState combat,
        List<PlayerState> activePlayers,
        List<SimSoundEvent> events)
    {
        combat.Active = false;
        combat.LastOutcomeVictory = true;
        state.ActiveEncounterId = null;
        var leadId = activePlayers.FirstOrDefault()?.PlayerId ?? 0;
        events.Add(SimSoundEvent.BossVictory);

        switch (combat.EncounterId)
        {
            case CombatEncounterId.EarlyBullyAmbush:
                throw new InvalidOperationException("The first Rocco fight cannot be won; see RoccoFinisher.");

            case CombatEncounterId.RooftopShowdown:
                CaseBoard.AddClue(state, "viper_shed", "Rocco's Shed Key",
                    "After a clean Rooftop Showdown, Rocco handed over the hedge-gate key to Viper's Red Chalk Hangout.",
                    ZoneId.Rooftop, leadId, events);
                state.WorldFlags.Add("shed_gate_unlocked");
                state.WorldFlags.Add("rocco_ally");
                SkillSystem.AwardXp(state, SkillId.Combat, 35, events);
                CaseBoard.CompleteMilestone(state, MilestoneId.RooftopShowdown, leadId, events);
                var roccoNpc = state.Npcs.FirstOrDefault(n => n.Id == NpcId.Rocco);
                if (roccoNpc != null) roccoNpc.FriendshipHearts = Math.Max(roccoNpc.FriendshipHearts, 3);
                RpgSimulation.RefreshNpcSchedules(state);
                SceneDirector.Start(state, SceneId.WhatRoccoOwes, leadId);
                break;

            case CombatEncounterId.GangHangoutRaid:
                state.WorldFlags.Add("gang_shed_cleared");
                CaseBoard.AddClue(state, "fair_maze_map", "Viper's Fairground Ledger",
                    "Viper's crew gave up his book: everyone who owes him, and a map of the School Fair with his way out marked in red.",
                    ZoneId.GangHangout, leadId, events);
                SkillSystem.AwardXp(state, SkillId.Combat, 30, events);
                SkillSystem.AwardXp(state, SkillId.Investigation, 20, events);
                CaseBoard.CompleteMilestone(state, MilestoneId.GangLeaderLead, leadId, events);
                RpgSimulation.RefreshNpcSchedules(state);
                SceneDirector.Start(state, SceneId.ViperGetsAway, leadId);
                break;

            case CombatEncounterId.SchoolFairFinale:
                CaseBoard.AddClue(state, "badge_recovered", "Mayor's Star Badge Recovered",
                    "It was in Viper's pocket the whole time. Everybody he had been nice to helped to get it out.",
                    ZoneId.SchoolFairMaze, leadId, events);
                if (!state.Inventory.Any(i => i.ItemId == "mayors_star_badge"))
                {
                    state.Inventory.Add(new InventoryStack
                    {
                        ItemId = "mayors_star_badge",
                        Label = "Mayor's Star Badge",
                        Description = "Chief Vance's own badge. Slightly chalky. It goes back in the case, and not in anyone's pocket.",
                        Quantity = 1
                    });
                }
                CaseBoard.CompleteMilestone(state, MilestoneId.SchoolFairFinale, leadId, events);
                state.Money += 150;
                SkillSystem.AwardXp(state, SkillId.Combat, 40, events);
                SkillSystem.AwardXp(state, SkillId.Charm, 25, events);
                foreach (var p in state.Players)
                {
                    p.Hp = p.MaxHp;
                    p.Stamina = p.MaxStamina;
                    combat.GetOrCreatePlayerCombat(p.PlayerId).Downed = false;
                }
                RpgSimulation.RefreshNpcSchedules(state);
                SceneDirector.Start(state, SceneId.Goodbyes, leadId);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(combat.EncounterId), combat.EncounterId, null);
        }
    }

    private static void ResolveDefeat(
        GameState state,
        CombatState combat,
        List<PlayerState> activePlayers,
        List<SimSoundEvent> events)
    {
        combat.Active = false;
        combat.LastOutcomeVictory = false;
        state.ActiveEncounterId = null;
        var leadId = activePlayers.FirstOrDefault()?.PlayerId ?? 0;

        foreach (var p in activePlayers)
        {
            p.Hp = MathF.Round(p.MaxHp * 0.65f);
            p.Stamina = p.MaxStamina;
            combat.GetOrCreatePlayerCombat(p.PlayerId).Downed = false;
        }

        if (combat.EncounterId == CombatEncounterId.EarlyBullyAmbush)
        {
            // Canonical comedic non-fatal defeat wake-up -> motivates training!
            CaseBoard.AddClue(state, "rocco_turf", "Rocco's Courtyard Ambush",
                (combat.Finisher != null
                    ? "You held your own until Rocco stopped playing around, then he flattened you - he's tough,"
                    : "Rocco floored you in two seconds flat - he's tough,") +
                " honor-bound, and spars on the Rooftop every afternoon.",
                ZoneId.Courtyard, leadId, events);
            SkillSystem.AwardXp(state, SkillId.Combat, 15, events);
            CaseBoard.CompleteMilestone(state, MilestoneId.EarlyBullyBeatdown, leadId, events);
            RpgSimulation.RefreshNpcSchedules(state);
            SceneDirector.Start(state, SceneId.NineSeconds, leadId);
            return;
        }

        // Non-fatal Clinic / Dorm recovery for other fights so player can retry anytime
        if (combat.EncounterId == CombatEncounterId.SchoolFairFinale)
        {
            var (archX, archY) = WillowCreekWorld.FairArchFront;
            foreach (var p in activePlayers)
                (p.Zone, p.WorldX, p.WorldY, p.Facing) = (ZoneId.Courtyard, p.PlayerId == leadId ? archX : archX - 1f, archY, Direction.S);
            state.ZoneTransitionCounter++;
            state.ToastMessage = $"They got you out. Round {(combat.Fair?.Round ?? 0) + 1} is waiting: go back in the arch!";
        }

        else if (combat.EncounterId == CombatEncounterId.GangHangoutRaid)
        {
            PositionForEncounter(state, ZoneId.Courtyard, 17.8f, 8.2f, leadId, bringPartner: false);
            foreach (var p in activePlayers.Where(p => p.PlayerId != leadId))
                (p.Zone, p.WorldX, p.WorldY) = (ZoneId.Courtyard, 16.8f, 8.8f);
            state.ZoneTransitionCounter++;
            state.ToastMessage = "Rocco carried you out! Talk to him when you want another go.";
        }
        else state.ToastMessage = "Knocked out! Catch your breath, train up, and retry whenever you're ready.";
        state.ToastTimer = 4.5f;
        events.Add(SimSoundEvent.Sleep);
        RpgSimulation.RefreshNpcSchedules(state);
    }

    internal static CombatEnemy CreateCrew(string id, string key, EnemyArchetype archetype, bool isBoss, float x, float y)
    {
        var member = SceneCast.Get(key);
        var enemy = CreateEnemy(id, member.Name, archetype, member.Look.Row, isBoss, x, y);
        enemy.Sheet = member.Look.Sheet;
        return enemy;
    }

    internal static CombatEnemy CreateEnemy(
        string id,
        string name,
        EnemyArchetype archetype,
        int spriteRow,
        bool isBoss,
        float x,
        float y)
    {
        var (hp, speed, dmg, range) = archetype switch
        {
            EnemyArchetype.EarlyRocco => (255f, 4.1f, 28f, 1.7f),
            EnemyArchetype.RooftopRocco => (780f, 3.25f, 18f, 1.65f),
            EnemyArchetype.RedChalkGoon => (72f, 2.9f, 11f, 1.45f),
            EnemyArchetype.RedChalkLieutenant => (135f, 2.65f, 16f, 1.6f),
            EnemyArchetype.ViperCraneBoss => (1150f, 3.4f, 19f, 1.85f),
            _ => throw new ArgumentOutOfRangeException(nameof(archetype), archetype, null)
        };

        return new CombatEnemy
        {
            Id = id,
            Name = name,
            Archetype = archetype,
            SpriteRow = spriteRow,
            IsBoss = isBoss,
            WorldX = x,
            WorldY = y,
            Hp = hp,
            MaxHp = hp,
            MoveSpeed = speed,
            BaseDamage = dmg,
            AttackRange = range
        };
    }

    private static void PositionForEncounter(
        GameState state,
        ZoneId zone,
        float x,
        float y,
        int initiatorPlayerId,
        bool bringPartner)
    {
        var initiator = state.GetPlayer(initiatorPlayerId);
        initiator.Zone = zone;
        initiator.WorldX = x;
        initiator.WorldY = y;
        initiator.Facing = Direction.E;

        foreach (var other in state.Players)
        {
            if (other.PlayerId == initiatorPlayerId) continue;
            if (bringPartner || other.Zone == zone)
            {
                other.Zone = zone;
                other.WorldX = x - 1.0f;
                other.WorldY = y + 0.6f;
                other.Facing = Direction.E;
            }
        }

        if (state.Mode == MultiplayerMode.Solo && state.Sidekick.Recruited && state.Sidekick.Following)
        {
            state.Sidekick.Zone = zone;
            state.Sidekick.WorldX = Math.Max(2.2f, x - 1.4f);
            state.Sidekick.WorldY = y + 0.5f;
        }
    }

    private static void StepVisualEffects(CombatState combat, float dt)
    {
        for (var i = combat.SlashArcs.Count - 1; i >= 0; i--)
        {
            combat.SlashArcs[i].Remaining -= dt;
            if (combat.SlashArcs[i].Remaining <= 0f) combat.SlashArcs.RemoveAt(i);
        }

        for (var i = combat.Particles.Count - 1; i >= 0; i--)
        {
            var pt = combat.Particles[i];
            pt.Remaining -= dt;
            if (pt.Remaining <= 0f)
            {
                combat.Particles.RemoveAt(i);
                continue;
            }
            pt.WorldX += pt.Vx * dt;
            pt.WorldY += pt.Vy * dt;
            pt.Vx *= MathF.Exp(-4f * dt);
            pt.Vy *= MathF.Exp(-4f * dt);
        }
    }

    internal static void SpawnParticles(CombatState combat, float x, float y, int count, string colorHex)
    {
        for (var i = 0; i < count; i++)
        {
            var angle = (MathF.PI * 2f / Math.Max(1, count)) * i + (combat.ElapsedSeconds * 3f);
            var speed = 1.6f + (i % 3) * 0.9f;
            combat.Particles.Add(new CombatParticle
            {
                WorldX = x,
                WorldY = y,
                Vx = MathF.Cos(angle) * speed,
                Vy = MathF.Sin(angle) * speed,
                Remaining = 0.36f,
                Duration = 0.36f,
                ColorHex = colorHex,
                SizePx = 4f + (i % 3)
            });
        }
    }

    public static float Hypot(float dx, float dy) => MathF.Sqrt(dx * dx + dy * dy);

    public static (float X, float Y) DirectionVector(Direction dir) => dir switch
    {
        Direction.N => (0f, -1f),
        Direction.E => (1f, 0f),
        Direction.S => (0f, 1f),
        Direction.W => (-1f, 0f),
        _ => throw new ArgumentOutOfRangeException(nameof(dir), dir, null)
    };
}
