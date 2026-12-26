namespace SchoolRush.Core;

/// <summary>What a term comes to: the card Ms. Mercer stamps every Sunday night, what it says, and what it is good for.</summary>
public static partial class AcademicRecordSystem
{
    /// <summary>How much of what a subject earned or lost is still there when the next term starts.</summary>
    private const float CarriedOver = 0.5f;
    private const float QuietNightSuspicion = 20f;
    private const float LoudNightSuspicion = 70f;

    private static readonly HonorTier[] TiersToReach = [HonorTier.GoodStanding, HonorTier.HonorRoll, HonorTier.DeansList];

    public static bool IsOnHonorRoll(GameState state) => state.Grades.Honor >= HonorTier.HonorRoll;

    /// <summary>Nobody looks twice at a student whose name is up in brass.</summary>
    public static float SuspicionGainMultiplier(GameState state) => IsOnHonorRoll(state) ? 0.85f : 1f;

    /// <summary>Mr. Pembrook takes one look at who lives in 204 and ticks the box.</summary>
    public static bool PassesEveryInspection(GameState state) => state.Grades.Honor == HonorTier.DeansList;

    /// <summary>How many stamped cards made the Honor Roll. It never goes down again.</summary>
    public static int TermsOnHonorRoll(GameState state) => state.Grades.ReportCards.Count(c => c.Honor >= HonorTier.HonorRoll);

    /// <summary>The next tier above this average and the average it takes, or null at the top.</summary>
    public static (HonorTier Tier, float Gpa)? NextTier(float gpa)
    {
        foreach (var tier in TiersToReach)
            if (GpaFor(tier) > gpa) return (tier, GpaFor(tier));
        return null;
    }

    public static float GpaFor(HonorTier tier) => Honors.First(h => h.Tier == tier).FromGpa;

    public static void StartNewDay(GameState state)
    {
        if (state.Suspicion < QuietNightSuspicion) Earn(state, SubjectId.Conduct, 1.5f);
        else if (state.Suspicion >= LoudNightSuspicion) Earn(state, SubjectId.Conduct, -3f);
        state.Grades.EarnedToday.Clear();
        if (state.Clock is { DayOfWeek: DayOfWeekId.Mon, DayNumber: > 1 }) IssueReportCard(state);
    }

    /// <summary>Stamps this term's card, pays the scholarship and starts the next term part of the way back to a plain C.</summary>
    public static ReportCard IssueReportCard(GameState state)
    {
        var grades = state.Grades;
        var card = Preview(state);
        card.DayNumber = Math.Max(1, state.Clock.DayNumber - 1);
        grades.ReportCards.Add(card);
        grades.Honor = card.Honor;
        state.Money += card.Scholarship;
        grades.Term++;
        foreach (var subject in Enum.GetValues<SubjectId>()) grades.Scores[subject] = StartingScore + (ScoreOf(state, subject) - StartingScore) * CarriedOver;
        grades.Unread = [.. state.Players.Select(p => p.PlayerId)];
        return card;
    }

    /// <summary>Opens a new card for everyone who hasn't read it, as soon as they have a hand free.</summary>
    public static void HandOutReportCards(GameState state, List<SimSoundEvent> events)
    {
        if (state.Grades.Unread.Count == 0) return;
        foreach (var player in state.Players)
        {
            if (!player.IsConnected || !state.Grades.Unread.Contains(player.PlayerId)) continue;
            if (RpgSimulation.HasActiveDialogue(state, player.PlayerId) || SchoolLifeSystems.HasActiveSession(state, player.PlayerId)) continue;
            SchoolLifeSystems.OpenReportCard(state, player.PlayerId, ReportView.Issued);
            events.Add(IsOnHonorRoll(state) ? SimSoundEvent.MilestoneComplete : SimSoundEvent.Interact);
        }
    }

    /// <summary>Opens the card in pencil, or puts away whichever card a player has open.</summary>
    public static void Apply(GameState state, int playerId, GradesRequest request, List<SimSoundEvent>? events = null)
    {
        var session = SchoolLifeSystems.GetSession(state, playerId);
        if (!request.Open)
        {
            if (session is { Kind: ActivityKind.ReportCard }) SchoolLifeSystems.CloseSession(state, playerId);
            return;
        }
        if (!CanPreview(state, playerId)) return;
        SchoolLifeSystems.OpenReportCard(state, playerId, ReportView.Preview);
        events?.Add(SimSoundEvent.Interact);
    }

    public static bool CanPreview(GameState state, int playerId) =>
        state.Players.Any(p => p.PlayerId == playerId) && state.Scene == null && state.Combat is not { Active: true }
        && !RpgSimulation.HasActiveDialogue(state, playerId) && !SchoolLifeSystems.HasActiveSession(state, playerId);

    /// <summary>The card a view shows. Before anything has been stamped there is only the one in pencil.</summary>
    public static ReportCard CardFor(GameState state, ReportView view) =>
        view == ReportView.Issued && state.Grades.ReportCards.Count > 0 ? state.Grades.ReportCards[^1] : Preview(state);

    /// <summary>What a card is worth, a line for each thing.</summary>
    public static IReadOnlyList<string> PerksOf(HonorTier tier) => tier switch
    {
        HonorTier.None => ["No scholarship this time", "Any subject is a good place to start"],
        HonorTier.GoodStanding => [$"${Scholarship(tier)} scholarship"],
        HonorTier.HonorRoll => [$"${Scholarship(tier)} scholarship", "Your name in brass outside 204", "-15% Suspicion from everything", "Mr. Pembrook goes easier on your room"],
        HonorTier.DeansList => [$"${Scholarship(tier)} scholarship", "A gold star beside your name", "-15% Suspicion from everything", "Mr. Pembrook passes 204 every time"],
        _ => throw new ArgumentOutOfRangeException(nameof(tier), tier, null)
    };

    /// <summary>What Ms. Mercer writes beside a subject. She writes it in pen.</summary>
    public static string CommentOn(SubjectId subject, float score) => (subject, score >= 87f ? 2 : score >= 70f ? 1 : 0) switch
    {
        (SubjectId.Homeroom, 2) => "Shows all the working. Then checks mine.",
        (SubjectId.Homeroom, 1) => "Steady. Asks fine questions, mostly about people.",
        (SubjectId.Homeroom, _) => "Watches the door. The answers are on the board.",
        (SubjectId.Agriculture, 2) => "The hens stand up when this one comes in.",
        (SubjectId.Agriculture, 1) => "Waters on time. Has been heard talking to a radish.",
        (SubjectId.Agriculture, _) => "The scarecrow did more this week.",
        (SubjectId.Music, 2) => "Nadia has stopped wincing. She hummed.",
        (SubjectId.Music, 1) => "Keeps time. Now and then it is the right time.",
        (SubjectId.Music, _) => "The guitar was asking after you.",
        (SubjectId.Conduct, 2) => "Caught doing nothing at all. I did look.",
        (SubjectId.Conduct, 1) => "Hits the bag and not the classmates. Good.",
        (SubjectId.Conduct, _) => "Often found where a pupil shouldn't be.",
        _ => throw new ArgumentOutOfRangeException(nameof(subject), subject, null)
    };

    /// <summary>The note at the foot of the card.</summary>
    public static string RemarkOn(ReportCard card, ReportView view)
    {
        if (view == ReportView.Preview)
            return "This is in pencil. I stamp it on Sunday night, and pencil rubs out in both directions. "
                + (NextTier(card.Gpa) is { } next ? $"An average of {next.Gpa:0.0} makes {Label(next.Tier)}." : "Change nothing. Eat something.");
        return card.Honor switch
        {
            HonorTier.DeansList => "Thirty-one years, and I've stamped this one twice. Whoever you were before Willow Creek, I hope they know how well you're doing.",
            HonorTier.HonorRoll => "Your name went up in brass this morning, right outside your own door. Do walk past it slowly. Everybody does.",
            HonorTier.GoodStanding => "Sound work. You write like somebody who is used to filing reports. That isn't a complaint.",
            _ => "There's a good student in there. I've seen them looking out. Desk, garden, band or gym: pick one, and start on Monday."
        };
    }

    /// <summary>Whether a player who last chatted with Ms. Mercer on some day hasn't heard yet what she thinks of the Dean's List.</summary>
    internal static bool HasNewsFromMercer(GameState state, int lastChatDay) =>
        state.Grades is { Honor: HonorTier.DeansList, ReportCards: [.., var card] } && lastChatDay <= card.DayNumber;

    /// <summary>What Ms. Mercer says to somebody on the Dean's List. She says something else once she knows who she is saying it to.</summary>
    public static IReadOnlyList<string> ProudOfYou(GameState state, int playerId) => RomanceSystem.KnowsTheBadge(state, playerId, NpcId.MsMercer)
        ? ["A detective on my Dean's List. I've told nobody. I did tell the hens, but they were very discreet.",
           "You could have coasted, you know. Nobody was ever going to check. You did the work anyway. I noticed."]
        : ["The Dean's List. Look at you. I had you down as trouble, and I am almost never wrong.",
           "You still rule your margins like a police report. I've decided not to ask. Well done. Go and tell somebody who loves you."];
}
