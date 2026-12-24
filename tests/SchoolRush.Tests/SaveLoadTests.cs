using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class SaveLoadTests
{
    [Fact]
    public void SavesAndSettingsStayInTheUsersOwnFolder()
    {
        Assert.True(Path.IsPathFullyQualified(UserData.Folder), $"{UserData.Folder} depends on where the game was started from");
        Assert.True(SaveSystem.DefaultSavePath.StartsWith(UserData.Folder), SaveSystem.DefaultSavePath);
        Assert.True(GameSettings.DefaultPath.StartsWith(UserData.Folder), GameSettings.DefaultPath);
    }

    [Fact]
    public void SavingSomewhereImpossibleFailsWithoutCrashing()
    {
        var file = Path.GetTempFileName();
        try
        {
            var insideAFile = Path.Combine(file, "save.json");
            Assert.False(SaveSystem.Save(RpgSimulation.CreateNewCampaign(), insideAFile));
            Assert.True(SaveSystem.Load(insideAFile) == null, "Expected nothing to load");
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void SaveAndLoadRoundTripsFullCampaignStateAcrossSplitZones()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Host, "Sam Reyes", "Jules Park");
        state.Clock.Week = 2;
        state.Clock.DayOfWeek = DayOfWeekId.Thu;
        state.Clock.DayNumber = 11;
        state.Clock.MinuteOfDay = 15 * 60 + 40;
        state.GetPlayer(0).Zone = ZoneId.Rooftop;
        state.GetPlayer(0).WorldX = 10.5f;
        state.GetPlayer(0).WorldY = 7.25f;
        state.GetPlayer(1).Zone = ZoneId.Courtyard;
        state.GetPlayer(1).WorldX = 14.0f;
        state.GetPlayer(1).WorldY = 8.5f;
        SkillSystem.AwardXp(state, SkillId.Combat, 90);
        SkillSystem.AwardXp(state, SkillId.Stealth, 55);
        state.Suspicion = 42.5f;
        state.Money = 275;
        state.WorldFlags.Add("shed_gate_unlocked");
        CaseBoard.CompleteMilestone(state, MilestoneId.TransferArrival, 0);
        CaseBoard.AddClue(state, "badge_stolen", "Stolen Badge", "Red chalk left behind", ZoneId.ClassroomsHallway, 0);

        var path = Path.Combine(Path.GetTempPath(), $"schoolrush-save-{Guid.NewGuid():N}.json");
        try
        {
            Assert.True(SaveSystem.Save(state, path));
            Assert.True(SaveSystem.HasSave(path));

            var loaded = SaveSystem.Load(path);
            Assert.True(loaded != null, "Expected saved campaign to load");
            Assert.Equal(2, loaded!.Clock.Week);
            Assert.Equal(DayOfWeekId.Thu, loaded.Clock.DayOfWeek);
            Assert.Equal(11, loaded.Clock.DayNumber);
            Assert.Equal(ZoneId.Rooftop, loaded.GetPlayer(0).Zone);
            Assert.Equal(ZoneId.Courtyard, loaded.GetPlayer(1).Zone);
            Assert.Equal(SkillSystem.GetLevel(state, SkillId.Combat), SkillSystem.GetLevel(loaded, SkillId.Combat));
            Assert.Equal(SkillSystem.GetLevel(state, SkillId.Stealth), SkillSystem.GetLevel(loaded, SkillId.Stealth));
            Assert.Equal(42.5f, loaded.Suspicion);
            Assert.Equal(state.Money, loaded.Money);
            Assert.Contains("shed_gate_unlocked", loaded.WorldFlags);
            Assert.True(CaseBoard.IsCompleted(loaded.CaseBoard, MilestoneId.TransferArrival));
            Assert.True(CaseBoard.HasClue(loaded.CaseBoard, "badge_stolen"));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void CorruptOrMissingSaveReturnsNullGracefully()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.json");
        Assert.False(SaveSystem.HasSave(missing));
        Assert.True(SaveSystem.Load(missing) == null);
        Assert.True(SaveSystem.Deserialize("{ not valid json") == null);
        Assert.True(SaveSystem.Deserialize("{}") == null);
    }
}
