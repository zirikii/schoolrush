using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class DayClockTests
{
    [Fact]
    public void StartsAtSevenAmMondayWeekOne()
    {
        var clock = new DayClock();
        Assert.Equal(1, clock.Week);
        Assert.Equal(DayOfWeekId.Mon, clock.DayOfWeek);
        Assert.Equal(1, clock.DayNumber);
        Assert.Equal(7, clock.Hour);
        Assert.Equal("07:00", clock.FormatTime());
        Assert.False(clock.IsWeekend);
        Assert.False(clock.IsCurfew);
        Assert.False(clock.IsPassOut);
    }

    [Fact]
    public void AdvancesDayClockTriggersCurfewAt2200AndPassOutAt2400()
    {
        var clock = new DayClock();
        clock.Advance(450f, 2f); // +900 min -> 22:00
        Assert.True(clock.IsCurfew);
        Assert.False(clock.IsPassOut);
        Assert.Equal("22:00", clock.FormatTime());

        clock.Advance(60f, 2f); // +120 min -> 24:00
        Assert.True(clock.IsPassOut);
        Assert.Equal("24:00", clock.FormatTime());
    }

    [Fact]
    public void SleepRollsDaysAcrossWeekendsAndIncrementsWeek()
    {
        var clock = new DayClock();
        for (var i = 0; i < 5; i++) clock.SleepToMorning();
        Assert.Equal(DayOfWeekId.Sat, clock.DayOfWeek);
        Assert.True(clock.IsWeekend);
        Assert.Equal(1, clock.Week);

        clock.SleepToMorning();
        Assert.Equal(DayOfWeekId.Sun, clock.DayOfWeek);
        Assert.True(clock.IsWeekend);

        clock.SleepToMorning();
        Assert.Equal(DayOfWeekId.Mon, clock.DayOfWeek);
        Assert.Equal(2, clock.Week);
        Assert.Equal(8, clock.DayNumber);
        Assert.Equal(7, clock.Hour);
    }

    [Fact]
    public void AdvancingManyDaysNeverForcesActProgressionOrFailure()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        var events = new List<SimSoundEvent>();
        for (var day = 0; day < 14; day++)
        {
            RpgSimulation.Sleep(state, 0, events);
        }

        Assert.Equal(15, state.Clock.DayNumber);
        Assert.Equal(3, state.Clock.Week);
        Assert.Equal(MilestoneId.TransferArrival, CaseBoard.ActiveMilestone(state.CaseBoard).Id);
        Assert.False(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.TransferArrival));
        Assert.False(state.WorldFlags.Contains("act1_complete"));
        Assert.Equal(0, state.CoverBlownCount);
    }

    [Fact]
    public void MidnightPassOutMovesPlayersToDormWithLateWakeAndFine()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        var p = state.GetPlayer(0);
        p.Zone = ZoneId.Courtyard;
        p.WorldX = 12f;
        p.WorldY = 8f;
        state.Clock.MinuteOfDay = Constants.PassOutMinute - 1f;
        var moneyBefore = state.Money;
        var events = new List<SimSoundEvent>();

        RpgSimulation.Step(state, new Dictionary<int, RpgInputState>(), 1f, events);

        Assert.Equal(1, state.PassOutCount);
        Assert.Equal(2, state.Clock.DayNumber);
        Assert.Equal(8, state.Clock.Hour);
        Assert.Equal(ZoneId.DormRoom, p.Zone);
        Assert.Equal(moneyBefore - Constants.PassOutFine, state.Money);
    }
}
