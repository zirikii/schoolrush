namespace SchoolRush.Core;

public enum Direction { N, E, S, W }

public enum SubjectId { Math, Science, Literature, Art, History }

public enum StudentTrait { Chatterbox, Sleepyhead, Overachiever, ClassClown, Struggler }

public enum FurnitureType { Desk, Whiteboard, Bookshelf, Plant, Espresso, Fan, Divider, Bench }

public enum RoomSide { Left, Right }

public enum GamePhase { Title, Layout, Period, Rotation, Exam, Finale }

public enum ConnectionMode { Solo, Lan }

public enum MultiplayerRole { Host, Guest, Solo }

public enum HairStyle { Bob, Spiky, Braids, Curls, Ponytail, Fluffy }

public enum StudentEmote { None, HandRaised, Sleeping, Chatting, Stressed, Calm, Mastery, Clown }

public enum ForecastId { RainyMorning, ScienceFair, SugarRush, SunlitBreeze, EspressoMorning }

public enum SynergyLinkKind { Tutoring, TutoringBench, Whiteboard, Bookshelf, Plant, Espresso, Fan, StudyCircle, CalmHelper }

public enum DistractionLinkKind { ChatterboxPair, ClownDoor, ClownWindow, ClownChatter, SleepyPair }

public enum UpgradeCategory { Gadget, Buff, Campus }

public enum UpgradeEffectKey
{
    AddFan,
    AddDivider,
    AddBench,
    AddEspresso,
    AddPlant,
    SpeedSneakers,
    CampusCafeteria,
    CampusLibrary,
    CampusCourtyard,
    LessonPlan,
    HallPass,
    ComboChalk,
    QuietVoice,
    GoldStarChart,
    AddBookshelf
}

public enum PeriodEventId
{
    None,
    FireDrill,
    InspectorVisit,
    PizzaParty,
    SurpriseQuiz,
    HallwayNoise,
    StarStudent
}

public enum SimSoundEvent
{
    Bell,
    HandAnswered,
    WakeUp,
    AirplaneCaught,
    QuietChatter,
    Whiteboard,
    PopQuiz,
    Dash,
    ExamFanfare,
    Combo,
    PeriodEvent
}

public readonly record struct GridCoord(int X, int Y);

public sealed class FurnitureItem
{
    public required string Id { get; set; }
    public FurnitureType Type { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public Direction Facing { get; set; }
    public string? AssignedStudentId { get; set; }

    public FurnitureItem Clone() => new()
    {
        Id = Id,
        Type = Type,
        X = X,
        Y = Y,
        Facing = Facing,
        AssignedStudentId = AssignedStudentId
    };
}

public sealed class StudentAppearance
{
    public required string SkinTone { get; set; }
    public required string HairColor { get; set; }
    public HairStyle HairStyle { get; set; }
    public required string ShirtColor { get; set; }
    public required string AccentColor { get; set; }
    public bool HasGlasses { get; set; }
}

public sealed class LastPeriodDelta
{
    public int EnergyDelta { get; set; }
    public int StressDelta { get; set; }
    public RoomSide FromSide { get; set; }
    public required string Reason { get; set; }
}

public sealed class StudentState
{
    public required string Id { get; set; }
    public required string Name { get; set; }
    public StudentTrait Trait { get; set; }
    public required StudentAppearance Appearance { get; set; }
    public required string Group { get; set; }
    public float Energy { get; set; }
    public float Stress { get; set; }
    public float Focus { get; set; }
    public Dictionary<RoomSide, float> MasteryBySide { get; set; } = new()
    {
        [RoomSide.Left] = 10,
        [RoomSide.Right] = 10
    };
    public RoomSide RoomSide { get; set; }
    public float WorldX { get; set; }
    public float WorldY { get; set; }
    public float TargetX { get; set; }
    public float TargetY { get; set; }
    public string? DeskId { get; set; }
    public bool Seated { get; set; }
    public StudentEmote Emote { get; set; }
    public float EmoteTimer { get; set; }
    public float HandRaisedTimer { get; set; }
    public float SleepTimer { get; set; }
    public float ChatterTimer { get; set; }
    public float ClownCooldown { get; set; }
    public float WalkPhase { get; set; }
    public Direction Facing { get; set; }
    /// <summary>0 standing, 1 seated; in between the student is sitting down or standing up.</summary>
    public float SeatBlend { get; set; }
    /// <summary>The desk whose chair the student is on, kept until they have fully stood up.</summary>
    public string? SeatDeskId { get; set; }
    public Direction SeatFacing { get; set; }
    public float SeatX { get; set; }
    public float SeatY { get; set; }
    public float StandX { get; set; }
    public float StandY { get; set; }
    public LastPeriodDelta? LastPeriodDelta { get; set; }
}

public sealed class PaperAirplane
{
    public required string Id { get; set; }
    public RoomSide RoomSide { get; set; }
    public required string FromStudentId { get; set; }
    public required string TargetStudentId { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Vx { get; set; }
    public float Vy { get; set; }
    public float Life { get; set; }
}

public sealed class FloatingEffect
{
    public required string Id { get; set; }
    public float WorldX { get; set; }
    public float WorldY { get; set; }
    public required string Text { get; set; }
    public required string Color { get; set; }
    public float Age { get; set; }
    public float Duration { get; set; }
}

public sealed class DustPuff
{
    public required string Id { get; set; }
    public float WorldX { get; set; }
    public float WorldY { get; set; }
    public float Age { get; set; }
    public float Duration { get; set; }
}

public sealed class TeacherState
{
    public RoomSide Side { get; set; }
    public required string Name { get; set; }
    public SubjectId Subject { get; set; }
    public bool IsAI { get; set; }
    public float WorldX { get; set; }
    public float WorldY { get; set; }
    public Direction Facing { get; set; }
    public float WalkPhase { get; set; }
    public float DashCooldown { get; set; }
    public float DashActiveTimer { get; set; }
    public float PopQuizCooldown { get; set; }
    public float PopQuizFlashTimer { get; set; }
    public float ChannelingBoardTimer { get; set; }
    public float InteractAnimTimer { get; set; }
    public int HandsAnswered { get; set; }
    public int SleepersWoken { get; set; }
    public int DisruptionsStopped { get; set; }
    public int PopQuizzesUsed { get; set; }
    public int Gold { get; set; }
    public float SpeedBonus { get; set; }
    public bool Ready { get; set; }
    public int HelpCombo { get; set; }
    public float HelpComboTimer { get; set; }
    public int BestCombo { get; set; }
    public float InteractRangeBonus { get; set; }
    public float BoardLectureBonus { get; set; }
    public float ComboBonus { get; set; }
    public float QuietVoiceBonus { get; set; }
    public float HonorBonus { get; set; }
}

public sealed class DailyForecast
{
    public ForecastId Id { get; set; }
    public required string Title { get; set; }
    public required string Description { get; set; }
    public required string Icon { get; set; }
    public float SleepRateMult { get; set; }
    public float BoardBonusMult { get; set; }
    public float BookshelfBonusMult { get; set; }
    public float ChatterRateMult { get; set; }
    public float PlantCalmMult { get; set; }
    public float EspressoEnergyMult { get; set; }
}

public sealed class SynergyLink
{
    public required string Id { get; set; }
    public SynergyLinkKind Kind { get; set; }
    public GridCoord From { get; set; }
    public GridCoord To { get; set; }
    public int Bonus { get; set; }
    public required string Label { get; set; }
}

public sealed class DistractionLink
{
    public required string Id { get; set; }
    public DistractionLinkKind Kind { get; set; }
    public GridCoord From { get; set; }
    public GridCoord To { get; set; }
    public int Penalty { get; set; }
    public required string Label { get; set; }
}

public sealed class BlockedDistraction
{
    public required string Id { get; set; }
    public GridCoord From { get; set; }
    public GridCoord To { get; set; }
    public GridCoord DividerPos { get; set; }
    public required string Label { get; set; }
}

public sealed class DeskModifier
{
    public float MasteryMult { get; set; } = 1f;
    public float CalmRate { get; set; }
    public float EnergyRate { get; set; }
    public bool AntiNap { get; set; }
    public float DistractionRate { get; set; }
}

public sealed class LayoutBreakdownEntry
{
    public required string Kind { get; set; }
    public required string Label { get; set; }
    public int Value { get; set; }
}

public sealed class LayoutAnalysis
{
    public List<SynergyLink> SynergyLinks { get; set; } = [];
    public List<DistractionLink> DistractionLinks { get; set; } = [];
    public List<BlockedDistraction> BlockedDistractions { get; set; } = [];
    public List<GridCoord> WhiteboardConeTiles { get; set; } = [];
    public List<GridCoord> FanLaneTiles { get; set; } = [];
    public int SynergyScore { get; set; }
    public int DistractionScore { get; set; }
    public int NetScore { get; set; }
    public List<LayoutBreakdownEntry> Breakdown { get; set; } = [];
    public Dictionary<string, DeskModifier> DeskModifiers { get; set; } = [];
}

public sealed class UpgradeCard
{
    public required string Id { get; set; }
    public required string Title { get; set; }
    public UpgradeCategory Category { get; set; }
    public required string Description { get; set; }
    public required string Badge { get; set; }
    public FurnitureType? FurnitureType { get; set; }
    public UpgradeEffectKey EffectKey { get; set; }
}

public sealed class CampusUpgrades
{
    public int CafeteriaLevel { get; set; }
    public int LibraryLevel { get; set; }
    public int CourtyardLevel { get; set; }
}

public sealed class HeatmapAccum
{
    public float Score { get; set; }
    public float WaitTime { get; set; }
    public float StressLoss { get; set; }
    public required string Reason { get; set; }
}

public sealed class HeatmapTile
{
    public int X { get; set; }
    public int Y { get; set; }
    public float Score { get; set; }
    public required string TopReason { get; set; }
}

public sealed class StudentExamResult
{
    public required string StudentId { get; set; }
    public required string StudentName { get; set; }
    public StudentTrait Trait { get; set; }
    public int LeftScore { get; set; }
    public int RightScore { get; set; }
    public int ComposureBonus { get; set; }
}

public sealed class ExamDaySummary
{
    public int Term { get; set; }
    public int LeftAvgScore { get; set; }
    public int RightAvgScore { get; set; }
    public int LeftHonorsCount { get; set; }
    public int RightHonorsCount { get; set; }
    public string Winner { get; set; } = "tie";
    public int SchoolPrestigeEarned { get; set; }
    public int TotalSchoolPrestige { get; set; }
    public int LeftGoldEarned { get; set; }
    public int RightGoldEarned { get; set; }
    public List<StudentExamResult> StudentResults { get; set; } = [];
    public Dictionary<RoomSide, List<HeatmapTile>> Heatmaps { get; set; } = [];
    public List<UpgradeCard> UpgradeOptions { get; set; } = [];
    public bool YearFinale { get; set; }
    public int YearLeftWins { get; set; }
    public int YearRightWins { get; set; }
}

public sealed class PeriodEventState
{
    public PeriodEventId Id { get; set; }
    public required string Title { get; set; }
    public required string Description { get; set; }
    public float TimeRemaining { get; set; }
    public bool Resolved { get; set; }
}

public sealed class YearSummary
{
    public int Year { get; set; }
    public int LeftWins { get; set; }
    public int RightWins { get; set; }
    public string Winner { get; set; } = "tie";
    public int TotalPrestige { get; set; }
}

public sealed class RotationRippleEntry
{
    public required string StudentId { get; set; }
    public required string StudentName { get; set; }
    public StudentTrait Trait { get; set; }
    public RoomSide ArrivingSide { get; set; }
    public int Energy { get; set; }
    public int Stress { get; set; }
    public required string Status { get; set; }
    public required string Note { get; set; }
}

public sealed class ClassroomState
{
    public RoomSide Side { get; set; }
    public List<FurnitureItem> Furniture { get; set; } = [];
    public List<FurnitureType> Inventory { get; set; } = [];
    public Dictionary<string, HeatmapAccum> HeatmapAccum { get; set; } = [];
}

public sealed class GameState
{
    public GamePhase Phase { get; set; }
    public int Term { get; set; }
    public int Period { get; set; }
    public float PeriodDuration { get; set; }
    public float TimeRemaining { get; set; }
    public float Elapsed { get; set; }
    public required DailyForecast Forecast { get; set; }
    public int SchoolPrestige { get; set; }
    public CampusUpgrades CampusUpgrades { get; set; } = new();
    public Dictionary<RoomSide, ClassroomState> Classrooms { get; set; } = [];
    public Dictionary<RoomSide, TeacherState> Teachers { get; set; } = [];
    public List<StudentState> Students { get; set; } = [];
    public List<PaperAirplane> Airplanes { get; set; } = [];
    public List<FloatingEffect> Effects { get; set; } = [];
    public List<DustPuff> DustPuffs { get; set; } = [];
    public List<RotationRippleEntry> RotationRipples { get; set; } = [];
    public ExamDaySummary? ExamSummary { get; set; }
    public Dictionary<RoomSide, string?> SelectedUpgradeBySide { get; set; } = [];
    public RoomSide LocalSide { get; set; }
    public ConnectionMode ConnectionMode { get; set; }
    public MultiplayerRole Role { get; set; }
    public string? RoomCode { get; set; }
    public bool PartnerConnected { get; set; }
    public string? ToastMessage { get; set; }
    public float ToastTimer { get; set; }
    public int Year { get; set; } = 1;
    public int YearLeftWins { get; set; }
    public int YearRightWins { get; set; }
    public int TutorialStep { get; set; }
    public bool TutorialActive { get; set; }
    public PeriodEventState? ActiveEvent { get; set; }
    public float ExamRevealTimer { get; set; }
    public int ExamRevealCount { get; set; }
    public string PeriodGoal { get; set; } = "";
    public YearSummary? YearSummary { get; set; }
    public int RerollsUsed { get; set; }
}

public sealed class InputState
{
    public bool Up { get; set; }
    public bool Down { get; set; }
    public bool Left { get; set; }
    public bool Right { get; set; }
    public bool DashPressed { get; set; }
    public bool InteractPressed { get; set; }
    public bool PopQuizPressed { get; set; }

    public static InputState Empty() => new();
}

public sealed class CreateGameOptions
{
    public required string PlayerName { get; set; }
    public SubjectId PlayerSubject { get; set; }
    public string? RivalName { get; set; }
    public SubjectId? RivalSubject { get; set; }
    public ConnectionMode ConnectionMode { get; set; }
    public MultiplayerRole Role { get; set; }
    public string? RoomCode { get; set; }
    public float? PeriodDuration { get; set; }
}
