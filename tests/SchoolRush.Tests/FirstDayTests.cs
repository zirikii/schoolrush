using System.Text.Json.Nodes;
using SchoolRush.Core;

namespace SchoolRush.Tests;

/// <summary>The pop quiz, Danny at the lockers, the first night, and what waits until the morning after.</summary>
public sealed class FirstDayTests
{
    private static readonly RpgInputState Idle = new(HotbarSelect: -1);
    private static readonly int[] RightAnswers = [1, 2, 0];

    [Fact]
    public void MondayGoesFromTheQuizToTuesdayMorning()
    {
        var state = AfterTheBriefing();
        TalkTo(state, NpcId.MsMercer);
        Assert.Equal(SceneId.PopQuiz, state.Scene!.Id);
        Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null), $"stuck in {state.Scene?.Id} at beat {state.Scene?.Beat}");
        Assert.Equal((1, "11:30"), (state.Clock.DayNumber, state.Clock.FormatTime()));
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.CoverForSidekick));
        Assert.True(state.Sidekick is { Recruited: true, Following: true });
        Assert.Equal("First Night", StoryPlan.Next(state).Title);

        GoToBed(state);
        Assert.Equal(SceneId.FirstNight, state.Scene!.Id);
        Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null), $"stuck at beat {state.Scene?.Beat}");
        Assert.Equal((2, "07:00"), (state.Clock.DayNumber, state.Clock.FormatTime()));
        Assert.Equal(ZoneId.DormRoom, state.LocalPlayer.Zone);
        Assert.False(StoryPlan.FirstNightIsDue(state));
        Assert.Equal(NpcId.Danny, StoryPlan.Next(state).Who);
    }

    [Fact]
    public void SittingDownForClassOnTheFirstMorningIsTheStoryQuiz()
    {
        var state = AfterTheBriefing();
        (state.LocalPlayer.Zone, state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (ZoneId.ClassroomsHallway, 7.7f, 5.2f);
        Assert.Equal(PropKind.HomeroomDesk, PropLayout.For(WillowCreekWorld.GetZone(ZoneId.ClassroomsHallway), state).First(p => p.Id == RpgSimulation.FindNearbyInteractable(state, 0)?.PropId).Kind);
        RpgSimulation.Interact(state, 0, []);
        Assert.Equal(SceneId.PopQuiz, state.Scene?.Id);
        Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null));
    }

    [Fact]
    public void AnyScorePassesTheQuizAndTheGradeFollowsTheAnswers()
    {
        foreach (var right in Enumerable.Range(0, 4))
        {
            var state = AfterTheBriefing();
            SceneDirector.Start(state, SceneId.PopQuiz, 0);
            var player = new ScenePlayer(state) { Pick = Answering(approach: 0, right) };
            Assert.True(player.PlayScene(SceneId.PopQuiz));
            Assert.Equal(SchoolLifeSystems.GradeFor(right), state.SchoolLife.LastGrade);
            Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.CaughtCheating));
            Assert.Equal(right == 3, player.Lines.Any(l => l.CurrentText.StartsWith("Three out of three", StringComparison.Ordinal)));
        }
    }

    [Fact]
    public void ACarefulPeekIsNeverSeenAndACarelessOneOnlyCostsSuspicion()
    {
        foreach (var careless in new[] { false, true })
        {
            var state = AfterTheBriefing();
            SceneDirector.Start(state, SceneId.PopQuiz, 0);
            var highest = 0f;
            var player = new ScenePlayer(state) { Pick = Answering(approach: 1, right: 3), Careless = careless };
            Assert.True(player.PlayUntil(s =>
            {
                highest = Math.Max(highest, s.Suspicion);
                return s.Scene?.Id != SceneId.PopQuiz;
            }), $"careless {careless}: stuck at beat {state.Scene?.Beat}");
            Assert.Equal(careless, state.WorldFlags.Contains("quiz_peek_caught"));
            Assert.Equal(careless, highest > 0f);
            Assert.True(highest <= SceneStage.SafeSuspicion, $"{highest}");
            Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.CaughtCheating));
        }
    }

    [Fact]
    public void AnyoneCanFinishPeekingHoweverLongTheyWait()
    {
        var state = AfterTheBriefing();
        SceneDirector.Start(state, SceneId.PopQuiz, 0);
        Assert.True(new ScenePlayer(state) { Pick = _ => 1 }.PlayUntil(s => s.Scene!.GoalProgress != null));
        for (var i = 0; i < 60 * 60; i++) Step(state, Idle);
        Assert.Equal(0f, state.Suspicion);
        for (var i = 0; i < 60 * 60; i++) Step(state, Idle with { Down = true });
        Assert.True(state.Suspicion <= SceneStage.SafeSuspicion);
        Assert.True(new ScenePlayer(state) { Pick = _ => 1 }.PlayScene(SceneId.PopQuiz));
    }

    [Fact]
    public void WhatYouDoForDannyDecidesHowMuchHeLikesYou()
    {
        var liking = Enumerable.Range(0, 3).Select(pick =>
        {
            var state = AfterTheBriefing();
            var before = Friendship(state);
            SceneDirector.Start(state, SceneId.TakeTheHeat, 0);
            Assert.True(new ScenePlayer(state) { Pick = _ => pick }.PlayScene(SceneId.TakeTheHeat));
            Assert.True(state.Sidekick.Recruited);
            Assert.True(CaseBoard.HasClue(state.CaseBoard, "locker_whisper"));
            return Friendship(state) - before;
        }).ToList();
        Assert.True(liking[0] > liking[2] && liking[2] > liking[1] && liking[1] > 0, string.Join(", ", liking));

        static int Friendship(GameState state) => state.Npcs.First(n => n.Id == NpcId.Danny).FriendshipPoints;
    }

    [Fact]
    public void BeingHomeInTheEveningStartsTheFirstNight()
    {
        var state = AfterTheLockers();
        PutInDorm(state, 0);
        state.Clock.MinuteOfDay = StoryPlan.EveningHour * 60 - 1;
        Step(state, Idle);
        Assert.True(state.Scene == null);
        state.Clock.MinuteOfDay = StoryPlan.EveningHour * 60;
        Step(state, Idle);
        Assert.Equal(SceneId.FirstNight, state.Scene?.Id);
    }

    [Fact]
    public void ClosingALineNextToTheWindowDoesNotAlsoLookOutOfIt()
    {
        var state = AfterTheLockers();
        GoToBed(state);
        var player = new ScenePlayer(state);
        Assert.True(player.PlayUntil(s => RpgSimulation.GetDialogue(s, 0)?.CurrentText.Contains("band poster", StringComparison.Ordinal) == true));
        (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (8f, 2.8f);
        Assert.True(player.PlayUntil(s => RpgSimulation.GetDialogue(s, 0)?.CurrentText.Contains("band poster", StringComparison.Ordinal) != true));
        Assert.True(SceneDirector.Prompt(state, 0) != null, "the window should be in reach, still waiting for its own press");
        Step(state, Idle);
        Assert.NotEmpty(SceneDirector.TalkTargets(state));
        Assert.True(player.PlayUntil(s => s.Scene == null));
    }

    [Fact]
    public void TappingOnThroughTheLastLineDoesNotSleepThroughTuesday()
    {
        var state = AfterTheLockers();
        GoToBed(state);
        Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null));
        for (var i = 0; i < 120; i++) Step(state, Idle with { InteractPressed = i % 12 == 0 });
        Assert.Equal(2, state.Clock.DayNumber);
    }

    [Fact]
    public void StayingOutPastMidnightDoesNotLoseTheFirstNight()
    {
        var state = AfterTheLockers();
        state.Clock.DayNumber++;
        state.Clock.MinuteOfDay = 9 * 60;
        TalkTo(state, NpcId.Rocco, ZoneId.Courtyard);
        Assert.False(state.Combat is { Active: true });

        GoToBed(state);
        Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null));
        Assert.Equal((3, "07:00"), (state.Clock.DayNumber, state.Clock.FormatTime()));
        Assert.True(StoryPlan.LunchIsDue(state));
    }

    [Fact]
    public void BigMomentsWaitForTheNextDayAndThenForAsLongAsYouLike()
    {
        foreach (var (done, next) in new[]
        {
            (MilestoneId.TrainAndLevelUp, MilestoneId.RooftopShowdown),
            (MilestoneId.GangLeaderLead, MilestoneId.SchoolFairFinale)
        })
        {
            var state = RpgSimulation.CreateNewCampaign();
            state.Clock.DayNumber = 3;
            CompleteUpTo(state, done);
            Assert.True(StoryPlan.WaitsForTomorrow(state, next));
            Assert.False(StoryPlan.IsReady(state, next));
            Assert.Equal(ZoneId.DormRoom, StoryPlan.Next(state).Zone);

            RpgSimulation.Sleep(state, 0, []);
            Assert.True(StoryPlan.IsReady(state, next));
            state.Clock.DayNumber += 40;
            Assert.True(StoryPlan.IsReady(state, next));
            Assert.Equal(CaseBoard.ActiveMilestone(state.CaseBoard).TargetZone, StoryPlan.Next(state).Zone);
        }
    }

    [Fact]
    public void OlderSavesCarryOnFromWhereTheyWere()
    {
        foreach (var done in Enum.GetValues<MilestoneId>())
        {
            var state = RpgSimulation.CreateNewCampaign();
            CompleteUpTo(state, done);
            var json = JsonNode.Parse(SaveSystem.Serialize(state))!.AsObject();
            Assert.True(json.Remove("sceneDays"));
            var loaded = SaveSystem.Deserialize(json.ToJsonString())!;
            Assert.Empty(loaded.SceneDays);
            Assert.Equal(done == MilestoneId.CoverForSidekick, StoryPlan.FirstNightIsDue(loaded));

            var next = CaseBoard.ActiveMilestone(loaded.CaseBoard).Id;
            if (done == MilestoneId.SchoolFairFinale) continue;
            PutInDorm(loaded, 0);
            if (StoryPlan.FirstNightIsDue(loaded))
            {
                GoToBed(loaded);
                Assert.True(new ScenePlayer(loaded).PlayUntil(s => s.Scene == null));
                foreach (var id in new[] { SceneId.BleachersLunch, SceneId.BandPractice })
                {
                    SceneDirector.Start(loaded, id, 0);
                    Assert.True(new ScenePlayer(loaded).PlayUntil(s => s.Scene == null));
                }
                RpgSimulation.Sleep(loaded, 0, []);
            }
            else RpgSimulation.Sleep(loaded, 0, []);
            if (done == MilestoneId.RooftopShowdown) Assert.True(StoryPlan.LeadsAreDue(loaded));
            else Assert.True(StoryPlan.IsReady(loaded, next), $"{next}");
        }
    }

    [Fact]
    public void TheClassroomHasASeatForEveryPlayerAndNoTwoPeopleShareOne()
    {
        foreach (var mode in new[] { MultiplayerMode.Solo, MultiplayerMode.Host })
        {
            var state = AfterTheBriefing(mode);
            SceneDirector.Start(state, SceneId.PopQuiz, 0);
            Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene!.PlayersSeated));
            var players = state.Players.Where(p => p.IsConnected).Select(p => (p.WorldX, p.WorldY)).ToList();
            var seats = players.Concat(WillowCreekWorld.SeatedClassmates(ZoneId.ClassroomsHallway, state).Select(c => (c.WorldX, c.WorldY)))
                .Concat(state.Scene!.Actors.Where(a => a.Seated).Select(a => (WorldX: a.X, WorldY: a.Y))).ToList();
            for (var i = 0; i < seats.Count; i++)
                for (var j = i + 1; j < seats.Count; j++)
                    Assert.True(MathF.Abs(seats[i].WorldX - seats[j].WorldX) + MathF.Abs(seats[i].WorldY - seats[j].WorldY) > 0.9f, $"{mode}: two people at {seats[i]}");
            Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null), $"{mode}: stuck in {state.Scene?.Id} at beat {state.Scene?.Beat}");
            var hallway = WillowCreekWorld.GetZone(ZoneId.ClassroomsHallway);
            foreach (var p in state.Players.Where(p => p.IsConnected))
                Assert.False(ZoneCollision.FeetBlocked(hallway, p.WorldX, p.WorldY, ZoneCollision.GetColliders(hallway, state)));
        }
    }

    [Fact]
    public void InCoopEitherPlayerCanGoToBedAndTheGuestSeesTheSameNight()
    {
        var host = AfterTheLockers(MultiplayerMode.Host);
        GoToBed(host, playerId: 1);
        Assert.Equal((SceneId.FirstNight, 1), (host.Scene!.Id, host.Scene.LeaderId));
        var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");
        var player = new ScenePlayer(host);
        while (host.Scene != null && player.Seconds < 180f)
        {
            for (var i = 0; i < 30 && host.Scene != null; i++) player.Tick();
            Send(host, guest);
            Assert.Equal(StoryPlan.Next(host), StoryPlan.Next(guest));
        }
        Assert.True(host.Scene == null);
        Assert.True(host.Players.All(p => p.Zone == ZoneId.DormRoom));
        Assert.True(StoryPlan.Played(guest, SceneId.FirstNight));
        Assert.False(host.Sidekick.Following);
    }

    [Fact]
    public void FurnitureInTheWayNeverTrapsAnyoneOnTheFirstNight()
    {
        var state = AfterTheLockers();
        foreach (var (x, y) in new[] { (7, 5), (8, 5), (9, 5), (7, 6), (9, 6), (7, 7), (8, 7), (9, 7) })
            state.DormDecor.Add(new DormPlacement { Id = $"wall_{x}_{y}", Kind = PropKind.PunchingBag, TileX = x, TileY = y });
        GoToBed(state);
        Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null), $"stuck at beat {state.Scene?.Beat}");
        Assert.Equal((2, "07:00"), (state.Clock.DayNumber, state.Clock.FormatTime()));
    }

    private static Func<DialogueState, int> Answering(int approach, int right)
    {
        var asked = -1;
        DialogueState? last = null;
        return line =>
        {
            if (!ReferenceEquals(line, last)) (asked, last) = (asked + 1, line);
            if (asked == 0) return approach;
            var question = asked - 1;
            return question < right ? RightAnswers[question] : (RightAnswers[question] + 1) % 3;
        };
    }

    private static void CompleteUpTo(GameState state, MilestoneId last)
    {
        foreach (var id in Enum.GetValues<MilestoneId>())
        {
            FindWhatItNeeds(id);
            CaseBoard.CompleteMilestone(state, id, 0);
            Assert.True(CaseBoard.IsCompleted(state.CaseBoard, id), $"{id}");
            if (id != last) continue;
            if (id != MilestoneId.SchoolFairFinale) FindWhatItNeeds(id + 1);
            return;
        }

        void FindWhatItNeeds(MilestoneId id)
        {
            var node = CaseBoard.GetMilestone(state.CaseBoard, id)!;
            foreach (var clue in node.RequiredClues) CaseBoard.AddClue(state, clue, "Clue", "For the board", node.TargetZone, 0);
            while (SkillSystem.GetLevel(state, SkillId.Combat) < 2) SkillSystem.AwardXp(state, SkillId.Combat, 10);
            while (SkillSystem.GetLevel(state, SkillId.Investigation) < 2) SkillSystem.AwardXp(state, SkillId.Investigation, 10);
        }
    }

    private static GameState AfterTheBriefing(MultiplayerMode mode = MultiplayerMode.Solo)
    {
        var state = RpgSimulation.CreateNewCampaign(mode, "Sam", "Jules");
        CompleteUpTo(state, MilestoneId.HandlerBriefing);
        state.ActiveDialogueByPlayer.Clear();
        return state;
    }

    private static GameState AfterTheLockers(MultiplayerMode mode = MultiplayerMode.Solo)
    {
        var state = AfterTheBriefing(mode);
        SceneDirector.Start(state, SceneId.PopQuiz, 0);
        Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null));
        return state;
    }

    private static void TalkTo(GameState state, NpcId id, ZoneId? zone = null)
    {
        state.ActiveDialogueByPlayer.Clear();
        RpgSimulation.RefreshNpcSchedules(state);
        var npc = state.Npcs.First(n => n.Id == id);
        if (zone != null) Assert.Equal(zone, npc.Zone);
        var player = state.LocalPlayer;
        (player.Zone, player.WorldX, player.WorldY, player.Facing) = (npc.Zone, npc.WorldX, npc.WorldY + 0.8f, Direction.N);
        RpgSimulation.Interact(state, 0, []);
    }

    private static void PutInDorm(GameState state, int playerId)
    {
        var dorm = WillowCreekWorld.GetZone(ZoneId.DormRoom);
        var player = state.GetPlayer(playerId);
        (player.Zone, player.WorldX, player.WorldY) = (ZoneId.DormRoom, dorm.DefaultSpawnX, dorm.DefaultSpawnY);
    }

    private static void GoToBed(GameState state, int playerId = 0)
    {
        state.ActiveDialogueByPlayer.Clear();
        PutInDorm(state, playerId);
        var dorm = WillowCreekWorld.GetZone(ZoneId.DormRoom);
        var bed = PropLayout.For(dorm, state).First(p => p.Id == "dorm_bed");
        var player = state.GetPlayer(playerId);
        (player.WorldX, player.WorldY) = ZoneCollision.NearestFree(dorm, bed.CenterX, bed.CenterY, ZoneCollision.GetColliders(dorm, state));
        RpgSimulation.Interact(state, playerId, []);
    }

    private static void Send(GameState host, GameState guest)
    {
        var json = Protocol.Encode(new NetMessage { Type = "state_snapshot", Snapshot = RpgSnapshot.Pack(host) });
        Protocol.Decode(json)!.Snapshot!.ApplyToGuest(guest);
    }

    private static void Step(GameState state, RpgInputState input) =>
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = input }, ScenePlayer.TickSeconds, []);
}
