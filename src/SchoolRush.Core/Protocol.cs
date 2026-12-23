using System.Text.Json;
using System.Text.Json.Serialization;

namespace SchoolRush.Core;

public static class Protocol
{
    public const string RoomCodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    public const int DiscoveryPort = 24766;
    public const int DefaultGamePort = 24765;

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static string GenerateRoomCode(Func<double>? rng = null)
    {
        rng ??= Random.Shared.NextDouble;
        Span<char> chars = stackalloc char[4];
        for (var i = 0; i < 4; i++)
        {
            chars[i] = RoomCodeAlphabet[(int)(rng() * RoomCodeAlphabet.Length) % RoomCodeAlphabet.Length];
        }
        return new string(chars);
    }

    public static string NormalizeRoomCode(string raw)
    {
        var chars = raw.Trim().ToUpperInvariant().Where(char.IsLetter).Take(4).ToArray();
        return new string(chars);
    }

    public static bool IsValidRoomCode(string code) =>
        code.Length == 4 && code.All(c => RoomCodeAlphabet.Contains(c) || (c >= 'A' && c <= 'Z'));

    public static string Encode(NetMessage message) => JsonSerializer.Serialize(message, JsonOptions);

    public static NetMessage? Decode(string raw)
    {
        try
        {
            return JsonSerializer.Deserialize<NetMessage>(raw, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

public sealed class NetMessage
{
    public string Type { get; set; } = "";
    public string? Role { get; set; }
    public string? Name { get; set; }
    public SubjectId? Subject { get; set; }
    public string? HostName { get; set; }
    public SubjectId? HostSubject { get; set; }
    public float? PeriodDuration { get; set; }
    public RoomSide? Side { get; set; }
    public bool? Ready { get; set; }
    public List<FurnitureItem>? Furniture { get; set; }
    public List<FurnitureType>? Inventory { get; set; }
    public int? Period { get; set; }
    public int? Term { get; set; }
    public DailyForecast? Forecast { get; set; }
    public bool? Up { get; set; }
    public bool? Down { get; set; }
    public bool? Left { get; set; }
    public bool? Right { get; set; }
    public bool? Dash { get; set; }
    public bool? Interact { get; set; }
    public bool? PopQuiz { get; set; }
    public CompactSnapshot? Payload { get; set; }
    public List<RotationRippleEntry>? Ripples { get; set; }
    public List<StudentState>? Students { get; set; }
    public ExamDaySummary? Summary { get; set; }
    public string? CardId { get; set; }
}

public sealed class CompactSnapshot
{
    public GamePhase Phase { get; set; }
    public int Term { get; set; }
    public int Period { get; set; }
    public float TimeRemaining { get; set; }
    public float Elapsed { get; set; }
    public DailyForecast Forecast { get; set; } = null!;
    public int SchoolPrestige { get; set; }
    public CampusUpgrades CampusUpgrades { get; set; } = new();
    public Dictionary<RoomSide, ClassroomState> Classrooms { get; set; } = [];
    public Dictionary<RoomSide, TeacherState> Teachers { get; set; } = [];
    public List<StudentState> Students { get; set; } = [];
    public List<PaperAirplane> Airplanes { get; set; } = [];
    public List<RotationRippleEntry> RotationRipples { get; set; } = [];
    public ExamDaySummary? ExamSummary { get; set; }
    public Dictionary<RoomSide, string?> SelectedUpgradeBySide { get; set; } = [];
    public string? ToastMessage { get; set; }
    public int Year { get; set; }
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

    public static CompactSnapshot Pack(GameState state) => new()
    {
        Phase = state.Phase,
        Term = state.Term,
        Period = state.Period,
        TimeRemaining = state.TimeRemaining,
        Elapsed = state.Elapsed,
        Forecast = state.Forecast,
        SchoolPrestige = state.SchoolPrestige,
        CampusUpgrades = state.CampusUpgrades,
        Classrooms = state.Classrooms,
        Teachers = state.Teachers,
        Students = state.Students,
        Airplanes = state.Airplanes,
        RotationRipples = state.RotationRipples,
        ExamSummary = state.ExamSummary,
        SelectedUpgradeBySide = state.SelectedUpgradeBySide,
        ToastMessage = state.ToastMessage,
        Year = state.Year,
        YearLeftWins = state.YearLeftWins,
        YearRightWins = state.YearRightWins,
        TutorialStep = state.TutorialStep,
        TutorialActive = state.TutorialActive,
        ActiveEvent = state.ActiveEvent,
        ExamRevealTimer = state.ExamRevealTimer,
        ExamRevealCount = state.ExamRevealCount,
        PeriodGoal = state.PeriodGoal,
        YearSummary = state.YearSummary,
        RerollsUsed = state.RerollsUsed
    };

    public void Apply(GameState state)
    {
        state.Phase = Phase;
        state.Term = Term;
        state.Period = Period;
        state.TimeRemaining = TimeRemaining;
        state.Elapsed = Elapsed;
        state.Forecast = Forecast;
        state.SchoolPrestige = SchoolPrestige;
        state.CampusUpgrades = CampusUpgrades;
        state.Classrooms = Classrooms;
        state.Teachers = Teachers;
        state.Students = Students;
        state.Airplanes = Airplanes;
        state.RotationRipples = RotationRipples;
        state.ExamSummary = ExamSummary;
        state.SelectedUpgradeBySide = SelectedUpgradeBySide;
        state.ToastMessage = ToastMessage;
        state.Year = Year;
        state.YearLeftWins = YearLeftWins;
        state.YearRightWins = YearRightWins;
        state.TutorialStep = TutorialStep;
        state.TutorialActive = TutorialActive;
        state.ActiveEvent = ActiveEvent;
        state.ExamRevealTimer = ExamRevealTimer;
        state.ExamRevealCount = ExamRevealCount;
        state.PeriodGoal = PeriodGoal;
        state.YearSummary = YearSummary;
        state.RerollsUsed = RerollsUsed;
    }
}
