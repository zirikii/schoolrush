using System.Text.Json.Serialization;

namespace SchoolRush.Core;

public enum AnimalKind
{
    Hen,
    Bunny
}

/// <summary>What an animal is up to, for whoever draws it.</summary>
public enum AnimalPose
{
    Standing,
    Walking,
    /// <summary>Head down: pecking at the ground, nibbling clover, or eating at the trough.</summary>
    Nibbling,
    Sleeping
}

/// <param name="FromTier">The tier of the animal pen this one moves in with.</param>
/// <param name="Habit">What it is always doing, for anyone who stops to look.</param>
public sealed record AnimalSpec(string Id, string Name, AnimalKind Kind, int FromTier, string Habit);

public sealed class SchoolAnimal
{
    public string Id { get; set; } = "";
    /// <summary>From 0 to 100. A heart is worth 20.</summary>
    public int Happiness { get; set; }
    public bool PettedToday { get; set; }
    public bool AteToday { get; set; }
    public float WorldX { get; set; }
    public float WorldY { get; set; }
    public Direction Facing { get; set; } = Direction.S;
    public float WalkPhase { get; set; }
    public AnimalPose Pose { get; set; }

    /// <summary>Where it is heading, or null while it stays put.</summary>
    [JsonIgnore]
    public ScenePoint? Goal { get; set; }
    /// <summary>Seconds left of what it is doing now.</summary>
    [JsonIgnore]
    public float Rest { get; set; }
    /// <summary>How many times it has made up its mind, so that no two choices are alike.</summary>
    [JsonIgnore]
    public int Whims { get; set; }
}

public sealed class AnimalPenState
{
    public List<SchoolAnimal> Animals { get; set; } = AnimalSystem.Everyone();
    public bool TroughFilled { get; set; }
    /// <summary>Beside the seed crate. One fills the trough for a day.</summary>
    public int HayBales { get; set; } = AnimalSystem.StartingHay;
    /// <summary>In the baskets by the coop and the hutch, waiting to be collected.</summary>
    public int EggsWaiting { get; set; }
    public int CloverWaiting { get; set; }
}

/// <summary>The hens and bunnies in the School Garden's pen: who they are, how they get about, feeding, petting and what they leave.</summary>
public static class AnimalSystem
{
    public const int MaxHappiness = 100;
    public const int HappinessPerHeart = 20;
    public const int HappinessPerPet = 15;
    public const int HappinessPerMeal = 5;
    public const int StartingHay = 3;

    /// <summary>The tier with the trough that fills itself.</summary>
    public const int AutoFeederTier = 3;

    /// <summary>The hearts a hen needs before she lays in the basket, and a bunny before it shares its clover.</summary>
    public const int HeartsForEggs = 1;
    public const int HeartsForClover = 2;
    private const int BasketHolds = 12;

    private const int BedtimeHour = 20;
    private const float ProduceCredit = 0.5f;

    private const float PetReach = 1.35f;
    /// <summary>How close someone has to stand for an animal that hasn't been petted yet to wait for it.</summary>
    private const float Curious = 1.25f;
    private const float Startled = 0.7f;
    private const float RoomBetween = 0.5f;
    private const float MealSeconds = 6f;
    private const int StrollTries = 8;

    public static readonly IReadOnlyList<AnimalSpec> Roster =
    [
        new("hen_cluckers", "Cluckers", AnimalKind.Hen, 1, "Walks like she's late for a meeting she's in charge of."),
        new("hen_pippin", "Pippin", AnimalKind.Hen, 1, "Has been investigating the same pebble since Tuesday."),
        new("bunny_clover", "Clover", AnimalKind.Bunny, 1, "Sits very still so that nobody will notice the ears."),
        new("bunny_mochi", "Mochi", AnimalKind.Bunny, 1, "Round. Just round, all the way through."),
        new("hen_button", "Button", AnimalKind.Hen, 2, "The smallest one, with the most to say."),
        new("bunny_biscuit", "Biscuit", AnimalKind.Bunny, 2, "Flops over without warning. It means he trusts you.")
    ];

    public static AnimalSpec Spec(string id) => Roster.First(a => a.Id == id);

    public static int Hearts(SchoolAnimal animal) => animal.Happiness / HappinessPerHeart;

    /// <summary>Everyone who lives in the pen at its tier.</summary>
    public static IEnumerable<SchoolAnimal> Residents(GameState state)
    {
        var tier = CampusUpgrades.TierOf(state, CampusUpgradeKind.AnimalPen);
        return state.Animals.Animals.Where(a => Spec(a.Id).FromTier <= tier);
    }

    public static List<SchoolAnimal> Everyone() => [.. Roster.Select((spec, i) => AtHome(spec, i))];

    private static SchoolAnimal AtHome(AnimalSpec spec, int number)
    {
        var animal = new SchoolAnimal { Id = spec.Id };
        GoHome(animal, number);
        return animal;
    }

    /// <summary>Puts an animal where it is first thing in the morning, with the day still ahead of it.</summary>
    private static void GoHome(SchoolAnimal animal, int number)
    {
        (animal.WorldX, animal.WorldY) = SchoolGarden.AnimalSpots[number];
        (animal.PettedToday, animal.AteToday, animal.Pose, animal.WalkPhase, animal.Goal) = (false, false, AnimalPose.Standing, 0f, null);
        // They look at different things, and get bored of them at different times.
        (animal.Facing, animal.Rest) = (number % 2 == 0 ? Direction.W : Direction.E, 0.6f + number * 0.7f);
    }

    /// <summary>The animal a player would pet or look at, with how it ranks against other things in reach; lower wins.</summary>
    internal static (SchoolAnimal Animal, float Score)? AnimalAhead(GameState state, PlayerState player)
    {
        if (player.Zone != ZoneId.SchoolGarden) return null;
        const float wantsPetting = 0.8f, pettedPenalty = 2f;
        var (fx, fy) = CombatSystem.DirectionVector(player.Facing);
        (SchoolAnimal Animal, float Score)? best = null;
        foreach (var animal in Residents(state))
        {
            var (dx, dy) = (animal.WorldX - player.WorldX, animal.WorldY - player.WorldY);
            var distance = CombatSystem.Hypot(dx, dy);
            if (distance > PetReach) continue;
            var faced = dx * fx + dy * fy >= 0.6f * distance;
            if (animal.PettedToday && !faced) continue;
            var score = distance + (animal.PettedToday ? pettedPenalty : faced ? -wantsPetting : 0f);
            if (best == null || score < best.Value.Score) best = (animal, score);
        }
        return best;
    }

    internal static string PromptFor(SchoolAnimal animal) => $"[Space] {(animal.PettedToday ? "Look at" : "Pet")} {Spec(animal.Id).Name}";

    internal static void Meet(GameState state, PlayerState player, string animalId, List<SimSoundEvent> events)
    {
        if (Pet(state, player, animalId, events)) return;
        if (Residents(state).FirstOrDefault(a => a.Id == animalId) is not { } animal) return;
        var spec = Spec(animal.Id);
        var mood = animal.AteToday ? "Fed, petted, and in no hurry." : state.Animals.TroughFilled ? "On the way to breakfast." : "Keeps glancing at the empty trough.";
        RpgSimulation.Describe(state, player.PlayerId, spec.Name, $"{Hearts(animal)} of {MaxHappiness / HappinessPerHeart} hearts", [$"{spec.Habit} {mood}"]);
        events.Add(SimSoundEvent.Interact);
    }

    public static bool Pet(GameState state, PlayerState player, string? animalId, List<SimSoundEvent>? events = null)
    {
        if (Residents(state).FirstOrDefault(a => a.Id == animalId) is not { PettedToday: false } animal) return false;
        if (CombatSystem.Hypot(animal.WorldX - player.WorldX, animal.WorldY - player.WorldY) > Constants.InteractRadius) return false;
        var before = Hearts(animal);
        animal.PettedToday = true;
        animal.Happiness = Math.Min(MaxHappiness, animal.Happiness + HappinessPerPet);
        (animal.Pose, animal.Goal, animal.Rest) = (AnimalPose.Standing, null, 1.6f);
        animal.Facing = ActorMotion.Turn(animal.Facing, player.WorldX - animal.WorldX, player.WorldY - animal.WorldY);
        AcademicRecordSystem.Earn(state, SubjectId.Agriculture, GardenSystem.ChoreCredit);
        SkillSystem.AwardXp(state, SkillId.Charm, 3, events);
        var name = Spec(animal.Id).Name;
        RpgSimulation.AddCallout(state, ZoneId.SchoolGarden, animal.WorldX, animal.WorldY - 0.35f,
            Hearts(animal) > before ? $"{name}: {Hearts(animal)} hearts!" : $"{name} +{HappinessPerPet}", "#F5A3C7");
        events?.Add(Spec(animal.Id).Kind == AnimalKind.Hen ? SimSoundEvent.HenCluck : SimSoundEvent.BunnySqueak);
        return true;
    }

    /// <summary>Tips a bale into the trough, which feeds everyone for the day.</summary>
    public static bool FillTrough(GameState state, PlayerState player)
    {
        if (state.Animals.TroughFilled || state.Animals.HayBales <= 0 || !IsAt(state, player, PropKind.HayTrough)) return false;
        state.Animals.HayBales--;
        AcademicRecordSystem.Earn(state, SubjectId.Agriculture, GardenSystem.ChoreCredit);
        return state.Animals.TroughFilled = true;
    }

    /// <summary>Empties the hens' basket, or the bunnies'.</summary>
    public static bool Collect(GameState state, PlayerState player, AnimalKind from, List<SimSoundEvent>? events = null)
    {
        var pen = state.Animals;
        var isEggs = from == AnimalKind.Hen;
        var waiting = isEggs ? pen.EggsWaiting : pen.CloverWaiting;
        if (waiting <= 0 || !IsAt(state, player, isEggs ? PropKind.EggBasket : PropKind.CloverBasket)) return false;
        if (isEggs) pen.EggsWaiting = 0;
        else pen.CloverWaiting = 0;
        GardenSystem.Store(state, isEggs ? GardenShop.EggId : GardenShop.CloverId, waiting);
        AcademicRecordSystem.Earn(state, SubjectId.Agriculture, ProduceCredit * waiting);
        SkillSystem.AwardXp(state, SkillId.Charm, 3 * waiting, events);
        RpgSimulation.AddCallout(state, player.Zone, player.WorldX, player.WorldY - 1.1f,
            isEggs ? $"+{waiting} Fresh Egg{(waiting > 1 ? "s" : "")}" : $"+{waiting} Clover Bundle{(waiting > 1 ? "s" : "")}", "#F2C46D");
        return true;
    }

    private static bool IsAt(GameState state, PlayerState player, PropKind kind)
    {
        var zone = WillowCreekWorld.GetZone(ZoneId.SchoolGarden);
        return player.Zone == zone.Id && PropLayout.For(zone, state).FirstOrDefault(p => p.Kind == kind) is { } prop &&
               PropLayout.IsWithinReach(zone, prop, player.WorldX, player.WorldY) &&
               CombatSystem.Hypot(prop.CenterX - player.WorldX, prop.CenterY - player.WorldY) <= Constants.InteractRadius + 0.35f;
    }

    /// <summary>Whoever was fed is happier for it and may leave something in a basket. Then everybody is up and hungry again.</summary>
    public static void StartNewDay(GameState state)
    {
        var pen = state.Animals;
        if (pen.TroughFilled)
        {
            foreach (var animal in Residents(state))
            {
                animal.Happiness = Math.Min(MaxHappiness, animal.Happiness + HappinessPerMeal);
                if (Spec(animal.Id).Kind == AnimalKind.Hen && Hearts(animal) >= HeartsForEggs) pen.EggsWaiting = Math.Min(BasketHolds, pen.EggsWaiting + 1);
                if (Spec(animal.Id).Kind == AnimalKind.Bunny && Hearts(animal) >= HeartsForClover) pen.CloverWaiting = Math.Min(BasketHolds, pen.CloverWaiting + 1);
            }
        }
        pen.TroughFilled = false;
        for (var i = 0; i < pen.Animals.Count; i++) GoHome(pen.Animals[i], i);
        RunAutoFeeder(state);
    }

    /// <summary>Fills the trough where it fills itself: every morning, and as soon as it is built.</summary>
    internal static void RunAutoFeeder(GameState state)
    {
        if (CampusUpgrades.TierOf(state, CampusUpgradeKind.AnimalPen) >= AutoFeederTier) state.Animals.TroughFilled = true;
    }

    /// <summary>Gives everyone in the pen a moment of their day. Nobody moves while there is nobody to see it.</summary>
    public static void Step(GameState state, float dt)
    {
        var visitors = state.Players.Where(p => p.IsConnected && p.Zone == ZoneId.SchoolGarden).ToList();
        if (visitors.Count == 0) return;
        var zone = WillowCreekWorld.GetZone(ZoneId.SchoolGarden);
        var colliders = ZoneCollision.GetColliders(zone, state);
        var flock = Residents(state).ToList();
        for (var i = 0; i < flock.Count; i++) StepOne(state, flock, i, visitors, zone, colliders, dt);
        KeepApart(flock, zone, colliders, dt);
    }

    private static void StepOne(GameState state, List<SchoolAnimal> flock, int number, List<PlayerState> visitors, ZoneDefinition zone, List<WorldRect> colliders, float dt)
    {
        var animal = flock[number];
        var kind = Spec(animal.Id).Kind;
        var closest = visitors.MinBy(p => Distance(p, animal))!;
        var distance = Distance(closest, animal);
        var isHungry = state.Animals.TroughFilled && !animal.AteToday;
        var isBedtime = state.Clock.Hour >= BedtimeHour;

        if (distance < Startled && closest.WalkPhase > 0f)
        {
            // Somebody is walking right into it, so it hops out of the way.
            var (awayX, awayY) = distance > 0.01f ? ((animal.WorldX - closest.WorldX) / distance, (animal.WorldY - closest.WorldY) / distance) : (1f, 0f);
            Move(animal, kind, zone, colliders, animal.WorldX + awayX, animal.WorldY + awayY, 1.5f, dt);
            (animal.Goal, animal.Rest) = (null, 0.5f);
            return;
        }

        if (isHungry)
        {
            var place = SchoolGarden.TroughPlaces[number];
            if (!WalkTo(animal, kind, zone, colliders, place.X, place.Y, 1.35f, dt)) return;
            if (animal.Pose != AnimalPose.Nibbling) (animal.Pose, animal.Rest) = (AnimalPose.Nibbling, MealSeconds + number * 0.5f);
            animal.Facing = place.Facing;
            animal.Rest -= dt;
            if (animal.Rest <= 0f) (animal.AteToday, animal.Pose) = (true, AnimalPose.Standing);
            return;
        }

        if (isBedtime)
        {
            var bed = SchoolGarden.SleepingPlaces[Roster.ToList().FindIndex(a => a.Id == animal.Id)];
            if (animal.Pose == AnimalPose.Sleeping || !WalkTo(animal, kind, zone, colliders, bed.X, bed.Y, 1f, dt)) return;
            (animal.Pose, animal.Facing) = (AnimalPose.Sleeping, bed.Facing);
            return;
        }
        if (animal.Pose == AnimalPose.Sleeping) animal.Pose = AnimalPose.Standing;

        if (!animal.PettedToday && distance < Curious)
        {
            (animal.Pose, animal.WalkPhase, animal.Goal) = (AnimalPose.Standing, 0f, null);
            animal.Facing = ActorMotion.Turn(animal.Facing, closest.WorldX - animal.WorldX, closest.WorldY - animal.WorldY);
            return;
        }

        if (animal.Goal is { } goal)
        {
            if (!WalkTo(animal, kind, zone, colliders, goal.X, goal.Y, 1f, dt)) return;
            animal.Goal = null;
            (animal.Pose, animal.Rest) = (Chance(animal, number, 3) < 0.7f ? AnimalPose.Nibbling : AnimalPose.Standing, 1.4f + Chance(animal, number, 4) * 3.2f);
            return;
        }

        animal.WalkPhase = 0f;
        if (animal.Pose == AnimalPose.Walking) animal.Pose = AnimalPose.Standing;
        animal.Rest -= dt;
        if (animal.Rest > 0f) return;
        animal.Goal = NextStroll(animal, number, flock, zone, colliders);
        if (animal.Goal == null) animal.Rest = 1f;
    }

    /// <summary>Somewhere else in the pen that it can walk straight to, away from the others.</summary>
    private static ScenePoint? NextStroll(SchoolAnimal animal, int number, List<SchoolAnimal> flock, ZoneDefinition zone, List<WorldRect> colliders)
    {
        for (var i = 0; i < StrollTries; i++)
        {
            animal.Whims++;
            var angle = Chance(animal, number, 1) * MathF.Tau;
            var far = 0.8f + Chance(animal, number, 2) * 2.6f;
            var (x, y) = InsidePen(animal.WorldX + MathF.Cos(angle) * far, animal.WorldY + MathF.Sin(angle) * far * 0.7f);
            if (CombatSystem.Hypot(x - animal.WorldX, y - animal.WorldY) < 0.6f) continue;
            if (flock.Any(o => o != animal && CombatSystem.Hypot((o.Goal?.X ?? o.WorldX) - x, (o.Goal?.Y ?? o.WorldY) - y) < 0.9f)) continue;
            if (ZoneSweeps.CanWalkStraight(zone, animal.WorldX, animal.WorldY, x, y, colliders)) return new(x, y);
        }
        return null;
    }

    /// <summary>Takes a step and returns whether it is there, or as near as it can get.</summary>
    private static bool WalkTo(SchoolAnimal animal, AnimalKind kind, ZoneDefinition zone, List<WorldRect> colliders, float x, float y, float hurry, float dt)
    {
        if (CombatSystem.Hypot(x - animal.WorldX, y - animal.WorldY) < 0.05f) return Arrive();
        var (toX, toY) = ZoneSweeps.CanWalkStraight(zone, animal.WorldX, animal.WorldY, x, y, colliders)
            ? (x, y)
            : ZoneCollision.NextWaypoint(zone, ZoneCollision.NavGrid(zone, colliders), animal.WorldX, animal.WorldY, x, y);
        return Move(animal, kind, zone, colliders, toX, toY, hurry, dt) ? false : Arrive();

        bool Arrive()
        {
            animal.WalkPhase = 0f;
            if (animal.Pose == AnimalPose.Walking) animal.Pose = AnimalPose.Standing;
            return true;
        }
    }

    /// <summary>Moves it over the ground, and returns whether it got anywhere. A hen patters along; a bunny goes in hops, still between them.</summary>
    private static bool Move(SchoolAnimal animal, AnimalKind kind, ZoneDefinition zone, List<WorldRect> colliders, float x, float y, float hurry, float dt)
    {
        const float henSpeed = 1.15f, hopsPerSecond = 2.4f, bunnySpeed = 1.5f;
        var (dx, dy) = (x - animal.WorldX, y - animal.WorldY);
        var far = CombatSystem.Hypot(dx, dy);
        if (far < 0.001f) return false;
        animal.Facing = ActorMotion.Turn(animal.Facing, dx, dy);
        animal.Pose = AnimalPose.Walking;

        float pace;
        if (kind == AnimalKind.Hen)
        {
            pace = henSpeed * hurry;
            animal.WalkPhase = NextPhase(pace * dt * 5.2f);
        }
        else
        {
            // Phases 1 to 3 are in the air. The push comes with them, so the feet never slide on the ground.
            animal.WalkPhase = NextPhase(4f * hopsPerSecond * MathF.Sqrt(hurry) * dt);
            pace = animal.WalkPhase is >= 1f and < 3f ? bunnySpeed * 2f * hurry : 0f;
            if (pace == 0f) return true;
        }
        var step = Math.Min(far, pace * dt);
        var (fromX, fromY) = (animal.WorldX, animal.WorldY);
        var (toX, toY) = ZoneCollision.Move(zone, fromX, fromY, dx / far * step, dy / far * step, colliders);
        (animal.WorldX, animal.WorldY) = InsidePen(toX, toY);
        return CombatSystem.Hypot(animal.WorldX - fromX, animal.WorldY - fromY) > step * 0.2f;

        // 0 means standing, so a cycle that comes round to it is held just above.
        float NextPhase(float by) => Math.Max(0.02f, (animal.WalkPhase + by) % 4f);
    }

    private static void KeepApart(List<SchoolAnimal> flock, ZoneDefinition zone, List<WorldRect> colliders, float dt)
    {
        const float shuffle = 0.8f;
        for (var i = 0; i < flock.Count; i++)
        {
            for (var j = i + 1; j < flock.Count; j++)
            {
                var (a, b) = (flock[i], flock[j]);
                if (a.Pose == AnimalPose.Sleeping || b.Pose == AnimalPose.Sleeping) continue;
                var (dx, dy) = (b.WorldX - a.WorldX, b.WorldY - a.WorldY);
                var distance = CombatSystem.Hypot(dx, dy);
                if (distance >= RoomBetween) continue;
                var (nx, ny) = distance > 0.01f ? (dx / distance, dy / distance) : (1f, 0f);
                var push = Math.Min(shuffle * dt, (RoomBetween - distance) * 0.5f);
                Nudge(a, -nx * push, -ny * push);
                Nudge(b, nx * push, ny * push);
            }
        }

        void Nudge(SchoolAnimal animal, float dx, float dy)
        {
            var (x, y) = ZoneCollision.Move(zone, animal.WorldX, animal.WorldY, dx, dy, colliders);
            (animal.WorldX, animal.WorldY) = InsidePen(x, y);
        }
    }

    /// <summary>The gate stands open, but none of them has ever tried it. They have it good in here.</summary>
    private static (float X, float Y) InsidePen(float x, float y)
    {
        const float margin = WorldGeometry.FootHalfWidth + 0.06f;
        var pen = SchoolGarden.Pen;
        return (Math.Clamp(x, pen.X + margin, pen.Right - margin),
            Math.Clamp(y, WorldGeometry.WorldYForFoot(pen.Y + WorldGeometry.FootDepth + 0.06f), WorldGeometry.WorldYForFoot(pen.Bottom - 0.08f)));
    }

    private static float Distance(PlayerState player, SchoolAnimal animal) => CombatSystem.Hypot(player.WorldX - animal.WorldX, player.WorldY - animal.WorldY);

    /// <summary>A number from 0 to 1 that looks random but is the same for the same animal and whim, so a replay goes the same way.</summary>
    private static float Chance(SchoolAnimal animal, int number, int question)
    {
        var h = unchecked((uint)(number * 73856093 ^ animal.Whims * 19349663 ^ question * 83492791));
        h = unchecked((h ^ (h >> 13)) * 1274126177u);
        return ((h ^ (h >> 16)) & 0xFFFF) / 65536f;
    }

    /// <summary>Makes a loaded pen whole: one of everybody on the roster, and nobody else.</summary>
    public static void Repair(GameState state)
    {
        var pen = state.Animals ??= new AnimalPenState();
        var saved = (pen.Animals ?? []).Where(a => a != null).ToLookup(a => a.Id);
        pen.Animals = [.. Roster.Select((spec, i) => saved[spec.Id].FirstOrDefault() ?? AtHome(spec, i))];
        foreach (var animal in pen.Animals)
        {
            animal.Happiness = Math.Clamp(animal.Happiness, 0, MaxHappiness);
            (animal.WorldX, animal.WorldY) = InsidePen(animal.WorldX, animal.WorldY);
        }
        pen.HayBales = Math.Clamp(pen.HayBales, 0, GardenShop.MostHay);
        (pen.EggsWaiting, pen.CloverWaiting) = (Math.Max(0, pen.EggsWaiting), Math.Max(0, pen.CloverWaiting));
    }
}
