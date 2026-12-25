namespace SchoolRush.Core;

public enum PhysicsLayer { Solid, Feet, Door, Reach, SortLine, Facing, Path, Strike }

/// <summary>One mark of the physics view, in zone tiles.</summary>
public abstract record PhysicsMark(PhysicsLayer Layer)
{
    public sealed record Box(PhysicsLayer Layer, WorldRect Area) : PhysicsMark(Layer);

    public sealed record Circle(PhysicsLayer Layer, float X, float Y, float Radius) : PhysicsMark(Layer);

    public sealed record Line(PhysicsLayer Layer, float FromX, float FromY, float ToX, float ToY, bool Arrow = false) : PhysicsMark(Layer);

    /// <summary>The ground an attack will hit, where feet stand.</summary>
    public sealed record Strike(StrikeShape Shape) : PhysicsMark(PhysicsLayer.Strike);
}

/// <summary>
/// Everything the simulation goes by in the player's zone, taken from the same rules it moves people with, so what this
/// shows is what is really there.
/// </summary>
public static class PhysicsView
{
    private const float FacingLength = 0.8f;
    private const float SpotRadius = 0.12f;

    public static readonly IReadOnlyList<(PhysicsLayer Layer, string Meaning)> Legend =
    [
        (PhysicsLayer.Solid, "Solid"),
        (PhysicsLayer.Feet, "Feet and body"),
        (PhysicsLayer.Door, "Door"),
        (PhysicsLayer.Reach, "Talk and use"),
        (PhysicsLayer.SortLine, "Sort line"),
        (PhysicsLayer.Facing, "Facing"),
        (PhysicsLayer.Path, "Path and sight"),
        (PhysicsLayer.Strike, "Attack")
    ];

    public static List<PhysicsMark> Marks(GameState state)
    {
        var marks = new List<PhysicsMark>();
        var here = state.LocalPlayer.Zone;
        var zone = WillowCreekWorld.GetZone(here);
        var colliders = ZoneCollision.GetColliders(zone, state);
        AddWalls(zone, marks);
        foreach (var solid in colliders) marks.Add(new PhysicsMark.Box(PhysicsLayer.Solid, solid));
        foreach (var portal in zone.Portals) marks.Add(new PhysicsMark.Box(PhysicsLayer.Door, portal.TriggerRect));
        foreach (var prop in PropLayout.For(zone, state)) AddProp(state, prop, marks);
        foreach (var student in WillowCreekWorld.SeatedClassmates(here, state)) AddSortLine(student.WorldX, student.WorldY, marks);
        AddPeople(state, here, marks);
        if (state.CurfewPatrol.Active && state.CurfewPatrol.Zone == here) AddPatrol(state, zone, marks);
        if (state.Combat is { Active: true } combat && combat.Zone == here) AddFight(state, combat, zone, colliders, marks);
        foreach (var player in state.Players.Where(p => p.IsConnected && p.Zone == here)) AddPerson(player.WorldX, player.WorldY, player.Facing, marks);

        var me = state.LocalPlayer;
        marks.Add(new PhysicsMark.Circle(PhysicsLayer.Reach, me.WorldX, me.WorldY, Constants.InteractRadius));
        var prompt = state.Scene != null ? SceneDirector.Prompt(state, me.PlayerId) : RpgSimulation.FindNearbyInteractable(state, me.PlayerId);
        if (prompt != null) marks.Add(new PhysicsMark.Line(PhysicsLayer.Reach, me.WorldX, me.WorldY, prompt.WorldX, prompt.WorldY));
        return marks;
    }

    /// <summary>Where the player is, in numbers.</summary>
    public static string[] Numbers(GameState state)
    {
        var me = state.LocalPlayer;
        return
        [
            me.Zone.ToString(),
            FormattableString.Invariant($"x {me.WorldX:0.00}  y {me.WorldY:0.00}"),
            FormattableString.Invariant($"sort {WorldGeometry.ActorSortY(me.WorldY):0.00}  facing {me.Facing}")
        ];
    }

    private static void AddWalls(ZoneDefinition zone, List<PhysicsMark> marks)
    {
        for (var y = 0; y < zone.Height; y++)
        {
            for (var x = 0; x < zone.Width; x++)
            {
                var from = x;
                while (x < zone.Width && !ZoneCollision.IsWalkableTile(zone, x, y)) x++;
                if (x > from) marks.Add(new PhysicsMark.Box(PhysicsLayer.Solid, new(from, y, x - from, 1f)));
            }
        }
    }

    private static void AddProp(GameState state, ZoneProp prop, List<PhysicsMark> marks)
    {
        if (prop.Interactive && state.Scene == null) marks.Add(new PhysicsMark.Circle(PhysicsLayer.Reach, prop.CenterX, prop.CenterY, SpotRadius));
        if (prop.Definition.Mount != PropMount.Floor) return;
        foreach (var part in prop.View.Parts)
        {
            var art = prop.PartRect(part);
            var y = prop.SortY(part);
            marks.Add(new PhysicsMark.Line(PhysicsLayer.SortLine, art.X / (float)Constants.TileSize, y, art.Right / (float)Constants.TileSize, y));
        }
    }

    private static void AddPeople(GameState state, ZoneId here, List<PhysicsMark> marks)
    {
        var dannyFollows = state.Mode == MultiplayerMode.Solo && state.Sidekick is { Recruited: true, Following: true };
        var inFight = state.Combat is { Active: true } combat && combat.Zone == here;
        foreach (var npc in state.Npcs)
        {
            if (npc.Zone != here || state.Scene?.Hides(npc.Id) == true || dannyFollows && npc.Id == state.Sidekick.NpcId) continue;
            // Someone who is fighting is drawn as the fighter they are.
            if (inFight && (npc.Id == NpcId.ViperCrane || npc.Id == NpcId.Rocco && state.Combat!.EncounterId is CombatEncounterId.EarlyBullyAmbush or CombatEncounterId.RooftopShowdown)) continue;
            AddPerson(npc.WorldX, npc.WorldY, npc.Facing, marks);
            if (state.Scene == null) marks.Add(new PhysicsMark.Circle(PhysicsLayer.Reach, npc.WorldX, npc.WorldY, SpotRadius));
            var goal = WillowCreekWorld.ScheduledPlacement(npc.Id, state);
            if (npc.WalkSeconds != 0f && goal.Zone == here) AddPath(npc.WorldX, npc.WorldY, [new(goal.X, goal.Y)], marks);
        }
        foreach (var passer in state.Passersby.Where(p => p.Zone == here)) AddPerson(passer.WorldX, passer.WorldY, passer.Facing, marks);
        if (dannyFollows && state.Sidekick.Zone == here && state.Scene?.Hides(NpcId.Danny) != true)
        {
            var danny = state.Sidekick;
            AddPerson(danny.WorldX, danny.WorldY, danny.Facing, marks);
            AddPath(danny.WorldX, danny.WorldY, [new(state.LocalPlayer.WorldX, state.LocalPlayer.WorldY)], marks);
        }
        foreach (var actor in state.Scene?.Actors ?? [])
        {
            if (actor.Look.Sheet is CastSheet.Unseen or CastSheet.SetPiece) continue;
            AddPerson(actor.X, actor.Y, actor.Facing, marks);
            AddPath(actor.X, actor.Y, actor.Path, marks);
        }
        foreach (var target in SceneDirector.TalkTargets(state)) marks.Add(new PhysicsMark.Circle(PhysicsLayer.Reach, target.X, target.Y, SpotRadius));
    }

    private static void AddFight(GameState state, CombatState combat, ZoneDefinition zone, List<WorldRect> colliders, List<PhysicsMark> marks)
    {
        foreach (var enemy in combat.Enemies.Where(e => e.IsAlive))
        {
            if (enemy.AiState is EnemyAiState.Windup or EnemyAiState.Dash) marks.Add(new PhysicsMark.Strike(CombatShapes.ForEnemy(enemy, zone, colliders)));
            AddPerson(enemy.WorldX, enemy.WorldY, enemy.Facing, marks);
        }
        if (combat.Fair is { } fair)
        {
            foreach (var person in FairRounds.People(state, fair)) AddPerson(person.X, person.Y, person.Facing, marks);
        }
        if (combat.FairMaze is not { } maze) return;
        foreach (var band in maze.MarchingBands) AddHazard(band.WorldX, band.WorldY, SchoolFairMaze.BandReach, marks);
        AddHazard(maze.DunkTankX, maze.DunkTankY, SchoolFairMaze.DunkPadRadius, marks);
        AddHazard(maze.ConfettiCannonX, maze.ConfettiCannonY - SchoolFairMaze.BurstAhead, SchoolFairMaze.BurstRadius, marks);
    }

    /// <summary>Hazards measure from where people are, and this view marks people at their feet.</summary>
    private static void AddHazard(float x, float y, float radius, List<PhysicsMark> marks) =>
        marks.Add(new PhysicsMark.Circle(PhysicsLayer.Strike, x, WorldGeometry.FootY(y), radius));

    private static void AddPatrol(GameState state, ZoneDefinition zone, List<PhysicsMark> marks)
    {
        var patrol = state.CurfewPatrol;
        var next = CurfewStealth.PatrolWaypoints[patrol.WaypointIndex % CurfewStealth.PatrolWaypoints.Length];
        AddPath(patrol.WorldX, patrol.WorldY, [new(next.X, next.Y)], marks);
        var sight = CurfewStealth.ComputeFlashlightConePoints(patrol, zone, state, range: CurfewStealth.EffectiveDetectionRange(state, state.LocalPlayer));
        for (var i = 0; i < sight.Count; i++)
        {
            var (from, to) = (sight[i], sight[(i + 1) % sight.Count]);
            marks.Add(new PhysicsMark.Line(PhysicsLayer.Path, from.X, from.Y, to.X, to.Y));
        }
    }

    private static void AddPerson(float x, float y, Direction facing, List<PhysicsMark> marks)
    {
        var foot = WorldGeometry.FootY(y);
        var (dx, dy) = CombatSystem.DirectionVector(facing);
        marks.Add(new PhysicsMark.Box(PhysicsLayer.Feet, WorldGeometry.FootBox(x, y)));
        marks.Add(new PhysicsMark.Circle(PhysicsLayer.Feet, x, foot, ActorBodies.Radius));
        AddSortLine(x, y, marks);
        marks.Add(new PhysicsMark.Line(PhysicsLayer.Facing, x, foot, x + dx * FacingLength, foot + dy * FacingLength, Arrow: true));
    }

    private static void AddSortLine(float x, float y, List<PhysicsMark> marks) =>
        marks.Add(new PhysicsMark.Line(PhysicsLayer.SortLine, x - 0.5f, WorldGeometry.ActorSortY(y), x + 0.5f, WorldGeometry.ActorSortY(y)));

    private static void AddPath(float x, float y, IReadOnlyList<ScenePoint> path, List<PhysicsMark> marks)
    {
        for (var i = 0; i < path.Count; i++)
        {
            marks.Add(new PhysicsMark.Line(PhysicsLayer.Path, x, WorldGeometry.FootY(y), path[i].X, WorldGeometry.FootY(path[i].Y), Arrow: i == path.Count - 1));
            (x, y) = (path[i].X, path[i].Y);
        }
    }
}
