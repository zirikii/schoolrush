namespace SchoolRush.Core;

/// <summary>One number or fact about a campaign that a playtest can turn up and down.</summary>
public sealed record StateDial(string Label, Func<GameState, string> Value, Action<GameState, int> Turn);

/// <summary>The day, the player's stats, skills, friendships and training, each as something to turn up or down.</summary>
public static class StateDials
{
    private const int EarliestMinute = Constants.DayStartMinute;
    private const int LatestMinute = 23 * 60;

    private static readonly string[] EarnedDecor = [.. DormCustomization.PlaceableSpecs.Where(s => s.Earned != null).Select(s => s.ItemId)];

    public static readonly IReadOnlyList<(string Title, IReadOnlyList<StateDial> Dials)> Groups =
    [
        ("Day and stats",
        [
            new("Day", s => $"Day {s.Clock.DayNumber}, {s.Clock.FormatDayStamp()}", TurnDay),
            new("Time", s => $"{s.Clock.FormatTime()} {s.Clock.TimePhase()}", (s, by) => SetTime(s, s.Clock.MinuteOfDay + by * 60f)),
            new("Health", s => $"{s.LocalPlayer.Hp:0} / {s.LocalPlayer.MaxHp:0}", (s, by) => s.LocalPlayer.Hp = Math.Clamp(s.LocalPlayer.Hp + by * s.LocalPlayer.MaxHp / 10f, 1f, s.LocalPlayer.MaxHp)),
            new("Stamina", s => $"{s.LocalPlayer.Stamina:0} / {s.LocalPlayer.MaxStamina:0}", (s, by) => s.LocalPlayer.Stamina = Math.Clamp(s.LocalPlayer.Stamina + by * s.LocalPlayer.MaxStamina / 10f, 0f, s.LocalPlayer.MaxStamina)),
            new("Suspicion", s => $"{s.Suspicion:0} / {Constants.MaxSuspicion:0}", (s, by) => s.Suspicion = Math.Clamp(s.Suspicion + by * 10f, 0f, Constants.MaxSuspicion - 1f)),
            new("Money", s => $"${s.Money}", (s, by) => s.Money = Math.Max(0, s.Money + by * 25))
        ]),
        ("Skills and training",
        [
            .. SkillSystem.AllSkills.Select(skill => new StateDial(SkillSystem.Label(skill), s => $"Level {SkillSystem.GetLevel(s, skill)}", (s, by) => TurnSkill(s, skill, by))),
            .. StoryPlan.Training.Select(t => new StateDial($"Training: {Name(t.Friend)}", s => StoryPlan.Played(s, t.Scene) ? "Done" : "Not yet", (s, by) => TurnTraining(s, t.Scene, by)))
        ]),
        ("Friends (a perk at 2 hearts)",
        [
            .. Enum.GetValues<NpcId>().Where(id => !RomanceSystem.IsCandidate(id)).Select(id => new StateDial(Name(id), s => $"{Hearts(s, id)} hearts{(SchoolLifeSystems.HasFriendshipPerk(s, id) ? " + perk" : "")}", (s, by) => TurnFriendship(s, id, by)))
        ])
    ];

    /// <summary>The garden, the pen, the band, the grades and the campus.</summary>
    public static readonly IReadOnlyList<(string Title, IReadOnlyList<StateDial> Dials)> CozyGroups =
    [
        ("Garden and animals",
        [
            new("Planted squares", s => $"{s.Garden.Plots.Count(p => p.Crop != null)} of {OpenPlots(s).Count()}", TurnPlanted),
            new("Days grown", s => s.Garden.Plots.Where(p => p.Crop != null).Select(p => p.DaysGrown).DefaultIfEmpty().ToList() is var days && days.Min() == days.Max() ? $"{days.Min()}" : $"{days.Min()} to {days.Max()}", TurnGrowth),
            new("Watering can", s => $"{s.Garden.WateringCan} / {GardenSystem.FullCan}", (s, by) => s.Garden.WateringCan = Math.Clamp(s.Garden.WateringCan + by, 0, GardenSystem.FullCan)),
            new("Animal hearts", s => $"{AnimalSystem.Hearts(s.Animals.Animals[0])} each", TurnHearts),
            new("Hay bales", s => $"{s.Animals.HayBales} / {GardenShop.MostHay}", (s, by) => s.Animals.HayBales = Math.Clamp(s.Animals.HayBales + by, 0, GardenShop.MostHay)),
            new("Hay trough", s => s.Animals.TroughFilled ? "Full" : "Empty", (s, by) => s.Animals.TroughFilled = by > 0),
            new("Eggs waiting", s => $"{s.Animals.EggsWaiting}", (s, by) => s.Animals.EggsWaiting = Math.Max(0, s.Animals.EggsWaiting + by)),
            new("Clover waiting", s => $"{s.Animals.CloverWaiting}", (s, by) => s.Animals.CloverWaiting = Math.Max(0, s.Animals.CloverWaiting + by))
        ]),
        ("Music and grades",
        [
            new("Music rank", s => $"{MusicSystem.Label(MusicSystem.RankOf(s))}, {s.Music.RankPoints}", (s, by) => s.Music.RankPoints = Math.Max(0, s.Music.RankPoints + by * 20)),
            new("Recital readiness", s => $"{s.Music.Readiness:0} / 100", (s, by) => s.Music.Readiness = Math.Clamp(s.Music.Readiness + by * 10f, 0f, 100f)),
            new("Practiced today", s => s.Music.PracticedToday ? "Yes" : "No", (s, by) => s.Music.PracticedToday = by > 0),
            .. Enum.GetValues<SubjectId>().Select(subject => new StateDial(subject.ToString(),
                s => $"{AcademicRecordSystem.ScoreOf(s, subject):0} {AcademicRecordSystem.LetterFor(AcademicRecordSystem.ScoreOf(s, subject))}, GPA {AcademicRecordSystem.Gpa(s):0.0}",
                (s, by) => AcademicRecordSystem.AddCredit(s, subject, by * 5f))),
            new("Every subject", s => $"GPA {AcademicRecordSystem.Gpa(s):0.0}, {AcademicRecordSystem.Label(AcademicRecordSystem.HonorFor(AcademicRecordSystem.Gpa(s)))}", TurnEverySubject),
            new("Honors held", s => AcademicRecordSystem.Label(s.Grades.Honor), (s, by) => s.Grades.Honor = (HonorTier)Math.Clamp((int)s.Grades.Honor + by, 0, (int)HonorTier.DeansList))
        ]),
        ("Campus upgrades",
        [
            .. Enum.GetValues<CampusUpgradeKind>().Select(kind => new StateDial(Name(kind), s => $"Tier {CampusUpgrades.TierOf(s, kind)} of {CampusUpgrades.TopTier(kind)}", (s, by) => CampusUpgrades.SetTier(s, kind, CampusUpgrades.TierOf(s, kind) + by))),
            new("Harvests donated", s => $"{s.Campus.HarvestsDonated}", (s, by) => s.Campus.HarvestsDonated = Math.Max(0, s.Campus.HarvestsDonated + by)),
            new("Dorm desk", s => $"{s.Dorm.StudyDeskTier}: {DormCustomization.DeskName(s.Dorm.StudyDeskTier)}", (s, by) => s.Dorm.StudyDeskTier = Math.Clamp(s.Dorm.StudyDeskTier + by, 1, DormCustomization.TopTier)),
            new("Dorm bag", s => $"{s.Dorm.PunchingBagTier}: {DormCustomization.BagName(s.Dorm.PunchingBagTier)}", (s, by) => s.Dorm.PunchingBagTier = Math.Clamp(s.Dorm.PunchingBagTier + by, 1, DormCustomization.TopTier)),
            new("Earned dorm decor", s => $"{EarnedDecor.Count(id => s.Dorm.OwnedDecorIds.Contains(id))} of {EarnedDecor.Length}", TurnDecor)
        ])
    ];

    /// <summary>How well each song has gone.</summary>
    public static readonly IReadOnlyList<(string Title, IReadOnlyList<StateDial> Dials)> MusicGroups =
    [
        ("Songs", [.. MusicSystem.Songs.Select(song => new StateDial(song.Title, s => $"{MusicSystem.ProgressOf(s, song.Id).Stars} of 3 stars", (s, by) => MusicPlaytest.TurnStars(s, song.Id, by)))])
    ];

    /// <summary>The four who can be courted, as the player at this machine knows them.</summary>
    public static readonly IReadOnlyList<(string Title, IReadOnlyList<StateDial> Dials)> RomanceGroups =
    [
        ("Hearts and the badge",
        [
            .. RomanceSystem.Candidates.Select(id => new StateDial($"Hearts: {Name(id)}",
                s => $"{RomanceSystem.Hearts(s, s.LocalPlayerId, id)} of 10, {RomanceSystem.BondWith(s, s.LocalPlayerId, id)}",
                (s, by) => RomanceSystem.SetHearts(s, s.LocalPlayerId, id, RomanceSystem.Hearts(s, s.LocalPlayerId, id) + by))),
            .. RomanceSystem.Candidates.Select(id => new StateDial($"Badge: {Name(id)}", s => RomanceSystem.KnowsTheBadge(s, s.LocalPlayerId, id) ? "Has seen it" : "Not yet", (s, by) => TurnBadge(s, id, by)))
        ]),
        ("Partners and gifts",
        [
            .. RomanceSystem.Candidates.Select(id => new StateDial($"With: {Name(id)}", s => RomanceSystem.IsPartner(s, s.LocalPlayerId, id) ? "Together" : "No", (s, by) => RomanceSystem.SetPartner(s, s.LocalPlayerId, id, by > 0))),
            .. RomanceSystem.Candidates.Select(id => new StateDial($"Gifts: {Name(id)}", s => $"{RomanceSystem.GiftsThisWeek(s, s.LocalPlayerId, id)} of {RomanceSystem.GiftsPerWeek} this week", (s, by) => TurnGifts(s, id, by)))
        ])
    ];

    public static void SetTime(GameState state, float minute)
    {
        state.Clock.MinuteOfDay = Math.Clamp(minute, EarliestMinute, LatestMinute);
        RpgSimulation.RefreshNpcSchedules(state);
    }

    public static string Name(NpcId id) => id switch
    {
        NpcId.UncleLou => "Uncle Lou",
        NpcId.MsMercer => "Ms. Mercer",
        NpcId.Danny => "Danny",
        NpcId.Rocco => "Rocco",
        NpcId.MrPembrook => "Mr. Pembrook",
        NpcId.Tessa => "Tessa",
        NpcId.Nadia => "Nadia",
        NpcId.ViperCrane => "Victor",
        NpcId.Clara => "Clara",
        NpcId.Julian => "Julian",
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
    };

    private static string Name(CampusUpgradeKind kind) => kind switch
    {
        CampusUpgradeKind.GardenBeds => "Garden beds",
        CampusUpgradeKind.AnimalPen => "Animal pen",
        CampusUpgradeKind.MusicRoom => "Music Room",
        CampusUpgradeKind.HallwayPlanters => "Hallway planters",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    private static int Hearts(GameState state, NpcId id) => state.Npcs.First(n => n.Id == id).FriendshipHearts;

    private static void TurnDay(GameState state, int by)
    {
        var day = Math.Max(1, state.Clock.DayNumber + by);
        // Day 1 is the Monday of week 1.
        (state.Clock.DayNumber, state.Clock.DayOfWeek, state.Clock.Week) = (day, (DayOfWeekId)((day - 1) % 7), (day - 1) / 7 + 1);
        RpgSimulation.RefreshNpcSchedules(state);
    }

    private static void TurnSkill(GameState state, SkillId skill, int by)
    {
        if (!state.Skills.TryGetValue(skill, out var progress)) state.Skills[skill] = progress = new SkillProgress();
        (progress.Level, progress.Xp) = (Math.Clamp(progress.Level + by, 1, Constants.MaxSkillLevel), 0);
        SkillSystem.SyncDerivedPlayerStats(state, refillDelta: true);
    }

    private static void TurnTraining(GameState state, SceneId scene, int by)
    {
        // Dated yesterday, so it does not count as today's one session.
        if (by > 0) state.SceneDays.TryAdd(scene, state.Clock.DayNumber - 1);
        else state.SceneDays.Remove(scene);
    }

    /// <summary>Plants the next bare square with the next kind of crop, or clears the last one planted.</summary>
    private static void TurnPlanted(GameState state, int by)
    {
        var plots = state.Garden.Plots;
        if (by > 0 && OpenPlots(state).Where(i => plots[i].Crop == null).Select(i => (int?)i).FirstOrDefault() is { } bare)
            plots[bare] = new GardenPlot { Crop = GardenSystem.Crops[bare % GardenSystem.Crops.Count].Kind, Watered = plots[bare].Watered };
        else if (by < 0 && plots.FindLastIndex(p => p.Crop != null) is >= 0 and var last) plots[last] = new GardenPlot();
    }

    private static void TurnGrowth(GameState state, int by)
    {
        for (var i = 0; i < state.Garden.Plots.Count; i++)
        {
            if (state.Garden.Plots[i] is not { Crop: { } crop } plot) continue;
            plot.DaysGrown = Math.Clamp(plot.DaysGrown + by, 0, GardenSystem.DaysNeeded(state, i, crop));
            plot.Regrowing &= plot.DaysGrown > 0;
        }
    }

    private static IEnumerable<int> OpenPlots(GameState state) => Enumerable.Range(0, state.Garden.Plots.Count).Where(i => GardenSystem.IsOpen(state, i));

    private static void TurnHearts(GameState state, int by)
    {
        foreach (var animal in state.Animals.Animals) animal.Happiness = Math.Clamp(animal.Happiness + by * AnimalSystem.HappinessPerHeart, 0, AnimalSystem.MaxHappiness);
    }

    private static void TurnBadge(GameState state, NpcId id, int by)
    {
        // What Ms. Mercer was told in the story counts too.
        if (by < 0 && id == NpcId.MsMercer) state.WorldFlags.Remove(SceneLibrary.MercerTruthFlag);
        RomanceSystem.SetBadge(state, state.LocalPlayerId, id, by > 0);
    }

    private static void TurnGifts(GameState state, NpcId id, int by)
    {
        var progress = RomanceSystem.Of(state, state.LocalPlayerId, id);
        progress.GiftsThatWeek = Math.Clamp(RomanceSystem.GiftsThisWeek(state, state.LocalPlayerId, id) + by, 0, RomanceSystem.GiftsPerWeek);
        // Yesterday's, so the next one can still be given today.
        (progress.GiftWeek, progress.LastGiftDay) = (state.Clock.Week, 0);
    }

    private static void TurnEverySubject(GameState state, int by)
    {
        foreach (var subject in Enum.GetValues<SubjectId>()) AcademicRecordSystem.AddCredit(state, subject, by * 5f);
    }

    private static void TurnDecor(GameState state, int by)
    {
        var owned = state.Dorm.OwnedDecorIds;
        if (by > 0 && EarnedDecor.FirstOrDefault(id => !owned.Contains(id)) is { } next) owned.Add(next);
        else if (by < 0 && EarnedDecor.LastOrDefault(owned.Contains) is { } last) owned.Remove(last);
    }

    private static void TurnFriendship(GameState state, NpcId id, int by)
    {
        var npc = state.Npcs.First(n => n.Id == id);
        npc.FriendshipHearts = Math.Clamp(npc.FriendshipHearts + by, 0, SchoolLifeSystems.MaxFriendshipHearts);
        npc.FriendshipPoints = npc.FriendshipHearts * SchoolLifeSystems.PointsPerHeart;
    }
}
