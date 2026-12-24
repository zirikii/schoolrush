namespace SchoolRush.Core;

public enum StrikeShapeKind
{
    /// <summary>A slice in front of the attacker.</summary>
    Arc,
    Circle,
    /// <summary>A straight strip with round ends, swept by a charging body.</summary>
    Lane
}

/// <summary>
/// The area one attack covers. The simulation asks <see cref="Contains"/> to decide a hit and the
/// renderer asks the same method which ground to paint, so a warning cannot disagree with the hit.
/// </summary>
public readonly record struct StrikeShape(
    StrikeShapeKind Kind,
    float X,
    float Y,
    float DirX,
    float DirY,
    float Reach,
    float HalfAngle = 0f,
    float HalfWidth = 0f)
{
    /// <summary>Distance from the origin that no part of the shape goes beyond.</summary>
    public float Extent => Reach + HalfWidth;

    public bool Contains(float x, float y)
    {
        var dx = x - X;
        var dy = y - Y;
        switch (Kind)
        {
            case StrikeShapeKind.Arc:
                var dist = CombatSystem.Hypot(dx, dy);
                return dist <= Reach && dx * DirX + dy * DirY >= MathF.Cos(HalfAngle) * dist - 0.0001f;
            case StrikeShapeKind.Circle:
                return dx * dx + dy * dy <= Reach * Reach;
            case StrikeShapeKind.Lane:
                var along = Math.Clamp(dx * DirX + dy * DirY, 0f, Reach);
                return CombatSystem.Hypot(dx - DirX * along, dy - DirY * along) <= HalfWidth;
            default:
                throw new ArgumentOutOfRangeException(nameof(Kind), Kind, null);
        }
    }

    /// <summary>How far into the shape a point is, 0 at the attacker and 1 at the far edge.</summary>
    public float Depth(float x, float y)
    {
        var dx = x - X;
        var dy = y - Y;
        return Kind == StrikeShapeKind.Lane
            ? Math.Clamp((dx * DirX + dy * DirY + HalfWidth) / Math.Max(0.01f, Reach + HalfWidth * 2f), 0f, 1f)
            : Math.Clamp(CombatSystem.Hypot(dx, dy) / Math.Max(0.01f, Reach), 0f, 1f);
    }
}

/// <summary>The one table of attack areas for players and enemies.</summary>
public static class CombatShapes
{
    public const float ChalkBombRadius = 2.1f;
    public const float ChargeDistance = 2.3f;
    public const float MirrorDashDistance = 3.2f;
    public const float ChargeHalfWidth = 0.85f;

    public static bool IsDash(EnemyMoveKind move) => move is EnemyMoveKind.ChargeTackle or EnemyMoveKind.MirrorDash;

    public static StrikeShape ForPlayer(AttackKind kind, float x, float y, Direction facing)
    {
        var (fx, fy) = CombatSystem.DirectionVector(facing);
        var (reach, halfDegrees) = kind switch
        {
            AttackKind.Light1 or AttackKind.Light2 => (1.6f, 65f),
            AttackKind.Light3 => (1.8f, 65f),
            AttackKind.Heavy => (2.1f, 70f),
            AttackKind.None => throw new ArgumentOutOfRangeException(nameof(kind), kind, "No attack to shape."),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };
        return new StrikeShape(StrikeShapeKind.Arc, x, y, fx, fy, reach, HalfAngle: Radians(halfDegrees));
    }

    /// <summary>
    /// The area an enemy's pending move will hit, from its live position and aim. A charge stops at the
    /// first wall or prop, so its lane does too.
    /// </summary>
    public static StrikeShape ForEnemy(CombatEnemy enemy, ZoneDefinition zone, IReadOnlyList<WorldRect> colliders)
    {
        if (enemy.AiState == EnemyAiState.Dash)
            return Lane(enemy.DashFromX, enemy.DashFromY, enemy.DashToX, enemy.DashToY);

        var dx = enemy.TargetX - enemy.WorldX;
        var dy = enemy.TargetY - enemy.WorldY;
        var len = CombatSystem.Hypot(dx, dy);
        var (nx, ny) = len > 0.01f ? (dx / len, dy / len) : CombatSystem.DirectionVector(enemy.Facing);

        switch (enemy.PendingMove)
        {
            case EnemyMoveKind.BasicSwing:
                return new StrikeShape(StrikeShapeKind.Arc, enemy.WorldX, enemy.WorldY, nx, ny, 1.65f, HalfAngle: Radians(70f));
            case EnemyMoveKind.ShieldBash:
                return new StrikeShape(StrikeShapeKind.Arc, enemy.WorldX, enemy.WorldY, nx, ny, 2.0f, HalfAngle: Radians(65f));
            case EnemyMoveKind.CaneWhip:
                return new StrikeShape(StrikeShapeKind.Arc, enemy.WorldX, enemy.WorldY, nx, ny, 2.35f, HalfAngle: Radians(60f));
            case EnemyMoveKind.WillowSuplex:
                return new StrikeShape(StrikeShapeKind.Circle, enemy.WorldX, enemy.WorldY, nx, ny, 2.55f);
            case EnemyMoveKind.ChalkBombToss:
                return new StrikeShape(StrikeShapeKind.Circle, enemy.TargetX, enemy.TargetY, nx, ny, ChalkBombRadius);
            case EnemyMoveKind.ChargeTackle:
            case EnemyMoveKind.MirrorDash:
                var distance = enemy.PendingMove == EnemyMoveKind.MirrorDash ? MirrorDashDistance : ChargeDistance;
                var (ex, ey) = ZoneSweeps.Cast(zone, enemy.WorldX, enemy.WorldY, enemy.WorldX + nx * distance, enemy.WorldY + ny * distance, colliders);
                return Lane(enemy.WorldX, enemy.WorldY, ex, ey);
            default:
                throw new ArgumentOutOfRangeException(nameof(enemy.PendingMove), enemy.PendingMove, null);
        }
    }

    /// <summary>
    /// The strip a charging body covers between two spots. Hits test this for each tick's movement, so a
    /// fast charge cannot skip over someone between ticks.
    /// </summary>
    public static StrikeShape Lane(float x0, float y0, float x1, float y1)
    {
        var dx = x1 - x0;
        var dy = y1 - y0;
        var len = CombatSystem.Hypot(dx, dy);
        return new StrikeShape(StrikeShapeKind.Lane, x0, y0, len > 0.001f ? dx / len : 1f, len > 0.001f ? dy / len : 0f, len, HalfWidth: ChargeHalfWidth);
    }

    private static float Radians(float degrees) => degrees * MathF.PI / 180f;
}
