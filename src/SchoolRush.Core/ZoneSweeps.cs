namespace SchoolRush.Core;

/// <summary>
/// Straight-line questions about a zone's walls and solid props: can this body walk there,
/// how far does a charge get, and is there anything solid between two people.
/// Solids come only from <see cref="ZoneCollision"/>, so corrected prop boxes apply here too.
/// </summary>
public static class ZoneSweeps
{
    private const float Step = 0.1f;

    /// <summary>True when a foot box can slide in a straight line between two spots.</summary>
    public static bool CanWalkStraight(ZoneDefinition zone, float x0, float y0, float x1, float y1, IReadOnlyList<WorldRect> colliders)
    {
        var (x, y) = Cast(zone, x0, y0, x1, y1, colliders);
        return x == x1 && y == y1;
    }

    /// <summary>Furthest spot a body reaches in a straight line before its feet touch something solid.</summary>
    public static (float X, float Y) Cast(ZoneDefinition zone, float x0, float y0, float x1, float y1, IReadOnlyList<WorldRect> colliders)
    {
        var steps = Math.Max(1, (int)MathF.Ceiling(CombatSystem.Hypot(x1 - x0, y1 - y0) / Step));
        float x = x0, y = y0;
        for (var i = 1; i <= steps; i++)
        {
            var t = i / (float)steps;
            var nx = i == steps ? x1 : x0 + (x1 - x0) * t;
            var ny = i == steps ? y1 : y0 + (y1 - y0) * t;
            if (ZoneCollision.FeetBlocked(zone, nx, ny, colliders)) return (x, y);
            x = nx;
            y = ny;
        }
        return (x, y);
    }

    /// <summary>True when no wall or solid prop stands between two people, measured foot to foot.</summary>
    public static bool HasClearLine(ZoneDefinition zone, float x0, float y0, float x1, float y1, IReadOnlyList<WorldRect> colliders)
    {
        const float thickness = 0.04f;
        var fy0 = WorldGeometry.FootY(y0) - WorldGeometry.FootDepth * 0.5f;
        var fy1 = WorldGeometry.FootY(y1) - WorldGeometry.FootDepth * 0.5f;
        var steps = Math.Max(1, (int)MathF.Ceiling(CombatSystem.Hypot(x1 - x0, fy1 - fy0) / Step));
        for (var i = 1; i < steps; i++)
        {
            var t = i / (float)steps;
            var probe = new WorldRect(
                x0 + (x1 - x0) * t - thickness * 0.5f,
                fy0 + (fy1 - fy0) * t - thickness * 0.5f,
                thickness,
                thickness);
            if (ZoneCollision.Blocked(zone, probe, colliders)) return false;
        }
        return true;
    }
}
