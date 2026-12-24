namespace SchoolRush.Core;

/// <summary>
/// Zone-scoped footprint collision and grid BFS pathfinding on the 32px grid.
/// </summary>
public static class ZoneCollision
{
    public static List<WorldRect> GetColliders(ZoneDefinition zone, GameState? state = null)
    {
        var list = new List<WorldRect>();
        foreach (var prop in zone.Props)
        {
            if (!prop.Solid) continue;
            if (prop.UnlocksOnFlag != null && state != null && state.WorldFlags.Contains(prop.UnlocksOnFlag))
                continue;
            list.Add(prop.Collider);
        }
        if (zone.Id == ZoneId.DormRoom && state != null)
        {
            list.AddRange(DormCustomization.GetCustomDormColliders(state));
        }
        return list;
    }

    public static bool IsWalkableTile(ZoneDefinition zone, int tx, int ty)
    {
        if (tx < 0 || ty < 0 || tx >= zone.Width || ty >= zone.Height) return false;
        return !WillowCreekWorld.IsWallTile(zone.TileAt(tx, ty));
    }

    public static bool Blocked(ZoneDefinition zone, WorldRect box, IReadOnlyList<WorldRect> colliders)
    {
        var x0 = (int)MathF.Floor(box.X);
        var x1 = (int)MathF.Floor(box.Right - 0.0001f);
        var y0 = (int)MathF.Floor(box.Y);
        var y1 = (int)MathF.Floor(box.Bottom - 0.0001f);
        for (var ty = y0; ty <= y1; ty++)
        {
            for (var tx = x0; tx <= x1; tx++)
            {
                if (!IsWalkableTile(zone, tx, ty)) return true;
            }
        }
        for (var i = 0; i < colliders.Count; i++)
        {
            if (box.Intersects(colliders[i])) return true;
        }
        return false;
    }

    public static bool FeetBlocked(ZoneDefinition zone, float worldX, float worldY, IReadOnlyList<WorldRect> colliders) =>
        Blocked(zone, WorldGeometry.FootBox(worldX, worldY), colliders);

    public static (float X, float Y) Move(
        ZoneDefinition zone,
        float x,
        float y,
        float dx,
        float dy,
        IReadOnlyList<WorldRect> colliders)
    {
        var steps = Math.Max(1, (int)MathF.Ceiling(Math.Max(Math.Abs(dx), Math.Abs(dy)) / 0.1f));
        var sx = dx / steps;
        var sy = dy / steps;
        for (var i = 0; i < steps; i++)
        {
            if (sx != 0)
            {
                if (!FeetBlocked(zone, x + sx, y, colliders)) x += sx;
                else
                {
                    var lo = 0f;
                    var hi = sx;
                    for (var k = 0; k < 5; k++)
                    {
                        var mid = (lo + hi) * 0.5f;
                        if (FeetBlocked(zone, x + mid, y, colliders)) hi = mid;
                        else lo = mid;
                    }
                    x += lo;
                    sx = 0;
                }
            }
            if (sy != 0)
            {
                if (!FeetBlocked(zone, x, y + sy, colliders)) y += sy;
                else
                {
                    var lo = 0f;
                    var hi = sy;
                    for (var k = 0; k < 5; k++)
                    {
                        var mid = (lo + hi) * 0.5f;
                        if (FeetBlocked(zone, x, y + mid, colliders)) hi = mid;
                        else lo = mid;
                    }
                    y += lo;
                    sy = 0;
                }
            }
        }
        return (x, y);
    }

    public static (float X, float Y) NearestFree(
        ZoneDefinition zone,
        float x,
        float y,
        IReadOnlyList<WorldRect> colliders)
    {
        if (!FeetBlocked(zone, x, y, colliders)) return (x, y);
        for (var r = 1; r <= 24; r++)
        {
            var d = r * 0.15f;
            for (var a = 0; a < 16; a++)
            {
                var rad = a * MathF.PI / 8f;
                var nx = x + MathF.Cos(rad) * d;
                var ny = y + MathF.Sin(rad) * d;
                if (!FeetBlocked(zone, nx, ny, colliders)) return (nx, ny);
            }
        }
        return (zone.DefaultSpawnX, zone.DefaultSpawnY);
    }

    public static (int X, int Y) FootTile(ZoneDefinition zone, float worldX, float worldY) =>
        (Math.Clamp((int)MathF.Floor(worldX), 0, zone.Width - 1),
         Math.Clamp((int)MathF.Floor(WorldGeometry.FootY(worldY)), 0, zone.Height - 1));

    public static bool[,] NavGrid(ZoneDefinition zone, IReadOnlyList<WorldRect> colliders)
    {
        var grid = new bool[zone.Width, zone.Height];
        for (var y = 0; y < zone.Height; y++)
        {
            for (var x = 0; x < zone.Width; x++)
            {
                grid[x, y] = !FeetBlocked(zone, x + 0.5f, WorldGeometry.WorldYForFoot(y + 0.5f), colliders);
            }
        }
        return grid;
    }

    public static (float X, float Y) NextWaypoint(
        ZoneDefinition zone,
        bool[,] grid,
        float x,
        float y,
        float targetX,
        float targetY)
    {
        var from = FootTile(zone, x, y);
        var goal = FootTile(zone, targetX, targetY);
        if (from == goal) return (targetX, targetY);

        var dist = Distances(zone, grid, from);
        if (dist[goal.X, goal.Y] < 0)
        {
            var best = from;
            var bestScore = float.MaxValue;
            for (var ty = 0; ty < zone.Height; ty++)
            {
                for (var tx = 0; tx < zone.Width; tx++)
                {
                    if (dist[tx, ty] < 0) continue;
                    var dx = tx + 0.5f - targetX;
                    var dy = ty + 0.5f - WorldGeometry.FootY(targetY);
                    var score = dx * dx + dy * dy + dist[tx, ty] * 0.001f;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        best = (tx, ty);
                    }
                }
            }
            goal = best;
        }
        if (goal == from) return (targetX, targetY);

        var step = goal;
        while (dist[step.X, step.Y] > 1)
        {
            var cur = dist[step.X, step.Y];
            var moved = false;
            foreach (var (ox, oy) in Neighbours)
            {
                var nx = step.X + ox;
                var ny = step.Y + oy;
                if (nx < 0 || ny < 0 || nx >= zone.Width || ny >= zone.Height) continue;
                if (dist[nx, ny] == cur - 1)
                {
                    step = (nx, ny);
                    moved = true;
                    break;
                }
            }
            if (!moved) break;
        }
        if (step == FootTile(zone, targetX, targetY)) return (targetX, targetY);
        return (step.X + 0.5f, WorldGeometry.WorldYForFoot(step.Y + 0.5f));
    }

    private static int[,] Distances(ZoneDefinition zone, bool[,] grid, (int X, int Y) start)
    {
        var dist = new int[zone.Width, zone.Height];
        for (var y = 0; y < zone.Height; y++)
            for (var x = 0; x < zone.Width; x++)
                dist[x, y] = -1;

        var queue = new Queue<(int X, int Y)>();
        dist[start.X, start.Y] = 0;
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            var nextDist = dist[cur.X, cur.Y] + 1;
            foreach (var (ox, oy) in Neighbours)
            {
                var nx = cur.X + ox;
                var ny = cur.Y + oy;
                if (nx < 0 || ny < 0 || nx >= zone.Width || ny >= zone.Height) continue;
                if (!grid[nx, ny] || dist[nx, ny] >= 0) continue;
                dist[nx, ny] = nextDist;
                queue.Enqueue((nx, ny));
            }
        }
        return dist;
    }

    private static readonly (int X, int Y)[] Neighbours = [(0, -1), (0, 1), (-1, 0), (1, 0)];
}
