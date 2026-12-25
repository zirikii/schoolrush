using SchoolRush.Core;

namespace SchoolRush.Tests;

public sealed class CampaignPlaythroughTests
{
    /// <summary>Who each of the three players spends their afternoons with. Everybody leaves a different friend out.</summary>
    private static readonly NpcId[][] Afternoons =
    [
        [NpcId.UncleLou, NpcId.Nadia, NpcId.Tessa],
        [NpcId.Danny, NpcId.Tessa, NpcId.Nadia],
        [NpcId.Tessa, NpcId.UncleLou, NpcId.Danny]
    ];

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

            foreach (var friend in Afternoons[pick])
            {
                GoToBed(player, state);
                var offer = StoryPlan.TrainingWith(state, friend) ?? throw new InvalidOperationException($"{friend} has nothing to teach");
                // The last answer to an offer is "not today"
                var trainee = new CampaignPlayer(state) { Pick = line => line.Choices[^1].Contains("oday", StringComparison.Ordinal) || line.Choices[^1].Contains("omorrow", StringComparison.Ordinal) || line.Choices[^1].Contains("another day", StringComparison.Ordinal) ? Math.Min(pick, 1) : pick };
                if (friend is NpcId.Tessa) trainee.Go(ZoneId.Courtyard);
                if (friend is NpcId.Danny) trainee.TalkToFollower();
                else trainee.Talk(friend);
                Assert.True(StoryPlan.Played(state, offer), $"{offer}");
                if (state.LocalPlayer.Zone is ZoneId.Courtyard or ZoneId.Rooftop) player.Go(ZoneId.ClassroomsHallway);
            }
            Assert.Equal(SceneId.AfterCurfew, StoryPlan.EveningScene(state));
            player.Go(ZoneId.DormRoom);
            player.Use("dorm_bed");
            Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.TrainAndLevelUp));
            Assert.True(StoryPlan.IsReady(state, MilestoneId.RooftopShowdown));
            player.Go(ZoneId.ClassroomsHallway);
            player.Go(ZoneId.Rooftop);
            player.Talk(NpcId.Rocco);
            player.Fight(CombatEncounterId.RooftopShowdown);

            GoToBed(player, state);
            player.Talk(NpcId.Nadia);
            player.Go(ZoneId.Courtyard);
            player.Talk(NpcId.Tessa);
            player.Go(ZoneId.ClassroomsHallway);
            player.Go(ZoneId.Rooftop);
            player.TalkToFollower();
            player.Go(ZoneId.ClassroomsHallway);
            player.Go(ZoneId.DormRoom);
            player.Use("dorm_corkboard");
            if (pick == 2)
            {
                Assert.True(StoryPlan.PinIsDue(state), "asking for more proof leaves the board open");
                new CampaignPlayer(state).Use("dorm_corkboard");
            }
            GoToBed(player, state);
            Assert.True(StoryPlan.MercerIsDue(state));
            player.Talk(NpcId.MsMercer);
            GoToBed(player, state);
            player.Go(ZoneId.Courtyard);
            var raider = new CampaignPlayer(state) { Pick = line => line.Choices[^1].Contains("a minute", StringComparison.Ordinal) ? Math.Min(pick, 1) : pick };
            raider.Talk(NpcId.Rocco);
            player.Fight(CombatEncounterId.GangHangoutRaid);

            player.Go(ZoneId.Courtyard);
            GoToBed(player, state);
            Assert.True(StoryPlan.DannyIsAway(state));
            player.Talk(NpcId.MsMercer);
            player.Go(ZoneId.Courtyard);
            player.Talk(NpcId.Danny);

            Assert.Equal("Setting Up the Fair", StoryPlan.Next(state).Title);
            player.Talk(NpcId.Nadia);
            Assert.True(StoryPlan.Played(state, SceneId.LanternNight));
            Assert.Equal((ZoneId.DormRoom, true), (state.LocalPlayer.Zone, StoryPlan.IsReady(state, MilestoneId.SchoolFairFinale)));
            player.Go(ZoneId.ClassroomsHallway);
            player.Go(ZoneId.Courtyard);
            player.Use("courtyard_fair_arch");
            Assert.True(StoryPlan.Played(state, SceneId.FairOpens));
            player.Fight(CombatEncounterId.SchoolFairFinale);
            Assert.True(StoryPlan.Played(state, SceneId.Goodbyes) && state.Act1Victory is { Showing: true });
            RpgSimulation.DismissAct1Victory(state);
            player.Go(ZoneId.ClassroomsHallway);
            Assert.Equal(9, CaseBoard.CompletedCount(state.CaseBoard));
            Assert.False(player.Fights[0].Won, "nobody beats Rocco the first time");
            foreach (var fight in new[] { CombatEncounterId.RooftopShowdown, CombatEncounterId.GangHangoutRaid, CombatEncounterId.SchoolFairFinale })
                Assert.True(player.Fights.Count(f => f.Id == fight && f.Won) == 1, $"{fight} was not won");
            Console.WriteLine($"Answer {pick + 1}: {player.Seconds:0} seconds at the controls and {player.Words} words to read, ending {state.Clock.FormatDayStamp()} {state.Clock.FormatTime()}");
            Console.WriteLine($"Answer {pick + 1} fights: {string.Join(", ", player.Fights.Select(f => $"{f.Id} {(f.Won ? "won" : "lost")} in {f.Seconds:0}s"))}");
        }
    }

    /// <summary>The bot behind auto-play finds its own way from the goals alone, whoever it leaves out and however badly it fights.</summary>
    [Fact]
    public void AutoPlayGetsThroughTheWholeActAndWinsItsFightsFairly()
    {
        foreach (var (skill, seed) in new[] { (BotSkill.Brawler, 0), (BotSkill.Average, 1), (BotSkill.Skilled, 2), (BotSkill.Average, 3) })
        {
            var state = RpgSimulation.CreateNewCampaign();
            SceneDirector.StartOpening(state);
            var player = new AutoPlayer(state, skill, seed) { Pick = _ => seed % 3, LeftOut = StoryPlan.Training[seed].Friend };
            Assert.True(player.PlayUntil(s => s.Act1Victory is { Showing: false }, 3600f), $"{skill.Name} is stuck at {StoryRunner.Describe(state)}");
            Assert.True(state.WorldFlags.Contains("act1_complete"));
            Assert.False(StoryPlan.Played(state, StoryPlan.Training[seed].Scene));
            foreach (var fight in new[] { CombatEncounterId.RooftopShowdown, CombatEncounterId.GangHangoutRaid, CombatEncounterId.SchoolFairFinale })
                Assert.True(player.Fights.Count(f => f.Id == fight && f.Won) == 1, $"{skill.Name} did not win {fight}");
        }
    }

    /// <summary>Goes to bed because the story says so, and comes back out to the hallway the next morning.</summary>
    private static void SleepOnIt(CampaignPlayer player, GameState state, MilestoneId next)
    {
        Assert.True(StoryPlan.WaitsForTomorrow(state, next), $"{next} did not wait");
        GoToBed(player, state);
        Assert.True(StoryPlan.IsReady(state, next), $"{next} is still not ready in the morning");
    }

    private static void GoToBed(CampaignPlayer player, GameState state)
    {
        if (state.LocalPlayer.Zone != ZoneId.ClassroomsHallway) player.Go(ZoneId.ClassroomsHallway);
        player.Go(ZoneId.DormRoom);
        player.Use("dorm_bed");
        player.Go(ZoneId.ClassroomsHallway);
    }
}
