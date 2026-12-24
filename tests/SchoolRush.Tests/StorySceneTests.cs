using SchoolRush.Core;

namespace SchoolRush.Tests;

public sealed class StorySceneTests
{
    [Fact]
    public void TheOpeningPlaysFromCivicDayToMondayMorning()
    {
        var state = Opening();
        var player = new ScenePlayer(state);
        Assert.True(player.PlayUntil(s => s.Scene == null), $"stuck in {state.Scene?.Id} at beat {state.Scene?.Beat}");
        Assert.Equal(ZoneId.DormRoom, state.LocalPlayer.Zone);
    }

    private static GameState Opening()
    {
        var state = RpgSimulation.CreateNewCampaign();
        SceneDirector.StartOpening(state);
        return state;
    }
}
