namespace SchoolRush.Core;

public enum PropMount
{
    /// <summary>Stands on the floor and sorts with people by its depth anchor.</summary>
    Floor,
    /// <summary>Lies on the floor. Always drawn under people and never solid.</summary>
    Flat,
    /// <summary>Hangs on a wall tile. Drawn with the wall and never solid.</summary>
    Wall
}

/// <summary>
/// One sprite of a prop. Its bottom centre sits on the bottom centre of the footprint, moved by the
/// offset in pixels. Anchor is the depth line, in tiles below the footprint's top edge.
/// </summary>
public sealed record PropPart(PropSprite Sprite, float Anchor, int OffsetX = 0, int OffsetY = 0);

/// <summary>
/// Everything about a prop in one facing. Solids are relative to the footprint's top-left tile.
/// UseSide is the side people use it from, or null when any side works.
/// </summary>
public sealed record PropView(
    int TileW,
    int TileH,
    IReadOnlyList<WorldRect> Solids,
    IReadOnlyList<PropPart> Parts,
    Direction? UseSide);

public sealed record PropDefinition(
    PropKind Kind,
    PropMount Mount,
    bool FadesWhenBehind,
    IReadOnlyDictionary<Direction, PropView> Views)
{
    private static readonly Direction[] TurnOrder = [Direction.S, Direction.W, Direction.N, Direction.E];

    /// <summary>How it looks once it has been upgraded, from the second tier up. Most props never are.</summary>
    public IReadOnlyList<IReadOnlyDictionary<Direction, PropView>> HigherTiers { get; init; } = [];

    public bool CanTurn => Views.Count > 1;

    public bool Has(Direction facing) => Views.ContainsKey(facing);

    /// <summary>Falls back to the front view, so an unexpected facing in a save still loads.</summary>
    public PropView View(Direction facing, int tier = 1)
    {
        var views = tier <= 1 || HigherTiers.Count == 0 ? Views : HigherTiers[Math.Min(tier - 2, HigherTiers.Count - 1)];
        return views.TryGetValue(facing, out var view) ? view : views[Direction.S];
    }

    public Direction NextFacing(Direction current)
    {
        var start = Array.IndexOf(TurnOrder, current);
        for (var i = 1; i <= TurnOrder.Length; i++)
        {
            var next = TurnOrder[(start + i) % TurnOrder.Length];
            if (Has(next)) return next;
        }
        return Direction.S;
    }
}

/// <summary>
/// The single definition of every prop: footprint, solid boxes, depth and art for each facing.
/// Drawing, collision, depth sorting, interaction and the dorm editor all read it.
/// </summary>
public static partial class PropCatalog
{
    private const float Px = 1f / Constants.TileSize;

    /// <summary>Reaches 2 px past the legs, so nobody can wedge themselves between the back row and the wall.</summary>
    private static readonly WorldRect ChairSeat = new(8 * Px, 10 * Px, 16 * Px, 16 * Px);

    private static readonly IReadOnlyDictionary<PropKind, PropDefinition> Definitions =
        Enum.GetValues<PropKind>().ToDictionary(kind => kind, Build);

    public static PropDefinition Get(PropKind kind) => Definitions[kind];

    private static PropDefinition Build(PropKind kind) => kind switch
    {
        PropKind.Bed => Floor(kind, false,
            S(Deep(2, 2, 56, Art("bed_s"))),
            N(Deep(2, 2, 56, Art("bed_n"))),
            Sides(Deep(2, 2, 62, Art("bed_e")))),

        PropKind.StudyDesk => Desk(),

        PropKind.TeacherPodium => Floor(kind, false,
            S(Block(2, 1, 60, 8, Art("teacher_desk_s"), Direction.S)),
            N(Block(2, 1, 58, 8, Art("teacher_desk_n"), Direction.N)),
            Sides(Deep(1, 2, 28, Art("teacher_desk_e"), Direction.E))),

        // Facing is the way the student looks, so the open tray shows when facing north.
        PropKind.HomeroomDesk => Floor(kind, false,
            S(Block(1, 1, 28, 10, Art("school_desk_s"))),
            N(Block(1, 1, 28, 10, Art("school_desk_n"))),
            Sides(Block(1, 1, 22, 8, Art("school_desk_e")))),

        // Pulled in towards the desk. A sitter's feet fall between the two anchors, so the chair back
        // covers someone facing away and sits behind someone facing any other way. The seat is solid to walkers;
        // whoever sits on it is placed there and never walks through it.
        PropKind.HomeroomChair => Floor(kind, false,
            S(new PropView(1, 1, [ChairSeat], [new(PropSprites.Chair(Direction.S), 0.55f, 0, -8)], null)),
            N(new PropView(1, 1, [ChairSeat], [new(PropSprites.Chair(Direction.N), 0.76f, 0, -8)], null)),
            [(Direction.E, new PropView(1, 1, [ChairSeat], [new(PropSprites.Chair(Direction.E), 0.55f, 0, -8)], null)),
             (Direction.W, new PropView(1, 1, [ChairSeat], [new(PropSprites.Chair(Direction.W), 0.55f, 0, -8)], null))]),

        PropKind.Wardrobe => Floor(kind, true,
            S(Block(2, 1, 48, 8, Art("wardrobe_s"), Direction.S)),
            Sides(Deep(1, 2, 28, Art("wardrobe_e"), Direction.E))),

        PropKind.SecretStash => Floor(kind, false,
            S(Block(2, 1, 42, 10, Art("trunk_s"), Direction.S)),
            N(Block(2, 1, 42, 10, Art("trunk_n"), Direction.N)),
            Sides(Deep(1, 2, 24, Art("trunk_e"), Direction.E))),

        PropKind.PunchingBag => Bag(),

        PropKind.DormLamp => Floor(kind, false, S(Block(1, 1, 16, 18, Art("lamp")))),

        PropKind.DormRug => Flat(kind,
            S(Laid(2, 2, Art("rug_s"), -1)),
            [(Direction.E, Laid(2, 2, Art("rug_e"), -1))]),

        PropKind.SparringMat => Flat(kind,
            S(Laid(2, 1, Art("sparring_mat_s"), 3)),
            [(Direction.E, Laid(1, 2, Art("sparring_mat_e"), -1))]),

        PropKind.ClueCorkboard => Wall(kind, Hung(2, 1, Art("corkboard_s"), -6), HungSide(2, Art("corkboard_e"), -8)),
        PropKind.DormPoster => Wall(kind, Hung(1, 1, Art("poster_s"), -10), HungSide(1, Art("poster_e"), -8)),
        PropKind.ClubSignboard or PropKind.NoticeBoard =>
            Wall(kind, Hung(2, 1, PropSprites.Act1["club_signboard"], -6), HungSide(2, Art("notice_board_e"), -8)),
        PropKind.RedChalkGraffiti =>
            Wall(kind, Hung(2, 1, PropSprites.Act1["red_chalk_banner"], -6), HungSide(2, Art("banner_e"), -12)),
        PropKind.JanitorCloset or PropKind.SideDoor =>
            Wall(kind, Hung(1, 1, Art("door_s"), 0), HungSide(2, Art("door_e"), 0)),
        PropKind.LookoutRail => Wall(kind, Hung(3, 1, Art("fence_s"), 0), HungSide(3, Art("fence_e"), 0)),

        PropKind.MopBucket => Floor(kind, false, S(Block(1, 1, 20, 18, PropSprites.Act1["mop_bucket"]))),

        PropKind.TrophyCase => Floor(kind, false,
            S(Block(2, 1, 52, 8, Art("trophy_case_s"), Direction.S)),
            Sides(Deep(1, 2, 28, Art("trophy_case_e"), Direction.E))),

        // Two lockers. From the side each keeps its own depth, and both back onto the wall behind them.
        PropKind.StudentLockers => Floor(kind, true,
            S(new PropView(2, 1, [Centred(2, 1, 60, 8)],
                [new(Art("locker_s"), 1, -15), new(Art("locker_s"), 1, 15)], Direction.S)),
            Sides(new PropView(1, 2, [new WorldRect(0, 0, 24 * Px, 2)],
                [new(Art("locker_e"), 1, -4, -32), new(Art("locker_e"), 2, -4)], Direction.E))),

        PropKind.VendingStash => Floor(kind, true,
            S(Block(2, 1, 44, 8, Art("vending_s"), Direction.S)),
            Sides(Deep(1, 2, 26, Art("vending_e"), Direction.E))),

        PropKind.FlowerPlanter => Floor(kind, false, S(Block(1, 1, 18, 14, PropSprites.Planter))),

        PropKind.WillowTree => Floor(kind, true, S(Block(2, 1, 32, 14, PropSprites.Act1["willow_tree"]))),

        PropKind.TrainingBench => Floor(kind, false,
            S(Block(3, 1, 78, 8, PropSprites.Act1["bleachers_stash"], Direction.S)),
            N(Block(3, 1, 80, 8, Art("bleachers_n"))),
            Sides(Deep(1, 3, 32, Art("bleachers_e"), Direction.E))),

        PropKind.FairgroundArch => Floor(kind, false,
            S(new PropView(4, 1,
                [new WorldRect(1 * Px, 14 * Px, 22 * Px, 18 * Px), new WorldRect(105 * Px, 14 * Px, 22 * Px, 18 * Px)],
                [new(Art("fair_arch_s"), 1)], null)),
            [(Direction.E, new PropView(1, 4,
                [new WorldRect(8 * Px, 14 * Px, 16 * Px, 18 * Px), new WorldRect(8 * Px, 110 * Px, 16 * Px, 18 * Px)],
                [new(Art("fair_arch_e"), 1, 11, -96), new(Art("fair_arch_e"), 4, 11)], null))]),

        PropKind.ShedGate => Floor(kind, false,
            S(Block(2, 1, 62, 8, Art("shed_gate_s"))),
            Sides(Deep(1, 2, 18, Art("shed_gate_e")))),

        PropKind.WaterTower => Floor(kind, true, S(Deep(3, 2, 80, PropSprites.WaterTower))),

        PropKind.AirVent => Floor(kind, false,
            S(Block(2, 1, 44, 8, Art("air_vent_s"), Direction.S)),
            Sides(Deep(1, 2, 28, Art("air_vent_e"), Direction.E))),

        PropKind.BoilerConsole => Floor(kind, true, S(Deep(2, 2, 54, PropSprites.Act1["boiler_furnace"], Direction.S))),

        PropKind.BadgeLockbox => Floor(kind, false,
            S(Block(2, 1, 38, 10, Art("lockbox_s"), Direction.S)),
            Sides(Deep(1, 2, 26, Art("lockbox_e"), Direction.E))),

        PropKind.CrateBarricade => Floor(kind, false, S(Block(2, 1, 42, 8, PropSprites.Act1["wooden_crates"]))),

        PropKind.CottonCandyStall => Floor(kind, true, S(Deep(3, 2, 80, PropSprites.Act1["fair_booth_tent"]))),

        PropKind.FunhouseMirror => Floor(kind, true,
            S(Block(2, 1, 44, 10, Art("funhouse_mirror_s"))),
            Sides(Deep(1, 2, 24, Art("funhouse_mirror_e")))),

        // The bullseye hangs over open ground on the right, so only the tank itself is solid.
        PropKind.DunkTank => Floor(kind, false,
            S(new PropView(2, 1, [new WorldRect(1 * Px, 6 * Px, 50 * Px, 26 * Px)], [new(Art("dunk_tank_s"), 1)], null))),

        PropKind.ConfettiCannon => Floor(kind, false,
            S(Block(2, 1, 44, 10, Art("confetti_cannon_s"))),
            N(Block(2, 1, 36, 10, Art("confetti_cannon_n"))),
            Sides(Block(2, 1, 50, 10, Art("confetti_cannon_e")))),

        _ => BuildGardenProp(kind) ?? BuildMusicProp(kind) ?? BuildCozyProp(kind) ?? BuildKeepsake(kind) ?? throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    private static PropSprite Art(string view) => PropSprites.Facings[view];

    private static PropDefinition Floor(PropKind kind, bool fades, params IEnumerable<(Direction, PropView)>[] views) =>
        Define(kind, PropMount.Floor, fades, views);

    private static PropDefinition Flat(PropKind kind, params IEnumerable<(Direction, PropView)>[] views) =>
        Define(kind, PropMount.Flat, false, views);

    private static PropDefinition Wall(PropKind kind, PropView front, PropView east) =>
        Define(kind, PropMount.Wall, false, [S(front), Sides(east)]);

    private static PropDefinition Define(PropKind kind, PropMount mount, bool fades, IEnumerable<(Direction Facing, PropView View)>[] views) =>
        new(kind, mount, fades, views.SelectMany(v => v).ToDictionary(v => v.Facing, v => v.View));

    private static (Direction, PropView)[] S(PropView view) => [(Direction.S, view)];

    private static (Direction, PropView)[] N(PropView view) => [(Direction.N, view)];

    private static (Direction, PropView)[] Sides(PropView east) => [(Direction.E, east), (Direction.W, Flip(east))];

    /// <summary>A solid prop with one sprite and one centred box that reaches the footprint's bottom edge.</summary>
    private static PropView Block(int w, int h, int solidPx, int topPx, PropSprite sprite, Direction? useSide = null) =>
        new(w, h, [Centred(w, h, solidPx, topPx)], [new(sprite, h)], useSide);

    /// <summary>
    /// A solid prop two or more tiles deep. Its box starts where the art starts, or at the footprint's top
    /// edge when the art rises above that, so nobody can step onto the far end of it.
    /// </summary>
    private static PropView Deep(int w, int h, int solidPx, PropSprite sprite, Direction? useSide = null) =>
        Block(w, h, solidPx, Math.Max(0, h * Constants.TileSize - sprite.H), sprite, useSide);

    private static WorldRect Centred(int w, int h, int solidPx, int topPx) =>
        new((w * Constants.TileSize - solidPx) * 0.5f * Px, topPx * Px, solidPx * Px, h - topPx * Px);

    private static PropView Laid(int w, int h, PropSprite sprite, int offsetY) => new(w, h, [], [new(sprite, 0, 0, offsetY)], null);

    private static PropView Hung(int w, int h, PropSprite sprite, int offsetY) =>
        new(w, h, [], [new(sprite, h, 0, offsetY)], Direction.S);

    /// <summary>Seen edge-on, with its back against the room-side edge of a west wall tile.</summary>
    private static PropView HungSide(int h, PropSprite sprite, int offsetY) =>
        new(1, h, [], [new(sprite, h, Constants.TileSize / 2 + 3 - sprite.W / 2, offsetY)], Direction.E);

    private static PropView Flip(PropView east) => east with
    {
        Solids = east.Solids.Select(s => s with { X = east.TileW - s.Right }).ToList(),
        Parts = east.Parts.Select(p => p with { Sprite = p.Sprite with { Mirrored = !p.Sprite.Mirrored }, OffsetX = -p.OffsetX }).ToList(),
        UseSide = east.UseSide == Direction.E ? Direction.W : east.UseSide
    };
}
