using System.Text.Json;
using SchoolRush.Core;

namespace SchoolRush.Tests;

/// <summary>Afternoons with friends, the night walk, the haiku and the three rounds on the roof.</summary>
public sealed class GettingGoodTests
{
    private const float Tick = ScenePlayer.TickSeconds;
    private static readonly RpgInputState Idle = new(HotbarSelect: -1);
    private static readonly SceneId[] NewScenes = [.. StoryPlan.Training.Select(t => t.Scene), SceneId.AfterCurfew, SceneId.TheHaiku, SceneId.OnTheRoof, SceneId.WhatRoccoOwes];

    [Fact]
    public void AnyThreeFriendsMakeThePlayerReadyWithoutOvershooting()
    {
        foreach (var leftOut in StoryPlan.Training)
        {
            var state = TrainingMorning();
            foreach (var (scene, friend) in StoryPlan.Training.Where(t => t != leftOut))
            {
                TalkTo(state, friend);
                PlayOut(state, scene);
                Assert.True(StoryPlan.Training.All(t => StoryPlan.TrainingWith(state, t.Friend) == null), "one friend an afternoon");
                if (StoryPlan.SessionsDone(state) < StoryPlan.SessionsNeeded) RpgSimulation.Sleep(state, 0, []);
            }
            Assert.Equal(2, SkillSystem.GetLevel(state, SkillId.Combat));
            Assert.Equal(SceneId.AfterCurfew, StoryPlan.EveningScene(state));

            var day = state.Clock.DayNumber;
            SceneDirector.Start(state, SceneId.AfterCurfew, 0);
            Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null), $"stuck in {state.Scene?.Id} at beat {state.Scene?.Beat}");
            Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.TrainAndLevelUp), $"without {leftOut.Friend}");
            Assert.Equal((day + 1, ZoneId.DormRoom), (state.Clock.DayNumber, state.LocalPlayer.Zone));
            Assert.True(StoryPlan.IsReady(state, MilestoneId.RooftopShowdown));
        }
    }

    [Fact]
    public void ThreeAfternoonsAreEnoughForSomeoneWhoHasNeverWonAFight()
    {
        var state = TrainingMorning();
        state.Skills = SkillSystem.CreateDefault();
        foreach (var (scene, _) in StoryPlan.Training.Take(StoryPlan.SessionsNeeded)) state.SceneDays[scene] = 3;
        SceneDirector.Start(state, SceneId.AfterCurfew, 0);
        Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null));

        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.TrainAndLevelUp));
        Assert.True(StoryPlan.IsReady(state, MilestoneId.RooftopShowdown));
    }

    [Fact]
    public void NotTodayKeepsTheAfternoonAndTheOffer()
    {
        foreach (var (scene, friend) in StoryPlan.Training)
        {
            var state = TrainingMorning();
            var before = state.Clock.MinuteOfDay;
            TalkTo(state, friend);
            Assert.Equal(scene, state.Scene?.Id);
            Assert.True(new ScenePlayer(state) { Pick = _ => 2 }.PlayUntil(s => s.Scene == null));
            Assert.False(StoryPlan.Played(state, scene));
            Assert.Equal(before, state.Clock.MinuteOfDay);
            Assert.Equal(scene, StoryPlan.TrainingWith(state, friend));
            Assert.Equal(friend == NpcId.Tessa, SchoolLifeSystems.HasActiveSession(state, 0));
        }
    }

    [Fact]
    public void HittingThingsAloneNoLongerFinishesTheTraining()
    {
        var state = TrainingMorning();
        SkillSystem.AwardXp(state, SkillId.Combat, 60);
        SkillSystem.AwardXp(state, SkillId.Investigation, 60);
        for (var i = 0; i < 30; i++) Step(state, Idle);
        Assert.False(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.TrainAndLevelUp));
    }

    [Fact]
    public void LousAlibiStillComesBeforeHisLesson()
    {
        var state = TrainingMorning();
        state.Suspicion = 40f;
        TalkTo(state, NpcId.UncleLou);
        Assert.True(state.Scene == null && state.Suspicion < 40f);
        TalkTo(state, NpcId.UncleLou);
        Assert.Equal(SceneId.TrainWithLou, state.Scene?.Id);
    }

    [Fact]
    public void ASaveAlreadyPastTrainingGoesStraightToTheRoof()
    {
        var state = TrainingMorning();
        FinishTraining(state);
        Assert.Equal(null, StoryPlan.EveningScene(state));
        Assert.True(StoryPlan.Training.All(t => StoryPlan.TrainingWith(state, t.Friend) == null));
        TalkTo(state, NpcId.Rocco);
        Assert.Equal(SceneId.OnTheRoof, state.Scene?.Id);
        PlayOut(state, SceneId.OnTheRoof);
        Assert.Equal([NpcId.UncleLou, NpcId.Nadia, NpcId.Tessa], state.Combat!.Rounds!.Coaches);
    }

    [Fact]
    public void FiveSpongesHaveToMissAndGettingWetIsRemembered()
    {
        foreach (var careless in new[] { false, true })
        {
            var state = TrainingMorning();
            SceneDirector.Start(state, SceneId.TrainWithLou, 0);
            Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene!.Sponge != null));
            var player = new ScenePlayer(state) { Careless = careless };
            if (careless)
            {
                Assert.False(player.PlayUntil(s => s.Scene!.GoalProgress > 0f, 15f), "standing still never counts");
                Assert.Contains("lou_soaked", state.WorldFlags);
                Assert.Equal(state.LocalPlayer.MaxHp, state.LocalPlayer.Hp);
            }
            var after = new ScenePlayer(state);
            Assert.True(after.PlayScene(SceneId.TrainWithLou));
            Assert.Equal(careless, after.Lines.Any(l => l.CurrentText.Contains("mostly water", StringComparison.Ordinal)));
        }
    }

    [Fact]
    public void TheConfettiIsGoneByTheTimeRoccoTalks()
    {
        var state = TrainingMorning();
        SceneDirector.Start(state, SceneId.WhatRoccoOwes, 0);
        var player = new ScenePlayer(state);
        Assert.True(player.PlayUntil(s => s.Scene!.Effects.Count > 0));
        Assert.True(player.PlayUntil(s => s.Scene!.PlayersSeated));
        Assert.Empty(state.Scene!.Effects);
    }

    [Fact]
    public void NobodyIsStuckInALessonTheyNeverGetTheHangOf()
    {
        foreach (var lesson in StoryPlan.Training.Select(t => t.Scene).Append(SceneId.BandPractice))
        foreach (var mode in new[] { MultiplayerMode.Solo, MultiplayerMode.Host })
        {
            var state = TrainingMorning(mode);
            SceneDirector.Start(state, lesson, 0);
            var player = new ScenePlayer(state) { Careless = true };
            Assert.True(player.PlayScene(lesson), $"{lesson}, {mode}");
            Assert.True(StoryPlan.Played(state, lesson));
            Assert.Equal(lesson == SceneId.TrainWithLou, player.Lines.Any(l => l.CurrentText.Contains("the bucket's empty", StringComparison.Ordinal)));
            Assert.False(player.Lines.Any(l => l.CurrentText.Contains("mostly water", StringComparison.Ordinal)));
        }
    }

    [Fact]
    public void MovingWhilePembrookWatchesOnlyCostsTheWalk()
    {
        var state = TrainingMorning();
        SceneDirector.Start(state, SceneId.TrainWithDanny, 0);
        Assert.True(new ScenePlayer(state).PlayUntil(s => SceneDirector.TalkTargets(s).Count > 0));
        var start = (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY);
        var sentBack = 0;
        for (var i = 0; i < 60 * 12; i++)
        {
            Step(state, Idle with { Up = true });
            if (state.LocalPlayer.WorldY > start.WorldY - 0.05f && i > 60) sentBack++;
        }
        Assert.True(sentBack > 0);
        Assert.Equal(0f, state.Suspicion);
        Assert.True(new ScenePlayer(state).PlayScene(SceneId.TrainWithDanny));
    }

    [Fact]
    public void EvenSomeoneWhoNeverHidesGetsThroughTheHallway()
    {
        foreach (var tea in new[] { false, true })
        {
            var state = TrainingMorning();
            if (tea) state.WorldFlags.Add("tea_drunk");
            SceneDirector.Start(state, SceneId.AfterCurfew, 0);
            var warnings = new HashSet<string>();
            Assert.True(new ScenePlayer(state) { Careless = true }.PlayUntil(s =>
            {
                if (s.Scene?.Caption is { } title) warnings.Add(title);
                return s.Scene?.Id != SceneId.AfterCurfew;
            }, 400f), $"stuck at beat {state.Scene?.Beat}");
            Assert.True(tea || warnings.Contains("\"Bed. This instant.\""));
            Assert.Equal(tea, warnings.Contains("\"I am going to blink. Slowly.\""));
            Assert.True(state.Suspicion <= SceneStage.SafeSuspicion && (tea || state.Suspicion > 0f), $"{state.Suspicion}");
            Assert.False(state.CurfewPatrol.Active);
        }
    }

    [Fact]
    public void TheCurfewBeamIsBackToFullLengthTheNextNight()
    {
        var state = TrainingMorning();
        SceneDirector.Start(state, SceneId.AfterCurfew, 0);
        Assert.True(new ScenePlayer(state) { Careless = true }.PlayUntil(s => s.CurfewPatrol.ConeRange < CurfewStealth.FullConeRange));
        Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null, 400f));
        Assert.Equal(CurfewStealth.FullConeRange, state.CurfewPatrol.ConeRange);
    }

    [Fact]
    public void NobodyWhoHappensToBeThereStandsOnTopOfAScene()
    {
        foreach (var scene in NewScenes)
        {
            foreach (var hour in new[] { 8, 12, 14, 16, 18, 19 })
            {
                var state = TrainingMorning();
                state.Clock.MinuteOfDay = hour * 60;
                RpgSimulation.RefreshNpcSchedules(state);
                SceneDirector.Start(state, scene, 0);
                var moved = false;
                new ScenePlayer(state).PlayUntil(s =>
                {
                    // The offer is made wherever they met, and walks go wherever the player likes.
                    moved |= s.ZoneTransitionCounter > 0;
                    if (s.Scene is not { Goal: null } on || !moved || on.Id != scene) return s.Scene?.Id != scene;
                    var people = on.Actors.Where(a => a.InTheWay).Select(a => (a.X, a.Y)).Append((s.LocalPlayer.WorldX, s.LocalPlayer.WorldY));
                    foreach (var npc in s.Npcs.Where(n => n.Zone == s.LocalPlayer.Zone && !on.Hides(n.Id) && n.Id != NpcId.Danny))
                        Assert.True(people.All(p => CombatSystem.Hypot(p.Item1 - npc.WorldX, p.Item2 - npc.WorldY) > 0.8f), $"{npc.Id} is in the way of {scene} from {hour}:00");
                    return false;
                });
            }
        }
    }

    [Fact]
    public void OnlyRoccoAndHisCloudAreOutAtMidnight()
    {
        var state = TrainingMorning();
        SceneDirector.Start(state, SceneId.TheHaiku, 0);
        Step(state, Idle);

        Assert.Equal(ZoneId.Courtyard, state.LocalPlayer.Zone);
        Assert.True(state.Scene!.Actors.Count(a => a.Npc != null) == 2);
        Assert.True(state.Npcs.All(n => state.Scene.Hides(n.Id)));
    }

    [Fact]
    public void SkippingLeavesTheSameWorldAsPlaying()
    {
        foreach (var id in NewScenes)
        {
            var (played, skipped) = (TrainingMorning(), TrainingMorning());
            SceneDirector.Start(played, id, 0);
            SceneDirector.Start(skipped, id, 0);
            Assert.True(new ScenePlayer(played).PlayScene(id));
            for (var i = 0; skipped.Scene?.Id == id && i < 4000; i++)
                Step(skipped, i % 60 == 59 && RpgSimulation.GetDialogue(skipped, 0)?.Choices.Count > 0 ? new RpgInputState(HotbarSelect: 0) : Idle with { SkipPressed = true });
            Assert.False(skipped.Scene?.Id == id, $"{id}");
            // How well the hallway went is remembered only by those who walked it
            played.WorldFlags.Remove("pembrook_warned");
            Assert.True(played.WorldFlags.SetEquals(skipped.WorldFlags), $"{id}");
            Assert.Equal(played.Clock.MinuteOfDay, skipped.Clock.MinuteOfDay, 1f);
            Assert.Equal(played.LocalPlayer.Zone, skipped.LocalPlayer.Zone);
            Assert.Equal(played.CurfewPatrol.Active, skipped.CurfewPatrol.Active);
            Assert.Equal(played.Npcs.Select(n => n.FriendshipPoints), skipped.Npcs.Select(n => n.FriendshipPoints));
            Assert.Equal(played.CaseBoard.Clues.Select(c => c.Id), skipped.CaseBoard.Clues.Select(c => c.Id));
        }
    }

    [Fact]
    public void NobodyEverStandsInsideTheFurniture()
    {
        foreach (var id in NewScenes)
        {
            var state = TrainingMorning(MultiplayerMode.Host);
            SceneDirector.Start(state, id, 0);
            Assert.True(new ScenePlayer(state).PlayUntil(s =>
            {
                if (s.Scene?.Id != id) return true;
                if (s.Scene.PlayersSeated || s.Scene.Actors.Any(a => a.Path.Count > 0)) return false;
                var zone = WillowCreekWorld.GetZone(s.LocalPlayer.Zone);
                var props = PropLayout.For(zone, s).SelectMany(p => p.Colliders).ToList();
                foreach (var who in s.Scene.Actors.Where(a => a.Look.Sheet is not CastSheet.SetPiece).Select(a => (a.Key, a.X, a.Y)).Concat(s.Players.Select(p => (Key: p.Name, X: p.WorldX, Y: p.WorldY))))
                    Assert.False(ZoneCollision.FeetBlocked(zone, who.X, who.Y, props), $"{id}, beat {s.Scene.Beat}: {who}");
                return false;
            }), $"{id}: stuck at beat {state.Scene?.Beat}");
        }
    }

    [Fact]
    public void TheGuestSeesTheSameScenesAndRounds()
    {
        var host = TrainingMorning(MultiplayerMode.Host);
        var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");
        foreach (var id in NewScenes)
        {
            SceneDirector.Start(host, id, 1);
            var player = new ScenePlayer(host);
            while (host.Scene?.Id == id)
            {
                for (var i = 0; i < 30 && host.Scene?.Id == id; i++) player.Tick();
                Send(host, guest);
                Assert.Equal(JsonSerializer.Serialize(host.Scene), JsonSerializer.Serialize(guest.Scene));
            }
            if (id != SceneId.OnTheRoof) host.Scene = null;
            else
            {
                Assert.True(host.Players.All(p => p.Zone == ZoneId.Rooftop));
                Send(host, guest);
                Assert.Equal(RooftopRounds.Prompt(host.Combat!.Rounds!), RooftopRounds.Prompt(guest.Combat!.Rounds!));
                host.Combat = null;
            }
        }
    }

    [Fact]
    public void EachRoundIsAboutTheFriendWhoTaughtIt()
    {
        var state = OnTheRoof(NpcId.Danny, NpcId.Nadia, NpcId.UncleLou);
        var combat = state.Combat!;
        Assert.Equal([NpcId.Danny, NpcId.Nadia, NpcId.UncleLou], combat.Rounds!.Coaches);
        var (rocco, player) = (combat.Enemies[0], state.LocalPlayer);
        (rocco.Facing, rocco.StunTimer, player.WorldX, player.WorldY) = (Direction.W, 1f, rocco.WorldX - 1f, rocco.WorldY);
        Assert.False(RooftopRounds.Weigh(combat, rocco, player, AttackKind.Light1).Open, "he still guards the front");
        player.WorldX = rocco.WorldX + 1f;
        Assert.True(RooftopRounds.Weigh(combat, rocco, player, AttackKind.Light1).Open);

        combat.Rounds.Round = 1;
        Assert.False(RooftopRounds.Weigh(combat, rocco, player, AttackKind.Light2).Open);
        Assert.True(RooftopRounds.Weigh(combat, rocco, player, AttackKind.Light3).Open);

        combat.Rounds.Round = 2;
        Assert.False(RooftopRounds.Weigh(combat, rocco, player, AttackKind.Light3).Open);
        (player.WorldX, player.WorldY, rocco.StunTimer, rocco.AttackCooldown) = (3f, 12f, 0f, 9f);
        (rocco.AiState, rocco.PendingMove, rocco.WindupDuration, rocco.StateTimer, rocco.TargetX, rocco.TargetY) = (EnemyAiState.Windup, EnemyMoveKind.BasicSwing, 0.5f, 0.05f, rocco.WorldX + 1f, rocco.WorldY);
        for (var i = 0; i < 12; i++) Fight(state, Idle);
        Assert.True(RooftopRounds.Weigh(combat, rocco, player, AttackKind.Light1).Open, "a swing that hits nobody leaves him open");
    }

    [Fact]
    public void NoHitCanCarryOverIntoTheNextRoundAndTheBreakHeals()
    {
        var state = OnTheRoof(NpcId.UncleLou, NpcId.Nadia, NpcId.Tessa);
        var (combat, player) = (state.Combat!, state.LocalPlayer);
        var rocco = combat.Enemies[0];
        for (var round = 0; round < RooftopRounds.Count - 1; round++)
        {
            Assert.Equal(round, combat.Rounds!.Round);
            var floor = rocco.MaxHp * (2 - round) / 3f;
            (rocco.Hp, player.Hp) = (floor + 1f, player.MaxHp * 0.3f);
            (player.WorldX, player.WorldY, player.Facing, player.Stamina) = (rocco.WorldX - 1f, rocco.WorldY, Direction.E, player.MaxStamina);
            for (var i = 0; i < 90 && combat.Rounds.BreakTimer <= 0f; i++)
            {
                combat.GetOrCreatePlayerCombat(0).InvulnTimer = 1f;
                Fight(state, new RpgInputState(HeavyAttackPressed: i % 30 == 0, HotbarSelect: -1));
            }
            Assert.Equal(floor, rocco.Hp, 0.6f);
            Assert.True(combat.Rounds.BreakTimer > 0f);
            Assert.True(player.Hp >= player.MaxHp * 0.65f, $"{player.Hp}");
            var hp = player.Hp;
            for (var i = 0; i < 60 * 3; i++) Fight(state, new RpgInputState(LightAttackPressed: i % 15 == 0, HotbarSelect: -1));
            Assert.Equal((hp, round), (player.Hp, combat.Rounds.Round));
            Assert.Equal(floor, rocco.Hp, 0.6f);
            for (var i = 0; i < 60; i++) Fight(state, Idle);
        }
        Assert.Equal(2, combat.Rounds!.Round);
    }

    [Fact]
    public void ALostFightStartsAgainAtItsRoundAlsoFromASave()
    {
        var state = OnTheRoof(NpcId.UncleLou, NpcId.Nadia, NpcId.Tessa);
        state.Combat!.Rounds!.Round = 1;
        Lose(state);
        Assert.NotEqual(ZoneId.Rooftop, state.Npcs.First(n => n.Id == NpcId.Nadia).Zone);
        var loaded = SaveSystem.Deserialize(SaveSystem.Serialize(state))!;
        TalkTo(loaded, NpcId.Rocco);
        Assert.True(loaded.Scene == null, "the crowd scene is not repeated");
        Assert.True(loaded.Combat is { Active: true });
        Assert.Equal((1, 1), (loaded.Combat!.Rounds!.Round, loaded.Combat.Rounds.Losses));
        Assert.Equal(loaded.Combat.Enemies[0].MaxHp * 2f / 3f, loaded.Combat.Enemies[0].Hp, 0.1f);
    }

    [Fact]
    public void SomeoneWhoOnlyMashesWinsInTheEnd()
    {
        var state = OnTheRoof(NpcId.UncleLou, NpcId.Nadia, NpcId.Danny);
        var attempts = 1;
        for (; attempts < 12; attempts++)
        {
            for (var i = 0; i < 60 * 120 && state.Combat!.Active; i++)
            {
                var (player, rocco) = (state.LocalPlayer, state.Combat.Enemies[0]);
                var (dx, dy) = (rocco.WorldX - player.WorldX, rocco.WorldY - player.WorldY);
                Fight(state, new RpgInputState(Right: dx > 1f, Left: dx < -1f, Down: dy > 0.4f, Up: dy < -0.4f, LightAttackPressed: i % 12 == 0, HotbarSelect: -1));
            }
            if (state.Combat!.LastOutcomeVictory) break;
            CombatSystem.StartEncounter(state, CombatEncounterId.RooftopShowdown, 0, []);
        }
        Console.WriteLine($"Mashing alone beats Rocco on attempt {attempts}");
        Assert.True(state.Combat!.LastOutcomeVictory);
        Assert.True(attempts > 1, "the rounds should ask for more than mashing");
    }

    [Fact]
    public void WinningLeadsToTheSunsetAndTheKey()
    {
        foreach (var (haiku, says) in new[] { ("haiku_clap", "you clapped. That makes us brothers"), ("haiku_slip", "didn't tell ANYBODY"), ("haiku_photo", "Brothers are the WORST") })
        {
            var state = OnTheRoof(NpcId.UncleLou, NpcId.Nadia, NpcId.Tessa);
            state.WorldFlags.Add(haiku);
            Assert.Equal(ZoneId.Rooftop, state.Npcs.First(n => n.Id == NpcId.Nadia).Zone);
            state.Combat!.Enemies[0].Hp = 0f;
            Fight(state, Idle);
            Assert.Equal(SceneId.WhatRoccoOwes, state.Scene?.Id);
            var player = new ScenePlayer(state);
            Assert.True(player.PlayScene(SceneId.WhatRoccoOwes));
            Assert.Equal(1, player.Lines.Count(l => l.CurrentText.Contains(says, StringComparison.Ordinal)));
            Assert.Equal("18:00", state.Clock.FormatTime());
            Assert.True(CaseBoard.HasClue(state.CaseBoard, "viper_shed"));
            Assert.Contains("shed_gate_unlocked", state.WorldFlags);
            Assert.True(StoryPlan.WaitsForTomorrow(state, MilestoneId.GangLeaderLead));
        }
    }

    private static void Lose(GameState state)
    {
        state.Combat!.GetOrCreatePlayerCombat(0).Downed = true;
        Fight(state, Idle);
        Assert.False(state.Combat.Active);
    }

    private static GameState OnTheRoof(params NpcId[] coaches)
    {
        var state = TrainingMorning();
        for (var i = 0; i < coaches.Length; i++) state.SceneDays[StoryPlan.Training.First(t => t.Friend == coaches[i]).Scene] = 4 + i;
        FinishTraining(state);
        state.SceneDays[SceneId.OnTheRoof] = state.Clock.DayNumber;
        CombatSystem.StartEncounter(state, CombatEncounterId.RooftopShowdown, 0, []);
        return state;
    }

    private static void FinishTraining(GameState state)
    {
        while (SkillSystem.GetLevel(state, SkillId.Combat) < 2) SkillSystem.AwardXp(state, SkillId.Combat, 5);
        while (SkillSystem.GetLevel(state, SkillId.Stealth) < 2) SkillSystem.AwardXp(state, SkillId.Stealth, 5);
        Assert.True(CaseBoard.CompleteMilestone(state, MilestoneId.TrainAndLevelUp, 0));
        RpgSimulation.Sleep(state, 0, []);
        state.ActiveDialogueByPlayer.Clear();
    }

    /// <summary>The morning after the first fight, with the experience it gave.</summary>
    private static GameState TrainingMorning(MultiplayerMode mode = MultiplayerMode.Solo)
    {
        var state = RpgSimulation.CreateNewCampaign(mode, "Sam", "Jules");
        foreach (var id in new[] { MilestoneId.TransferArrival, MilestoneId.HandlerBriefing, MilestoneId.CaughtCheating, MilestoneId.CoverForSidekick, MilestoneId.EarlyBullyBeatdown, MilestoneId.TrainAndLevelUp })
        {
            foreach (var clue in CaseBoard.GetMilestone(state.CaseBoard, id)!.RequiredClues) CaseBoard.AddClue(state, clue, "Clue", "For the board", ZoneId.ClassroomsHallway, 0);
            if (id != MilestoneId.TrainAndLevelUp) CaseBoard.CompleteMilestone(state, id, 0);
        }
        foreach (var id in new[] { SceneId.FirstNight, SceneId.BleachersLunch, SceneId.BandPractice, SceneId.IcePack }) state.SceneDays[id] = 2;
        SkillSystem.AwardXp(state, SkillId.Combat, 15);
        (state.Sidekick.Recruited, state.Sidekick.Following) = (true, mode == MultiplayerMode.Solo);
        (state.Clock.DayNumber, state.Clock.MinuteOfDay, state.Suspicion) = (4, 7 * 60, 0f);
        state.ActiveDialogueByPlayer.Clear();
        RpgSimulation.RefreshNpcSchedules(state);
        return state;
    }

    private static void PlayOut(GameState state, SceneId id)
    {
        Assert.Equal(id, state.Scene?.Id);
        Assert.True(new ScenePlayer(state).PlayScene(id), $"{id}: stuck at beat {state.Scene?.Beat}");
    }

    private static void TalkTo(GameState state, NpcId id)
    {
        state.ActiveDialogueByPlayer.Clear();
        RpgSimulation.RefreshNpcSchedules(state);
        var npc = state.Npcs.First(n => n.Id == id);
        var player = state.LocalPlayer;
        if (id == NpcId.Danny && state.Sidekick.Following)
        {
            (player.Zone, player.WorldX, player.WorldY) = (ZoneId.ClassroomsHallway, 16f, 12.4f);
            (state.Sidekick.Zone, state.Sidekick.WorldX, state.Sidekick.WorldY) = (player.Zone, player.WorldX, player.WorldY - 0.6f);
        }
        else (player.Zone, player.WorldX, player.WorldY, player.Facing) = (npc.Zone, npc.WorldX, npc.WorldY + 0.8f, Direction.N);
        RpgSimulation.Interact(state, 0, []);
        if (state.Scene == null) state.ActiveDialogueByPlayer.Clear();
    }

    private static void Send(GameState host, GameState guest) =>
        Protocol.Decode(Protocol.Encode(new NetMessage { Type = "state_snapshot", Snapshot = RpgSnapshot.Pack(host) }))!.Snapshot!.ApplyToGuest(guest);

    private static void Fight(GameState state, RpgInputState input) =>
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = input }, Tick, [], minutesPerSecond: 0f);

    private static void Step(GameState state, RpgInputState input) =>
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = input }, Tick, []);
}
