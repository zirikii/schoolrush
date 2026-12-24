using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class SkillAndSuspicionTests
{
    [Fact]
    public void AllFiveSkillsGainXpLevelUpAndScaleDerivedStats()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        var baseHp = state.LocalPlayer.MaxHp;
        var baseStamina = state.LocalPlayer.MaxStamina;
        var events = new List<SimSoundEvent>();

        foreach (var skill in SkillSystem.AllSkills)
        {
            var gained = SkillSystem.AwardXp(state, skill, 120, events);
            Assert.True(gained >= 2, $"Expected {skill} to level up at least twice");
            Assert.True(SkillSystem.GetLevel(state, skill) >= 3);
        }

        Assert.True(state.LocalPlayer.MaxHp > baseHp);
        Assert.True(state.LocalPlayer.MaxStamina > baseStamina);
        Assert.True(SkillSystem.SuspicionGainMultiplier(SkillSystem.GetLevel(state, SkillId.Stealth)) < 1f);
        Assert.True(SkillSystem.ShopDiscountPercent(SkillSystem.GetLevel(state, SkillId.Charm)) > 0);
        Assert.Contains(SimSoundEvent.SkillUp, events);
    }

    [Fact]
    public void SuspicionGainsScaleWithStealthAndDecayFasterInDorm()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        SkillSystem.AwardXp(state, SkillId.Stealth, 200);
        var stealthLv = SkillSystem.GetLevel(state, SkillId.Stealth);
        Assert.True(stealthLv >= 3);

        SuspicionSystem.Add(state, 40f, "test snoop");
        Assert.True(state.Suspicion < 40f, "Stealth should reduce suspicion gained");

        var beforeDorm = state.Suspicion;
        SuspicionSystem.Tick(state, 2f, allPlayersInSafeZone: true, anyPlayerOutPastCurfew: false);
        var dormDrop = beforeDorm - state.Suspicion;

        var beforeHall = state.Suspicion;
        SuspicionSystem.Tick(state, 2f, allPlayersInSafeZone: false, anyPlayerOutPastCurfew: false);
        var hallDrop = beforeHall - state.Suspicion;

        Assert.True(dormDrop > hallDrop, "Dorm safe zone should cool suspicion faster than public zones");
    }

    [Fact]
    public void CoverBlowAt100ResetsDayToDormWithPenaltyWhilePreservingCluesAndSkills()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        var events = new List<SimSoundEvent>();
        SkillSystem.AwardXp(state, SkillId.Combat, 60, events);
        CaseBoard.AddClue(state, "badge_stolen", "Stolen Badge", "Red chalk left behind", ZoneId.ClassroomsHallway, 0, events);
        state.LocalPlayer.Zone = ZoneId.Courtyard;
        state.LocalPlayer.WorldX = 12f;
        state.LocalPlayer.WorldY = 8f;
        var combatBefore = SkillSystem.GetLevel(state, SkillId.Combat);
        var moneyBefore = state.Money;

        var blown = SuspicionSystem.Add(state, 120f, "Caught snooping in faculty lounge", events);

        Assert.True(blown);
        Assert.Equal(1, state.CoverBlownCount);
        Assert.Equal(2, state.Clock.DayNumber);
        Assert.Equal(7, state.Clock.Hour);
        Assert.Equal(ZoneId.DormRoom, state.LocalPlayer.Zone);
        Assert.Equal(Constants.CoverBlownResetSuspicion, state.Suspicion);
        Assert.Equal(moneyBefore - Constants.CoverBlownFine, state.Money);
        Assert.Single(state.CaseBoard.IncidentLog);
        Assert.True(CaseBoard.HasClue(state.CaseBoard, "badge_stolen"), "Permanent clues must survive cover-blow reset");
        Assert.Equal(combatBefore, SkillSystem.GetLevel(state, SkillId.Combat));
        Assert.Contains(SimSoundEvent.CoverBlown, events);
    }

    [Fact]
    public void CurfewOutsideDormRaisesSuspicion()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        state.LocalPlayer.Zone = ZoneId.Courtyard;
        state.Clock.MinuteOfDay = Constants.CurfewMinute + 15;
        var events = new List<SimSoundEvent>();

        RpgSimulation.Step(state, new Dictionary<int, RpgInputState>(), 2f, events, minutesPerSecond: 0f);

        Assert.True(state.Suspicion > 0f);
        Assert.True(state.CurfewWarnedToday);
    }
}
