using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class SchoolLifeTests
{
    [Fact]
    public void MorningClassAndWeeklyQuizSupportLegitimateStudyingAndHints()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        var events = new List<SimSoundEvent>();

        // Study twice at Dorm Study Desk to unlock Study Hints.
        SchoolLifeSystems.StudyLegitimately(state, 0, "Dorm Study Desk", events);
        SchoolLifeSystems.StudyLegitimately(state, 0, "Dorm Study Desk", events);
        Assert.True(SchoolLifeSystems.HasStudyHint(state));

        state.Clock.DayOfWeek = DayOfWeekId.Fri;
        state.Clock.MinuteOfDay = 9 * 60;
        Assert.True(SchoolLifeSystems.IsMorningClassWindow(state.Clock));
        Assert.Equal(ExamKind.WeeklyQuiz, SchoolLifeSystems.RecommendedExamKind(state.Clock));

        var exam = SchoolLifeSystems.StartExam(state, 0);
        for (var i = 0; i < 3; i++)
        {
            var q = exam.CurrentQuestion!;
            Assert.True(SchoolLifeSystems.SubmitLegitimateAnswer(state, 0, q.CorrectIndex, events));
        }

        Assert.True(exam.Completed);
        Assert.Equal("A", exam.FinalGrade);
        Assert.Equal(1, state.ExamsPassed);
        Assert.Equal(1, state.SchoolLife.QuizzesPassed);
    }

    [Fact]
    public void StudyVsCheatMinigamesHandleCribSheetPassNoteAndPartnerDistraction()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        state.Sidekick.Recruited = true;
        var events = new List<SimSoundEvent>();
        var exam = SchoolLifeSystems.StartExam(state, 0, ExamKind.TermExam);

        // 1. Partner Distraction locks Ms. Mercer away!
        Assert.True(SchoolLifeSystems.AttemptCheat(state, 0, CheatMethod.PartnerDistraction, events));
        Assert.True(exam.DistractionTimer > 0f);
        Assert.True(exam.MercerLookingAway);

        // 2. Crib Sheet Peek in sweet spot while Mercer is distracted succeeds!
        exam.PeekMeterPos = 0.50f;
        Assert.True(SchoolLifeSystems.AttemptCheat(state, 0, CheatMethod.CribSheetPeek, events));
        Assert.Equal(1, exam.CheatsSucceeded);

        // 3. Pass the Note in matching direction succeeds!
        Assert.True(SchoolLifeSystems.AttemptCheat(state, 0, CheatMethod.PassTheNote, events, exam.PassNoteTargetDir));
        Assert.Equal(2, exam.CheatsSucceeded);

        // 4. Mistimed Crib Sheet Peek while Mercer is watching spikes Suspicion!
        exam.DistractionTimer = 0f;
        exam.MercerCycleTimer = 4.0f; // Mercer watching!
        var susBefore = state.Suspicion;
        Assert.False(SchoolLifeSystems.AttemptCheat(state, 0, CheatMethod.CribSheetPeek, events));
        Assert.True(state.Suspicion > susBefore);
        Assert.Equal(1, exam.CheatsCaught);
        Assert.True(exam.Completed);
    }

    [Fact]
    public void FailingExamRaisesSuspicionWithoutHardFailingAct1()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        var events = new List<SimSoundEvent>();
        var exam = SchoolLifeSystems.StartExam(state, 0, ExamKind.WeeklyQuiz);

        for (var i = 0; i < 3; i++)
        {
            var wrong = (exam.CurrentQuestion!.CorrectIndex + 1) % 3;
            SchoolLifeSystems.SubmitLegitimateAnswer(state, 0, wrong, events);
        }

        Assert.True(exam.Completed);
        Assert.Equal("F", exam.FinalGrade);
        Assert.Equal(1, state.SchoolLife.QuizzesFailed);
        Assert.True(state.Suspicion > 0f);
        Assert.False(state.WorldFlags.Contains("act1_failed"));
        Assert.Equal(MilestoneId.TransferArrival, CaseBoard.ActiveMilestone(state.CaseBoard).Id);
    }

    [Fact]
    public void AllFourAfterSchoolClubsAndThreeOddJobsGrantExpectedRewards()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        var events = new List<SimSoundEvent>();
        var baseMaxHp = state.LocalPlayer.MaxHp;

        foreach (ClubKind club in Enum.GetValues<ClubKind>())
        {
            var drill = SchoolLifeSystems.StartClubDrill(state, 0, club);
            for (var i = 0; i < 3; i++)
            {
                drill.CursorPos = 0.50f; // Dead-center golden beat!
                Assert.True(SchoolLifeSystems.TapClubDrill(state, 0, events));
            }
            Assert.True(drill.Completed);
            Assert.Contains(club.ToString(), state.ClubsJoined);
        }

        Assert.Contains("club_music_perk", state.WorldFlags);
        Assert.Contains("club_photo_perk", state.WorldFlags);
        Assert.True(state.LocalPlayer.MaxHp > baseMaxHp, "Martial Arts club should raise MaxHp");
        Assert.True(SchoolLifeSystems.HasItem(state, "cafeteria_bento"), "Arcade/Cooking club should grant Bento");

        // All 3 Odd Jobs award pocket money and XP.
        var cashBefore = state.Money;
        state.LocalPlayer.Stamina = state.LocalPlayer.MaxStamina;
        Assert.True(SchoolLifeSystems.DoOddJob(state, 0, OddJobKind.LibraryShelving, out _, events));
        Assert.True(SchoolLifeSystems.DoOddJob(state, 0, OddJobKind.CourtyardFlyers, out _, events));
        Assert.True(SchoolLifeSystems.DoOddJob(state, 0, OddJobKind.JanitorAssist, out _, events));
        Assert.True(state.Money >= cashBefore + 105);
    }

    [Fact]
    public void FriendshipHeartsUnlockGameplayPerksAndGiftsWorkOncePerDay()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        var events = new List<SimSoundEvent>();
        SchoolLifeSystems.AddInventoryItem(state, "mint_gift_box", "Willow Mint Tin", "Gift", 2, false);

        Assert.True(SchoolLifeSystems.GiveGift(state, 0, NpcId.Tessa, "mint_gift_box", events));
        Assert.False(SchoolLifeSystems.GiveGift(state, 0, NpcId.Tessa, "mint_gift_box", events), "Cannot gift same NPC twice in one day");

        SchoolLifeSystems.AddFriendship(state, NpcId.Tessa, 25, events);
        Assert.True(SchoolLifeSystems.HasFriendshipPerk(state, NpcId.Tessa));
        Assert.True(SchoolLifeSystems.GetTotalDiscountPercent(state) >= 10);

        // Hearts cap cleanly at 5.
        SchoolLifeSystems.AddFriendship(state, NpcId.Tessa, 500, events);
        Assert.Equal(SchoolLifeSystems.MaxFriendshipHearts, state.Npcs.First(n => n.Id == NpcId.Tessa).FriendshipHearts);
    }

    [Fact]
    public void TessaBlackMarketAppliesCharmAndFriendshipDiscountsAndEquipsGadgets()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        state.Money = 500;
        var events = new List<SimSoundEvent>();

        var item = SchoolLifeSystems.BlackMarketCatalog.First(i => i.ItemId == "walkie_talkie");
        var basePrice = SchoolLifeSystems.GetEffectivePrice(state, item);

        SkillSystem.AwardXp(state, SkillId.Charm, 160);
        SchoolLifeSystems.AddFriendship(state, NpcId.Tessa, 50);
        var discountedPrice = SchoolLifeSystems.GetEffectivePrice(state, item);
        Assert.True(discountedPrice < basePrice);

        Assert.True(SchoolLifeSystems.TryBuyBlackMarketItem(state, 0, "walkie_talkie", out _, events));
        Assert.True(SchoolLifeSystems.HasItem(state, "walkie_talkie"));
        Assert.Equal("walkie_talkie", state.LocalPlayer.EquippedGadget ?? "");
        Assert.True(DormCustomization.HasUnhiddenContraband(state));

        // Buy Disguise Blazer -> cuts Suspicion gain by 20%.
        Assert.True(SchoolLifeSystems.TryBuyBlackMarketItem(state, 0, "disguise_blazer", out _, events));
        Assert.True(SchoolLifeSystems.HasItem(state, "disguise_blazer"));

        // Buy Lockpick Set -> unlocks ShedGate even at Stealth Lv 1!
        Assert.True(SchoolLifeSystems.TryBuyBlackMarketItem(state, 0, "lockpick_set", out _, events));
        var courtyard = WillowCreekWorld.GetZone(ZoneId.Courtyard);
        var shedPortal = courtyard.Portals.First(pt => pt.TargetZone == ZoneId.GangHangout);
        state.LocalPlayer.Zone = ZoneId.Courtyard;
        Assert.True(RpgSimulation.TryTransferZone(state, state.LocalPlayer, shedPortal, events));
        Assert.Equal(ZoneId.GangHangout, state.LocalPlayer.Zone);
    }

    [Fact]
    public void TwoPlayerCoopSupportsIndependentActivitiesAndPartnerExamDistraction()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Host, "Sam", "Jules");
        state.Money = 300;
        var events = new List<SimSoundEvent>();

        // P1 runs Music Club while P2 shops at Tessa's Black Market simultaneously!
        var p1Drill = SchoolLifeSystems.StartClubDrill(state, 0, ClubKind.Music);
        SchoolLifeSystems.OpenBlackMarket(state, 1);

        Assert.Equal(ActivityKind.ClubDrill, SchoolLifeSystems.GetSession(state, 0)?.Kind);
        Assert.Equal(ActivityKind.BlackMarket, SchoolLifeSystems.GetSession(state, 1)?.Kind);
        Assert.True(SchoolLifeSystems.TryBuyBlackMarketItem(state, 1, "chalk_smoke_bomb", out _, events));
        Assert.False(p1Drill.Completed);

        // Now P1 takes an exam while Co-op P2 is in ClassroomsHallway -> Partner Distraction succeeds!
        state.GetPlayer(0).Zone = ZoneId.ClassroomsHallway;
        state.GetPlayer(1).Zone = ZoneId.ClassroomsHallway;
        var exam = SchoolLifeSystems.StartExam(state, 0, ExamKind.WeeklyQuiz);
        Assert.True(SchoolLifeSystems.AttemptCheat(state, 0, CheatMethod.PartnerDistraction, events));
        Assert.True(exam.DistractionTimer > 0f);
    }

    [Fact]
    public void Slice2StateSurvivesJsonSaveLoadRoundTrip()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        state.Money = 400;
        DormCustomization.ToggleCorkboardDisguise(state, 0);
        DormCustomization.UpgradeStudyDesk(state);
        DormCustomization.TryPlaceItem(state, PropKind.DormLamp, 6, 4, out _);
        SchoolLifeSystems.StudyLegitimately(state, 0, "Dorm Desk");
        SchoolLifeSystems.TryBuyBlackMarketItem(state, 0, "chalk_smoke_bomb", out _);
        SchoolLifeSystems.AddFriendship(state, NpcId.Tessa, 45);

        var json = SaveSystem.Serialize(state);
        var loaded = SaveSystem.Deserialize(json);
        Assert.True(loaded != null);
        Assert.True(loaded!.Dorm.CorkboardDisguised);
        Assert.Equal(2, loaded.Dorm.StudyDeskTier);
        Assert.True(loaded.SchoolLife.Knowledge > 0);
        Assert.True(SchoolLifeSystems.HasItem(loaded, "chalk_smoke_bomb"));
        Assert.Equal(2, loaded.Npcs.First(n => n.Id == NpcId.Tessa).FriendshipHearts);
    }
}
