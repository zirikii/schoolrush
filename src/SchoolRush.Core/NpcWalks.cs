namespace SchoolRush.Core;

/// <summary>Anyone who walks between places on their own.</summary>
public interface IWalker
{
    ZoneId Zone { get; set; }
    float WorldX { get; set; }
    float WorldY { get; set; }
    Direction Facing { get; set; }
    float WalkPhase { get; set; }
    /// <summary>Time on their feet so far, or 0 for someone who is where they mean to be. Below zero is a wait before setting off.</summary>
    float WalkSeconds { get; set; }
}

/// <summary>A classmate without a name, on the way out after class.</summary>
public sealed class Passerby : IWalker
{
    public int SpriteRow { get; set; }
    public ZoneId Zone { get; set; }
    public float WorldX { get; set; }
    public float WorldY { get; set; }
    public Direction Facing { get; set; } = Direction.S;
    public float WalkPhase { get; set; }
    public float WalkSeconds { get; set; }
}

/// <summary>
/// Gets people to the next place in their day. The schedule says where they should be; this walks them there through
/// the real doors for as long as a player can see them. Stretches nobody sees take no time.
/// </summary>
public static class NpcWalks
{
    /// <summary>Long enough to cross any map. Past this someone is stuck, and being in the right place matters more.</summary>
    public const float LongestWalk = 30f;
    private const float Arrived = 0.08f;
    private const float SeatReach = 1.3f;
    private const float FrontOfChair = 0.8f;
    /// <summary>As far as people go on standing still for someone who is talking to them.</summary>
    internal const float TalkingDistance = 2.4f;

    private readonly record struct Exit(ZoneId To, WorldRect Doorway, float ArriveX, float ArriveY, Direction ArriveFacing);

    /// <summary>The iron gates in the south hedge. Players can't use them, but everyone who leaves for the day does.</summary>
    private static readonly Exit FrontGate = new(ZoneId.SchoolGate, new WorldRect(11f, 14.4f, 2f, 0.6f), WillowCreekWorld.OutOfSight.X, WillowCreekWorld.OutOfSight.Y, Direction.S);
    private static readonly Exit FromFrontGate = new(ZoneId.Courtyard, default, 12f, 14.2f, Direction.N);

    /// <summary>Has everyone whose hour has come set off, and the class get up when it is over.</summary>
    public static void SetOff(GameState state, int previousHour)
    {
        foreach (var npc in state.Npcs)
        {
            // His round after curfew is walked by CurfewStealth.
            if (npc.Id == NpcId.MrPembrook && state.Clock.IsCurfew) continue;
            var slot = WillowCreekWorld.ScheduledPlacement(npc.Id, state);
            if (npc.WalkSeconds == 0f && npc.Zone == slot.Zone && CombatSystem.Hypot(npc.WorldX - slot.X, npc.WorldY - slot.Y) < Arrived)
                Settle(npc, slot);
            else
                Leave(npc);
        }

        var hallway = ZoneId.ClassroomsHallway;
        if (previousHour >= WillowCreekWorld.ClassEndsHour || state.Clock.Hour < WillowCreekWorld.ClassEndsHour || state.Clock.IsWeekend || !IsWatched(state, hallway)) return;
        var zone = WillowCreekWorld.GetZone(hallway);
        var colliders = ZoneCollision.GetColliders(zone, state);
        foreach (var student in WillowCreekWorld.Homeroom)
        {
            // Out into the aisle on the side of both doors.
            var (x, y) = ZoneCollision.NearestFree(zone, student.WorldX + 0.6f, student.WorldY, colliders);
            state.Passersby.Add(new Passerby
            {
                SpriteRow = student.SpriteRow, Zone = hallway, WorldX = x, WorldY = y, Facing = student.Facing,
                WalkSeconds = -0.6f * (state.Passersby.Count + 1)
            });
        }
    }

    /// <summary>Starts one person walking to wherever their day has them, from where they are now.</summary>
    public static void Leave(NpcState npc)
    {
        npc.Seated = false;
        if (npc.WalkSeconds == 0f) npc.WalkSeconds = float.Epsilon;
    }

    /// <summary>Puts everyone straight where they should be, for cuts, fades and new days.</summary>
    public static void SettleEveryone(GameState state)
    {
        foreach (var npc in state.Npcs) Settle(npc, WillowCreekWorld.ScheduledPlacement(npc.Id, state));
        state.Passersby.Clear();
    }

    /// <summary>
    /// Clears the floor for a scene. Those on their way across this map have arrived; those on their way out stand
    /// where they are, so whoever a player has just stopped is still there to talk to.
    /// </summary>
    public static void MakeWayForScene(GameState state)
    {
        foreach (var npc in state.Npcs.Where(n => n.WalkSeconds != 0f))
        {
            npc.WalkPhase = 0f;
            var slot = WillowCreekWorld.ScheduledPlacement(npc.Id, state);
            if (npc.Zone == slot.Zone) Settle(npc, slot);
        }
        state.Passersby.Clear();
    }

    public static void Step(GameState state, float dt)
    {
        foreach (var npc in state.Npcs)
        {
            if (npc.WalkSeconds == 0f) continue;
            var slot = WillowCreekWorld.ScheduledPlacement(npc.Id, state);
            if (IsAwayFromTheirDay(state, npc) || StepTowards(state, npc, slot, dt)) Settle(npc, slot);
        }
        state.Passersby.RemoveAll(p => StepTowards(state, p, WillowCreekWorld.OutOfSight, dt));
    }

    private static bool IsAwayFromTheirDay(GameState state, NpcState npc) =>
        ActorBodies.IsFollowing(state, npc.Id) || npc.Id == NpcId.MrPembrook && state.Clock.IsCurfew;

    internal static void Settle(NpcState npc, NpcPlacement slot)
    {
        (npc.Zone, npc.WorldX, npc.WorldY, npc.Facing, npc.Seated) = (slot.Zone, slot.X, slot.Y, slot.Facing, slot.Seated);
        (npc.WalkPhase, npc.WalkSeconds) = (0f, 0f);
    }

    /// <summary>Moves someone on, and returns whether they are done: there, or stuck.</summary>
    private static bool StepTowards(GameState state, IWalker walker, NpcPlacement slot, float dt)
    {
        if (walker.WalkSeconds < 0f)
        {
            // Zero means they have arrived, so a wait never ends on it.
            walker.WalkSeconds = walker.WalkSeconds + dt is var left && left < 0f ? left : float.Epsilon;
            return false;
        }

        while (!IsWatched(state, walker.Zone))
        {
            if (walker.Zone == slot.Zone || ExitTowards(walker.Zone, slot.Zone) is not { } unseen) return true;
            GoThrough(walker, unseen);
        }

        if (state.Players.Any(p => p.Zone == walker.Zone && RpgSimulation.HasActiveDialogue(state, p.PlayerId) &&
                                   CombatSystem.Hypot(p.WorldX - walker.WorldX, p.WorldY - walker.WorldY) < TalkingDistance))
        {
            walker.WalkPhase = 0f;
            return false;
        }

        walker.WalkSeconds += dt;
        if (walker.WalkSeconds > LongestWalk) return true;

        var zone = WillowCreekWorld.GetZone(walker.Zone);
        var colliders = ZoneCollision.GetColliders(zone, state);
        var (goalX, goalY) = (slot.X, slot.Y);
        var isAtTheirSeat = slot.Seated && walker.Zone == slot.Zone && CombatSystem.Hypot(goalX - walker.WorldX, goalY - walker.WorldY) < SeatReach;
        if (!isAtTheirSeat && ZoneCollision.FeetBlocked(zone, walker.WorldX, walker.WorldY, colliders))
        {
            var (outX, outY) = OffTheChair(zone, walker.WorldX, walker.WorldY, walker.Facing, colliders);
            StepStraight(walker, outX, outY, dt);
            return false;
        }
        if (walker.Zone != slot.Zone)
        {
            if (ExitTowards(walker.Zone, slot.Zone) is not { } exit) return true;
            if (WorldGeometry.FootBox(walker.WorldX, walker.WorldY).Intersects(exit.Doorway))
            {
                // On to the middle of the mat, so they are gone at the door and not a step before it.
                var (footX, footY) = (walker.WorldX, WorldGeometry.FootY(walker.WorldY));
                var (inX, inY) = (Inside(footX, exit.Doorway.X, exit.Doorway.W), Inside(footY, exit.Doorway.Y, exit.Doorway.H));
                if (CombatSystem.Hypot(inX - footX, inY - footY) < Arrived) GoThrough(walker, exit);
                else StepStraight(walker, inX, WorldGeometry.WorldYForFoot(inY), dt);
                return false;
            }
            (goalX, goalY) = (exit.Doorway.X + exit.Doorway.W * 0.5f, WorldGeometry.WorldYForFoot(exit.Doorway.Y + exit.Doorway.H * 0.5f));
        }
        else if (CombatSystem.Hypot(goalX - walker.WorldX, goalY - walker.WorldY) < Arrived) return true;
        else if (slot.Seated)
        {
            // A chair is solid, so they walk up to it and then step across onto the seat.
            var (besideX, besideY) = OffTheChair(zone, slot.X, slot.Y, slot.Facing, colliders);
            if (CombatSystem.Hypot(slot.X - walker.WorldX, slot.Y - walker.WorldY) < CombatSystem.Hypot(slot.X - besideX, slot.Y - besideY) + Arrived)
            {
                StepStraight(walker, slot.X, slot.Y, dt);
                return false;
            }
            (goalX, goalY) = (besideX, besideY);
        }

        var (wx, wy) = NextStep(state, walker, zone, colliders, goalX, goalY);
        var (dx, dy) = (wx - walker.WorldX, wy - walker.WorldY);
        var far = CombatSystem.Hypot(dx, dy);
        if (far < 0.001f) return walker.Zone == slot.Zone;

        // Slows for someone in the way, so there is time to step aside.
        var crowded = state.Players.Any(p => p.IsConnected && p.Zone == walker.Zone &&
                                             CombatSystem.Hypot(p.WorldX - walker.WorldX, p.WorldY - walker.WorldY) < ActorBodies.ContactDistance);
        var step = Math.Min(far, Constants.NpcSpeed * (crowded ? 0.5f : 1f) * dt);
        var (fromX, fromY) = (walker.WorldX, walker.WorldY);
        (walker.WorldX, walker.WorldY) = ZoneCollision.Move(zone, fromX, fromY, dx / far * step, dy / far * step, colliders);
        walker.WalkPhase = ActorMotion.AdvanceWalk(walker.WalkPhase, fromX, fromY, walker.WorldX, walker.WorldY);
        walker.Facing = ActorMotion.FacingFor(dx, dy);
        return false;
    }

    /// <summary>Where someone stands to sit down or once they are up: in front of the chair, or beside it if a desk is in the way.</summary>
    private static (float X, float Y) OffTheChair(ZoneDefinition zone, float x, float y, Direction facing, List<WorldRect> colliders)
    {
        var (dx, dy) = CombatSystem.DirectionVector(facing);
        for (var step = 0.1f; step <= FrontOfChair; step += 0.1f)
            if (!ZoneCollision.FeetBlocked(zone, x + dx * step, y + dy * step, colliders)) return (x + dx * step, y + dy * step);
        return ZoneCollision.NearestFree(zone, x, y, colliders);
    }

    private static float Inside(float at, float from, float size) => Math.Clamp(at, from + Math.Min(0.5f, size / 2f), from + size - Math.Min(0.5f, size / 2f));

    /// <summary>On and off a chair, which nobody could do if it were as solid to them as to everyone else.</summary>
    private static void StepStraight(IWalker walker, float toX, float toY, float dt)
    {
        var (fromX, fromY) = (walker.WorldX, walker.WorldY);
        var (dx, dy) = (toX - fromX, toY - fromY);
        var part = Math.Min(1f, Constants.NpcSpeed * dt / Math.Max(CombatSystem.Hypot(dx, dy), 0.001f));
        (walker.WorldX, walker.WorldY) = (fromX + dx * part, fromY + dy * part);
        walker.WalkPhase = ActorMotion.AdvanceWalk(walker.WalkPhase, fromX, fromY, walker.WorldX, walker.WorldY);
        walker.Facing = ActorMotion.FacingFor(dx, dy);
    }

    /// <summary>Goes round people who are standing about, unless they fill the only way through.</summary>
    private static (float X, float Y) NextStep(GameState state, IWalker walker, ZoneDefinition zone, List<WorldRect> colliders, float goalX, float goalY)
    {
        var standing = state.Npcs.Where(n => n != walker && n.Zone == zone.Id && n.WalkPhase == 0f && !n.Seated && !ActorBodies.IsFollowing(state, n.Id)).Select(n => (n.WorldX, n.WorldY))
            .Concat(state.Players.Where(p => p.IsConnected && p.Zone == zone.Id && p.WalkPhase == 0f).Select(p => (p.WorldX, p.WorldY)))
            .Where(p => CombatSystem.Hypot(p.WorldX - goalX, p.WorldY - goalY) > ActorBodies.ContactDistance)
            .Select(p => WorldGeometry.FootBox(p.WorldX, p.WorldY));
        List<WorldRect> around = [.. colliders, .. standing];
        if (ZoneSweeps.CanWalkStraight(zone, walker.WorldX, walker.WorldY, goalX, goalY, around)) return (goalX, goalY);

        var grid = ZoneCollision.NavGrid(zone, around);
        var goal = ZoneCollision.FootTile(zone, goalX, goalY);
        if (ZoneCollision.Distances(zone, grid, ZoneCollision.FootTile(zone, walker.WorldX, walker.WorldY))[goal.X, goal.Y] < 0) grid = ZoneCollision.NavGrid(zone, colliders);
        return ZoneCollision.NextWaypoint(zone, grid, walker.WorldX, walker.WorldY, goalX, goalY);
    }

    private static void GoThrough(IWalker walker, Exit exit) =>
        (walker.Zone, walker.WorldX, walker.WorldY, walker.Facing) = (exit.To, exit.ArriveX, exit.ArriveY, exit.ArriveFacing);

    private static bool IsWatched(GameState state, ZoneId zone) => state.Players.Any(p => p.IsConnected && p.Zone == zone);

    private static IEnumerable<Exit> ExitsOf(ZoneId zone)
    {
        if (zone == ZoneId.SchoolGate) return [FromFrontGate];
        var doors = WillowCreekWorld.GetZone(zone).Portals.Select(p => new Exit(p.TargetZone, p.TriggerRect, p.TargetX, p.TargetY, p.TargetFacing));
        return zone == ZoneId.Courtyard ? doors.Append(FrontGate) : doors;
    }

    /// <summary>The way out of one map that starts the shortest route to another.</summary>
    private static Exit? ExitTowards(ZoneId from, ZoneId to)
    {
        var seen = new HashSet<ZoneId> { from };
        var routes = new Queue<(ZoneId Zone, Exit First)>();
        foreach (var exit in ExitsOf(from)) if (seen.Add(exit.To)) routes.Enqueue((exit.To, exit));
        while (routes.TryDequeue(out var route))
        {
            if (route.Zone == to) return route.First;
            foreach (var exit in ExitsOf(route.Zone)) if (seen.Add(exit.To)) routes.Enqueue((exit.To, route.First));
        }
        return null;
    }
}
