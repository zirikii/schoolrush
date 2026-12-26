namespace SchoolRush.Core;

/// <summary>Writes both pages of a tab of the student planner, fresh from the game every time.</summary>
public static partial class PlannerPages
{
    private const int Tight = 8;

    /// <param name="row">What the arrow keys are on, on the pages where that is anything.</param>
    public static IReadOnlyList<PlannerMark> Build(GameState state, int playerId, PlannerTab tab, int row = 0)
    {
        List<PlannerMark> marks = [];
        // The last line of today's list can go away while the planner is open.
        row = Math.Clamp(row, 0, Math.Max(0, StudentPlanner.RowsOn(state, playerId, tab) - 1));
        var (left, right) = (new PageWriter(marks, PlannerLayout.LeftPage), new PageWriter(marks, PlannerLayout.RightPage));
        switch (tab)
        {
            case PlannerTab.Today:
                TodayList(state, playerId, row, left);
                TodayAhead(state, playerId, right);
                break;
            case PlannerTab.Grades:
                Subjects(state, left);
                Standing(state, right);
                break;
            case PlannerTab.Garden:
                Beds(state, left);
                PenAndAlmanac(state, right);
                break;
            case PlannerTab.Music:
                Songs(state, left);
                Stage(state, right);
                break;
            case PlannerTab.Notebook:
                Case(state, left);
                Projects(state, right);
                break;
            case PlannerTab.Hearts:
                HeartsList(state, playerId, row, left);
                HeartsOf(state, playerId, RomanceSystem.Candidates[row], right);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(tab), tab, null);
        }
        return marks;
    }

    /// <summary>What the undercover half of the player writes under the homework.</summary>
    private static readonly string[] NotesToSelf =
    [
        "Case notes: nobody suspects a thing. Also, buy radish seeds.",
        "Do NOT salute Uncle Lou in the hallway. Again.",
        "The hens have a chain of command. Find out who's at the top.",
        "If anyone asks, I'm seventeen and I love algebra. Practice saying it.",
        "Stop walking the garden perimeter. It's a garden.",
        "Left the badge in 204. Left the guitar in 204. Check which is which.",
        "Expenses: hay, $5. The Chief will have questions about the hay.",
        "Ate lunch sitting down, with people. File under: suspicious. File under: nice.",
        "Read nobody their rights today. Read a report card instead."
    ];

    private static void TodayList(GameState state, int playerId, int focus, PageWriter page)
    {
        var tasks = StudentPlanner.Today(state, playerId);
        var y = page.Title(MenuIcon.Today, "Today", $"{state.Clock.FormatDayStamp()}, Day {state.Clock.DayNumber}, {state.Clock.FormatTime()}");
        var done = tasks.Count(t => t.IsDone);
        var count = done == tasks.Count ? "All done!" : $"{done} of {tasks.Count} done";
        page.Add(new BarMark(new(page.Inside.X, y + 7, page.Inside.W - 116, 14), (float)done / tasks.Count, PlannerInk.Good));
        page.TextRight(count, page.Inside.Right, y + 4, PlannerType.Note, done == tasks.Count ? PlannerInk.Good : PlannerInk.Ink);

        for (var i = 0; i < tasks.Count; i++)
        {
            var (task, area) = (tasks[i], PlannerLayout.Task(i));
            page.Panel(area, i == focus);
            page.Tick(area.X + 14, area.CenterY - 14, task.IsDone, 28);
            page.Icon(task.Icon, area.X + 54, area.CenterY - 16, 32);
            page.Text(task.Label, area.X + 98, area.Y + 12, PlannerType.Head, task.IsDone ? PlannerInk.Soft : PlannerInk.Ink);
            page.TextRight(task.Count, area.Right - 14, area.Y + 14, PlannerType.Note, task.IsDone ? PlannerInk.Good : PlannerInk.Waiting);
            page.Text(task.Hint, area.X + 98, area.Y + 42, PlannerType.Note, PlannerInk.Soft);
        }

        var note = PlannerLayout.Task(tasks.Count);
        if (StudentPlanner.Reminder(state, playerId) is { } reminder)
        {
            page.Panel(note, focus == tasks.Count);
            page.Icon(reminder.Icon, note.X + 14, note.CenterY - 16, 32);
            page.Text(reminder.Label, note.X + 60, note.Y + 12, PlannerType.Head);
            page.TextRight(reminder.When, note.Right - 14, note.Y + 14, PlannerType.Note, PlannerInk.Waiting);
            page.Text(reminder.Hint, note.X + 60, note.Y + 42, PlannerType.Note, PlannerInk.Soft);
            return;
        }
        page.Icon(MenuIcon.Notebook, note.X + 14, note.Y + 14, 32);
        page.Wrapped(NotesToSelf[state.Clock.DayNumber % NotesToSelf.Length], note.X + 60, note.Y + 12, note.W - 74, PlannerType.Note, PlannerInk.Soft);
    }

    private static void TodayAhead(GameState state, int playerId, PageWriter page)
    {
        var (left, right) = (page.Inside.X, page.Inside.Right);
        var y = page.Heading(MenuIcon.ReportCard, "This week", page.Inside.Y, $"Week {state.Clock.Week}");
        const int dayW = 80, dayGap = 3, dayH = 104;
        foreach (var day in Enum.GetValues<DayOfWeekId>())
        {
            var area = new UiRect(left + (int)day * (dayW + dayGap), y, dayW, dayH);
            page.Panel(area, day == state.Clock.DayOfWeek);
            page.TextCentered(DayClock.DayLabel(day), area.CenterX, area.Y + 8, PlannerType.Head, day < state.Clock.DayOfWeek ? PlannerInk.Soft : PlannerInk.Ink);
            var (icon, first, second) = OnA(day, state.Clock.Week);
            page.Icon(icon, area.CenterX - 16, area.Y + 32, 32);
            page.TextCentered(first, area.CenterX, area.Y + 68, PlannerType.Small, PlannerInk.Soft);
            page.TextCentered(second, area.CenterX, area.Y + 84, PlannerType.Small, PlannerInk.Soft);
        }
        y += dayH + 16;

        y = page.Heading(MenuIcon.MoveRight, "Worth doing next", y);
        var next = StudentPlanner.Today(state, playerId).FirstOrDefault(t => !t.IsDone);
        var card = new UiRect(left, y, page.Inside.W, 76);
        page.Panel(card);
        page.Icon(next?.Icon ?? MenuIcon.Dorm, card.X + 14, card.CenterY - 16, 32);
        page.Text(next?.Label ?? "Nothing. Really.", card.X + 60, card.Y + 12, PlannerType.Head);
        page.Text(next?.Hint ?? "Have a quiet evening. You've earned a school night.", card.X + 60, card.Y + 42, PlannerType.Note, PlannerInk.Soft);
        y = card.Bottom + 16;

        var goal = StoryPlan.Next(state);
        y = page.Heading(MenuIcon.CaseBoard, "The case can wait, but", y);
        card = new UiRect(left, y, page.Inside.W, 132);
        page.Panel(card);
        page.Text(goal.Title, card.X + 14, card.Y + 12, PlannerType.Head);
        page.Wrapped(goal.Text, card.X + 14, card.Y + 40, card.W - 28, PlannerType.Note, PlannerInk.Soft);
        y = card.Bottom + 16;

        var waiting = StudentPlanner.StillToGreet(state, playerId);
        y = page.Heading(MenuIcon.People, "Not said hello to yet", y, waiting.Count == 0 ? "" : $"{waiting.Count} about");
        if (waiting.Count == 0) page.Text("You've talked to everyone there is. Even the shy one.", left, y, PlannerType.Note, PlannerInk.Soft);
        const int rows = 6, rowH = 24;
        for (var i = 0; i < Math.Min(rows, waiting.Count); i++)
        {
            // A different few each day, so nobody is always at the bottom.
            var npc = waiting[(i + state.Clock.DayNumber) % waiting.Count];
            page.Text(SceneCast.KnownAs(state, npc).Name, left, y + i * rowH, PlannerType.Note);
            page.TextRight(SceneCast.WhereIs(state, npc), right, y + i * rowH, PlannerType.Note, PlannerInk.Soft);
        }
    }

    /// <summary>What every week has on a day: the sign for it, and up to two things in a word each.</summary>
    private static (MenuIcon Icon, string First, string Second) OnA(DayOfWeekId day, int week) => day switch
    {
        DayOfWeekId.Fri => (MenuIcon.MusicRoom, week >= 2 ? "Exam" : "Quiz", "Recital"),
        DayOfWeekId.Sat => (MenuIcon.MusicRoom, "No class", "Recital"),
        DayOfWeekId.Sun => (MenuIcon.Dorm, "No class", "Term end"),
        _ => (MenuIcon.Classrooms, "Class", "")
    };

    private static void Subjects(GameState state, PageWriter page)
    {
        var y = page.Title(MenuIcon.ReportCard, "Grades", $"Term {state.Grades.Term}, so far");
        foreach (var subject in Enum.GetValues<SubjectId>())
        {
            var score = AcademicRecordSystem.ScoreOf(state, subject);
            var earned = state.Grades.EarnedToday.GetValueOrDefault(subject);
            var card = new UiRect(page.Inside.X, y, page.Inside.W, 144);
            var x = card.X + 72;
            page.Panel(card);
            page.Add(new SubjectMark(new(card.X + 14, card.Y + 14, 48, 48), subject));
            page.Text(AcademicRecordSystem.Label(subject), x, card.Y + 14, PlannerType.Head);
            page.TextRight(AcademicRecordSystem.LetterFor(score), card.Right - 16, card.Y + 20, PlannerType.Huge, InkFor(score));
            page.Add(new BarMark(new(x, card.Y + 45, 340, 14), score / AcademicRecordSystem.MaxScore, InkFor(score)));
            page.Text($"{score:0}", x + 352, card.Y + 42);
            page.Wrapped(AcademicRecordSystem.CommentOn(subject, score), x, card.Y + 72, card.W - 86, PlannerType.Note, PlannerInk.Soft);
            var isFull = earned >= AcademicRecordSystem.MostCreditPerDay;
            page.Tick(x, card.Y + 116, isFull);
            page.Text(isFull ? "That's all it takes in a day. Go outside." : $"{earned:0.#} of {AcademicRecordSystem.MostCreditPerDay:0} today. {WaysToEarn(subject)}",
                x + 24, card.Y + 117, PlannerType.Small, isFull ? PlannerInk.Good : PlannerInk.Soft);
            y = card.Bottom + Tight;
        }
    }

    private static string WaysToEarn(SubjectId subject) => subject switch
    {
        SubjectId.Homeroom => "Papers, desks and good answers.",
        SubjectId.Agriculture => "Water, pick, feed and pet.",
        SubjectId.Music => "Practice a song, or play a recital.",
        SubjectId.Conduct => "Hit the bag, and keep out of trouble.",
        _ => throw new ArgumentOutOfRangeException(nameof(subject), subject, null)
    };

    private static void Standing(GameState state, PageWriter page)
    {
        var (left, right) = (page.Inside.X, page.Inside.Right);
        var now = AcademicRecordSystem.Preview(state);
        var y = page.Heading(MenuIcon.Skills, "Grade average", page.Inside.Y, $"Standing: {AcademicRecordSystem.Label(state.Grades.Honor)}");
        var card = new UiRect(left, y, page.Inside.W, 108);
        page.Panel(card);
        page.Text($"{now.Gpa:0.0}", card.X + 18, card.Y + 26, PlannerType.Huge, HonorInk(now.Honor));
        page.TextCentered(StudentPlanner.OverallLetter(state), card.X + 60, card.Y + 74, PlannerType.Head, PlannerInk.Soft);
        page.Text($"On Sunday: {AcademicRecordSystem.Label(now.Honor)}", card.X + 122, card.Y + 14, PlannerType.Head);
        page.Add(new BarMark(new(card.X + 122, card.Y + 45, card.W - 140, 14), now.Gpa / 4f, HonorInk(now.Honor),
            AcademicRecordSystem.NextTier(now.Gpa) is { } mark ? mark.Gpa / 4f : null));
        page.Text(AcademicRecordSystem.NextTier(now.Gpa) is { } next
                ? $"{AcademicRecordSystem.Label(next.Tier)} takes {next.Gpa:0.0}. That's {next.Gpa - now.Gpa:0.0} to go."
                : "It doesn't get any higher than that.",
            card.X + 122, card.Y + 72, PlannerType.Note, PlannerInk.Soft);
        y = card.Bottom + 14;

        y = page.Heading(MenuIcon.Gift, "What it would bring", y);
        foreach (var perk in AcademicRecordSystem.PerksOf(now.Honor))
        {
            page.Tick(left + 4, y + 1, isDone: now.Honor != HonorTier.None);
            page.Text(perk, left + 32, y, PlannerType.Note, PlannerInk.Soft);
            y += 24;
        }
        y = page.Inside.Y + 290;

        y = page.Heading(MenuIcon.Journal, "Stamped so far", y, state.Grades.ReportCards.Count == 0 ? "" : $"{AcademicRecordSystem.TermsOnHonorRoll(state)} on the Honor Roll");
        const int terms = 5;
        if (state.Grades.ReportCards.Count == 0)
            page.Wrapped("Nothing yet. Ms. Mercer stamps the first card when the week is out.", left, y, page.Inside.W, PlannerType.Note, PlannerInk.Soft);
        foreach (var past in state.Grades.ReportCards.TakeLast(terms).Reverse())
        {
            page.Text($"Term {past.Term}", left, y);
            page.Text($"{past.Gpa:0.0}", left + 120, y, PlannerType.Note, HonorInk(past.Honor));
            page.Text(AcademicRecordSystem.Label(past.Honor), left + 180, y, PlannerType.Note, PlannerInk.Soft);
            page.TextRight(past.Scholarship > 0 ? $"${past.Scholarship}" : "-", right, y, PlannerType.Note, PlannerInk.Soft);
            y += 24;
        }

        y = page.Inside.Bottom - 152;
        var plaque = CozyArt.Cells["honor_plaque"];
        var hangs = new PlaqueMark(new(left, y, plaque.W * PlaqueMark.Scale, plaque.H * PlaqueMark.Scale));
        page.Add(hangs);
        var x = hangs.Area.Right + 20;
        page.Text("The hallway plaque", x, y + 14, PlannerType.Head);
        page.Wrapped(state.Grades.Honor switch
        {
            HonorTier.DeansList => "In brass, with a gold star. It's an alias. It's also the best grade you ever got.",
            HonorTier.HonorRoll => "Your name is up, outside Dorm 204. Nobody has ever blown their cover this neatly.",
            _ => $"Two empty strips outside Dorm 204. An average of {AcademicRecordSystem.GpaFor(HonorTier.HonorRoll):0.0} puts your name on one."
        }, x, y + 44, right - x, PlannerType.Note, PlannerInk.Soft);
    }

    private static PlannerInk InkFor(float score) => score switch { >= 87f => PlannerInk.Good, >= 70f => PlannerInk.Waiting, _ => PlannerInk.Bad };

    private static PlannerInk HonorInk(HonorTier honor) => honor switch
    {
        HonorTier.DeansList => PlannerInk.Gold,
        HonorTier.HonorRoll => PlannerInk.Good,
        HonorTier.GoodStanding => PlannerInk.Waiting,
        HonorTier.None => PlannerInk.Soft,
        _ => throw new ArgumentOutOfRangeException(nameof(honor), honor, null)
    };
}
