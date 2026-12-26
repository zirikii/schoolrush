namespace SchoolRush.Core;

/// <summary>The garden, the band and the notebook.</summary>
public static partial class PlannerPages
{
    private static readonly string[] BedNames = ["West bed", "East bed", "North bed"];

    private static void Beds(GameState state, PageWriter page)
    {
        const int gap = 10, bedW = (580 - gap) / 2, bedH = 300;
        var (growing, ripe, thirsty) = StudentPlanner.Beds(state);
        var y = page.Title(MenuIcon.Garden, "Garden", growing + ripe == 0 ? "Nothing planted" : $"{ripe} ripe, {thirsty} thirsty, {growing} growing");
        for (var bed = 0; bed < SchoolGarden.Beds.Count; bed++)
        {
            var area = new UiRect(page.Inside.X + bed % 2 * (bedW + gap), y + bed / 2 * (bedH + gap), bedW, bedH);
            page.Panel(area);
            var first = bed * GardenSystem.PlotsPerBed;
            if (GardenSystem.IsOpen(state, first)) Bed(state, page, area, bed);
            else BedToCome(state, page, area);
        }

        var can = new UiRect(page.Inside.X + bedW + gap, y + bedH + gap, bedW, bedH);
        page.Panel(can);
        page.Text("Watering can", can.X + 12, can.Y + 10, PlannerType.Head);
        page.Add(new ToolMark(new(can.X + 14, can.Y + 40, 64, 72), GardenTool.WateringCan));
        page.Text($"{state.Garden.WateringCan} of {GardenSystem.FullCan}", can.X + 92, can.Y + 52, PlannerType.Head);
        page.Add(new BarMark(new(can.X + 92, can.Y + 82, can.W - 108, 14), (float)state.Garden.WateringCan / GardenSystem.FullCan, PlannerInk.Good));
        var next = CampusUpgrades.Next(state, CampusUpgradeKind.GardenBeds);
        page.Text(next == null ? "All built" : "Next for the beds", can.X + 12, can.Y + 134, PlannerType.Head);
        page.Wrapped(next == null ? "The hoses come on at dawn, and the greenhouse saves a day. You could almost sleep in."
                : $"{next.Label}, ${next.Cost}, from the garden crate. {(next.Tier >= GardenSystem.DripTier ? "It waters every bed by itself." : "Six more plots, and a pump.")}",
            can.X + 12, can.Y + 162, can.W - 24, PlannerType.Note, PlannerInk.Soft);
    }

    private static void Bed(GameState state, PageWriter page, UiRect area, int bed)
    {
        const int gap = 5, squareW = 84, squareH = 98, captions = 28;
        var first = bed * GardenSystem.PlotsPerBed;
        page.Text(GardenSystem.IsUnderGlass(state, first) ? "Greenhouse" : BedNames[bed], area.X + 12, area.Y + 10, PlannerType.Head);
        for (var i = 0; i < GardenSystem.PlotsPerBed; i++)
        {
            var plot = state.Garden.Plots[first + i];
            var square = new UiRect(area.X + 12 + i % GardenSystem.BedWidth * (squareW + gap), area.Y + 36 + i / GardenSystem.BedWidth * (squareH + captions + 4), squareW, squareH);
            if (plot.Crop == null)
            {
                page.Add(new PlotMark(square, null, CropStage.Seed, plot.Watered));
                page.TextCentered("Bare", square.CenterX, square.Bottom + 6, PlannerType.Small, PlannerInk.Soft);
                continue;
            }
            var isReady = GardenSystem.StageOf(state, first + i) == CropStage.Ready;
            var days = GardenSystem.DaysLeft(state, first + i);
            page.Add(new PlotMark(square, plot.Crop, GardenSystem.StageOf(state, first + i), plot.Watered));
            page.TextCentered(isReady ? "Ready!" : !plot.Watered ? $"Dry, {days}d" : days == 1 ? "1 day" : $"{days} days", square.CenterX, square.Bottom + 6, PlannerType.Small,
                isReady ? PlannerInk.Gold : plot.Watered ? PlannerInk.Good : PlannerInk.Bad);
        }
    }

    private static void BedToCome(GameState state, PageWriter page, UiRect area)
    {
        page.Text("A third bed", area.X + 12, area.Y + 10, PlannerType.Head);
        page.Icon(MenuIcon.Upgrades, area.CenterX - 32, area.Y + 60, 64, faded: true);
        page.Wrapped("Weeds, a wheelbarrow, and room for six more plots.", area.X + 12, area.Y + 150, area.W - 24, PlannerType.Note, PlannerInk.Soft);
        if (CampusUpgrades.Next(state, CampusUpgradeKind.GardenBeds) is { Cost: { } cost })
            page.Text($"${cost} at the crate", area.X + 12, area.Y + 226, PlannerType.Note, state.Money >= cost ? PlannerInk.Good : PlannerInk.Waiting);
    }

    private static void PenAndAlmanac(GameState state, PageWriter page)
    {
        var left = page.Inside.X;
        var residents = AnimalSystem.Residents(state).ToList();
        var y = page.Heading(MenuIcon.Animals, "Hens and bunnies", page.Inside.Y, state.Animals.TroughFilled ? "Trough full" : "Trough empty");
        const int across = 3, gap = 8, cardW = (580 - 2 * gap) / across, cardH = 100;
        for (var i = 0; i < AnimalSystem.Roster.Count; i++)
        {
            var card = new UiRect(left + i % across * (cardW + gap), y + i / across * (cardH + gap), cardW, cardH);
            page.Panel(card);
            if (residents.FirstOrDefault(a => a.Id == AnimalSystem.Roster[i].Id) is not { } animal)
            {
                page.Icon(MenuIcon.Upgrades, card.X + 14, card.Y + 14, 32, faded: true);
                page.Text("Room for", card.X + 60, card.Y + 16, PlannerType.Note, PlannerInk.Soft);
                page.Text("one more", card.X + 60, card.Y + 38, PlannerType.Note, PlannerInk.Soft);
                page.Text("Needs a barn coop", card.X + 14, card.Y + 74, PlannerType.Small, PlannerInk.Soft);
                continue;
            }
            const int x = 78;
            page.Add(new AnimalMark(new(card.X + 8, card.Y + 16, 64, 64), animal.Id));
            page.Text(AnimalSystem.Spec(animal.Id).Name, card.X + x, card.Y + 8, PlannerType.Note);
            page.Add(new HeartsMark(new(card.X + x, card.Y + 32, 5 * HeartsMark.Step, 12), AnimalSystem.Hearts(animal), 5));
            page.Tick(card.X + x, card.Y + 52, animal.AteToday || state.Animals.TroughFilled);
            page.Text("Fed", card.X + x + 22, card.Y + 53, PlannerType.Small, PlannerInk.Soft);
            page.Tick(card.X + x, card.Y + 74, animal.PettedToday);
            page.Text("Petted", card.X + x + 22, card.Y + 75, PlannerType.Small, PlannerInk.Soft);
        }
        y += 2 * (cardH + gap) + 2;

        page.Add(new ToolMark(new(left, y, 32, 36), GardenTool.Hay));
        page.Text($"{state.Animals.HayBales} hay", left + 40, y + 12);
        page.Add(new GoodMark(new(left + 180, y, 32, 36), GardenShop.EggId));
        page.Text($"{state.Animals.EggsWaiting} to collect", left + 220, y + 12);
        page.Add(new GoodMark(new(left + 386, y, 32, 36), GardenShop.CloverId));
        page.Text($"{state.Animals.CloverWaiting} to collect", left + 426, y + 12);
        y += 50;

        y = page.Heading(MenuIcon.Journal, "Almanac", y, $"{state.Garden.Harvested.Values.Sum()} picked in all");
        const int entryW = (580 - gap) / 2, entryH = 82;
        for (var i = 0; i < GardenSystem.Crops.Count; i++)
        {
            var crop = GardenSystem.Crops[i];
            var picked = state.Garden.Harvested.GetValueOrDefault(crop.Kind);
            var card = new UiRect(left + i % 2 * (entryW + gap), y + i / 2 * (entryH + gap), entryW, entryH);
            page.Panel(card);
            page.Add(new PacketMark(new(card.X + 10, card.Y + 5, 64, 72), crop.Kind, Faded: picked == 0));
            page.Text(crop.Label, card.X + 84, card.Y + 9, PlannerType.Note);
            page.Text(crop.RegrowDays is { } again ? $"{crop.Days} days, then every {again}" : $"{crop.Days} days", card.X + 84, card.Y + 34, PlannerType.Small, PlannerInk.Soft);
            page.Text($"Sells ${GardenShop.Good(crop.ItemId)!.Price}. {(picked == 0 ? "Not grown yet" : $"Picked {picked}")}", card.X + 84, card.Y + 55, PlannerType.Small, picked == 0 ? PlannerInk.Soft : PlannerInk.Good);
        }
        y += 3 * (entryH + gap) + 4;

        var pen = CampusUpgrades.Next(state, CampusUpgradeKind.AnimalPen);
        page.Icon(MenuIcon.Upgrades, left, y, 24);
        page.Text(pen == null ? "The finest pen in the county. The hens agree." : $"Next: {pen.Label}, ${pen.Cost} at the crate", left + 32, y + 4, PlannerType.Note,
            pen is { Cost: { } price } && state.Money >= price ? PlannerInk.Good : PlannerInk.Soft);
    }

    private static void Songs(GameState state, PageWriter page)
    {
        var rank = MusicSystem.RankOf(state);
        var y = page.Title(MenuIcon.MusicRoom, "Music", $"Band rank {(int)rank + 1} of 4");
        page.Text(MusicSystem.Label(rank), page.Inside.X, y, PlannerType.Head);
        if (rank == MusicRank.WillowMaestro)
        {
            page.TextRight("The top of the school", page.Inside.Right, y + 2, PlannerType.Note, PlannerInk.Soft);
            page.Add(new BarMark(new(page.Inside.X, y + 30, page.Inside.W, 14), 1f, PlannerInk.Gold));
        }
        else
        {
            var (from, to) = (MusicSystem.PointsFor(rank), MusicSystem.PointsFor(rank + 1));
            page.TextRight($"{state.Music.RankPoints} of {to} to {MusicSystem.Label(rank + 1)}", page.Inside.Right, y + 2, PlannerType.Note, PlannerInk.Soft);
            page.Add(new BarMark(new(page.Inside.X, y + 30, page.Inside.W, 14), (float)(state.Music.RankPoints - from) / (to - from), PlannerInk.Gold));
        }
        y += 58;

        foreach (var song in MusicSystem.Songs)
        {
            var progress = MusicSystem.ProgressOf(state, song.Id);
            var locked = MusicSystem.WhyLocked(state, song.Id);
            var card = new UiRect(page.Inside.X, y, page.Inside.W, 130);
            page.Panel(card);
            page.Icon(MenuIcon.MusicRoom, card.X + 14, card.Y + 14, 32, faded: locked != null);
            page.Text(song.Title, card.X + 60, card.Y + 14, PlannerType.Head, locked == null ? PlannerInk.Ink : PlannerInk.Soft);
            page.Add(new StarsMark(new(card.X + 330, card.Y + 14, 3 * StarsMark.Step, 18), progress.Stars, 3));
            page.Add(new BarMark(new(card.X + 60, card.Y + 47, 336, 14), progress.Mastery / 100f, progress.Mastery >= 100f ? PlannerInk.Gold : PlannerInk.Good));
            page.Text($"{progress.Mastery:0}% known", card.X + 60, card.Y + 74);
            page.TextRight(progress.TimesPracticed == 1 ? "Played once" : $"Played {progress.TimesPracticed} times", card.X + 396, card.Y + 74, PlannerType.Note, PlannerInk.Soft);
            page.Text(locked ?? $"For {string.Join(" or ", song.Instruments.Select(i => i.ToString().ToLowerInvariant()))}", card.X + 60, card.Y + 100, PlannerType.Note, locked == null ? PlannerInk.Soft : PlannerInk.Waiting);
            if (progress.BestMedal == RecitalMedal.None) page.TextCentered("No ribbon", card.Right - 80, card.Y + 56, PlannerType.Note, PlannerInk.Soft);
            else
            {
                page.Add(Ribbon(card.Right - 80 - 16, card.Y + 14, progress.BestMedal, medley: false, scale: 3));
                page.TextCentered(progress.BestMedal == RecitalMedal.StandingOvation ? "Ovation" : Recitals.Label(progress.BestMedal), card.Right - 80, card.Y + 88, PlannerType.Note, PlannerInk.Gold);
            }
            y = card.Bottom + Tight;
        }
    }

    private static RibbonMark Ribbon(int x, int y, RecitalMedal medal, bool medley, int scale)
    {
        var cell = MusicArt.Cells[MusicArt.RibbonCell(medal, medley)];
        return new(new(x, y, cell.W * scale, cell.H * scale), medal, medley);
    }

    private static void Stage(GameState state, PageWriter page)
    {
        var left = page.Inside.X;
        var isReady = state.Music.Readiness >= MusicSystem.ReadyForRecital;
        var y = page.Heading(MenuIcon.Milestones, "How ready the band is", page.Inside.Y, StudentPlanner.HasPlayedToday(state) ? "Played today" : "Not played today");
        var card = new UiRect(left, y, page.Inside.W, 132);
        page.Panel(card);
        page.Add(new BarMark(new(card.X + 14, card.Y + 17, card.W - 100, 18), state.Music.Readiness / 100f, isReady ? PlannerInk.Good : PlannerInk.Waiting, MusicSystem.ReadyForRecital / 100f));
        page.TextRight($"{state.Music.Readiness:0}%", card.Right - 14, card.Y + 15, PlannerType.Head, isReady ? PlannerInk.Good : PlannerInk.Waiting);
        page.Text(Recitals.IsCalling(state) ? "Tonight! Take the microphone in the Music Room."
                : isReady ? state.Clock.DayOfWeek is DayOfWeekId.Fri or DayOfWeekId.Sat ? $"It's recital night, from {Recitals.EveningHour}:00." : "Ready. Friday and Saturday evenings are best."
                : $"A recital takes {MusicSystem.ReadyForRecital:0}%. A good song adds up to 30%.",
            card.X + 14, card.Y + 48);
        page.Wrapped(Recitals.WhyNot(state) ?? "The stage is yours. Nadia has put chairs out, in rows, with a ruler.", card.X + 14, card.Y + 74, card.W - 28, PlannerType.Note, PlannerInk.Soft);
        y = card.Bottom + 16;

        const int across = 12, shelves = 2, ribbonStep = 47, shelfH = 74;
        var ribbons = state.Music.Ribbons.Where(r => r.Medal != RecitalMedal.None).ToList();
        y = page.Heading(MenuIcon.Skills, "Ribbon shelf", y, ribbons.Count == 0 ? "" : $"{ribbons.Count} won");
        card = new UiRect(left, y, page.Inside.W, shelves * shelfH + 12);
        page.Panel(card);
        if (ribbons.Count == 0) page.Wrapped("Empty hooks. One recital fills the first one, and bronze looks very smart from a distance.", card.X + 14, card.Y + 14, card.W - 28, PlannerType.Note, PlannerInk.Soft);
        var newest = ribbons.TakeLast(across * shelves).ToList();
        for (var i = 0; i < newest.Count; i++)
        {
            var (x, top) = (card.X + 14 + i % across * ribbonStep, card.Y + 10 + i / across * shelfH);
            page.Add(Ribbon(x, top, newest[i].Medal, newest[i].Medley, scale: 2));
            page.TextCentered($"D{newest[i].DayNumber}", x + 11, top + 42, PlannerType.Small, PlannerInk.Soft);
        }
        y = card.Bottom + 16;

        var (tier, most) = (CampusUpgrades.TierOf(state, CampusUpgradeKind.MusicRoom), CampusUpgrades.TopTier(CampusUpgradeKind.MusicRoom));
        y = page.Heading(MenuIcon.Upgrades, "The Music Room", y);
        page.Add(new PipsMark(new(page.Inside.Right - most * PipsMark.Step, y - 24, most * PipsMark.Step, 14), tier, most));
        card = new UiRect(left, y, page.Inside.W, page.Inside.Bottom - y);
        page.Panel(card);
        (InstrumentKind Instrument, string Label)[] band = [(InstrumentKind.Guitar, "Guitar"), (InstrumentKind.Piano, "Piano"), (InstrumentKind.Glockenspiel, "Glockenspiel"), (InstrumentKind.Ensemble, "Full band")];
        for (var i = 0; i < band.Length; i++)
        {
            var (x, top) = (card.X + 14 + i % 2 * 270, card.Y + 12 + i / 2 * 26);
            page.Tick(x, top + 1, MusicSystem.HasInstrument(state, band[i].Instrument));
            page.Text(band[i].Label, x + 26, top);
        }
        var next = CampusUpgrades.Next(state, CampusUpgradeKind.MusicRoom);
        page.Wrapped(next == null ? "Velvet, a real spotlight, and a piano that has been tuned this century."
                : CampusUpgrades.PriceOf(state, next) == 0 ? $"{next.Label}: yours for the asking, in the song book."
                : $"Next: {next.Label}, ${next.Cost}, or free with a {(next.Tier == 2 ? "silver" : "gold")} ribbon.",
            card.X + 14, card.Y + 72, card.W - 28, PlannerType.Note, PlannerInk.Soft);
    }

    private static void Case(GameState state, PageWriter page)
    {
        var (left, right) = (page.Inside.X, page.Inside.Right);
        var goal = StoryPlan.Next(state);
        var y = page.Title(MenuIcon.Notebook, "Notebook", "If found: this is a diary");
        var card = new UiRect(left, y, page.Inside.W, 134);
        page.Panel(card, lit: true);
        page.Text(goal.Title, card.X + 14, card.Y + 12, PlannerType.Head);
        page.TextRight(WillowCreekWorld.GetZone(goal.Zone).DisplayName, card.Right - 14, card.Y + 14, PlannerType.Note, PlannerInk.Waiting);
        page.Wrapped(goal.Text, card.X + 14, card.Y + 42, card.W - 28, PlannerType.Note, PlannerInk.Soft);
        y = card.Bottom + 14;

        var milestones = state.CaseBoard.Milestones.OrderBy(m => m.Order).ToList();
        var active = CaseBoard.ActiveMilestone(state.CaseBoard);
        y = page.Heading(MenuIcon.CaseBoard, "The case so far", y, $"{CaseBoard.CompletedCount(state.CaseBoard)} of {milestones.Count}");
        foreach (var step in milestones)
        {
            var isKnown = step.Completed || step.Id == active.Id;
            page.Tick(left + 4, y + 1, step.Completed);
            page.Text(isKnown ? step.Title : "...", left + 32, y, PlannerType.Note, step.Completed ? PlannerInk.Soft : PlannerInk.Ink);
            if (step.CompletedDay is { } day) page.TextRight($"Day {day}", right, y, PlannerType.Note, PlannerInk.Soft);
            y += 23;
        }
        y += 12;

        y = page.Heading(MenuIcon.Clues, "Latest clues", y, state.CaseBoard.Clues.Count == 0 ? "" : $"{state.CaseBoard.Clues.Count} found");
        if (state.CaseBoard.Clues.Count == 0) page.Text("None yet. Keep your eyes open and your homework done.", left, y, PlannerType.Note, PlannerInk.Soft);
        const int clueH = 26;
        foreach (var clue in state.CaseBoard.Clues.AsEnumerable().Reverse().Take((page.Inside.Bottom - y) / clueH))
        {
            var where = WillowCreekWorld.GetZone(clue.FoundZone).DisplayName;
            page.Text(clue.Title, left, y);
            page.TextRight(where, right, y + 2, PlannerType.Small, PlannerInk.Soft);
            y += clueH;
        }
    }

    private static void Projects(GameState state, PageWriter page)
    {
        var (left, right) = (page.Inside.X, page.Inside.Right);
        var y = page.Heading(MenuIcon.Upgrades, "Around campus", page.Inside.Y);
        foreach (var kind in Enum.GetValues<CampusUpgradeKind>())
        {
            var next = CampusUpgrades.Next(state, kind);
            var price = next == null ? null : CampusUpgrades.PriceOf(state, next);
            Project(IconOf(kind), NameOf(kind), CampusUpgrades.TierOf(state, kind), CampusUpgrades.TopTier(kind),
                next == null ? "Finished. It looks better than the brochure."
                : price == 0 ? $"{next.Label}: earned, and ready"
                : kind == CampusUpgradeKind.HallwayPlanters ? $"{next.Label}: {state.Campus.HarvestsDonated} of {CampusUpgrades.HarvestsForPlanters} harvests"
                : $"{next.Label}, ${price}",
                next == null ? PlannerInk.Good : price == 0 || price <= state.Money ? PlannerInk.Good : PlannerInk.Soft);
        }

        y += 6;
        y = page.Heading(MenuIcon.Dorm, "Dorm 204", y, $"Cozy {DormCustomization.ComputeCozyRating(state)}");
        Project(MenuIcon.Classrooms, DormCustomization.DeskName(state.Dorm.StudyDeskTier), state.Dorm.StudyDeskTier, DormCustomization.TopTier,
            state.Dorm.StudyDeskTier >= DormCustomization.TopTier ? "The best desk in the building." : $"Tessa can get you: {DormCustomization.DeskName(state.Dorm.StudyDeskTier + 1)}",
            state.Dorm.StudyDeskTier >= DormCustomization.TopTier ? PlannerInk.Good : PlannerInk.Soft);
        Project(MenuIcon.Skills, DormCustomization.BagName(state.Dorm.PunchingBagTier), state.Dorm.PunchingBagTier, DormCustomization.TopTier,
            state.Dorm.PunchingBagTier >= DormCustomization.TopTier ? "It hits back. Politely." : $"Tessa can get you: {DormCustomization.BagName(state.Dorm.PunchingBagTier + 1)}",
            state.Dorm.PunchingBagTier >= DormCustomization.TopTier ? PlannerInk.Good : PlannerInk.Soft);

        var keepsakes = DormCustomization.PlaceableSpecs.Where(s => s.Earned != null).ToList();
        y += 4;
        foreach (var item in keepsakes)
        {
            var isMine = DormCustomization.IsUnlocked(state, item);
            page.Tick(left + 4, y, isMine);
            page.Text(item.Label, left + 32, y + 1, PlannerType.Small, isMine ? PlannerInk.Good : PlannerInk.Ink);
            page.TextRight(isMine ? "Yours" : Shortly(item.HowToEarn), right, y + 1, PlannerType.Small, PlannerInk.Soft);
            y += 20;
        }

        y = page.Inside.Bottom - 48;
        page.Icon(MenuIcon.Customize, left, y + 4, 32);
        page.Text("Suspicion", left + 42, y, PlannerType.Note);
        page.Add(new BarMark(new(left + 134, y + 3, page.Inside.W - 134, 14), state.Suspicion / Constants.MaxSuspicion, state.Suspicion >= 60f ? PlannerInk.Bad : state.Suspicion >= 30f ? PlannerInk.Waiting : PlannerInk.Good));
        page.Text(state.Suspicion switch
        {
            >= 60f => "People are staring. Do something very normal, soon.",
            >= 30f => "A few raised eyebrows. Water something.",
            _ => "Just another student, with very good posture."
        }, left + 42, y + 26, PlannerType.Note, PlannerInk.Soft);

        void Project(MenuIcon icon, string name, int tier, int most, string about, PlannerInk ink)
        {
            page.Icon(icon, left, y + 4, 32);
            page.Text(name, left + 42, y + 2);
            page.Add(new PipsMark(new(right - most * PipsMark.Step, y + 4, most * PipsMark.Step, 14), tier, most));
            page.Text(about, left + 42, y + 24, PlannerType.Small, ink);
            y += 48;
        }
    }

    private static string NameOf(CampusUpgradeKind kind) => kind switch
    {
        CampusUpgradeKind.GardenBeds => "Garden beds",
        CampusUpgradeKind.AnimalPen => "Animal pen",
        CampusUpgradeKind.MusicRoom => "Music Room",
        CampusUpgradeKind.HallwayPlanters => "Hallway planters",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    private static MenuIcon IconOf(CampusUpgradeKind kind) => kind switch
    {
        CampusUpgradeKind.GardenBeds => MenuIcon.Garden,
        CampusUpgradeKind.AnimalPen => MenuIcon.Animals,
        CampusUpgradeKind.MusicRoom => MenuIcon.MusicRoom,
        CampusUpgradeKind.HallwayPlanters => MenuIcon.Classrooms,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    /// <summary>Only the easier of two ways, when there are two.</summary>
    private static string Shortly(string howTo) => howTo[(howTo.LastIndexOf(", or ", StringComparison.Ordinal) is >= 0 and var at ? at + 5 : 0)..];
}
