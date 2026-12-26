namespace SchoolRush.Core;

public enum DormAction
{
    Place,
    Move,
    Turn,
    Remove,
    FlipCorkboard,
    ToggleStash,
    Inspect,
    OpenEditor,
    CloseEditor
}

/// <summary>One dorm editor step. A co-op guest sends these to the host, which checks and applies them.</summary>
public sealed class DormRequest
{
    public DormAction Action { get; set; }
    public string? PlacementId { get; set; }
    public PropKind Kind { get; set; }
    public int TileX { get; set; }
    public int TileY { get; set; }
    public Direction Facing { get; set; } = Direction.S;
}

/// <summary>Arranging Dorm Room 204: placing, moving, turning and removing furniture.</summary>
public static partial class DormCustomization
{
    private const string StarterPrefix = "starter_";
    private const string FixedPrefix = "dorm_";

    /// <summary>North wall tiles taken by the window and the bell.</summary>
    private static readonly int[] CoveredWallTiles = [6, 7, 10];

    private static readonly WorldRect DoorClearance = new(12, 4, 3, 4);
    private static readonly WorldRect EntryClearance = new(4, 5, 2, 2);

    private static ZoneDefinition Dorm => WillowCreekWorld.GetZone(ZoneId.DormRoom);

    /// <summary>Furniture the room comes with. It can be moved and turned, but not removed.</summary>
    public static bool IsStarter(DormPlacement placement) => placement.Id.StartsWith(StarterPrefix, StringComparison.Ordinal);

    public static List<DormPlacement> CreateStarterDecor() =>
        Dorm.Props.Where(p => p.Kind != PropKind.SideDoor).Select(StarterFor).ToList();

    private static string StarterId(ZoneProp prop) => StarterPrefix + prop.Id[FixedPrefix.Length..];

    /// <summary>The saved placement behind a dorm prop.</summary>
    public static string PlacementIdOf(ZoneProp prop) =>
        prop.Id.StartsWith(FixedPrefix, StringComparison.Ordinal) ? StarterId(prop) : prop.Id;

    private static DormPlacement StarterFor(ZoneProp prop) => new()
    {
        Id = StarterId(prop),
        Kind = prop.Kind,
        TileX = prop.TileX,
        TileY = prop.TileY,
        Facing = prop.Facing
    };

    /// <summary>Every dorm prop where the player has put it.</summary>
    public static IReadOnlyList<ZoneProp> ArrangedProps(GameState state) => Arrange(state, state.DormDecor);

    private static List<ZoneProp> Arrange(GameState state, IReadOnlyList<DormPlacement> decor)
    {
        var props = new List<ZoneProp>();
        foreach (var plain in Dorm.Props)
        {
            var prop = AsUpgraded(state, plain);
            var id = StarterId(prop);
            var placed = decor.FirstOrDefault(d => d.Id == id);
            props.Add(placed == null ? prop : prop.MovedTo(placed.TileX, placed.TileY, placed.Facing));
        }
        props.AddRange(decor.Where(d => !IsStarter(d)).Select(ToProp));
        return props;
    }

    /// <summary>The desk and the bag the room came with, as good as they have been made.</summary>
    private static ZoneProp AsUpgraded(GameState state, ZoneProp prop) => prop.Kind switch
    {
        PropKind.StudyDesk => prop with { Tier = state.Dorm.StudyDeskTier, Label = DeskName(state.Dorm.StudyDeskTier) },
        PropKind.PunchingBag => prop with { Tier = state.Dorm.PunchingBagTier, Label = BagName(state.Dorm.PunchingBagTier) },
        _ => prop
    };

    private static ZoneProp ToProp(DormPlacement placement) => new()
    {
        Id = placement.Id,
        Kind = placement.Kind,
        Label = LabelFor(placement.Kind),
        Hint = GetSpec(placement.Kind)?.BonusText ?? "",
        TileX = placement.TileX,
        TileY = placement.TileY,
        Facing = placement.Facing,
        Interactive = placement.Kind is PropKind.StudyDesk or PropKind.PunchingBag || DormKeepsakes.Of(placement.Kind) != null
    };

    public static ZoneProp PropFor(GameState state, DormPlacement placement) =>
        IsStarter(placement) ? Arrange(state, [placement]).First(p => StarterId(p) == placement.Id) : ToProp(placement);

    public static string LabelFor(PropKind kind) =>
        GetSpec(kind)?.Label ?? Dorm.Props.FirstOrDefault(p => p.Kind == kind)?.Label ?? kind.ToString();

    /// <summary>The placed item covering a tile. Anything standing on a rug is found before the rug.</summary>
    public static DormPlacement? PlacementAt(GameState state, int tileX, int tileY) =>
        state.DormDecor
            .Where(d => Footprint(d.Kind, d.TileX, d.TileY, d.Facing).Contains(tileX + 0.5f, tileY + 0.5f))
            .OrderBy(d => PropCatalog.Get(d.Kind).Mount == PropMount.Flat ? 1 : 0)
            .FirstOrDefault();

    /// <summary>Wall items face away from the wall they hang on. Everything else keeps the facing asked for.</summary>
    public static Direction FacingAt(PropKind kind, int tileX, Direction wanted)
    {
        var definition = PropCatalog.Get(kind);
        if (definition.Mount == PropMount.Wall)
            return tileX <= 0 ? Direction.E : tileX >= Dorm.Width - 1 ? Direction.W : Direction.S;
        return definition.Has(wanted) ? wanted : Direction.S;
    }

    public static bool CanPlaceAt(GameState state, PropKind kind, int tileX, int tileY, out string reason) =>
        CanPlaceAt(state, kind, tileX, tileY, Direction.S, null, out reason);

    /// <summary>Checks a spot for a new item, or for an existing one when <paramref name="movingId"/> names it.</summary>
    public static bool CanPlaceAt(GameState state, PropKind kind, int tileX, int tileY, Direction facing, string? movingId, out string reason)
    {
        var candidate = new DormPlacement { Id = movingId ?? "candidate", Kind = kind, TileX = tileX, TileY = tileY, Facing = FacingAt(kind, tileX, facing) };
        var others = state.DormDecor.Where(d => d.Id != movingId).ToList();
        reason = (movingId == null ? FindOwnershipProblem(state, kind) : null) ?? FindSpotProblem(candidate, others) ?? FindPeopleProblem(state, candidate) ?? FindAccessProblem(state, candidate, others) ?? "";
        return reason.Length == 0;
    }

    /// <summary>What school life earns has to be earned first, and there is one of each.</summary>
    private static string? FindOwnershipProblem(GameState state, PropKind kind) =>
        GetSpec(kind) is not { Earned: not null } spec ? null
        : !IsUnlocked(state, spec) ? $"Not yours yet: {spec.HowToEarn}."
        : state.DormDecor.Any(d => d.Kind == kind) ? "You only have one of those."
        : null;

    private static WorldRect Footprint(PropKind kind, int tileX, int tileY, Direction facing)
    {
        var view = PropCatalog.Get(kind).View(facing);
        return new WorldRect(tileX, tileY, view.TileW, view.TileH);
    }

    private static string? FindSpotProblem(DormPlacement item, IReadOnlyList<DormPlacement> others)
    {
        var definition = PropCatalog.Get(item.Kind);
        var rect = Footprint(item.Kind, item.TileX, item.TileY, item.Facing);
        if (definition.Mount == PropMount.Wall)
        {
            if (!IsOnWall(item.Facing, rect)) return "Hang this on a wall.";
            if (item.Facing == Direction.S && CoveredWallTiles.Any(x => rect.Contains(x + 0.5f, 1.5f)))
                return "Something already hangs on that part of the wall.";
            if (item.Facing == Direction.W && rect.Y < DoorClearance.Bottom && rect.Bottom > DoorClearance.Y)
                return "Keep the hallway doorway clear.";
        }
        else
        {
            if (rect.X < 2 || rect.Y < 2 || rect.Right > Dorm.Width - 2 || rect.Bottom > Dorm.Height - 2)
                return "Leave a tile free along the walls.";
            if (rect.Intersects(DoorClearance)) return "Keep the hallway doorway clear.";
            if (definition.Mount == PropMount.Floor && rect.Intersects(EntryClearance)) return "Cannot block the dorm entry spot.";
        }

        foreach (var other in others)
        {
            // Furniture may stand on a rug, but two rugs may not overlap.
            if ((PropCatalog.Get(other.Kind).Mount == PropMount.Flat) != (definition.Mount == PropMount.Flat)) continue;
            if (rect.Intersects(Footprint(other.Kind, other.TileX, other.TileY, other.Facing)))
                return $"Overlaps {LabelFor(other.Kind)}.";
        }
        return null;
    }

    private static bool IsOnWall(Direction facing, WorldRect rect) => facing switch
    {
        Direction.S => rect.Y == 1 && rect.X >= 1 && rect.Right <= Dorm.Width - 1,
        Direction.E => rect.X == 0 && rect.Y >= 2 && rect.Bottom <= Dorm.Height - 1,
        Direction.W => rect.X == Dorm.Width - 1 && rect.Y >= 2 && rect.Bottom <= Dorm.Height - 1,
        Direction.N => false,
        _ => throw new ArgumentOutOfRangeException(nameof(facing), facing, null)
    };

    private static List<(float X, float Y)> PeopleInDorm(GameState state)
    {
        var people = state.Players.Where(p => p.Zone == ZoneId.DormRoom).Select(p => (p.WorldX, p.WorldY)).ToList();
        people.AddRange(state.Npcs.Where(n => n.Zone == ZoneId.DormRoom).Select(n => (n.WorldX, n.WorldY)));
        if (state.Sidekick is { Recruited: true, Following: true, Zone: ZoneId.DormRoom }) people.Add((state.Sidekick.WorldX, state.Sidekick.WorldY));
        return people;
    }

    private static string? FindPeopleProblem(GameState state, DormPlacement item)
    {
        var solids = PropFor(state, item).Colliders.ToList();
        return PeopleInDorm(state).Any(p => solids.Any(s => s.Intersects(WorldGeometry.FootBox(p.X, p.Y))))
            ? "Someone is standing there."
            : null;
    }

    /// <summary>
    /// Refuses a layout that shuts anyone in, or that leaves the door, the bed or anything usable with no
    /// free spot to use it from.
    /// </summary>
    private static string? FindAccessProblem(GameState state, DormPlacement item, IReadOnlyList<DormPlacement> others)
    {
        var props = Arrange(state, [.. others, item]);
        var colliders = props.SelectMany(p => p.Colliders).ToList();
        var grid = ZoneCollision.NavGrid(Dorm, colliders);
        var door = Dorm.Portals[0];
        var reach = ZoneCollision.Distances(Dorm, grid, (door.TileX, door.TileY));

        if (reach[(int)Dorm.DefaultSpawnX, (int)WorldGeometry.FootY(Dorm.DefaultSpawnY)] < 0) return "That would cut off the doorway.";
        if (PeopleInDorm(state).Any(p => !CanWalkOut(grid, reach, p.X, p.Y))) return "That would shut someone in.";

        foreach (var prop in props)
        {
            if (prop.Interactive && !CanBeUsed(prop, reach)) return $"That would block the {prop.Label}.";
        }
        return null;
    }

    private static bool CanWalkOut(bool[,] grid, int[,] reach, float worldX, float worldY)
    {
        var (x, y) = ZoneCollision.FootTile(Dorm, worldX, worldY);
        if (grid[x, y]) return reach[x, y] >= 0;
        // Squeezed beside furniture, off the walking grid: a free tile next to them has to lead out.
        return reach[x - 1, y] >= 0 || reach[x + 1, y] >= 0 || reach[x, y - 1] >= 0 || reach[x, y + 1] >= 0;
    }

    /// <summary>True when feet can get to a tile within reach of the prop, on the side it is used from.</summary>
    public static bool CanBeUsed(ZoneProp prop, int[,] reach)
    {
        for (var y = 0; y < reach.GetLength(1); y++)
        {
            for (var x = 0; x < reach.GetLength(0); x++)
            {
                if (reach[x, y] < 0 || !IsOnUseSide(prop, x, y)) continue;
                var dx = x + 0.5f - prop.CenterX;
                var dy = WorldGeometry.WorldYForFoot(y + 0.5f) - prop.CenterY;
                if (dx * dx + dy * dy <= Constants.InteractRadius * Constants.InteractRadius) return true;
            }
        }
        return false;
    }

    private static bool IsOnUseSide(ZoneProp prop, int x, int y) => prop.View.UseSide switch
    {
        null => true,
        Direction.S => y >= prop.TileY + prop.TileH,
        Direction.N => y < prop.TileY,
        Direction.E => x >= prop.TileX + prop.TileW,
        Direction.W => x < prop.TileX,
        _ => throw new ArgumentOutOfRangeException(nameof(prop), prop.View.UseSide, null)
    };

    public static bool TryPlaceItem(
        GameState state,
        PropKind kind,
        int tileX,
        int tileY,
        out string message,
        List<SimSoundEvent>? events = null,
        Direction facing = Direction.S)
    {
        if (GetSpec(kind) == null)
        {
            message = $"{LabelFor(kind)} is not a placeable item.";
            return Report(state, message, false, events);
        }
        if (!CanPlaceAt(state, kind, tileX, tileY, facing, null, out message)) return Report(state, message, false, events);

        var serial = 0;
        while (state.DormDecor.Any(d => d.Id == PlacementId(kind, serial))) serial++;
        state.DormDecor.Add(new DormPlacement
        {
            Id = PlacementId(kind, serial),
            Kind = kind,
            TileX = tileX,
            TileY = tileY,
            Facing = FacingAt(kind, tileX, facing)
        });
        message = $"Placed {LabelFor(kind)}! Cozy rating: {ComputeCozyRating(state)}.";
        return Report(state, message, true, events);
    }

    private static string PlacementId(PropKind kind, int serial) => $"custom_{kind.ToString().ToLowerInvariant()}_{serial}";

    public static bool TryMovePlacement(
        GameState state,
        string placementId,
        int tileX,
        int tileY,
        Direction facing,
        out string message,
        List<SimSoundEvent>? events = null)
    {
        var item = state.DormDecor.FirstOrDefault(d => d.Id == placementId);
        if (item == null)
        {
            message = "That item is no longer there.";
            return Report(state, message, false, events);
        }
        if (!CanPlaceAt(state, item.Kind, tileX, tileY, facing, placementId, out message)) return Report(state, message, false, events);

        item.TileX = tileX;
        item.TileY = tileY;
        item.Facing = FacingAt(item.Kind, tileX, facing);
        message = $"Moved {LabelFor(item.Kind)}.";
        return Report(state, message, true, events);
    }

    /// <summary>Turns an item where it stands, to the next facing that fits.</summary>
    public static bool TryTurnPlacement(GameState state, string placementId, out string message, List<SimSoundEvent>? events = null)
    {
        var item = state.DormDecor.FirstOrDefault(d => d.Id == placementId);
        if (item == null)
        {
            message = "That item is no longer there.";
            return Report(state, message, false, events);
        }
        var definition = PropCatalog.Get(item.Kind);
        if (definition.Mount == PropMount.Wall)
        {
            message = "Wall items face the room. Move it to another wall instead.";
            return Report(state, message, false, events);
        }
        if (!definition.CanTurn)
        {
            message = $"{LabelFor(item.Kind)} looks the same from every side.";
            return Report(state, message, false, events);
        }

        string? firstProblem = null;
        for (var next = definition.NextFacing(item.Facing); next != item.Facing; next = definition.NextFacing(next))
        {
            if (CanPlaceAt(state, item.Kind, item.TileX, item.TileY, next, placementId, out var problem))
            {
                item.Facing = next;
                message = $"Turned {LabelFor(item.Kind)}.";
                return Report(state, message, true, events);
            }
            firstProblem ??= problem;
        }
        message = firstProblem ?? "No room to turn it here.";
        return Report(state, message, false, events);
    }

    public static bool RemovePlacement(GameState state, string placementId) =>
        state.DormDecor.RemoveAll(d => d.Id == placementId && !IsStarter(d)) > 0;

    /// <summary>
    /// Runs one editor step for a player. The host calls this for guest requests too, so every check here
    /// is made against the host's own room.
    /// </summary>
    public static void Apply(GameState state, int playerId, DormRequest request, List<SimSoundEvent>? events = null)
    {
        if (request.Action == DormAction.CloseEditor)
        {
            if (SchoolLifeSystems.GetSession(state, playerId) is { Kind: ActivityKind.DormEditor }) SchoolLifeSystems.CloseSession(state, playerId);
            return;
        }
        if (state.Players.FirstOrDefault(p => p.PlayerId == playerId) is not { Zone: ZoneId.DormRoom }) return;

        var id = request.PlacementId ?? "";
        switch (request.Action)
        {
            case DormAction.Place:
                TryPlaceItem(state, request.Kind, request.TileX, request.TileY, out _, events, request.Facing);
                break;
            case DormAction.Move:
                TryMovePlacement(state, id, request.TileX, request.TileY, request.Facing, out _, events);
                break;
            case DormAction.Turn:
                TryTurnPlacement(state, id, out _, events);
                break;
            case DormAction.Remove:
                var item = state.DormDecor.FirstOrDefault(d => d.Id == id);
                if (item == null) break;
                var removed = RemovePlacement(state, id);
                Report(state, removed ? $"Packed away {LabelFor(item.Kind)}." : $"{LabelFor(item.Kind)} came with the room. Move it instead.", removed, events);
                break;
            case DormAction.FlipCorkboard:
                ToggleCorkboardDisguise(state, playerId, events);
                break;
            case DormAction.ToggleStash:
                ToggleSecretStash(state, playerId, events);
                break;
            case DormAction.Inspect:
                RunSurpriseInspection(state, playerId, attemptCharmTalk: true, events);
                break;
            case DormAction.OpenEditor:
                SchoolLifeSystems.OpenDormEditor(state, playerId);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(request), request.Action, null);
        }
    }

    private static bool Report(GameState state, string message, bool ok, List<SimSoundEvent>? events)
    {
        state.ToastMessage = message;
        state.ToastTimer = 3f;
        events?.Add(ok ? SimSoundEvent.FurniturePlaced : SimSoundEvent.Error);
        return ok;
    }

    /// <summary>
    /// Brings an older room up to date: every built-in piece becomes a real placement, and anything that no
    /// longer fits moves to the nearest free spot. Only an extra item with no free spot left is packed away.
    /// </summary>
    public static void RefitPlacements(GameState state)
    {
        var saved = state.DormDecor;
        state.DormDecor = CreateStarterDecor();
        foreach (var item in saved)
        {
            if (IsStarter(item) || GetSpec(item.Kind) == null) continue;
            if (NearestSpot(state, item) is not { } spot) continue;
            item.TileX = spot.X;
            item.TileY = spot.Y;
            item.Facing = spot.Facing;
            state.DormDecor.Add(item);
        }
    }

    private static (int X, int Y, Direction Facing)? NearestSpot(GameState state, DormPlacement item)
    {
        var facings = new[] { item.Facing }.Concat(PropCatalog.Get(item.Kind).Views.Keys).Distinct().ToArray();
        var tiles =
            from y in Enumerable.Range(1, Dorm.Height - 1)
            from x in Enumerable.Range(0, Dorm.Width)
            orderby (x - item.TileX) * (x - item.TileX) + (y - item.TileY) * (y - item.TileY)
            select (X: x, Y: y);
        foreach (var (x, y) in tiles)
        {
            foreach (var facing in facings)
            {
                if (CanPlaceAt(state, item.Kind, x, y, facing, item.Id, out _)) return (x, y, FacingAt(item.Kind, x, facing));
            }
        }
        return null;
    }
}
