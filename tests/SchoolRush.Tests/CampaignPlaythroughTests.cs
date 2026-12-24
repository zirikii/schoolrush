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
            player.Talk(NpcId.Danny);
            Assert.True(state.Sidekick.Recruited);

            player.Go(ZoneId.Courtyard);
            player.Talk(NpcId.Rocco);
            player.Fight(CombatEncounterId.EarlyBullyAmbush, win: false);

            player.Go(ZoneId.ClassroomsHallway);
            player.Go(ZoneId.Rooftop);
            for (var i = 0; i < 20 && !CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.TrainAndLevelUp); i++) player.Use("roof_bag");
            player.Talk(NpcId.Rocco);
            player.Fight(CombatEncounterId.RooftopShowdown);

            player.Go(ZoneId.ClassroomsHallway);
            player.Go(ZoneId.Courtyard);
            player.Go(ZoneId.GangHangout);
            player.Use("gang_lockbox");
            player.Fight(CombatEncounterId.GangHangoutRaid);

            player.Go(ZoneId.Courtyard);
            player.Use("courtyard_fair_arch");
            player.Fight(CombatEncounterId.SchoolFairFinale);
            Assert.Equal(9, CaseBoard.CompletedCount(state.CaseBoard));
            Console.WriteLine($"Answer {pick + 1}: {player.Seconds:0} seconds at the controls and {player.Words} words to read, ending {state.Clock.FormatDayStamp()} {state.Clock.FormatTime()}");
        }
    }
}
