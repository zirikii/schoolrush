namespace SchoolRush.Core;

/// <summary>Movement helpers shared by players, enemies, Danny and Mr. Pembrook.</summary>
public static class ActorMotion
{
    /// <summary>Walk-cycle frames per tile, so feet keep pace with the ground at any speed.</summary>
    public const float WalkFramesPerTile = 1.85f;
    private const float StillDistance = 0.004f;
    private const float KnockbackRest = 0.05f;

    /// <summary>
    /// Advances the four-frame walk cycle by distance actually covered. Returns 0 (standing) when the
    /// actor went nowhere, including when it is pushing against a wall.
    /// </summary>
    public static float AdvanceWalk(float phase, float fromX, float fromY, float toX, float toY)
    {
        var moved = CombatSystem.Hypot(toX - fromX, toY - fromY);
        if (moved < StillDistance) return 0f;
        // Renderers read 0 as standing, so a cycle that wraps exactly onto it is held just above.
        return Math.Max(0.02f, (phase + moved * WalkFramesPerTile) % 4f);
    }

    /// <summary>
    /// Slides a body along a decaying knockback. Distance comes from the integral of the decay rather than
    /// velocity * dt, so a shove covers the same ground at any step length.
    /// </summary>
    public static (float X, float Y, float Vx, float Vy) StepKnockback(
        ZoneDefinition zone,
        IReadOnlyList<WorldRect> colliders,
        float x,
        float y,
        float vx,
        float vy,
        float decayPerSec,
        float dt)
    {
        if (MathF.Abs(vx) <= KnockbackRest && MathF.Abs(vy) <= KnockbackRest) return (x, y, vx, vy);
        var keep = MathF.Exp(-decayPerSec * dt);
        var travel = (1f - keep) / decayPerSec;
        var (nx, ny) = ZoneCollision.Move(zone, x, y, vx * travel, vy * travel, colliders);
        return (nx, ny, vx * keep, vy * keep);
    }

    public static Direction FacingFor(float dx, float dy) => MathF.Abs(dx) > MathF.Abs(dy)
        ? (dx > 0f ? Direction.E : Direction.W)
        : (dy > 0f ? Direction.S : Direction.N);
}
