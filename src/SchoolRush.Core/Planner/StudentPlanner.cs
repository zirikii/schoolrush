namespace SchoolRush.Core;

/// <summary>The pages of the student planner, in the order of their tabs.</summary>
public enum PlannerTab
{
    Today,
    Grades,
    Garden,
    Music,
    Notebook
}

/// <summary>Whether the planner is open on this computer, and where. Nobody else sees it, so none of it is saved or sent.</summary>
public sealed class PlannerState
{
    public static readonly PlannerTab[] Tabs = [PlannerTab.Today, PlannerTab.Grades, PlannerTab.Garden, PlannerTab.Music, PlannerTab.Notebook];

    public bool Open { get; private set; }
    public PlannerTab Tab { get; private set; } = PlannerTab.Today;
    /// <summary>The line of today's list that the arrow keys are on.</summary>
    public int Row { get; private set; }

    /// <summary>Opens on today's list. That is what anybody opens a planner for.</summary>
    public void Toggle()
    {
        if (Open) Close();
        else OpenAt(PlannerTab.Today);
    }

    public void OpenAt(PlannerTab tab)
    {
        Open = true;
        SelectTab(tab);
    }

    public void Close() => Open = false;

    public void SelectTab(PlannerTab tab) => (Tab, Row) = (tab, 0);

    public void StepTab(int by) => SelectTab(Tabs[(Array.IndexOf(Tabs, Tab) + by % Tabs.Length + Tabs.Length) % Tabs.Length]);

    public void MoveRow(int by) => Row = Math.Clamp(Row + by, 0, StudentPlanner.DailyTasks - 1);

    public void SelectRow(int row) => Row = Math.Clamp(row, 0, StudentPlanner.DailyTasks - 1);

    public static string Label(PlannerTab tab) => tab switch
    {
        PlannerTab.Today => "Today",
        PlannerTab.Grades => "Grades",
        PlannerTab.Garden => "Garden",
        PlannerTab.Music => "Music",
        PlannerTab.Notebook => "Notebook",
        _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
    };
}

/// <summary>One line of today's list.</summary>
/// <param name="Count">How far along it is, in a word or two.</param>
/// <param name="Hint">What to do next and where, or a kind word once it is done.</param>
public sealed record PlannerTask(MenuIcon Icon, string Label, string Count, string Hint, bool IsDone);

public enum PlannerTone
{
    Quiet,
    Good,
    Waiting,
    Calling
}

/// <summary>What the badge under the clock says.</summary>
public readonly record struct PlannerBadge(int Done, int Total, string Letter, string Garden, PlannerTone GardenTone, string Music, PlannerTone MusicTone)
{
    public bool IsAllDone => Done == Total;
}

/// <summary>
/// Reads a whole school day out of the game: what is done, what is left and where it is. It never changes anything, and
/// it keeps nothing of its own, so a guest's planner says the same as the host's.
/// </summary>
public static class StudentPlanner
{
    public const int DailyTasks = 6;
    /// <summary>How many people make it a sociable day.</summary>
    public const int FriendsADay = 3;

    /// <summary>The planner stays in the bag during fights, scenes, talks and songs, and while something else is open.</summary>
    public static bool CanOpen(GameState state, int playerId) =>
        state is { Scene: null, Combat: not { Active: true }, Act1Victory: not { Showing: true } }
        && RpgSimulation.GetDialogue(state, playerId) == null
        && !SchoolLifeSystems.HasActiveSession(state, playerId)
        && state.GetPlayer(playerId).Performance == null
        && !MusicSystem.IsMusicMade(state);

    public static IReadOnlyList<PlannerTask> Today(GameState state, int playerId) =>
        [Class(state), Garden(state), Animals(state), Practice(state), Friends(state, playerId), Gift(state, playerId)];

    /// <summary>Where a line of today's list leads: a page of the planner, or null for the friends in the journal.</summary>
    public static PlannerTab? PageFor(int row) => row switch
    {
        0 => PlannerTab.Grades,
        1 or 2 => PlannerTab.Garden,
        3 => PlannerTab.Music,
        4 or 5 => null,
        _ => throw new ArgumentOutOfRangeException(nameof(row), row, null)
    };

    public static PlannerBadge Badge(GameState state, int playerId)
    {
        var tasks = Today(state, playerId);
        var beds = Beds(state);
        var (garden, gardenTone) = beds switch
        {
            { Ripe: > 0 } => ($"{beds.Ripe} ripe", PlannerTone.Calling),
            { Thirsty: > 0 } => ($"{beds.Thirsty} dry", PlannerTone.Waiting),
            { Growing: > 0 } => ("OK", PlannerTone.Good),
            _ => ("Bare", PlannerTone.Quiet)
        };
        var (music, musicTone) = Recitals.IsCalling(state) ? ("Show!", PlannerTone.Calling)
            : HasPlayedToday(state) ? ("Done", PlannerTone.Good)
            : ($"{state.Music.Readiness:0}%", PlannerTone.Waiting);
        return new(tasks.Count(t => t.IsDone), tasks.Count, OverallLetter(state), garden, gardenTone, music, musicTone);
    }

    /// <summary>One letter for all four subjects together.</summary>
    public static string OverallLetter(GameState state) =>
        AcademicRecordSystem.LetterFor(Enum.GetValues<SubjectId>().Average(s => AcademicRecordSystem.ScoreOf(state, s)));

    /// <summary>The open plots by what they want. Ripe and thirsty ones are counted apart from each other.</summary>
    public static (int Growing, int Ripe, int Thirsty) Beds(GameState state)
    {
        var planted = Enumerable.Range(0, GardenSystem.PlotCount)
            .Where(i => GardenSystem.IsOpen(state, i) && state.Garden.Plots[i].Crop != null)
            .Select(i => (IsRipe: GardenSystem.StageOf(state, i) == CropStage.Ready, state.Garden.Plots[i].Watered)).ToList();
        return (planted.Count(p => !p.IsRipe), planted.Count(p => p.IsRipe), planted.Count(p => !p.IsRipe && !p.Watered));
    }

    /// <summary>Everyone who can be found on campus and hasn't had a word from this player today.</summary>
    public static IReadOnlyList<NpcState> StillToGreet(GameState state, int playerId) =>
        [.. AboutToday(state).Where(n => !HasGreeted(state, playerId, n))];

    /// <summary>Whether a player has talked to someone today. The candidates count each player for themselves.</summary>
    public static bool HasGreeted(GameState state, int playerId, NpcState npc) =>
        RomanceSystem.IsCandidate(npc.Id) ? RomanceSystem.Of(state, playerId, npc.Id).LastChatDay == state.Clock.DayNumber : npc.TalkedToday;

    /// <summary>Practice or a recital. Either is a day's music.</summary>
    public static bool HasPlayedToday(GameState state) => state.Music.PracticedToday || WonToday(state);

    private static bool WonToday(GameState state) => state.Music.Ribbons.LastOrDefault()?.DayNumber == state.Clock.DayNumber;

    /// <summary>What a class comes to today.</summary>
    public static string ClassToday(DayClock clock) => clock.IsWeekend ? "No class" : SchoolLifeSystems.RecommendedExamKind(clock) switch
    {
        ExamKind.MorningClass => "Class",
        ExamKind.WeeklyQuiz => "Quiz",
        ExamKind.TermExam => "Exam",
        var kind => throw new ArgumentOutOfRangeException(nameof(clock), kind, null)
    };

    private static IEnumerable<NpcState> AboutToday(GameState state) =>
        state.Npcs.Where(n => n.Zone != WillowCreekWorld.OutOfSight.Zone && !(n.Id == NpcId.ViperCrane && SceneCast.IsViperUnmasked(state)));

    private static PlannerTask Class(GameState state)
    {
        var attended = state.SchoolLife.ClassAttendedToday;
        var studied = state.Grades.EarnedToday.GetValueOrDefault(SubjectId.Homeroom) > 0f;
        var today = ClassToday(state.Clock);
        return new(MenuIcon.ReportCard, state.Clock.IsWeekend ? "Study a little" : "Go to class or study",
            attended ? $"Marked: {state.SchoolLife.LastGrade}" : studied ? "Studied" : today,
            attended ? "In the book. Ms. Mercer has moved on to her tea."
            : studied ? "Good enough for an honest day."
            : state.Clock.IsWeekend ? "No class today. Any desk will do, even yours in 204."
            : today switch
            {
                "Class" => "The desks in Homeroom 2B, or any study desk.",
                "Quiz" => "It's quiz day. The desks are in Homeroom 2B.",
                _ => "It's exam day. The desks are in Homeroom 2B."
            },
            attended || studied);
    }

    private static PlannerTask Garden(GameState state)
    {
        var (growing, ripe, thirsty) = Beds(state);
        var isDone = growing > 0 && ripe == 0 && thirsty == 0;
        return new(MenuIcon.Garden, "Tend the garden",
            growing + ripe == 0 ? "Beds are bare" : ripe > 0 ? $"{ripe} ripe" : $"{growing - thirsty} of {growing} watered",
            isDone ? "Everything has had its drink. Go on, look proud."
            : growing + ripe == 0 ? "Seeds are in the crate, up in the School Garden."
            : ripe > 0 ? $"{Plots(ripe)} ready to pick in the School Garden."
            : state.Garden.WateringCan == 0 ? $"{Plots(thirsty)} thirsty. Fill the watering can first."
            : $"{Plots(thirsty)} thirsty in the School Garden.",
            isDone);

        static string Plots(int count) => count == 1 ? "One plot is" : $"{count} plots are";
    }

    private static PlannerTask Animals(GameState state)
    {
        var residents = AnimalSystem.Residents(state).ToList();
        var waiting = residents.Where(a => !a.PettedToday).Select(a => AnimalSystem.Spec(a.Id).Name).ToList();
        var isFed = state.Animals.TroughFilled;
        return new(MenuIcon.Animals, "Feed and pet the animals",
            $"{residents.Count - waiting.Count} of {residents.Count} petted",
            !isFed && state.Animals.HayBales == 0 ? $"Out of hay! The garden crate has it for ${GardenShop.HayPrice}."
            : !isFed ? "The trough is empty. One bale of hay fills it."
            : waiting.Count == 0 ? "All fed, all petted. Cluckers has signed it off."
            : waiting.Count == 1 ? $"Fed. {waiting[0]} is still waiting for a pat."
            : waiting.Count == 2 ? $"Fed. {waiting[0]} and {waiting[1]} are waiting."
            : $"Fed. {waiting[0]} and {waiting.Count - 1} more would like a pat.",
            isFed && waiting.Count == 0);
    }

    private static PlannerTask Practice(GameState state)
    {
        var wonToday = WonToday(state);
        var isDone = HasPlayedToday(state);
        var isReady = state.Music.Readiness >= MusicSystem.ReadyForRecital;
        return new(MenuIcon.MusicRoom, "Practice with the band",
            wonToday ? "Recital played" : $"Band {state.Music.Readiness:0}% ready",
            wonToday ? "They clapped. Some of them stood up. You can sit now."
            : Recitals.IsCalling(state) ? "Recital night! The mic is live in the Music Room."
            : isDone ? isReady ? "Ready for a recital. Fridays after 17:00 are best." : "Played for today. Again tomorrow, says Nadia."
            : "Pick up the guitar in the Music Room for one song.",
            isDone);
    }

    private static PlannerTask Friends(GameState state, int playerId)
    {
        var about = AboutToday(state).ToList();
        var left = StillToGreet(state, playerId);
        var greeted = about.Count - left.Count;
        var goal = Math.Clamp(about.Count, 1, FriendsADay);
        return new(MenuIcon.Talk, "Chat with friends", $"{Math.Min(greeted, goal)} of {goal}",
            greeted >= goal ? "A sociable day. Your cover is very well liked."
            : left.Count == 0 ? "Nobody is about right now."
            : Nearest(left[state.Clock.DayNumber % left.Count]),
            greeted >= goal);

        string Nearest(NpcState npc) => $"{SceneCast.KnownAs(state, npc).Name}: {SceneCast.WhereIs(state, npc)}";
    }

    private static PlannerTask Gift(GameState state, int playerId)
    {
        var gifts = state.SchoolLife.GiftedToday.Count(id => !RomanceSystem.IsCandidate(id))
                    + RomanceSystem.Candidates.Count(id => RomanceSystem.GaveGiftToday(state, playerId, id));
        var hasOne = state.Inventory.Any(i => i.Quantity > 0 && (RomanceCatalog.IsGift(i.ItemId) || GardenShop.Good(i.ItemId) != null));
        return new(MenuIcon.Gift, "Give somebody a present", gifts > 0 ? $"{gifts} given" : hasOne ? "One in the bag" : "None yet",
            gifts > 0 ? "Somebody is showing it to somebody else right now."
            : hasOne ? "There's something nice in your bag already."
            : "A fresh egg or something you grew always goes down well.",
            gifts > 0);
    }
}
