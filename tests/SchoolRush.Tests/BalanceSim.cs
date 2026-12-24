using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class BalanceSim
{
    [Fact]
    public void HeadlessBalanceReportsWinRatesAndScoreSpread()
    {
        var idle = RunSeries("idle-vs-ai", 24, 12f, TeacherBot.Idle, TeacherBot.Ai);
        var skilled = RunSeries("skilled-vs-ai", 24, 12f, TeacherBot.Skilled, TeacherBot.Ai);
        var mirror = RunSeries("ai-vs-ai", 36, 12f, TeacherBot.Ai, TeacherBot.Ai);

        Console.WriteLine(idle.Report);
        Console.WriteLine(skilled.Report);
        Console.WriteLine(mirror.Report);

        Assert.True(idle.RightWins >= idle.LeftWins + 8, idle.Report);
        Assert.True(skilled.LeftWins >= 12, skilled.Report);
        Assert.True(skilled.MeanGap > 0 && skilled.MeanGap < 22, skilled.Report);
        Assert.True(skilled.MeanGap > idle.MeanGap + 8, $"skilled gap {skilled.MeanGap} idle gap {idle.MeanGap}");
        Assert.True(mirror.LeftWins + mirror.Ties >= 8 && mirror.RightWins + mirror.Ties >= 8, mirror.Report);
        Assert.True(mirror.ScoreSpread >= 2.5f, mirror.Report);
        Assert.True(mirror.MeanAbsGap < 18f, mirror.Report);
    }

    private static SeriesResult RunSeries(string name, int seeds, float period, TeacherBot left, TeacherBot right)
    {
        var leftWins = 0;
        var rightWins = 0;
        var ties = 0;
        var gaps = new List<float>();
        var leftScores = new List<int>();
        var rightScores = new List<int>();
        for (var seed = 1; seed <= seeds; seed++)
        {
            var summary = PlayTerm(seed, period, left, right);
            leftScores.Add(summary.LeftAvgScore);
            rightScores.Add(summary.RightAvgScore);
            gaps.Add(summary.LeftAvgScore - summary.RightAvgScore);
            if (summary.Winner == "left") leftWins++;
            else if (summary.Winner == "right") rightWins++;
            else ties++;
        }

        var meanGap = gaps.Average();
        var meanAbs = gaps.Average(Math.Abs);
        var spread = StdDev(leftScores.Concat(rightScores).Select(s => (float)s).ToList());
        var report =
            $"{name}: L {leftWins}-{rightWins} R ties {ties}  meanGap {meanGap:0.0}  absGap {meanAbs:0.0}  " +
            $"Lavg {leftScores.Average():0.0} Ravg {rightScores.Average():0.0}  spread {spread:0.0}";
        return new SeriesResult(leftWins, rightWins, ties, meanGap, meanAbs, spread, report);
    }

    private static ExamDaySummary PlayTerm(int seed, float period, TeacherBot leftBot, TeacherBot rightBot)
    {
        var rng = new Random(seed * 9176 + 13);
        double Next() => rng.NextDouble();
        var state = Engine.CreateInitialGameState(new CreateGameOptions
        {
            PlayerName = "Ms. Harper",
            PlayerSubject = SubjectId.Math,
            ConnectionMode = ConnectionMode.Solo,
            Role = MultiplayerRole.Solo,
            PeriodDuration = period
        });
        state.TutorialActive = false;
        state.Teachers[RoomSide.Left].IsAI = leftBot == TeacherBot.Ai;
        state.Teachers[RoomSide.Right].IsAI = rightBot == TeacherBot.Ai;
        if (leftBot is TeacherBot.Ai or TeacherBot.Skilled) AiRival.OptimizeAIRivalLayout(state, RoomSide.Left);
        if (rightBot == TeacherBot.Ai) AiRival.OptimizeAIRivalLayout(state, RoomSide.Right);

        for (var periodIndex = 1; periodIndex <= Constants.PeriodsPerTerm; periodIndex++)
        {
            Simulation.ResetPositionsForPeriodStart(state, Next);
            var guard = 0;
            while (state.Phase == GamePhase.Period && guard++ < 2000)
            {
                StepBot(state, RoomSide.Left, leftBot, 0.1f, Next);
                StepBot(state, RoomSide.Right, rightBot, 0.1f, Next);
                Simulation.StepPeriodSimulation(state, 0.1f, Next);
            }

            if (state.Phase == GamePhase.Rotation)
            {
                Simulation.AdvanceToNextPeriodLayout(state);
                if (leftBot == TeacherBot.Ai) AiRival.OptimizeAIRivalLayout(state, RoomSide.Left);
                if (rightBot == TeacherBot.Ai) AiRival.OptimizeAIRivalLayout(state, RoomSide.Right);
                if (leftBot == TeacherBot.Skilled) AiRival.OptimizeAIRivalLayout(state, RoomSide.Left);
            }
        }

        if (state.ExamSummary == null) Simulation.FinishTermAndBuildExamDay(state);
        return state.ExamSummary!;
    }

    private static void StepBot(GameState state, RoomSide side, TeacherBot bot, float dt, Func<double> rng)
    {
        switch (bot)
        {
            case TeacherBot.Idle:
                Simulation.StepTeacherMovement(state, side, InputState.Empty(), dt, [], rng);
                break;
            case TeacherBot.Ai:
                AiRival.StepAIRivalTeacher(state, dt, side, rng);
                break;
            case TeacherBot.Skilled:
                StepSkilled(state, side, dt, rng);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(bot), bot, null);
        }
    }

    private static void StepSkilled(GameState state, RoomSide side, float dt, Func<double> rng)
    {
        var teacher = state.Teachers[side];
        var room = state.Students.Where(s => s.RoomSide == side && s.Seated).ToList();
        StudentState? target = null;
        var best = 0f;
        foreach (var stu in room)
        {
            var prio = stu.Emote switch
            {
                StudentEmote.HandRaised => 5 + stu.HandRaisedTimer * 0.3f,
                StudentEmote.Sleeping => 4.2f,
                StudentEmote.Chatting or StudentEmote.Clown => 3.6f,
                StudentEmote.None or StudentEmote.Stressed or StudentEmote.Calm or StudentEmote.Mastery => 0f,
                _ => throw new ArgumentOutOfRangeException(nameof(stu.Emote), stu.Emote, null)
            };
            if (prio > best)
            {
                best = prio;
                target = stu;
            }
        }

        var input = InputState.Empty();
        float tx;
        float ty;
        if (target != null)
        {
            tx = target.WorldX;
            ty = target.WorldY;
        }
        else
        {
            var board = state.Classrooms[side].Furniture.FirstOrDefault(f => f.Type == FurnitureType.Whiteboard);
            if (board != null)
            {
                var w = Constants.LocalToWorld(side, board.X, board.Y);
                tx = w.X + 0.5f;
                ty = w.Y + 1.05f;
            }
            else
            {
                tx = teacher.WorldX;
                ty = teacher.WorldY;
            }
        }

        var dx = tx - teacher.WorldX;
        var dy = ty - teacher.WorldY;
        var dist = MathF.Sqrt(dx * dx + dy * dy);
        if (dist > 0.4f)
        {
            var grid = WorldCollision.NavGrid(WorldCollision.Colliders(state));
            var waypoint = WorldCollision.NextWaypoint(grid, teacher.WorldX, teacher.WorldY, tx, ty);
            var wx = waypoint.X - teacher.WorldX;
            var wy = waypoint.Y - teacher.WorldY;
            if (wx < -0.1f) input.Left = true;
            if (wx > 0.1f) input.Right = true;
            if (wy < -0.1f) input.Up = true;
            if (wy > 0.1f) input.Down = true;
            if (best >= 3.5f && dist > 2.4f && teacher.DashCooldown <= 0) input.DashPressed = true;
        }
        if (dist <= 2.2f && best >= 3f) input.InteractPressed = true;
        else if (dist <= 1.7f && best < 3f && rng() < dt * 1.8) input.InteractPressed = true;

        if (teacher.PopQuizCooldown <= 0 && room.Count >= 4 && state.TimeRemaining < state.PeriodDuration * 0.55f && state.TimeRemaining > 6)
        {
            if (room.Average(s => s.Focus) >= 68 && room.Average(s => s.Energy) >= 55) input.PopQuizPressed = true;
        }

        Simulation.StepTeacherMovement(state, side, input, dt, [], rng);
    }

    private static float StdDev(List<float> values)
    {
        if (values.Count == 0) return 0;
        var mean = values.Average();
        return MathF.Sqrt(values.Average(v => (v - mean) * (v - mean)));
    }

    private enum TeacherBot { Idle, Ai, Skilled }

    private readonly record struct SeriesResult(int LeftWins, int RightWins, int Ties, float MeanGap, float MeanAbsGap, float ScoreSpread, string Report);
}
