namespace SchoolRush.Core;

public static class Constants
{
    public const int TileSize = 16;
    public const int RenderScale = 4;
    public const int WorldCols = 24;
    public const int WorldRows = 17;
    public const int LogicalWidth = WorldCols * TileSize;
    public const int LogicalHeight = WorldRows * TileSize;
    public const int CanvasWidth = LogicalWidth * RenderScale;
    public const int CanvasHeight = LogicalHeight * RenderScale;
    public const int RoomCols = 8;
    public const int RoomRows = 14;
    public const float DefaultPeriodSeconds = 65f;
    public const int PeriodsPerTerm = 3;
    public const int TermsPerYear = 4;
    public const float HelpComboWindow = 2.6f;
    public const int GoldRerollCost = 40;
    public const int GoldGadgetCost = 80;
    public const int HonorsThreshold = 75;

    public static readonly Dictionary<RoomSide, (int X, int Y)> RoomOrigins = new()
    {
        [RoomSide.Left] = (1, 3),
        [RoomSide.Right] = (15, 3)
    };

    public static readonly HallwayBounds Hallway = new(10, 13, 3, 16, 11.5f, 9.5f);

    public static readonly Dictionary<RoomSide, Doorway> Doorways = new()
    {
        [RoomSide.Left] = new Doorway(9, 6, 7, 3, 4),
        [RoomSide.Right] = new Doorway(14, 6, 7, 3, 4)
    };

    public static readonly int[] WindowLocalXs = [1, 2, 5, 6];

    public static readonly SubjectInfo[] Subjects =
    [
        new(SubjectId.Math, "Mathematics", "Math"),
        new(SubjectId.Science, "Science", "Sci"),
        new(SubjectId.Literature, "Literature", "Lit"),
        new(SubjectId.Art, "Studio Art", "Art"),
        new(SubjectId.History, "History", "Hist")
    ];

    public static readonly Dictionary<StudentTrait, TraitInfo> Traits = new()
    {
        [StudentTrait.Overachiever] = new("Overachiever", "Star", "Tutors nearby Strugglers (+Mastery) and loves Whiteboard sightlines."),
        [StudentTrait.Struggler] = new("Struggler", "Needs Help", "Raises hand often; gains huge Mastery boost when seated near an Overachiever."),
        [StudentTrait.Chatterbox] = new("Chatterbox", "Chatty", "Distracts adjacent Chatterboxes unless separated or blocked by a Privacy Divider."),
        [StudentTrait.Sleepyhead] = new("Sleepyhead", "Sleepy", "Dozes off when tired unless kept alert by an Anti-Nap Fan or Espresso Corner."),
        [StudentTrait.ClassClown] = new("Class Clown", "Clown", "Throws paper airplanes! Much more disruptive if seated near the hallway door or sunlit windows.")
    };

    public static readonly Dictionary<FurnitureType, FurnitureInfo> FurnitureCatalog = new()
    {
        [FurnitureType.Desk] = new("Wooden Desk", "Desk", true, false, "Seats 1 student. Click a student to assign or swap seats."),
        [FurnitureType.Whiteboard] = new("Whiteboard", "Board", true, false, "Casts a 3x4 directional sightline cone. Stand nearby & interact to lecture!"),
        [FurnitureType.Bookshelf] = new("Bookshelf", "Books", true, false, "Warm reference aura boosts Mastery for desks within 2 tiles."),
        [FurnitureType.Plant] = new("Potted Plant", "Plant", false, false, "Leafy ficus calms student Stress within 2 tiles."),
        [FurnitureType.Espresso] = new("Snack & Espresso", "Snack", true, false, "Restores student Energy within 2 tiles & speeds up teacher dash nearby."),
        [FurnitureType.Fan] = new("Anti-Nap Fan", "Fan", true, true, "Blows a 4-tile breeze lane that keeps Sleepyheads wide awake!"),
        [FurnitureType.Divider] = new("Privacy Divider", "Divider", true, true, "Wooden screen that blocks Chatterbox & Class Clown distraction lines."),
        [FurnitureType.Bench] = new("Study Buddy Bench", "Bench", true, true, "Cozy 2-seat study station that doubles Overachiever -> Struggler tutoring!")
    };

    public static readonly DailyForecast[] DailyForecasts =
    [
        new() { Id = ForecastId.RainyMorning, Title = "Rainy Morning", Description = "Sleepyheads doze 30% faster", Icon = "rain", SleepRateMult = 1.3f, BoardBonusMult = 1f, BookshelfBonusMult = 1f, ChatterRateMult = 1f, PlantCalmMult = 1f, EspressoEnergyMult = 1f },
        new() { Id = ForecastId.ScienceFair, Title = "Science Fair Prep", Description = "Whiteboard & Bookshelf bonus +25%", Icon = "spark", SleepRateMult = 1f, BoardBonusMult = 1.25f, BookshelfBonusMult = 1.25f, ChatterRateMult = 1f, PlantCalmMult = 1f, EspressoEnergyMult = 1f },
        new() { Id = ForecastId.SugarRush, Title = "Sugar Rush Friday", Description = "Chatterboxes distract 30% faster", Icon = "candy", SleepRateMult = 0.9f, BoardBonusMult = 1f, BookshelfBonusMult = 1f, ChatterRateMult = 1.3f, PlantCalmMult = 1f, EspressoEnergyMult = 1f },
        new() { Id = ForecastId.SunlitBreeze, Title = "Sunlit Breeze", Description = "Potted Plants calm stress 35% faster", Icon = "sun", SleepRateMult = 1f, BoardBonusMult = 1f, BookshelfBonusMult = 1f, ChatterRateMult = 1f, PlantCalmMult = 1.35f, EspressoEnergyMult = 1f },
        new() { Id = ForecastId.EspressoMorning, Title = "Roastery Aroma", Description = "Snack Corners restore 30% more Energy", Icon = "cup", SleepRateMult = 1f, BoardBonusMult = 1f, BookshelfBonusMult = 1f, ChatterRateMult = 1f, PlantCalmMult = 1f, EspressoEnergyMult = 1.3f }
    ];

    public static readonly UpgradeCard[] UpgradePool =
    [
        new() { Id = "upg_fan", Title = "Anti-Nap Fan", Category = UpgradeCategory.Gadget, Badge = "Gadget", Description = "Place a directional oscillating fan that blows a 4-tile breeze lane, preventing students from dozing off.", FurnitureType = FurnitureType.Fan, EffectKey = UpgradeEffectKey.AddFan },
        new() { Id = "upg_divider", Title = "Privacy Divider", Category = UpgradeCategory.Gadget, Badge = "Gadget", Description = "Add a wooden folding screen that physically blocks Chatterbox and Class Clown distraction lines.", FurnitureType = FurnitureType.Divider, EffectKey = UpgradeEffectKey.AddDivider },
        new() { Id = "upg_bench", Title = "Study Buddy Bench", Category = UpgradeCategory.Gadget, Badge = "Gadget", Description = "Cozy 2-seat bench with a floating book aura that doubles Overachiever -> Struggler tutoring nearby!", FurnitureType = FurnitureType.Bench, EffectKey = UpgradeEffectKey.AddBench },
        new() { Id = "upg_espresso", Title = "Double Espresso Cart", Category = UpgradeCategory.Buff, Badge = "Classroom", Description = "Add an extra Snack & Espresso Corner to keep tired transfers energized all period.", FurnitureType = FurnitureType.Espresso, EffectKey = UpgradeEffectKey.AddEspresso },
        new() { Id = "upg_plant", Title = "Botanical Corner", Category = UpgradeCategory.Buff, Badge = "Classroom", Description = "Add a lush Potted Monstera to expand your classroom calm zone.", FurnitureType = FurnitureType.Plant, EffectKey = UpgradeEffectKey.AddPlant },
        new() { Id = "upg_sneakers", Title = "Hallway Sneakers", Category = UpgradeCategory.Buff, Badge = "Teacher Buff", Description = "+20% teacher walking speed and snappier quick-dash recovery.", EffectKey = UpgradeEffectKey.SpeedSneakers },
        new() { Id = "upg_cafeteria", Title = "Campus Cafeteria", Category = UpgradeCategory.Campus, Badge = "Shared Campus", Description = "Shared upgrade! All students in BOTH classrooms start periods with +15 Energy and tire slower.", EffectKey = UpgradeEffectKey.CampusCafeteria },
        new() { Id = "upg_library", Title = "School Library", Category = UpgradeCategory.Campus, Badge = "Shared Campus", Description = "Shared upgrade! Every student in BOTH classrooms gains +12% passive Mastery speed.", EffectKey = UpgradeEffectKey.CampusLibrary },
        new() { Id = "upg_courtyard", Title = "Sunlit Courtyard", Category = UpgradeCategory.Campus, Badge = "Shared Campus", Description = "Shared upgrade! Reduces Stress buildup by 15% across the entire school.", EffectKey = UpgradeEffectKey.CampusCourtyard },
        new() { Id = "upg_lesson", Title = "Lesson Plan Binder", Category = UpgradeCategory.Buff, Badge = "Teacher Buff", Description = "Whiteboard lectures grant +3 extra Mastery. Combos with a strong sightline.", EffectKey = UpgradeEffectKey.LessonPlan },
        new() { Id = "upg_hallpass", Title = "Hall Pass Lanyard", Category = UpgradeCategory.Buff, Badge = "Teacher Buff", Description = "Help, wake, and hush range +0.7 tiles. Pairs with Hallway Sneakers.", EffectKey = UpgradeEffectKey.HallPass },
        new() { Id = "upg_chalk", Title = "Combo Chalk", Category = UpgradeCategory.Buff, Badge = "Teacher Buff", Description = "Each help in a streak adds +2 Mastery. Rewards a tight live-period loop.", EffectKey = UpgradeEffectKey.ComboChalk },
        new() { Id = "upg_quiet", Title = "Quiet Voice", Category = UpgradeCategory.Buff, Badge = "Teacher Buff", Description = "Hushing chatter or a clown also calms adjacent Chatterboxes.", EffectKey = UpgradeEffectKey.QuietVoice },
        new() { Id = "upg_goldstar", Title = "Gold Star Chart", Category = UpgradeCategory.Buff, Badge = "Teacher Buff", Description = "Honors threshold drops by 5. Stacks with Library mastery speed.", EffectKey = UpgradeEffectKey.GoldStarChart },
        new() { Id = "upg_books", Title = "Rolling Bookshelf", Category = UpgradeCategory.Gadget, Badge = "Gadget", Description = "Add a second Bookshelf so more desks sit in the reference aura.", FurnitureType = FurnitureType.Bookshelf, EffectKey = UpgradeEffectKey.AddBookshelf }
    ];

    public static readonly PeriodEventInfo[] PeriodEvents =
    [
        new(PeriodEventId.FireDrill, "Fire Drill", "Stress jumps. Calm the room fast or mastery stalls."),
        new(PeriodEventId.InspectorVisit, "Inspector Visit", "Raised hands appear more often. Answer them for a prestige bump."),
        new(PeriodEventId.PizzaParty, "Pizza Party", "Energy recovers, but Chatterboxes get louder."),
        new(PeriodEventId.SurpriseQuiz, "Surprise Quiz", "A free mini-quiz hits both rooms. Follow up or fall behind."),
        new(PeriodEventId.HallwayNoise, "Hallway Noise", "Clowns throw more planes until someone restores order."),
        new(PeriodEventId.StarStudent, "Star Student", "One Overachiever shines. Keep them focused for a mastery burst.")
    ];

    public static float TermPressure(int term) => 1f + Math.Max(0, term - 1) * 0.12f + (term >= TermsPerYear ? 0.08f : 0f);

    public static string PeriodGoalFor(DailyForecast forecast, PeriodEventState? ev, int term, int period)
    {
        if (ev != null && ev.Id != PeriodEventId.None) return ev.Title + ": " + ev.Description;
        if (term == 1 && period == 1) return "Help raised hands. Wake sleepyheads.";
        return forecast.Title + ": " + forecast.Description;
    }

    public static readonly StudentSeed[] StudentRoster =
    [
        Seed("stu_maya", "Maya", StudentTrait.Overachiever, "A", "#f1c29b", "#3b241c", HairStyle.Braids, "#3a8b68", "#f6d887", true),
        Seed("stu_leo", "Leo", StudentTrait.Struggler, "A", "#e8b38a", "#6d3f26", HairStyle.Curls, "#d99b38", "#fff0cc"),
        Seed("stu_pip", "Pip", StudentTrait.Chatterbox, "A", "#f7cfb0", "#c95343", HairStyle.Bob, "#d46672", "#f8e6c2"),
        Seed("stu_toby", "Toby", StudentTrait.Chatterbox, "A", "#c6885b", "#2c1e19", HairStyle.Spiky, "#4c7fb0", "#f4c66a"),
        Seed("stu_milo", "Milo", StudentTrait.Sleepyhead, "A", "#f3c9a4", "#483b5c", HairStyle.Fluffy, "#8174b0", "#d6d0f0"),
        Seed("stu_zoe", "Zoe", StudentTrait.ClassClown, "A", "#a66b46", "#261a16", HairStyle.Ponytail, "#3a9b96", "#e85d5d"),
        Seed("stu_hana", "Hana", StudentTrait.Overachiever, "B", "#f5cfa8", "#23202e", HairStyle.Bob, "#48669b", "#f07c7c", true),
        Seed("stu_sam", "Sam", StudentTrait.Struggler, "B", "#f6c8a6", "#b85a2b", HairStyle.Fluffy, "#5c8c4f", "#f2dd96"),
        Seed("stu_cleo", "Cleo", StudentTrait.Chatterbox, "B", "#915838", "#2e1d14", HairStyle.Curls, "#c2577a", "#f5d27a"),
        Seed("stu_ben", "Ben", StudentTrait.Chatterbox, "B", "#ecc09a", "#c99342", HairStyle.Spiky, "#d97a41", "#fff2d1"),
        Seed("stu_nora", "Nora", StudentTrait.Sleepyhead, "B", "#f7d5bc", "#9c785c", HairStyle.Braids, "#67999c", "#f7e5c6"),
        Seed("stu_jax", "Jax", StudentTrait.ClassClown, "B", "#d49a6a", "#3a2218", HairStyle.Spiky, "#a64d5d", "#f2cf66")
    ];

    public static List<StudentState> CreateInitialStudents()
    {
        var list = new List<StudentState>();
        foreach (var seed in StudentRoster)
        {
            var room = seed.Group == "A" ? RoomSide.Left : RoomSide.Right;
            list.Add(new StudentState
            {
                Id = seed.Id,
                Name = seed.Name,
                Trait = seed.Trait,
                Appearance = seed.Appearance,
                Group = seed.Group,
                Energy = 86,
                Stress = 12,
                Focus = 88,
                MasteryBySide = new Dictionary<RoomSide, float> { [RoomSide.Left] = 10, [RoomSide.Right] = 10 },
                RoomSide = room,
                WorldX = Hallway.CenterX,
                WorldY = Hallway.CenterY,
                TargetX = Hallway.CenterX,
                TargetY = Hallway.CenterY,
                Facing = Direction.S,
                ClownCooldown = 7
            });
        }
        return list;
    }

    public static List<FurnitureItem> CreateStarterFurniture(RoomSide side, IReadOnlyList<StudentState> studentsInRoom)
    {
        var prefix = side == RoomSide.Left ? "L" : "R";
        string? ByTrait(StudentTrait trait, int index = 0) =>
            studentsInRoom.Where(s => s.Trait == trait).Skip(index).FirstOrDefault()?.Id;

        var overachiever = ByTrait(StudentTrait.Overachiever);
        var struggler = ByTrait(StudentTrait.Struggler);
        var chatter1 = ByTrait(StudentTrait.Chatterbox, 0);
        var chatter2 = ByTrait(StudentTrait.Chatterbox, 1);
        var sleepy = ByTrait(StudentTrait.Sleepyhead);
        var clown = ByTrait(StudentTrait.ClassClown);

        if (side == RoomSide.Left)
        {
            return
            [
                Item($"{prefix}_board", FurnitureType.Whiteboard, 3, 1, Direction.S),
                Item($"{prefix}_books", FurnitureType.Bookshelf, 0, 3, Direction.S),
                Item($"{prefix}_plant", FurnitureType.Plant, 1, 8, Direction.S),
                Item($"{prefix}_espresso", FurnitureType.Espresso, 0, 6, Direction.E),
                Item($"{prefix}_d1", FurnitureType.Desk, 2, 3, Direction.N, overachiever),
                Item($"{prefix}_d2", FurnitureType.Desk, 4, 3, Direction.N, struggler),
                Item($"{prefix}_d3", FurnitureType.Desk, 6, 3, Direction.N, sleepy),
                Item($"{prefix}_d4", FurnitureType.Desk, 2, 6, Direction.N, chatter1),
                Item($"{prefix}_d5", FurnitureType.Desk, 4, 6, Direction.N, chatter2),
                Item($"{prefix}_d6", FurnitureType.Desk, 6, 5, Direction.N, clown)
            ];
        }

        return
        [
            Item($"{prefix}_board", FurnitureType.Whiteboard, 4, 1, Direction.S),
            Item($"{prefix}_books", FurnitureType.Bookshelf, 7, 3, Direction.S),
            Item($"{prefix}_plant", FurnitureType.Plant, 6, 8, Direction.S),
            Item($"{prefix}_espresso", FurnitureType.Espresso, 7, 6, Direction.W),
            Item($"{prefix}_d1", FurnitureType.Desk, 5, 3, Direction.N, overachiever),
            Item($"{prefix}_d2", FurnitureType.Desk, 3, 3, Direction.N, struggler),
            Item($"{prefix}_d3", FurnitureType.Desk, 1, 3, Direction.N, sleepy),
            Item($"{prefix}_d4", FurnitureType.Desk, 5, 6, Direction.N, chatter1),
            Item($"{prefix}_d5", FurnitureType.Desk, 3, 6, Direction.N, chatter2),
            Item($"{prefix}_d6", FurnitureType.Desk, 1, 5, Direction.N, clown)
        ];
    }

    public static Direction RotateDirection(Direction dir) => dir switch
    {
        Direction.N => Direction.E,
        Direction.E => Direction.S,
        Direction.S => Direction.W,
        Direction.W => Direction.N,
        _ => throw new ArgumentOutOfRangeException(nameof(dir), dir, null)
    };

    public static (int Dx, int Dy) DirectionVector(Direction dir) => dir switch
    {
        Direction.N => (0, -1),
        Direction.E => (1, 0),
        Direction.S => (0, 1),
        Direction.W => (-1, 0),
        _ => throw new ArgumentOutOfRangeException(nameof(dir), dir, null)
    };

    public static (int X, int Y) LocalToWorld(RoomSide side, int localX, int localY)
    {
        var origin = RoomOrigins[side];
        return (origin.X + localX, origin.Y + localY);
    }

    public static GridCoord? WorldToLocal(RoomSide side, float worldX, float worldY)
    {
        var origin = RoomOrigins[side];
        var lx = (int)MathF.Floor(worldX) - origin.X;
        var ly = (int)MathF.Floor(worldY) - origin.Y;
        if (lx < 0 || lx >= RoomCols || ly < 0 || ly >= RoomRows)
        {
            return null;
        }
        return new GridCoord(lx, ly);
    }

    public static float ParsePeriodSeconds(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || !float.TryParse(raw, out var parsed))
        {
            return DefaultPeriodSeconds;
        }
        return Math.Clamp(parsed, 3f, 180f);
    }

    private static FurnitureItem Item(string id, FurnitureType type, int x, int y, Direction facing, string? student = null) => new()
    {
        Id = id,
        Type = type,
        X = x,
        Y = y,
        Facing = facing,
        AssignedStudentId = student
    };

    private static StudentSeed Seed(
        string id, string name, StudentTrait trait, string group,
        string skin, string hair, HairStyle style, string shirt, string accent, bool glasses = false) =>
        new(id, name, trait, group, new StudentAppearance
        {
            SkinTone = skin,
            HairColor = hair,
            HairStyle = style,
            ShirtColor = shirt,
            AccentColor = accent,
            HasGlasses = glasses
        });
}

public readonly record struct HallwayBounds(int MinX, int MaxX, int MinY, int MaxY, float CenterX, float CenterY);
public readonly record struct Doorway(int WallX, int MinY, int MaxY, int LocalYMin, int LocalYMax);
public readonly record struct SubjectInfo(SubjectId Id, string Label, string Badge);
public readonly record struct TraitInfo(string Label, string Short, string Tip);
public readonly record struct FurnitureInfo(string Name, string ShortName, bool Rotatable, bool IsGadget, string Description);
public sealed record StudentSeed(string Id, string Name, StudentTrait Trait, string Group, StudentAppearance Appearance);
public readonly record struct PeriodEventInfo(PeriodEventId Id, string Title, string Description);
