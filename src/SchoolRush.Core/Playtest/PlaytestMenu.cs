namespace SchoolRush.Core;

public enum PlaytestTab { Jump, Story, Stats, Cozy, Music, Romance, Assists }

/// <summary>Something to click. One without a <paramref name="Click"/> is shown greyed out.</summary>
public sealed record MenuControl(string Name, UiRect Area, string Label, bool On, Action? Click)
{
    /// <summary>The one of its row that most people want.</summary>
    public bool Suggested { get; init; }
}

public enum MenuTextTone { Heading, Body, Faint, Good }

public sealed record MenuText(int X, int Y, string Text, MenuTextTone Tone);

/// <summary>One look of the menu: what to draw and what can be clicked.</summary>
public sealed record MenuPage(IReadOnlyList<UiRect> Cards, IReadOnlyList<MenuText> Texts, IReadOnlyList<MenuControl> Controls)
{
    public MenuControl? At(int x, int y) => Controls.FirstOrDefault(c => c.Area.Contains(x, y));

    public MenuControl? Named(string name) => Controls.FirstOrDefault(c => c.Name == name);
}

/// <summary>
/// The playtest menu, on the 1600x960 canvas. It lays itself out from the lists of sequences, flags, dials and tools,
/// so a new one of any of those shows up without work here.
/// </summary>
public sealed class PlaytestMenu
{
    public const int HeadingChar = 14;
    public const int BodyChar = 8;
    public const int LineHeight = 17;
    private const int FlagsInARow = 3;

    public static readonly UiRect Window = new(40, 28, 1520, 904);

    private static readonly UiRect Body = new(64, 96, 1472, 780);
    private static readonly UiRect Content = Body with { X = Body.X + 208, W = Body.W - 208 };
    private static readonly string[] Answers = ["First", "Second", "Third"];
    private static readonly (string Label, int Minute)[] Times = [("Morning 07:00", 7 * 60), ("Noon 12:00", 12 * 60), ("Sunset 17:30", 17 * 60 + 30), ("Evening 20:00", 20 * 60), ("Curfew 22:30", 22 * 60 + 30)];

    private readonly Action<Act1Sequence, Act1Stop> _jump;
    private readonly Action<PlaytestCommand> _run;
    private readonly Func<PlaytestCommand, string?> _status;

    /// <param name="jump">Starts the game at a stop, with <see cref="Choices"/>.</param>
    /// <param name="run">Uses one of the tools.</param>
    /// <param name="status">What a tool is set to, such as "On", or null for one that is off or has nothing to set.</param>
    public PlaytestMenu(Action<Act1Sequence, Act1Stop> jump, Action<PlaytestCommand> run, Func<PlaytestCommand, string?> status) =>
        (_jump, _run, _status) = (jump, run, status);

    public bool Open { get; set; }

    public PlaytestTab Tab { get; set; }

    public string Chapter { get; set; } = Act1Sequences.Chapters[0].Chapter;

    public string StoryChapter { get; set; } = Act1Sequences.Chapters[0].Chapter;

    /// <summary>The answers a jump gives on the way.</summary>
    public StoryChoices Choices { get; set; } = new();

    /// <summary>Opens the menu at the chapter being played.</summary>
    public void OpenAt(GameState? state)
    {
        Open = true;
        if (state != null && Act1Sequences.Current(state) is { } here) Chapter = StoryChapter = here.Chapter;
    }

    /// <param name="state">The game going on, or null on the title screen, where only jumps and some tools work.</param>
    public MenuPage Build(GameState? state)
    {
        var page = new PageBuilder();
        foreach (var tab in Enum.GetValues<PlaytestTab>())
            page.Control($"tab:{tab}", new(Body.X + (int)tab * 186, 46, 178, 38), TabName(tab), tab == Tab, () => Tab = tab);
        page.Control("close", new(Body.Right - 160, 46, 160, 38), "Close  [F9]", false, () => Open = false);

        switch (Tab)
        {
            case PlaytestTab.Jump: BuildJump(page, state); break;
            case PlaytestTab.Story: BuildStory(page, state); break;
            case PlaytestTab.Stats: BuildStats(page, state); break;
            case PlaytestTab.Cozy: BuildCozy(page, state); break;
            case PlaytestTab.Music: BuildMusic(page, state); break;
            case PlaytestTab.Romance: BuildRomance(page, state); break;
            case PlaytestTab.Assists: BuildAssists(page, state); break;
            default: throw new ArgumentOutOfRangeException(nameof(Tab), Tab, null);
        }
        var now = state == null ? "No game is running. Jump somewhere to start one." : $"Now: {(Act1Sequences.Current(state) is { } here ? $"{here.Code} {here.Title}, " : "")}{StoryRunner.Describe(state)}";
        page.Text(Body.X, Body.Bottom + 14, now, MenuTextTone.Body);
        return page.Done();
    }

    private static string TabName(PlaytestTab tab) => tab switch
    {
        PlaytestTab.Jump => "Jump to",
        PlaytestTab.Story => "Story flags",
        PlaytestTab.Stats => "Day and stats",
        PlaytestTab.Cozy => "School life",
        PlaytestTab.Music => "Music",
        PlaytestTab.Romance => "Romance",
        PlaytestTab.Assists => "Assists",
        _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
    };

    private void BuildJump(PageBuilder page, GameState? state)
    {
        BuildChapters(page, "chapter", Act1Sequences.Chapters, Chapter, chapter => Chapter = chapter);
        var here = state == null ? null : Act1Sequences.Current(state);
        var y = Content.Y;
        foreach (var sequence in Act1Sequences.All.Where(s => s.Chapter == Chapter))
        {
            var card = Content with { Y = y, H = 116 };
            page.Card(card);
            page.Text(card.X + 18, card.Y + 16, $"{sequence.Code}  {sequence.Title}", MenuTextTone.Heading);
            if (sequence == here) page.Text(card.Right - 18 - 12 * BodyChar, card.Y + 20, "You are here", MenuTextTone.Good);
            for (var i = 0; i < sequence.Stops.Length; i++)
            {
                var stop = sequence.Stops[i];
                var code = sequence.CodeOf(stop);
                page.Control($"jump:{code}", new(card.X + 16 + i * 247, card.Y + 56, 239, 42), $"{code}  {stop.Name}", false, () => _jump(sequence, stop), suggested: stop == sequence.Main);
            }
            y += card.H + 10;
        }

        y = Content.Y + 4 * 126 + 14;
        page.Card(Content with { Y = y, H = 170 });
        page.Text(Content.X + 18, y + 16, "On the way there", MenuTextTone.Heading);
        page.Text(Content.X + 18, y + 60, "Every question gets its", MenuTextTone.Body);
        for (var i = 0; i < Answers.Length; i++)
        {
            var answer = i;
            page.Control($"answer:{i + 1}", new(Content.X + 230 + i * 158, y + 50, 150, 34), $"{Answers[i]} answer", Choices.Answer == i, () => Choices = Choices with { Answer = answer });
        }
        page.Text(Content.X + 18, y + 102, "Skips training with", MenuTextTone.Body);
        for (var i = 0; i < StoryPlan.Training.Count; i++)
        {
            var friend = StoryPlan.Training[i].Friend;
            page.Control($"leave-out:{friend}", new(Content.X + 230 + i * 158, y + 92, 150, 34), StateDials.Name(friend), Choices.LeftOut == friend, () => Choices = Choices with { LeftOut = friend });
        }
        page.Text(Content.X + 18, y + 140, "A jump plays the story from Civic Day in an instant, so flags, friends and skills are what a player would really have.", MenuTextTone.Faint);
    }

    private void BuildStory(PageBuilder page, GameState? state)
    {
        BuildChapters(page, "flags", [.. Act1Sequences.Chapters, (StoryFlags.WorldChapter, "")], StoryChapter, chapter => StoryChapter = chapter);
        page.Text(Content.X, Content.Y, "What the story remembers. Click to change it, and click again to forget it.", MenuTextTone.Faint);
        var groups = StoryFlags.For(StoryChapter).ToArray();
        if (groups.Length == 0) page.Text(Content.X, Content.Y + 40, "This chapter has no questions yet.", MenuTextTone.Body);
        var y = Content.Y + 28;
        foreach (var group in groups)
        {
            page.Text(Content.X, y, group.Title, MenuTextTone.Body);
            for (var i = 0; i < group.Flags.Length; i++)
            {
                var flag = group.Flags[i];
                page.Control($"flag:{flag.Flag}", new(Content.X + i % FlagsInARow * 422, y + 21 + i / FlagsInARow * 40, 414, 34), flag.Label, state?.WorldFlags.Contains(flag.Flag) == true, state == null ? null : () => group.Toggle(state, flag));
            }
            y += 68 + (group.Flags.Length - 1) / FlagsInARow * 40;
        }
    }

    private static void BuildStats(PageBuilder page, GameState? state)
    {
        const int width = 480;
        BuildDials(page, state, StateDials.Groups);
        var row = Body.Y + 540;
        page.Card(new(Body.X, row, width * 2 + 16, 66));
        page.Text(Body.X + 16, row + 26, "Set the time", MenuTextTone.Body);
        for (var i = 0; i < Times.Length; i++)
        {
            var (label, minute) = Times[i];
            page.Control($"time:{minute / 60:00}", new(Body.X + 170 + i * 160, row + 15, 152, 36), label, false, state == null ? null : () => StateDials.SetTime(state, minute));
        }
    }

    private void BuildCozy(PageBuilder page, GameState? state)
    {
        BuildDials(page, state, StateDials.CozyGroups);
        var card = Body with { Y = Body.Y + 540, H = 104 };
        page.Card(card);
        page.Text(card.X + 16, card.Y + 14, "Go straight to", MenuTextTone.Heading);
        var canRead = state != null && AcademicRecordSystem.CanPreview(state, state.LocalPlayerId);
        page.Control("grades:preview", new(card.X + 742, card.Y + 5, 353, 34), "Read the report card so far", false, !canRead ? null : () =>
        {
            AcademicRecordSystem.Apply(state!, state!.LocalPlayerId, new GradesRequest { Open = true });
            Open = false;
        });
        page.Control("grades:stamp", new(card.X + 1105, card.Y + 5, 353, 34), "End the term: stamp and pay", false, !canRead ? null : () =>
        {
            AcademicRecordSystem.IssueReportCard(state!);
            Open = false;
        });
        for (var i = 0; i < CampusPlaces.Zones.Count; i++)
        {
            var zone = CampusPlaces.Zones[i];
            page.Control($"go:{zone}", new(card.X + 16 + i * 242, card.Y + 48, 232, 42), WillowCreekWorld.GetZone(zone).DisplayName, state?.LocalPlayer.Zone == zone, state == null || !CampusPlaces.CanGo(state) ? null : () =>
            {
                CampusPlaces.Go(state, zone);
                Open = false;
            });
        }

        card = card with { Y = card.Bottom + 12 };
        page.Card(card);
        page.Text(card.X + 16, card.Y + 14, "Set up the garden", MenuTextTone.Heading);
        for (var i = 0; i < GardenPresets.All.Count; i++)
        {
            var preset = GardenPresets.All[i];
            page.Control($"garden:{preset.Id}", new(card.X + 16 + i * 242, card.Y + 48, 232, 42), preset.Label, false, state == null || !CampusPlaces.CanGo(state) ? null : () =>
            {
                preset.Apply(state);
                if (state.LocalPlayer.Zone != ZoneId.SchoolGarden) CampusPlaces.Go(state, ZoneId.SchoolGarden);
                Open = false;
            });
        }
    }

    private void BuildMusic(PageBuilder page, GameState? state)
    {
        BuildDials(page, state, StateDials.MusicGroups);
        Card(0, "Play a song", [.. MusicSystem.Songs.Select(song => ($"song:{song.Id}", song.Title, (Action<GameState>)(s => MusicPlaytest.Practise(s, song.Id))))]);
        Card(1, "Hold a recital, or see the room",
        [
            ("recital:song", "Recital of one song", s => MusicPlaytest.Perform(s, medley: false)),
            ("recital:medley", "Medley recital", s => MusicPlaytest.Perform(s, medley: true)),
            .. Enumerable.Range(1, CampusUpgrades.TopTier(CampusUpgradeKind.MusicRoom)).Select(tier => ($"room:{tier}", $"Music Room at tier {tier}", (Action<GameState>)(s => MusicPlaytest.Visit(s, tier))))
        ]);

        void Card(int column, string title, (string Name, string Label, Action<GameState> Go)[] buttons)
        {
            var card = new UiRect(Body.X + (column + 1) * 496, Body.Y, 480, 48 + buttons.Length * 52 + 14);
            page.Card(card);
            page.Text(card.X + 16, card.Y + 16, title, MenuTextTone.Heading);
            for (var i = 0; i < buttons.Length; i++)
            {
                var go = buttons[i].Go;
                page.Control(buttons[i].Name, new(card.X + 16, card.Y + 52 + i * 52, card.W - 32, 42), buttons[i].Label, false, state == null || !CampusPlaces.CanGo(state) ? null : () =>
                {
                    go(state);
                    Open = false;
                });
            }
        }
    }

    private void BuildRomance(PageBuilder page, GameState? state)
    {
        BuildDials(page, state, StateDials.RomanceGroups);
        var presets = new UiRect(Body.X + 2 * 496, Body.Y, 480, 48 + RomancePresets.All.Count * 52 + 14);
        page.Card(presets);
        page.Text(presets.X + 16, presets.Y + 16, "Set the scene", MenuTextTone.Heading);
        for (var i = 0; i < RomancePresets.All.Count; i++)
        {
            var (name, label, run) = RomancePresets.All[i];
            page.Control($"romance:{name}", new(presets.X + 16, presets.Y + 52 + i * 52, presets.W - 32, 42), label, false, state == null ? null : () => run(state));
        }

        var visits = Body with { Y = Body.Y + 440, H = 160 };
        page.Card(visits);
        page.Text(visits.X + 16, visits.Y + 16, "Go and see, or play a heart event", MenuTextTone.Heading);
        for (var i = 0; i < RomanceSystem.Candidates.Count; i++)
        {
            var id = RomanceSystem.Candidates[i];
            page.Control($"visit:{id}", new(visits.X + 16 + i * 242, visits.Y + 54, 232, 42), StateDials.Name(id), false, state == null || !RomancePresets.CanVisit(state, id) ? null : () =>
            {
                RomancePresets.Visit(state, id);
                Open = false;
            });
            for (var step = 0; step < RomanceEvents.Hearts.Count; step++)
            {
                var heart = RomanceEvents.For(id, RomanceEvents.Hearts[step]);
                page.Control($"event:{id}:{heart.Hearts}", new(visits.X + 16 + i * 242 + step * 59, visits.Y + 102, 55, 42), $"{heart.Hearts}H", false, state == null || !CampusPlaces.CanGo(state) ? null : () =>
                {
                    RomancePresets.PlayEvent(state, heart);
                    Open = false;
                });
            }
        }
        var outings = visits with { Y = visits.Bottom + 14, H = 112 };
        page.Card(outings);
        page.Text(outings.X + 16, outings.Y + 16, "Dates and what partners do", MenuTextTone.Heading);
        var shortcuts = RomancePresets.Outings(state);
        for (var i = 0; i < shortcuts.Count; i++)
        {
            var (name, label, run) = shortcuts[i];
            page.Control($"outing:{name}", new(outings.X + 16 + i * 181, outings.Y + 54, 173, 42), label, false, run == null ? null : () =>
            {
                run();
                Open = false;
            });
        }
        page.Text(Body.X, outings.Bottom + 14, "Hearts past 5 show the badge, and hearts past 8 make a partner, so a setup is always one that play could reach.", MenuTextTone.Faint);
    }

    private static void BuildDials(PageBuilder page, GameState? state, IReadOnlyList<(string Title, IReadOnlyList<StateDial> Dials)> groups)
    {
        const int width = 480;
        const int step = width + 16;
        for (var column = 0; column < groups.Count; column++)
        {
            var (title, dials) = groups[column];
            var x = Body.X + column * step;
            page.Card(new(x, Body.Y, width, 48 + dials.Count * 46 + 10));
            page.Text(x + 16, Body.Y + 16, title, MenuTextTone.Heading);
            for (var i = 0; i < dials.Count; i++)
            {
                var dial = dials[i];
                var y = Body.Y + 52 + i * 46;
                page.Text(x + 16, y + 11, dial.Label, MenuTextTone.Body);
                page.Text(x + 184, y + 11, state == null ? "-" : dial.Value(state), MenuTextTone.Good);
                page.Control($"less:{dial.Label}", new(x + width - 104, y, 42, 38), "-", false, state == null ? null : () => dial.Turn(state, -1));
                page.Control($"more:{dial.Label}", new(x + width - 56, y, 42, 38), "+", false, state == null ? null : () => dial.Turn(state, 1));
            }
        }
    }

    private void BuildAssists(PageBuilder page, GameState? state)
    {
        const int width = 728;
        for (var i = 0; i < PlaytestTools.All.Count; i++)
        {
            var tool = PlaytestTools.All[i];
            var card = new UiRect(Body.X + i % 2 * (width + 16), Body.Y + i / 2 * 104, width, 94);
            page.Card(card);
            var status = _status(tool.Command);
            var needsGame = tool.Command is PlaytestCommand.Heal or PlaytestCommand.SkipBeat or PlaytestCommand.Save;
            var label = tool.Key == null ? tool.Label : $"{tool.Label}  [{tool.Key}]";
            page.Control($"tool:{tool.Command}", new(card.X + 16, card.Y + 26, 220, 42), label, status != null, needsGame && state == null ? null : () => _run(tool.Command));
            page.Text(card.X + 254, card.Y + 14, status ?? "", MenuTextTone.Good);
            page.Wrapped(card.X + 254, card.Y + 34, tool.About, (card.W - 270) / BodyChar, MenuTextTone.Body);
        }
        page.Text(Body.X, Body.Y + 6 * 104 + 14, "Every key is also here as a button. The ` key opens this menu too, for keyboards whose function keys are taken, as on a Mac.", MenuTextTone.Faint);
    }

    private static void BuildChapters(PageBuilder page, string prefix, IReadOnlyList<(string Chapter, string Title)> chapters, string current, Action<string> pick)
    {
        for (var i = 0; i < chapters.Count; i++)
        {
            var (chapter, title) = chapters[i];
            page.Control($"{prefix}:{chapter}", new(Body.X, Body.Y + i * 50, 194, 42), $"{chapter} {title}".TrimEnd(), chapter == current, () => pick(chapter));
        }
    }

    private sealed class PageBuilder
    {
        private readonly List<UiRect> _cards = [];
        private readonly List<MenuText> _texts = [];
        private readonly List<MenuControl> _controls = [];

        public void Card(UiRect area) => _cards.Add(area);

        public void Text(int x, int y, string text, MenuTextTone tone) => _texts.Add(new(x, y, text, tone));

        public void Control(string name, UiRect area, string label, bool on, Action? click, bool suggested = false) => _controls.Add(new(name, area, label, on, click) { Suggested = suggested });

        public void Wrapped(int x, int y, string text, int chars, MenuTextTone tone)
        {
            while (text.Length > 0)
            {
                var end = text.Length <= chars ? text.Length : text.LastIndexOf(' ', chars);
                Text(x, y, text[..end], tone);
                (text, y) = (text[end..].TrimStart(), y + LineHeight);
            }
        }

        public MenuPage Done() => new(_cards, _texts, _controls);
    }
}
