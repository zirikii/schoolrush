namespace SchoolRush.Core;

public static class Engine
{
    public static TeacherState CreateTeacher(RoomSide side, string name, SubjectId subject, bool isAI)
    {
        var origin = Constants.RoomOrigins[side];
        return new TeacherState
        {
            Side = side,
            Name = name,
            Subject = subject,
            IsAI = isAI,
            WorldX = origin.X + 4,
            WorldY = origin.Y + 2.7f,
            Facing = Direction.S,
            Gold = 50
        };
    }

    public static GameState CreateInitialGameState(CreateGameOptions options)
    {
        var students = Constants.CreateInitialStudents();
        var leftStudents = students.Where(s => s.RoomSide == RoomSide.Left).ToList();
        var rightStudents = students.Where(s => s.RoomSide == RoomSide.Right).ToList();
        var localSide = options.Role == MultiplayerRole.Guest ? RoomSide.Right : RoomSide.Left;
        var defaultRivalSubject = options.PlayerSubject == SubjectId.Science ? SubjectId.Math : SubjectId.Science;
        var duration = options.PeriodDuration ?? Constants.DefaultPeriodSeconds;
        var isSolo = options.ConnectionMode == ConnectionMode.Solo;

        var leftName = localSide == RoomSide.Left ? options.PlayerName : (options.RivalName ?? "Ms. Maple");
        var leftSubject = localSide == RoomSide.Left ? options.PlayerSubject : (options.RivalSubject ?? defaultRivalSubject);
        var rightName = localSide == RoomSide.Right ? options.PlayerName : (options.RivalName ?? "Prof. Barnaby");
        var rightSubject = localSide == RoomSide.Right ? options.PlayerSubject : (options.RivalSubject ?? defaultRivalSubject);

        return new GameState
        {
            Phase = GamePhase.Layout,
            Term = 1,
            Period = 1,
            PeriodDuration = duration,
            TimeRemaining = duration,
            Forecast = Simulation.PickForecastForPeriod(1, 1),
            Classrooms = new Dictionary<RoomSide, ClassroomState>
            {
                [RoomSide.Left] = new() { Side = RoomSide.Left, Furniture = Constants.CreateStarterFurniture(RoomSide.Left, leftStudents) },
                [RoomSide.Right] = new() { Side = RoomSide.Right, Furniture = Constants.CreateStarterFurniture(RoomSide.Right, rightStudents) }
            },
            Teachers = new Dictionary<RoomSide, TeacherState>
            {
                [RoomSide.Left] = CreateTeacher(RoomSide.Left, leftName, leftSubject, false),
                [RoomSide.Right] = CreateTeacher(RoomSide.Right, rightName, rightSubject, isSolo)
            },
            Students = students,
            SelectedUpgradeBySide = new Dictionary<RoomSide, string?> { [RoomSide.Left] = null, [RoomSide.Right] = null },
            LocalSide = localSide,
            ConnectionMode = options.ConnectionMode,
            Role = options.Role,
            RoomCode = options.RoomCode,
            PartnerConnected = isSolo,
            Year = 1,
            TutorialActive = true,
            TutorialStep = 1,
            PeriodGoal = Constants.PeriodGoalFor(Simulation.PickForecastForPeriod(1, 1), null, 1, 1)
        };
    }

    public static int GetClassroomMasteryAverage(GameState state, RoomSide side)
    {
        var roomStudents = state.Students.Where(s => s.RoomSide == side).ToList();
        if (roomStudents.Count == 0) return 0;
        return (int)MathF.Round(roomStudents.Sum(s => s.MasteryBySide[side]) / roomStudents.Count);
    }

    public static int GetClassroomFocusAverage(GameState state, RoomSide side)
    {
        var roomStudents = state.Students.Where(s => s.RoomSide == side).ToList();
        if (roomStudents.Count == 0) return 0;
        return (int)MathF.Round(roomStudents.Sum(s => s.Focus) / roomStudents.Count);
    }

    public static int GetClassroomEnergyAverage(GameState state, RoomSide side)
    {
        var roomStudents = state.Students.Where(s => s.RoomSide == side).ToList();
        if (roomStudents.Count == 0) return 0;
        return (int)MathF.Round(roomStudents.Sum(s => s.Energy) / roomStudents.Count);
    }

    public static int GetClassroomStressAverage(GameState state, RoomSide side)
    {
        var roomStudents = state.Students.Where(s => s.RoomSide == side).ToList();
        if (roomStudents.Count == 0) return 0;
        return (int)MathF.Round(roomStudents.Sum(s => s.Stress) / roomStudents.Count);
    }
}
