namespace SchoolRush.Core;

public enum SubjectId
{
    Homeroom,
    Agriculture,
    Music,
    Conduct
}

public enum HonorTier
{
    None,
    GoodStanding,
    HonorRoll,
    DeansList
}

/// <summary>What one term came to. Ms. Mercer stamps it, and it stays in the record.</summary>
public sealed class ReportCard
{
    public int Term { get; set; }
    public int DayNumber { get; set; }
    public Dictionary<SubjectId, float> Scores { get; set; } = [];
    public float Gpa { get; set; }
    public HonorTier Honor { get; set; }
    public int Scholarship { get; set; }
}

public sealed class AcademicRecordState
{
    /// <summary>The term going on now. A term is one school week.</summary>
    public int Term { get; set; } = 1;
    /// <summary>This term's scores so far, each from 0 to 100.</summary>
    public Dictionary<SubjectId, float> Scores { get; set; } = AcademicRecordSystem.StartingScores();
    public List<ReportCard> ReportCards { get; set; } = [];
    /// <summary>The last report card issued, which decides the perks until the next one.</summary>
    public HonorTier Honor { get; set; }
    /// <summary>What everyday work has already earned today in each subject.</summary>
    public Dictionary<SubjectId, float> EarnedToday { get; set; } = [];
    /// <summary>The players who haven't opened the newest report card yet.</summary>
    public HashSet<int> Unread { get; set; } = [];
}

public enum ReportView
{
    /// <summary>How the term is going so far, in pencil.</summary>
    Preview,
    /// <summary>The newest card Ms. Mercer has stamped.</summary>
    Issued
}

/// <summary>Opens the report card, or puts it away. A co-op guest sends it to the host.</summary>
public sealed class GradesRequest
{
    public bool Open { get; set; }
}

/// <summary>
/// The four subjects, their letters and the grade point average. Anything that earns credit calls
/// <see cref="Earn"/>, so the garden, the band and the gym never touch the scores themselves.
/// </summary>
public static partial class AcademicRecordSystem
{
    /// <summary>A plain C. A transfer student gets the benefit of the doubt, and has everything to play for.</summary>
    public const float StartingScore = 73f;
    public const float MaxScore = 100f;
    public const float MostCreditPerDay = 8f;

    private static readonly (float From, string Letter, float Points)[] Letters =
    [
        (97f, "A+", 4.0f), (93f, "A", 4.0f), (90f, "A-", 3.7f),
        (87f, "B+", 3.3f), (83f, "B", 3.0f), (80f, "B-", 2.7f),
        (77f, "C+", 2.3f), (73f, "C", 2.0f), (70f, "C-", 1.7f),
        (67f, "D+", 1.3f), (60f, "D", 1.0f), (0f, "F", 0f)
    ];

    private static readonly (HonorTier Tier, float FromGpa, int Scholarship, string Label)[] Honors =
    [
        (HonorTier.DeansList, 3.8f, 100, "Dean's List"),
        (HonorTier.HonorRoll, 3.3f, 65, "Honor Roll"),
        (HonorTier.GoodStanding, 2.5f, 35, "Good Standing"),
        (HonorTier.None, 0f, 0, "Room to Grow")
    ];

    public static Dictionary<SubjectId, float> StartingScores() => Enum.GetValues<SubjectId>().ToDictionary(s => s, _ => StartingScore);

    public static string Label(SubjectId subject) => subject switch
    {
        SubjectId.Homeroom => "Math & Homeroom",
        SubjectId.Agriculture => "Agriculture & Ecology",
        SubjectId.Music => "Music & Arts",
        SubjectId.Conduct => "PE & Conduct",
        _ => throw new ArgumentOutOfRangeException(nameof(subject), subject, null)
    };

    public static string Label(HonorTier tier) => Honors.First(h => h.Tier == tier).Label;

    public static int Scholarship(HonorTier tier) => Honors.First(h => h.Tier == tier).Scholarship;

    public static float ScoreOf(GameState state, SubjectId subject) => state.Grades.Scores.GetValueOrDefault(subject, StartingScore);

    public static string LetterFor(float score) => Letters.First(l => MathF.Max(0f, score) >= l.From).Letter;

    public static float PointsFor(float score) => Letters.First(l => MathF.Max(0f, score) >= l.From).Points;

    /// <summary>The average over all four subjects, to one decimal place, the way it is printed.</summary>
    public static float GpaOf(IReadOnlyDictionary<SubjectId, float> scores) =>
        MathF.Round(Enum.GetValues<SubjectId>().Average(s => PointsFor(scores.GetValueOrDefault(s, StartingScore))), 1, MidpointRounding.AwayFromZero);

    public static float Gpa(GameState state) => GpaOf(state.Grades.Scores);

    public static HonorTier HonorFor(float gpa) => Honors.First(h => MathF.Max(0f, gpa) >= h.FromGpa).Tier;

    /// <summary>Raises a subject's score for this term, or lowers it with a negative amount.</summary>
    public static void AddCredit(GameState state, SubjectId subject, float amount) =>
        state.Grades.Scores[subject] = Math.Clamp(ScoreOf(state, subject) + amount, 0f, MaxScore);

    /// <summary>
    /// Credit for everyday work. A subject only takes so much of it in a day, so a term is earned by turning up all week
    /// and not by hitting the bag forty times on Sunday. Losing marks has no such limit.
    /// </summary>
    public static void Earn(GameState state, SubjectId subject, float amount)
    {
        if (amount > 0f)
        {
            var today = state.Grades.EarnedToday.GetValueOrDefault(subject);
            amount = Math.Min(amount, Math.Max(0f, MostCreditPerDay - today));
            state.Grades.EarnedToday[subject] = today + amount;
        }
        AddCredit(state, subject, amount);
    }

    /// <summary>
    /// Puts a marked paper on the record. Only the first one of a day counts, so this has to come before
    /// <see cref="SchoolLifeState.ClassAttendedToday"/> is set.
    /// </summary>
    public static void RecordPaper(GameState state, ExamKind kind, string grade)
    {
        if (state.SchoolLife.ClassAttendedToday) return;
        var weight = kind switch
        {
            ExamKind.MorningClass => 1f,
            ExamKind.WeeklyQuiz => 1.5f,
            ExamKind.TermExam => 2.5f,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };
        AddCredit(state, SubjectId.Homeroom, weight * grade switch { "A" => 6f, "B" => 4f, "D" => -3f, _ => -6f });
    }

    /// <summary>How the report card would read if the term ended now. Nothing is stamped or paid.</summary>
    public static ReportCard Preview(GameState state)
    {
        var gpa = Gpa(state);
        var honor = HonorFor(gpa);
        return new ReportCard
        {
            Term = state.Grades.Term,
            DayNumber = state.Clock.DayNumber,
            Scores = Enum.GetValues<SubjectId>().ToDictionary(s => s, s => ScoreOf(state, s)),
            Gpa = gpa,
            Honor = honor,
            Scholarship = Scholarship(honor)
        };
    }

    public static void Repair(GameState state)
    {
        var grades = state.Grades ??= new AcademicRecordState();
        (grades.Scores, grades.ReportCards) = (grades.Scores ?? [], grades.ReportCards ?? []);
        foreach (var subject in Enum.GetValues<SubjectId>()) grades.Scores[subject] = Math.Clamp(ScoreOf(state, subject), 0f, MaxScore);
        grades.ReportCards.RemoveAll(r => r == null);
        foreach (var card in grades.ReportCards) card.Scores ??= [];
        grades.Term = Math.Max(1, grades.Term);
        (grades.EarnedToday, grades.Unread) = (grades.EarnedToday ?? [], grades.Unread ?? []);
        if (grades.ReportCards.Count == 0) grades.Unread.Clear();
    }

    /// <summary>
    /// Campaigns from before there were report cards still remember the last paper Ms. Mercer marked, so homeroom starts
    /// from that instead of from nothing.
    /// </summary>
    public static void CreditEarlierPapers(GameState state) => state.Grades.Scores[SubjectId.Homeroom] = state.SchoolLife.LastGrade switch
    {
        "A" => 93f,
        "B" => 83f,
        "D" => 63f,
        "F" => 55f,
        _ => StartingScore
    };
}
