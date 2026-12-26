namespace SchoolRush.Core;

/// <summary>Who a body belongs to, for deciding what it bumps into.</summary>
public enum BodyLayer
{
    Player,
    /// <summary>A player mid dodge roll. Rolls pass through people, which is the way out of any corner.</summary>
    RollingPlayer,
    Enemy,
    /// <summary>An enemy mid charge. Contact is handled as a hit, not as a bump.</summary>
    ChargingEnemy,
    Bystander,
    /// <summary>Danny while following.</summary>
    Follower,
    Downed
}

public enum BodyContact
{
    Ignore,
    /// <summary>Slides past, slower. Never stops anyone.</summary>
    Nudge,
    Block
}

/// <summary>
/// Foot circles for people. Walls and props stay with <see cref="ZoneCollision"/>; this only keeps
/// people from standing inside each other. Every push goes through ZoneCollision.Move, so nobody
/// can be shoved into something solid.
/// </summary>
public static class ActorBodies
{
    public const float Radius = 0.3f;
    public const float ContactDistance = Radius * 2f;

    private const int SeparationPasses = 3;
    private const float EnemyYield = 0.35f;
    private const float BossYield = 0.2f;

    /// <summary>The whole body layer matrix. Both orders give the same answer.</summary>
    public static BodyContact Between(BodyLayer a, BodyLayer b)
    {
        if (a > b) (a, b) = (b, a);
        return (a, b) switch
        {
            (BodyLayer.Player, BodyLayer.Enemy) => BodyContact.Block,
            (BodyLayer.Enemy, BodyLayer.Enemy) => BodyContact.Block,
            (BodyLayer.Player, BodyLayer.Player) => BodyContact.Nudge,
            (BodyLayer.Player, BodyLayer.Bystander) => BodyContact.Nudge,
            (BodyLayer.Player, BodyLayer.Follower) => BodyContact.Nudge,
            _ => BodyContact.Ignore
        };
    }

    public static BodyLayer LayerOf(CombatEnemy enemy) =>
        enemy.AiState == EnemyAiState.Dash ? BodyLayer.ChargingEnemy : BodyLayer.Enemy;

    public static BodyLayer LayerOf(PlayerCombatState player) =>
        player.Downed ? BodyLayer.Downed : player.DodgeTimer > 0f ? BodyLayer.RollingPlayer : BodyLayer.Player;

    /// <summary>Pushes overlapping fighters apart after everyone has moved.</summary>
    public static void SeparateFighters(CombatState combat, IReadOnlyList<PlayerState> players, ZoneDefinition zone, IReadOnlyList<WorldRect> colliders)
    {
        for (var pass = 0; pass < SeparationPasses; pass++)
        {
            for (var i = 0; i < combat.Enemies.Count; i++)
            {
                var a = combat.Enemies[i];
                if (!a.IsAlive) continue;
                var layer = LayerOf(a);

                for (var j = i + 1; j < combat.Enemies.Count; j++)
                {
                    var b = combat.Enemies[j];
                    if (!b.IsAlive || Between(layer, LayerOf(b)) != BodyContact.Block) continue;
                    if (Separate(zone, colliders, (a.WorldX, a.WorldY), (b.WorldX, b.WorldY), 0.5f, i + j) is not { } apart) continue;
                    (a.WorldX, a.WorldY) = apart.A;
                    (b.WorldX, b.WorldY) = apart.B;
                }

                foreach (var p in players)
                {
                    if (Between(LayerOf(combat.GetOrCreatePlayerCombat(p.PlayerId)), layer) != BodyContact.Block) continue;
                    if (Separate(zone, colliders, (a.WorldX, a.WorldY), (p.WorldX, p.WorldY), a.IsBoss ? BossYield : EnemyYield, i) is not { } apart) continue;
                    (a.WorldX, a.WorldY) = apart.A;
                    (p.WorldX, p.WorldY) = apart.B;
                }
            }
        }
    }

    private static ((float X, float Y) A, (float X, float Y) B)? Separate(
        ZoneDefinition zone,
        IReadOnlyList<WorldRect> colliders,
        (float X, float Y) a,
        (float X, float Y) b,
        float shareOfA,
        int seed)
    {
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        var dist = CombatSystem.Hypot(dx, dy);
        var overlap = ContactDistance - dist;
        if (overlap <= 0.001f) return null;
        var angle = seed * 2.4f;
        var (nx, ny) = dist > 0.01f ? (dx / dist, dy / dist) : (MathF.Cos(angle), MathF.Sin(angle));

        var (movedA, gotA) = Push(zone, colliders, a, -nx, -ny, overlap * shareOfA);
        var (movedB, gotB) = Push(zone, colliders, b, nx, ny, overlap - gotA);
        // Whoever has their back to a wall gives nothing, so the other one gives the rest.
        var left = overlap - gotA - gotB;
        if (left > 0.001f) (movedA, _) = Push(zone, colliders, movedA, -nx, -ny, left);
        return (movedA, movedB);
    }

    private static ((float X, float Y) At, float Travel) Push(
        ZoneDefinition zone,
        IReadOnlyList<WorldRect> colliders,
        (float X, float Y) from,
        float nx,
        float ny,
        float distance)
    {
        if (distance <= 0f) return (from, 0f);
        var to = ZoneCollision.Move(zone, from.X, from.Y, nx * distance, ny * distance, colliders);
        return (to, Math.Max(0f, (to.X - from.X) * nx + (to.Y - from.Y) * ny));
    }

    /// <summary>
    /// Steers a player around someone standing still. Walking straight at a person slides to one side;
    /// where there is no room to go round, the player slows and squeezes past. The inward push is always
    /// weaker than the player's own speed, so a person in a doorway can never seal it.
    /// </summary>
    public static (float X, float Y) NudgePast(
        ZoneDefinition zone,
        IReadOnlyList<WorldRect> colliders,
        float x,
        float y,
        float moveX,
        float moveY,
        float speed,
        float otherX,
        float otherY,
        float dt)
    {
        var dx = x - otherX;
        var dy = y - otherY;
        var dist = CombatSystem.Hypot(dx, dy);
        if (dist >= ContactDistance) return (x, y);
        var press = Math.Min(1f, (ContactDistance - dist) / ContactDistance * 4f);
        var (nx, ny) = dist > 0.01f ? (dx / dist, dy / dist) : (0f, 1f);

        if (speed > 0f && moveX * nx + moveY * ny < 0f)
        {
            var side = moveX * dy - moveY * dx >= 0f ? 1f : -1f;
            (x, y) = ZoneCollision.Move(zone, x, y, -moveY * side * speed * press * dt, moveX * side * speed * press * dt, colliders);
            var back = speed * 0.72f * press * dt;
            return ZoneCollision.Move(zone, x, y, -moveX * back, -moveY * back, colliders);
        }

        const float driftSpeed = 2.2f;
        var drift = Math.Min(ContactDistance - dist, driftSpeed * dt);
        return ZoneCollision.Move(zone, x, y, nx * drift, ny * drift, colliders);
    }

    /// <summary>Applies every nudge the layer matrix asks for to one exploring player.</summary>
    public static void NudgeExplorer(
        GameState state,
        PlayerState player,
        ZoneDefinition zone,
        IReadOnlyList<WorldRect> colliders,
        float moveX,
        float moveY,
        float speed,
        float dt)
    {
        foreach (var npc in state.Npcs)
        {
            if (npc.Zone != player.Zone || IsFollowing(state, npc.Id) || state.Scene?.Hides(npc.Id) == true) continue;
            if (Between(BodyLayer.Player, BodyLayer.Bystander) != BodyContact.Nudge) continue;
            (player.WorldX, player.WorldY) = NudgePast(zone, colliders, player.WorldX, player.WorldY, moveX, moveY, speed, npc.WorldX, npc.WorldY, dt);
        }

        foreach (var passer in state.Passersby)
        {
            if (passer.Zone != player.Zone) continue;
            (player.WorldX, player.WorldY) = NudgePast(zone, colliders, player.WorldX, player.WorldY, moveX, moveY, speed, passer.WorldX, passer.WorldY, dt);
        }

        foreach (var animal in player.Zone == ZoneId.SchoolGarden && state.Scene == null ? AnimalSystem.Residents(state) : [])
            (player.WorldX, player.WorldY) = NudgePast(zone, colliders, player.WorldX, player.WorldY, moveX, moveY, speed, animal.WorldX, animal.WorldY, dt);

        foreach (var actor in state.Scene?.Actors ?? [])
        {
            if (!actor.InTheWay) continue;
            (player.WorldX, player.WorldY) = NudgePast(zone, colliders, player.WorldX, player.WorldY, moveX, moveY, speed, actor.X, actor.Y, dt);
        }

        // Partners walk through each other; only the one standing still makes room.
        if (speed > 0f) return;
        foreach (var other in state.Players)
        {
            if (other.PlayerId == player.PlayerId || !other.IsConnected || other.Zone != player.Zone) continue;
            (player.WorldX, player.WorldY) = NudgePast(zone, colliders, player.WorldX, player.WorldY, 0f, 0f, 0f, other.WorldX, other.WorldY, dt);
        }
    }

    public static bool IsFollowing(GameState state, NpcId id) =>
        id == state.Sidekick.NpcId && state.Mode == MultiplayerMode.Solo && state.Sidekick.Recruited && state.Sidekick.Following;
}
