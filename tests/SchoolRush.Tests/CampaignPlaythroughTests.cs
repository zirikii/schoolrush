using SchoolRush.Core;

namespace SchoolRush.Tests;

public sealed class CampaignPlaythroughTests
{
    [Fact]
    public void TheWholeStoryCanBePlayedFromCivicDayToTheEndOfAct1()
    {
        for (var answer = 0; answer < 3; answer++)
        {
            var pick = answer;
            var state = RpgSimulation.CreateNewCampaign();
            SceneDirector.StartOpening(state);
            var player = new CampaignPlayer(state) { Pick = _ => pick };
            player.Listen();

            player.Go(ZoneId.ClassroomsHallway);
            player.Talk(NpcId.UncleLou);
            Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.HandlerBriefing));
            player.Talk(NpcId.MsMercer);
            Assert.True(state.Sidekick.Recruited);
            player.Go(ZoneId.DormRoom);
            player.Use("dorm_bed");
            Assert.Equal((2, "07:00"), (state.Clock.DayNumber, state.Clock.FormatTime()));

            player.Go(ZoneId.ClassroomsHallway);
            player.Go(ZoneId.Courtyard);
            player.Use("courtyard_bench");
            Assert.True(StoryPlan.BandPracticeIsDue(state));
            player.Go(ZoneId.ClassroomsHallway);
            player.Talk(NpcId.Nadia);
            SleepOnIt(player, state, MilestoneId.EarlyBullyBeatdown);
            player.Go(ZoneId.Courtyard);
            player.Talk(NpcId.Rocco);
            player.Fight(CombatEncounterId.EarlyBullyAmbush, win: false);
            Assert.Equal(ZoneId.Rooftop, state.LocalPlayer.Zone);

            for (var i = 0; i < 20 && !CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.TrainAndLevelUp); i++) player.Use("roof_bag");
            SleepOnIt(player, state, MilestoneId.RooftopShowdown);
            player.Go(ZoneId.Rooftop);
            player.Talk(NpcId.Rocco);
            player.Fight(CombatEncounterId.RooftopShowdown);

            SleepOnIt(player, state, MilestoneId.GangLeaderLead);
            player.Go(ZoneId.Courtyard);
            player.Go(ZoneId.GangHangout);
            player.Use("gang_lockbox");
            player.Fight(CombatEncounterId.GangHangoutRaid);

            player.Go(ZoneId.Courtyard);
            SleepOnIt(player, state, MilestoneId.SchoolFairFinale);
            player.Go(ZoneId.Courtyard);
            player.Use("courtyard_fair_arch");
            player.Fight(CombatEncounterId.SchoolFairFinale);
            Assert.Equal(9, CaseBoard.CompletedCount(state.CaseBoard));
            Console.WriteLine($"Answer {pick + 1}: {player.Seconds:0} seconds at the controls and {player.Words} words to read, ending {state.Clock.FormatDayStamp()} {state.Clock.FormatTime()}");
        }
    }

    /// <summary>Goes to bed because the story says so, and comes back out to the hallway the next morning.</summary>
    private static void SleepOnIt(CampaignPlayer player, GameState state, MilestoneId next)
    {
        Assert.True(StoryPlan.WaitsForTomorrow(state, next), $"{next} did not wait");
        if (state.LocalPlayer.Zone != ZoneId.ClassroomsHallway) player.Go(ZoneId.ClassroomsHallway);
        player.Go(ZoneId.DormRoom);
        player.Use("dorm_bed");
        Assert.True(StoryPlan.IsReady(state, next), $"{next} is still not ready in the morning");
        player.Go(ZoneId.ClassroomsHallway);
    }
}
