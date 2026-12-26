using SchoolRush.Core;
using Xunit;
using static SchoolRush.Tests.CampusDateTests;

namespace SchoolRush.Tests;

/// <summary>The Hearts page of the planner and the line it puts on Today: what they say, to whom, and whether it all fits.</summary>
public class HeartsPageTests
{
    private static readonly IReadOnlyList<NpcId> Four = RomanceSystem.Candidates;

    private static IReadOnlyList<PlannerMark> Page(GameState state, NpcId id, int player = 0) =>
        PlannerPages.Build(state, player, PlannerTab.Hearts, Array.IndexOf([.. Four], id));

    private static bool IsOn(UiRect page, PlannerMark mark) => mark.Area.X >= page.X && mark.Area.Right <= page.Right;

    private static List<string> Left(GameState state, NpcId id = NpcId.MsMercer, int player = 0) =>
        [.. Page(state, id, player).OfType<TextMark>().Where(t => IsOn(PlannerLayout.LeftPage, t)).Select(t => t.Text)];

    private static List<string> Right(GameState state, NpcId id, int player = 0) =>
        [.. Page(state, id, player).OfType<TextMark>().Where(t => IsOn(PlannerLayout.RightPage, t)).Select(t => t.Text)];

    /// <summary>Whether the box in front of a line is ticked.</summary>
    private static bool IsTicked(GameState state, NpcId id, string line, int player = 0)
    {
        var marks = Page(state, id, player);
        var text = Assert.Single(marks.OfType<TextMark>(), t => IsOn(PlannerLayout.RightPage, t) && t.Text.Contains(line));
        return Assert.Single(marks.OfType<TickMark>(), t => t.Area.X < text.Area.X && t.Area.Y < text.Area.Bottom && t.Area.Bottom > text.Area.Y && IsOn(PlannerLayout.RightPage, t)).IsDone;
    }

    private static int BigHearts(GameState state, NpcId id, int player = 0)
    {
        var card = PlannerLayout.Person(Array.IndexOf([.. Four], id));
        return Page(state, id, player).OfType<HeartsMark>().Where(h => h.Area.Overlaps(card)).Sum(h => h.Filled);
    }

    private static void GoOut(GameState state, NpcId with, DateSpot spot) =>
        state.Romance.Players[0].Plan = new DatePlan { With = with, Spot = spot, Day = state.Clock.DayNumber };

    private static void HaveSeen(GameState state, NpcId id, int hearts) =>
        RomanceSystem.Of(state, 0, id).SeenEvents.UnionWith(RomanceEvents.Hearts.Where(h => h <= hearts));

    private static void PackPins(GameState state, int pins) =>
        SchoolLifeSystems.AddInventoryItem(state, RomanceSystem.ConfessionItemId, RomanceSystem.ConfessionItemLabel, "", pins, isContraband: false);

    /// <summary>Every state two people can be in, from a first hello to four partners with a drawer full of presents.</summary>
    private static IEnumerable<(string What, GameState State)> Lives()
    {
        for (var hearts = 0; hearts <= RomanceSystem.MaxHearts; hearts++) yield return ($"{hearts} hearts", OnATuesday(12, hearts));
        yield return ("late for everything", OnATuesday(21, 10));
        yield return ("time for the round", OnATuesday(22, 9));
        foreach (var hearts in new[] { 0, 5, 8, 10 })
        {
            var spoilt = OnATuesday(16, hearts);
            foreach (var id in Four)
            {
                var progress = RomanceSystem.Of(spoilt, 0, id);
                progress.TriedGifts = [.. RomanceCatalog.Gifts];
                (progress.LastChatDay, progress.LastGiftDay, progress.GiftWeek, progress.GiftsThatWeek) = (9, 9, 2, 2);
                progress.SeenEvents = [.. RomanceEvents.Hearts];
                foreach (var spot in Enum.GetValues<DateSpot>()) progress.Dates[spot] = 99;
            }
            yield return ($"spoilt, at {hearts}", spoilt);
        }
        foreach (var spec in RomanceDates.Spots)
            foreach (var id in Four)
            {
                var going = OnATuesday(16, 6);
                GoOut(going, id, spec.Spot);
                yield return ($"{spec.Name} with {id}", going);
            }
        foreach (var id in Four)
        {
            var pinned = OnATuesday(22, 10);
            foreach (var other in Four) HaveSeen(pinned, other, 10);
            foreach (var keepsake in DormKeepsakes.All) pinned.DormDecor.Add(new() { Kind = keepsake.Kind });
            (pinned.Romance.Players[0].PinnedMorningHelper, pinned.Romance.AlibiDay) = (id, 9);
            pinned.CurfewPatrol.WalkedPlayerIdsTonight.Add(0);
            yield return ($"always {id}", pinned);
            yield return ($"only {id}", OnATuesday(12, 10, with: id));
        }
        var ready = OnATuesday(12, 8);
        PackPins(ready, 4);
        yield return ("pins in the bag", ready);
        yield return ("the end of the story", StoryRunner.JumpTo(Act1Sequences.Find("8.3.3")!.Value.Stop, new()));
    }

    // Room for everything

    [Fact]
    public void EveryLifeFitsOnThePageWhoeverIsPickedAndNothingLiesOnAnythingElse()
    {
        var wrong = new List<string>();
        foreach (var (what, state) in Lives())
        {
            foreach (var id in Four) wrong.AddRange(StudentPlannerTests.WhatDoesNotFit($"{id}, {what}", Page(state, id)));
            for (var row = 0; row < StudentPlanner.RowsOn(state, 0, PlannerTab.Today); row++)
                wrong.AddRange(StudentPlannerTests.WhatDoesNotFit($"Today, {what}", PlannerPages.Build(state, 0, PlannerTab.Today, row)));
        }
        Assert.True(wrong.Count == 0, string.Join('\n', wrong.Take(20)));
    }

    [Fact]
    public void ACardsOwnPlaceIsWhereItIsDrawnAndOnlyThePickedOneIsLit()
    {
        var state = OnATuesday(12, 5);
        for (var row = 0; row < Four.Count; row++)
        {
            var panels = PlannerPages.Build(state, 0, PlannerTab.Hearts, row).OfType<PanelMark>().ToList();
            Assert.Equal(PlannerLayout.Person(row), Assert.Single(panels, p => p.Lit).Area);
            Assert.All(Enumerable.Range(0, Four.Count), i => Assert.Contains(panels, p => p.Area == PlannerLayout.Person(i)));
            Assert.Contains(panels, p => p.Area == PlannerLayout.Mornings);
        }
    }

    // The four of them, on the left

    [Fact]
    public void EveryoneShowsTheirHeartsTheirPlaceAndHowFarItHasGone()
    {
        for (var hearts = 0; hearts <= RomanceSystem.MaxHearts; hearts++)
        {
            var state = OnATuesday(12, hearts);
            foreach (var id in Four)
            {
                Assert.Equal(hearts, BigHearts(state, id));
                Assert.Contains(Find(state, id).Name, Left(state));
                Assert.Contains(SceneCast.WhereIs(state, Find(state, id)), Left(state));
            }
            Assert.Equal(Four.Count, Left(state).Count(t => t == $"{hearts} of 10"));
            Assert.Equal(hearts > 8 ? 4 : 0, Left(state).Count(t => t == "Partner"));
        }
    }

    [Fact]
    public void TheBadgeAndThePinLightUpWhenTheyHaveBeenShownAndGiven()
    {
        var state = OnATuesday(12, 3);
        Assert.Equal((true, true), Faded());
        RomanceSystem.SetHearts(state, 0, NpcId.Clara, 6);
        Assert.Equal((false, true), Faded());
        RomanceSystem.SetPartner(state, 0, NpcId.Clara, true);
        Assert.Equal((false, false), Faded());

        // On the card and at the top of the page beside it, and both say the same.
        (bool Badge, bool Pin) Faded()
        {
            var card = PlannerLayout.Person(Array.IndexOf([.. Four], NpcId.Clara));
            var icons = Page(state, NpcId.Clara).OfType<IconMark>().Where(i => i.Area.Overlaps(card) || i.Area.Overlaps(PlannerLayout.RightPage)).ToList();
            return (Assert.Single(icons.Where(i => i.Icon == MenuIcon.PoliceBadge).Select(i => i.Faded).Distinct()), Assert.Single(icons.Where(i => i.Icon == MenuIcon.BlossomPin).Select(i => i.Faded).Distinct()));
        }
    }

    [Fact]
    public void BeingWithEverybodyIsSaidOutLoudAndInOrder()
    {
        var state = OnATuesday(12, 4);
        Assert.Contains("0 of 4 together", Left(state));
        foreach (var (id, i) in new[] { NpcId.Julian, NpcId.MsMercer, NpcId.Clara, NpcId.MrPembrook }.Select((id, i) => (id, i)))
        {
            RomanceSystem.SetPartner(state, 0, id, true);
            Assert.Contains($"{i + 1} of 4 together", Left(state));
            Assert.Equal(i + 1, Left(state).Count(t => t == "Partner"));
        }
        Assert.Contains("With Julian, Ms. Mercer, Clara and Mr. Pembrook. No secrets.", Left(state));

        RomanceSystem.StepBackToFriends(state, 0, NpcId.MsMercer);
        Assert.Contains("With Julian, Clara and Mr. Pembrook. No secrets.", Left(state));
    }

    [Fact]
    public void TheCrewAreFriendsAndNothingButFriends()
    {
        var state = OnATuesday(12, 10);
        foreach (var npc in state.Npcs) npc.FriendshipHearts = 5;
        var marks = Page(state, NpcId.Clara);
        var friends = marks.OfType<HeartsMark>().Where(h => h.IsFriendship).ToList();
        Assert.Equal(5, friends.Count);
        Assert.All(friends, h => Assert.Equal((5, 5), (h.Filled, h.Most)));
        foreach (var name in new[] { "Danny", "Nadia", "Rocco", "Tessa", "Uncle Lou" }) Assert.Single(marks.OfType<TextMark>(), t => t.Text == name);
        Assert.Equal(4 + 1, marks.OfType<FaceMark>().Count());
        Assert.DoesNotContain(marks.OfType<TextMark>(), t => t.Text.Contains("Viper") || t.Text.Contains("Victor"));
    }

    // The one who is picked, on the right

    [Fact]
    public void NothingIsMoreThanFriendlyBeforeTheBadge()
    {
        string[] sweet = ["partner", "sweetheart", "date", "love", "together", "going out", "a question,", "for the two of you", "pin", "court"];
        for (var hearts = 0; hearts <= RomanceSystem.BadgeHearts; hearts++)
        {
            var state = OnATuesday(12, 0);
            foreach (var id in Four) RomanceSystem.Of(state, 0, id).Points = RomanceSystem.PointsFor(hearts);
            foreach (var id in Four)
            {
                Assert.False(RomanceSystem.KnowsTheBadge(state, 0, id));
                // "Loves" is about marigolds.
                var words = Right(state, id).Where(t => t is not "Loves" && !t.Contains("a present they love") && !t.Contains("love is")).ToList();
                foreach (var word in sweet) Assert.DoesNotContain(words, t => t.Contains(word, StringComparison.OrdinalIgnoreCase) && !t.StartsWith("Nobody calls yet"));
                Assert.Contains("Friends first", words);
            }
        }
    }

    [Fact]
    public void MomentsKeepTheirNamesToThemselvesUntilTheyHaveHappened()
    {
        foreach (var id in Four)
        {
            var state = OnATuesday(12, 0);
            foreach (var heart in RomanceEvents.All.Where(e => e.With == id))
            {
                Assert.DoesNotContain(heart.Title, Right(state, id));
                RomanceSystem.SetHearts(state, 0, id, heart.Hearts);
                RomanceSystem.Of(state, 0, id).SeenEvents.Remove(heart.Hearts);
                if (heart.Hearts != RomanceSystem.ConfessionHearts) Assert.Contains("Ready", Right(state, id));
                HaveSeen(state, id, heart.Hearts);
                Assert.True(IsTicked(state, id, heart.Title));
            }
            Assert.Contains("4 of 4 so far", Right(state, id));
        }
    }

    [Fact]
    public void TheNextStepIsAlwaysOneThatWouldWork()
    {
        var state = OnATuesday(12, 8, with: NpcId.Julian);
        RomanceSystem.SetPartner(state, 0, NpcId.Julian, false);
        Assert.Contains("Ready", Right(state, NpcId.Julian));
        Assert.Contains("Tessa has one for $180", Hint(NpcId.Julian));
        PackPins(state, 1);
        Assert.Contains("in the bag", Hint(NpcId.Julian));
        Assert.True(RomanceSystem.Confess(state, 0, NpcId.Julian));
        Assert.Contains("35 points to the next heart", Hint(NpcId.Julian));

        RomanceSystem.SetHearts(state, 0, NpcId.Julian, 10);
        Assert.Contains("before 20:00", Hint(NpcId.Julian));
        state.Clock.MinuteOfDay = 20 * 60;
        Assert.Contains("too late", Hint(NpcId.Julian));
        HaveSeen(state, NpcId.Julian, 10);
        Assert.Contains("Every heart there is", Hint(NpcId.Julian));

        Assert.Contains("20 points to the next heart", Hint(NpcId.Clara));
        RomanceSystem.Of(state, 0, NpcId.Clara).Points = 19;
        Assert.Contains("1 point to the next heart", Hint(NpcId.Clara));

        string Hint(NpcId id) => string.Join(' ', Right(state, id));
    }

    [Fact]
    public void AGiftFillsInItsTasteAndUsesUpTheDayAndThenTheWeek()
    {
        var state = OnATuesday(12, 3);
        var clara = RomanceSystem.Of(state, 0, NpcId.Clara);
        Assert.Contains("2 left this week", Right(state, NpcId.Clara));
        var hidden = Right(state, NpcId.Clara).Count(t => t == "???");
        Assert.Equal(RomanceCatalog.WithTaste(NpcId.Clara, GiftTaste.Loved).Count + RomanceCatalog.WithTaste(NpcId.Clara, GiftTaste.Liked).Count + RomanceCatalog.WithTaste(NpcId.Clara, GiftTaste.Disliked).Count, hidden);

        Give("sun_berry");
        Assert.Contains("Sun Berry", Right(state, NpcId.Clara));
        Assert.DoesNotContain("Sun Berry", Right(state, NpcId.Julian));
        Assert.Contains("One given today", Right(state, NpcId.Clara));
        Assert.Contains("Gifts 1/2 this week", Left(state));
        state.Clock.DayNumber++;
        Assert.Contains("1 left this week", Right(state, NpcId.Clara));

        Give("precinct_snack");
        Assert.Contains("Polite about: Precinct Granola Bar", Right(state, NpcId.Clara));
        Assert.Equal(hidden - 1, Right(state, NpcId.Clara).Count(t => t == "???"));
        state.Clock.DayNumber++;
        Assert.Contains("That's all until Monday", Right(state, NpcId.Clara));
        state.Clock.Week++;
        Assert.Contains("2 left this week", Right(state, NpcId.Clara));
        Assert.Equal(2, clara.TriedGifts.Count);

        void Give(string item)
        {
            SchoolLifeSystems.AddInventoryItem(state, item, item, "", 1, isContraband: false);
            Assert.NotNull(RomanceSystem.GiveGift(state, 0, NpcId.Clara, item));
        }
    }

    [Fact]
    public void EveryPresentIsInExactlyOneColumn()
    {
        foreach (var id in Four)
        {
            var columns = Enum.GetValues<GiftTaste>().SelectMany(t => RomanceCatalog.WithTaste(id, t)).ToList();
            Assert.Equal(RomanceCatalog.Gifts.Order(), columns.Order());
            foreach (var taste in Enum.GetValues<GiftTaste>()) Assert.All(RomanceCatalog.WithTaste(id, taste), item => Assert.Equal(taste, RomanceCatalog.TasteOf(id, item)));
        }
    }

    [Fact]
    public void GoingOutSaysWhenAndWithWhomAndHowOften()
    {
        var state = OnATuesday(12, 6);
        Assert.Contains("Free today", Right(state, NpcId.Clara));
        GoOut(state, NpcId.Clara, DateSpot.RooftopTea);
        Assert.Contains("It's a date, today!", Right(state, NpcId.Clara));
        Assert.Contains("You're seeing Clara today", Right(state, NpcId.Julian));
        Assert.Contains("16:00-19:00", Right(state, NpcId.Clara));

        state.Romance.Players[0].LastDateDay = state.Clock.DayNumber;
        var clara = RomanceSystem.Of(state, 0, NpcId.Clara);
        (clara.DateWeek, clara.Dates[DateSpot.RooftopTea]) = (state.Clock.Week, 3);
        Assert.Contains("Again tomorrow", Right(state, NpcId.Clara));
        Assert.Contains("x3", Right(state, NpcId.Clara));
        Assert.DoesNotContain("x3", Right(state, NpcId.Julian));
        state.Clock.DayNumber++;
        Assert.Contains("Again on Monday", Right(state, NpcId.Clara));
        Assert.Contains("Free today", Right(state, NpcId.Julian));
    }

    [Fact]
    public void WhatTheyBringIsTickedOnceTheyAreYours()
    {
        (NpcId Id, string[] Perks)[] all =
        [
            (NpcId.MsMercer, ["Vouches for you: -10 Suspicion", "a study sheet, +15 Knowledge"]),
            (NpcId.MrPembrook, ["Dorm inspections always pass", "22:00-23:00 out on his round", "a flask of tea, +25 Stamina"]),
            (NpcId.Clara, ["6 plots watered"]),
            (NpcId.Julian, ["Vouches for you: -10 Suspicion", "instruments tuned, +20% Song Mastery"])
        ];
        foreach (var (id, perks) in all)
        {
            var state = OnATuesday(12, 7);
            foreach (var perk in perks.Append("Front row at recitals: timing 8% kinder")) Assert.False(IsTicked(state, id, perk), $"{id}: {perk}");
            RomanceSystem.SetPartner(state, 0, id, true);
            foreach (var perk in perks.Append("Front row at recitals: timing 8% kinder")) Assert.True(IsTicked(state, id, perk), $"{id}: {perk}");
        }
        Assert.Contains(Right(OnATuesday(12, 9), NpcId.Clara), t => t.Contains("timing 14% kinder with all 4 there"));
    }

    [Fact]
    public void MrPembrooksRoundIsNowOrAlreadyWalked()
    {
        Assert.Contains(Right(OnATuesday(12, 9), NpcId.MrPembrook), t => t.EndsWith("with no trouble"));
        var state = OnATuesday(22, 9);
        Assert.Contains(Right(state, NpcId.MrPembrook), t => t.EndsWith("Now!"));
        state.CurfewPatrol.WalkedPlayerIdsTonight.Add(0);
        Assert.Contains(Right(state, NpcId.MrPembrook), t => t.EndsWith("Walked"));
    }

    [Fact]
    public void AKeepsakeIsASurpriseThenInItsBoxThenInTheRoom()
    {
        foreach (var keepsake in DormKeepsakes.All)
        {
            var state = OnATuesday(12, 9);
            Assert.DoesNotContain(Right(state, keepsake.From), t => t.Contains(keepsake.Label));
            RomanceSystem.SetHearts(state, 0, keepsake.From, 10);
            Assert.Contains($"{keepsake.Label} (boxed)", Right(state, keepsake.From));
            state.DormDecor.Add(new() { Kind = keepsake.Kind });
            Assert.Contains($"{keepsake.Label} (in 204)", Right(state, keepsake.From));
        }
    }

    // Who calls in the morning

    [Fact]
    public void MorningsCanBePlannedFromAnywhereByAnyoneWithTwoPartnersOrMore()
    {
        var state = OnATuesday(12, 0);
        CampusPlaces.Go(state, ZoneId.DormRoom);
        Assert.Contains("Nobody calls yet. People who are together do.", Right(state, NpcId.Clara));
        Assert.False(Plan(NpcId.Clara));

        RomanceSystem.SetPartner(state, 0, NpcId.Clara, true);
        Assert.Contains("Mornings: Clara", Right(state, NpcId.Clara));
        Assert.Contains("35% a day", Right(state, NpcId.Clara));
        Assert.False(Plan(NpcId.Clara));

        RomanceSystem.SetPartner(state, 0, NpcId.Julian, true);
        Assert.Contains("Mornings: in turns, Clara next", Right(state, NpcId.Julian));
        Assert.Contains("Pick one of your partners to change who calls.", Right(state, NpcId.MsMercer));
        Assert.False(Plan(NpcId.MsMercer));
        Assert.True(Plan(NpcId.Julian));
        Assert.Equal(NpcId.Julian, MorningHelp.NextHelper(state, 0));
        Assert.Contains("Mornings: always Julian", Right(state, NpcId.Clara));
        Assert.Contains("Press to have it always be Clara.", Right(state, NpcId.Clara));
        Assert.True(Plan(NpcId.Clara));
        Assert.Equal(NpcId.Clara, state.Romance.Players[0].PinnedMorningHelper);
        Assert.True(Plan(NpcId.Clara));
        Assert.False(state.Romance.Players[0].PinnedMorningHelper.HasValue);
        Assert.True(RpgSimulation.GetDialogue(state, 0) == null);

        bool Plan(NpcId id) => RomanceSystem.Apply(state, 0, new() { Action = RomanceAction.PlanMornings, With = id });
    }

    /// <summary>A guest's choice goes over the wire to the host, and comes back in the next copy of the game.</summary>
    [Fact]
    public void AGuestPlansTheirOwnMorningsThroughTheHost()
    {
        var host = OnATuesday(12, 9, MultiplayerMode.Host, NpcId.Clara, NpcId.Julian);
        foreach (var id in new[] { NpcId.MsMercer, NpcId.MrPembrook }) RomanceSystem.SetPartner(host, 1, id, true);
        foreach (var player in host.Players) player.IsConnected = true;
        var sent = new NetMessage { Type = NetMessage.RomanceType, PlayerId = 1, Romance = new() { Action = RomanceAction.PlanMornings, With = NpcId.MrPembrook } };
        var heard = Protocol.Decode(Protocol.Encode(sent))!;
        Assert.True(CozyLife.Apply(host, 1, heard, []));
        Assert.Equal((null, NpcId.MrPembrook), (host.Romance.Players[0].PinnedMorningHelper, host.Romance.Players[1].PinnedMorningHelper));

        // Somebody the other player is with isn't theirs to send.
        CozyLife.Apply(host, 1, new() { Type = NetMessage.RomanceType, Romance = new() { Action = RomanceAction.PlanMornings, With = NpcId.Clara } }, []);
        Assert.Equal(NpcId.MrPembrook, host.Romance.Players[1].PinnedMorningHelper);
        Assert.Contains("Mornings: always Mr. Pembrook", Right(SaveSystem.Deserialize(SaveSystem.Serialize(host))!, NpcId.MsMercer, player: 1));
    }

    // Two players, two hearts

    [Fact]
    public void InCoopEachPlannerIsAboutItsOwnPlayer()
    {
        var state = OnATuesday(16, 9, MultiplayerMode.Host, NpcId.Clara, NpcId.Julian);
        RomanceSystem.SetHearts(state, 1, NpcId.Clara, 3);
        RomanceSystem.SetHearts(state, 1, NpcId.MrPembrook, 9);
        RomanceSystem.Of(state, 0, NpcId.Clara).TriedGifts.Add("sun_berry");
        GoOut(state, NpcId.Clara, DateSpot.GardenStroll);

        Assert.Contains("With Clara and Julian. No secrets.", Left(state));
        Assert.Contains("With Mr. Pembrook. It shows. You hum now.", Left(state, player: 1));
        Assert.Equal((9, 3), (BigHearts(state, NpcId.Clara), BigHearts(state, NpcId.Clara, 1)));
        Assert.Contains("Sun Berry", Right(state, NpcId.Clara));
        Assert.DoesNotContain("Sun Berry", Right(state, NpcId.Clara, 1));
        Assert.Contains("Friends first", Right(state, NpcId.Clara, 1));
        Assert.True(IsTicked(state, NpcId.MrPembrook, "Dorm inspections always pass", 1));
        Assert.Equal("Garden Stroll with Clara", StudentPlanner.Reminder(state, 0)!.Label);
        Assert.NotEqual(NpcId.Clara, StudentPlanner.Reminder(state, 1)?.With);

        // A guest reads a copy that came over the wire.
        var guest = SaveSystem.Deserialize(SaveSystem.Serialize(state))!;
        foreach (var id in Four) Assert.Equal(Page(state, id, 1), Page(guest, id, 1));
    }

    [Fact]
    public void ReadingItNeverChangesTheGameOrTheSave()
    {
        Assert.Equal(5, Constants.SaveSchemaVersion);
        foreach (var (what, state) in Lives())
        {
            var before = SaveSystem.Serialize(state);
            foreach (var id in Four) Page(state, id);
            PlannerPages.Build(state, 0, PlannerTab.Today);
            Assert.True(before == SaveSystem.Serialize(state), what);
        }
    }

    // The line on Today

    [Fact]
    public void TodayHasOneLineAboutThemAndOnlyWhenThereIsNews()
    {
        var state = OnATuesday(12, 0);
        Assert.True(StudentPlanner.Reminder(state, 0) == null);
        Assert.Equal(StudentPlanner.DailyTasks, StudentPlanner.RowsOn(state, 0, PlannerTab.Today));

        RomanceSystem.SetHearts(state, 0, NpcId.Julian, 8);
        Assert.Equal((MenuIcon.BlossomPin, NpcId.Julian, ""), Line());
        RomanceSystem.SetHearts(state, 0, NpcId.Clara, 5);
        Assert.Equal((MenuIcon.PoliceBadge, NpcId.Clara, "+1 more"), Line());
        GoOut(state, NpcId.Julian, DateSpot.MusicDuet);
        Assert.Equal((MenuIcon.Today, NpcId.Julian, "8:00-21:00"), Line());
        Assert.Equal(StudentPlanner.DailyTasks + 1, StudentPlanner.RowsOn(state, 0, PlannerTab.Today));
        Assert.Contains(PlannerPages.Build(state, 0, PlannerTab.Today, StudentPlanner.DailyTasks).OfType<PanelMark>(), p => p.Lit && p.Area == PlannerLayout.Task(StudentPlanner.DailyTasks));

        // It isn't homework. The badge counts what it always did.
        Assert.Equal(StudentPlanner.DailyTasks, StudentPlanner.Badge(state, 0).Total);
        Assert.Equal(PlannerTab.Hearts, StudentPlanner.PageFor(StudentPlanner.DailyTasks));

        (MenuIcon, NpcId, string) Line() => StudentPlanner.Reminder(state, 0) is { } line ? (line.Icon, line.With, line.When) : default;
    }

    [Fact]
    public void TheRoundIsOnlyMentionedInTheEveningAndOnlyOnce()
    {
        var state = OnATuesday(12, 9, with: NpcId.MrPembrook);
        Assert.True(StudentPlanner.Reminder(state, 0) == null);
        state.Clock.MinuteOfDay = 20 * 60;
        Assert.Equal((MenuIcon.Walk, "22:00-23:00"), StudentPlanner.Reminder(state, 0) is { } line ? (line.Icon, line.When) : default);
        state.CurfewPatrol.WalkedPlayerIdsTonight.Add(0);
        Assert.True(StudentPlanner.Reminder(state, 0) == null);
    }

    [Fact]
    public void ALineThatGoesAwayWhileThePlannerIsOpenTakesNothingWithIt()
    {
        var state = OnATuesday(12, 0);
        var planner = new PlannerState();
        planner.OpenAt(PlannerTab.Today);
        RomanceSystem.SetHearts(state, 0, NpcId.Clara, 2);
        planner.MoveRow(99, StudentPlanner.RowsOn(state, 0, planner.Tab));
        Assert.Equal(StudentPlanner.DailyTasks, planner.Row);
        HaveSeen(state, NpcId.Clara, 2);
        Assert.Single(PlannerPages.Build(state, 0, planner.Tab, planner.Row).OfType<PanelMark>(), p => p.Lit && p.Area == PlannerLayout.Task(StudentPlanner.DailyTasks - 1));

        planner.SelectTab(PlannerTab.Hearts);
        planner.MoveRow(99, StudentPlanner.RowsOn(state, 0, planner.Tab));
        Assert.Equal(Four.Count - 1, planner.Row);
    }
}
