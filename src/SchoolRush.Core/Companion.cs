namespace SchoolRush.Core;

/// <summary>
/// How Danny keeps someone company, on an ordinary day and in a scene. He settles into their pace a step behind, goes
/// round whatever is in the way, and moves over when they turn back through him.
/// </summary>
public static class Companion
{
    public readonly record struct Pose(float X, float Y, Direction Facing, float WalkPhase, ScenePoint? Via = null);

    public static Pose Step(ZoneDefinition zone, IReadOnlyList<WorldRect> colliders, Pose pose, PlayerState leader, float topSpeed, float dt)
    {
        var distance = CombatSystem.Hypot(leader.WorldX - pose.X, leader.WorldY - pose.Y);
        // Once he starts moving over he makes proper room, rather than shuffling along at the edge of being bumped.
        const float room = 0.9f;
        if (distance < (pose.WalkPhase > 0f ? room : ActorBodies.ContactDistance)) return StepAside(zone, colliders, pose, leader, topSpeed, dt);

        var speed = ActorMotion.FollowSpeed(distance, pose.WalkPhase > 0f, topSpeed);
        if (speed == 0f) return pose with { WalkPhase = 0f, Via = null };
        pose = pose with { Via = WayRound(zone, colliders, pose, leader) };
        var (x, y) = pose.Via is { } corner ? (corner.X, corner.Y) : (leader.WorldX, leader.WorldY);
        return Walk(zone, colliders, pose, x - pose.X, y - pose.Y, speed, dt);
    }

    /// <summary>
    /// The corner to walk to first, or null to head straight for the leader. Once he picks a corner he goes all the way to it
    /// unless the direct way opens up with room to spare. Otherwise he would dither where the line only just clears it.
    /// </summary>
    private static ScenePoint? WayRound(ZoneDefinition zone, IReadOnlyList<WorldRect> colliders, Pose pose, PlayerState leader)
    {
        const float arrived = 0.08f, toSpare = 0.15f;
        if (pose.Via is { } corner && CombatSystem.Hypot(corner.X - pose.X, corner.Y - pose.Y) > arrived
            && ZoneSweeps.CanWalkStraight(zone, pose.X, pose.Y, corner.X, corner.Y, colliders))
            return IsClear(-toSpare, 0f) && IsClear(toSpare, 0f) && IsClear(0f, -toSpare) && IsClear(0f, toSpare) ? null : corner;
        if (IsClear(0f, 0f)) return null;
        var (x, y) = ZoneCollision.FurthestWaypoint(zone, colliders, pose.X, pose.Y, leader.WorldX, leader.WorldY);
        return new ScenePoint(x, y);

        bool IsClear(float dx, float dy) => ZoneSweeps.CanWalkStraight(zone, pose.X + dx, pose.Y + dy, leader.WorldX, leader.WorldY, colliders);
    }

    /// <summary>
    /// He never blocks anyone: he moves over to the side he is already on. With his back to something he only crosses to the
    /// other side when they are coming straight at him, and otherwise lets them squeeze past.
    /// </summary>
    private static Pose StepAside(ZoneDefinition zone, IReadOnlyList<WorldRect> colliders, Pose pose, PlayerState leader, float speed, float dt)
    {
        const float reach = ActorBodies.ContactDistance;
        var (fx, fy) = CombatSystem.DirectionVector(leader.Facing);
        const float straightAtHim = 0.25f;
        var offLine = (pose.X - leader.WorldX) * -fy + (pose.Y - leader.WorldY) * fx;
        var side = offLine >= 0f ? 1f : -1f;
        if (!ZoneSweeps.CanWalkStraight(zone, pose.X, pose.Y, pose.X - fy * side * reach, pose.Y + fx * side * reach, colliders))
        {
            if (MathF.Abs(offLine) > straightAtHim) return pose with { WalkPhase = 0f };
            side = -side;
        }
        return Walk(zone, colliders, pose, -fy * side, fx * side, speed, dt);
    }

    private static Pose Walk(ZoneDefinition zone, IReadOnlyList<WorldRect> colliders, Pose pose, float dx, float dy, float speed, float dt)
    {
        // Rounding a corner takes a few very short legs. Turning for each of them would look like a twitch.
        const float worthTurningFor = 0.6f;
        var length = CombatSystem.Hypot(dx, dy);
        if (length < 0.001f) return pose with { WalkPhase = 0f };
        var step = Math.Min(length, speed * dt);
        var (x, y) = ZoneCollision.Move(zone, pose.X, pose.Y, dx / length * step, dy / length * step, colliders);
        var facing = length < worthTurningFor ? pose.Facing : ActorMotion.Turn(pose.Facing, dx, dy);
        return new Pose(x, y, facing, ActorMotion.AdvanceWalk(pose.WalkPhase, pose.X, pose.Y, x, y), pose.Via);
    }
}
