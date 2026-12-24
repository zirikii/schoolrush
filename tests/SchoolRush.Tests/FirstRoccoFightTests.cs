using System.Text.Json;
using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

/// <summary>The first Rocco fight is always lost, however it is played, and the story carries on from there.</summary>
public class FirstRoccoFightTests
{
    private const float Tick = 1f / 60f;
    private const float LongestFightSeconds = RoccoFinisher.FightTimeLimitSeconds + 3 * FightLesson.StepLimitSeconds + 10f;

    [Fact]
    public void APlayerWhoDodgesEverythingStillLoses()
    {
        foreach (var combatLevel in new[] { 1, 4, 10 })
        {
            var state = ReadyForRocco();
            while (SkillSystem.GetLevel(state, SkillId.Combat) < combatLevel) SkillSystem.AwardXp(state, SkillId.Combat, 50);
            StartByTalkingToRocco(state);
            var sawFinisher = PlayUntilOver(state, s => new() { [0] = Skilled(s, 0) });
            AssertLostAndAwake(state);
            Assert.True(sawFinisher, $"Combat level {combatLevel}: the finisher should have ended this one");
        }
    }

    [Fact]
    public void GadgetsCannotWinItOrStopTheFinisher()
    {
        var state = ReadyForRocco();
        foreach (var item in new[] { "chalk_smoke_bomb", "stink_pellet", "fake_hall_pass", "espresso_soda", "walkie_talkie" })
            state.Inventory.Add(new InventoryStack { ItemId = item, Label = item, Quantity = 99 });
        StartByTalkingToRocco(state);
        var tick = 0;
        var sawFinisher = PlayUntilOver(state, s =>
        {
            tick++;
            s.LocalPlayer.Stamina = s.LocalPlayer.MaxStamina;
            s.Combat!.GetOrCreatePlayerCombat(0).GadgetCooldowns.Clear();
            return new() { [0] = Skilled(s, 0) with { GadgetPressed = tick % 6 == 0, HotbarSelect = tick / 6 % 5 } };
        });
        AssertLostAndAwake(state);
        Assert.True(sawFinisher);
    }

    [Fact]
    public void RunningAwayOnlyDelaysIt()
    {
        var state = ReadyForRocco();
        StartByTalkingToRocco(state);
        var sawFinisher = PlayUntilOver(state, s =>
        {
            // Never hurt enough to lose the ordinary way
            s.LocalPlayer.Hp = s.Combat!.Finisher == null ? s.LocalPlayer.MaxHp : s.LocalPlayer.Hp;
            return new() { [0] = Flee(s, 0) };
        });
        AssertLostAndAwake(state);
        Assert.True(sawFinisher);
    }

    [Fact]
    public void NoDefenceStopsTheFinisher()
    {
        var defences = new Dictionary<string, Func<GameState, int, RpgInputState>>
        {
            ["roll"] = (_, i) => new(Left: true, DodgePressed: i % 4 == 0),
            ["block"] = (_, _) => new(BlockHeld: true),
            ["parry"] = (s, _) => new(BlockHeld: s.Combat!.Finisher is { IsAirborne: true } f && f.LeapProgress > 0.8f),
            ["heavy"] = (_, i) => new(HeavyAttackPressed: i % 5 == 0),
            ["run"] = (s, _) => Flee(s, 0),
            ["chalk"] = (_, i) => new(GadgetPressed: i % 5 == 0, HotbarSelect: 0),
            ["hall pass"] = (_, i) => new(GadgetPressed: i % 5 == 0, HotbarSelect: 3),
            ["heal"] = (_, i) => new(GadgetPressed: i % 5 == 0, HotbarSelect: 4)
        };
        foreach (var (name, defend) in defences)
        {
            var state = ReadyForRocco();
            StartByTalkingToRocco(state);
            var combat = state.Combat!;
            combat.Lesson = null;
            var rocco = combat.Enemies[0];
            rocco.Hp = RoccoFinisher.MinimumHealth(rocco);
            Step(state, new());
            Assert.True(combat.Finisher != null, name);
            var seconds = 0f;
            for (var i = 0; combat.Active && i < 60 * 10; i++, seconds += Tick)
            {
                state.LocalPlayer.Stamina = state.LocalPlayer.MaxStamina;
                combat.GetOrCreatePlayerCombat(0).GadgetCooldowns.Clear();
                Step(state, new() { [0] = defend(state, i) });
                Assert.True(rocco.StunTimer <= 0f, $"{name}: Rocco was stunned out of it");
            }
            AssertLostAndAwake(state);
            Assert.True(seconds < 4f, $"{name}: took {seconds:0.0} seconds");
        }
    }

    [Fact]
    public void ThePlayerKeepsControlUntilRoccoLands()
    {
        var state = ReadyForRocco();
        StartByTalkingToRocco(state);
        state.Combat!.Lesson = null;
        var rocco = state.Combat.Enemies[0];
        rocco.Hp = RoccoFinisher.MinimumHealth(rocco);
        Step(state, new());
        Assert.True(state.Combat.Finisher != null);
        for (var i = 0; state.Combat.Finisher!.Stage != RoccoFinisherStage.Flattened; i++)
        {
            var x = state.LocalPlayer.WorldX;
            var goLeft = i % 40 < 20;
            Step(state, new() { [0] = new(Left: goLeft, Right: !goLeft) });
            if (state.Combat.Finisher.Stage != RoccoFinisherStage.Flattened)
                Assert.True(MathF.Abs(state.LocalPlayer.WorldX - x) > 0.01f, "Walking should still work");
        }
    }

    [Fact]
    public void CoopPartnersGoDownTogetherWhereverTheyStand()
    {
        foreach (var roccoIsBeaten in new[] { true, false })
        {
            var state = ReadyForRocco(MultiplayerMode.Host);
            var (p0, p1) = (state.GetPlayer(0), state.GetPlayer(1));
            p1.Zone = ZoneId.Courtyard;
            StartByTalkingToRocco(state);
            var combat = state.Combat!;
            var rocco = combat.Enemies[0];
            (p1.WorldX, p1.WorldY) = (18.5f, 13.5f);

            var downAt = new Dictionary<int, int>();
            var lowest = rocco.Hp;
            for (var i = 0; combat.Active && i < 60 * LongestFightSeconds; i++)
            {
                // Either both fight well, or one just stands there while the partner hides
                if (roccoIsBeaten && combat.Finisher == null) p0.Hp = p0.MaxHp;
                Step(state, roccoIsBeaten ? new() { [0] = Skilled(state, 0), [1] = Skilled(state, 1) } : new());
                lowest = Math.Min(lowest, rocco.Hp);
                foreach (var p in state.Players)
                    if (combat.GetOrCreatePlayerCombat(p.PlayerId).Downed) downAt.TryAdd(p.PlayerId, i);
            }
            AssertLostAndAwake(state);
            Assert.True(combat.Finisher != null);
            Assert.True(lowest >= RoccoFinisher.MinimumHealth(rocco) - 0.01f);
            Assert.Equal(2, downAt.Count);
            Assert.Equal(downAt[0], downAt[1]);
        }
    }

    [Fact]
    public void APartnerElsewhereOnCampusIsLeftAlone()
    {
        var state = ReadyForRocco(MultiplayerMode.Host);
        state.LocalPlayer.Zone = ZoneId.Courtyard;
        CombatSystem.StartEncounter(state, CombatEncounterId.EarlyBullyAmbush, 0, []);
        var partner = state.GetPlayer(1);
        var hp = partner.Hp;
        PlayUntilOver(state, _ => new());
        AssertLostAndAwake(state);
        Assert.Equal(ZoneId.DormRoom, partner.Zone);
        Assert.Equal(hp, partner.Hp);
    }

    [Fact]
    public void SavingDuringTheFinisherStillEndsInALoss()
    {
        var state = ReadyForRocco();
        StartByTalkingToRocco(state);
        state.Combat!.Lesson = null;
        state.Combat.Enemies[0].Hp = 1f;
        for (var i = 0; i < 300 && state.Combat.Finisher is not { IsAirborne: true }; i++) Step(state, new());
        Assert.True(state.Combat.Finisher is { IsAirborne: true });
        var loaded = JsonSerializer.Deserialize<GameState>(JsonSerializer.Serialize(state))!;
        PlayUntilOver(loaded, s => new() { [0] = Skilled(s, 0) });
        AssertLostAndAwake(loaded);
    }

    [Fact]
    public void AfterLosingThePlayerCanTrainAndWinTheRooftopRematch()
    {
        var state = ReadyForRocco();
        StartByTalkingToRocco(state);
        PlayUntilOver(state, s => new() { [0] = Skilled(s, 0) });
        AssertLostAndAwake(state);
        TrainAndWinRooftop(state);
    }

    [Fact]
    public void ASaveWhereTheFirstFightWasWonStillContinues()
    {
        // What winning recorded before this fight became a certain loss
        var state = ReadyForRocco();
        CaseBoard.AddClue(state, "rocco_turf", "Rocco's Courtyard Ambush",
            "You traded blows with Rocco in the Courtyard - he's impressed enough to demand a real Rooftop showdown!", ZoneId.Courtyard, 0);
        SkillSystem.AwardXp(state, SkillId.Combat, 25);
        CaseBoard.CompleteMilestone(state, MilestoneId.EarlyBullyBeatdown, 0);
        state.Combat = new CombatState { EncounterId = CombatEncounterId.EarlyBullyAmbush, Zone = ZoneId.Courtyard, LastOutcomeVictory = true };
        state.LocalPlayer.Zone = ZoneId.Courtyard;

        var path = Path.Combine(Path.GetTempPath(), $"schoolrush-won-{Guid.NewGuid():N}.json");
        try
        {
            Assert.True(SaveSystem.Save(state, path));
            TrainAndWinRooftop(SaveSystem.Load(path)!);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static void TrainAndWinRooftop(GameState state)
    {
        if (state.Scene != null) Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null));
        CloseDialogue(state);
        foreach (var id in new[] { SceneId.TrainWithLou, SceneId.TrainWithNadia, SceneId.TrainWithTessa, SceneId.AfterCurfew })
        {
            SceneDirector.Start(state, id, 0);
            Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null));
        }
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.TrainAndLevelUp));
        CloseDialogue(state);

        (state.LocalPlayer.Zone, state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (ZoneId.Rooftop, 11f, 6.2f);
        RpgSimulation.Interact(state, 0, []);
        Assert.True(new ScenePlayer(state).PlayScene(SceneId.OnTheRoof));
        Assert.Equal(CombatEncounterId.RooftopShowdown, state.Combat!.EncounterId);
        Assert.True(state.Combat.Active);
        PlayUntilOver(state, s => new() { [0] = Skilled(s, 0) });
        Assert.True(state.Combat.LastOutcomeVictory, "The rooftop rematch should be winnable at Combat level 2");
        Assert.True(state.Combat.Finisher == null);
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.RooftopShowdown));
    }

    private static GameState ReadyForRocco(MultiplayerMode mode = MultiplayerMode.Solo)
    {
        var state = RpgSimulation.CreateNewCampaign(mode);
        state.Clock.MinuteOfDay = 12 * 60;
        CaseBoard.CompleteMilestone(state, MilestoneId.TransferArrival, 0);
        CaseBoard.AddClue(state, "badge_stolen", "Badge", "Stolen", ZoneId.ClassroomsHallway, 0);
        CaseBoard.CompleteMilestone(state, MilestoneId.HandlerBriefing, 0);
        CaseBoard.AddClue(state, "mercer_probation", "Probation", "Mercer", ZoneId.ClassroomsHallway, 0);
        CaseBoard.CompleteMilestone(state, MilestoneId.CaughtCheating, 0);
        CaseBoard.AddClue(state, "locker_whisper", "Locker", "Danny tip", ZoneId.ClassroomsHallway, 0);
        CaseBoard.CompleteMilestone(state, MilestoneId.CoverForSidekick, 0);
        foreach (var id in new[] { SceneId.FirstNight, SceneId.BleachersLunch, SceneId.BandPractice }) state.SceneDays[id] = 1;
        state.Clock.DayNumber = 2;
        state.Sidekick.Recruited = true;
        state.Sidekick.Following = mode == MultiplayerMode.Solo;
        RpgSimulation.RefreshNpcSchedules(state);
        return state;
    }

    private static void StartByTalkingToRocco(GameState state)
    {
        var rocco = state.Npcs.First(n => n.Id == NpcId.Rocco);
        (state.LocalPlayer.Zone, state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (ZoneId.Courtyard, rocco.WorldX, rocco.WorldY + 0.8f);
        state.LocalPlayer.Facing = Direction.N;
        RpgSimulation.Interact(state, 0, []);
        Assert.True(new ScenePlayer(state).PlayScene(SceneId.RoccoShakedown));
        Assert.True(state.Combat is { Active: true, EncounterId: CombatEncounterId.EarlyBullyAmbush, Lesson: not null });
    }

    /// <summary>Returns whether the finisher was used.</summary>
    private static bool PlayUntilOver(GameState state, Func<GameState, Dictionary<int, RpgInputState>> inputs)
    {
        var combat = state.Combat!;
        var first = combat.EncounterId == CombatEncounterId.EarlyBullyAmbush;
        for (var i = 0; combat.Active && i < 60 * LongestFightSeconds; i++)
        {
            Step(state, inputs(state));
            if (first) Assert.True(combat.Enemies[0].Hp >= 1f, "Rocco must never reach zero health");
        }
        Assert.False(combat.Active, "The fight should be over by now");
        return combat.Finisher != null;
    }

    private static void AssertLostAndAwake(GameState state)
    {
        Assert.False(state.Combat!.Active);
        Assert.False(state.Combat.LastOutcomeVictory);
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.EarlyBullyBeatdown));
        Assert.True(CaseBoard.HasClue(state.CaseBoard, "rocco_turf"));
        Assert.Equal(SceneId.NineSeconds, state.Scene?.Id);
        foreach (var p in state.Players)
        {
            Assert.True(p.Hp > 0f);
            Assert.False(state.Combat.GetOrCreatePlayerCombat(p.PlayerId).Downed);
        }
    }

    /// <summary>Rolls just before every hit lands and attacks the rest of the time.</summary>
    private static RpgInputState Skilled(GameState state, int playerId)
    {
        var p = state.GetPlayer(playerId);
        var enemy = state.Combat!.Enemies[0];
        var (dx, dy) = (enemy.WorldX - p.WorldX, enemy.WorldY - p.WorldY);
        var hitIsComing = enemy.AiState == EnemyAiState.Windup && enemy.StateTimer < 0.12f;
        var attack = CombatSystem.Hypot(dx, dy) < 1.5f && !hitIsComing;
        return new RpgInputState(
            Up: dy < -0.4f, Down: dy > 0.4f, Left: dx < -0.9f, Right: dx > 0.9f,
            DodgePressed: hitIsComing,
            LightAttackPressed: attack && p.Stamina < 50f,
            HeavyAttackPressed: attack && p.Stamina >= 50f);
    }

    private static RpgInputState Flee(GameState state, int playerId)
    {
        var p = state.GetPlayer(playerId);
        var enemy = state.Combat!.Enemies[0];
        return new RpgInputState(
            Up: p.WorldY < enemy.WorldY, Down: p.WorldY >= enemy.WorldY,
            Left: p.WorldX < enemy.WorldX, Right: p.WorldX >= enemy.WorldX,
            Sprint: true, DodgePressed: true);
    }

    private static void CloseDialogue(GameState state)
    {
        foreach (var p in state.Players) state.ActiveDialogueByPlayer[p.PlayerId] = null;
    }

    private static void Step(GameState state, Dictionary<int, RpgInputState> inputs) =>
        RpgSimulation.Step(state, inputs, Tick, [], minutesPerSecond: 0f);
}
