using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

/// <summary>Every place a playtest can start from is reachable, is where it says it is, and carries on from there.</summary>
public sealed class PlaytestJumpTests
{
    private static readonly SceneId[] AllScenes = Enum.GetValues<SceneId>();

    [Fact]
    public void EverySequenceOfTheStoryboardIsListedOnceAndInOrder()
    {
        string[] storyboard =
        [
            "P.1", "P.2", "P.3", "1.1", "1.2", "1.3", "1.4", "2.1", "2.2", "2.3", "3.1", "3.2", "3.3", "3.4", "4.1", "4.2",
            "5.1", "5.2", "5.3", "6.1", "6.2", "7.1", "7.2", "8.1", "8.2", "8.3"
        ];
        Assert.Equal(storyboard, Act1Sequences.All.Select(s => s.Code).ToArray());
        Assert.True(Act1Sequences.All.All(s => Act1Sequences.Chapters.Any(c => c.Chapter == s.Chapter)));
        // A scene somebody adds without giving it a place in the menu fails here.
        foreach (var scene in AllScenes)
            Assert.Equal(1, new[] { Act1Sequences.OwnerOf(scene) != null, RomanceEvents.OwnerOf(scene) != null, RomanceDates.SpecOf(scene) != null }.Count(owns => owns));
        Assert.Equal("2.3", Act1Sequences.OwnerOf(SceneId.RoccoShakedown)!.Code);
    }

    [Fact]
    public void EveryStopIsReachedWithEveryAnswerAndIsStillThereAfterSavingAndLoading()
    {
        foreach (var (sequence, stop) in Act1Sequences.Stops)
        {
            for (var answer = 0; answer < 3; answer++)
            {
                var where = $"{sequence.CodeOf(stop)} {stop.Name}, answer {answer + 1}";
                var state = StoryRunner.JumpTo(stop, new StoryChoices(answer, StoryPlan.Training[answer].Friend));
                Assert.True(stop.IsHere(state), where);
                Assert.True(Act1Sequences.Current(state) != null, where);

                var loaded = SaveSystem.Deserialize(SaveSystem.Serialize(state));
                Assert.True(loaded != null && stop.IsHere(loaded), $"{where}: not there any more after loading");
                for (var i = 0; i < 120; i++) RpgSimulation.Step(loaded!, new Dictionary<int, RpgInputState> { [0] = new(HotbarSelect: -1) }, ScenePlayer.TickSeconds, []);
                Assert.True(loaded!.LocalPlayer.Hp > 0f, where);
            }
        }
    }

    [Fact]
    public void TheMainStopOfASequenceIsItsBigMoment()
    {
        Assert.Equal(SceneId.RoccoShakedown, Act1Sequences.Find("2.3")!.Value.Stop.Scene);
        Assert.True(Act1Sequences.Find("2.3.1")!.Value.Stop.IsFreeRoam);
        Assert.Equal(SceneId.CivicDay, Act1Sequences.Find("p.1")!.Value.Stop.Scene);
        Assert.Equal(SceneId.SettingUp, Act1Sequences.Find("7.1")!.Value.Stop.Scene);
        Assert.True(Act1Sequences.Find("2.3.9") == null);
        Assert.True(Act1Sequences.Find("nonsense") == null);
    }

    [Fact]
    public void AJumpLeavesTheAnswersAndTheFriendsItWasAskedFor()
    {
        var stop = Act1Sequences.Find("6.2")!.Value.Stop;
        var state = StoryRunner.JumpTo(stop, new StoryChoices(1, NpcId.Nadia), "Robin Vale", PlayerAppearance.Jules);
        Assert.Contains("mascot_salute", state.WorldFlags);
        Assert.Contains("pin_tessa", state.WorldFlags);
        Assert.False(StoryPlan.Played(state, SceneId.TrainWithNadia));
        Assert.True(StoryPlan.Played(state, SceneId.TrainWithDanny));
        Assert.Equal("Robin Vale", state.LocalPlayer.Name);
        Assert.Equal(PlayerAppearance.Jules, state.LocalPlayer.Appearance);

        // Asking for the scene of the friend who was to be left out leaves somebody else out.
        var training = StoryRunner.JumpTo(Act1Sequences.Find("3.2.3")!.Value.Stop, new StoryChoices(0, NpcId.Nadia));
        Assert.Equal(SceneId.TrainWithNadia, training.Scene!.Id);
    }

    [Fact]
    public void EveryRoundAtTheFairCanBeStartedAndSkipped()
    {
        foreach (var (code, post) in new[] { ("8.2.2", FairPost.Lights), ("8.2.3", FairPost.Mirrors), ("8.2.4", FairPost.Cannon) })
        {
            var state = StoryRunner.JumpTo(Act1Sequences.Find(code)!.Value.Stop, new StoryChoices());
            var fair = state.Combat!.Fair!;
            Assert.Equal(post, fair.Post);
            Assert.Equal(0, fair.Losses);
            StoryRunner.AdvanceOneBeat(state, new StoryChoices());
            if (post == FairPost.Cannon)
            {
                Assert.False(state.Combat is { Active: true });
                continue;
            }
            Assert.True(fair.BreakTimer > 0f, code);
            StoryRunner.AdvanceOneBeat(state, new StoryChoices());
            Assert.True(fair is { BreakTimer: 0f } && (int)fair.Post == (int)post + 1, code);
        }
    }

    [Fact]
    public void SkippingOneBeatAtATimeGetsThroughTheWholeAct()
    {
        var state = RpgSimulation.CreateNewCampaign();
        SceneDirector.StartOpening(state);
        var skips = 0;
        var seen = new HashSet<string>();
        while (StoryRunner.AdvanceOneBeat(state, new StoryChoices()))
        {
            if (Act1Sequences.Current(state) is { } here) seen.Add(here.Code);
            Assert.True(++skips < 5000, $"stuck at {StoryRunner.Describe(state)}");
        }
        Assert.True(state.WorldFlags.Contains("act1_complete"));
        foreach (var sequence in Act1Sequences.All) Assert.True(seen.Contains(sequence.Code), $"{sequence.Code} went by unseen");
        Console.WriteLine($"Act 1 is {skips} beats long.");
    }
}
