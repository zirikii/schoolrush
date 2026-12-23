using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class AiAndProtocolTests
{
    [Fact]
    public void AiImprovesOrPreservesRightRoomLayoutScore()
    {
        var state = Engine.CreateInitialGameState(new CreateGameOptions
        {
            PlayerName = "Ms. Harper",
            PlayerSubject = SubjectId.Math,
            ConnectionMode = ConnectionMode.Solo,
            Role = MultiplayerRole.Solo
        });
        var students = state.Students.Where(s => s.RoomSide == RoomSide.Right).ToList();
        var before = LayoutEngine.AnalyzeClassroomLayout(RoomSide.Right, state.Classrooms[RoomSide.Right].Furniture, students, state.Forecast).NetScore;
        AiRival.OptimizeAIRivalLayout(state, RoomSide.Right);
        var after = LayoutEngine.AnalyzeClassroomLayout(RoomSide.Right, state.Classrooms[RoomSide.Right].Furniture, students, state.Forecast).NetScore;
        Assert.True(after >= before);
    }

    [Fact]
    public void AiMovesAndInteractsDuringLivePeriod()
    {
        var state = Engine.CreateInitialGameState(new CreateGameOptions
        {
            PlayerName = "Ms. Harper",
            PlayerSubject = SubjectId.Science,
            ConnectionMode = ConnectionMode.Solo,
            Role = MultiplayerRole.Solo,
            PeriodDuration = 20
        });
        Simulation.ResetPositionsForPeriodStart(state);
        foreach (var s in state.Students) s.Seated = true;
        var victim = state.Students.First(s => s.RoomSide == RoomSide.Right);
        victim.Emote = StudentEmote.HandRaised;
        victim.HandRaisedTimer = 2;
        var startX = state.Teachers[RoomSide.Right].WorldX;
        var startY = state.Teachers[RoomSide.Right].WorldY;
        for (var i = 0; i < 50; i++) AiRival.StepAIRivalTeacher(state, 0.1f, RoomSide.Right, () => 0.2);
        var moved = state.Teachers[RoomSide.Right].WorldX != startX || state.Teachers[RoomSide.Right].WorldY != startY;
        Assert.True(moved || state.Teachers[RoomSide.Right].HandsAnswered > 0);
    }

    [Fact]
    public void AiPrefersGadgetUpgradeCards()
    {
        var options = Constants.UpgradePool.Where(c => c.Id is "upg_sneakers" or "upg_fan" or "upg_library").ToList();
        Assert.Equal(UpgradeCategory.Gadget, AiRival.ChooseAIRivalUpgrade(options).Category);
    }

    [Fact]
    public void PeriodSecondsDefaultsAndClamps()
    {
        Assert.Equal(65f, Constants.ParsePeriodSeconds(null));
        Assert.Equal(8f, Constants.ParsePeriodSeconds("8"));
        Assert.Equal(3f, Constants.ParsePeriodSeconds("1"));
    }

    [Fact]
    public void RoomCodesAreFourLettersAndRoundTrip()
    {
        var code = Protocol.GenerateRoomCode(() => 0.1);
        Assert.Equal(4, code.Length);
        Assert.True(Protocol.IsValidRoomCode(code));
        Assert.Equal("ABCD", Protocol.NormalizeRoomCode(" ab-cd "));
        var encoded = Protocol.Encode(new NetMessage { Type = "hello", Role = "host", Name = "Ms. Harper", Subject = SubjectId.Math });
        var decoded = Protocol.Decode(encoded);
        Assert.True(decoded != null);
        Assert.Equal("hello", decoded!.Type);
        Assert.Equal("Ms. Harper", decoded.Name ?? "");
    }
}
