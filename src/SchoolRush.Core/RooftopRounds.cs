namespace SchoolRush.Core;

public sealed class RooftopRoundsState
{
    /// <summary>Whose lesson each round is about, first round first.</summary>
    public List<NpcId> Coaches { get; set; } = [];
    public int Round { get; set; }
    /// <summary>How often this round has been lost. Rocco guards a little less each time, so nobody can be stuck here.</summary>
    public int Losses { get; set; }
    /// <summary>Seconds left of the orange slices between two rounds, or 0 while they fight.</summary>
    public float BreakTimer { get; set; }
    /// <summary>Whether Rocco is in the middle of a swing, and whether that swing has met anybody.</summary>
    public bool Swinging { get; set; }
    public bool Struck { get; set; }
    public float FlashTimer { get; set; }
}

/// <summary>
/// The rooftop fight is three rounds, each about something a friend taught the player. Rocco guards himself well, so
/// most hits do little; that friend's trick is what opens him up. A lost fight starts again at the round it reached.
/// </summary>
public static class RooftopRounds
{
    public const int Count = 3;
    public const float BreakSeconds = 3.5f;
    private const float QuipSeconds = 3f;
    public const float WobbleSeconds = 2.2f;

    private const float GuardedScale = 0.3f;
    private const float GuardLostPerDefeat = 0.15f;
    private const float WrongTrickScale = 0.55f;
    private const float ThirdBeatScale = 2.3f;
    private const float FlashEverySeconds = 4f;
    private const float FlashStunSeconds = 1.8f;
    private const float BreakHeal = 0.4f;

    /// <summary>Who stands in for a friend who was left out, for saves from before there were training days.</summary>
    private static readonly NpcId[] Substitutes = [NpcId.UncleLou, NpcId.Nadia, NpcId.Tessa];

    private static readonly (NpcId Id, float X, float Y)[] Crowd =
    [
        (NpcId.Nadia, 3.2f, 5.2f), (NpcId.Tessa, 2.0f, 6.3f), (NpcId.Danny, 3.6f, 7.2f), (NpcId.UncleLou, 2.2f, 8.4f)
    ];

    /// <summary>Where a friend stands to watch, while the fight is on.</summary>
    public static NpcPlacement? CrowdSpot(GameState state, NpcId id) =>
        state.Combat is { Active: true, Rounds: not null } ? WatchesFrom(id) : null;

    /// <summary>A friend's place by the wall, out of the way of the fight, or null for anyone who isn't in the crowd.</summary>
    public static NpcPlacement? WatchesFrom(NpcId id)
    {
        foreach (var (who, x, y) in Crowd)
            if (who == id) return new(ZoneId.Rooftop, x, y, Direction.E);
        return null;
    }

    public static void Begin(GameState state, CombatState combat, CombatState? before)
    {
        var coaches = StoryPlan.Training.Where(t => StoryPlan.Played(state, t.Scene))
            .OrderBy(t => state.SceneDays[t.Scene]).Select(t => t.Friend)
            .Concat(Substitutes).Distinct().Take(Count).ToList();
        var lost = before is { EncounterId: CombatEncounterId.RooftopShowdown, Active: false, LastOutcomeVictory: false } ? before.Rounds : null;
        var round = lost?.Round ?? 0;
        combat.Rounds = new RooftopRoundsState { Coaches = coaches, Round = round, Losses = lost == null ? 0 : lost.Losses + 1, FlashTimer = FlashEverySeconds / 2f };
        var rocco = combat.Enemies[0];
        rocco.Hp = rocco.MaxHp * (Count - round) / Count;
        CombatRemarks.Say(combat, SceneCast.Rocco, round == 0 ? "Round one. Don't make it weird." : $"Back for round {round + 1}? You're stubborn. I like that.", QuipSeconds);
        AddTip(state, combat);
    }

    public static NpcId Coach(RooftopRoundsState rounds) => rounds.Coaches[rounds.Round];

    public static (string Title, string Text) Prompt(RooftopRoundsState rounds) =>
        ($"ROUND {rounds.Round + 1} OF {Count}", rounds.BreakTimer > 0f ? "Orange slices! Get your breath back." : Coach(rounds) switch
        {
            NpcId.UncleLou => "Lou's trick: dodge a swing, then hit him while he wobbles",
            NpcId.Nadia => "Nadia's trick: the third hit in a row is the one that counts",
            NpcId.Tessa => "Tessa's trick: throw a gadget, then hit him while it works",
            NpcId.Danny => "Danny's trick: wait for his flash, then hit him from behind",
            var other => throw new ArgumentOutOfRangeException(nameof(rounds), other, null)
        });

    public static bool HoldsBack(CombatState combat) => combat.Rounds is { BreakTimer: > 0f };

    /// <summary>One round cannot run into the next, however hard the last hit was.</summary>
    public static float MinimumHealth(CombatState combat, CombatEnemy enemy) =>
        combat.Rounds is { } rounds ? enemy.MaxHp * (Count - 1 - rounds.Round) / Count : 0f;

    public static float CooldownScale(CombatState combat) => combat.Rounds is { } rounds && Coach(rounds) == NpcId.Tessa ? 0.5f : 1f;

    /// <summary>How much of a hit gets through, and whether it was the opening this round is about.</summary>
    public static (float Scale, bool Open) Weigh(CombatState combat, CombatEnemy rocco, PlayerState player, AttackKind kind)
    {
        if (combat.Rounds is not { } rounds) return (1f, false);
        var open = Coach(rounds) switch
        {
            NpcId.UncleLou => rocco.VulnerableTimer > 0f,
            NpcId.Nadia => kind == AttackKind.Light3,
            NpcId.Tessa => rocco.StunTimer > 0f || rocco.SlowTimer > 0f || combat.AreaEffects.Any(a => a.Kind == AreaEffectKind.WalkieDecoy),
            NpcId.Danny => rocco.StunTimer > 0f && !IsInFront(rocco, player),
            var other => throw new ArgumentOutOfRangeException(nameof(combat), other, null)
        };
        if (open) return (Coach(rounds) == NpcId.Nadia ? ThirdBeatScale : 1f, true);
        var guarded = Math.Min(1f, GuardedScale + rounds.Losses * GuardLostPerDefeat);
        return (rocco.StunTimer > 0f || rocco.VulnerableTimer > 0f ? Math.Max(WrongTrickScale, guarded) : guarded, false);
    }

    public static void NoteStruck(CombatState combat)
    {
        if (combat.Rounds is { } rounds) rounds.Struck = true;
    }

    public static void NoteParried(GameState state, CombatState combat, CombatEnemy rocco)
    {
        if (combat.Rounds is { } rounds && Coach(rounds) == NpcId.UncleLou) Wobble(state, combat, rocco);
    }

    public static void Step(GameState state, CombatState combat, IReadOnlyList<PlayerState> players, float dt, List<SimSoundEvent> events)
    {
        if (combat.Rounds is not { } rounds) return;
        var rocco = combat.Enemies[0];
        if (!rocco.IsAlive) return;

        if (rounds.BreakTimer > 0f)
        {
            rounds.BreakTimer = Math.Max(0f, rounds.BreakTimer - dt);
            if (rounds.BreakTimer > 0f) return;
            rounds.Round++;
            rounds.Losses = 0;
            (rounds.Swinging, rounds.Struck, rounds.FlashTimer) = (false, false, FlashEverySeconds / 2f);
            rocco.AttackCooldown = 0.8f;
            CombatRemarks.Say(combat, SceneCast.Rocco, rounds.Round == Count - 1 ? "Last round. I'm not even tired. I'm just sitting down soon." : "Round two. That orange was really good.", QuipSeconds);
            AddTip(state, combat);
            events.Add(SimSoundEvent.SuspicionUp);
            return;
        }

        if (rounds.Round < Count - 1 && rocco.Hp <= MinimumHealth(combat, rocco) + 0.5f)
        {
            StartBreak(state, combat, rounds, rocco, players, events);
            return;
        }

        if (rocco.AiState is EnemyAiState.Windup or EnemyAiState.Dash) rounds.Swinging = true;
        else
        {
            if (rounds is { Swinging: true, Struck: false } && Coach(rounds) == NpcId.UncleLou && rocco.AiState == EnemyAiState.Recover) Wobble(state, combat, rocco);
            (rounds.Swinging, rounds.Struck) = (false, false);
        }

        if (Coach(rounds) == NpcId.Danny) StepFlash(state, combat, rounds, rocco, dt, events);
    }

    private static void StepFlash(GameState state, CombatState combat, RooftopRoundsState rounds, CombatEnemy rocco, float dt, List<SimSoundEvent> events)
    {
        rounds.FlashTimer -= dt;
        if (rounds.FlashTimer > 0f || rocco.AiState == EnemyAiState.Dash) return;
        rounds.FlashTimer = FlashEverySeconds;
        (rocco.StunTimer, rocco.AiState) = (Math.Max(rocco.StunTimer, FlashStunSeconds), EnemyAiState.Stunned);
        CombatSystem.SpawnParticles(combat, rocco.WorldX, rocco.WorldY - 0.3f, 8, "#FFF6E4");
        RpgSimulation.AddCallout(state, combat.Zone, rocco.WorldX, rocco.WorldY - 0.9f, "FLASH!", "#F5C95B");
        events.Add(SimSoundEvent.GadgetThrow);
    }

    private static void Wobble(GameState state, CombatState combat, CombatEnemy rocco)
    {
        rocco.VulnerableTimer = WobbleSeconds;
        if (rocco.AiState == EnemyAiState.Recover) rocco.StateTimer = WobbleSeconds - 0.3f;
        RpgSimulation.AddCallout(state, combat.Zone, rocco.WorldX, rocco.WorldY - 0.9f, "WOBBLING!", "#F5C95B");
    }

    private static void StartBreak(GameState state, CombatState combat, RooftopRoundsState rounds, CombatEnemy rocco, IReadOnlyList<PlayerState> players, List<SimSoundEvent> events)
    {
        rounds.BreakTimer = BreakSeconds;
        combat.AreaEffects.Clear();
        (rocco.AiState, rocco.StunTimer, rocco.VulnerableTimer, rocco.SlowTimer, rocco.WalkPhase) = (EnemyAiState.Chase, 0f, 0f, 0f, 0f);
        foreach (var player in players)
        {
            var fighter = combat.GetOrCreatePlayerCombat(player.PlayerId);
            (fighter.Downed, fighter.ReviveProgress) = (false, 0f);
            player.Hp = Math.Min(player.MaxHp, player.Hp + player.MaxHp * BreakHeal);
            player.Stamina = player.MaxStamina;
        }
        CombatRemarks.Say(combat, SceneCast.KeyOf(state, Coach(rounds)), Coach(rounds) switch
        {
            NpcId.UncleLou => "That's my bucket work! I'm not crying, it's the gutters!",
            NpcId.Nadia => "THREE! Did you hear that? That was a THREE!",
            NpcId.Tessa => "As seen on the roof! Ten percent off, today only!",
            NpcId.Danny => "I got it! It's mostly elbow, but I got it!",
            var other => throw new ArgumentOutOfRangeException(nameof(rounds), other, null)
        }, BreakSeconds);
        foreach (var (id, x, y) in Crowd)
        {
            if (!state.Npcs.Any(n => n.Id == id && n.Zone == combat.Zone)) continue;
            RpgSimulation.AddCallout(state, combat.Zone, x, y - 1f, id switch
            {
                NpcId.Nadia => "clap clap",
                NpcId.Tessa => "ka-ching",
                NpcId.Danny => "SNAP!",
                NpcId.UncleLou => "clap clap",
                _ => throw new ArgumentOutOfRangeException(nameof(state), id, null)
            }, "#7FD87E");
        }
        events.Add(SimSoundEvent.MilestoneComplete);
    }

    private static bool IsInFront(CombatEnemy rocco, PlayerState player)
    {
        var (fx, fy) = CombatSystem.DirectionVector(rocco.Facing);
        var (dx, dy) = (player.WorldX - rocco.WorldX, player.WorldY - rocco.WorldY);
        return fx * dx + fy * dy > 0.6f * CombatSystem.Hypot(dx, dy);
    }

    /// <summary>The friend this round is about shouts their advice, once Rocco has had his say.</summary>
    private static void AddTip(GameState state, CombatState combat) =>
        CombatRemarks.Then(combat, SceneCast.KeyOf(state, Coach(combat.Rounds!)), Coach(combat.Rounds!) switch
        {
            NpcId.UncleLou => "Let him swing and miss, THEN hit him! Like the sponges!",
            NpcId.Nadia => "One, two, THREE! It's the third one that counts!",
            NpcId.Tessa => "Throw something! Hit him while he coughs!",
            NpcId.Danny => "I'll flash, and you get round behind him!",
            var other => throw new ArgumentOutOfRangeException(nameof(combat), other, null)
        }, QuipSeconds);
}
