using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

/// <summary>The heart events, the pin and the question: when they are offered, what they change, and where everyone goes afterwards.</summary>
public class RomanceEventTests
{
    private const float Dt = 1f / 30f;
    private static readonly RpgInputState Nothing = new(HotbarSelect: -1);
    private static readonly RpgInputState Interact = new(InteractPressed: true, HotbarSelect: -1);

    /// <summary>A weekday with nothing going on in the story.</summary>
    private static GameState Quiet(int hour = 9, MultiplayerMode mode = MultiplayerMode.Solo)
    {
        var state = RpgSimulation.CreateNewCampaign(mode, "Sam", "Jules");
        state.Scene = null;
        foreach (var done in new[] { MilestoneId.TransferArrival, MilestoneId.HandlerBriefing, MilestoneId.CaughtCheating }) CaseBoard.GetMilestone(state.CaseBoard, done)!.Completed = true;
        (state.Clock.DayNumber, state.Clock.DayOfWeek, state.Clock.Week, state.Clock.MinuteOfDay) = (9, DayOfWeekId.Tue, 2, hour * 60);
        RpgSimulation.RefreshNpcSchedules(state);
        return state;
    }

    private static GameState With(NpcId id, int hearts, int hour = 9)
    {
        var state = Quiet(hour);
        RomanceSystem.SetHearts(state, 0, id, hearts);
        RomancePresets.Visit(state, id);
        return state;
    }

    private static List<SimSoundEvent> Step(GameState state, RpgInputState keys)
    {
        var events = new List<SimSoundEvent>();
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = keys }, Dt, events);
        return events;
    }

    private static List<string> Talk(GameState state)
    {
        state.ActiveDialogueByPlayer.Clear();
        Step(state, Nothing);
        Step(state, Interact);
        return RpgSimulation.GetDialogue(state, 0)?.Choices ?? [];
    }

    private static void Answer(GameState state, string starts)
    {
        var choices = RpgSimulation.GetDialogue(state, 0)!.Choices;
        var index = choices.FindIndex(c => c.StartsWith(starts, StringComparison.Ordinal));
        Assert.True(index >= 0, $"\"{starts}\" is not one of: {string.Join(" | ", choices)}");
        Step(state, Nothing with { HotbarSelect = index });
    }

    [Fact]
    public void EveryCandidateHasAllFourEventsAndEachItsOwnScene()
    {
        foreach (var id in RomanceSystem.Candidates)
        {
            Assert.Equal([2, 5, 8, 10], RomanceEvents.All.Where(e => e.With == id).Select(e => e.Hearts));
            foreach (var hearts in RomanceEvents.Hearts) Assert.Equal(id, SceneCast.Get(SceneCast.KeyOf(Quiet(), RomanceEvents.For(id, hearts).With)).Npc);
        }
        Assert.Equal(16, RomanceEvents.All.Select(e => e.Scene).Distinct().Count());
        Assert.Equal(16, RomanceEvents.All.Select(e => e.Title).Distinct().Count());
        foreach (var heart in RomanceEvents.All) Assert.True(heart.Invitation.Length <= DialogueLayout.ChoiceChars, heart.Invitation);
    }

    /// <summary>The whole way up with ordinary key presses: talking, presents, the scenes and the pin, and never a cheat.</summary>
    [Fact]
    public void OrdinaryPlayReachesTenHeartsWithEverybodyFromTheFirstWeek()
    {
        foreach (var id in RomanceSystem.Candidates)
        {
            var state = Quiet();
            var seen = new List<SceneId>();
            var present = RomanceCatalog.LovedBy(id)[0];
            for (var day = 0; day < 80 && !seen.Contains(RomanceEvents.For(id, 10).Scene); day++)
            {
                (state.Clock.MinuteOfDay, state.Suspicion) = (9 * 60, 0f);
                RpgSimulation.RefreshNpcSchedules(state);
                state.Inventory.Clear();
                SchoolLifeSystems.AddInventoryItem(state, present, present, "", 1, false);
                if (RomanceSystem.Hearts(state, 0, id) >= 8 && !RomanceSystem.IsPartner(state, 0, id))
                {
                    state.Money = 500;
                    Assert.True(SchoolLifeSystems.TryBuyBlackMarketItem(state, 0, RomanceSystem.ConfessionItemId, out var why), why);
                }
                for (var talks = 0; talks < 4; talks++)
                {
                    if (!RomancePresets.CanVisit(state, id)) break;
                    RomancePresets.Visit(state, id);
                    var choices = Talk(state);
                    if (choices.Count == 0) break;
                    if (RomanceEvents.IsWaiting(state, 0, id)) Step(state, Nothing with { HotbarSelect = 0 });
                    else if (choices.Any(c => c.StartsWith("Give the", StringComparison.Ordinal))) Answer(state, "Give the");
                    else if (RomanceSystem.CanGiveGift(state, 0, id))
                    {
                        Answer(state, "Give a present");
                        Step(state, Nothing with { HotbarSelect = 0 });
                    }
                    else break;
                    if (state.Scene is not { } scene) continue;
                    seen.Add(scene.Id);
                    Assert.True(new ScenePlayer(state).PlayScene(scene.Id), $"{scene.Id} got stuck");
                }
                state.Scene = null;
                state.ActiveDialogueByPlayer.Clear();
                state.Clock.SleepToMorning();
                SchoolLifeSystems.ResetForNewDay(state);
            }
            Assert.Equal(RomanceEvents.All.Where(e => e.With == id).Select(e => e.Scene), seen);
            Assert.Equal((10, true), (RomanceSystem.Hearts(state, 0, id), RomanceSystem.IsPartner(state, 0, id)));
            Assert.False(state.WorldFlags.Contains("act1_complete"), "nobody has to finish the story first");
        }
    }

    [Fact]
    public void NothingHeldUpToThePictureHidesTheTwoOfThem()
    {
        foreach (var heart in RomanceEvents.All.Where(e => e.Hearts is 5 or 8))
        {
            var state = Quiet();
            RomancePresets.PlayEvent(state, heart);
            var player = new ScenePlayer(state);
            Assert.True(player.PlayUntil(s => s.Scene is not { Photo: ScenePhoto.None }), $"{heart.Scene} got stuck");
            Assert.True(state.Scene != null, $"{heart.Scene} never held anything up");
            var card = SceneLayout.PhotoClearOf(state);
            var them = state.Scene!.Actors.Single(a => a.Npc == heart.With);
            foreach (var (x, y) in new[] { (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY), (them.X, them.Y) })
                Assert.False(card.Overlaps(WorldCamera.OnScreen(state, WorldGeometry.ActorRect(x, y))), $"{heart.Scene} hides somebody behind the {state.Scene.Photo}");
        }
    }

    [Fact]
    public void TheBadgeIsWhatOpensTheSixthHeart()
    {
        foreach (var id in RomanceSystem.Candidates)
        {
            var state = With(id, 5);
            SchoolLifeSystems.AddFriendship(state, id, 500);
            Assert.Equal((5, false), (RomanceSystem.Hearts(state, 0, id), RomanceSystem.KnowsTheBadge(state, 0, id)));
            Assert.True(RomanceEvents.IsWaiting(state, 0, id));

            var invitation = RomanceEvents.For(id, 5).Invitation;
            Assert.Equal(invitation, Talk(state)[0]);
            Answer(state, invitation);
            Assert.Equal(RomanceEvents.For(id, 5).Scene, state.Scene!.Id);

            var player = new ScenePlayer(state);
            var photographed = false;
            Assert.True(player.PlayUntil(s =>
            {
                photographed |= s.Scene?.Photo == ScenePhoto.Badge;
                return s.Scene == null;
            }), $"{id} got stuck");
            Assert.True(photographed, $"{id} never saw the badge");
            Assert.True(RomanceSystem.KnowsTheBadge(state, 0, id));
            Assert.True(RomanceEvents.Next(state, 0, id) == null, "it only happens once");
            Assert.Contains("Detective", player.Lines.Select(l => l.Role));

            SchoolLifeSystems.AddFriendship(state, id, 500);
            Assert.Equal(8, RomanceSystem.Hearts(state, 0, id));
        }
    }

    [Fact]
    public void SkippingASceneStillShowsTheBadge()
    {
        var state = With(NpcId.Clara, 5);
        Assert.True(RomanceEvents.Begin(state, 0, NpcId.Clara));
        for (var i = 0; i < 20 && state.Scene != null; i++) Step(state, SceneDirector.Question(state) != null ? Nothing with { HotbarSelect = 1 } : Nothing with { SkipPressed = true });
        for (var i = 0; i < 60 && state.Scene != null; i++) Step(state, i % 2 == 0 ? Nothing with { HotbarSelect = 1 } : Nothing with { SkipPressed = true });
        Assert.True(state.Scene == null);
        Assert.True(RomanceSystem.KnowsTheBadge(state, 0, NpcId.Clara));
        Assert.Equal([2, 5], RomanceSystem.Of(state, 0, NpcId.Clara).SeenEvents.Order());
    }

    [Fact]
    public void APinAsksOneQuestionAndAllFourCanSayYes()
    {
        var state = Quiet();
        foreach (var id in RomanceSystem.Candidates) RomanceSystem.SetHearts(state, 0, id, 8);
        SchoolLifeSystems.AddInventoryItem(state, RomanceSystem.ConfessionItemId, "pin", "", 4, false);
        for (var i = 0; i < RomanceSystem.Candidates.Count; i++)
        {
            var id = RomanceSystem.Candidates[i];
            RomancePresets.Visit(state, id);
            Assert.Equal("Give the Willow Pressed-Blossom Pin", Talk(state)[2]);
            Answer(state, "Give the");
            Assert.Equal(RomanceEvents.For(id, 8).Scene, state.Scene!.Id);
            Assert.Equal(3 - i, BlossomPins.InTheBag(state));

            var player = new ScenePlayer(state);
            Assert.True(player.PlayScene(state.Scene.Id));
            Assert.Contains(SimSoundEvent.RomanceConfess, player.Events);
            Assert.Equal(i + 1, state.Romance.Players[0].PartnerOrder.Count);
            // Whoever is asked later knows about the others, and says so kindly.
            Assert.Equal(i > 0, player.Lines.Any(l => l.CurrentText.Contains("others", StringComparison.Ordinal) || l.CurrentText.Contains("not the only one", StringComparison.Ordinal)));
            foreach (var other in RomanceSystem.Candidates) Assert.Equal(8, RomanceSystem.Hearts(state, 0, other));
            Assert.False(Talk(state).Any(c => c.StartsWith("Give the", StringComparison.Ordinal)));
        }
        Assert.Equal(RomanceSystem.Candidates, state.Romance.Players[0].PartnerOrder);
        Assert.False(BlossomPins.IsNeeded(state));
    }

    [Fact]
    public void WithoutAPinTheTalkSaysWhereToFindOne()
    {
        var state = With(NpcId.MrPembrook, 8);
        Assert.Contains("Tell them how you feel (takes a blossom pin)", Talk(state));
        Answer(state, "Tell them");
        var help = RpgSimulation.GetDialogue(state, 0)!.CurrentText;
        Assert.True(help.Contains("Tessa", StringComparison.Ordinal) && help.Contains("$180", StringComparison.Ordinal) && help.Contains("crate", StringComparison.Ordinal), help);
        Assert.True(DialogueLayout.Wrap(help, DialogueLayout.TextChars).Count <= 4, help);
        Assert.True(state.Scene == null);

        // The question waits for the badge.
        RomanceSystem.SetHearts(state, 0, NpcId.MrPembrook, 7);
        Assert.False(Talk(state).Any(c => c.StartsWith("Tell them", StringComparison.Ordinal)));
    }

    [Fact]
    public void TessaStocksPinsFromTheFirstDayUntilNobodyIsLeftToAsk()
    {
        var state = Quiet();
        state.Money = 5000;
        bool OnTheShelf() => SchoolLifeSystems.OnTheShelf(state, BlackMarketCategory.SnacksAndGifts).Any(i => i.ItemId == RomanceSystem.ConfessionItemId);
        for (var pin = 0; pin < 4; pin++)
        {
            Assert.True(OnTheShelf());
            Assert.True(SchoolLifeSystems.TryBuyBlackMarketItem(state, 0, RomanceSystem.ConfessionItemId, out _));
        }
        Assert.Equal(4, BlossomPins.InTheBag(state));
        Assert.False(OnTheShelf(), "a pin each is enough");
        var money = state.Money;
        Assert.False(SchoolLifeSystems.TryBuyBlackMarketItem(state, 0, RomanceSystem.ConfessionItemId, out _));
        Assert.Equal(money, state.Money);

        state.Inventory.Clear();
        foreach (var id in RomanceSystem.Candidates) RomanceSystem.SetPartner(state, 0, id, true);
        state.Romance.Players[1].PartnerOrder = [];
        Assert.False(OnTheShelf() && state.Players.Count == 1, "everybody has said yes");
        if (state.Players.Count == 1) Assert.False(BlossomPins.IsPressOut(state));

        RomanceSystem.StepBackToFriends(state, 0, NpcId.Julian);
        Assert.True(OnTheShelf(), "it can be asked again");
    }

    [Fact]
    public void ThePressAtTheGardenCrateMakesOneFromTwoFlowers()
    {
        var state = Quiet();
        (state.Money, state.LocalPlayer.Zone) = (100, ZoneId.SchoolGarden);
        Assert.False(BlossomPins.IsPressOut(state));
        Assert.False(BlossomPins.Press(state));
        RomanceSystem.SetHearts(state, 0, NpcId.Julian, 8);
        Assert.True(BlossomPins.IsPressOut(state), "somebody has a use for it");

        void OpenCrate()
        {
            (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY, state.LocalPlayer.Facing) = (9.5f, 3.3f, Direction.N);
            Step(state, Nothing);
            Step(state, Interact);
        }
        OpenCrate();
        var talk = RpgSimulation.GetDialogue(state, 0)!;
        Assert.True(talk.CurrentText.Contains("Willow Chamomile", StringComparison.Ordinal) && talk.CurrentText.Contains("Moonlight Lavender", StringComparison.Ordinal), talk.CurrentText);
        Assert.True(DialogueLayout.Wrap(talk.CurrentText, DialogueLayout.TextChars).Count <= 4, talk.CurrentText);
        Assert.Equal(["Look the crate over", "Leave it"], talk.Choices);

        foreach (var flower in BlossomPins.Pressed) SchoolLifeSystems.AddInventoryItem(state, flower, flower, "", 1, false);
        state.ActiveDialogueByPlayer.Clear();
        OpenCrate();
        Step(state, Nothing);
        Answer(state, "Press a blossom pin");
        Assert.Equal((20, 1), (state.Money, BlossomPins.InTheBag(state)));
        Assert.False(state.Inventory.Any(i => BlossomPins.Pressed.Contains(i.ItemId) && i.Quantity > 0));
        Assert.Equal(RomanceSystem.ConfessionItemLabel, RpgSimulation.GetDialogue(state, 0)!.Speaker);
        Step(state, Interact);
        Assert.False(RpgSimulation.HasActiveDialogue(state, 0));
        Assert.False(BlossomPins.Press(state), "the flowers are used up");
    }

    [Fact]
    public void PartnersCanTalkAboutItAndPartKindly()
    {
        foreach (var id in RomanceSystem.Candidates)
        {
            var state = With(id, 10);
            RomanceSystem.Of(state, 0, id).SeenEvents.Add(10);
            Assert.Equal(4, Talk(state).Count);
            Answer(state, "Talk about");
            Step(state, Nothing);
            Answer(state, "\"I'm happy");
            Assert.Equal(RomanceCatalog.GladToHearIt(id), RpgSimulation.GetDialogue(state, 0)!.CurrentText);
            Talk(state);
            Answer(state, "Talk about");
            Step(state, Nothing);
            Answer(state, "\"Let's stay");
            Assert.Equal(RomanceCatalog.StillFriends(id), RpgSimulation.GetDialogue(state, 0)!.CurrentText);
            Assert.Equal((8, false), (RomanceSystem.Hearts(state, 0, id), RomanceSystem.IsPartner(state, 0, id)));
            foreach (var line in new[] { RomanceCatalog.AboutUs(id), RomanceCatalog.GladToHearIt(id), RomanceCatalog.StillFriends(id) })
                Assert.True(DialogueLayout.Wrap(line, DialogueLayout.TextChars).Count <= 4, line);
        }
    }

    [Fact]
    public void TheMenuNeverHasMoreAnswersThanNumberKeysAndNoneIsCutShort()
    {
        foreach (var id in RomanceSystem.Candidates)
            foreach (var hour in new[] { 9, 13, 18, 21 })
                for (var hearts = 0; hearts <= 10; hearts++)
                    foreach (var pins in new[] { 0, 2 })
                    {
                        var state = Quiet(hour);
                        RomanceSystem.SetHearts(state, 0, id, hearts);
                        if (pins > 0) SchoolLifeSystems.AddInventoryItem(state, RomanceSystem.ConfessionItemId, "pin", "", pins, false);
                        RomanceTalk.Open(state, 0, state.Npcs.First(n => n.Id == id));
                        var talk = RpgSimulation.GetDialogue(state, 0)!;
                        Assert.True(talk.Choices.Count is >= 3 and <= 5, string.Join(" | ", talk.Choices));
                        Assert.Equal("Goodbye", talk.Choices[^1]);
                        Assert.Equal(talk.Choices.Count, talk.Choices.Distinct().Count());
                        foreach (var choice in talk.Choices) Assert.True(choice.Length <= DialogueLayout.ChoiceChars, choice);
                        var highest = DialogueLayout.Choice(0, talk.Choices.Count);
                        Assert.True(highest.Y > 300, "the answers would cover the people talking");
                    }
    }

    [Fact]
    public void AnEveningSceneWaitsForAnotherDayOnceTheLightHasGone()
    {
        var state = With(NpcId.MrPembrook, 9, hour: 12);
        RomanceSystem.SetHearts(state, 0, NpcId.Julian, 10);
        var julian = state.Npcs.First(n => n.Id == NpcId.Julian);
        state.Clock.MinuteOfDay = 21 * 60;
        RpgSimulation.RefreshNpcSchedules(state);
        Assert.False(RomanceEvents.IsWaiting(state, 0, NpcId.Julian));
        Assert.False(RomanceEvents.Begin(state, 0, NpcId.Julian));
        RomanceTalk.Open(state, 0, julian);
        Step(state, Nothing);
        Answer(state, "\"Another day");
        Assert.True(state.Scene == null);
        Assert.True(RpgSimulation.HasActiveDialogue(state, 0));
        state.Clock.MinuteOfDay = 10 * 60;
        Assert.True(RomanceEvents.IsWaiting(state, 0, NpcId.Julian), "and tomorrow he is still waiting");
    }

    [Fact]
    public void TheStoryGoesFirst()
    {
        var state = RpgSimulation.CreateNewCampaign();
        state.Scene = null;
        foreach (var id in RomanceSystem.Candidates) RomanceSystem.SetHearts(state, 0, id, 2);
        foreach (var done in new[] { MilestoneId.TransferArrival, MilestoneId.HandlerBriefing }) CaseBoard.GetMilestone(state.CaseBoard, done)!.Completed = true;
        state.Clock.MinuteOfDay = 9 * 60;
        RpgSimulation.RefreshNpcSchedules(state);
        Assert.True(StoryPlan.IsWaitingToTalk(state, NpcId.MsMercer), "the pop quiz is next");
        Assert.False(RomanceEvents.IsWaiting(state, 0, NpcId.MsMercer));
        // The clue for the quiz is still missing, so she has time for a chat, and then everything on the menu has to work.
        RomancePresets.Visit(state, NpcId.MsMercer);
        Answer(state, Talk(state)[0]);
        Assert.Equal(SceneId.MercerRedInk, state.Scene!.Id);
        state.Scene = null;
        state.ActiveDialogueByPlayer.Clear();
        Assert.True(RomanceEvents.IsWaiting(state, 0, NpcId.Clara));
        SceneDirector.Start(state, SceneId.PopQuiz, 0);
        Assert.False(RomanceEvents.IsWaiting(state, 0, NpcId.Clara), "not in the middle of something else");
    }

    /// <summary>Nobody pops out of the picture when the talking stops. They walk to their day from where they stood.</summary>
    [Fact]
    public void AfterwardsTheyWalkBackToTheirDay()
    {
        foreach (var heart in RomanceEvents.All)
        {
            var state = Quiet(hour: 10);
            RomancePresets.PlayEvent(state, heart);
            var player = new ScenePlayer(state);
            (ZoneId Zone, float X, float Y)? last = null;
            Assert.True(player.PlayUntil(s =>
            {
                if (s.Scene == null) return true;
                last = s.Scene.Find(SceneCast.KeyOf(s, heart.With)) is { } actor ? (s.LocalPlayer.Zone, actor.X, actor.Y) : null;
                return false;
            }), $"{heart.Scene} got stuck");
            var npc = state.Npcs.First(n => n.Id == heart.With);
            if (last is { } spot)
            {
                Assert.Equal(spot.Zone, npc.Zone);
                Assert.True(CombatSystem.Hypot(npc.WorldX - spot.X, npc.WorldY - spot.Y) < 0.3f, $"{heart.Scene}: jumped from {spot} to {npc.WorldX},{npc.WorldY}");
            }
            var before = (npc.Zone, npc.WorldX, npc.WorldY);
            for (var t = 0f; t < NpcWalks.LongestWalk + 1f; t += Dt)
            {
                Step(state, Nothing);
                if (npc.Zone == before.Zone && npc.Zone == state.LocalPlayer.Zone) Assert.True(CombatSystem.Hypot(npc.WorldX - before.WorldX, npc.WorldY - before.WorldY) < 0.6f, $"{heart.Scene}: teleported at {t:0.0}s");
                before = (npc.Zone, npc.WorldX, npc.WorldY);
            }
            var home = WillowCreekWorld.ScheduledPlacement(heart.With, state);
            if (!state.Clock.IsCurfew) Assert.True(npc.Zone == home.Zone && CombatSystem.Hypot(npc.WorldX - home.X, npc.WorldY - home.Y) < 0.2f, $"{heart.Scene}: never got home");
        }
    }

    [Fact]
    public void ThePlaytestMenuPlaysEveryEventAtAnyHour()
    {
        foreach (var heart in RomanceEvents.All)
        {
            foreach (var hour in new[] { 8, 23 })
            {
                var state = Quiet(hour);
                RomancePresets.PlayEvent(state, heart);
                Assert.Equal(heart.Scene, state.Scene!.Id);
                Assert.Equal(heart.Hearts, RomanceSystem.Hearts(state, 0, heart.With));
                Assert.Equal(heart.Hearts >= 8, RomanceSystem.IsPartner(state, 0, heart.With));
                Assert.True(new ScenePlayer(state).PlayScene(heart.Scene));
                Assert.True(RomanceEvents.HasSeen(state, 0, heart), $"{heart.Scene}");
                Assert.True(RomanceEvents.Next(state, 0, heart.With) == null);
            }
        }
    }

    [Fact]
    public void HeartEventsSurviveSavingAndOldSavesCatchUp()
    {
        var state = With(NpcId.Clara, 7);
        RomanceSystem.SetHearts(state, 0, NpcId.Julian, 2);
        var loaded = SaveSystem.Deserialize(SaveSystem.Serialize(state))!;
        Assert.Equal([2, 5], RomanceSystem.Of(loaded, 0, NpcId.Clara).SeenEvents.Order());
        Assert.Equal(0, RomanceSystem.Of(loaded, 0, NpcId.Julian).SeenEvents.Count);

        // Saves from before there were events have hearts and partners, but nothing seen.
        RomanceSystem.SetPartner(state, 0, NpcId.MrPembrook, true);
        foreach (var progress in state.Romance.Players[0].Candidates.Values) progress.SeenEvents = null!;
        RomanceSystem.Repair(state);
        Assert.Equal([2, 5], RomanceSystem.Of(state, 0, NpcId.Clara).SeenEvents.Order());
        Assert.Equal([2, 5, 8], RomanceSystem.Of(state, 0, NpcId.MrPembrook).SeenEvents.Order());
        RomanceSystem.Of(state, 0, NpcId.Julian).SeenEvents = [3, 77];
        RomanceSystem.Repair(state);
        Assert.Equal(0, RomanceSystem.Of(state, 0, NpcId.Julian).SeenEvents.Count);
    }

    [Fact]
    public void SavingMidSceneKeepsItForWhoeverItWasFor()
    {
        foreach (var leader in new[] { 0, 1 })
        {
            var state = Quiet(mode: MultiplayerMode.Host);
            RomanceSystem.SetHearts(state, leader, NpcId.Clara, 5);
            SceneDirector.Start(state, SceneId.ClaraBadge, leader);
            for (var i = 0; i < 30; i++) Step(state, Nothing);
            var loaded = SaveSystem.Deserialize(SaveSystem.Serialize(state))!;
            Assert.Equal(leader == 0, loaded.Scene?.Id == SceneId.ClaraBadge);
            Assert.False(RomanceSystem.KnowsTheBadge(loaded, 1 - leader, NpcId.Clara), "it was never theirs");
        }
    }

    [Fact]
    public void InCoopEachPlayerHasTheirOwnEventsAndTheOtherKeepsALookout()
    {
        var state = Quiet(mode: MultiplayerMode.Host);
        RomanceSystem.SetHearts(state, 1, NpcId.Julian, 5);
        Assert.Equal((false, true), (RomanceEvents.IsWaiting(state, 0, NpcId.Julian), RomanceEvents.IsWaiting(state, 1, NpcId.Julian)));
        Assert.True(RomanceEvents.Begin(state, 1, NpcId.Julian));
        var player = new ScenePlayer(state);
        Assert.True(player.PlayScene(SceneId.JulianBadge));
        Assert.Equal((false, true), (RomanceSystem.KnowsTheBadge(state, 0, NpcId.Julian), RomanceSystem.KnowsTheBadge(state, 1, NpcId.Julian)));
        Assert.Equal(0, RomanceSystem.Of(state, 0, NpcId.Julian).SeenEvents.Count);
        Assert.Equal(1, player.Lines.Count(l => l.Who == SceneCast.Partner));

        // Pins are shared, so there are enough for both.
        for (var i = 0; i < 8; i++)
        {
            Assert.True(BlossomPins.IsNeeded(state), $"{i} pins");
            SchoolLifeSystems.AddInventoryItem(state, RomanceSystem.ConfessionItemId, "pin", "", 1, false);
        }
        Assert.False(BlossomPins.IsNeeded(state));
    }

    /// <summary>At 2 hearts they are talking to somebody they believe is a pupil, so it is all jokes, tea and full stops.</summary>
    [Fact]
    public void NothingBeforeTheBadgeIsAnythingButKind()
    {
        string[] sweet = ["darling", "my dear", "sweetheart", "love you", "kiss", "favourite person", "beautiful,", "handsome", " date", "heart"];
        foreach (var heart in RomanceEvents.All.Where(e => e.Hearts <= RomanceSystem.BadgeHearts))
        {
            var beats = SceneLibrary.Get(heart.Scene).Beats;
            foreach (var text in beats.Take(heart.Hearts == 2 ? beats.Count : beats.ToList().FindIndex(b => b is Choose)).OfType<Say>().Select(s => s.Text))
                Assert.False(sweet.Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase)), $"{heart.Scene}: \"{text}\"");
        }
    }

    [Fact]
    public void ClarasLanternsStayUp()
    {
        var state = With(NpcId.Clara, 10);
        Assert.Equal(0, LanternStrings.For(ZoneId.SchoolGarden, state).Count());
        RomancePresets.PlayEvent(state, RomanceEvents.For(NpcId.Clara, 10));
        Assert.Equal(3, LanternStrings.For(ZoneId.SchoolGarden, state).Count());
        Assert.True(new ScenePlayer(state).PlayScene(SceneId.ClaraFinale));
        Assert.Equal(3, LanternStrings.For(ZoneId.SchoolGarden, state).Count());
    }
}
