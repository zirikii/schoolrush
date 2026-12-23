using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class FunPassTests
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
    public void StarterLayoutShowsStudyCircleAndClownCombos()
    {
        var students = Constants.CreateInitialStudents().Where(s => s.RoomSide == RoomSide.Left).ToList();
        var furniture = Constants.CreateStarterFurniture(RoomSide.Left, students);
        var analysis = LayoutEngine.AnalyzeClassroomLayout(RoomSide.Left, furniture, students, Constants.DailyForecasts[0]);
        Assert.Contains(analysis.SynergyLinks, l => l.Kind == SynergyLinkKind.StudyCircle);
        Assert.Contains(analysis.DistractionLinks, l => l.Kind == DistractionLinkKind.ClownChatter);
        Assert.Contains(analysis.DistractionLinks, l => l.Kind == DistractionLinkKind.SleepyPair);
    }

    [Fact]
    public void PlantNearStrugglerCreatesCalmHelper()
    {
        var students = Constants.CreateInitialStudents().Where(s => s.RoomSide == RoomSide.Left).ToList();
        var furniture = Constants.CreateStarterFurniture(RoomSide.Left, students);
        var plant = furniture.First(f => f.Type == FurnitureType.Plant);
        plant.X = 4;
        plant.Y = 4;
        var analysis = LayoutEngine.AnalyzeClassroomLayout(RoomSide.Left, furniture, students, Constants.DailyForecasts[0]);
        Assert.Contains(analysis.SynergyLinks, l => l.Kind == SynergyLinkKind.CalmHelper);
    }

    [Fact]
    public void HelpStreakBuildsComboInsideWindow()
    {
        var state = SoloState(12);
        Simulation.ResetPositionsForPeriodStart(state, () => 0.99);
        foreach (var s in state.Students) s.Seated = true;
        var teacher = state.Teachers[RoomSide.Left];
        var first = state.Students.First(s => s.RoomSide == RoomSide.Left);
        var second = state.Students.Where(s => s.RoomSide == RoomSide.Left).Skip(1).First();
        first.WorldX = teacher.WorldX;
        first.WorldY = teacher.WorldY;
        second.WorldX = teacher.WorldX + 0.2f;
        second.WorldY = teacher.WorldY;
        first.Emote = StudentEmote.HandRaised;
        second.Emote = StudentEmote.HandRaised;
        var events = new List<SimSoundEvent>();
        Assert.True(Simulation.PerformTeacherInteract(state, RoomSide.Left, events));
        first.Emote = StudentEmote.None;
        Assert.True(Simulation.PerformTeacherInteract(state, RoomSide.Left, events));
        Assert.True(teacher.HelpCombo >= 2);
        Assert.Contains(events, e => e == SimSoundEvent.Combo);
    }

    [Fact]
    public void FirstPeriodOfTermOneHasNoRandomEvent()
    {
        var state = SoloState();
        Assert.True(Simulation.PickPeriodEvent(state, () => 0.01) == null);
        state.Period = 2;
        Assert.True(Simulation.PickPeriodEvent(state, () => 0.01) != null);
    }

    [Fact]
    public void NewUpgradeCardsApplyTeacherBuffs()
    {
        var state = SoloState();
        Simulation.ApplyUpgradeToSide(state, RoomSide.Left, Constants.UpgradePool.First(c => c.Id == "upg_lesson"));
        Simulation.ApplyUpgradeToSide(state, RoomSide.Left, Constants.UpgradePool.First(c => c.Id == "upg_chalk"));
        Simulation.ApplyUpgradeToSide(state, RoomSide.Left, Constants.UpgradePool.First(c => c.Id == "upg_hallpass"));
        Assert.Equal(3f, state.Teachers[RoomSide.Left].BoardLectureBonus);
        Assert.Equal(2f, state.Teachers[RoomSide.Left].ComboBonus);
        Assert.Equal(0.7f, state.Teachers[RoomSide.Left].InteractRangeBonus);
        Assert.False(state.TutorialActive);
    }

    [Fact]
    public void GoldRerollAndGadgetSpendExamGold()
    {
        var state = SoloState();
        foreach (var s in state.Students)
        {
            s.MasteryBySide[RoomSide.Left] = 70;
            s.MasteryBySide[RoomSide.Right] = 60;
        }
        Simulation.FinishTermAndBuildExamDay(state);
        var gold = state.Teachers[RoomSide.Left].Gold;
        Assert.True(Simulation.TryRerollUpgrades(state, RoomSide.Left));
        Assert.Equal(gold - Constants.GoldRerollCost, state.Teachers[RoomSide.Left].Gold);
        Assert.Equal(3, state.ExamSummary!.UpgradeOptions.Count);
        Assert.True(Simulation.TryBuyGadget(state, RoomSide.Left));
        Assert.True(state.Classrooms[RoomSide.Left].Inventory.Count > 0);
    }

    [Fact]
    public void TermFourExamLeadsToYearFinaleThenNewYear()
    {
        var state = SoloState();
        state.Term = 4;
        foreach (var s in state.Students)
        {
            s.MasteryBySide[RoomSide.Left] = 80;
            s.MasteryBySide[RoomSide.Right] = 40;
        }
        var summary = Simulation.FinishTermAndBuildExamDay(state);
        Assert.True(summary.YearFinale);
        Simulation.StartNextTerm(state);
        Assert.Equal(GamePhase.Finale, state.Phase);
        Assert.True(state.YearSummary != null);
        Assert.Equal("left", state.YearSummary!.Winner);
        Simulation.StartNextYear(state);
        Assert.Equal(2, state.Year);
        Assert.Equal(1, state.Term);
        Assert.Equal(GamePhase.Layout, state.Phase);
        Assert.Equal(0, state.YearLeftWins);
    }

    [Fact]
    public void SnapshotRoundTripsYearEventAndTutorialFields()
    {
        var state = SoloState();
        state.Year = 2;
        state.TutorialStep = 3;
        state.PeriodGoal = "Answer raised hands";
        state.ActiveEvent = new PeriodEventState
        {
            Id = PeriodEventId.FireDrill,
            Title = "Fire Drill",
            Description = "Stress jumps.",
            TimeRemaining = 9
        };
        var packed = CompactSnapshot.Pack(state);
        var copy = SoloState();
        packed.Apply(copy);
        Assert.Equal(2, copy.Year);
        Assert.Equal(3, copy.TutorialStep);
        Assert.Equal("Answer raised hands", copy.PeriodGoal);
        Assert.Equal(PeriodEventId.FireDrill, copy.ActiveEvent!.Id);
    }

    [Fact]
    public void TutorialPromptGuidesFirstTerm()
    {
        var state = SoloState();
        Assert.True(state.TutorialActive);
        Assert.Contains("forecast", Simulation.TutorialPrompt(state), StringComparison.OrdinalIgnoreCase);
        state.TutorialActive = false;
        Assert.Equal("", Simulation.TutorialPrompt(state));
    }

    [Fact]
    public void TermPressureRisesAcrossTheYear()
    {
        Assert.True(Constants.TermPressure(1) < Constants.TermPressure(2));
        Assert.True(Constants.TermPressure(3) < Constants.TermPressure(4));
        Assert.Equal(15, Constants.UpgradePool.Length);
    }
}
