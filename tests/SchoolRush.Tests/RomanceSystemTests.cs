using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

/// <summary>Hearts, the badge, presents and partners: what counts, what waits, and who hears about it.</summary>
public class RomanceSystemTests
{
    private const float Dt = 1f / 30f;
    private static readonly RpgInputState Nothing = new(HotbarSelect: -1);
    private static readonly RpgInputState Interact = new(InteractPressed: true, HotbarSelect: -1);

    /// <summary>A Tuesday morning with the player beside someone, facing them.</summary>
    private static GameState Beside(NpcId id, MultiplayerMode mode = MultiplayerMode.Solo)
    {
        var state = RpgSimulation.CreateNewCampaign(mode, "Sam", "Jules");
        state.Scene = null;
        // Past the pop quiz, so Ms. Mercer has time to talk.
        foreach (var done in new[] { MilestoneId.TransferArrival, MilestoneId.HandlerBriefing, MilestoneId.CaughtCheating }) CaseBoard.CompleteMilestone(state, done, 0);
        (state.Clock.DayNumber, state.Clock.DayOfWeek, state.Clock.Week, state.Clock.MinuteOfDay) = (9, DayOfWeekId.Tue, 2, 9 * 60);
        RpgSimulation.RefreshNpcSchedules(state);
        RomancePresets.Visit(state, id);
        var player = state.LocalPlayer;
        if (mode != MultiplayerMode.Solo) (state.GetPlayer(1).Zone, state.GetPlayer(1).WorldX, state.GetPlayer(1).WorldY) = (player.Zone, player.WorldX, player.WorldY);
        return state;
    }

    private static List<SimSoundEvent> Step(GameState state, RpgInputState keys, int playerId = 0)
    {
        var events = new List<SimSoundEvent>();
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [playerId] = keys }, Dt, events);
        return events;
    }

    private static void Pack(GameState state, string item, int quantity = 1) => SchoolLifeSystems.AddInventoryItem(state, item, item, "", quantity, false);

    private static int Points(GameState state, NpcId id, int player = 0) => RomanceSystem.Of(state, player, id).Points;

    private static void NextDay(GameState state)
    {
        state.Clock.SleepToMorning();
        SchoolLifeSystems.ResetForNewDay(state);
    }

    [Fact]
    public void OnlyTheFourGrownUpsHaveTenHearts()
    {
        Assert.Equal([NpcId.MsMercer, NpcId.MrPembrook, NpcId.Clara, NpcId.Julian], RomanceSystem.Candidates);
        var state = Beside(NpcId.Clara);
        foreach (var npc in state.Npcs.Where(n => !RomanceSystem.IsCandidate(n.Id)))
        {
            foreach (var action in Enum.GetValues<RomanceAction>())
                Assert.False(RomanceSystem.Apply(state, 0, new RomanceRequest { Action = action, With = npc.Id, ItemId = "sun_berry" }), $"{npc.Id} can't be courted");
            SchoolLifeSystems.AddFriendship(state, npc.Id, 5000);
            Assert.Equal((5, 100), (npc.FriendshipHearts, npc.FriendshipPoints));
        }
    }

    [Fact]
    public void EveryNumberOfHeartsHasItsPoints()
    {
        for (var hearts = 0; hearts <= RomanceSystem.MaxHearts; hearts++)
        {
            Assert.Equal(hearts, RomanceSystem.HeartsFor(RomanceSystem.PointsFor(hearts)));
            if (hearts > 0) Assert.Equal(hearts - 1, RomanceSystem.HeartsFor(RomanceSystem.PointsFor(hearts) - 1));
        }
        Assert.Equal((100, 190, RomanceSystem.MaxPoints), (RomanceSystem.PointsFor(5), RomanceSystem.PointsFor(8), RomanceSystem.PointsFor(10)));
    }

    [Fact]
    public void HeartsWaitForTheBadgeAndThenForTheQuestion()
    {
        foreach (var id in RomanceSystem.Candidates)
        {
            var state = Beside(id);
            void Grow() => SchoolLifeSystems.AddFriendship(state, id, 500);

            Grow();
            Assert.Equal((5, true, false), (RomanceSystem.Hearts(state, 0, id), RomanceSystem.IsWaitingForBadge(state, 0, id), RomanceSystem.IsReadyToConfess(state, 0, id)));
            Assert.Equal(Bond.Friend, RomanceSystem.BondWith(state, 0, id));

            RomanceSystem.Of(state, 0, id).BadgeRevealed = true;
            Assert.Equal(Bond.Confidant, RomanceSystem.BondWith(state, 0, id));
            Grow();
            Assert.Equal((8, true, Bond.Sweetheart), (RomanceSystem.Hearts(state, 0, id), RomanceSystem.IsReadyToConfess(state, 0, id), RomanceSystem.BondWith(state, 0, id)));

            Assert.False(RomanceSystem.Confess(state, 0, id), "asking takes a pin");
            Pack(state, RomanceSystem.ConfessionItemId);
            Assert.True(RomanceSystem.Confess(state, 0, id));
            Assert.False(state.Inventory.Any(i => i.ItemId == RomanceSystem.ConfessionItemId && i.Quantity > 0), "the pin is theirs now");
            Grow();
            Assert.Equal((10, Bond.Partner), (RomanceSystem.Hearts(state, 0, id), RomanceSystem.BondWith(state, 0, id)));
        }
    }

    [Fact]
    public void WhatMsMercerWasToldInTheStoryCountsAsTheBadge()
    {
        var state = Beside(NpcId.MsMercer);
        Assert.False(RomanceSystem.KnowsTheBadge(state, 0, NpcId.MsMercer));
        state.WorldFlags.Add(SceneLibrary.MercerTruthFlag);
        Assert.True(RomanceSystem.KnowsTheBadge(state, 0, NpcId.MsMercer));
        Assert.False(RomanceSystem.KnowsTheBadge(state, 0, NpcId.Clara));
    }

    [Fact]
    public void AllFourCanBePartnersAtOnceAndNobodyMinds()
    {
        var state = Beside(NpcId.Clara);
        foreach (var id in RomanceSystem.Candidates)
        {
            RomanceSystem.SetHearts(state, 0, id, RomanceSystem.ConfessionHearts);
            Pack(state, RomanceSystem.ConfessionItemId);
            Assert.True(RomanceSystem.Confess(state, 0, id));
            Pack(state, RomanceSystem.ConfessionItemId);
            Assert.False(RomanceSystem.Confess(state, 0, id), "they already said yes");
        }
        Assert.Equal(RomanceSystem.Candidates, state.Romance.Players[0].PartnerOrder);
        Assert.Equal(0, state.Romance.Players[1].PartnerOrder.Count);
        foreach (var id in RomanceSystem.Candidates) Assert.Equal(8, RomanceSystem.Hearts(state, 0, id));

        SchoolLifeSystems.AddFriendship(state, NpcId.Julian, 500);
        Assert.True(RomanceSystem.StepBackToFriends(state, 0, NpcId.Julian));
        Assert.False(RomanceSystem.StepBackToFriends(state, 0, NpcId.Julian));
        Assert.Equal((8, false), (RomanceSystem.Hearts(state, 0, NpcId.Julian), RomanceSystem.IsPartner(state, 0, NpcId.Julian)));
        Assert.Equal([NpcId.MsMercer, NpcId.MrPembrook, NpcId.Clara], state.Romance.Players[0].PartnerOrder);

        var again = SaveSystem.Deserialize(SaveSystem.Serialize(state))!;
        Assert.Equal(state.Romance.Players[0].PartnerOrder, again.Romance.Players[0].PartnerOrder);
    }

    [Fact]
    public void OnlyTheFirstTalkOfADayCounts()
    {
        var state = Beside(NpcId.Julian);
        Assert.True(RomanceSystem.Chat(state, 0, NpcId.Julian));
        Assert.False(RomanceSystem.Chat(state, 0, NpcId.Julian));
        Assert.Equal(RomanceSystem.ChatPoints, Points(state, NpcId.Julian));
        NextDay(state);
        Assert.True(RomanceSystem.Chat(state, 0, NpcId.Julian));
        Assert.Equal(2 * RomanceSystem.ChatPoints, Points(state, NpcId.Julian));
    }

    [Fact]
    public void TwoPresentsAWeekAndMondayStartsOver()
    {
        var state = Beside(NpcId.Clara);
        Pack(state, "sun_berry", 20);
        var given = new List<(int Week, DayOfWeekId Day)>();
        for (var day = 0; day < 13; day++)
        {
            for (var tries = 0; tries < 3; tries++)
            {
                if (RomanceSystem.GiveGift(state, 0, NpcId.Clara, "sun_berry") != null) given.Add((state.Clock.Week, state.Clock.DayOfWeek));
            }
            NextDay(state);
        }
        Assert.Equal([(2, DayOfWeekId.Tue), (2, DayOfWeekId.Wed), (3, DayOfWeekId.Mon), (3, DayOfWeekId.Tue)], given);
        Assert.Equal(16, state.Inventory.Single(i => i.ItemId == "sun_berry").Quantity);
        Assert.Equal((4, DayOfWeekId.Mon, 0), (state.Clock.Week, state.Clock.DayOfWeek, RomanceSystem.GiftsThisWeek(state, 0, NpcId.Clara)));
    }

    [Fact]
    public void APresentIsWorthWhatTheyThinkOfIt()
    {
        foreach (var (id, item, taste, points) in new[]
        {
            (NpcId.Clara, RomanceCatalog.FreshEggId, GiftTaste.Loved, 30), (NpcId.Clara, "sweet_radish", GiftTaste.Liked, 18),
            (NpcId.Julian, "espresso_soda", GiftTaste.Loved, 30), (NpcId.Julian, "sun_berry", GiftTaste.Liked, 18), (NpcId.Julian, "sweet_radish", GiftTaste.Disliked, 0),
            (NpcId.MsMercer, "golden_marigold", GiftTaste.Loved, 30), (NpcId.MsMercer, "precinct_snack", GiftTaste.Neutral, 8),
            (NpcId.MrPembrook, RomanceCatalog.SoftCloverId, GiftTaste.Loved, 30), (NpcId.MrPembrook, "fake_hall_pass", GiftTaste.Disliked, 0)
        })
        {
            var state = Beside(id);
            state.Inventory.Clear();
            Assert.True(RomanceSystem.GiveGift(state, 0, id, item) == null, "an empty bag gives nothing");
            Pack(state, item);
            Assert.Equal(taste, RomanceSystem.GiveGift(state, 0, id, item));
            Assert.Equal((points, 1), (Points(state, id), RomanceSystem.GiftsThisWeek(state, 0, id)));
            Assert.True(RomanceSystem.Of(state, 0, id).TriedGifts.Contains(item));
            Assert.False(state.Inventory.Any(i => i.ItemId == item && i.Quantity > 0));
        }

        var with = Beside(NpcId.Clara);
        Pack(with, "detective_notebook");
        Assert.True(RomanceSystem.GiveGift(with, 0, NpcId.Clara, "detective_notebook") == null, "the case notes are not a present");
    }

    [Fact]
    public void EverybodyHasFavouritesFromTheGardenAndSomethingToSayAboutEverything()
    {
        var grown = GardenSystem.Crops.Select(c => c.ItemId).Append(RomanceCatalog.FreshEggId).Append(RomanceCatalog.SoftCloverId).ToHashSet();
        foreach (var crop in grown) Assert.True(RomanceCatalog.IsGift(crop), $"{crop} can be given");
        foreach (var item in RomanceCatalog.Gifts.Append(RomanceSystem.ConfessionItemId)) Assert.True(RomanceCatalog.Describe(item).Label.Length is > 0 and <= 26, item);
        foreach (var id in RomanceSystem.Candidates)
        {
            Assert.True(RomanceCatalog.LovedBy(id).Any(grown.Contains), $"{id} loves nothing from the garden");
            foreach (var bond in Enum.GetValues<Bond>())
            {
                AssertFits(RomanceCatalog.Greeting(id, bond), $"{id} to a {bond}");
                foreach (var line in RomanceCatalog.Chats(id, bond)) AssertFits(line, $"{id} to a {bond}");
            }
            foreach (var item in RomanceCatalog.Gifts) AssertFits(RomanceCatalog.ThanksFor(id, item), $"{id} about {item}");
        }

        static void AssertFits(string line, string who) =>
            Assert.True(DialogueLayout.Wrap(line, DialogueLayout.TextChars).Count is > 0 and <= 4, $"{who}: \"{line}\" is too long for the panel");
    }

    /// <summary>Until they have seen the badge they are talking to somebody they believe is a pupil.</summary>
    [Fact]
    public void NobodyFlirtsWithSomeoneTheyThinkIsAStudent()
    {
        string[] sweet = ["darling", "my dear", "sweetheart", "love you", "kiss", "favourite person", "beautiful", "handsome", "date", "heart"];
        foreach (var id in RomanceSystem.Candidates)
        foreach (var bond in new[] { Bond.Stranger, Bond.Friend })
        foreach (var line in RomanceCatalog.Chats(id, bond).Append(RomanceCatalog.Greeting(id, bond)))
            Assert.False(sweet.Any(word => line.Contains(word, StringComparison.OrdinalIgnoreCase)), $"{id} to a {bond}: \"{line}\"");
    }

    [Fact]
    public void TalkingOpensTheAnswersAndAPresentGetsItsThanks()
    {
        foreach (var id in RomanceSystem.Candidates)
        {
            var state = Beside(id);
            var loved = RomanceCatalog.LovedBy(id)[0];
            state.Inventory.Clear();
            Pack(state, loved);
            Step(state, Interact);
            var talk = RpgSimulation.GetDialogue(state, 0)!;
            Assert.Equal((3, 0), (talk.Choices.Count, talk.ChoiceIndex));
            Assert.Equal(RomanceSystem.ChatPoints, Points(state, id));

            Step(state, Nothing);
            Step(state, Nothing with { Down = true });
            Step(state, Nothing with { Down = true });
            Assert.Equal(1, talk.ChoiceIndex);
            Step(state, Interact);
            var bag = RpgSimulation.GetDialogue(state, 0)!;
            Assert.True(bag.Choices[0].EndsWith("x1") && bag.Choices[^1] == "Never mind", string.Join(" | ", bag.Choices));
            Step(state, Nothing with { HotbarSelect = 0 });
            Assert.Equal(RomanceCatalog.ThanksFor(id, loved), RpgSimulation.GetDialogue(state, 0)!.CurrentText);
            Assert.Equal(RomanceSystem.ChatPoints + 30, Points(state, id));

            Step(state, Interact);
            Assert.False(RpgSimulation.HasActiveDialogue(state, 0));
            Pack(state, loved);
            Step(state, Interact);
            // Those two were enough for a second heart, so something else comes first now.
            Assert.Equal("Give a present (again tomorrow)", RpgSimulation.GetDialogue(state, 0)!.Choices[2]);
            Step(state, Nothing with { HotbarSelect = 2 });
            Assert.True(RpgSimulation.GetDialogue(state, 0)!.CurrentText.StartsWith("One present a day"));
        }
    }

    [Fact]
    public void AFullBagTurnsItsPagesAndEveryAnswerFitsItsCard()
    {
        var state = Beside(NpcId.Clara);
        foreach (var item in RomanceCatalog.Gifts)
        {
            SchoolLifeSystems.AddInventoryItem(state, item, RomanceCatalog.Describe(item).Label, "", 99, false);
            RomanceSystem.Of(state, 0, NpcId.Clara).TriedGifts.Add(item);
        }
        Step(state, Interact);
        Step(state, Nothing with { HotbarSelect = 1 });
        var seen = new HashSet<string>();
        for (var page = 0; page < 20; page++)
        {
            var bag = RpgSimulation.GetDialogue(state, 0)!;
            foreach (var choice in bag.Choices) Assert.True(choice.Length <= DialogueLayout.ChoiceChars, choice);
            Assert.True(DialogueLayout.Choice(0, bag.Choices.Count).Y > 300, "the answers would cover the people talking");
            seen.UnionWith(bag.Menu!.Options.Where(o => o.Answer == TalkAnswer.Give).Select(o => o.ItemId!));
            var more = bag.Choices.IndexOf("Something else...");
            Assert.True(more is > 0 and < 5, "there are five number keys");
            Step(state, Nothing with { HotbarSelect = more });
        }
        Assert.Equal(RomanceCatalog.Gifts.Order(), seen.Order());
    }

    [Fact]
    public void WalkingUpToSomeoneDoesNotMoveTheAnswer()
    {
        var state = Beside(NpcId.Clara);
        var up = new RpgInputState(Up: true, HotbarSelect: -1);
        Step(state, up with { InteractPressed = true });
        for (var i = 0; i < 20; i++) Step(state, up);
        var talk = RpgSimulation.GetDialogue(state, 0)!;
        Assert.Equal(0, talk.ChoiceIndex);
        Step(state, Nothing);
        Step(state, up);
        Assert.Equal(2, talk.ChoiceIndex);
    }

    [Fact]
    public void RequestsOnlyWorkFaceToFace()
    {
        var state = Beside(NpcId.Clara);
        Pack(state, "sun_berry", 5);
        var chat = new RomanceRequest { Action = RomanceAction.Chat, With = NpcId.Clara };
        var give = new RomanceRequest { Action = RomanceAction.GiveGift, With = NpcId.Clara, ItemId = "sun_berry" };
        Assert.False(RomanceSystem.Apply(state, 0, new RomanceRequest { Action = RomanceAction.Chat, With = NpcId.Julian }), "Julian is in the Music Room");
        Assert.False(RomanceSystem.Apply(state, 5, chat), "there is no player 6");
        Assert.False(RomanceSystem.Apply(state, 0, new RomanceRequest { Action = (RomanceAction)99, With = NpcId.Clara }));
        Assert.False(RomanceSystem.Apply(state, 0, new RomanceRequest { Action = RomanceAction.GiveGift, With = NpcId.Clara }));
        var (x, y) = (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY);
        (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (3f, 12f);
        Assert.False(RomanceSystem.Apply(state, 0, give), "she is across the garden");
        (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (x, y);
        Assert.True(RomanceSystem.Apply(state, 0, give));
        Assert.Equal(30, Points(state, NpcId.Clara));
    }

    [Fact]
    public void AGuestHasTheirOwnHeartsAndSeesTheHostsBag()
    {
        var host = Beside(NpcId.Clara, MultiplayerMode.Host);
        var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");
        Pack(host, "sun_berry", 3);
        void Send(RomanceRequest request)
        {
            Assert.True(CozyLife.Apply(host, 1, Protocol.Decode(Protocol.Encode(new NetMessage { Type = NetMessage.RomanceType, Romance = request }))!));
            Protocol.Decode(Protocol.Encode(new NetMessage { Type = "state_snapshot", Snapshot = RpgSnapshot.Pack(host) }))!.Snapshot!.ApplyToGuest(guest);
        }

        Send(new RomanceRequest { Action = RomanceAction.GiveGift, With = NpcId.Clara, ItemId = "sun_berry" });
        Assert.Equal((0, 30), (Points(guest, NpcId.Clara, 0), Points(guest, NpcId.Clara, 1)));
        Assert.Equal(2, guest.Inventory.Single(i => i.ItemId == "sun_berry").Quantity);
        Assert.Equal(RomanceCatalog.ThanksFor(NpcId.Clara, "sun_berry"), RpgSimulation.GetDialogue(guest, 1)!.CurrentText);

        RomanceSystem.SetHearts(host, 1, NpcId.Clara, 8);
        Pack(host, RomanceSystem.ConfessionItemId);
        Send(new RomanceRequest { Action = RomanceAction.Confess, With = NpcId.Clara });
        Assert.Equal((false, true), (RomanceSystem.IsPartner(guest, 0, NpcId.Clara), RomanceSystem.IsPartner(guest, 1, NpcId.Clara)));

        Assert.Equal((SceneId.ClaraConfession, 1), (guest.Scene!.Id, guest.Scene.LeaderId));
        Assert.True(new ScenePlayer(host).PlayScene(SceneId.ClaraConfession));
        RomancePresets.Visit(host, NpcId.Clara);
        (host.GetPlayer(1).Zone, host.GetPlayer(1).WorldX, host.GetPlayer(1).WorldY) = (host.LocalPlayer.Zone, host.LocalPlayer.WorldX, host.LocalPlayer.WorldY);
        Step(host, Interact, playerId: 1);
        Send(new RomanceRequest { Action = RomanceAction.Chat, With = NpcId.UncleLou });
        Assert.Equal(["Chat for a while", "Talk about the two of you", "Goodbye"], RpgSimulation.GetDialogue(guest, 1)!.Choices.Where(c => !c.StartsWith("Give")));
        Step(host, Nothing with { HotbarSelect = 3 }, playerId: 1);
        Assert.False(RpgSimulation.HasActiveDialogue(host, 1));
    }

    [Fact]
    public void ADamagedHeartIsMended()
    {
        var state = Beside(NpcId.Clara);
        var mine = state.Romance.Players[0];
        mine.PartnerOrder = [NpcId.Clara, NpcId.Clara, NpcId.Danny];
        mine.Candidates.Remove(NpcId.Julian);
        mine.Candidates[NpcId.MrPembrook].Points = 9000;
        (mine.Candidates[NpcId.MsMercer].Points, mine.Candidates[NpcId.MsMercer].GiftsThatWeek) = (-40, 77);
        mine.Candidates[NpcId.MsMercer].TriedGifts.Add("a_live_goat");
        state.Romance.Players.Remove(1);
        RomanceSystem.Repair(state);
        Assert.Equal([NpcId.Clara], mine.PartnerOrder);
        Assert.Equal((8, 5, 0, 0), (RomanceSystem.Hearts(state, 0, NpcId.Clara), RomanceSystem.Hearts(state, 0, NpcId.MrPembrook), Points(state, NpcId.MsMercer), Points(state, NpcId.Julian)));
        Assert.Equal((RomanceSystem.GiftsPerWeek, 0), (mine.Candidates[NpcId.MsMercer].GiftsThatWeek, mine.Candidates[NpcId.MsMercer].TriedGifts.Count));
        Assert.Equal(4, state.Romance.Players[1].Candidates.Count);
    }

    [Fact]
    public void ThePlaytestMenuSetsUpWholeRomances()
    {
        var state = Beside(NpcId.Clara);
        void Run(string name) => RomancePresets.All.Single(p => p.Name == name).Run(state);

        Run("all-partners");
        foreach (var id in RomanceSystem.Candidates) Assert.Equal((10, true), (RomanceSystem.Hearts(state, 0, id), RomanceSystem.IsPartner(state, 0, id)));
        Run("ready-to-ask");
        foreach (var id in RomanceSystem.Candidates) Assert.True(RomanceSystem.IsReadyToConfess(state, 0, id), $"{id} should be ready");
        Run("presents");
        foreach (var item in RomanceCatalog.Gifts) Assert.True(state.Inventory.Any(i => i.ItemId == item && i.Quantity >= 2), item);
        RomanceSystem.GiveGift(state, 0, NpcId.Clara, "sun_berry");
        Assert.False(RomanceSystem.CanGiveGift(state, 0, NpcId.Clara));
        Run("caps");
        Assert.True(RomanceSystem.CanGiveGift(state, 0, NpcId.Clara));
        Run("start-over");
        foreach (var id in RomanceSystem.Candidates) Assert.Equal((0, false), (RomanceSystem.Hearts(state, 0, id), RomanceSystem.KnowsTheBadge(state, 0, id)));
        foreach (var id in RomanceSystem.Candidates)
        {
            RomancePresets.Visit(state, id);
            Assert.Equal(state.Npcs.Single(n => n.Id == id).Zone, state.LocalPlayer.Zone);
        }
    }
}
