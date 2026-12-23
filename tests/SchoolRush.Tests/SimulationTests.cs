using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class SimulationTests
{
    private static GameState SoloState(float periodSeconds = 8) =>
        Engine.CreateInitialGameState(new CreateGameOptions
        {
            PlayerName = "Ms. Harper",
            PlayerSubject = SubjectId.Math,
            ConnectionMode = ConnectionMode.Solo,
            Role = MultiplayerRole.Solo,
            PeriodDuration = periodSeconds
        });

    [Fact]
    public void RotatesForecastsAndAppliesRainySleepPressure()
    {
        var rainy = Simulation.PickForecastForPeriod(1, 1);
        Assert.Equal(ForecastId.RainyMorning, rainy.Id);
        Assert.Equal(1.3f, rainy.SleepRateMult);
        Assert.Equal(1.25f, Constants.DailyForecasts.First(f => f.Id == ForecastId.ScienceFair).BoardBonusMult);
        Assert.Equal(1.3f, Constants.DailyForecasts.First(f => f.Id == ForecastId.SugarRush).ChatterRateMult);
        Assert.Equal(1.35f, Constants.DailyForecasts.First(f => f.Id == ForecastId.SunlitBreeze).PlantCalmMult);
    }

    [Fact]
    public void RaisesMasteryDuringLivePeriod()
    {
        var state = SoloState(12);
        Simulation.ResetPositionsForPeriodStart(state);
        foreach (var s in state.Students) s.Seated = true;
        var before = state.Students[0].MasteryBySide[RoomSide.Left];
        for (var i = 0; i < 40; i++) Simulation.StepPeriodSimulation(state, 0.1f, () => 0.001);
        var after = state.Students.First(s => s.RoomSide == RoomSide.Left);
        Assert.True(after.MasteryBySide[RoomSide.Left] >= before);
    }

    [Fact]
    public void PopQuizSpikesMasteryWhileDrainingEnergyAndAddingStress()
    {
        var state = SoloState();
        Simulation.ResetPositionsForPeriodStart(state);
        foreach (var s in state.Students) s.Seated = true;
        var target = state.Students.First(s => s.RoomSide == RoomSide.Left);
        var mastery = target.MasteryBySide[RoomSide.Left];
        var energy = target.Energy;
        var stress = target.Stress;
        var events = new List<SimSoundEvent>();
        Simulation.TriggerPopQuiz(state, RoomSide.Left, events);
        Assert.True(target.MasteryBySide[RoomSide.Left] > mastery);
        Assert.True(target.Energy < energy);
        Assert.True(target.Stress > stress);
    }

    [Fact]
    public void HallwayRotationCarriesEnergyAndStress()
    {
        var state = SoloState();
        var student = state.Students.First(s => s.RoomSide == RoomSide.Left);
        student.Energy = 40;
        student.Stress = 70;
        var id = student.Id;
        Simulation.TriggerHallwayRotation(state);
        var moved = state.Students.First(s => s.Id == id);
        Assert.Equal(RoomSide.Right, moved.RoomSide);
        Assert.Equal(40, moved.Energy);
        Assert.Equal(70, moved.Stress);
        Assert.Equal(GamePhase.Rotation, state.Phase);
        Assert.Contains(state.RotationRipples, r => r.StudentId == id && r.Status == "stressed");
    }

    [Fact]
    public void ExamDayScoresWinnerPrestigeGoldAndHeatmaps()
    {
        var state = SoloState();
        foreach (var s in state.Students)
        {
            s.MasteryBySide[RoomSide.Left] = 80;
            s.MasteryBySide[RoomSide.Right] = 50;
            s.Energy = 80;
            s.Stress = 10;
        }
        state.Classrooms[RoomSide.Left].HeatmapAccum["2,3"] = new HeatmapAccum
        {
            Score = 4.2f,
            WaitTime = 3,
            StressLoss = 1.2f,
            Reason = "Waited for help"
        };
        var summary = Simulation.FinishTermAndBuildExamDay(state);
        Assert.Equal("left", summary.Winner);
        Assert.True(summary.LeftAvgScore > summary.RightAvgScore);
        Assert.True(summary.SchoolPrestigeEarned > 0);
        Assert.True(summary.LeftGoldEarned > 0);
        Assert.True(summary.Heatmaps[RoomSide.Left].Count > 0);
        Assert.Equal(3, summary.UpgradeOptions.Count);
        Assert.Equal(GamePhase.Exam, state.Phase);
    }

    [Fact]
    public void StartsNextTermAfterUpgrades()
    {
        var state = SoloState();
        Simulation.FinishTermAndBuildExamDay(state);
        Simulation.StartNextTerm(state);
        Assert.Equal(2, state.Term);
        Assert.Equal(1, state.Period);
        Assert.Equal(GamePhase.Layout, state.Phase);
    }

    [Fact]
    public void SharedCampusUpgradeAppliesToBothRooms()
    {
        var state = SoloState();
        var card = Constants.UpgradePool.First(c => c.Id == "upg_library");
        Simulation.ApplyUpgradeToSide(state, RoomSide.Left, card);
        Assert.Equal(1, state.CampusUpgrades.LibraryLevel);
    }
}
