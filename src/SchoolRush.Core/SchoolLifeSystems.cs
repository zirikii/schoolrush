using System.Text.Json.Serialization;

namespace SchoolRush.Core;

public enum ExamKind
{
    MorningClass,
    WeeklyQuiz,
    TermExam
}

public enum CheatMethod
{
    CribSheetPeek,
    PassTheNote,
    PartnerDistraction
}

public enum ClubKind
{
    Music,
    MartialArts,
    Photography,
    ArcadeCooking
}

public enum OddJobKind
{
    LibraryShelving,
    CourtyardFlyers,
    JanitorAssist
}

public enum BlackMarketCategory
{
    DormUpgrades,
    SnacksAndGifts,
    SpyGadgets
}

public sealed record ExamQuestion(
    string Prompt,
    string[] Choices,
    int CorrectIndex,
    string StudyHint);

public sealed class ExamSession
{
    public int PlayerId { get; set; }
    public ExamKind Kind { get; set; }
    public List<ExamQuestion> Questions { get; set; } = [];
    public int QuestionIndex { get; set; }
    public int CorrectCount { get; set; }
    public int CheatsSucceeded { get; set; }
    public int CheatsCaught { get; set; }
    public float MercerCycleTimer { get; set; }
    public float DistractionTimer { get; set; }
    public float PeekMeterPos { get; set; }
    public float PeekMeterDir { get; set; } = 1f;
    public Direction PassNoteTargetDir { get; set; } = Direction.E;
    public bool Completed { get; set; }
    public string Feedback { get; set; } = "Pick an answer legitimately, or risk a comedic cheat move!";
    public string FinalGrade { get; set; } = "";

    public bool MercerLookingAway => DistractionTimer > 0f || (MercerCycleTimer % 5.4f) < 2.9f;
    public ExamQuestion? CurrentQuestion => QuestionIndex >= 0 && QuestionIndex < Questions.Count ? Questions[QuestionIndex] : null;
}

public sealed class ClubDrillSession
{
    public int PlayerId { get; set; }
    public ClubKind Club { get; set; }
    public int StepIndex { get; set; }
    public int Hits { get; set; }
    public float CursorPos { get; set; }
    public float CursorDir { get; set; } = 1f;
    public float TargetMin { get; set; } = 0.36f;
    public float TargetMax { get; set; } = 0.64f;
    public bool Completed { get; set; }
    public string Feedback { get; set; } = "Press [Space] when the marker hits the golden zone!";
}

public enum ActivityKind
{
    None,
    Exam,
    ClubHub,
    ClubDrill,
    BlackMarket,
    DormEditor,
    Customizer,
    /// <summary>Buying, selling and building at the Seed &amp; Produce Crate.</summary>
    SeedCrate,
    /// <summary>What came out of the garden, to eat, brew or give away.</summary>
    Basket,
    ReportCard,
    /// <summary>The song book of the Music Room.</summary>
    SongPicker,
    /// <summary>Playing a song. The world goes on around it.</summary>
    Rhythm
}

public sealed class PlayerActivitySession
{
    public ActivityKind Kind { get; set; } = ActivityKind.None;
    public ExamSession? Exam { get; set; }
    public ClubDrillSession? ClubDrill { get; set; }
    public BlackMarketCategory ShopCategory { get; set; } = BlackMarketCategory.DormUpgrades;
    public int SelectedIndex { get; set; }
    public int DormCursorX { get; set; } = 6;
    public int DormCursorY { get; set; } = 5;
    public Direction DormFacing { get; set; } = Direction.S;
    /// <summary>The placed item being carried in the dorm editor, or null when choosing a new one.</summary>
    public string? DormHeldId { get; set; }
    public CustomizerState? Customizer { get; set; }
    public CrateTab CrateTab { get; set; }
    public ReportView Report { get; set; }
    public SongPickerState? Songs { get; set; }
}

/// <summary>Where a player is in the song book.</summary>
public sealed class SongPickerState
{
    public SongId Song { get; set; }
    public InstrumentKind Instrument { get; set; }
    public bool Medley { get; set; }
    /// <summary>What there is to say about the thing that was used to open it.</summary>
    public string Note { get; set; } = "";
}

public sealed record BlackMarketItem(
    string ItemId,
    string Label,
    BlackMarketCategory Category,
    int BasePrice,
    bool IsContraband,
    bool IsGadget,
    string Description);

public sealed class SchoolLifeState
{
    public int Knowledge { get; set; }
    public bool ClassAttendedToday { get; set; }
    public bool ClubAttendedToday { get; set; }
    public bool OddJobDoneToday { get; set; }
    public int QuizzesPassed { get; set; }
    public int QuizzesFailed { get; set; }
    public int TermExamsPassed { get; set; }
    public int TermExamsFailed { get; set; }
    public int MartialArtsStatUps { get; set; }
    public string LastGrade { get; set; } = "N/A";
    public HashSet<NpcId> GiftedToday { get; set; } = [];

    [JsonIgnore]
    public Dictionary<int, PlayerActivitySession?> ActiveByPlayer { get; set; } = [];
}

/// <summary>
/// School-life simulation: Morning Homeroom classes, Friday Weekly Quizzes,
/// Term Exams with Study-vs-Cheat minigames (Crib Sheet Peek, Pass the Note, Partner Distraction),
/// 4 After-School Clubs, 3 Odd Jobs, 0-5 Friendship Hearts with gameplay perks, and Tessa's Black Market.
/// </summary>
public static class SchoolLifeSystems
{
    public const int MaxFriendshipHearts = 5;
    public const int PointsPerHeart = 20;

    public static readonly IReadOnlyList<ExamQuestion> QuestionBank =
    [
        new("Ms. Mercer writes: 3x + 7 = 22. What is x?", ["x = 3", "x = 5", "x = 7"], 1, "Subtract 7 first (15), then divide by 3."),
        new("Which tree gives Willow Creek Boarding High its name?", ["Weeping Willow", "Silver Maple", "Coastal Pine"], 0, "Look right outside the Courtyard windows!"),
        new("If a train leaves at 08:30 going 60 km/h, how far by 10:00?", ["60 km", "90 km", "120 km"], 1, "1.5 hours times 60 km/h."),
        new("Which gas makes up roughly 78% of Earth's atmosphere?", ["Oxygen", "Nitrogen", "Carbon Dioxide"], 1, "Not oxygen - it starts with N!"),
        new("In civic history, what event brought Chief Vance to campus?", ["Founders Regatta", "Civic Day Ceremony", "Winter Formal"], 1, "It's literally on your Case Board!"),
        new("Simplify: (12 + 8) / 4 + 3 = ?", ["8", "6", "11"], 0, "Parentheses first: 20 / 4 = 5, plus 3."),
        new("Which club runs the Autumn School Fair stage schedule?", ["Chess Society", "Music & Student Council", "Robotics Guild"], 1, "Nadia Al-Mansoor leads it!"),
        new("What is the square root of 144?", ["11", "12", "14"], 1, "A dozen times a dozen.")
    ];

    public static readonly IReadOnlyList<BlackMarketItem> BlackMarketCatalog =
    [
        // Dorm Upgrades
        new("desk_upgrade", "Walnut Study Desk", BlackMarketCategory.DormUpgrades, 75, false, false, "Upgrades Dorm Study Desk (+30% Academics XP & Knowledge)."),
        new("bag_upgrade", "Heavy Punching Bag", BlackMarketCategory.DormUpgrades, 75, false, false, "Upgrades Dorm Punching Bag (+30% Combat XP)."),
        new("disguise_poster_kit", "Band Poster Kit", BlackMarketCategory.DormUpgrades, 45, false, false, "Disguises Clue Corkboard & adds a Cozy Band Poster."),
        new("dorm_lamp", "Brass Study Lamp", BlackMarketCategory.DormUpgrades, 40, false, false, "Placeable Dorm decor (+2 Cozy, +10 Morning Stamina)."),
        new("dorm_rug", "Plaid Reading Rug", BlackMarketCategory.DormUpgrades, 50, false, false, "Placeable Dorm decor (+2 Cozy, +Charm & Stamina)."),
        new(DormCustomization.FairyLightsId, "Warm Dorm Fairy Lights", BlackMarketCategory.DormUpgrades, 45, false, false, "Placeable Dorm decor (+3 Cozy). They light the wall after dark."),

        // Snacks & Gifts
        new("cafeteria_bento", "Cafeteria Bento", BlackMarketCategory.SnacksAndGifts, 20, false, false, "Restores +55 Stamina & +25 HP anytime."),
        new("espresso_soda", "Fizzy Study Cola", BlackMarketCategory.SnacksAndGifts, 15, false, false, "Restores +35 Stamina & adds +8 Study Knowledge."),
        new("mint_gift_box", "Willow Mint Tin", BlackMarketCategory.SnacksAndGifts, 25, false, false, "Universally loved gift (+25 Friendship with any NPC)."),
        new(RomanceSystem.ConfessionItemId, RomanceSystem.ConfessionItemLabel, BlackMarketCategory.SnacksAndGifts, BlossomPins.ShopPrice, false, false, "For asking one of the four grown-ups to be yours, at 8 hearts."),

        // Undercover Gear & Combat/Stealth Gadgets (wire directly into Combat Hotbar!)
        new("walkie_talkie", "Precinct Walkie-Talkie", BlackMarketCategory.SpyGadgets, 60, true, true, "Enables Partner Distractions & overcharges Walkie Decoys in combat."),
        new("disguise_blazer", "Honor-Student Blazer", BlackMarketCategory.SpyGadgets, 85, false, true, "Cuts Suspicion gain by 20% while carried."),
        new("lockpick_set", "Brass Lockpick Set", BlackMarketCategory.SpyGadgets, 70, true, true, "Opens locked gates like the Red Chalk Shed at any Stealth level."),
        new("fake_hall_pass", "Forged Hall Pass", BlackMarketCategory.SpyGadgets, 35, true, true, "Excuses 1 curfew catch or boosts Hall Pass stun pulse in combat."),
        new("chalk_smoke_bomb", "Chalk-Cloud Smoke Bomb", BlackMarketCategory.SpyGadgets, 40, true, true, "Stocks an overcharged blinding chalk cloud for combat & escapes."),
        new("stink_pellet", "Cafeteria Stink Pellet", BlackMarketCategory.SpyGadgets, 30, true, true, "Stocks an overcharged stink pellet for crowd clears in combat.")
    ];

    public static void ResetForNewDay(GameState state)
    {
        state.SchoolLife.ClassAttendedToday = false;
        state.SchoolLife.ClubAttendedToday = false;
        state.SchoolLife.OddJobDoneToday = false;
        state.SchoolLife.GiftedToday.Clear();
        CozyLife.StartNewDay(state);
    }

    public static PlayerActivitySession? GetSession(GameState state, int playerId) =>
        state.SchoolLife.ActiveByPlayer.TryGetValue(playerId, out var s) ? s : null;

    public static bool HasActiveSession(GameState state, int playerId) =>
        GetSession(state, playerId) is { Kind: not ActivityKind.None };

    public static void CloseSession(GameState state, int playerId)
    {
        if (GetSession(state, playerId) is { Kind: ActivityKind.ReportCard, Report: ReportView.Issued }) state.Grades.Unread.Remove(playerId);
        state.SchoolLife.ActiveByPlayer[playerId] = null;
    }

    public static bool IsMorningClassWindow(DayClock clock) =>
        !clock.IsWeekend && clock.MinuteOfDay >= 8 * 60 + 30 && clock.MinuteOfDay <= 11 * 60 + 30;

    public static ExamKind RecommendedExamKind(DayClock clock)
    {
        if (clock.DayOfWeek == DayOfWeekId.Fri && clock.Week >= 2) return ExamKind.TermExam;
        if (clock.DayOfWeek == DayOfWeekId.Fri) return ExamKind.WeeklyQuiz;
        return ExamKind.MorningClass;
    }

    public static void StepActiveSessions(GameState state, float dt)
    {
        foreach (var (_, session) in state.SchoolLife.ActiveByPlayer)
        {
            if (session == null) continue;
            if (session.Kind == ActivityKind.Exam && session.Exam is { Completed: false } exam)
            {
                exam.MercerCycleTimer += dt;
                if (exam.DistractionTimer > 0f)
                {
                    exam.DistractionTimer = Math.Max(0f, exam.DistractionTimer - dt);
                }
                exam.PeekMeterPos += exam.PeekMeterDir * dt * 1.15f;
                if (exam.PeekMeterPos >= 1f) { exam.PeekMeterPos = 1f; exam.PeekMeterDir = -1f; }
                else if (exam.PeekMeterPos <= 0f) { exam.PeekMeterPos = 0f; exam.PeekMeterDir = 1f; }
            }
            else if (session.Kind == ActivityKind.ClubDrill && session.ClubDrill is { Completed: false } drill)
            {
                drill.CursorPos += drill.CursorDir * dt * 1.05f;
                if (drill.CursorPos >= 1f) { drill.CursorPos = 1f; drill.CursorDir = -1f; }
                else if (drill.CursorPos <= 0f) { drill.CursorPos = 0f; drill.CursorDir = 1f; }
            }
        }
    }

    // -------------------------------------------------------------------------
    // 1. Studying, Morning Classes, Quizzes, Term Exams & Study-vs-Cheat
    // -------------------------------------------------------------------------

    public static int StudyLegitimately(GameState state, int playerId, string sourceLabel, List<SimSoundEvent>? events = null)
    {
        var p = state.GetPlayer(playerId);
        var mercerPerk = HasFriendshipPerk(state, NpcId.MsMercer) ? 1.20f : 1.0f;
        var deskMult = p.Zone == ZoneId.DormRoom ? DormCustomization.StudyXpMultiplier(state) : 1.0f;
        var xp = (int)MathF.Round(22 * deskMult * mercerPerk);
        var knowledgeGain = 14 + (p.Zone == ZoneId.DormRoom ? DormCustomization.StudyKnowledgeBonus(state) : 0);

        SkillSystem.AwardXp(state, SkillId.Academics, xp, events);
        state.SchoolLife.Knowledge = Math.Min(100, state.SchoolLife.Knowledge + knowledgeGain);
        SuspicionSystem.Reduce(state, 3f);
        AcademicRecordSystem.Earn(state, SubjectId.Homeroom, 2.5f);
        state.ToastMessage = $"Studied at {sourceLabel} (+{xp} Academics, +{knowledgeGain} Knowledge, -3 Suspicion).";
        state.ToastTimer = 3.4f;
        events?.Add(SimSoundEvent.Interact);
        return xp;
    }

    public static ExamSession StartExam(GameState state, int playerId, ExamKind? forcedKind = null)
    {
        var kind = forcedKind ?? RecommendedExamKind(state.Clock);
        var startIdx = (state.Clock.DayNumber * 2 + playerId) % QuestionBank.Count;
        var picked = new List<ExamQuestion>(3);
        for (var i = 0; i < 3; i++)
        {
            picked.Add(QuestionBank[(startIdx + i) % QuestionBank.Count]);
        }

        var exam = new ExamSession
        {
            PlayerId = playerId,
            Kind = kind,
            Questions = picked,
            QuestionIndex = 0,
            MercerCycleTimer = 0.5f,
            PeekMeterPos = 0.5f,
            PassNoteTargetDir = (Direction)((state.Clock.DayNumber + playerId) % 4),
            Feedback = state.SchoolLife.Knowledge >= 25
                ? "Your studying paid off - Study Hints are unlocked on every question!"
                : "Answer legitimately, or try a comedic Cheat move while Ms. Mercer looks away!"
        };

        state.SchoolLife.ActiveByPlayer[playerId] = new PlayerActivitySession
        {
            Kind = ActivityKind.Exam,
            Exam = exam
        };
        return exam;
    }

    public static bool HasStudyHint(GameState state) =>
        state.SchoolLife.Knowledge >= 25 || SkillSystem.GetLevel(state, SkillId.Academics) >= 3;

    public static bool SubmitLegitimateAnswer(GameState state, int playerId, int choiceIndex, List<SimSoundEvent>? events = null)
    {
        var exam = GetSession(state, playerId)?.Exam;
        if (exam == null || exam.Completed || exam.CurrentQuestion == null) return false;

        var correct = choiceIndex == exam.CurrentQuestion.CorrectIndex;
        if (correct)
        {
            exam.CorrectCount++;
            exam.Feedback = "Correct! Ms. Mercer gives an approving nod.";
            SkillSystem.AwardXp(state, SkillId.Academics, 14, events);
            SuspicionSystem.Reduce(state, 2f);
            events?.Add(SimSoundEvent.QuizCorrect);
        }
        else
        {
            exam.Feedback = $"Oops! Correct answer was '{exam.CurrentQuestion.Choices[exam.CurrentQuestion.CorrectIndex]}'.";
            events?.Add(SimSoundEvent.QuizWrong);
        }

        AdvanceExamQuestion(state, exam, events);
        return correct;
    }

    public static bool AttemptCheat(
        GameState state,
        int playerId,
        CheatMethod method,
        List<SimSoundEvent>? events = null,
        Direction? passDirection = null)
    {
        var exam = GetSession(state, playerId)?.Exam;
        if (exam == null || exam.Completed || exam.CurrentQuestion == null) return false;

        var mercerDiscount = HasFriendshipPerk(state, NpcId.MsMercer) ? 0.70f : 1.0f;
        var dannyBoost = HasFriendshipPerk(state, NpcId.Danny);
        var hasWalkie = HasItem(state, "walkie_talkie");
        var partnerPresent = HasPartnerAvailableForExam(state, playerId, hasWalkie);

        switch (method)
        {
            case CheatMethod.CribSheetPeek:
            {
                var sweetMin = dannyBoost ? 0.25f : 0.32f;
                var sweetMax = dannyBoost ? 0.75f : 0.68f;
                var inSweetSpot = exam.PeekMeterPos >= sweetMin && exam.PeekMeterPos <= sweetMax;
                if (exam.MercerLookingAway && inSweetSpot)
                {
                    exam.CorrectCount++;
                    exam.CheatsSucceeded++;
                    exam.Feedback = "Slick sleeve-peek while Ms. Mercer faced the chalkboard! (+10 Stealth)";
                    SkillSystem.AwardXp(state, SkillId.Stealth, 10, events);
                    events?.Add(SimSoundEvent.QuizCorrect);
                    AdvanceExamQuestion(state, exam, events);
                    return true;
                }

                exam.CheatsCaught++;
                var penalty = 18f * mercerDiscount;
                AcademicRecordSystem.Earn(state, SubjectId.Conduct, -4f);
                SuspicionSystem.Add(state, penalty, "Caught peeking at crib sheet in class", events);
                exam.Feedback = "BUSTED! Ms. Mercer spun around with her red pen! (+Suspicion)";
                var p = state.GetPlayer(playerId);
                state.Callouts.Add(new FloatingCallout
                {
                    Zone = p.Zone, WorldX = p.WorldX, WorldY = p.WorldY - 0.6f,
                    Text = "RED PEN CAUGHT!", ColorHex = "#E85D4A"
                });
                AdvanceExamQuestion(state, exam, events);
                return false;
            }

            case CheatMethod.PassTheNote:
            {
                var dirMatches = passDirection == null || passDirection.Value == exam.PassNoteTargetDir;
                if (partnerPresent && dirMatches && (exam.MercerLookingAway || SkillSystem.PassesCheck(state, SkillId.Stealth, 2)))
                {
                    exam.CorrectCount++;
                    exam.CheatsSucceeded++;
                    exam.Feedback = "Note passed cleanly via paper airplane! (+10 Stealth, +8 Charm)";
                    SkillSystem.AwardXp(state, SkillId.Stealth, 10, events);
                    SkillSystem.AwardXp(state, SkillId.Charm, 8, events);
                    events?.Add(SimSoundEvent.QuizCorrect);
                    AdvanceExamQuestion(state, exam, events);
                    return true;
                }

                exam.CheatsCaught++;
                var penalty = 16f * mercerDiscount;
                AcademicRecordSystem.Earn(state, SubjectId.Conduct, -4f);
                SuspicionSystem.Add(state, penalty, "Paper note intercepted by Ms. Mercer", events);
                exam.Feedback = partnerPresent
                    ? "Ms. Mercer caught the paper note mid-air! (+Suspicion)"
                    : "Nobody nearby to catch your note - Ms. Mercer snatched it! (+Suspicion)";
                AdvanceExamQuestion(state, exam, events);
                return false;
            }

            case CheatMethod.PartnerDistraction:
            {
                if (!partnerPresent)
                {
                    exam.Feedback = "Need Danny recruited, Co-op P2 in the Hallway, or a Walkie-Talkie!";
                    events?.Add(SimSoundEvent.Error);
                    return false;
                }

                exam.DistractionTimer = dannyBoost ? 6.5f : 5.0f;
                var actorName = state.Mode != MultiplayerMode.Solo ? "Your co-op partner" : "Danny";
                if (!SkillSystem.PassesCheck(state, SkillId.Charm, 2))
                {
                    SuspicionSystem.Add(state, 6f * mercerDiscount, "Loud exam distraction", events);
                }
                exam.Feedback = $"{actorName} staged an epic textbook spill! Ms. Mercer's back is turned for {exam.DistractionTimer:0}s!";
                SkillSystem.AwardXp(state, SkillId.Charm, 8, events);
                events?.Add(SimSoundEvent.Interact);
                return true;
            }

            default:
                throw new ArgumentOutOfRangeException(nameof(method), method, null);
        }
    }

    public static bool HasPartnerAvailableForExam(GameState state, int playerId, bool hasWalkie)
    {
        if (state.Mode == MultiplayerMode.Solo)
        {
            return state.Sidekick.Recruited && !StoryPlan.DannyIsAway(state) || hasWalkie;
        }
        var other = state.Players.FirstOrDefault(p => p.PlayerId != playerId && p.IsConnected);
        if (other == null) return false;
        return other.Zone == ZoneId.ClassroomsHallway || hasWalkie;
    }

    /// <summary>The grade for a paper of three questions.</summary>
    public static string GradeFor(int correct) => correct switch
    {
        3 => "A",
        2 => "B",
        1 => "D",
        _ => "F"
    };

    private static void AdvanceExamQuestion(GameState state, ExamSession exam, List<SimSoundEvent>? events)
    {
        exam.QuestionIndex++;
        exam.PassNoteTargetDir = (Direction)(((int)exam.PassNoteTargetDir + 1) % 4);
        if (exam.QuestionIndex < exam.Questions.Count) return;

        exam.Completed = true;
        var passed = exam.CorrectCount >= 2;
        exam.FinalGrade = GradeFor(exam.CorrectCount);
        AcademicRecordSystem.RecordPaper(state, exam.Kind, exam.FinalGrade);
        state.SchoolLife.ClassAttendedToday = true;
        state.SchoolLife.LastGrade = exam.FinalGrade;

        if (passed)
        {
            state.ExamsPassed++;
            if (exam.Kind == ExamKind.WeeklyQuiz) state.SchoolLife.QuizzesPassed++;
            if (exam.Kind == ExamKind.TermExam) state.SchoolLife.TermExamsPassed++;
            var reward = exam.Kind switch
            {
                ExamKind.MorningClass => 15,
                ExamKind.WeeklyQuiz => 35,
                ExamKind.TermExam => 65,
                _ => throw new ArgumentOutOfRangeException(nameof(exam.Kind), exam.Kind, null)
            };
            state.Money += reward;
            SkillSystem.AwardXp(state, SkillId.Academics, 24, events);
            AddFriendship(state, NpcId.MsMercer, 12, events);
            SuspicionSystem.Reduce(state, 6f);
            exam.Feedback = $"Grade {exam.FinalGrade}! Passed {exam.Kind} (+24 Academics, +${reward}, -6 Suspicion).";
            state.ToastMessage = exam.Feedback;
            state.ToastTimer = 4.2f;
            events?.Add(SimSoundEvent.MilestoneComplete);
        }
        else
        {
            if (exam.Kind == ExamKind.WeeklyQuiz) state.SchoolLife.QuizzesFailed++;
            if (exam.Kind == ExamKind.TermExam) state.SchoolLife.TermExamsFailed++;
            // Failing raises Ms. Mercer's scrutiny & Suspicion, NEVER hard-fails Act 1!
            var penalty = HasFriendshipPerk(state, NpcId.MsMercer) ? 8f : 12f;
            SuspicionSystem.Add(state, penalty, $"Failed {exam.Kind} (Grade {exam.FinalGrade})", events);
            exam.Feedback = $"Grade {exam.FinalGrade}. Ms. Mercer taps her red pen (+{(int)penalty} Suspicion) - study up and try again anytime!";
            state.ToastMessage = exam.Feedback;
            state.ToastTimer = 4.5f;
        }
    }

    // -------------------------------------------------------------------------
    // 2. After-School Clubs & Odd Jobs
    // -------------------------------------------------------------------------

    public static void OpenClubHub(GameState state, int playerId)
    {
        state.SchoolLife.ActiveByPlayer[playerId] = new PlayerActivitySession
        {
            Kind = ActivityKind.ClubHub,
            SelectedIndex = 0
        };
    }

    public static ClubDrillSession StartClubDrill(GameState state, int playerId, ClubKind club)
    {
        state.ClubsJoined.Add(club.ToString());
        var drill = new ClubDrillSession
        {
            PlayerId = playerId,
            Club = club,
            StepIndex = 0,
            Hits = 0,
            CursorPos = 0.15f,
            TargetMin = 0.34f,
            TargetMax = 0.66f,
            Feedback = club switch
            {
                ClubKind.Music => "Music Club with Nadia: lock in 3 acoustic rhythm beats!",
                ClubKind.MartialArts => "Martial Arts Club: time 3 crisp sparring strikes!",
                ClubKind.Photography => "Photography Club with Danny: snap 3 sharp evidence frames!",
                ClubKind.ArcadeCooking => "Arcade & Cooking Club: flip 3 sizzling cafeteria bentos!",
                _ => throw new ArgumentOutOfRangeException(nameof(club), club, null)
            }
        };
        state.SchoolLife.ActiveByPlayer[playerId] = new PlayerActivitySession
        {
            Kind = ActivityKind.ClubDrill,
            ClubDrill = drill
        };
        return drill;
    }

    public static bool TapClubDrill(GameState state, int playerId, List<SimSoundEvent>? events = null)
    {
        var drill = GetSession(state, playerId)?.ClubDrill;
        if (drill == null || drill.Completed) return false;

        var hit = drill.CursorPos >= drill.TargetMin && drill.CursorPos <= drill.TargetMax;
        if (hit)
        {
            drill.Hits++;
            drill.Feedback = $"Great timing! ({drill.Hits}/3)";
            events?.Add(SimSoundEvent.QuizCorrect);
        }
        else
        {
            drill.Feedback = "Just off beat - keep going!";
            events?.Add(SimSoundEvent.QuizWrong);
        }

        drill.StepIndex++;
        if (drill.StepIndex >= 3)
        {
            CompleteClubDrill(state, drill, events);
        }
        return hit;
    }

    private static void CompleteClubDrill(GameState state, ClubDrillSession drill, List<SimSoundEvent>? events)
    {
        drill.Completed = true;
        state.SchoolLife.ClubAttendedToday = true;
        var bonusMult = drill.Hits >= 2 ? 1.25f : 0.85f;
        var p = state.GetPlayer(drill.PlayerId);

        switch (drill.Club)
        {
            case ClubKind.Music:
            {
                var xp = (int)MathF.Round(28 * bonusMult * DormCustomization.CharmXpMultiplier(state));
                SkillSystem.AwardXp(state, SkillId.Charm, xp, events);
                AddFriendship(state, NpcId.Nadia, 16, events);
                AcademicRecordSystem.Earn(state, SubjectId.Music, 3f);
                state.WorldFlags.Add("club_music_perk");
                drill.Feedback = $"Music Club jam complete! (+{xp} Charm, +Nadia hearts, Fair Stage Perk)";
                break;
            }
            case ClubKind.MartialArts:
            {
                var xp = (int)MathF.Round(30 * bonusMult * DormCustomization.CombatXpMultiplier(state));
                SkillSystem.AwardXp(state, SkillId.Combat, xp, events);
                AddFriendship(state, NpcId.Rocco, 16, events);
                AcademicRecordSystem.Earn(state, SubjectId.Conduct, 3f);
                if (state.SchoolLife.MartialArtsStatUps < 6)
                {
                    state.SchoolLife.MartialArtsStatUps++;
                    p.MaxHp += 5f;
                    p.Hp = Math.Min(p.MaxHp, p.Hp + 5f);
                    p.MaxStamina += 5f;
                    p.Stamina = Math.Min(p.MaxStamina, p.Stamina + 5f);
                }
                drill.Feedback = $"Martial Arts drill done! (+{xp} Combat, +5 Max HP/ST, +Rocco hearts)";
                break;
            }
            case ClubKind.Photography:
            {
                var xp = (int)MathF.Round(28 * bonusMult);
                SkillSystem.AwardXp(state, SkillId.Investigation, xp, events);
                AddFriendship(state, NpcId.Danny, 16, events);
                state.WorldFlags.Add("club_photo_perk");
                drill.Feedback = $"Photography Club darkroom done! (+{xp} Investigation, +Danny hearts, Clue Lens Perk)";
                break;
            }
            case ClubKind.ArcadeCooking:
            {
                var cash = (int)MathF.Round(35 * bonusMult);
                var xp = (int)MathF.Round(20 * bonusMult);
                state.Money += cash;
                SkillSystem.AwardXp(state, SkillId.Stealth, xp, events);
                AddInventoryItem(state, "cafeteria_bento", "Cafeteria Bento", "Restores +55 Stamina & +25 HP anytime.", 1, false);
                drill.Feedback = $"Arcade & Cooking session done! (+${cash}, +1 Bento, +{xp} Stealth)";
                break;
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(drill.Club), drill.Club, null);
        }

        state.ToastMessage = drill.Feedback;
        state.ToastTimer = 4.2f;
        events?.Add(SimSoundEvent.MilestoneComplete);
    }

    public static bool DoOddJob(GameState state, int playerId, OddJobKind job, out string summary, List<SimSoundEvent>? events = null)
    {
        var p = state.GetPlayer(playerId);
        var staminaCost = job switch
        {
            OddJobKind.LibraryShelving => 12f,
            OddJobKind.CourtyardFlyers => 14f,
            OddJobKind.JanitorAssist => 15f,
            _ => throw new ArgumentOutOfRangeException(nameof(job), job, null)
        };
        if (p.Stamina < staminaCost)
        {
            summary = "Too tired for an odd job - grab a Bento or sleep in Dorm 204!";
            state.ToastMessage = summary;
            state.ToastTimer = 3f;
            events?.Add(SimSoundEvent.Error);
            return false;
        }

        p.Stamina = Math.Max(0f, p.Stamina - staminaCost);
        state.SchoolLife.OddJobDoneToday = true;

        switch (job)
        {
            case OddJobKind.LibraryShelving:
                state.Money += 30;
                SkillSystem.AwardXp(state, SkillId.Academics, 14, events);
                summary = "Shelved Homeroom library stacks (+$30, +14 Academics).";
                break;
            case OddJobKind.CourtyardFlyers:
                state.Money += 35;
                SkillSystem.AwardXp(state, SkillId.Charm, 14, events);
                AddFriendship(state, NpcId.Nadia, 8, events);
                summary = "Handed out Autumn Fair flyers (+$35, +14 Charm).";
                break;
            case OddJobKind.JanitorAssist:
                var louBonus = HasFriendshipPerk(state, NpcId.UncleLou) ? 10 : 0;
                state.Money += 40 + louBonus;
                SkillSystem.AwardXp(state, SkillId.Stealth, 12, events);
                SuspicionSystem.Reduce(state, 5f);
                AddFriendship(state, NpcId.UncleLou, 12, events);
                summary = $"Helped Uncle Lou polish hallway floors (+${40 + louBonus}, +12 Stealth, -5 Suspicion).";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(job), job, null);
        }

        state.ToastMessage = summary;
        state.ToastTimer = 3.5f;
        events?.Add(SimSoundEvent.Interact);
        return true;
    }

    // -------------------------------------------------------------------------
    // 3. Friendship Hearts (0-5) & Gameplay Perks
    // -------------------------------------------------------------------------

    public static int AddFriendship(GameState state, NpcId id, int points, List<SimSoundEvent>? events = null)
    {
        var npc = state.Npcs.FirstOrDefault(n => n.Id == id);
        if (npc == null || points <= 0) return 0;
        if (RomanceSystem.IsCandidate(id)) return RomanceSystem.AddPointsForEveryone(state, id, points, events);

        var oldHearts = npc.FriendshipHearts;
        npc.FriendshipPoints = Math.Min(MaxFriendshipHearts * PointsPerHeart, npc.FriendshipPoints + points);
        npc.FriendshipHearts = Math.Min(MaxFriendshipHearts, npc.FriendshipPoints / PointsPerHeart);
        var gained = npc.FriendshipHearts - oldHearts;
        if (gained > 0)
        {
            state.ToastMessage = $"{SceneCast.KnownAs(state, npc).Name} reached {npc.FriendshipHearts}/5 Friendship Hearts!";
            state.ToastTimer = 4f;
            events?.Add(SimSoundEvent.SkillUp);
        }
        return gained;
    }

    /// <summary>Whether someone would take a present from a player now.</summary>
    public static bool CanGiveGift(GameState state, int playerId, NpcId id) =>
        RomanceSystem.IsCandidate(id) ? RomanceSystem.CanGiveGift(state, playerId, id) : !state.SchoolLife.GiftedToday.Contains(id);

    public static bool GiveGift(GameState state, int playerId, NpcId id, string itemId, List<SimSoundEvent>? events = null)
    {
        if (RomanceSystem.IsCandidate(id)) return RomanceSystem.GiveGift(state, playerId, id, itemId, events) != null;
        if (state.SchoolLife.GiftedToday.Contains(id))
        {
            state.ToastMessage = "Already gave them a gift today!";
            state.ToastTimer = 2.5f;
            events?.Add(SimSoundEvent.Error);
            return false;
        }

        var stack = state.Inventory.FirstOrDefault(i => i.ItemId == itemId && i.Quantity > 0);
        if (stack == null)
        {
            events?.Add(SimSoundEvent.Error);
            return false;
        }

        stack.Quantity--;
        if (stack.Quantity <= 0) state.Inventory.Remove(stack);
        state.SchoolLife.GiftedToday.Add(id);

        var pts = GardenShop.GiftPoints(id, itemId);
        AddFriendship(state, id, pts, events);
        var npc = state.Npcs.FirstOrDefault(n => n.Id == id);
        if (npc != null)
        {
            state.Callouts.Add(new FloatingCallout
            {
                Zone = npc.Zone, WorldX = npc.WorldX, WorldY = npc.WorldY - 0.6f,
                Text = $"+{pts} Hearts", ColorHex = "#F5A3C7"
            });
        }
        events?.Add(SimSoundEvent.Interact);
        return true;
    }

    public static bool HasFriendshipPerk(GameState state, NpcId id) =>
        state.Npcs.FirstOrDefault(n => n.Id == id)?.FriendshipHearts >= 2;

    public static string GetPerkLabel(GameState state, NpcId id) => id switch
    {
        NpcId.UncleLou => "2+ Hearts: Stronger Janitor Alibi (-20 Suspicion) & +$10 odd job",
        NpcId.MsMercer => "2+ Hearts: +20% Study XP & -30% Class Suspicion",
        NpcId.Danny => "2+ Hearts: Clue Radar & wider Cheat/Distraction window",
        NpcId.Rocco => "2+ Hearts: +25% Combat Training XP",
        NpcId.MrPembrook => "2+ Hearts: Inspection leniency & slower curfew alert",
        NpcId.Tessa => "2+ Hearts: Extra 10% Black Market discount",
        NpcId.Nadia => "2+ Hearts: +20% Charm XP & Fair backstage perk",
        NpcId.ViperCrane => SceneCast.IsViperUnmasked(state) ? "Act 1 Syndicate Boss" : "Carries everyone's bags",
        NpcId.Clara => "Likes what the garden grows",
        NpcId.Julian => "Likes mint, tea and Fizzy Study Cola",
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
    };

    // -------------------------------------------------------------------------
    // 4. Tessa's School Black Market & Consumables/Gadgets
    // -------------------------------------------------------------------------

    public static void OpenBlackMarket(GameState state, int playerId)
    {
        state.SchoolLife.ActiveByPlayer[playerId] = new PlayerActivitySession
        {
            Kind = ActivityKind.BlackMarket,
            ShopCategory = BlackMarketCategory.DormUpgrades,
            SelectedIndex = 0
        };
    }

    public static void OpenDormEditor(GameState state, int playerId)
    {
        state.SchoolLife.ActiveByPlayer[playerId] = new PlayerActivitySession
        {
            Kind = ActivityKind.DormEditor,
            SelectedIndex = 0,
            DormCursorX = 6,
            DormCursorY = 5
        };
    }

    public static void OpenReportCard(GameState state, int playerId, ReportView report) =>
        state.SchoolLife.ActiveByPlayer[playerId] = new PlayerActivitySession { Kind = ActivityKind.ReportCard, Report = report };

    /// <summary>What an item is called today. The desk and the bag are sold one step at a time, each under its own name.</summary>
    public static string LabelOf(GameState state, BlackMarketItem item) => item.ItemId switch
    {
        "desk_upgrade" => DormCustomization.DeskName(Math.Min(DormCustomization.TopTier, state.Dorm.StudyDeskTier + 1)),
        "bag_upgrade" => DormCustomization.BagName(Math.Min(DormCustomization.TopTier, state.Dorm.PunchingBagTier + 1)),
        _ => item.Label
    };
    public static void OpenSongPicker(GameState state, int playerId, SongId song = SongId.WillowMorning, InstrumentKind instrument = InstrumentKind.Guitar, string note = "") =>
        state.SchoolLife.ActiveByPlayer[playerId] = new PlayerActivitySession
        {
            Kind = ActivityKind.SongPicker,
            Songs = new SongPickerState { Song = song, Instrument = MusicSystem.InstrumentFor(state, song, instrument), Note = note }
        };

    public static void OpenRhythm(GameState state, int playerId) =>
        state.SchoolLife.ActiveByPlayer[playerId] = new PlayerActivitySession { Kind = ActivityKind.Rhythm };

    public static int GetTotalDiscountPercent(GameState state)
    {
        var charmPct = SkillSystem.ShopDiscountPercent(SkillSystem.GetLevel(state, SkillId.Charm));
        var tessaPct = HasFriendshipPerk(state, NpcId.Tessa) ? 10 : 0;
        return Math.Min(45, charmPct + tessaPct);
    }

    /// <summary>What is on one of Tessa's shelves today. She only keeps blossom pins while somebody has a use for one.</summary>
    public static IReadOnlyList<BlackMarketItem> OnTheShelf(GameState state, BlackMarketCategory category) =>
        [.. BlackMarketCatalog.Where(i => i.Category == category && IsStocked(state, i))];

    private static bool IsStocked(GameState state, BlackMarketItem item) => item.ItemId != RomanceSystem.ConfessionItemId || BlossomPins.IsNeeded(state);

    public static int GetEffectivePrice(GameState state, BlackMarketItem item)
    {
        var pct = GetTotalDiscountPercent(state);
        return Math.Max(5, (int)MathF.Round(item.BasePrice * (1f - pct / 100f)));
    }

    public static bool TryBuyBlackMarketItem(
        GameState state,
        int playerId,
        string itemId,
        out string message,
        List<SimSoundEvent>? events = null)
    {
        var item = BlackMarketCatalog.FirstOrDefault(i => i.ItemId == itemId);
        if (item == null || !IsStocked(state, item))
        {
            message = "Item not stocked by Tessa.";
            events?.Add(SimSoundEvent.Error);
            return false;
        }

        var price = GetEffectivePrice(state, item);
        if (state.Money < price)
        {
            message = $"Need ${price} (you have ${state.Money}). Try an Odd Job or Club!";
            state.ToastMessage = message;
            state.ToastTimer = 3f;
            events?.Add(SimSoundEvent.Error);
            return false;
        }

        // Apply dorm upgrades immediately; other items go into inventory/decor ownership.
        if (itemId == "desk_upgrade")
        {
            if (state.Dorm.StudyDeskTier >= 3)
            {
                message = "Dorm Study Desk is already max Tier 3!";
                events?.Add(SimSoundEvent.Error);
                return false;
            }
            message = $"Bought {LabelOf(state, item)} for ${price}!";
            state.Money -= price;
            DormCustomization.UpgradeStudyDesk(state, events);
            AddFriendship(state, NpcId.Tessa, 8, events);
            return true;
        }

        if (itemId == "bag_upgrade")
        {
            if (state.Dorm.PunchingBagTier >= 3)
            {
                message = "Dorm Punching Bag is already max Tier 3!";
                events?.Add(SimSoundEvent.Error);
                return false;
            }
            message = $"Bought {LabelOf(state, item)} for ${price}!";
            state.Money -= price;
            DormCustomization.UpgradePunchingBag(state, events);
            AddFriendship(state, NpcId.Tessa, 8, events);
            return true;
        }

        state.Money -= price;
        if (itemId == "disguise_poster_kit")
        {
            state.Dorm.CorkboardDisguised = true;
            if (!state.Dorm.OwnedDecorIds.Contains("poster_band")) state.Dorm.OwnedDecorIds.Add("poster_band");
        }
        else if (itemId is "dorm_lamp" or "dorm_rug" or DormCustomization.FairyLightsId)
        {
            if (!state.Dorm.OwnedDecorIds.Contains(itemId)) state.Dorm.OwnedDecorIds.Add(itemId);
        }

        AddInventoryItem(state, item.ItemId, item.Label, item.Description, 1, item.IsContraband);
        if (item.IsContraband) DormCustomization.MarkContrabandAcquired(state);
        if (item.IsGadget)
        {
            var buyer = state.GetPlayer(playerId);
            buyer.EquippedGadget = item.ItemId;
            var slot = CombatSystem.HotbarSlotForItemId(item.ItemId);
            if (slot >= 0) buyer.HotbarIndex = slot;
        }
        else if (CombatSystem.HotbarSlotForItemId(item.ItemId) >= 0)
        {
            // Snacks also stock slot 5 (Fizz/Snack) on the combat hotbar
            state.GetPlayer(playerId).HotbarIndex = CombatSystem.HotbarSlotForItemId(item.ItemId);
        }
        AddFriendship(state, NpcId.Tessa, 6, events);

        message = $"Bought {item.Label} for ${price}!" + (item.IsContraband ? " (Contraband - hide in Dorm Secret Stash!)" : "");
        state.ToastMessage = message;
        state.ToastTimer = 3.8f;
        events?.Add(SimSoundEvent.Interact);
        return true;
    }

    public static bool UseConsumable(GameState state, int playerId, string itemId, List<SimSoundEvent>? events = null)
    {
        var stack = state.Inventory.FirstOrDefault(i => i.ItemId == itemId && i.Quantity > 0);
        if (stack == null) return false;
        var p = state.GetPlayer(playerId);

        switch (itemId)
        {
            case "cafeteria_bento":
                p.Stamina = Math.Min(p.MaxStamina, p.Stamina + 55f);
                p.Hp = Math.Min(p.MaxHp, p.Hp + 25f);
                state.ToastMessage = "Ate Cafeteria Bento (+55 Stamina, +25 HP)!";
                break;
            case "espresso_soda":
                p.Stamina = Math.Min(p.MaxStamina, p.Stamina + 35f);
                state.SchoolLife.Knowledge = Math.Min(100, state.SchoolLife.Knowledge + 8);
                state.ToastMessage = "Drank Fizzy Study Cola (+35 Stamina, +8 Knowledge)!";
                break;
            case "precinct_snack":
                p.Stamina = Math.Min(p.MaxStamina, p.Stamina + 30f);
                state.ToastMessage = "Ate Precinct Granola Bar (+30 Stamina)!";
                break;
            default:
                return false;
        }

        stack.Quantity--;
        if (stack.Quantity <= 0) state.Inventory.Remove(stack);
        state.ToastTimer = 3f;
        events?.Add(SimSoundEvent.Interact);
        return true;
    }

    public static bool HasItem(GameState state, string itemId) =>
        state.Inventory.Any(i => i.ItemId == itemId && i.Quantity > 0);

    /// <summary>Uses up one of an item, and returns false when there is none.</summary>
    public static bool TakeInventoryItem(GameState state, string itemId)
    {
        if (state.Inventory.FirstOrDefault(i => i.ItemId == itemId && i.Quantity > 0) is not { } stack) return false;
        stack.Quantity--;
        if (stack.Quantity <= 0) state.Inventory.Remove(stack);
        return true;
    }

    public static void AddInventoryItem(GameState state, string itemId, string label, string description, int qty, bool isContraband)
    {
        var existing = state.Inventory.FirstOrDefault(i => i.ItemId == itemId);
        if (existing != null)
        {
            existing.Quantity += qty;
            return;
        }
        state.Inventory.Add(new InventoryStack
        {
            ItemId = itemId,
            Label = label,
            Description = description,
            Quantity = qty,
            IsContraband = isContraband
        });
    }
}
