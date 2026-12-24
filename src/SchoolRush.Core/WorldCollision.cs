namespace SchoolRush.Core;

public enum DecorKind { Plant, Easel, Locker }

/// <summary>Fixed set dressing that is not part of a classroom layout but still blocks feet.</summary>
public readonly record struct DecorPiece(DecorKind Kind, int X, int Y, int Variant);

/// <summary>
/// Footprint collision and grid pathing for everyone who walks: walls and
/// doorways come from the tile map, furniture and decor from their footprints.
/// </summary>
public static class WorldCollision
{
    private const float MaxStep = 0.1f;

    public static readonly (int X, int Y)[] LockerTiles =
    [
        (Constants.Hallway.MinX, 3), (Constants.Hallway.MaxX, 3),
        (Constants.Hallway.MinX, 9), (Constants.Hallway.MaxX, 9),
        (Constants.Hallway.MinX, 12), (Constants.Hallway.MaxX, 12),
        (Constants.Hallway.MinX, 15), (Constants.Hallway.MaxX, 15)
    ];

    /// <summary>Hallway plants stand against the walls between lockers so the middle lane stays open.</summary>
    public static readonly (int X, int Y)[] HallwayPlantTiles =
    [
        (Constants.Hallway.MinX, 10), (Constants.Hallway.MaxX, 10),
        (Constants.Hallway.MinX, 14), (Constants.Hallway.MaxX, 14)
    ];

    /// <summary>Floor tiles inside a classroom, the hallway, or a doorway.</summary>
    public static bool IsFloorTile(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Constants.WorldCols || y >= Constants.WorldRows) return false;
        foreach (var origin in Constants.RoomOrigins.Values)
        {
            if (x >= origin.X && x < origin.X + Constants.RoomCols && y >= origin.Y && y < origin.Y + Constants.RoomRows) return true;
        }
        var hall = Constants.Hallway;
        if (x >= hall.MinX && x <= hall.MaxX && y >= hall.MinY && y <= hall.MaxY) return true;
        foreach (var door in Constants.Doorways.Values)
        {
            if (x == door.WallX && y >= door.MinY && y <= door.MaxY) return true;
        }
        return false;
    }

    public static List<DecorPiece> Decor(GameState state)
    {
        var pieces = new List<DecorPiece>();
        for (var i = 0; i < LockerTiles.Length; i++) pieces.Add(new DecorPiece(DecorKind.Locker, LockerTiles[i].X, LockerTiles[i].Y, i % 4));
        foreach (var (x, y) in HallwayPlantTiles) pieces.Add(new DecorPiece(DecorKind.Plant, x, y, 0));
        foreach (var side in new[] { RoomSide.Left, RoomSide.Right })
        {
            var origin = Constants.RoomOrigins[side];
            var furniture = state.Classrooms[side].Furniture;
            bool Free(int lx, int ly) => !furniture.Any(f => f.X == lx && f.Y == ly);
            if (Free(0, 1)) pieces.Add(new DecorPiece(DecorKind.Plant, origin.X, origin.Y + 1, 0));
            if (Free(Constants.RoomCols - 1, Constants.RoomRows - 1))
                pieces.Add(new DecorPiece(DecorKind.Plant, origin.X + Constants.RoomCols - 1, origin.Y + Constants.RoomRows - 1, 0));
            if (Free(1, Constants.RoomRows - 2) && Free(2, Constants.RoomRows - 2))
                pieces.Add(new DecorPiece(DecorKind.Easel, origin.X + 1, origin.Y + Constants.RoomRows - 2, 0));
        }
        return pieces;
    }

    public static WorldRect DecorCollider(DecorPiece piece) => piece.Kind switch
    {
        DecorKind.Plant => WorldGeometry.FurnitureCollider(FurnitureType.Plant, Direction.S, piece.X, piece.Y),
        DecorKind.Locker => WorldGeometry.FurnitureCollider(FurnitureType.Bookshelf, Direction.S, piece.X, piece.Y),
        DecorKind.Easel => new WorldRect(piece.X, piece.Y + 0.5f, 2, 0.5f),
        _ => throw new ArgumentOutOfRangeException(nameof(piece), piece.Kind, null)
    };

    /// <summary>Every furniture and decor footprint in the world.</summary>
    public static List<WorldRect> Colliders(GameState state)
    {
        var list = new List<WorldRect>();
        foreach (var side in new[] { RoomSide.Left, RoomSide.Right })
        {
            foreach (var item in state.Classrooms[side].Furniture)
            {
                var w = Constants.LocalToWorld(side, item.X, item.Y);
                list.Add(WorldGeometry.FurnitureCollider(item.Type, item.Facing, w.X, w.Y));
            }
        }
        foreach (var piece in Decor(state)) list.Add(DecorCollider(piece));
        return list;
    }

    public static bool Blocked(WorldRect box, IReadOnlyList<WorldRect> colliders)
    {
        var x0 = (int)MathF.Floor(box.X);
        var x1 = (int)MathF.Floor(box.Right - 0.0001f);
        var y0 = (int)MathF.Floor(box.Y);
        var y1 = (int)MathF.Floor(box.Bottom - 0.0001f);
        for (var y = y0; y <= y1; y++)
            for (var x = x0; x <= x1; x++)
                if (!IsFloorTile(x, y)) return true;
        foreach (var c in colliders)
            if (c.Intersects(box)) return true;
        return false;
    }

    public static bool FeetBlocked(float worldX, float worldY, IReadOnlyList<WorldRect> colliders) =>
        Blocked(WorldGeometry.FootBox(worldX, worldY), colliders);

    /// <summary>
    /// Moves an actor's world point by (dx, dy), one axis at a time, stopping
    /// each axis at the first footprint it touches so actors slide along walls.
    /// </summary>
    public static (float X, float Y) Move(float x, float y, float dx, float dy, IReadOnlyList<WorldRect> colliders)
    {
        var steps = Math.Max(1, (int)MathF.Ceiling(MathF.Max(MathF.Abs(dx), MathF.Abs(dy)) / MaxStep));
        var sx = dx / steps;
        var sy = dy / steps;
        for (var i = 0; i < steps; i++)
        {
            x = Advance(x, y, sx, horizontal: true, colliders);
            y = Advance(x, y, sy, horizontal: false, colliders);
        }
        return (x, y);
    }

    private static float Advance(float x, float y, float delta, bool horizontal, IReadOnlyList<WorldRect> colliders)
    {
        if (delta == 0) return horizontal ? x : y;
        var start = horizontal ? x : y;
        bool Free(float v) => !(horizontal ? FeetBlocked(v, y, colliders) : FeetBlocked(x, v, colliders));
        if (Free(start + delta)) return start + delta;
        float lo = 0, hi = 1;
        for (var i = 0; i < 6; i++)
        {
            var mid = (lo + hi) / 2;
            if (Free(start + delta * mid)) lo = mid;
            else hi = mid;
        }
        return start + delta * lo;
    }

    /// <summary>The nearest point whose feet touch nothing, searching outward in rings.</summary>
    public static (float X, float Y) NearestFree(float x, float y, IReadOnlyList<WorldRect> colliders)
    {
        if (!FeetBlocked(x, y, colliders)) return (x, y);
        for (var r = 1; r <= 30; r++)
        {
            var radius = r * 0.1f;
            for (var a = 0; a < 16; a++)
            {
                var angle = a * MathF.PI / 8;
                var cx = x + MathF.Cos(angle) * radius;
                var cy = y + MathF.Sin(angle) * radius;
                if (!FeetBlocked(cx, cy, colliders)) return (cx, cy);
            }
        }
        return (x, y);
    }

    public static (int X, int Y) FootTile(float worldX, float worldY) =>
        ((int)MathF.Floor(worldX), (int)MathF.Floor(WorldGeometry.FootY(worldY) - WorldGeometry.FootDepth / 2));

    /// <summary>Walkable tiles: floor that no footprint overlaps.</summary>
    public static bool[,] NavGrid(IReadOnlyList<WorldRect> colliders)
    {
        var grid = new bool[Constants.WorldCols, Constants.WorldRows];
        for (var y = 0; y < Constants.WorldRows; y++)
        {
            for (var x = 0; x < Constants.WorldCols; x++)
            {
                if (!IsFloorTile(x, y)) continue;
                var cell = new WorldRect(x + 0.05f, y + 0.05f, 0.9f, 0.9f);
                grid[x, y] = !colliders.Any(c => c.Intersects(cell));
            }
        }
        return grid;
    }

    /// <summary>
    /// The next point to walk toward on the way to a target: the centre of
    /// the next tile on a shortest grid path, or the target itself once the
    /// actor stands in the target's tile. When the target's tile cannot be
    /// reached the actor heads for the reachable tile nearest to it.
    /// </summary>
    public static (float X, float Y) NextWaypoint(bool[,] grid, float worldX, float worldY, float targetX, float targetY)
    {
        var from = FootTile(worldX, worldY);
        var goal = FootTile(targetX, targetY);
        if (from == goal || !InGrid(from)) return (targetX, targetY);
        var dist = Distances(grid, from);
        if (!InGrid(goal) || dist[goal.X, goal.Y] < 0)
        {
            var bestScore = float.MaxValue;
            var fallback = from;
            for (var y = 0; y < Constants.WorldRows; y++)
            {
                for (var x = 0; x < Constants.WorldCols; x++)
                {
                    if (dist[x, y] < 0) continue;
                    var dx = x + 0.5f - targetX;
                    var dy = y + 0.5f - WorldGeometry.FootY(targetY);
                    var score = dx * dx + dy * dy + dist[x, y] * 0.001f;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        fallback = (x, y);
                    }
                }
            }
            if (fallback == from) return (targetX, targetY);
            goal = fallback;
        }
        var step = goal;
        while (dist[step.X, step.Y] > 1)
        {
            foreach (var (dx, dy) in Neighbors)
            {
                var n = (X: step.X + dx, Y: step.Y + dy);
                if (InGrid(n) && dist[n.X, n.Y] == dist[step.X, step.Y] - 1)
                {
                    step = n;
                    break;
                }
            }
        }
        if (step == FootTile(targetX, targetY)) return (targetX, targetY);
        return (step.X + 0.5f, WorldGeometry.WorldYForFoot(step.Y + 0.5f));
    }

    private static readonly (int Dx, int Dy)[] Neighbors = [(0, -1), (1, 0), (0, 1), (-1, 0)];

    private static bool InGrid((int X, int Y) t) => t.X >= 0 && t.Y >= 0 && t.X < Constants.WorldCols && t.Y < Constants.WorldRows;

    private static int[,] Distances(bool[,] grid, (int X, int Y) start)
    {
        var dist = new int[Constants.WorldCols, Constants.WorldRows];
        for (var y = 0; y < Constants.WorldRows; y++)
            for (var x = 0; x < Constants.WorldCols; x++)
                dist[x, y] = -1;
        var queue = new Queue<(int X, int Y)>();
        dist[start.X, start.Y] = 0;
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var c = queue.Dequeue();
            foreach (var (dx, dy) in Neighbors)
            {
                var n = (X: c.X + dx, Y: c.Y + dy);
                if (!InGrid(n) || !grid[n.X, n.Y] || dist[n.X, n.Y] >= 0) continue;
                dist[n.X, n.Y] = dist[c.X, c.Y] + 1;
                queue.Enqueue(n);
            }
        }
        return dist;
    }
}
