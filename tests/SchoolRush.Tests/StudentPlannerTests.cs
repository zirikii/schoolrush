using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

/// <summary>What the planner and its badge say, whether it all fits on the page, and how the rest of the school talks about a player's day.</summary>
public class StudentPlannerTests
{
    private const float Dt = 1f / 60f;

    private static GameState New(MultiplayerMode mode = MultiplayerMode.Solo)
    {
        var state = RpgSimulation.CreateNewCampaign(mode, "Sam", mode == MultiplayerMode.Solo ? null : "Jules");
        state.Scene = null;
        foreach (var player in state.Players) player.IsConnected = true;
        return state;
    }

    private static GameState With(string garden, GameState? state = null)
    {
        state ??= New();
        GardenPresets.All.First(p => p.Id == garden).Apply(state);
        return state;
    }

    private static void Finish(GameState state, params MilestoneId[] milestones)
    {
        foreach (var node in state.CaseBoard.Milestones.Where(m => milestones.Contains(m.Id))) (node.Completed, node.CompletedDay) = (true, 1);
    }

    private static void StampReportCard(GameState state, float score)
    {
        foreach (var subject in Enum.GetValues<SubjectId>()) state.Grades.Scores[subject] = score;
        AcademicRecordSystem.IssueReportCard(state);
        state.Grades.Unread.Clear();
    }

    /// <summary>A long and very successful stay in Willow Creek, with every list on every page as long as it gets.</summary>
    private static GameState AfterAWholeYear()
    {
        var state = StoryRunner.JumpTo(Act1Sequences.Find("8.3.3")!.Value.Stop, new());
        state.Clock.DayNumber = 364;
        foreach (var kind in Enum.GetValues<CampusUpgradeKind>()) CampusUpgrades.SetTier(state, kind, CampusUpgrades.TopTier(kind));
        With("stages", state);
        foreach (var crop in GardenSystem.Crops) state.Garden.Harvested[crop.Kind] = 9999;
        state.Garden.WateringCan = GardenSystem.FullCan;
        (state.Animals.HayBales, state.Animals.EggsWaiting, state.Animals.CloverWaiting) = (999, 99, 99);
        for (var term = 1; term <= 30; term++) StampReportCard(state, 100f);
        state.Music.RankPoints = 9999;
        state.Music.Readiness = 100f;
        foreach (var song in MusicSystem.Songs)
            state.Music.Songs[song.Id] = new() { Mastery = 100f, TimesPracticed = 999, BestAccuracy = 1f, BestMedal = RecitalMedal.StandingOvation };
        var medals = Enum.GetValues<RecitalMedal>().Where(m => m != RecitalMedal.None).ToArray();
        for (var i = 0; i < 40; i++) state.Music.Ribbons.Add(new() { DayNumber = 300 + i, Medal = medals[i % medals.Length], Medley = i % 2 == 0 });
        (state.Dorm.StudyDeskTier, state.Dorm.PunchingBagTier) = (DormCustomization.TopTier, DormCustomization.TopTier);
        state.Suspicion = Constants.MaxSuspicion;
        return state;
    }

    private static IEnumerable<(string What, GameState State)> Days()
    {
        yield return ("a new game", New());
        foreach (var preset in GardenPresets.All) yield return ($"garden {preset.Id}", With(preset.Id));
        yield return ("ripe with everything open", With("ripe", With("stages")));
        foreach (var (sequence, stop) in Act1Sequences.Stops) yield return (sequence.CodeOf(stop), StoryRunner.JumpTo(stop, new()));
        yield return ("a whole year", AfterAWholeYear());
        var broke = New();
        (broke.Money, broke.Animals.HayBales, broke.Animals.TroughFilled, broke.Suspicion) = (0, 0, false, 45f);
        yield return ("out of hay", broke);
        foreach (var score in new[] { 0f, 71f, 80f, 88f, 96f })
        {
            var graded = New();
            StampReportCard(graded, score);
            yield return ($"a term of {score}", graded);
        }
        for (var day = 1; day <= 14; day++)
        {
            var week = New();
            (week.Clock.DayNumber, week.Clock.DayOfWeek, week.Clock.Week) = (day, (DayOfWeekId)((day - 1) % 7), 1 + (day - 1) / 7);
            (week.Clock.MinuteOfDay, week.Music.Readiness) = (18 * 60, day % 2 == 0 ? 80f : 12f);
            RpgSimulation.RefreshNpcSchedules(week);
            yield return ($"day {day}", week);
        }
    }

    private static bool Within(UiRect inner, UiRect outer) =>
        inner.X >= outer.X && inner.Y >= outer.Y && inner.Right <= outer.Right && inner.Bottom <= outer.Bottom;

    // -------------------------------------------------------------------------
    // What it says
    // -------------------------------------------------------------------------

    [Fact]
    public void TodayStartsUndoneAndEachThingTicksItsOwnLine()
    {
        var state = With("fresh");
        Assert.Equal(StudentPlanner.DailyTasks, StudentPlanner.Today(state, 0).Count);
        Assert.DoesNotContain(StudentPlanner.Today(state, 0), t => t.IsDone);

        state.SchoolLife.ClassAttendedToday = true;
        AssertDone(MenuIcon.ReportCard);
        foreach (var plot in state.Garden.Plots.Take(3)) (plot.Crop, plot.Watered) = (CropKind.SunBerry, true);
        AssertDone(MenuIcon.ReportCard, MenuIcon.Garden);
        state.Animals.TroughFilled = true;
        foreach (var animal in state.Animals.Animals) animal.PettedToday = true;
        AssertDone(MenuIcon.ReportCard, MenuIcon.Garden, MenuIcon.Animals);
        state.Music.PracticedToday = true;
        AssertDone(MenuIcon.ReportCard, MenuIcon.Garden, MenuIcon.Animals, MenuIcon.MusicRoom);
        foreach (var npc in StudentPlanner.StillToGreet(state, 0).Where(n => !RomanceSystem.IsCandidate(n.Id)).Take(StudentPlanner.FriendsADay).ToList()) npc.TalkedToday = true;
        AssertDone(MenuIcon.ReportCard, MenuIcon.Garden, MenuIcon.Animals, MenuIcon.MusicRoom, MenuIcon.Talk);
        state.SchoolLife.GiftedToday.Add(NpcId.Danny);
        Assert.True(StudentPlanner.Badge(state, 0).IsAllDone);

        void AssertDone(params MenuIcon[] icons) => Assert.Equal(icons, StudentPlanner.Today(state, 0).Where(t => t.IsDone).Select(t => t.Icon));
    }

    [Fact]
    public void TheGardenLineAndTheBadgeFollowTheBeds()
    {
        var state = With("fresh");
        Assert.Equal(("Bare", PlannerTone.Quiet), Sign());
        foreach (var plot in state.Garden.Plots.Take(4)) plot.Crop = CropKind.SunBerry;
        Assert.Equal(("4 dry", PlannerTone.Waiting), Sign());
        foreach (var plot in state.Garden.Plots.Take(4)) plot.Watered = true;
        Assert.Equal(("OK", PlannerTone.Good), Sign());
        state.Garden.Plots[0].DaysGrown = 3;
        Assert.Equal(("1 ripe", PlannerTone.Calling), Sign());
        Assert.Equal((3, 1, 0), StudentPlanner.Beds(state));

        // A bed that isn't there yet has nothing in it to look after.
        state.Garden.Plots[^1].Crop = CropKind.SweetRadish;
        Assert.False(GardenSystem.IsOpen(state, GardenSystem.PlotCount - 1));
        Assert.Equal((3, 1, 0), StudentPlanner.Beds(state));

        (string, PlannerTone) Sign() => StudentPlanner.Badge(state, 0) is var badge ? (badge.Garden, badge.GardenTone) : default;
    }

    [Fact]
    public void TheBadgeShowsTheLetterAndHowTheBandIsDoing()
    {
        var state = New();
        foreach (var subject in Enum.GetValues<SubjectId>()) state.Grades.Scores[subject] = 95f;
        Assert.Equal(AcademicRecordSystem.LetterFor(95f), StudentPlanner.Badge(state, 0).Letter);
        state.Music.Readiness = 42f;
        Assert.Equal(("42%", PlannerTone.Waiting), Band());
        state.Music.PracticedToday = true;
        Assert.Equal(("Done", PlannerTone.Good), Band());

        (state.Clock.DayOfWeek, state.Clock.MinuteOfDay, state.Music.Readiness) = (DayOfWeekId.Fri, 18 * 60, 80f);
        Assert.True(Recitals.IsCalling(state));
        Assert.Equal(("Show!", PlannerTone.Calling), Band());

        // An evening on the stage is a day's music too, with or without practice.
        (state.Music.Readiness, state.Music.PracticedToday) = (0f, false);
        state.Music.Ribbons.Add(new() { DayNumber = state.Clock.DayNumber, Medal = RecitalMedal.Bronze });
        Assert.Equal(("Done", PlannerTone.Good), Band());
        Assert.True(StudentPlanner.Today(state, 0)[3].IsDone);

        (string, PlannerTone) Band() => StudentPlanner.Badge(state, 0) is var badge ? (badge.Music, badge.MusicTone) : default;
    }

    [Fact]
    public void InCoopEachPlayerHasTheirOwnHellosAndPresents()
    {
        var state = New(MultiplayerMode.Host);
        RomanceSystem.Chat(state, 1, NpcId.Clara);
        Assert.Contains(StudentPlanner.StillToGreet(state, 0), n => n.Id == NpcId.Clara);
        Assert.DoesNotContain(StudentPlanner.StillToGreet(state, 1), n => n.Id == NpcId.Clara);
        RomanceSystem.Of(state, 1, NpcId.Julian).LastGiftDay = state.Clock.DayNumber;
        Assert.Equal((false, true), (StudentPlanner.Today(state, 0)[^1].IsDone, StudentPlanner.Today(state, 1)[^1].IsDone));

        // A guest's copy of the game comes over the wire, and its planner has to say the same.
        var guest = SaveSystem.Deserialize(SaveSystem.Serialize(state))!;
        Assert.Equal(StudentPlanner.Today(state, 1), StudentPlanner.Today(guest, 1));
        Assert.Equal(StudentPlanner.Badge(state, 1), StudentPlanner.Badge(guest, 1));
    }

    [Fact]
    public void LookingNeverChangesTheGameOrTheSave()
    {
        Assert.Equal(5, Constants.SaveSchemaVersion);
        var state = AfterAWholeYear();
        RomanceSystem.Of(state, 0, NpcId.Clara);
        var before = SaveSystem.Serialize(state);
        foreach (var tab in PlannerState.Tabs) PlannerPages.Build(state, 0, tab);
        StudentPlanner.Badge(state, 0);
        Assert.Equal(before, SaveSystem.Serialize(state));
    }

    /// <summary>Four real mornings, with the work done for real and a night's sleep after each.</summary>
    [Fact]
    public void AFewDaysOfChoresFillsTheListEveryDayAndEmptiesItEveryNight()
    {
        var state = With("fresh");
        var letters = new List<string>();
        for (var day = 1; day <= 4; day++)
        {
            Assert.Equal(day, state.Clock.DayNumber);
            Assert.False(StudentPlanner.Badge(state, 0).IsAllDone);
            Assert.False(StudentPlanner.Today(state, 0)[2].IsDone, $"the animals are done before breakfast on day {day}");

            for (var i = 0; i < 3; i++)
            {
                var plot = state.Garden.Plots[i];
                if (plot.Crop != null && GardenSystem.StageOf(state, i) == CropStage.Ready)
                {
                    Assert.Contains("ripe", StudentPlanner.Badge(state, 0).Garden);
                    plot.Crop = null;
                }
                if (plot.Crop == null) (plot.Crop, plot.DaysGrown) = (CropKind.SweetRadish, 0);
                plot.Watered = true;
            }
            Assert.True(StudentPlanner.Today(state, 0)[1].IsDone);

            state.Animals.TroughFilled = true;
            foreach (var animal in AnimalSystem.Residents(state).ToList())
            {
                (state.LocalPlayer.Zone, state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (ZoneId.SchoolGarden, animal.WorldX, animal.WorldY);
                Assert.True(GardenSystem.Apply(state, 0, new() { Action = GardenAction.PetAnimal, AnimalId = animal.Id }), $"{animal.Id} could not be petted");
            }
            Assert.True(StudentPlanner.Today(state, 0)[2].IsDone);

            SchoolLifeSystems.StudyLegitimately(state, 0, "Desk");
            Assert.True(StudentPlanner.Today(state, 0)[0].IsDone);
            letters.Add(StudentPlanner.OverallLetter(state));

            (state.LocalPlayer.Zone, state.Scene) = (ZoneId.DormRoom, null);
            RpgSimulation.Sleep(state, 0, []);
            state.Scene = null;
        }
        Assert.Contains("ripe", string.Join(' ', StudentPlanner.Badge(state, 0).Garden, StudentPlanner.Today(state, 0)[1].Count));
        Assert.NotEqual(letters[0], letters[^1]);
    }

    // -------------------------------------------------------------------------
    // Opening it and turning the pages
    // -------------------------------------------------------------------------

    [Fact]
    public void TheTabsGoRoundBothWaysAndItAlwaysOpensOnToday()
    {
        Assert.Equal(Enum.GetValues<PlannerTab>(), PlannerState.Tabs);
        var planner = new PlannerState();
        planner.Toggle();
        var seen = new List<PlannerTab>();
        for (var i = 0; i < PlannerState.Tabs.Length; i++, planner.StepTab(1)) seen.Add(planner.Tab);
        Assert.Equal(PlannerState.Tabs, seen);
        Assert.Equal(PlannerTab.Today, planner.Tab);
        planner.StepTab(-1);
        Assert.Equal(PlannerTab.Hearts, planner.Tab);
        planner.Toggle();
        Assert.False(planner.Open);
        planner.Toggle();
        Assert.Equal((true, PlannerTab.Today, 0), (planner.Open, planner.Tab, planner.Row));
        planner.MoveRow(-1, StudentPlanner.DailyTasks);
        Assert.Equal(0, planner.Row);
        planner.MoveRow(99, StudentPlanner.DailyTasks);
        Assert.Equal(StudentPlanner.DailyTasks - 1, planner.Row);
        planner.StepTab(1);
        Assert.Equal(0, planner.Row);
    }

    [Fact]
    public void EveryLineOfTodayLeadsToThePageThatIsAboutIt()
    {
        var tasks = StudentPlanner.Today(New(), 0);
        for (var row = 0; row < tasks.Count; row++)
        {
            PlannerTab? expected = tasks[row].Icon switch
            {
                MenuIcon.ReportCard => PlannerTab.Grades,
                MenuIcon.Garden or MenuIcon.Animals => PlannerTab.Garden,
                MenuIcon.MusicRoom => PlannerTab.Music,
                _ => null
            };
            Assert.Equal(expected, StudentPlanner.PageFor(row));
        }
    }

    [Fact]
    public void ItStaysInTheBagWhileSomethingElseIsGoingOn()
    {
        var state = New();
        Assert.True(StudentPlanner.CanOpen(state, 0));
        RpgSimulation.OpenDialogue(state, 0, "danny", new("Danny", "", default), ["Hello!"]);
        Assert.False(StudentPlanner.CanOpen(state, 0));

        state = New();
        SchoolLifeSystems.StartExam(state, 0);
        Assert.False(StudentPlanner.CanOpen(state, 0));

        state = New();
        SceneDirector.Start(state, SceneId.PopQuiz, 0);
        Assert.False(StudentPlanner.CanOpen(state, 0));

        state = New();
        CombatSystem.StartEncounter(state, CombatEncounterId.RooftopShowdown, 0, []);
        Assert.False(StudentPlanner.CanOpen(state, 0));
    }

    [Fact]
    public void JOpensItAndOldSettingsGetAKeyThatIsFree()
    {
        Assert.Equal("J", new GameSettings().KeyName(GameAction.Planner));
        Assert.Contains(GameAction.Planner, GameSettings.BindableActions);

        var old = new GameSettings();
        old.Bindings.Remove(GameAction.Planner);
        old.Bindings[GameAction.Bell] = "J";
        var loaded = GameSettings.FromJson(old.ToJson());
        Assert.Equal("J", loaded.KeyName(GameAction.Bell));
        Assert.NotEqual("J", loaded.KeyName(GameAction.Planner));
        Assert.Equal(loaded.Bindings.Count, loaded.Bindings.Values.Distinct(StringComparer.OrdinalIgnoreCase).Count());

        Assert.True(loaded.TryBind(GameAction.Planner, "K"));
        Assert.Equal("K", GameSettings.FromJson(loaded.ToJson()).KeyName(GameAction.Planner));
    }

    // -------------------------------------------------------------------------
    // Room for everything
    // -------------------------------------------------------------------------

    [Fact]
    public void EveryPageOfEveryKindOfDayFitsAndNothingLiesOnAnythingElse()
    {
        var wrong = (from day in Days() from tab in PlannerState.Tabs from trouble in WhatDoesNotFit($"{tab}, {day.What}", PlannerPages.Build(day.State, 0, tab)) select trouble).ToList();
        Assert.True(wrong.Count == 0, string.Join('\n', wrong.Take(20)));
    }

    /// <summary>Everything on two pages that leaves its page, hangs over a panel, lies on something else or can't be written.</summary>
    internal static List<string> WhatDoesNotFit(string what, IReadOnlyList<PlannerMark> marks)
    {
        var pages = new[] { PlannerLayout.LeftPage, PlannerLayout.RightPage }.Select(p => p.Inset(PlannerLayout.Margin - 4)).ToArray();
        var wrong = new List<string>();
        var (panels, onTop) = (marks.Where(m => m.IsBackground).ToList(), marks.Where(m => !m.IsBackground).ToList());
        wrong.AddRange(marks.Where(m => !pages.Any(p => Within(m.Area, p))).Select(m => $"{what}: {m} leaves its page"));
        wrong.AddRange(from mark in onTop from panel in panels where mark.Area.Overlaps(panel.Area) && !Within(mark.Area, panel.Area.Inset(2)) select $"{what}: {mark} hangs over the edge of {panel}");
        wrong.AddRange(marks.OfType<TextMark>().Where(t => t.Text.Any(c => c is < ' ' or > '~')).Select(t => $"{what}: \"{t.Text}\" has a letter that no font here has"));
        foreach (var layer in new[] { panels, onTop })
            for (var i = 0; i < layer.Count; i++)
                for (var j = i + 1; j < layer.Count; j++)
                    if (layer[i].Area.Overlaps(layer[j].Area)) wrong.Add($"{what}: {layer[i]} lies on {layer[j]}");
        return wrong;
    }

    [Fact]
    public void AllSixTabsAndTheirLabelsFit()
    {
        Assert.Equal(PlannerLayout.MostTabs, PlannerState.Tabs.Length);
        for (var i = 0; i < PlannerLayout.MostTabs; i++)
        {
            var tab = PlannerLayout.Tab(i);
            Assert.True(tab.X >= PlannerLayout.Window.X && tab.Right <= PlannerLayout.Window.Right, $"tab {i} sticks out");
            if (i > 0) Assert.False(tab.Overlaps(PlannerLayout.Tab(i - 1)));
            Assert.False(tab.Overlaps(PlannerLayout.LeftPage));
        }
        foreach (var label in PlannerState.Tabs.Select(PlannerState.Label))
        {
            var (icon, textX) = HudLayout.ButtonFace(PlannerLayout.Tab(0), label);
            Assert.True(icon.X >= PlannerLayout.Tab(0).X + 4 && textX + label.Length * HudLayout.LabelAdvance <= PlannerLayout.Tab(0).Right - 4, $"{label} is too long for its tab");
        }
        Assert.Equal(PlannerState.Tabs.Length, PlannerState.Tabs.Select(MenuIcons.For).Distinct().Count());
        Assert.False(PlannerLayout.LeftPage.Overlaps(PlannerLayout.RightPage));
        Assert.False(PlannerLayout.Keys.Overlaps(PlannerLayout.Close));
        Assert.True(Within(PlannerLayout.Task(StudentPlanner.DailyTasks), PlannerLayout.Inside(PlannerLayout.LeftPage)));
    }

    [Fact]
    public void TheBadgeKeepsClearOfTheHudAndItsWordsKeepClearOfEachOther()
    {
        var area = HudLayout.PlannerBadge();
        Assert.True(HudLayout.HudWidgetsFitAndAvoidOverlap());
        Assert.False(area.Overlaps(DialogueLayout.Panel));

        string[] keys = ["J", "F12", "OemP"];
        (string Letter, string Garden, string Music)[] signs = [("A+", "18 ripe", "Show!"), ("C-", "18 dry", "100%"), ("F", "Bare", "Done")];
        foreach (var key in keys)
            foreach (var (letter, garden, music) in signs)
            {
                UiRect[] parts =
                [
                    PlannerLayout.Badge.Icon(area), PlannerLayout.Badge.Title(area), HudLayout.KeyCap(PlannerLayout.Badge.Key(area, key)), PlannerLayout.Badge.Count(area, "6/6"),
                    PlannerLayout.Badge.Sign(area, 0), PlannerLayout.Badge.SignText(area, 0, letter), PlannerLayout.Badge.Sign(area, 1), PlannerLayout.Badge.SignText(area, 1, garden),
                    PlannerLayout.Badge.Sign(area, 2), PlannerLayout.Badge.SignText(area, 2, music)
                ];
                for (var i = 0; i < parts.Length; i++)
                {
                    Assert.True(Within(parts[i], area.Inset(5)), $"part {i} of the badge is on its frame with {key}, {garden}, {music}");
                    for (var j = i + 1; j < parts.Length; j++) Assert.False(parts[i].Overlaps(parts[j]), $"parts {i} and {j} of the badge touch with {key}, {garden}, {music}");
                }
            }
    }

    // -------------------------------------------------------------------------
    // What people say about it
    // -------------------------------------------------------------------------

    private static IEnumerable<(NpcId Id, CampusNews News, bool Knows, string Line)> EveryRemark()
    {
        foreach (var knows in new[] { false, true })
        {
            var state = New();
            if (knows)
            {
                state = StoryRunner.JumpTo(Act1Sequences.Find("8.3.3")!.Value.Stop, new());
                foreach (var id in RomanceSystem.Candidates) RomanceSystem.SetHearts(state, 0, id, RomanceSystem.MaxHearts);
            }
            foreach (var id in Enum.GetValues<NpcId>())
                foreach (var news in Enum.GetValues<CampusNews>())
                    if (CampusChatter.RemarkOf(state, 0, id, news) is { } line) yield return (id, news, knows, line);
        }
    }

    [Fact]
    public void EveryRemarkFitsTheWoodFrameAndEveryoneHasPlentyToSay()
    {
        var remarks = EveryRemark().ToList();
        foreach (var (id, news, _, line) in remarks)
        {
            Assert.True(DialogueLayout.Wrap(line, DialogueLayout.TextChars).Count <= 4, $"{id} on {news} is too long for the panel: \"{line}\"");
            Assert.True(line.All(c => c is >= ' ' and <= '~'), $"{id} on {news} has a letter no font here has");
        }
        foreach (var id in new[] { NpcId.UncleLou, NpcId.Danny, NpcId.Rocco, NpcId.Nadia, NpcId.MsMercer, NpcId.MrPembrook, NpcId.Clara, NpcId.Julian })
            Assert.True(remarks.Where(r => r.Id == id).Select(r => r.News).Distinct().Count() >= 5, $"{id} has little to say");
        Assert.DoesNotContain(remarks, r => r.Id is NpcId.Tessa or NpcId.ViperCrane);
    }

    [Fact]
    public void NobodyGivesTheBadgeAwayOrFlirtsBeforeTheyKnow()
    {
        string[] secret = ["detective", "officer", "police", "badge", "undercover", "alias", "cover", "patrol"];
        string[] sweet = ["darling", "my dear", "sweetheart", "love you", "kiss", "favourite person", "beautiful", "handsome", "date", "heart"];
        foreach (var (id, news, knows, line) in EveryRemark())
        {
            if (knows || id == NpcId.UncleLou) continue;
            Assert.False(secret.Concat(sweet).Any(w => line.Contains(w, StringComparison.OrdinalIgnoreCase)), $"{id} on {news} knows too much: \"{line}\"");
        }
    }

    [Fact]
    public void NewsIsOnlyNewsWhileItIsTrue()
    {
        var state = With("fresh");
        Assert.Empty(CampusChatter.NewsOf(state));
        foreach (var id in Enum.GetValues<NpcId>()) Assert.True(CampusChatter.LineFor(state, 0, id) == null);

        With("ripe", state);
        state.Animals.TroughFilled = true;
        state.Animals.Animals[0].PettedToday = true;
        (state.SchoolLife.ClassAttendedToday, state.Music.PracticedToday) = (true, true);
        Assert.Equal([CampusNews.RipeBeds, CampusNews.HappyHens, CampusNews.WentToClass, CampusNews.BandPractice], CampusChatter.NewsOf(state));

        // Over a few days everything gets its turn, and so does the usual line.
        var heard = new HashSet<string?>();
        for (var day = 1; day <= 5; day++)
        {
            state.Clock.DayNumber = day;
            heard.Add(CampusChatter.LineFor(state, 0, NpcId.Danny));
        }
        Assert.Equal(5, heard.Count);
        Assert.Contains(null, heard);
    }

    [Fact]
    public void ANewRibbonAndANewHonorComeFirstAndThenGoStale()
    {
        var state = With("ripe");
        StampReportCard(state, 90f);
        for (var later = 0; later <= CampusChatter.StaysFresh; later++, state.Clock.DayNumber++)
            Assert.Equal(CampusChatter.RemarkOf(state, 0, NpcId.Nadia, CampusNews.HonorRoll)!, CampusChatter.LineFor(state, 0, NpcId.Nadia)!);
        state.Music.Ribbons.Add(new() { DayNumber = state.Clock.DayNumber, Medal = RecitalMedal.Silver });
        Assert.Equal(CampusChatter.RemarkOf(state, 0, NpcId.Nadia, CampusNews.Recital)!, CampusChatter.LineFor(state, 0, NpcId.Nadia)!);
        state.Clock.DayNumber += CampusChatter.StaysFresh + 1;
        Assert.DoesNotContain(CampusNews.Recital, CampusChatter.NewsOf(state));
        Assert.Contains(CampusNews.HonorRoll, CampusChatter.NewsOf(state));
    }

    /// <summary>Walks up to people and presses the button, as a player would.</summary>
    [Fact]
    public void PeopleSayItOutLoudInTheirOwnVoicesAtTheBottomOfTheScreen()
    {
        var state = StoryRunner.JumpTo(Act1Sequences.Find("8.3.3")!.Value.Stop, new());
        With("ripe", state);
        state.Suspicion = 0f;
        state.Music.Ribbons.Add(new() { DayNumber = state.Clock.DayNumber, Medal = RecitalMedal.Gold });
        foreach (var id in new[] { NpcId.UncleLou, NpcId.Danny, NpcId.Rocco })
        {
            Assert.True(RomancePresets.CanVisit(state, id), $"{id} is not about");
            RomancePresets.Visit(state, id);
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = new(InteractPressed: true, HotbarSelect: -1) }, Dt, []);
            var line = RpgSimulation.GetDialogue(state, 0);
            Assert.Equal(CampusChatter.RemarkOf(state, 0, id, CampusNews.Recital)!, line!.CurrentText);
            Assert.Equal(SceneCast.KeyOf(state, id), line.Who!);
            while (RpgSimulation.GetDialogue(state, 0) != null) RpgSimulation.Interact(state, 0, []);
        }

        RomancePresets.Visit(state, NpcId.Clara);
        Assert.True(RomanceSystem.Apply(state, 0, new() { Action = RomanceAction.Chat, With = NpcId.Clara }));
        Assert.Equal(CampusChatter.RemarkOf(state, 0, NpcId.Clara, CampusNews.Recital)!, RpgSimulation.GetDialogue(state, 0)!.CurrentText);
    }

    [Fact]
    public void InCoopOnlyThePlayerWhoShowedTheBadgeIsAnOfficer()
    {
        var state = New(MultiplayerMode.Host);
        RomanceSystem.SetHearts(state, 1, NpcId.Clara, RomanceSystem.MaxHearts);
        Assert.DoesNotContain("officer", CampusChatter.RemarkOf(state, 0, NpcId.Clara, CampusNews.RipeBeds)!);
        Assert.Contains("officer", CampusChatter.RemarkOf(state, 1, NpcId.Clara, CampusNews.RipeBeds)!);
    }

    [Fact]
    public void RoccoIsARivalUntilTheRoofAndHisHaikuScan()
    {
        var state = New();
        Assert.Contains("rematch", CampusChatter.RemarkOf(state, 0, NpcId.Rocco, CampusNews.RipeBeds)!);
        Finish(state, MilestoneId.RooftopShowdown);
        foreach (var news in new[] { CampusNews.Recital, CampusNews.HonorRoll, CampusNews.RipeBeds, CampusNews.HappyHens })
            Assert.Equal(3, CampusChatter.RemarkOf(state, 0, NpcId.Rocco, news)!.Split(" / ").Length);
    }
}
