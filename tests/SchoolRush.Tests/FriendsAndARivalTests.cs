using System.Text.Json;
using SchoolRush.Core;

namespace SchoolRush.Tests;

/// <summary>Lunch, band practice, Rocco's lesson and the evening after it.</summary>
public sealed class FriendsAndARivalTests
{
    private const float Tick = ScenePlayer.TickSeconds;
    private static readonly RpgInputState Idle = new(HotbarSelect: -1);

    [Fact]
    public void TuesdayIsLunchThenBandPracticeAndRoccoWaitsForWednesday()
    {
        var state = TuesdayMorning();
        TalkTo(state, NpcId.Nadia);
        Assert.True(state.Scene == null, "band practice comes after lunch");
        TalkTo(state, NpcId.Rocco);
        Assert.True(state.Scene == null, "Rocco waits");

        Assert.Equal((ZoneId.Courtyard, (NpcId?)NpcId.Danny), (StoryPlan.Next(state).Zone, StoryPlan.Next(state).Who));
        TalkTo(state, NpcId.Danny);
        Assert.True(state.Scene == null, "he only points to the courtyard from the dorm");
        (state.Sidekick.Zone, state.Sidekick.WorldX, state.Sidekick.WorldY) = (ZoneId.Courtyard, 9f, 12.8f);
        TalkTo(state, NpcId.Danny);
        PlayOut(state, SceneId.BleachersLunch);
        Assert.True(CaseBoard.HasClue(state.CaseBoard, "chalk_trail"));
        Assert.True(state.Clock.Hour >= 12);

        Assert.Equal((ZoneId.ClassroomsHallway, (NpcId?)NpcId.Nadia), (StoryPlan.Next(state).Zone, StoryPlan.Next(state).Who));
        TalkTo(state, NpcId.Nadia);
        PlayOut(state, SceneId.BandPractice);
        Assert.True(WillowCreekWorld.FairPosters.All(p => state.WorldFlags.Contains(p.Flag)));
        Assert.Equal(ZoneId.DormRoom, StoryPlan.Next(state).Zone);
        TalkTo(state, NpcId.Rocco);
        Assert.True(state.Scene == null && state.Combat is not { Active: true });

        RpgSimulation.Sleep(state, 0, []);
        Assert.Equal(NpcId.Rocco, StoryPlan.Next(state).Who);
        TalkTo(state, NpcId.Rocco);
        Assert.Equal(SceneId.RoccoShakedown, state.Scene?.Id);
    }

    [Fact]
    public void DannyAndNadiaCanBeFoundAtAnyHourWhileTheirSceneIsDue()
    {
        var state = TuesdayMorning();
        foreach (var hour in new[] { 7, 12, 16, 20 })
        {
            state.Clock.MinuteOfDay = hour * 60;
            RpgSimulation.RefreshNpcSchedules(state);
            Assert.Equal(ZoneId.Courtyard, Find(state, NpcId.Danny).Zone);
        }
        state.SceneDays[SceneId.BleachersLunch] = 2;
        foreach (var hour in new[] { 7, 12, 16, 20 })
        {
            state.Clock.MinuteOfDay = hour * 60;
            RpgSimulation.RefreshNpcSchedules(state);
            Assert.Equal(ZoneId.ClassroomsHallway, Find(state, NpcId.Nadia).Zone);
        }
    }

    [Fact]
    public void ChalkAndPostersCanBeFoundInAnyOrder()
    {
        foreach (var (id, reward) in new[] { (SceneId.BleachersLunch, 3), (SceneId.BandPractice, 3) })
        {
            foreach (var order in new[] { new[] { 0, 1, 2 }, [2, 0, 1], [1, 2, 0] })
            {
                var state = TuesdayMorning();
                SceneDirector.Start(state, id, 0);
                var player = new ScenePlayer(state);
                var found = new List<string>();
                foreach (var pick in order)
                {
                    Assert.True(player.PlayUntil(s => SceneDirector.TalkTargets(s).Count == 3 - found.Count));
                    var all = SceneLibrary.Get(id).Beats.OfType<TalkTo>().First().Who;
                    var spot = SceneDirector.TalkTargets(state).First(a => a.Key == all[pick]);
                    (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (spot.X, spot.Y);
                    Step(state, Idle);
                    for (var i = 0; i < 20; i++) Step(state, Idle);
                    Step(state, Idle with { InteractPressed = true });
                    Assert.Equal(all[pick], state.Scene!.Found ?? "");
                    found.Add(all[pick]);
                }
                Assert.Equal(reward, found.Distinct().Count());
                Assert.True(player.PlayScene(id), $"{id}: stuck at beat {state.Scene?.Beat}");
            }
        }
    }

    [Fact]
    public void KeepingTimeGivesOneTryPerSweepAndNeverFails()
    {
        var state = TuesdayMorning();
        SceneDirector.Start(state, SceneId.BandPractice, 0);
        Assert.True(new ScenePlayer(state).PlayUntil(s => SceneDirector.RhythmMarker(s) != null));
        var beat = state.Scene!.Beat;

        // Tapping on every tick uses up each sweep at its edge, where it does not count until the middle has grown to fill the bar
        for (var i = 0; i < 60 * 12; i++) Step(state, Idle with { InteractPressed = true });
        Assert.Equal((beat, 0f), (state.Scene.Beat, state.Scene.GoalProgress));
        for (var i = 0; i < 60 * 20 && state.Scene.Beat == beat; i++) Step(state, Idle with { InteractPressed = true });
        Assert.NotEqual(beat, state.Scene.Beat);
        Assert.True(new ScenePlayer(state).PlayScene(SceneId.BandPractice));
    }

    [Fact]
    public void SkippingLeavesTheSameWorldAsPlaying()
    {
        foreach (var id in new[] { SceneId.BleachersLunch, SceneId.BandPractice, SceneId.IcePack })
        {
            var (played, skipped) = (TuesdayMorning(), TuesdayMorning());
            SceneDirector.Start(played, id, 0);
            SceneDirector.Start(skipped, id, 0);
            Assert.True(new ScenePlayer(played).PlayScene(id));
            for (var i = 0; skipped.Scene != null && i < 4000; i++)
                Step(skipped, i % 60 == 59 && RpgSimulation.GetDialogue(skipped, 0)?.Choices.Count > 0 ? new RpgInputState(HotbarSelect: 0) : Idle with { SkipPressed = true });
            Assert.True(skipped.Scene == null, $"{id}");
            Assert.True(played.WorldFlags.SetEquals(skipped.WorldFlags), $"{id}");
            Assert.Equal(played.CaseBoard.Clues.Select(c => c.Id), skipped.CaseBoard.Clues.Select(c => c.Id));
            Assert.Equal(played.Clock.MinuteOfDay, skipped.Clock.MinuteOfDay);
            Assert.Equal(played.Npcs.Select(n => n.FriendshipPoints), skipped.Npcs.Select(n => n.FriendshipPoints));
        }
    }

    [Fact]
    public void DoingWhatRoccoSaysFinishesEachLessonWellInsideItsLimit()
    {
        var state = InTheLesson();
        var combat = state.Combat!;
        var seconds = new Dictionary<LessonStep, float>();
        while (combat.Lesson is { } lesson)
        {
            Fight(state, Obedient(state, lesson.Step));
            seconds[lesson.Step] = lesson.Seconds;
        }
        Assert.Equal(3, seconds.Count);
        foreach (var (step, took) in seconds) Assert.True(took < FightLesson.StepLimitSeconds - 5f, $"{step} took {took:0.0} seconds");
        AssertFreshFight(state);
    }

    [Fact]
    public void NobodyCanGetStuckLoseOrWinDuringTheLesson()
    {
        var habits = new Dictionary<string, Func<int, RpgInputState>>
        {
            ["idle"] = _ => Idle,
            ["mash"] = i => new(LightAttackPressed: i % 6 == 0, HotbarSelect: -1),
            ["block"] = _ => new(BlockHeld: true, HotbarSelect: -1),
            ["roll"] = i => new(Left: i % 60 < 30, Right: i % 60 >= 30, DodgePressed: i % 20 == 0, HotbarSelect: -1)
        };
        foreach (var (name, habit) in habits)
        {
            var state = InTheLesson();
            var combat = state.Combat!;
            var i = 0;
            for (; combat.Lesson != null; i++)
            {
                Fight(state, habit(i));
                Assert.True(combat.Active && combat.Finisher == null && combat.Enemies[0].Hp >= 1f, name);
                Assert.True(state.LocalPlayer.Hp > 0f && !combat.GetOrCreatePlayerCombat(0).Downed, name);
                Assert.Equal(0f, combat.ElapsedSeconds);
            }
            const float hitStops = 5f;
            Assert.True(i * Tick <= 3 * FightLesson.StepLimitSeconds + hitStops, name);
            AssertFreshFight(state);
        }
    }

    [Fact]
    public void ASaveMadeDuringTheLessonStillEndsInTheRealFight()
    {
        var state = InTheLesson();
        for (var i = 0; i < 120; i++) Fight(state, Idle);
        var loaded = JsonSerializer.Deserialize<GameState>(JsonSerializer.Serialize(state))!;
        Assert.Equal(state.Combat!.Lesson!.Step, loaded.Combat!.Lesson!.Step);
        for (var i = 0; i < 60 * 70 && loaded.Combat.Lesson != null; i++) Fight(loaded, Idle);
        Assert.True(loaded.Combat is { Active: true, Lesson: null });
    }

    [Fact]
    public void InCoopRoccoTeachesBothPlayersAndTheGuestSeesEverything()
    {
        var host = WednesdayMorning(MultiplayerMode.Host);
        var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");
        SceneDirector.Start(host, SceneId.RoccoShakedown, 1);
        var scene = new ScenePlayer(host);
        while (host.Scene != null)
        {
            for (var i = 0; i < 30 && host.Scene != null; i++) scene.Tick();
            Send(host, guest);
            Assert.Equal(JsonSerializer.Serialize(host.Scene), JsonSerializer.Serialize(guest.Scene));
        }
        Assert.True(host.Players.All(p => p.Zone == ZoneId.Courtyard));

        // Either player's block counts
        for (var i = 0; i < 60 * 19 && host.Combat!.Lesson is { Step: LessonStep.Guard }; i++)
            RpgSimulation.Step(host, new Dictionary<int, RpgInputState> { [0] = new(BlockHeld: true, HotbarSelect: -1), [1] = new(BlockHeld: true, HotbarSelect: -1) }, Tick, [], minutesPerSecond: 0f);
        Send(host, guest);
        Assert.Equal(LessonStep.Dodge, guest.Combat!.Lesson!.Step);
    }

    [Fact]
    public void TheEveningAfterRoccoEndsOnTheRoofWithEveryoneHealedAndAwake()
    {
        foreach (var mode in new[] { MultiplayerMode.Solo, MultiplayerMode.Host })
        {
            var state = WednesdayMorning(mode);
            CaseBoard.CompleteMilestone(state, MilestoneId.EarlyBullyBeatdown, 0);
            SceneDirector.Start(state, SceneId.NineSeconds, 0);
            Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null), $"stuck in {state.Scene?.Id} at beat {state.Scene?.Beat}");
            Assert.True(StoryPlan.Played(state, SceneId.IcePack));
            Assert.Equal("18:00", state.Clock.FormatTime());
            var roof = WillowCreekWorld.GetZone(ZoneId.Rooftop);
            foreach (var p in state.Players.Where(p => p.IsConnected))
            {
                Assert.Equal((ZoneId.Rooftop, p.MaxHp), (p.Zone, p.Hp));
                Assert.False(ZoneCollision.FeetBlocked(roof, p.WorldX, p.WorldY, ZoneCollision.GetColliders(roof, state)));
            }
            Assert.NotEqual(ZoneId.Rooftop, Find(state, NpcId.Rocco).Zone);
        }
    }

    [Fact]
    public void ASaveAlreadyPastRoccoNeverGoesBackForLunch()
    {
        var state = TuesdayMorning();
        CaseBoard.CompleteMilestone(state, MilestoneId.EarlyBullyBeatdown, 0);
        state.SceneDays.Clear();
        Assert.False(StoryPlan.LunchIsDue(state) || StoryPlan.BandPracticeIsDue(state));
        TalkTo(state, NpcId.Danny);
        Assert.Equal(SceneId.TrainWithDanny, state.Scene?.Id);
    }

    [Fact]
    public void NobodyInTheseScenesStandsInsideTheFurniture()
    {
        foreach (var id in new[] { SceneId.BleachersLunch, SceneId.BandPractice, SceneId.RoccoShakedown, SceneId.NineSeconds, SceneId.IcePack })
        {
            var state = WednesdayMorning(MultiplayerMode.Host);
            SceneDirector.Start(state, id, 0);
            Step(state, Idle);
            var zone = WillowCreekWorld.GetZone(state.LocalPlayer.Zone);
            var props = PropLayout.For(zone, state).SelectMany(p => p.Colliders).ToList();
            foreach (var who in state.Scene!.Actors.Where(a => a.Look.Sheet is not (CastSheet.SetPiece or CastSheet.Unseen)).Select(a => (a.Key, a.X, a.Y)).Concat(state.Players.Select(p => (Key: p.Name, X: p.WorldX, Y: p.WorldY))))
                Assert.False(ZoneCollision.FeetBlocked(zone, who.X, who.Y, props), $"{id}: {who}");
        }
    }

    private static RpgInputState Obedient(GameState state, LessonStep step)
    {
        var (player, rocco) = (state.LocalPlayer, state.Combat!.Enemies[0]);
        var near = MathF.Abs(rocco.WorldX - player.WorldX) < 1f;
        return step switch
        {
            LessonStep.Guard => new(BlockHeld: rocco.AiState is EnemyAiState.Windup or EnemyAiState.Dash, HotbarSelect: -1),
            LessonStep.Dodge => new(Left: true, DodgePressed: rocco is { AiState: EnemyAiState.Windup, StateTimer: < 0.12f }, HotbarSelect: -1),
            LessonStep.Strike => new(Right: !near && rocco.WorldX > player.WorldX, Left: !near && rocco.WorldX < player.WorldX, Up: rocco.WorldY < player.WorldY - 0.3f, Down: rocco.WorldY > player.WorldY + 0.3f, LightAttackPressed: near, HotbarSelect: -1),
            _ => throw new ArgumentOutOfRangeException(nameof(step), step, null)
        };
    }

    private static void AssertFreshFight(GameState state)
    {
        var rocco = state.Combat!.Enemies[0];
        Assert.True(state.Combat.Active);
        Assert.Equal((rocco.MaxHp, state.LocalPlayer.MaxHp), (rocco.Hp, state.LocalPlayer.Hp));
    }

    private static GameState InTheLesson()
    {
        var state = WednesdayMorning();
        SceneDirector.Start(state, SceneId.RoccoShakedown, 0);
        Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null));
        Assert.Equal(LessonStep.Guard, state.Combat!.Lesson!.Step);
        return state;
    }

    private static GameState WednesdayMorning(MultiplayerMode mode = MultiplayerMode.Solo)
    {
        var state = TuesdayMorning(mode);
        (state.SceneDays[SceneId.BleachersLunch], state.SceneDays[SceneId.BandPractice], state.Clock.DayNumber) = (2, 2, 3);
        RpgSimulation.RefreshNpcSchedules(state);
        return state;
    }

    private static GameState TuesdayMorning(MultiplayerMode mode = MultiplayerMode.Solo)
    {
        var state = RpgSimulation.CreateNewCampaign(mode, "Sam", "Jules");
        foreach (var id in new[] { MilestoneId.TransferArrival, MilestoneId.HandlerBriefing, MilestoneId.CaughtCheating, MilestoneId.CoverForSidekick })
        {
            foreach (var clue in CaseBoard.GetMilestone(state.CaseBoard, id)!.RequiredClues) CaseBoard.AddClue(state, clue, "Clue", "For the board", ZoneId.ClassroomsHallway, 0);
            CaseBoard.CompleteMilestone(state, id, 0);
        }
        CaseBoard.AddClue(state, "locker_whisper", "Locker", "Danny tip", ZoneId.ClassroomsHallway, 0);
        state.SceneDays[SceneId.FirstNight] = 1;
        (state.Sidekick.Recruited, state.Sidekick.Following) = (true, mode == MultiplayerMode.Solo);
        (state.Clock.DayNumber, state.Clock.MinuteOfDay) = (2, 7 * 60);
        state.ActiveDialogueByPlayer.Clear();
        RpgSimulation.RefreshNpcSchedules(state);
        return state;
    }

    private static NpcState Find(GameState state, NpcId id) => state.Npcs.First(n => n.Id == id);

    private static void PlayOut(GameState state, SceneId id)
    {
        Assert.Equal(id, state.Scene?.Id);
        Assert.True(new ScenePlayer(state).PlayScene(id), $"{id}: stuck at beat {state.Scene?.Beat}");
    }

    private static void TalkTo(GameState state, NpcId id)
    {
        state.ActiveDialogueByPlayer.Clear();
        RpgSimulation.RefreshNpcSchedules(state);
        var npc = Find(state, id);
        var at = id == NpcId.Danny && state.Sidekick.Following ? (state.Sidekick.Zone, state.Sidekick.WorldX, state.Sidekick.WorldY) : (npc.Zone, npc.WorldX, npc.WorldY);
        var player = state.LocalPlayer;
        (player.Zone, player.WorldX, player.WorldY, player.Facing) = (at.Zone, at.WorldX, at.WorldY + 0.8f, Direction.N);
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
