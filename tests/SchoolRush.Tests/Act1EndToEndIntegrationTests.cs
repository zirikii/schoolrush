using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public sealed class Act1EndToEndIntegrationTests
{
    [Fact]
    public void TessaBlackMarketPurchasesPopulateAndConsumeCombatHotbarStockWhileKeepingStarterKitUsable()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        state.Money = 500;
        var events = new List<SimSoundEvent>();

        Assert.Equal(0, CombatSystem.GetGadgetStockCount(state, GadgetKind.ChalkCloud));
        Assert.Equal(0, CombatSystem.GetGadgetStockCount(state, GadgetKind.WalkieDecoy));
        Assert.Equal(0, CombatSystem.GetGadgetStockCount(state, GadgetKind.StinkPellet));
        Assert.Equal(0, CombatSystem.GetGadgetStockCount(state, GadgetKind.HallPassFlash));

        Assert.True(SchoolLifeSystems.TryBuyBlackMarketItem(state, 0, "chalk_smoke_bomb", out _, events));
        Assert.Equal(0, state.LocalPlayer.HotbarIndex);
        Assert.Equal(1, CombatSystem.GetGadgetStockCount(state, GadgetKind.ChalkCloud));

        Assert.True(SchoolLifeSystems.TryBuyBlackMarketItem(state, 0, "walkie_talkie", out _, events));
        Assert.Equal(1, state.LocalPlayer.HotbarIndex);
        Assert.Equal(1, CombatSystem.GetGadgetStockCount(state, GadgetKind.WalkieDecoy));

        Assert.True(SchoolLifeSystems.TryBuyBlackMarketItem(state, 0, "stink_pellet", out _, events));
        Assert.Equal(2, state.LocalPlayer.HotbarIndex);
        Assert.Equal(1, CombatSystem.GetGadgetStockCount(state, GadgetKind.StinkPellet));

        Assert.True(SchoolLifeSystems.TryBuyBlackMarketItem(state, 0, "fake_hall_pass", out _, events));
        Assert.Equal(3, state.LocalPlayer.HotbarIndex);
        Assert.Equal(1, CombatSystem.GetGadgetStockCount(state, GadgetKind.HallPassFlash));

        var combat = CombatSystem.StartEncounter(state, CombatEncounterId.RooftopShowdown, 0, events);
        var pc = combat.GetOrCreatePlayerCombat(0);

        // Using stocked Chalk-Cloud Smoke Bomb consumes the Black Market charge & deploys overcharged cloud
        Assert.True(CombatSystem.UseGadget(state, combat, state.LocalPlayer, GadgetKind.ChalkCloud, events));
        Assert.Equal(0, CombatSystem.GetGadgetStockCount(state, GadgetKind.ChalkCloud));
        Assert.True(combat.AreaEffects.Any(a => a.Kind == AreaEffectKind.ChalkCloud && a.Duration > 3.5f));

        // Walkie-Talkie is reusable gear so it stays stocked after use
        Assert.True(CombatSystem.UseGadget(state, combat, state.LocalPlayer, GadgetKind.WalkieDecoy, events));
        Assert.Equal(1, CombatSystem.GetGadgetStockCount(state, GadgetKind.WalkieDecoy));

        // Starter Chalk Cloud remains usable once cooldown finishes even at 0 Black Market stock
        pc.GadgetCooldowns[GadgetKind.ChalkCloud] = 0f;
        Assert.True(CombatSystem.UseGadget(state, combat, state.LocalPlayer, GadgetKind.ChalkCloud, events));
    }

    [Fact]
    public void FullAct1VerticalSliceEndToEndLoopAndSaveLoadRoundTrip()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo, "Sam Reyes");
        state.Money = 300;
        var events = new List<SimSoundEvent>();

        // 1. Dorm customization + disguised corkboard (Slice 2)
        DormCustomization.ToggleCorkboardDisguise(state, 0, events);
        Assert.True(state.Dorm.CorkboardDisguised);
        Assert.True(DormCustomization.TryPlaceItem(state, PropKind.DormLamp, 4, 3, out _, events));
        Assert.True(DormCustomization.UpgradeStudyDesk(state, events));

        // 2. Tessa Black Market purchase -> stocked combat gadget
        Assert.True(SchoolLifeSystems.TryBuyBlackMarketItem(state, 0, "chalk_smoke_bomb", out _, events));
        Assert.Equal(1, CombatSystem.GetGadgetStockCount(state, GadgetKind.ChalkCloud));

        // 3. Morning Homeroom + Study-vs-Cheat Exam (Slice 2)
        state.SchoolLife.Knowledge = 70;
        var exam = SchoolLifeSystems.StartExam(state, 0, ExamKind.WeeklyQuiz);
        Assert.True(exam != null);
        for (var i = 0; i < 3; i++)
        {
            var q = exam!.CurrentQuestion!;
            Assert.True(SchoolLifeSystems.SubmitLegitimateAnswer(state, 0, q.CorrectIndex, events));
        }
        Assert.True(exam!.Completed);
        Assert.True(state.ExamsPassed >= 1);
        SchoolLifeSystems.CloseSession(state, 0);

        // 4. Curfew Stealth after 22:00 with Warden Mr. Pembrook's yellow flashlight cone (Slice 2)
        state.Clock.MinuteOfDay = Constants.CurfewMinute + 15;
        state.LocalPlayer.Zone = ZoneId.ClassroomsHallway;
        state.LocalPlayer.WorldX = 14.5f;
        state.LocalPlayer.WorldY = 9.5f;
        state.LocalPlayer.IsSneaking = true;
        CurfewStealth.Step(state, 0.25f, events);
        Assert.True(state.CurfewPatrol.Active);
        var cone = CurfewStealth.ComputeFlashlightConePoints(state.CurfewPatrol, WillowCreekWorld.GetZone(ZoneId.ClassroomsHallway), state, 16);
        Assert.True(cone.Count >= 16);

        // Complete Act 1 opening beats & clues (Milestones 1..4) so Courtyard Ambush unlocks cleanly
        CaseBoard.CompleteMilestone(state, MilestoneId.TransferArrival, 0, events);
        CaseBoard.AddClue(state, "badge_stolen", "Uncle Lou's Badge Dossier", "Red Chalk Syndicate clue.", ZoneId.ClassroomsHallway, 0);
        CaseBoard.CompleteMilestone(state, MilestoneId.HandlerBriefing, 0, events);
        CaseBoard.AddClue(state, "mercer_probation", "Ms. Mercer's Warning", "Keep grades up.", ZoneId.ClassroomsHallway, 0);
        CaseBoard.CompleteMilestone(state, MilestoneId.CaughtCheating, 0, events);
        CaseBoard.AddClue(state, "locker_whisper", "Danny's Locker Tip", "Rocco runs the Courtyard.", ZoneId.ClassroomsHallway, 0);
        CaseBoard.CompleteMilestone(state, MilestoneId.CoverForSidekick, 0, events);

        // 5. Early Rocco Courtyard Ambush -> intentional loss wakes up without hard Game Over!
        state.CurfewPatrol.Active = false;
        var early = CombatSystem.StartEncounter(state, CombatEncounterId.EarlyBullyAmbush, 0, events);
        state.LocalPlayer.Hp = 0f;
        early.GetOrCreatePlayerCombat(0).Downed = true;
        CombatSystem.Step(state, new Dictionary<int, RpgInputState>(), 0.05f, events);
        Assert.False(early.Active);
        Assert.False(early.LastOutcomeVictory);
        Assert.True(state.LocalPlayer.Hp > 0f);
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.EarlyBullyBeatdown));

        // 6. Training Montage -> Level up Combat to Lv 4 & Investigation to Lv 2
        while (SkillSystem.GetLevel(state, SkillId.Combat) < 4)
        {
            SkillSystem.AwardXp(state, SkillId.Combat, 65, events);
        }
        while (SkillSystem.GetLevel(state, SkillId.Investigation) < 2)
        {
            SkillSystem.AwardXp(state, SkillId.Investigation, 65, events);
        }
        Assert.True(SkillSystem.GetLevel(state, SkillId.Combat) >= 4);
        CaseBoard.CompleteMilestone(state, MilestoneId.TrainAndLevelUp, 0, events);

        // 7. Rooftop Showdown vs Rocco -> use Tessa's Chalk Bomb & win!
        var roof = CombatSystem.StartEncounter(state, CombatEncounterId.RooftopShowdown, 0, events);
        Assert.True(CombatSystem.UseGadget(state, roof, state.LocalPlayer, GadgetKind.ChalkCloud, events));
        foreach (var e in roof.Enemies) e.Hp = 0f;
        CombatSystem.Step(state, new Dictionary<int, RpgInputState>(), 0.05f, events);
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.RooftopShowdown));
        Assert.True(state.WorldFlags.Contains("shed_gate_unlocked"));

        // 8. Gang Hangout Raid -> defeat Syndicate Lieutenant & discover Viper's ledger
        var raid = CombatSystem.StartEncounter(state, CombatEncounterId.GangHangoutRaid, 0, events);
        foreach (var e in raid.Enemies) e.Hp = 0f;
        CombatSystem.Step(state, new Dictionary<int, RpgInputState>(), 0.05f, events);
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.GangLeaderLead));

        // 9. School Fair Maze Finale vs Viper Crane -> fire Confetti Cannon & recover Mayor's Star Badge!
        var finale = CombatSystem.StartEncounter(state, CombatEncounterId.SchoolFairFinale, 0, events);
        Assert.True(finale.FairMaze != null);
        SchoolFairMaze.FireConfettiCannon(state, finale, events, manual: true);
        foreach (var e in finale.Enemies) e.Hp = 0f;
        CombatSystem.Step(state, new Dictionary<int, RpgInputState>(), 0.1f, events);
        CombatSystem.Step(state, new Dictionary<int, RpgInputState>(), 0.1f, events);
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.SchoolFairFinale));
        Assert.True(state.WorldFlags.Contains("act1_complete"));
        Assert.True(state.Inventory.Any(i => i.ItemId == "mayors_star_badge"));
        Assert.True(new ScenePlayer(state).PlayScene(SceneId.Goodbyes));
        Assert.True(state.Act1Victory != null && state.Act1Victory.Showing);
        Assert.False(state.Inventory.Any(i => i.ItemId == "mayors_star_badge"), "the badge goes back in its case");

        // 10. Full cross-slice JSON Save/Load round-trip!
        var json = SaveSystem.Serialize(state);
        var loaded = SaveSystem.Deserialize(json);
        Assert.True(loaded != null);
        Assert.True(loaded!.Dorm.CorkboardDisguised);
        Assert.True(loaded.Dorm.StudyDeskTier >= 2);
        Assert.True(loaded.ExamsPassed >= 1);
        Assert.True(loaded.WorldFlags.Contains("act1_complete"));
        Assert.True(loaded.Act1Victory != null);
        Assert.True(loaded.Inventory.Any(i => i.ItemId == "group_photo"));
    }

    [Fact]
    public void AllTenCastMembersMapToExactAct1CharacterSheetRows()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Host, "Sam Reyes", "Jules Park");
        Assert.Equal(0, state.GetPlayer(0).SpriteRow);
        Assert.Equal(1, state.GetPlayer(1).SpriteRow);

        var expectedRows = new Dictionary<NpcId, int>
        {
            [NpcId.UncleLou] = 2,
            [NpcId.MsMercer] = 3,
            [NpcId.Danny] = 4,
            [NpcId.Rocco] = 5,
            [NpcId.MrPembrook] = 6,
            [NpcId.Tessa] = 7,
            [NpcId.Nadia] = 8,
            [NpcId.ViperCrane] = 9
        };

        foreach (var (id, row) in expectedRows)
        {
            var npc = state.Npcs.FirstOrDefault(n => n.Id == id);
            Assert.True(npc != null);
            Assert.Equal(row, npc!.SpriteRow);
        }
    }
}
