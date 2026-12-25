using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class CombatAndFinaleTests
{
    [Fact]
    public void Level1PlayerVsEarlyRoccoLosesReliablyAndWakesWithoutGameOver()
    {
        var state = SetupUpToMilestone(MilestoneId.CoverForSidekick);
        Assert.Equal(1, SkillSystem.GetLevel(state, SkillId.Combat));
        var events = new List<SimSoundEvent>();

        CombatSystem.StartEncounter(state, CombatEncounterId.EarlyBullyAmbush, 0, events);
        Assert.True(state.Combat != null && state.Combat.Active);

        // Lv 1 rookie marches straight in and trades light attacks without dodging/parrying
        var p = state.GetPlayer(0);
        for (var i = 0; i < 400 && state.Combat!.Active; i++)
        {
            var rocco = state.Combat.Enemies[0];
            var dx = rocco.WorldX - p.WorldX;
            var dy = rocco.WorldY - p.WorldY;
            var input = new RpgInputState(
                Up: dy < -0.4f,
                Down: dy > 0.4f,
                Left: dx < -1.1f,
                Right: dx > 1.1f,
                LightAttackPressed: i % 5 == 0);
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = input }, 0.05f, events, minutesPerSecond: 0f);
        }

        Assert.False(state.Combat!.Active, "Early bully fight should conclude within simulation budget");
        Assert.False(state.Combat.LastOutcomeVictory, "Lv 1 rookie should reliably lose early Courtyard Ambush");
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.EarlyBullyBeatdown));
        Assert.True(CaseBoard.HasClue(state.CaseBoard, "rocco_turf"));
        Assert.True(p.Hp > 0f, "Non-fatal comedic wake-up should restore HP without Game Over");
        Assert.Equal(SceneId.NineSeconds, state.Scene?.Id);
    }

    [Fact]
    public void Level3PlayerWithDodgeBlockAndChalkCloudBeatsRoccoOnRooftop()
    {
        var state = SetupUpToMilestone(MilestoneId.TrainAndLevelUp);
        // Train to Combat Lv 4 + Investigation Lv 3 + Danny Sidekick
        SkillSystem.AwardXp(state, SkillId.Combat, 240);
        SkillSystem.AwardXp(state, SkillId.Investigation, 120);
        Assert.True(SkillSystem.GetLevel(state, SkillId.Combat) >= 3);
        state.Sidekick.Recruited = true;
        state.Sidekick.Following = true;

        var events = new List<SimSoundEvent>();
        CombatSystem.StartEncounter(state, CombatEncounterId.RooftopShowdown, 0, events);
        var p = state.GetPlayer(0);
        p.HotbarIndex = 0; // Chalk Cloud Stun

        for (var i = 0; i < 600 && state.Combat!.Active; i++)
        {
            var rocco = state.Combat.Enemies[0];
            var dx = rocco.WorldX - p.WorldX;
            var dy = rocco.WorldY - p.WorldY;
            var dist = CombatSystem.Hypot(dx, dy);

            var dodge = rocco.AiState == EnemyAiState.Windup && rocco.WindupProgress > 0.65f && dist < 2.8f;
            var block = rocco.AiState == EnemyAiState.Windup && !dodge && dist < 2.8f;
            var useChalk = rocco.StunTimer <= 0f && dist < 2.6f && i % 25 == 2;
            var heavy = rocco.StunTimer > 0.2f && dist < 1.9f && p.Stamina >= CombatSystem.HeavyStaminaCost && i % 9 == 0;
            var light = !dodge && !block && dist < 1.75f && i % 4 == 0;

            var input = new RpgInputState(
                Up: dodge ? dy >= 0f : dy < -0.35f,
                Down: dodge ? dy < 0f : dy > 0.35f,
                Left: dodge ? dx >= 0f : dx < -1.1f,
                Right: dodge ? dx < 0f : dx > 1.1f,
                DodgePressed: dodge,
                BlockHeld: block,
                GadgetPressed: useChalk,
                HeavyAttackPressed: heavy,
                LightAttackPressed: light);

            RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = input }, 0.05f, events, minutesPerSecond: 0f);
        }

        Assert.False(state.Combat!.Active, "Rooftop Showdown should finish cleanly");
        Assert.True(state.Combat.LastOutcomeVictory, "Trained Lv 3+ player using dodge/block/chalk-cloud should beat Rocco");
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.RooftopShowdown));
        Assert.Contains("shed_gate_unlocked", state.WorldFlags);
        Assert.Contains("rocco_ally", state.WorldFlags);
        Assert.True(CaseBoard.HasClue(state.CaseBoard, "viper_shed"));
    }

    [Fact]
    public void DodgeRollGrantsInvulnerabilityFramesAgainstEnemyHits()
    {
        var state = SetupUpToMilestone(MilestoneId.TrainAndLevelUp);
        var events = new List<SimSoundEvent>();
        var combat = CombatSystem.StartEncounter(state, CombatEncounterId.RooftopShowdown, 0, events);
        var p = state.GetPlayer(0);
        var enemy = combat.Enemies[0];
        enemy.WorldX = p.WorldX + 1.0f;
        enemy.WorldY = p.WorldY;
        enemy.AiState = EnemyAiState.Windup;
        enemy.PendingMove = EnemyMoveKind.BasicSwing;
        enemy.WindupDuration = 0.2f;
        enemy.StateTimer = 0.06f;
        enemy.TargetX = p.WorldX;
        enemy.TargetY = p.WorldY;

        var hpBefore = p.Hp;
        var startX = p.WorldX;
        var pc = combat.GetOrCreatePlayerCombat(0);
        pc.InvulnTimer = 0f;

        // Trigger dodge roll right before enemy strike resolves
        CombatSystem.Step(state, new Dictionary<int, RpgInputState> { [0] = new(Left: true, DodgePressed: true) }, 0.05f, events);
        Assert.True(pc.InvulnTimer > 0f);
        Assert.Contains(SimSoundEvent.DodgeRoll, events);

        CombatSystem.Step(state, new Dictionary<int, RpgInputState>(), 0.05f, events);
        Assert.Equal(hpBefore, p.Hp);
        Assert.True(p.WorldX < startX, "Dodge roll should move player in roll direction");
    }

    [Fact]
    public void TextbookBlockReducesDamageAndTimedParryStaggersAttacker()
    {
        var state = SetupUpToMilestone(MilestoneId.TrainAndLevelUp);
        var events = new List<SimSoundEvent>();
        var combat = CombatSystem.StartEncounter(state, CombatEncounterId.RooftopShowdown, 0, events);
        var p = state.GetPlayer(0);
        var pc = combat.GetOrCreatePlayerCombat(0);
        pc.InvulnTimer = 0f;
        var enemy = combat.Enemies[0];
        enemy.WorldX = p.WorldX + 1.0f;
        enemy.WorldY = p.WorldY;

        // 1. Timed Parry: raise block right before hit lands (BlockHeldTime <= 0.26s)
        enemy.AiState = EnemyAiState.Windup;
        enemy.PendingMove = EnemyMoveKind.BasicSwing;
        enemy.WindupDuration = 0.2f;
        enemy.StateTimer = 0.06f;
        enemy.TargetX = p.WorldX;
        enemy.TargetY = p.WorldY;
        var hpBeforeParry = p.Hp;

        CombatSystem.Step(state, new Dictionary<int, RpgInputState> { [0] = new(BlockHeld: true) }, 0.04f, events);
        CombatSystem.Step(state, new Dictionary<int, RpgInputState> { [0] = new(BlockHeld: true) }, 0.04f, events);

        Assert.Equal(hpBeforeParry, p.Hp);
        Assert.True(combat.ParriesLanded >= 1, "Timed block should register a parry");
        Assert.True(enemy.StunTimer >= 1.5f, "Parried enemy should be staggered");
        Assert.Contains(SimSoundEvent.BlockParry, events);

        // 2. Sustained Block (held > 0.26s): cuts damage to 25%
        combat.HitStopTimer = 0f;
        pc.InvulnTimer = 0f;
        pc.IsBlocking = true;
        pc.BlockHeldTime = 0.5f;
        enemy.StunTimer = 0f;
        enemy.AiState = EnemyAiState.Windup;
        enemy.PendingMove = EnemyMoveKind.BasicSwing;
        enemy.StateTimer = 0.03f;
        var hpBeforeBlock = p.Hp;

        CombatSystem.Step(state, new Dictionary<int, RpgInputState> { [0] = new(BlockHeld: true) }, 0.05f, events);
        var blockedLoss = hpBeforeBlock - p.Hp;
        Assert.True(blockedLoss > 0f && blockedLoss <= enemy.BaseDamage * 0.35f,
            $"Sustained textbook block should sharply reduce incoming damage (lost {blockedLoss} vs base {enemy.BaseDamage})");
    }

    [Fact]
    public void ChalkCloudAndBlackMarketGadgetsWorkDeterministically()
    {
        var state = SetupUpToMilestone(MilestoneId.RooftopShowdown);
        var events = new List<SimSoundEvent>();
        var combat = CombatSystem.StartEncounter(state, CombatEncounterId.GangHangoutRaid, 0, events);
        var p = state.GetPlayer(0);
        p.Facing = Direction.E;
        var goon = combat.Enemies[0];
        goon.WorldX = p.WorldX + 1.8f;
        goon.WorldY = p.WorldY;

        // 1. Chalk Cloud Stun
        Assert.True(CombatSystem.UseGadget(state, combat, p, GadgetKind.ChalkCloud, events));
        Assert.True(goon.StunTimer >= 2.0f, "Chalk Cloud should stun nearby enemy");
        Assert.Contains(combat.AreaEffects, a => a.Kind == AreaEffectKind.ChalkCloud);

        // 2. Walkie Decoy pulls enemy aggro
        goon.StunTimer = 0f;
        goon.AiState = EnemyAiState.Chase;
        goon.WorldX = p.WorldX + 4.5f;
        p.Facing = Direction.W;
        Assert.True(CombatSystem.UseGadget(state, combat, p, GadgetKind.WalkieDecoy, events));
        var decoy = combat.AreaEffects.First(a => a.Kind == AreaEffectKind.WalkieDecoy);
        // Move player north away from decoy; goon should walk west toward decoy
        p.WorldY -= 3.0f;
        var distBefore = CombatSystem.Hypot(goon.WorldX - decoy.WorldX, goon.WorldY - decoy.WorldY);
        for (var i = 0; i < 6; i++) CombatSystem.Step(state, new Dictionary<int, RpgInputState>(), 0.05f, events);
        var distAfter = CombatSystem.Hypot(goon.WorldX - decoy.WorldX, goon.WorldY - decoy.WorldY);
        Assert.True(distAfter < distBefore, "Walkie Decoy should pull enemy aggro toward decoy position");

        // 3. Stink Pellet slows & deals poison tick damage
        p.Facing = Direction.E;
        goon.WorldX = p.WorldX + 1.6f;
        goon.WorldY = p.WorldY;
        var hpBeforeStink = goon.Hp;
        Assert.True(CombatSystem.UseGadget(state, combat, p, GadgetKind.StinkPellet, events));
        for (var i = 0; i < 16; i++) CombatSystem.Step(state, new Dictionary<int, RpgInputState>(), 0.05f, events);
        Assert.True(goon.Hp < hpBeforeStink, "Stink Pellet should tick damage");
        Assert.True(goon.SlowTimer > 0f, "Stink Pellet should slow enemy");

        // 4. Fake Hall Pass Flash freezes Syndicate goons
        goon.StunTimer = 0f;
        Assert.True(CombatSystem.UseGadget(state, combat, p, GadgetKind.HallPassFlash, events));
        Assert.True(goon.StunTimer >= 2.5f, "Hall Pass Flash should freeze Syndicate goon");

        // 5. Ginger Fizz restores HP & Stamina
        p.Hp = 40f;
        p.Stamina = 20f;
        Assert.True(CombatSystem.UseGadget(state, combat, p, GadgetKind.GingerFizz, events));
        Assert.Equal(80f, p.Hp);
        Assert.Equal(65f, p.Stamina);
    }

    [Fact]
    public void ThreeHitSlapstickComboHeavySmashAndGameFeelTimersWorkCleanly()
    {
        var state = SetupUpToMilestone(MilestoneId.RooftopShowdown);
        SkillSystem.AwardXp(state, SkillId.Combat, 120);
        var events = new List<SimSoundEvent>();
        var combat = CombatSystem.StartEncounter(state, CombatEncounterId.GangHangoutRaid, 0, events);
        var p = state.GetPlayer(0);
        p.Facing = Direction.E;
        var lt = combat.Enemies.First(e => e.Archetype == EnemyArchetype.RedChalkLieutenant);
        lt.WorldX = p.WorldX + 1.2f;
        lt.WorldY = p.WorldY;

        var d1 = CombatSystem.ComputeLightDamage(state, 1);
        var d2 = CombatSystem.ComputeLightDamage(state, 2);
        var d3 = CombatSystem.ComputeLightDamage(state, 3);
        Assert.True(d3 > d2 && d2 > d1, "3-hit combo should escalate damage per hit");

        // Land Heavy Lunch-Tray Smash -> triggers hit-stop, trauma, and knockback
        var ltXBefore = lt.WorldX;
        var hpBefore = lt.Hp;
        CombatSystem.Step(state, new Dictionary<int, RpgInputState> { [0] = new(HeavyAttackPressed: true) }, 0.05f, events);
        Assert.True(lt.Hp < hpBefore);
        Assert.True(combat.HitStopTimer > 0f, "Heavy impact should trigger hit-stop");
        Assert.True(combat.Trauma > 0.3f, "Heavy impact should add camera shake trauma");

        // Advance real-time steps: hit-stop restores to 0, trauma decays to 0, knockback pushes enemy east
        for (var i = 0; i < 20; i++) CombatSystem.Step(state, new Dictionary<int, RpgInputState>(), 0.05f, events);
        Assert.Equal(0f, combat.HitStopTimer);
        Assert.Equal(0f, combat.Trauma);
        Assert.True(lt.WorldX > ltXBefore, "Heavy slam knockback should push enemy back");
    }

    [Fact]
    public void GangHangoutRaidDefeatsGoonsAndLieutenantToUnlockFairLedger()
    {
        var state = SetupUpToMilestone(MilestoneId.RooftopShowdown);
        SkillSystem.AwardXp(state, SkillId.Combat, 200);
        var events = new List<SimSoundEvent>();
        var combat = CombatSystem.StartEncounter(state, CombatEncounterId.GangHangoutRaid, 0, events);
        Assert.Equal(3, combat.Enemies.Count);

        var p = state.GetPlayer(0);
        for (var i = 0; i < 450 && combat.Active; i++)
        {
            var target = combat.Enemies.FirstOrDefault(e => e.IsAlive);
            if (target == null) break;
            var dx = target.WorldX - p.WorldX;
            var dy = target.WorldY - p.WorldY;
            var dist = CombatSystem.Hypot(dx, dy);
            p.Hp = Math.Max(p.Hp, p.MaxHp * 0.7f);
            var input = new RpgInputState(
                Up: dy < -0.3f,
                Down: dy > 0.3f,
                Left: dx < -0.9f,
                Right: dx > 0.9f,
                GadgetPressed: i == 5,
                HeavyAttackPressed: dist < 1.9f && p.Stamina >= CombatSystem.HeavyStaminaCost && i % 8 == 0,
                LightAttackPressed: dist < 1.7f && i % 3 == 0);
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = input }, 0.05f, events, minutesPerSecond: 0f);
        }

        Assert.False(combat.Active);
        Assert.True(combat.LastOutcomeVictory);
        Assert.Contains("gang_shed_cleared", state.WorldFlags);
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.GangLeaderLead));
        Assert.True(CaseBoard.HasClue(state.CaseBoard, "fair_maze_map"));
    }

    [Fact]
    public void SchoolFairMazeFinaleTriggersHazardsCameosBossPhasesAndAct1Victory()
    {
        var state = SetupUpToMilestone(MilestoneId.GangLeaderLead);
        SkillSystem.AwardXp(state, SkillId.Combat, 280);
        SkillSystem.AwardXp(state, SkillId.Investigation, 120);
        var events = new List<SimSoundEvent>();

        var combat = CombatSystem.StartEncounter(state, CombatEncounterId.SchoolFairFinale, 0, events);
        Assert.Equal(ZoneId.SchoolFairMaze, state.GetPlayer(0).Zone);
        Assert.True(combat.FairMaze != null);
        Assert.Equal(2, combat.FairMaze!.MarchingBands.Count);
        Assert.True(combat.FairMaze.DannyShortcuts.Count >= 3);

        // Verify Fair Maze zone walls & default spawn are valid
        var fairZone = WillowCreekWorld.GetZone(ZoneId.SchoolFairMaze);
        var colliders = ZoneCollision.GetColliders(fairZone, state);
        Assert.False(ZoneCollision.FeetBlocked(fairZone, fairZone.DefaultSpawnX, fairZone.DefaultSpawnY, colliders));

        // Verify Uncle Lou's Confetti Cannon opens Viper's Vulnerability Window (1.6x damage!)
        var viper = combat.Enemies.First(e => e.Archetype == EnemyArchetype.ViperCraneBoss);
        SchoolFairMaze.FireConfettiCannon(state, combat, events, manual: true);
        Assert.True(viper.VulnerableTimer >= 2.9f);
        Assert.True(viper.StunTimer >= 1.8f);

        // Verify Dunk Tank splashes an enemy near the pad
        var goon = combat.Enemies.First(e => e.Archetype == EnemyArchetype.RedChalkGoon);
        goon.WorldX = combat.FairMaze.DunkTankX;
        goon.WorldY = combat.FairMaze.DunkTankY;
        var goonHpBefore = goon.Hp;
        SchoolFairMaze.TriggerDunkTank(state, combat, events);
        Assert.True(goon.Hp < goonHpBefore);
        Assert.True(goon.SlowTimer > 0f);

        // Fight & defeat all Fair Maze enemies -> Viper transitions through Phases 2 & 3 -> Act 1 Complete!
        var p = state.GetPlayer(0);
        var sawPhase2Or3 = false;
        for (var i = 0; i < 4000 && combat.Active; i++)
        {
            var target = combat.Enemies.FirstOrDefault(e => e.IsAlive);
            if (target == null) break;
            if (viper.BossPhase >= 2) sawPhase2Or3 = true;

            var dx = target.WorldX - p.WorldX;
            var dy = target.WorldY - p.WorldY;
            var dist = CombatSystem.Hypot(dx, dy);
            p.Hp = Math.Max(p.Hp, p.MaxHp * 0.8f); // focus test on boss phases & finale resolution
            var input = new RpgInputState(
                Up: dy < -0.3f,
                Down: dy > 0.3f,
                Left: dx < -0.9f,
                Right: dx > 0.9f,
                HeavyAttackPressed: dist < 1.9f && p.Stamina >= CombatSystem.HeavyStaminaCost && i % 8 == 0,
                LightAttackPressed: dist < 1.7f && i % 3 == 0);
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = input }, 0.05f, events, minutesPerSecond: 0f);
        }

        Assert.True(sawPhase2Or3, "Viper Crane should progress through multi-phase boss transitions");
        Assert.False(combat.Active);
        Assert.True(combat.LastOutcomeVictory);
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.SchoolFairFinale));
        Assert.Contains("act1_complete", state.WorldFlags);
        Assert.True(CaseBoard.HasClue(state.CaseBoard, "badge_recovered"));
        Assert.True(new ScenePlayer(state).PlayScene(SceneId.Goodbyes));
        Assert.True(state.Act1Victory != null && state.Act1Victory.Showing);
        Assert.Contains("Harbourview", state.Act1Victory!.NextActTeaser);

        // Dismiss Act 1 Victory -> returns cleanly to Courtyard free-roam!
        RpgSimulation.DismissAct1Victory(state);
        Assert.False(state.Act1Victory.Showing);
        Assert.Equal(ZoneId.Courtyard, p.Zone);
    }

    [Fact]
    public void TwoPlayerCoopTagTeamBonusReviveAndSplitZoneSyncWorkCleanly()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Host, "Sam", "Jules");
        SkillSystem.AwardXp(state, SkillId.Combat, 120);
        var events = new List<SimSoundEvent>();
        var combat = CombatSystem.StartEncounter(state, CombatEncounterId.RooftopShowdown, 0, events);
        var p1 = state.GetPlayer(0);
        var p2 = state.GetPlayer(1);

        // 1. Put P2 in same zone to verify Tag-Team combo bonus
        p2.Zone = ZoneId.Rooftop;
        p2.WorldX = p1.WorldX;
        p2.WorldY = p1.WorldY + 0.5f;
        p1.Facing = Direction.E;
        p2.Facing = Direction.E;
        var boss = combat.Enemies[0];
        boss.WorldX = p1.WorldX + 1.1f;
        boss.WorldY = p1.WorldY;

        CombatSystem.Step(state, new Dictionary<int, RpgInputState> { [0] = new(LightAttackPressed: true) }, 0.05f, events);
        combat.HitStopTimer = 0f;
        CombatSystem.Step(state, new Dictionary<int, RpgInputState> { [1] = new(LightAttackPressed: true) }, 0.05f, events);
        Assert.True(combat.TagTeamAssists >= 1, "Alternating P1 & P2 hits on the same target should award Tag-Team bonus");

        // 2. Downed partner revive in 2P co-op
        var p2c = combat.GetOrCreatePlayerCombat(1);
        p2.Hp = 0f;
        p2c.Downed = true;
        p1.WorldX = p2.WorldX + 0.6f;
        p1.WorldY = p2.WorldY;
        boss.StunTimer = 5f;
        for (var i = 0; i < 30 && p2c.Downed; i++)
        {
            CombatSystem.Step(state, new Dictionary<int, RpgInputState>(), 0.05f, events);
        }
        Assert.False(p2c.Downed, "Standing co-op partner nearby should revive downed partner");
        Assert.True(p2.Hp > 0f);

        // 3. Split-zone freedom + Protocol snapshot sync
        p2.Zone = ZoneId.ClassroomsHallway;
        p2.WorldX = 14.0f;
        p2.WorldY = 12.5f;
        var p2StartX = p2.WorldX;
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState>
        {
            [0] = new(),
            [1] = new(Right: true)
        }, 0.1f, events, minutesPerSecond: 0f);
        Assert.True(p2.WorldX > p2StartX, "Split-zone P2 should explore freely while P1 fights on Rooftop");

        var msg = new NetMessage { Type = "state_snapshot", Snapshot = RpgSnapshot.Pack(state) };
        var decoded = Protocol.Decode(Protocol.Encode(msg));
        Assert.True(decoded != null && decoded.Snapshot != null && decoded.Snapshot.Combat != null);
        Assert.Equal(CombatEncounterId.RooftopShowdown, decoded!.Snapshot!.Combat!.EncounterId);
    }

    [Fact]
    public void SoloModeRecruitedDannyProvidesPeriodicCameraFlashStunAssist()
    {
        var state = SetupUpToMilestone(MilestoneId.TrainAndLevelUp);
        state.Sidekick.Recruited = true;
        state.Sidekick.Following = true;
        var events = new List<SimSoundEvent>();
        var combat = CombatSystem.StartEncounter(state, CombatEncounterId.RooftopShowdown, 0, events);
        combat.SidekickAssistTimer = 0.05f;
        var boss = combat.Enemies[0];
        boss.StunTimer = 0f;

        CombatSystem.Step(state, new Dictionary<int, RpgInputState>(), 0.08f, events);
        Assert.True(boss.StunTimer >= 1.2f, "Recruited Solo sidekick Danny should stun enemy with camera flash");
    }

    private static GameState SetupUpToMilestone(MilestoneId completedUpTo)
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        CaseBoard.CompleteMilestone(state, MilestoneId.TransferArrival, 0);
        if (completedUpTo == MilestoneId.TransferArrival) return state;

        CaseBoard.AddClue(state, "badge_stolen", "Badge", "Stolen", ZoneId.ClassroomsHallway, 0);
        CaseBoard.CompleteMilestone(state, MilestoneId.HandlerBriefing, 0);
        if (completedUpTo == MilestoneId.HandlerBriefing) return state;

        CaseBoard.AddClue(state, "mercer_probation", "Probation", "Mercer", ZoneId.ClassroomsHallway, 0);
        CaseBoard.CompleteMilestone(state, MilestoneId.CaughtCheating, 0);
        if (completedUpTo == MilestoneId.CaughtCheating) return state;

        CaseBoard.AddClue(state, "locker_whisper", "Locker", "Danny tip", ZoneId.ClassroomsHallway, 0);
        CaseBoard.CompleteMilestone(state, MilestoneId.CoverForSidekick, 0);
        if (completedUpTo == MilestoneId.CoverForSidekick) return state;

        CaseBoard.AddClue(state, "rocco_turf", "Ambush", "Rocco", ZoneId.Courtyard, 0);
        CaseBoard.CompleteMilestone(state, MilestoneId.EarlyBullyBeatdown, 0);
        if (completedUpTo == MilestoneId.EarlyBullyBeatdown) return state;

        SkillSystem.AwardXp(state, SkillId.Combat, 60);
        SkillSystem.AwardXp(state, SkillId.Investigation, 60);
        CaseBoard.CompleteMilestone(state, MilestoneId.TrainAndLevelUp, 0);
        if (completedUpTo == MilestoneId.TrainAndLevelUp) return state;

        CaseBoard.AddClue(state, "viper_shed", "Shed Key", "Rocco", ZoneId.Rooftop, 0);
        state.WorldFlags.Add("shed_gate_unlocked");
        CaseBoard.CompleteMilestone(state, MilestoneId.RooftopShowdown, 0);
        if (completedUpTo == MilestoneId.RooftopShowdown) return state;

        CaseBoard.AddClue(state, "fair_maze_map", "Ledger", "Fair Maze", ZoneId.GangHangout, 0);
        CaseBoard.CompleteMilestone(state, MilestoneId.GangLeaderLead, 0);
        return state;
    }
}
