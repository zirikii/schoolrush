using System.Text.Json.Serialization;

namespace SchoolRush.Core;

/// <summary>The three places at the fair that need somebody. Each one is what opens Viper up in one round.</summary>
public enum FairPost { Lights, Mirrors, Cannon }

/// <summary>A friend at their post. Strength is 1 to 4: turning up, training together, being close, and suiting the job each add one.</summary>
public sealed class FairHelper
{
    public NpcId Id { get; set; }
    public FairPost Post { get; set; }
    public int Strength { get; set; } = 1;
}

/// <summary>Someone who is on the player's side during the fight, and where they stand.</summary>
public readonly record struct FairPerson(string Key, float X, float Y, Direction Facing);

public sealed class FairRoundsState
{
    public List<FairHelper> Helpers { get; set; } = [];
    /// <summary>Whoever the player sat with on the roof the night before. They catch the player once.</summary>
    public NpcId? Companion { get; set; }
    public bool MercerAtTheGate { get; set; }
    public int Round { get; set; }
    /// <summary>How often this round has been lost. Viper guards less and hits softer each time, so nobody can be stuck here.</summary>
    public int Losses { get; set; }
    /// <summary>Seconds left of the breather between two rounds, or 0 while they fight.</summary>
    public float BreakTimer { get; set; }
    /// <summary>Seconds until the friends at this round's post do their part again.</summary>
    public float HelpTimer { get; set; }
    /// <summary>Seconds left of the arrow over the real Viper.</summary>
    public float MarkTimer { get; set; }
    public float ShuffleTimer { get; set; }
    public int Shuffles { get; set; }
    /// <summary>Whether the real Viper has been hit since the mirrors last moved.</summary>
    public bool Found { get; set; }
    /// <summary>Seconds until somebody slips past Rocco in the last round, or below 0 when nobody will.</summary>
    public float RunnerTimer { get; set; } = -1f;
    public bool RescueUsed { get; set; }
    /// <summary>Seconds left of the companion standing over the player they just caught.</summary>
    public float RescueTimer { get; set; }
    public float RescueX { get; set; }
    public float RescueY { get; set; }

    [JsonIgnore]
    public FairPost Post => (FairPost)Round;
}

/// <summary>
/// Viper's fight is three rounds: chalk dust, mirrors, and one last cloud that only the confetti cannon can shift. Each
/// round has its own way to open him up that anybody can use alone, and the friends posted there the night before do it
/// too, better the closer they are. A lost fight starts again at the round it reached.
/// </summary>
public static class FairRounds
{
    public const int Count = 3;
    public const float BreakSeconds = 4f;
    public const float DecoyHealth = 1f;
    private const float QuipSeconds = 3f;

    /// <summary>What is left of him when each round ends. The last one is the longest, because it is the last one.</summary>
    private static readonly float[] LeftAfter = [0.7f, 0.42f, 0f];

    private const float GuardedScale = 0.3f;
    private const float GuardLostPerDefeat = 0.15f;
    private const float WrongTrickScale = 0.55f;
    private const float DamageLostPerDefeat = 0.12f;
    private const float LeastDamage = 0.5f;
    private const float BreakHeal = 0.4f;
    private const float FirstHelpSeconds = 3f;
    private const float FirstShotSeconds = 2.5f;
    private const float ShuffleSeconds = 8f;
    private const float FoundSeconds = 3.6f;
    private const float RunnerSeconds = 6f;
    private const float ClearOfPlayers = 2.6f;
    private const float RescueSeconds = 2.6f;

    private static readonly NpcId[] Friends = [NpcId.Danny, NpcId.Nadia, NpcId.Tessa];

    /// <summary>In front of a mirror each, so there is always somewhere for him to step out of.</summary>
    private static readonly ScenePoint[] MirrorSpots =
    [
        new(6.4f, 7.6f), new(18.9f, 7.6f), new(12.8f, 7.0f), new(5.4f, 12.6f), new(16.6f, 12.6f), new(9.0f, 12.8f), new(9.6f, 4.8f), new(16.4f, 4.8f)
    ];

    private static readonly ScenePoint[][] PostSpots =
    [
        [new(6.6f, 3.9f), new(5.4f, 4.0f), new(7.9f, 4.0f)],
        [new(19.5f, 11.8f), new(19.7f, 13.0f), new(20.9f, 13.4f)],
        [new(11.2f, 12.1f), new(14.8f, 12.1f), new(15.1f, 13.2f)]
    ];

    public static readonly ScenePoint RoccoSpot = new(12.0f, 15.7f);
    public static readonly ScenePoint MercerSpot = new(14.0f, 15.7f);

    public static string FlagFor(NpcId friend, FairPost post) => $"post_{friend}_{post}".ToLowerInvariant();

    public static string CompanionFlag(NpcId friend) => $"night_with_{friend}".ToLowerInvariant();

    public static bool Suits(NpcId friend, FairPost post) => Best(friend) == post;

    /// <summary>Where each friend shines, which is also where they go in saves from before anybody was asked.</summary>
    private static FairPost Best(NpcId friend) => friend switch
    {
        NpcId.Danny => FairPost.Lights,
        NpcId.Nadia => FairPost.Mirrors,
        NpcId.Tessa => FairPost.Cannon,
        _ => throw new ArgumentOutOfRangeException(nameof(friend), friend, null)
    };

    public static FairPost PostOf(GameState state, NpcId friend) =>
        Enum.GetValues<FairPost>().Cast<FairPost?>().FirstOrDefault(p => state.WorldFlags.Contains(FlagFor(friend, p!.Value))) ?? Best(friend);

    public static NpcId? CompanionOf(GameState state) =>
        Friends.Append(NpcId.Rocco).Cast<NpcId?>().FirstOrDefault(id => state.WorldFlags.Contains(CompanionFlag(id!.Value)));

    /// <summary>Where a friend stands at their post, next to anybody else who was sent there.</summary>
    public static ScenePoint SpotOf(GameState state, NpcId friend)
    {
        var post = PostOf(state, friend);
        return PostSpots[(int)post][Friends.TakeWhile(f => f != friend).Count(f => PostOf(state, f) == post)];
    }

    public static Direction FacingAt(FairPost post) => post switch
    {
        FairPost.Lights => Direction.S,
        FairPost.Mirrors => Direction.W,
        FairPost.Cannon => Direction.N,
        _ => throw new ArgumentOutOfRangeException(nameof(post), post, null)
    };

    public static string KeyOf(NpcId friend) => friend switch
    {
        NpcId.Danny => SceneCast.Danny,
        NpcId.Nadia => SceneCast.Nadia,
        NpcId.Tessa => SceneCast.Tessa,
        NpcId.Rocco => SceneCast.Rocco,
        _ => throw new ArgumentOutOfRangeException(nameof(friend), friend, null)
    };

    /// <summary>Everyone at a post right now. Whoever has just caught a player is standing over them instead.</summary>
    public static IEnumerable<FairPerson> People(GameState state, FairRoundsState fair)
    {
        FairPerson At(NpcId id, ScenePoint spot, Direction facing) => fair.RescueTimer > 0f && fair.Companion == id
            ? new(KeyOf(id), fair.RescueX, fair.RescueY, Direction.S)
            : new(KeyOf(id), spot.X, spot.Y, facing);

        foreach (var helper in fair.Helpers) yield return At(helper.Id, SpotOf(state, helper.Id), FacingAt(helper.Post));
        yield return At(NpcId.Rocco, RoccoSpot, Direction.N);
        if (fair.MercerAtTheGate) yield return new(SceneCast.Mercer, MercerSpot.X, MercerSpot.Y, Direction.N);
    }

    public static void Begin(GameState state, CombatState combat, CombatState? before)
    {
        var lost = before is { EncounterId: CombatEncounterId.SchoolFairFinale, Active: false, LastOutcomeVictory: false } ? before.Fair : null;
        combat.Fair = new FairRoundsState
        {
            Helpers = Friends.Select(f => new FairHelper { Id = f, Post = PostOf(state, f), Strength = StrengthOf(state, f) }).ToList(),
            Companion = CompanionOf(state),
            MercerAtTheGate = state.WorldFlags.Contains(SceneLibrary.MercerTruthFlag),
            Round = lost?.Round ?? 0,
            Losses = lost == null ? 0 : lost.Losses + 1
        };
        var viper = combat.Enemies[0];
        viper.Hp = viper.MaxHp * (combat.Fair.Round == 0 ? 1f : LeftAfter[combat.Fair.Round - 1]);
        StartRound(state, combat, combat.Fair, viper);
        if (lost != null) combat.Remarks[0].Text = $"Back again? I do admire that. Round {combat.Fair.Round + 1}, wasn't it?";
    }

    public static int StrengthOf(GameState state, NpcId friend) =>
        1
        + (StoryPlan.Training.Any(t => t.Friend == friend && StoryPlan.Played(state, t.Scene)) ? 1 : 0)
        + (state.Npcs.FirstOrDefault(n => n.Id == friend)?.FriendshipHearts >= 3 ? 1 : 0)
        + (Suits(friend, PostOf(state, friend)) ? 1 : 0);

    private static int StrengthAt(FairRoundsState fair, FairPost post) => fair.Helpers.Where(h => h.Post == post).Sum(h => h.Strength);

    public static (string Title, string Text) Prompt(FairRoundsState fair)
    {
        var helped = StrengthAt(fair, fair.Post) > 0;
        return ($"ROUND {fair.Round + 1} OF {Count}: {fair.Post switch { FairPost.Lights => "CHALK", FairPost.Mirrors => "MIRRORS", _ => "CONFETTI" }}",
            fair.BreakTimer > 0f ? "Get your breath back!" : fair.Post switch
            {
                FairPost.Lights when helped => "Hit him when the light finds him. The tank washes chalk off too: [E]",
                FairPost.Lights => "Nobody's on the lights! Get him near the dunk tank: [E]",
                FairPost.Mirrors => "Reflections have no shadow, and they can't hit you. Find him!",
                FairPost.Cannon => "Get him in front of the cannon, then fire it: [E]",
                _ => throw new ArgumentOutOfRangeException(nameof(fair), fair.Post, null)
            });
    }

    public static bool HoldsBack(CombatState combat) => combat.Fair is { BreakTimer: > 0f };

    /// <summary>One round cannot run into the next, however hard the last hit was.</summary>
    public static float MinimumHealth(CombatState combat, CombatEnemy enemy) =>
        combat.Fair is { } fair && enemy.IsBoss ? enemy.MaxHp * LeftAfter[fair.Round] : 0f;

    /// <summary>Where the round marks go along his health bar.</summary>
    public static IEnumerable<float> BarMarks => LeftAfter[..^1];

    public static float DamageScale(CombatState combat) =>
        combat.Fair is { } fair ? Math.Max(LeastDamage, 1f - fair.Losses * DamageLostPerDefeat) : 1f;

    /// <summary>Whether he is wrapped in chalk right now, which is when most of a hit is wasted.</summary>
    public static bool IsGuarded(FairRoundsState fair, CombatEnemy viper) => fair.Post != FairPost.Mirrors && viper.VulnerableTimer <= 0f;

    /// <summary>How much of a hit gets through, and whether it was the opening this round is about.</summary>
    public static (float Scale, bool Open) Weigh(CombatState combat, CombatEnemy enemy)
    {
        if (combat.Fair is not { } fair || !enemy.IsBoss) return (1f, false);
        if (!IsGuarded(fair, enemy)) return (1f, enemy.VulnerableTimer > 0f);
        var guarded = Math.Min(1f, GuardedScale + fair.Losses * GuardLostPerDefeat);
        return (enemy.StunTimer > 0f ? Math.Max(WrongTrickScale, guarded) : guarded, false);
    }

    /// <summary>Called when a blow lands on the real Viper, who then has to use the mirrors again.</summary>
    public static void NoteFound(GameState state, CombatState combat, CombatEnemy viper)
    {
        if (combat.Fair is not { Post: FairPost.Mirrors, Found: false } fair) return;
        fair.Found = true;
        fair.ShuffleTimer = Math.Min(fair.ShuffleTimer, FoundSeconds);
        RpgSimulation.AddCallout(state, combat.Zone, viper.WorldX, viper.WorldY - 1.1f, "FOUND HIM!", "#7FD87E");
    }

    /// <summary>The friend from the night before turns up at the worst moment, once a fight. Returns whether they did.</summary>
    public static bool CatchFall(GameState state, CombatState combat, PlayerState player, List<SimSoundEvent> events)
    {
        if (combat.Fair is not { RescueUsed: false, Companion: { } friend } fair) return false;
        var zone = WillowCreekWorld.GetZone(combat.Zone);
        var side = player.WorldX > zone.Width / 2f ? -0.9f : 0.9f;
        (fair.RescueUsed, fair.RescueTimer) = (true, RescueSeconds);
        (fair.RescueX, fair.RescueY) = ZoneCollision.NearestFree(zone, player.WorldX + side, player.WorldY - 0.1f, ZoneCollision.GetColliders(zone, state));
        player.Hp = MathF.Round(player.MaxHp * 0.5f);
        player.Stamina = player.MaxStamina;
        combat.GetOrCreatePlayerCombat(player.PlayerId).InvulnTimer = 1.6f;
        foreach (var enemy in combat.Enemies.Where(e => e.IsAlive))
        {
            var (dx, dy) = (enemy.WorldX - player.WorldX, enemy.WorldY - player.WorldY);
            var away = CombatSystem.Hypot(dx, dy);
            if (away > 4f) continue;
            (enemy.StunTimer, enemy.AiState) = (Math.Max(enemy.StunTimer, 1.6f), EnemyAiState.Stunned);
            enemy.KnockbackVx += dx / Math.Max(0.1f, away) * 7f;
            enemy.KnockbackVy += dy / Math.Max(0.1f, away) * 7f;
        }
        CombatSystem.AddTrauma(combat, 0.4f);
        CombatSystem.SpawnParticles(combat, player.WorldX, player.WorldY - 0.2f, 14, "#7FD87E");
        RpgSimulation.AddCallout(state, combat.Zone, player.WorldX, player.WorldY - 1.1f, "CAUGHT!", "#7FD87E");
        var (who, words) = friend switch
        {
            NpcId.Danny => (SceneCast.Danny, "I'm not letting you go home yet! I've still got film left!"),
            NpcId.Nadia => (SceneCast.Nadia, "Falling over is NOT on the schedule! Up! Here's an orange!"),
            NpcId.Tessa => (SceneCast.Tessa, "First one's free! Get up before I change my mind!"),
            NpcId.Rocco => (SceneCast.Rocco, "That's my BROTHER! Legally!"),
            _ => throw new ArgumentOutOfRangeException(nameof(state), friend, null)
        };
        CombatRemarks.Say(combat, who, words, QuipSeconds);
        events.Add(SimSoundEvent.SkillUp);
        return true;
    }

    /// <summary>How long the cannon takes to load, and whether anybody but the player is there to fire it.</summary>
    public static float LoadSeconds(FairRoundsState? fair) => fair == null ? 9f : Math.Max(4.5f, 9f - StrengthAt(fair, FairPost.Cannon));

    public static void Step(GameState state, CombatState combat, IReadOnlyList<PlayerState> players, float dt, List<SimSoundEvent> events)
    {
        if (combat.EncounterId != CombatEncounterId.SchoolFairFinale) return;
        // A fight saved before there were rounds carries on in the first one.
        if (combat.Fair == null) Begin(state, combat, null);
        var fair = combat.Fair!;
        PopReflections(state, combat, events);
        if (combat.PrimaryBoss is not { IsAlive: true } viper) return;

        MakeRoomForHelpers(state, combat, fair, players, dt);
        fair.RescueTimer = Math.Max(0f, fair.RescueTimer - dt);
        fair.MarkTimer = Math.Max(0f, fair.MarkTimer - dt);

        if (fair.BreakTimer > 0f)
        {
            fair.BreakTimer = Math.Max(0f, fair.BreakTimer - dt);
            if (fair.BreakTimer > 0f) return;
            fair.Round++;
            fair.Losses = 0;
            StartRound(state, combat, fair, viper);
            events.Add(SimSoundEvent.SuspicionUp);
            return;
        }

        if (fair.Round < Count - 1 && viper.Hp <= MinimumHealth(combat, viper) + 0.5f)
        {
            StartBreak(state, combat, fair, viper, players, events);
            return;
        }

        StepHelp(state, combat, fair, viper, dt, events);
        if (fair.Post == FairPost.Mirrors) StepMirrors(state, combat, fair, viper, players, dt, events);
        if (fair.RunnerTimer > 0f)
        {
            fair.RunnerTimer -= dt;
            if (fair.RunnerTimer <= 0f) SendRunner(state, combat, events);
        }
    }

    /// <summary>The friends at this round's post do their part, over and over.</summary>
    private static void StepHelp(GameState state, CombatState combat, FairRoundsState fair, CombatEnemy viper, float dt, List<SimSoundEvent> events)
    {
        var strength = StrengthAt(fair, fair.Post);
        if (strength == 0) return;
        fair.HelpTimer -= dt;
        if (fair.HelpTimer > 0f || viper.AiState == EnemyAiState.Dash) return;

        if (fair.Post == FairPost.Cannon)
        {
            // They give the player a moment with it first. It is the best button in the school.
            if (combat.FairMaze is not { } maze) return;
            if (maze.ConfettiTimer > 0f) fair.HelpTimer = FirstShotSeconds;
            else if (SchoolFairMaze.CannonReaches(maze, viper)) SchoolFairMaze.FireConfettiCannon(state, combat, events, manual: false);
            return;
        }

        fair.HelpTimer = Math.Max(4.2f, 9.5f - strength);
        var open = Math.Min(4.4f, 2.4f + strength * 0.35f);
        viper.VulnerableTimer = Math.Max(viper.VulnerableTimer, open);
        (viper.StunTimer, viper.AiState) = (Math.Max(viper.StunTimer, 0.8f), EnemyAiState.Stunned);
        if (fair.Post == FairPost.Mirrors) fair.MarkTimer = open;
        CombatSystem.SpawnParticles(combat, viper.WorldX, viper.WorldY - 0.3f, 10, "#FFF6E4");
        RpgSimulation.AddCallout(state, combat.Zone, viper.WorldX, viper.WorldY - 1f, fair.Post == FairPost.Lights ? "LIT UP!" : "THE REAL ONE!", "#F5C95B");
        events.Add(SimSoundEvent.GadgetThrow);
    }

    private static void StepMirrors(GameState state, CombatState combat, FairRoundsState fair, CombatEnemy viper, IReadOnlyList<PlayerState> players, float dt, List<SimSoundEvent> events)
    {
        fair.ShuffleTimer -= dt;
        if (fair.ShuffleTimer > 0f || viper.StunTimer > 0f || viper.AiState is EnemyAiState.Windup or EnemyAiState.Dash) return;
        Shuffle(state, combat, fair, viper, players);
        events.Add(SimSoundEvent.GadgetThrow);
    }

    /// <summary>He steps into one mirror and out of another, and so do two of him that aren't there.</summary>
    private static void Shuffle(GameState state, CombatState combat, FairRoundsState fair, CombatEnemy viper, IReadOnlyList<PlayerState> players)
    {
        (fair.ShuffleTimer, fair.Found, fair.MarkTimer) = (ShuffleSeconds, false, 0f);
        fair.Shuffles++;
        combat.Enemies.RemoveAll(e => e.IsDecoy);
        var colliders = ZoneCollision.GetColliders(WillowCreekWorld.GetZone(combat.Zone), state);
        var zone = WillowCreekWorld.GetZone(combat.Zone);
        var near = players.Count > 0 ? players[0] : state.LocalPlayer;
        var spots = MirrorSpots.Where(s => players.All(p => SceneStage.Distance(p, s.X, s.Y) >= ClearOfPlayers))
            .OrderBy(s => SceneStage.Distance(near, s.X, s.Y)).Take(4).ToList();
        // Which mirror is his changes every time, without a dice roll that a guest or a replay would see differently.
        var turn = (fair.Shuffles * 5 + (int)(combat.ElapsedSeconds * 7f)) % spots.Count;
        for (var i = 0; i < Count; i++)
        {
            var spot = spots[(turn + i) % spots.Count];
            var (x, y) = ZoneCollision.NearestFree(zone, spot.X, spot.Y, colliders);
            var one = i == 0 ? viper : CombatSystem.CreateEnemy($"viper_mirror_{i}", viper.Name, viper.Archetype, viper.SpriteRow, false, x, y);
            if (i > 0) (one.IsDecoy, one.Hp, one.MaxHp, one.MoveSpeed) = (true, DecoyHealth, DecoyHealth, viper.MoveSpeed);
            (one.WorldX, one.WorldY, one.KnockbackVx, one.KnockbackVy, one.AttackCooldown) = (x, y, 0f, 0f, 1.3f);
            (one.AiState, one.WalkPhase) = (EnemyAiState.Chase, 0f);
            one.Facing = ActorMotion.FacingFor(near.WorldX - x, near.WorldY - y);
            if (i > 0) combat.Enemies.Add(one);
            CombatSystem.SpawnParticles(combat, x, y - 0.3f, 14, "#C83E3B");
        }
    }

    private static void PopReflections(GameState state, CombatState combat, List<SimSoundEvent> events)
    {
        foreach (var popped in combat.Enemies.Where(e => e is { IsDecoy: true, IsAlive: false }))
        {
            CombatSystem.SpawnParticles(combat, popped.WorldX, popped.WorldY - 0.3f, 16, "#C83E3B");
            RpgSimulation.AddCallout(state, combat.Zone, popped.WorldX, popped.WorldY - 0.9f, "POOF!", "#FFF6E4");
            events.Add(SimSoundEvent.EnemyHit);
        }
        combat.Enemies.RemoveAll(e => e is { IsDecoy: true, IsAlive: false });
    }

    /// <summary>The people at the posts are solid enough to walk around, but never enough to trap anyone.</summary>
    private static void MakeRoomForHelpers(GameState state, CombatState combat, FairRoundsState fair, IReadOnlyList<PlayerState> players, float dt)
    {
        var zone = WillowCreekWorld.GetZone(combat.Zone);
        var colliders = ZoneCollision.GetColliders(zone, state);
        foreach (var person in People(state, fair))
        {
            foreach (var player in players)
            {
                if (combat.GetOrCreatePlayerCombat(player.PlayerId) is { DodgeTimer: > 0f } or { Downed: true }) continue;
                (player.WorldX, player.WorldY) = ActorBodies.NudgePast(zone, colliders, player.WorldX, player.WorldY, 0f, 0f, 0f, person.X, person.Y, dt);
            }
            foreach (var enemy in combat.Enemies)
            {
                if (!enemy.IsAlive || enemy.AiState == EnemyAiState.Dash) continue;
                (enemy.WorldX, enemy.WorldY) = ActorBodies.NudgePast(zone, colliders, enemy.WorldX, enemy.WorldY, 0f, 0f, 0f, person.X, person.Y, dt);
            }
        }
    }

    private static void SendRunner(GameState state, CombatState combat, List<SimSoundEvent> events)
    {
        combat.Enemies.Add(CombatSystem.CreateCrew("fair_goon_late", SceneCast.Runner, EnemyArchetype.RedChalkGoon, isBoss: false, 13.0f, 14.4f));
        RpgSimulation.AddCallout(state, combat.Zone, RoccoSpot.X, RoccoSpot.Y - 1.2f, "SLIPPED PAST!", "#F28C52");
        CombatRemarks.Say(combat, SceneCast.Rocco, "One got past me! He was SMALL! I nearly had his hat!", QuipSeconds);
        events.Add(SimSoundEvent.SuspicionUp);
    }

    private static void StartRound(GameState state, CombatState combat, FairRoundsState fair, CombatEnemy viper)
    {
        (viper.BossPhase, viper.MoveSpeed, viper.AttackCooldown) = (fair.Round + 1, 3.4f + fair.Round * 0.25f, 1.4f);
        (fair.HelpTimer, fair.MarkTimer, fair.RunnerTimer) = (FirstHelpSeconds, 0f, -1f);
        combat.Enemies.RemoveAll(e => !e.IsBoss);
        switch (fair.Post)
        {
            case FairPost.Lights:
                combat.Enemies.Add(CombatSystem.CreateCrew("fair_goon_w", SceneCast.LookOut, EnemyArchetype.RedChalkGoon, isBoss: false, 8.6f, 9.2f));
                combat.Enemies.Add(CombatSystem.CreateCrew("fair_goon_e", SceneCast.Runner, EnemyArchetype.RedChalkGoon, isBoss: false, 17.4f, 9.2f));
                CombatRemarks.Say(combat, SceneCast.Viper, "Shall we? I do have a thing at four.", QuipSeconds);
                ShoutHelp(combat, fair);
                break;
            case FairPost.Mirrors:
                Shuffle(state, combat, fair, viper, state.Players.Where(p => p.Zone == combat.Zone).ToList());
                CombatRemarks.Say(combat, SceneCast.Viper, "Which one of me is real, Detective?", QuipSeconds);
                CombatRemarks.Then(combat, SceneCast.Nadia, "The one ruining MY FAIR!", QuipSeconds);
                break;
            case FairPost.Cannon:
                if (combat.FairMaze is { } maze) maze.ConfettiTimer = 0f;
                // The friends give the player the first shot. Nobody gets past Ms. Mercer.
                fair.HelpTimer = 5f;
                fair.RunnerTimer = fair.MercerAtTheGate ? -1f : RunnerSeconds;
                CombatRemarks.Say(combat, SceneCast.Viper, "Fine! No more tricks. Just rather a lot of chalk.", QuipSeconds);
                ShoutHelp(combat, fair);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(fair), fair.Post, null);
        }
    }

    /// <summary>What the first friend at this round's post shouts, or Lou when there is nobody.</summary>
    private static (string Who, string Words) HelpQuip(FairRoundsState fair) => (fair.Post, fair.Helpers.FirstOrDefault(h => h.Post == fair.Post)?.Id) switch
    {
        (FairPost.Lights, NpcId.Danny) => (SceneCast.Danny, "I'll find him! Then you hit him! Then I'll take a picture!"),
        (FairPost.Lights, NpcId.Nadia) => (SceneCast.Nadia, "Left lamp! Right lamp! I've got a CHART!"),
        (FairPost.Lights, NpcId.Tessa) => (SceneCast.Tessa, "I'm paying for this electricity! Hit him when he's lit!"),
        (FairPost.Lights, _) => (SceneCast.Lou, "Chalk washes off, kid! Bring him over to the tank!"),
        (FairPost.Cannon, NpcId.Danny) => (SceneCast.Danny, "It's loaded! I think it's loaded! Which end is the front?"),
        (FairPost.Cannon, NpcId.Nadia) => (SceneCast.Nadia, "Confetti is at TWO o'clock! It's two o'clock! It's TWO O'CLOCK!"),
        (FairPost.Cannon, NpcId.Tessa) => (SceneCast.Tessa, "Forty dollars of confetti in there! Make it COUNT!"),
        (FairPost.Cannon, _) => (SceneCast.Lou, "There's nobody on the cannon! I SAID I should do the cannon!"),
        _ => throw new ArgumentOutOfRangeException(nameof(fair), fair.Post, null)
    };

    private static void StartBreak(GameState state, CombatState combat, FairRoundsState fair, CombatEnemy viper, IReadOnlyList<PlayerState> players, List<SimSoundEvent> events)
    {
        fair.BreakTimer = BreakSeconds;
        combat.AreaEffects.Clear();
        combat.Enemies.RemoveAll(e => !e.IsBoss);
        (viper.AiState, viper.StunTimer, viper.VulnerableTimer, viper.SlowTimer, viper.WalkPhase) = (EnemyAiState.Chase, 0f, 0f, 0f, 0f);
        foreach (var player in players)
        {
            var fighter = combat.GetOrCreatePlayerCombat(player.PlayerId);
            (fighter.Downed, fighter.ReviveProgress) = (false, 0f);
            player.Hp = Math.Min(player.MaxHp, player.Hp + player.MaxHp * BreakHeal);
            player.Stamina = player.MaxStamina;
        }
        var (who, words) = fair.Post == FairPost.Lights
            ? (SceneCast.Lou, "He's out of dust! And I'm out of dry socks!")
            : (SceneCast.Nadia, "Those mirrors were RENTED!");
        CombatRemarks.Say(combat, who, words, BreakSeconds);
        foreach (var helper in fair.Helpers)
        {
            var spot = SpotOf(state, helper.Id);
            RpgSimulation.AddCallout(state, combat.Zone, spot.X, spot.Y - 1f, helper.Id switch
            {
                NpcId.Danny => "SNAP!",
                NpcId.Nadia => "tick!",
                NpcId.Tessa => "ka-ching",
                _ => throw new ArgumentOutOfRangeException(nameof(fair), helper.Id, null)
            }, "#7FD87E");
        }
        events.Add(SimSoundEvent.MilestoneComplete);
    }

    private static void ShoutHelp(CombatState combat, FairRoundsState fair)
    {
        var (who, words) = HelpQuip(fair);
        CombatRemarks.Then(combat, who, words, QuipSeconds);
    }
}
