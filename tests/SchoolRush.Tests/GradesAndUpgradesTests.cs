using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

/// <summary>The grade average, the weekly report card and what it is worth, and everything in the dorm and the hallway that shows it.</summary>
public class GradesAndUpgradesTests
{
    private const float Tick = 1f / 30f;
    private static readonly SubjectId[] Subjects = Enum.GetValues<SubjectId>();

    private static GameState New(MultiplayerMode mode = MultiplayerMode.Solo)
    {
        var state = RpgSimulation.CreateNewCampaign(mode, "Sam", mode == MultiplayerMode.Solo ? null : "Jules");
        state.Scene = null;
        foreach (var player in state.Players) player.IsConnected = true;
        return state;
    }

    private static GameState Holding(HonorTier honor, MultiplayerMode mode = MultiplayerMode.Solo)
    {
        var state = New(mode);
        var score = honor switch { HonorTier.DeansList => 95f, HonorTier.HonorRoll => 88f, HonorTier.GoodStanding => 80f, _ => 70f };
        foreach (var subject in Subjects) state.Grades.Scores[subject] = score;
        AcademicRecordSystem.IssueReportCard(state);
        Assert.Equal(honor, state.Grades.Honor);
        state.Grades.Unread.Clear();
        return state;
    }

    private static void Step(GameState state, RpgInputState input = default, int player = 0) =>
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [player] = input }, Tick, []);

    private static List<string> Use(GameState state, string propId, int playerId = 0)
    {
        var player = state.GetPlayer(playerId);
        player.Zone = ZoneId.ClassroomsHallway;
        var prop = PropLayout.For(WillowCreekWorld.GetZone(player.Zone), state).First(p => p.Id == propId);
        var near = new[] { (prop.CenterX, prop.TileY + prop.TileH + 0.3f), (prop.CenterX, prop.TileY - 0.7f) };
        (player.WorldX, player.WorldY) = near.First(at => at.Item2 < WillowCreekWorld.GetZone(player.Zone).Height - 1);
        Assert.True(RpgSimulation.FindNearbyInteractable(state, playerId)?.PropId == propId, $"{propId} is out of reach");
        RpgSimulation.Interact(state, playerId, []);
        List<string> pages = [];
        while (RpgSimulation.GetDialogue(state, playerId) is { } line)
        {
            pages.Add(line.CurrentText);
            RpgSimulation.Interact(state, playerId, []);
            Assert.True(pages.Count < 10, $"{propId} never stops talking");
        }
        return pages;
    }

    [Fact]
    public void EverydayWorkOnlyCountsForSoMuchInADay()
    {
        var state = New();
        for (var i = 0; i < 40; i++) AcademicRecordSystem.Earn(state, SubjectId.Conduct, 1f);
        Assert.Equal(AcademicRecordSystem.StartingScore + AcademicRecordSystem.MostCreditPerDay, AcademicRecordSystem.ScoreOf(state, SubjectId.Conduct));
        Assert.Equal(AcademicRecordSystem.StartingScore, AcademicRecordSystem.ScoreOf(state, SubjectId.Music));

        AcademicRecordSystem.Earn(state, SubjectId.Conduct, -20f);
        Assert.Equal(61f, AcademicRecordSystem.ScoreOf(state, SubjectId.Conduct));
        state.Suspicion = 40f;
        AcademicRecordSystem.StartNewDay(state);
        AcademicRecordSystem.Earn(state, SubjectId.Conduct, 5f);
        Assert.Equal(66f, AcademicRecordSystem.ScoreOf(state, SubjectId.Conduct));
    }

    [Fact]
    public void OnlyTheFirstPaperOfADayGoesOnTheRecord()
    {
        var state = New();
        AcademicRecordSystem.RecordPaper(state, ExamKind.TermExam, "A");
        Assert.Equal(88f, AcademicRecordSystem.ScoreOf(state, SubjectId.Homeroom));
        state.SchoolLife.ClassAttendedToday = true;
        AcademicRecordSystem.RecordPaper(state, ExamKind.TermExam, "A");
        Assert.Equal(88f, AcademicRecordSystem.ScoreOf(state, SubjectId.Homeroom));
        state.SchoolLife.ClassAttendedToday = false;
        AcademicRecordSystem.RecordPaper(state, ExamKind.MorningClass, "F");
        Assert.Equal(82f, AcademicRecordSystem.ScoreOf(state, SubjectId.Homeroom));
    }

    [Fact]
    public void OneCardAWeekPaysTheScholarshipAndStartsANewTerm()
    {
        foreach (var (score, honor, scholarship) in new[] { (95f, HonorTier.DeansList, 100), (88f, HonorTier.HonorRoll, 65), (80f, HonorTier.GoodStanding, 35), (60f, HonorTier.None, 0) })
        {
            var state = New();
            state.Suspicion = 40f;
            foreach (var subject in Subjects) state.Grades.Scores[subject] = score;
            var money = state.Money;
            for (var day = 2; day <= 8; day++)
            {
                Assert.Empty(state.Grades.ReportCards);
                (state.Clock.DayNumber, state.Clock.DayOfWeek) = (day, (DayOfWeekId)((day - 1) % 7));
                SchoolLifeSystems.ResetForNewDay(state);
            }
            var card = Assert.Single(state.Grades.ReportCards);
            Assert.Equal((1, 7, honor, scholarship, score), (card.Term, card.DayNumber, card.Honor, card.Scholarship, card.Scores[SubjectId.Music]));
            Assert.Equal((honor, 2, money + scholarship), (state.Grades.Honor, state.Grades.Term, state.Money));
            Assert.All(Subjects, s => Assert.Equal((score + AcademicRecordSystem.StartingScore) / 2f, AcademicRecordSystem.ScoreOf(state, s)));
        }
    }

    [Fact]
    public void TheCardWaitsForAFreeHandAndIsReadOnce()
    {
        var state = New();
        AcademicRecordSystem.IssueReportCard(state);
        RpgSimulation.Describe(state, 0, "Corkboard", "Dorm", ["Strings and pins."]);
        Step(state);
        Assert.False(SchoolLifeSystems.HasActiveSession(state, 0));
        RpgSimulation.Interact(state, 0, []);
        Step(state);
        Assert.Equal((ActivityKind.ReportCard, ReportView.Issued), (SchoolLifeSystems.GetSession(state, 0)!.Kind, SchoolLifeSystems.GetSession(state, 0)!.Report));

        state = SaveSystem.Deserialize(SaveSystem.Serialize(state))!;
        Assert.Contains(0, state.Grades.Unread);
        Step(state);
        Assert.True(CozyLife.Apply(state, 0, new NetMessage { Type = NetMessage.GradesType, Grades = new GradesRequest() }));
        for (var i = 0; i < 5; i++) Step(state);
        Assert.False(SchoolLifeSystems.HasActiveSession(state, 0));
        Assert.Empty(state.Grades.Unread);
    }

    [Fact]
    public void APencilCardChangesNothing()
    {
        var state = New();
        var (money, scores) = (state.Money, state.Grades.Scores.ToDictionary());
        AcademicRecordSystem.Apply(state, 0, new GradesRequest { Open = true });
        Assert.Equal(ReportView.Preview, SchoolLifeSystems.GetSession(state, 0)!.Report);
        Assert.False(AcademicRecordSystem.CanPreview(state, 0));
        AcademicRecordSystem.Apply(state, 0, new GradesRequest { Open = false });
        Assert.Equal((money, 0, HonorTier.None), (state.Money, state.Grades.ReportCards.Count, state.Grades.Honor));
        Assert.Equal(scores, state.Grades.Scores);
        RpgSimulation.Describe(state, 0, "Corkboard", "Dorm", ["Strings and pins."]);
        AcademicRecordSystem.Apply(state, 0, new GradesRequest { Open = true });
        Assert.False(SchoolLifeSystems.HasActiveSession(state, 0), "nobody reads a report card over somebody talking");
    }

    [Fact]
    public void ANameInBrassDrawsLessSuspicion()
    {
        static float Added(HonorTier honor)
        {
            var state = Holding(honor);
            state.Suspicion = 10f;
            SuspicionSystem.Add(state, 20f, "Out after curfew", []);
            return state.Suspicion - 10f;
        }
        Assert.Equal(Added(HonorTier.None), Added(HonorTier.GoodStanding));
        Assert.Equal(Added(HonorTier.None) * 0.85f, Added(HonorTier.HonorRoll), 3);
        Assert.Equal(Added(HonorTier.HonorRoll), Added(HonorTier.DeansList), 3);
    }

    [Fact]
    public void MrPembrookGoesEasierOnTheHonorRollAndNeverChecksTheDeansList()
    {
        static (DormInspectionResult Result, float Suspicion, int Charm) Inspect(HonorTier honor)
        {
            var state = Holding(honor);
            state.Suspicion = 30f;
            state.Dorm.CorkboardDisguised = false;
            var before = state.Skills[SkillId.Charm].Xp;
            var result = DormCustomization.RunSurpriseInspection(state, 0, attemptCharmTalk: false, []);
            return (result, state.Suspicion - 30f, state.Skills[SkillId.Charm].Xp - before);
        }
        var (plain, honor, dean) = (Inspect(HonorTier.None), Inspect(HonorTier.HonorRoll), Inspect(HonorTier.DeansList));
        Assert.True(!plain.Result.Passed && !plain.Result.PembrookLeniencyApplied && !honor.Result.Passed && honor.Result.PembrookLeniencyApplied);
        Assert.True(honor.Suspicion < plain.Suspicion * 0.85f, $"{honor.Suspicion} is no easier than {plain.Suspicion}");
        Assert.True(dean.Result is { Passed: true, CorkboardExposed: true } && dean.Suspicion < 0f && dean.Charm == 15, $"{dean}");
    }

    [Fact]
    public void MsMercerBringsUpTheDeansListOnceAndThenChatsAsUsual()
    {
        string ChatWithHer(GameState state)
        {
            RomancePresets.Visit(state, NpcId.MsMercer);
            Assert.True(RomanceSystem.Apply(state, 0, new RomanceRequest { Action = RomanceAction.Chat, With = NpcId.MsMercer }));
            var line = RpgSimulation.GetDialogue(state, 0)!.CurrentText;
            state.ActiveDialogueByPlayer[0] = null;
            return line;
        }

        foreach (var knows in new[] { false, true })
        {
            var state = New();
            (state.Clock.DayNumber, state.Clock.DayOfWeek, state.Clock.MinuteOfDay) = (8, DayOfWeekId.Mon, 9 * 60);
            RpgSimulation.RefreshNpcSchedules(state);
            if (knows) RomanceSystem.SetBadge(state, 0, NpcId.MsMercer, true);
            foreach (var subject in Subjects) state.Grades.Scores[subject] = 95f;
            AcademicRecordSystem.IssueReportCard(state);

            Assert.Equal(knows, ChatWithHer(state).Contains("detective"));
            Assert.Contains(ChatWithHer(state), RomanceCatalog.Chats(NpcId.MsMercer, RomanceSystem.BondWith(state, 0, NpcId.MsMercer)));
        }
        var ordinary = Holding(HonorTier.HonorRoll);
        ordinary.Clock.MinuteOfDay = 9 * 60;
        RpgSimulation.RefreshNpcSchedules(ordinary);
        Assert.Contains(ChatWithHer(ordinary), RomanceCatalog.Chats(NpcId.MsMercer, Bond.Stranger));
    }

    [Fact]
    public void ThePlaqueTellsWhoLivesHereAndHowTheyAreDoing()
    {
        var plain = New();
        Assert.Empty(HallwayFittings.NamesInBrass(plain));
        plain.LocalPlayer.Name = "Robin";
        var pages = Use(plain, "hall_honors");
        Assert.Contains("Robin. Standing: Room to Grow. Grade average so far this week: 2.0. Good Standing takes 2.5.", pages[0]);

        foreach (var subject in Subjects) plain.Grades.Scores[subject] = 88f;
        Assert.Contains("3.3. Dean's List takes 3.8.", Use(plain, "hall_honors")[0]);

        var pair = Holding(HonorTier.DeansList, MultiplayerMode.Host);
        Assert.Equal(["Sam", "Jules"], HallwayFittings.NamesInBrass(pair));
        pages = Use(pair, "hall_honors", 1);
        Assert.Contains("Sam and Jules. Standing: Dean's List.", pages[0]);
        Assert.Contains("One term in brass", pages[1]);
    }

    [Fact]
    public void ANameIsCutToFitTheStrip()
    {
        foreach (var (name, room, expected) in new[] { ("Sam", 12, "SAM"), ("Christopher Moltisanti", 12, "CHRISTOPHER"), ("Alexandra Reyes", 12, "A. REYES"), ("Bartholomew", 10, "BARTHOLOME"), ("  ", 12, "") })
        {
            Assert.Equal(expected, HallwayFittings.Engraved(name, room));
            Assert.True(expected.All(c => c == ' ' || CozyArt.Letters.Contains(c)));
        }
    }

    [Fact]
    public void ThreeHarvestsFillThePlanters()
    {
        var state = New();
        Assert.Contains("3 more", Use(state, "hall_planter_1")[0]);
        SchoolLifeSystems.AddInventoryItem(state, GardenSystem.Crops[0].ItemId, GardenSystem.Crops[0].Label, "Fresh.", 3, false);
        var score = AcademicRecordSystem.ScoreOf(state, SubjectId.Agriculture);
        foreach (var planter in new[] { "hall_planter_1", "hall_planter_3" }) Use(state, planter);
        Assert.Equal((2, 1), (state.Campus.HarvestsDonated, CampusUpgrades.TierOf(state, CampusUpgradeKind.HallwayPlanters)));
        Assert.Contains("Uncle Lou", Use(state, "hall_planter_2")[0]);
        Assert.Equal(2, CampusUpgrades.TierOf(state, CampusUpgradeKind.HallwayPlanters));
        Assert.False(SchoolLifeSystems.HasItem(state, GardenSystem.Crops[0].ItemId));
        Assert.True(AcademicRecordSystem.ScoreOf(state, SubjectId.Agriculture) > score);

        var hall = PropLayout.For(WillowCreekWorld.GetZone(ZoneId.ClassroomsHallway), state).Select(p => p.Kind).ToList();
        Assert.Equal((0, 2, 2), (hall.Count(k => k == PropKind.BarePlanter), hall.Count(k => k == PropKind.MarigoldPlanter), hall.Count(k => k == PropKind.LavenderPlanter)));
        Assert.True(Use(state, "hall_planter_1_flowers").Count > 0 && Use(state, "hall_planter_4_flowers").Count > 0);
    }

    [Fact]
    public void EveryTierLooksDifferentAndStandsOnTheSameFloor()
    {
        foreach (var kind in new[] { PropKind.StudyDesk, PropKind.PunchingBag })
        {
            var prop = PropCatalog.Get(kind);
            Assert.Equal(DormCustomization.TopTier - 1, prop.HigherTiers.Count);
            foreach (var facing in prop.Views.Keys)
            {
                var views = Enumerable.Range(1, DormCustomization.TopTier).Select(tier => prop.View(facing, tier)).ToList();
                Assert.Equal(DormCustomization.TopTier, views.Select(v => v.Parts[0].Sprite).Distinct().Count());
                Assert.All(views, v => Assert.Equal((views[0].TileW, views[0].TileH), (v.TileW, v.TileH)));
                Assert.All(views, v => Assert.Equal(views[0].Solids, v.Solids));
            }
        }
    }

    [Fact]
    public void AnUpgradeChangesWhatStandsInTheRoom()
    {
        var state = New();
        state.Money = 9999;
        ZoneProp Prop(string id) => PropLayout.For(WillowCreekWorld.GetZone(ZoneId.DormRoom), state).First(p => p.Id == id);
        var (desk, bag) = (Prop("dorm_desk"), Prop("dorm_bag"));
        var item = SchoolLifeSystems.BlackMarketCatalog.First(i => i.ItemId == "desk_upgrade");
        for (var tier = 2; tier <= DormCustomization.TopTier; tier++)
        {
            Assert.Equal(DormCustomization.DeskName(tier), SchoolLifeSystems.LabelOf(state, item));
            Assert.True(SchoolLifeSystems.TryBuyBlackMarketItem(state, 0, "desk_upgrade", out var message), message);
            Assert.True(DormCustomization.UpgradePunchingBag(state));
            Assert.Equal((tier, DormCustomization.DeskName(tier)), (Prop("dorm_desk").Tier, Prop("dorm_desk").Label));
            Assert.Equal((tier, DormCustomization.BagName(tier)), (Prop("dorm_bag").Tier, Prop("dorm_bag").Label));
            Assert.NotEqual(desk.View.Parts[0].Sprite, Prop("dorm_desk").View.Parts[0].Sprite);
            (desk, bag) = (Prop("dorm_desk"), Prop("dorm_bag"));
        }
        var money = state.Money;
        Assert.False(SchoolLifeSystems.TryBuyBlackMarketItem(state, 0, "desk_upgrade", out _));
        Assert.Equal(money, state.Money);
        Assert.True(DormCustomization.TryMovePlacement(state, "starter_desk", 6, 8, Direction.N, out var moved), moved);
        Assert.Equal(PropCatalog.Get(PropKind.StudyDesk).View(Direction.N, 3).Parts[0].Sprite, Prop("dorm_desk").View.Parts[0].Sprite);
    }

    [Fact]
    public void DecorIsEarnedAndThereIsOneOfEach()
    {
        var milestones = new Dictionary<PropKind, Action<GameState>>
        {
            [PropKind.ChamomilePot] = s => s.Garden.Harvested[CropKind.SunBerry] = 3,
            [PropKind.RecitalPoster] = s => s.Music.Ribbons.Add(new RecitalRibbon { Medal = RecitalMedal.Bronze }),
            [PropKind.HonorRibbonShelf] = s => s.Grades.ReportCards.Add(new ReportCard { Honor = HonorTier.HonorRoll }),
            [PropKind.BunnyCushion] = s => { foreach (var a in s.Animals.Animals) a.Happiness = AnimalSystem.MaxHappiness; },
            [PropKind.FairyLights] = s => { s.Dorm.StudyDeskTier = 3; s.DormDecor.Add(new DormPlacement { Id = "lamp", Kind = PropKind.DormLamp, TileX = 6, TileY = 4 }); s.DormDecor.Add(new DormPlacement { Id = "rug", Kind = PropKind.DormRug, TileX = 6, TileY = 6 }); }
        };
        Assert.Equal(milestones.Keys.Order(), DormCustomization.PlaceableSpecs.Where(s => s.Earned != null && DormKeepsakes.Of(s.Kind) == null).Select(s => s.Kind).Order());
        foreach (var (kind, reach) in milestones)
        {
            var state = New();
            var wall = PropCatalog.Get(kind).Mount == PropMount.Wall;
            var (x, y) = wall ? (0, 6) : (8, 8);
            Assert.False(DormCustomization.CanPlaceAt(state, kind, x, y, out var reason));
            Assert.StartsWith("Not yours yet", reason);
            reach(state);
            (state.ToastMessage, state.ToastTimer) = (null, 0f);
            Step(state);
            var spec = DormCustomization.GetSpec(kind)!;
            Assert.Contains(spec.ItemId, state.Dorm.OwnedDecorIds);
            Assert.Contains(spec.Label, state.ToastMessage!);
            var cozy = DormCustomization.ComputeCozyRating(state);
            Assert.True(DormCustomization.TryPlaceItem(state, kind, x, y, out var message), $"{kind}: {message}");
            Assert.Equal(cozy + spec.CozyPoints, DormCustomization.ComputeCozyRating(state));
            Assert.False(DormCustomization.CanPlaceAt(state, kind, wall ? 0 : 11, wall ? 3 : 8, out reason));
            Assert.Equal("You only have one of those.", reason);
        }
    }

    [Fact]
    public void AGuestReadsTheirOwnCardFromTheHostsRecord()
    {
        var host = New(MultiplayerMode.Host);
        var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");
        void Sync() => Protocol.Decode(Protocol.Encode(new NetMessage { Type = "state_snapshot", Snapshot = RpgSnapshot.Pack(host) }))!.Snapshot!.ApplyToGuest(guest);
        void Ask(bool open) => Assert.True(CozyLife.Apply(host, 1, Protocol.Decode(Protocol.Encode(new NetMessage { Type = NetMessage.GradesType, Grades = new GradesRequest { Open = open } }))!));

        Ask(true);
        Sync();
        Assert.Equal(ReportView.Preview, SchoolLifeSystems.GetSession(guest, 1)!.Report);
        Assert.False(SchoolLifeSystems.HasActiveSession(host, 0) || SchoolLifeSystems.HasActiveSession(guest, 0));
        Ask(false);
        Sync();
        Assert.False(SchoolLifeSystems.HasActiveSession(guest, 1));

        foreach (var subject in Subjects) host.Grades.Scores[subject] = 95f;
        (host.Dorm.StudyDeskTier, host.Dorm.PunchingBagTier) = (3, 2);
        CampusUpgrades.SetTier(host, CampusUpgradeKind.HallwayPlanters, 2);
        AcademicRecordSystem.IssueReportCard(host);
        Step(host);
        Sync();
        Assert.Equal((ActivityKind.ReportCard, ReportView.Issued), (SchoolLifeSystems.GetSession(guest, 1)!.Kind, SchoolLifeSystems.GetSession(guest, 1)!.Report));
        Assert.Equal((HonorTier.DeansList, 4.0f, 3, 2, 2), (guest.Grades.Honor, AcademicRecordSystem.CardFor(guest, ReportView.Issued).Gpa, guest.Dorm.StudyDeskTier, guest.Dorm.PunchingBagTier, CampusUpgrades.TierOf(guest, CampusUpgradeKind.HallwayPlanters)));
        Assert.Equal(["Sam", "Jules"], HallwayFittings.NamesInBrass(guest));

        Ask(false);
        Step(host);
        Sync();
        Assert.True(!SchoolLifeSystems.HasActiveSession(guest, 1) && SchoolLifeSystems.HasActiveSession(host, 0), "each of them puts their own card away");
        Assert.Equal([0], host.Grades.Unread);
    }

    [Fact]
    public void TheF9MenuReadsTheCardAndEndsTheTerm()
    {
        var state = New();
        var menu = new PlaytestMenu((_, _) => { }, _ => { }, _ => "On") { Tab = PlaytestTab.Cozy };
        void Click(string name) => menu.Build(state).Controls.First(c => c.Name == name).Click!();

        Click("grades:preview");
        Assert.Equal(ReportView.Preview, SchoolLifeSystems.GetSession(state, 0)!.Report);
        Assert.True(menu.Build(state).Controls.First(c => c.Name == "grades:stamp").Click == null, "not while a card is open");
        AcademicRecordSystem.Apply(state, 0, new GradesRequest());
        for (var i = 0; i < 3; i++) StateDials.CozyGroups.SelectMany(g => g.Dials).First(d => d.Label == "Every subject").Turn(state, 1);
        Click("grades:stamp");
        Step(state);
        Assert.Equal((ReportView.Issued, HonorTier.HonorRoll), (SchoolLifeSystems.GetSession(state, 0)!.Report, state.Grades.Honor));
    }
}
