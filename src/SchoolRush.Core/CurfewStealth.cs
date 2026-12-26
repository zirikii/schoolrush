namespace SchoolRush.Core;

public sealed class WardenPatrolState
{
    public bool Active { get; set; }
    public ZoneId Zone { get; set; } = ZoneId.ClassroomsHallway;
    public float WorldX { get; set; } = 3.5f;
    public float WorldY { get; set; } = 11.5f;
    public float FacingAngleRad { get; set; }
    public int WaypointIndex { get; set; }
    public float PauseTimer { get; set; }
    public float ConeRange { get; set; } = CurfewStealth.FullConeRange;
    public float ConeHalfAngleRad { get; set; } = 0.48f;
    public float AlertLevel { get; set; }
    public int CaughtCount { get; set; }
    public int SlipsPastCount { get; set; }
    public HashSet<int> SlippedPlayerIdsTonight { get; set; } = [];
    /// <summary>Seconds left in which Mr. Pembrook ignores each player who has just shown a hall pass.</summary>
    public Dictionary<int, float> ExcusedSeconds { get; set; } = [];
    /// <summary>Players he has down for his round this hour. See <see cref="CurfewWalk"/>.</summary>
    public HashSet<int> PassHolders { get; set; } = [];
    public CurfewWalkState? Walk { get; set; }
    public HashSet<int> WalkedPlayerIdsTonight { get; set; } = [];

    public bool IsExcused(int playerId) => ExcusedSeconds.TryGetValue(playerId, out var left) && left > 0f;
}

/// <summary>
/// Post-22:00 night curfew stealth loop: Mr. Pembrook patrols ClassroomsHallway
/// (sweeping past the Dorm Room door) with a yellow flashlight vision cone that
/// respects walls and locker/desk cover, rewards sneaking past with Stealth XP,
/// and escorts caught students back to Dorm Room 204.
/// </summary>
public static class CurfewStealth
{
    public const float FullConeRange = 4.8f;
    private const float PatrolSpeed = 2.15f;
    public const float HallPassExcuseSeconds = 6f;

    public static readonly (float X, float Y)[] PatrolWaypoints =
    [
        (3.5f, 12.8f),   // Right outside Dorm Room door!
        (12.5f, 12.8f),  // West-center open south corridor
        (19.5f, 12.8f),  // East hallway near lockers
        (19.5f, 5.2f),   // North-east hallway near stairs & trophy case
        (14.5f, 5.2f),   // Outside Homeroom 2B & janitor closet
        (14.5f, 12.8f)   // Back south along open corridor
    ];

    public static void ResetForNewDay(GameState state)
    {
        var p = state.CurfewPatrol;
        p.Active = false;
        p.AlertLevel = 0f;
        p.ConeRange = FullConeRange;
        p.WaypointIndex = 0;
        p.PauseTimer = 0f;
        p.WorldX = PatrolWaypoints[0].X;
        p.WorldY = PatrolWaypoints[0].Y;
        p.FacingAngleRad = 0f;
        p.SlippedPlayerIdsTonight.Clear();
        p.ExcusedSeconds.Clear();
        p.PassHolders.Clear();
        p.WalkedPlayerIdsTonight.Clear();
        p.Walk = null;
    }

    public static void Step(GameState state, float dt, List<SimSoundEvent> events)
    {
        var patrol = state.CurfewPatrol;
        if (!state.Clock.IsCurfew)
        {
            (patrol.Active, patrol.Walk) = (false, null);
            patrol.AlertLevel = Math.Max(0f, patrol.AlertLevel - 60f * dt);
            foreach (var pl in state.Players) pl.IsHidden = false;
            return;
        }

        if (!patrol.Active)
        {
            patrol.Active = true;
            patrol.Zone = ZoneId.ClassroomsHallway;
            patrol.WorldX = PatrolWaypoints[0].X;
            patrol.WorldY = PatrolWaypoints[0].Y;
            patrol.WaypointIndex = 1;
            patrol.PauseTimer = 0.4f;
        }

        StepExcuses(patrol, dt);

        var (fromX, fromY) = (patrol.WorldX, patrol.WorldY);
        if (!CurfewWalk.Step(state, dt) && AdvancePatrol(patrol, dt, patrol.Walk == null ? PatrolSpeed : CurfewWalk.StrollSpeed) is { } corner) CurfewWalk.ReachCorner(state, corner, events);
        SyncPembrookNpc(state, patrol, fromX, fromY);

        var zone = WillowCreekWorld.GetZone(patrol.Zone);
        var colliders = ZoneCollision.GetColliders(zone, state);

        PlayerState? spottedPlayer = null;
        foreach (var player in state.Players)
        {
            if (!player.IsConnected) continue;
            if (player.Zone != patrol.Zone)
            {
                player.IsHidden = false;
                continue;
            }

            player.IsHidden = IsBehindCover(zone, player, patrol, colliders);
            if (!IsLookingFor(state, player.PlayerId)) continue;
            if (IsPlayerInsideCone(state, zone, patrol, player, colliders))
            {
                spottedPlayer = player;
            }
            else if (player.IsSneaking && !patrol.SlippedPlayerIdsTonight.Contains(player.PlayerId))
            {
                // Cleanly passing within 4.5 tiles of Pembrook while sneaking undetected!
                var dist = Hypot(player.WorldX - patrol.WorldX, player.WorldY - patrol.WorldY);
                if (dist <= 4.5f && dist >= 1.1f)
                {
                    RewardCleanSlip(state, player, events);
                }
            }
        }

        if (IsCertain(state, spottedPlayer, dt)) CatchPlayer(state, spottedPlayer!, events);
    }

    /// <summary>Whether he minds seeing this player out here.</summary>
    public static bool IsLookingFor(GameState state, int playerId) =>
        !state.CurfewPatrol.IsExcused(playerId) && !CurfewWalk.HasPass(state, playerId);

    /// <summary>How sure Mr. Pembrook is that he sees someone. Returns whether he is certain now.</summary>
    private static bool IsCertain(GameState state, PlayerState? spotted, float dt)
    {
        var patrol = state.CurfewPatrol;
        if (spotted == null)
        {
            patrol.AlertLevel = Math.Max(0f, patrol.AlertLevel - 55f * dt);
            return false;
        }
        var pembrook = state.Npcs.FirstOrDefault(n => n.Id == NpcId.MrPembrook);
        var leniencyMult = pembrook != null && pembrook.FriendshipHearts >= 2 ? 0.75f : 1.0f;
        var rate = (spotted.IsSneaking ? 115f : 185f) * leniencyMult;
        patrol.AlertLevel = Math.Min(100f, patrol.AlertLevel + rate * dt);
        return patrol.AlertLevel >= 100f;
    }

    private static void StepExcuses(WardenPatrolState patrol, float dt)
    {
        foreach (var id in patrol.ExcusedSeconds.Keys.ToList())
        {
            patrol.ExcusedSeconds[id] -= dt;
            if (patrol.ExcusedSeconds[id] <= 0f) patrol.ExcusedSeconds.Remove(id);
        }
    }

    /// <summary>Puts Mr. Pembrook at the start of a round that a scene has written for him.</summary>
    public static void StartRound(WardenPatrolState patrol, PatrolStart start)
    {
        (patrol.Active, patrol.Zone, patrol.AlertLevel, patrol.PauseTimer) = (true, ZoneId.ClassroomsHallway, 0f, 0f);
        (patrol.WorldX, patrol.WorldY, patrol.WaypointIndex) = (start.X, start.Y, start.Next);
        var to = PatrolWaypoints[start.Next];
        patrol.FacingAngleRad = MathF.Atan2(to.Y - start.Y, to.X - start.X);
        patrol.ExcusedSeconds.Clear();
    }

    /// <summary>
    /// Walks the same round with the same eyes inside a scene, and returns whoever he is certain about. The scene
    /// decides what that costs.
    /// </summary>
    public static PlayerState? StepRound(GameState state, float dt)
    {
        var patrol = state.CurfewPatrol;
        StepExcuses(patrol, dt);
        AdvancePatrol(patrol, dt, PatrolSpeed);
        var zone = WillowCreekWorld.GetZone(patrol.Zone);
        var colliders = ZoneCollision.GetColliders(zone, state);
        PlayerState? spotted = null;
        foreach (var player in state.Players.Where(p => p.IsConnected))
        {
            player.IsHidden = IsBehindCover(zone, player, patrol, colliders);
            if (!patrol.IsExcused(player.PlayerId) && IsPlayerInsideCone(state, zone, patrol, player, colliders)) spotted = player;
        }
        if (!IsCertain(state, spotted, dt)) return null;
        patrol.AlertLevel = 0f;
        return spotted;
    }

    /// <summary>Has the person on stage walk where the round has got to.</summary>
    public static void WalkWithLight(WardenPatrolState patrol, SceneActor warden)
    {
        var (fromX, fromY) = (warden.X, warden.Y);
        (warden.X, warden.Y) = (patrol.WorldX, patrol.WorldY);
        warden.WalkPhase = ActorMotion.AdvanceWalk(warden.WalkPhase, fromX, fromY, warden.X, warden.Y);
        warden.Facing = FacingOf(patrol);
    }

    /// <summary>The other way round: while a scene walks him somewhere, the light goes with him.</summary>
    public static void CarryLight(WardenPatrolState patrol, SceneActor warden)
    {
        if (!patrol.Active) return;
        var (dx, dy) = CombatSystem.DirectionVector(warden.Facing);
        (patrol.WorldX, patrol.WorldY, patrol.FacingAngleRad) = (warden.X, warden.Y, MathF.Atan2(dy, dx));
    }

    public static void OnPlayerExitedHallwayAtCurfew(GameState state, PlayerState player, ZoneId destination, List<SimSoundEvent> events)
    {
        if (!state.Clock.IsCurfew || destination == ZoneId.DormRoom || CurfewWalk.HasPass(state, player.PlayerId)) return;
        if (state.CurfewPatrol.SlippedPlayerIdsTonight.Contains(player.PlayerId)) return;
        RewardCleanSlip(state, player, events);
    }

    public static float EffectiveDetectionRange(GameState state, PlayerState player)
    {
        var stealthLv = SkillSystem.GetLevel(state, SkillId.Stealth);
        var stealthScale = Math.Max(0.55f, 1f - (stealthLv - 1) * 0.08f);
        var sneakScale = player.IsSneaking ? 0.72f : 1.0f;
        return state.CurfewPatrol.ConeRange * stealthScale * sneakScale;
    }

    public static bool IsPlayerInsideCone(
        GameState state,
        ZoneDefinition zone,
        WardenPatrolState patrol,
        PlayerState player,
        IReadOnlyList<WorldRect> colliders)
    {
        if (!patrol.Active || player.Zone != patrol.Zone) return false;
        var dx = player.WorldX - patrol.WorldX;
        var dy = player.WorldY - patrol.WorldY;
        var dist = Hypot(dx, dy);
        var maxRange = EffectiveDetectionRange(state, player);
        if (dist > maxRange) return false;

        // Immediate bump detection if walking right into Pembrook.
        if (dist < 0.75f) return true;

        var angleToPlayer = MathF.Atan2(dy, dx);
        var diff = NormalizeAngle(angleToPlayer - patrol.FacingAngleRad);
        if (MathF.Abs(diff) > patrol.ConeHalfAngleRad) return false;

        return !IsLineOccluded(zone, patrol.WorldX, patrol.WorldY, player.WorldX, player.WorldY, colliders);
    }

    public static bool IsBehindCover(
        ZoneDefinition zone,
        PlayerState player,
        WardenPatrolState patrol,
        IReadOnlyList<WorldRect> colliders)
    {
        if (!patrol.Active || player.Zone != patrol.Zone) return false;
        // Player is considered tucked behind lockers/desks/pillars when adjacent to a solid prop
        // AND the ray from Pembrook to player is blocked.
        var nearCover = false;
        foreach (var prop in zone.Props)
        {
            if (!prop.Solid) continue;
            var d = Hypot(player.WorldX - prop.CenterX, player.WorldY - prop.CenterY);
            if (d <= Math.Max(prop.TileW, prop.TileH) * 0.65f + 0.9f)
            {
                nearCover = true;
                break;
            }
        }
        return nearCover && IsLineOccluded(zone, patrol.WorldX, patrol.WorldY, player.WorldX, player.WorldY, colliders);
    }

    public static List<(float X, float Y)> ComputeFlashlightConePoints(
        WardenPatrolState patrol,
        ZoneDefinition zone,
        GameState state,
        int rays = 18,
        float? range = null)
    {
        var pts = new List<(float X, float Y)>(rays + 2) { (patrol.WorldX, patrol.WorldY) };
        var colliders = ZoneCollision.GetColliders(zone, state);
        for (var i = 0; i <= rays; i++)
        {
            var t = i / (float)rays;
            var angle = patrol.FacingAngleRad - patrol.ConeHalfAngleRad + t * patrol.ConeHalfAngleRad * 2f;
            var hitDist = RaycastDistance(zone, patrol.WorldX, patrol.WorldY, angle, range ?? patrol.ConeRange, colliders);
            pts.Add((patrol.WorldX + MathF.Cos(angle) * hitDist, patrol.WorldY + MathF.Sin(angle) * hitDist));
        }
        return pts;
    }

    /// <summary>Walks him on, and returns the corner he has just reached, if he has.</summary>
    private static int? AdvancePatrol(WardenPatrolState patrol, float dt, float speed)
    {
        if (patrol.PauseTimer > 0f)
        {
            patrol.PauseTimer = Math.Max(0f, patrol.PauseTimer - dt);
            // Slow flashlight sweep while pausing at intersections.
            patrol.FacingAngleRad = NormalizeAngle(patrol.FacingAngleRad + MathF.Sin(patrol.PauseTimer * 4f) * 0.9f * dt);
            return null;
        }

        var corner = patrol.WaypointIndex % PatrolWaypoints.Length;
        var target = PatrolWaypoints[corner];
        var dx = target.X - patrol.WorldX;
        var dy = target.Y - patrol.WorldY;
        var dist = Hypot(dx, dy);
        if (dist < 0.15f)
        {
            patrol.WaypointIndex = (patrol.WaypointIndex + 1) % PatrolWaypoints.Length;
            patrol.PauseTimer = 0.85f;
            return corner;
        }

        var step = Math.Min(dist, speed * dt);
        patrol.WorldX += dx / dist * step;
        patrol.WorldY += dy / dist * step;
        patrol.FacingAngleRad = MathF.Atan2(dy, dx);
        return null;
    }

    private static void SyncPembrookNpc(GameState state, WardenPatrolState patrol, float fromX, float fromY)
    {
        var npc = state.Npcs.FirstOrDefault(n => n.Id == NpcId.MrPembrook);
        if (npc == null) return;
        npc.Zone = patrol.Zone;
        npc.WorldX = patrol.WorldX;
        npc.WorldY = patrol.WorldY;
        npc.WalkPhase = ActorMotion.AdvanceWalk(npc.WalkPhase, fromX, fromY, patrol.WorldX, patrol.WorldY);
        // The torch stays on the corridor while he looks round at whoever he is with.
        npc.Facing = CurfewWalk.Company(state) is { } with ? ActorMotion.FacingFor(with.WorldX - npc.WorldX, with.WorldY - npc.WorldY) : FacingOf(patrol);
    }

    private static Direction FacingOf(WardenPatrolState patrol) =>
        ActorMotion.FacingFor(MathF.Cos(patrol.FacingAngleRad), MathF.Sin(patrol.FacingAngleRad));

    private static void RewardCleanSlip(GameState state, PlayerState player, List<SimSoundEvent> events)
    {
        state.CurfewPatrol.SlippedPlayerIdsTonight.Add(player.PlayerId);
        state.CurfewPatrol.SlipsPastCount++;
        SkillSystem.AwardXp(state, SkillId.Stealth, 25, events);
        state.Callouts.Add(new FloatingCallout
        {
            Zone = player.Zone,
            WorldX = player.WorldX,
            WorldY = player.WorldY - 0.6f,
            Text = "+25 Stealth (Slipped Past!)",
            ColorHex = "#B695F8"
        });
        state.ToastMessage = "Cleanly slipped past Mr. Pembrook's curfew patrol! (+25 Stealth XP)";
        state.ToastTimer = 3.5f;
    }

    private static void CatchPlayer(GameState state, PlayerState player, List<SimSoundEvent> events)
    {
        state.CurfewPatrol.AlertLevel = 0f;
        state.CurfewPatrol.CaughtCount++;

        // Forged Hall Pass from Tessa's Black Market excuses one curfew catch!
        var hallPass = state.Inventory.FirstOrDefault(i => i.ItemId == "fake_hall_pass" && i.Quantity > 0);
        if (hallPass != null)
        {
            hallPass.Quantity--;
            if (hallPass.Quantity <= 0) state.Inventory.Remove(hallPass);
            state.CurfewPatrol.ExcusedSeconds[player.PlayerId] = HallPassExcuseSeconds;
            state.ToastMessage = "Flashed your Forged Hall Pass! Mr. Pembrook grumbles and looks away. Get moving!";
            state.ToastTimer = 4f;
            state.Callouts.Add(new FloatingCallout
            {
                Zone = player.Zone,
                WorldX = player.WorldX,
                WorldY = player.WorldY - 0.6f,
                Text = "Hall Pass Used!",
                ColorHex = "#7FD87E"
            });
            events.Add(SimSoundEvent.Interact);
            return;
        }

        // Escort back to Dorm Room 204 and spike Suspicion.
        var dorm = WillowCreekWorld.GetZone(ZoneId.DormRoom);
        player.Zone = ZoneId.DormRoom;
        player.WorldX = dorm.DefaultSpawnX;
        player.WorldY = dorm.DefaultSpawnY;
        player.IsSneaking = false;
        player.IsHidden = false;
        state.ZoneTransitionCounter++;

        SuspicionSystem.Add(state, 18f, "Caught past curfew by Mr. Pembrook", events);
        state.ToastMessage = "LIGHTS OUT! Mr. Pembrook caught you in his flashlight and escorted you back to Dorm 204!";
        state.ToastTimer = 4.5f;
        state.Callouts.Add(new FloatingCallout
        {
            Zone = ZoneId.DormRoom,
            WorldX = player.WorldX,
            WorldY = player.WorldY - 0.6f,
            Text = "Escorted to Dorm!",
            ColorHex = "#E85D4A"
        });
    }

    private static bool IsLineOccluded(
        ZoneDefinition zone,
        float x0,
        float y0,
        float x1,
        float y1,
        IReadOnlyList<WorldRect> colliders)
    {
        var dist = Hypot(x1 - x0, y1 - y0);
        var steps = Math.Max(4, (int)MathF.Ceiling(dist * 6f));
        for (var i = 1; i < steps; i++)
        {
            var t = i / (float)steps;
            var px = x0 + (x1 - x0) * t;
            var py = y0 + (y1 - y0) * t;
            if (IsPointBlocked(zone, px, py, colliders)) return true;
        }
        return false;
    }

    private static float RaycastDistance(
        ZoneDefinition zone,
        float x0,
        float y0,
        float angle,
        float maxDist,
        IReadOnlyList<WorldRect> colliders)
    {
        const float stepSize = 0.16f;
        var dx = MathF.Cos(angle);
        var dy = MathF.Sin(angle);
        for (var d = stepSize; d <= maxDist; d += stepSize)
        {
            var px = x0 + dx * d;
            var py = y0 + dy * d;
            if (IsPointBlocked(zone, px, py, colliders)) return d;
        }
        return maxDist;
    }

    private static bool IsPointBlocked(ZoneDefinition zone, float x, float y, IReadOnlyList<WorldRect> colliders)
    {
        var tx = (int)MathF.Floor(x);
        var ty = (int)MathF.Floor(y);
        if (!ZoneCollision.IsWalkableTile(zone, tx, ty)) return true;
        foreach (var box in colliders)
        {
            if (x >= box.X && y >= box.Y && x <= box.Right && y <= box.Bottom) return true;
        }
        return false;
    }

    private static float Hypot(float dx, float dy) => MathF.Sqrt(dx * dx + dy * dy);

    private static float NormalizeAngle(float a)
    {
        while (a > MathF.PI) a -= MathF.PI * 2f;
        while (a < -MathF.PI) a += MathF.PI * 2f;
        return a;
    }
}
