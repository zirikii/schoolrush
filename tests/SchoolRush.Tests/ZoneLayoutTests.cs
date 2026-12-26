using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class ZoneLayoutTests
{
    private static readonly MilestoneId[] Story = Enum.GetValues<MilestoneId>();

    /// <summary>A fresh campaign with the first few story steps done, at a given day and hour.</summary>
    private static GameState At(int stepsDone, DayOfWeekId day, int hour)
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        for (var i = 0; i < stepsDone; i++) CaseBoard.CompleteMilestone(state, Story[i], 0);
        state.Clock.DayOfWeek = day;
        state.Clock.MinuteOfDay = hour * 60;
        RpgSimulation.RefreshNpcSchedules(state);
        return state;
    }

    private static IEnumerable<GameState> EveryStoryStepAndHour()
    {
        foreach (var day in new[] { DayOfWeekId.Mon, DayOfWeekId.Sat })
        {
            for (var steps = 0; steps <= Story.Length; steps++)
            {
                for (var hour = 0; hour < 24; hour++) yield return At(steps, day, hour);
            }
        }
    }

    [Fact]
    public void EveryUsablePropDoorwayAndPersonIsReachableInEveryZone()
    {
        foreach (var state in EveryStoryStepAndHour())
        {
            foreach (var zoneId in Enum.GetValues<ZoneId>())
            {
                var zone = WillowCreekWorld.GetZone(zoneId);
                var colliders = ZoneCollision.GetColliders(zone, state);
                var where = $"{zoneId} at {state.Clock.Hour}:00";
                Assert.False(ZoneCollision.FeetBlocked(zone, zone.DefaultSpawnX, zone.DefaultSpawnY, colliders), $"{where}: arrival spot is blocked");
                var reach = ZoneCollision.Distances(zone, ZoneCollision.NavGrid(zone, colliders), ZoneCollision.FootTile(zone, zone.DefaultSpawnX, zone.DefaultSpawnY));

                foreach (var prop in PropLayout.For(zone, state).Where(p => p.Interactive))
                    Assert.True(DormCustomization.CanBeUsed(prop, reach), $"{where}: can't get to {prop.Id}");

                foreach (var portal in zone.Portals)
                {
                    var open = false;
                    for (var y = portal.TileY; y < portal.TileY + portal.TileH; y++)
                    {
                        for (var x = portal.TileX; x < portal.TileX + portal.TileW; x++) open |= reach[x, y] >= 0;
                    }
                    var gateShut = PropLayout.For(zone, state).Any(p => p.Kind == PropKind.ShedGate) && portal.TargetZone == ZoneId.GangHangout;
                    Assert.True(open != gateShut, $"{where}: doorway to {portal.TargetZone} should be {(gateShut ? "shut" : "reachable")}");

                    var target = WillowCreekWorld.GetZone(portal.TargetZone);
                    Assert.False(ZoneCollision.FeetBlocked(target, portal.TargetX, portal.TargetY, ZoneCollision.GetColliders(target, state)),
                        $"{where}: arriving in {portal.TargetZone} puts the player inside something");
                }

                foreach (var npc in state.Npcs.Where(n => n.Zone == zoneId))
                {
                    Assert.True(npc.Seated || !ZoneCollision.FeetBlocked(zone, npc.WorldX, npc.WorldY, colliders), $"{where}: {npc.Name} stands inside something");
                    Assert.True(CanTalkTo(reach, npc), $"{where}: can't get to {npc.Name}");
                }
            }
        }
    }

    [Fact]
    public void NothingCanBeUsedOrTalkedToThroughAWall()
    {
        foreach (var hour in new[] { 9, 14, 22 })
        {
            foreach (var zoneId in Enum.GetValues<ZoneId>())
            {
                var state = At(0, DayOfWeekId.Mon, hour);
                var zone = WillowCreekWorld.GetZone(zoneId);
                var colliders = ZoneCollision.GetColliders(zone, state);
                var player = state.LocalPlayer;
                player.Zone = zoneId;
                for (var y = 1f; y < zone.Height; y += 0.25f)
                {
                    for (var x = 0.5f; x < zone.Width; x += 0.25f)
                    {
                        if (ZoneCollision.FeetBlocked(zone, x, y, colliders)) continue;
                        (player.WorldX, player.WorldY) = (x, y);
                        if (RpgSimulation.FindNearbyInteractable(state, 0) is not { } prompt) continue;
                        var prop = zone.Props.FirstOrDefault(p => p.Id == prompt.PropId);
                        // Something that hangs on a wall is reached from the floor below it.
                        var toY = prop?.Definition.Mount == PropMount.Wall ? prop.TileY + prop.TileH + 0.2f - WorldGeometry.FootBelow : prompt.WorldY;
                        Assert.True(ZoneSweeps.HasClearLine(zone, x, y, prompt.WorldX, toY, []), $"{zoneId} at {hour}:00: '{prompt.Label}' from ({x}, {y})");
                    }
                }
            }
        }
    }

    [Fact]
    public void TheHallwayNoticeBoardIsReadFromTheHallwayOnly()
    {
        var state = At(0, DayOfWeekId.Sat, 14);
        var player = state.LocalPlayer;
        player.Zone = ZoneId.ClassroomsHallway;
        (player.WorldX, player.WorldY) = (10f, 11f);
        Assert.True(RpgSimulation.FindNearbyInteractable(state, 0) is { PropId: "hall_notice" });
        var board = WillowCreekWorld.GetZone(player.Zone).Props.Single(p => p.Id == "hall_notice");
        Assert.False(PropLayout.IsWithinReach(WillowCreekWorld.GetZone(player.Zone), board, 10.5f, 8.4f));
    }

    [Fact]
    public void ABenchIsUsedFromTheFrontNotFromBehind()
    {
        var zone = WillowCreekWorld.GetZone(ZoneId.Courtyard);
        var bench = zone.Props.Single(p => p.Id == "courtyard_bench");
        Assert.True(PropLayout.IsWithinReach(zone, bench, bench.CenterX, WorldGeometry.WorldYForFoot(12.4f)));
        Assert.False(PropLayout.IsWithinReach(zone, bench, bench.CenterX, WorldGeometry.WorldYForFoot(11.2f)));
    }

    [Fact]
    public void NobodyWalksThroughAnEmptyChair()
    {
        var state = At(0, DayOfWeekId.Sat, 14);
        var zone = WillowCreekWorld.GetZone(ZoneId.ClassroomsHallway);
        var colliders = ZoneCollision.GetColliders(zone, state);
        foreach (var chair in zone.Props.Where(p => p.Kind == PropKind.HomeroomChair))
        {
            var y = WorldGeometry.WorldYForFoot(chair.TileY + 0.7f);
            var (stopped, _) = ZoneCollision.Move(zone, chair.CenterX + 1f, y, -2f, 0f, colliders);
            Assert.True(stopped > chair.CenterX, $"walked through {chair.Id}");
        }
    }

    [Fact]
    public void WallPropsFitOnTheWallTheyHangOn()
    {
        foreach (var zoneId in Enum.GetValues<ZoneId>())
        {
            var zone = WillowCreekWorld.GetZone(zoneId);
            foreach (var prop in zone.Props.Where(p => p.Definition.Mount == PropMount.Wall && p.Facing == Direction.S))
            {
                foreach (var part in prop.View.Parts)
                {
                    var art = prop.PartRect(part);
                    for (var x = art.X / 32; x <= (art.Right - 1) / 32; x++)
                        Assert.True(art.Y >= 0 && WillowCreekWorld.IsWallTile(zone.TileAt(x, art.Y / 32)), $"{prop.Id} sticks up past the top of its wall");
                }
            }
        }
    }

    private static bool CanTalkTo(int[,] reach, NpcState npc)
    {
        for (var y = 0; y < reach.GetLength(1); y++)
        {
            for (var x = 0; x < reach.GetLength(0); x++)
            {
                if (reach[x, y] < 0) continue;
                var dx = x + 0.5f - npc.WorldX;
                var dy = WorldGeometry.WorldYForFoot(y + 0.5f) - npc.WorldY;
                if (dx * dx + dy * dy <= 1.2f * 1.2f) return true;
            }
        }
        return false;
    }

    [Fact]
    public void PropsInAZoneDoNotOverlap()
    {
        foreach (var zoneId in Enum.GetValues<ZoneId>())
        {
            var zone = WillowCreekWorld.GetZone(zoneId);
            for (var i = 0; i < zone.Props.Count; i++)
            {
                for (var j = i + 1; j < zone.Props.Count; j++)
                {
                    if (zone.Props[i].Tiers is { } tiers && zone.Props[j].Tiers is { } others && !tiers.CanMeet(others)) continue;
                    Assert.False(zone.Props[i].Footprint.Intersects(zone.Props[j].Footprint), $"{zone.Props[i].Id} overlaps {zone.Props[j].Id}");
                }
            }
        }
    }

    [Fact]
    public void WallPropsHangOnWallsAndFloorPropsStandOnTheFloor()
    {
        foreach (var zoneId in Enum.GetValues<ZoneId>())
        {
            var zone = WillowCreekWorld.GetZone(zoneId);
            foreach (var prop in zone.Props)
            {
                var onWall = prop.Definition.Mount == PropMount.Wall;
                for (var y = prop.TileY; y < prop.TileY + prop.TileH; y++)
                {
                    for (var x = prop.TileX; x < prop.TileX + prop.TileW; x++)
                    {
                        Assert.True(WillowCreekWorld.IsWallTile(zone.TileAt(x, y)) == onWall, $"{prop.Id} at ({x},{y}) should be on {(onWall ? "a wall" : "the floor")}");
                    }
                }
            }
        }
    }

    [Fact]
    public void WalkingAtRandomNeverEntersAnythingSolid()
    {
        var random = new Random(204);
        var state = At(0, DayOfWeekId.Mon, 10);
        foreach (var zoneId in Enum.GetValues<ZoneId>())
        {
            var zone = WillowCreekWorld.GetZone(zoneId);
            var colliders = ZoneCollision.GetColliders(zone, state);
            var (x, y) = (zone.DefaultSpawnX, zone.DefaultSpawnY);
            for (var leg = 0; leg < 400; leg++)
            {
                var angle = random.NextSingle() * MathF.Tau;
                for (var step = 0; step < 25; step++)
                {
                    (x, y) = ZoneCollision.Move(zone, x, y, MathF.Cos(angle) * 0.12f, MathF.Sin(angle) * 0.12f, colliders);
                    Assert.False(ZoneCollision.FeetBlocked(zone, x, y, colliders), $"{zoneId}: walked into something at ({x:0.00}, {y:0.00})");
                }
            }
        }
    }

    [Fact]
    public void StudentsSitBehindTheirDesksFacingTheTeacherOnSchoolMornings()
    {
        var state = At(0, DayOfWeekId.Mon, 9);
        var classroom = WillowCreekWorld.GetZone(ZoneId.ClassroomsHallway);
        var seated = WillowCreekWorld.SeatedClassmates(ZoneId.ClassroomsHallway, state);
        var danny = state.Npcs.First(n => n.Id == NpcId.Danny);
        Assert.True(danny.Seated);

        var teacher = state.Npcs.First(n => n.Id == NpcId.MsMercer);
        var seats = seated.Select(s => (s.WorldX, s.WorldY, s.Facing)).Append((danny.WorldX, danny.WorldY, danny.Facing)).ToList();
        var desks = classroom.Props.Where(p => p.Kind == PropKind.HomeroomDesk).ToList();
        Assert.Equal(desks.Count, seats.Count);
        foreach (var desk in desks)
        {
            Assert.Equal(Direction.N, desk.Facing);
            var (x, y, facing) = seats.Single(s => MathF.Abs(s.WorldX - desk.CenterX) < 0.1f && s.WorldY > desk.TileY && s.WorldY < desk.TileY + 2);
            Assert.Equal(Direction.N, facing);
            Assert.True(teacher.WorldY < y, "the teacher should be in front of the class");
            Assert.True(WorldGeometry.ActorSortY(y) > desk.SortY(desk.View.Parts[0]), "a student should sit in front of the desk, not under it");
        }

        Assert.Empty(WillowCreekWorld.SeatedClassmates(ZoneId.ClassroomsHallway, At(0, DayOfWeekId.Mon, 14)));
        Assert.Empty(WillowCreekWorld.SeatedClassmates(ZoneId.ClassroomsHallway, At(0, DayOfWeekId.Sat, 9)));
    }

    [Fact]
    public void APlayerStandingOnASeatIsMovedAsideWhenClassStarts()
    {
        var state = At(0, DayOfWeekId.Mon, 14);
        var seat = WillowCreekWorld.SeatedClassmates(ZoneId.ClassroomsHallway, At(0, DayOfWeekId.Mon, 9))[0];
        var player = state.LocalPlayer;
        (player.Zone, player.WorldX, player.WorldY) = (ZoneId.ClassroomsHallway, seat.WorldX, seat.WorldY);

        state.Clock.DayOfWeek = DayOfWeekId.Tue;
        state.Clock.MinuteOfDay = 8 * 60;
        RpgSimulation.RefreshNpcSchedules(state);

        var zone = WillowCreekWorld.GetZone(player.Zone);
        Assert.False(ZoneCollision.FeetBlocked(zone, player.WorldX, player.WorldY, ZoneCollision.GetColliders(zone, state)));
    }

    [Fact]
    public void NobodyIsSealedInByAPersonAndFurniture()
    {
        foreach (var steps in new[] { 0, 1, Story.Length - 1, Story.Length })
        {
            foreach (var hour in new[] { 9, 14, 18, 21 })
            {
                var layout = At(steps, DayOfWeekId.Mon, hour);
                foreach (var npc in layout.Npcs)
                {
                    var zone = WillowCreekWorld.GetZone(npc.Zone);
                    var colliders = ZoneCollision.GetColliders(zone, layout);
                    var grid = ZoneCollision.NavGrid(zone, colliders);
                    var spawn = ZoneCollision.FootTile(zone, zone.DefaultSpawnX, zone.DefaultSpawnY);
                    var reach = ZoneCollision.Distances(zone, grid, spawn);
                    var clear = (bool[,])grid.Clone();
                    for (var y = 0; y < zone.Height; y++)
                    {
                        for (var x = 0; x < zone.Width; x++)
                        {
                            if (CombatSystem.Hypot(x + 0.5f - npc.WorldX, WorldGeometry.WorldYForFoot(y + 0.5f) - npc.WorldY) < 1.2f) clear[x, y] = false;
                        }
                    }
                    var free = ZoneCollision.Distances(zone, clear, spawn);
                    for (var y = 0; y < zone.Height; y++)
                    {
                        for (var x = 0; x < zone.Width; x++)
                        {
                            var startY = WorldGeometry.WorldYForFoot(y + 0.5f);
                            if (reach[x, y] < 0 || free[x, y] >= 0) continue;
                            Assert.True(SqueezesOut(zone, colliders, free, x + 0.5f, startY, npc), $"{npc.Zone} at {hour}:00: {npc.Name} and the furniture trap a player at ({x},{y})");
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void SomeoneAtTheFarEndOfAPropCanAlwaysBeReached()
    {
        var stuck = new List<string>();
        foreach (var id in Enum.GetValues<ZoneId>())
        {
            var zone = WillowCreekWorld.GetZone(id);
            var layout = At(0, DayOfWeekId.Mon, 9);
            var colliders = ZoneCollision.GetColliders(zone, layout);
            var grid = ZoneCollision.NavGrid(zone, colliders);
            var reach = ZoneCollision.Distances(zone, grid, ZoneCollision.FootTile(zone, zone.DefaultSpawnX, zone.DefaultSpawnY));
            for (var y = 0; y < zone.Height; y++)
            {
                for (var x = 0; x + 1 < zone.Width; x++)
                {
                    if (reach[x, y] < 0 || reach[x + 1, y] < 0) continue;
                    foreach (var foot in new[] { y + 0.02f, y + 0.98f })
                    {
                        var atY = WorldGeometry.WorldYForFoot(foot);
                        float left = x + 0.05f, right = x + 1.95f;
                        if (ZoneCollision.FeetBlocked(zone, left, atY, colliders) || ZoneCollision.FeetBlocked(zone, right, atY, colliders)) continue;
                        if (!Reaches(zone, colliders, grid, right, atY, left, atY) || !Reaches(zone, colliders, grid, left, atY, right, atY)) stuck.Add($"{id} ({x},{foot:0.00})");
                    }
                }
            }
        }
        Assert.True(stuck.Count == 0, "Nobody can get round to " + string.Join(", ", stuck));
    }

    [Fact]
    public void SomeonePressedAgainstAPropFindsTheWayOut()
    {
        var stuck = new List<string>();
        foreach (var id in Enum.GetValues<ZoneId>())
        {
            var zone = WillowCreekWorld.GetZone(id);
            var layout = At(0, DayOfWeekId.Mon, 9);
            var colliders = ZoneCollision.GetColliders(zone, layout);
            var grid = ZoneCollision.NavGrid(zone, colliders);
            var reach = ZoneCollision.Distances(zone, grid, ZoneCollision.FootTile(zone, zone.DefaultSpawnX, zone.DefaultSpawnY));
            foreach (var prop in PropLayout.For(zone, layout))
            {
                foreach (var solid in prop.Colliders)
                {
                    float midX = solid.X + solid.W / 2, midFoot = solid.Y + solid.H / 2 + WorldGeometry.FootDepth / 2;
                    foreach (var (x, foot) in new[] { (solid.X - 0.3f, midFoot), (solid.Right + 0.3f, midFoot), (midX, solid.Y - 0.01f), (midX, solid.Bottom + WorldGeometry.FootDepth + 0.01f) })
                    {
                        var y = WorldGeometry.WorldYForFoot(foot);
                        if (ZoneCollision.FeetBlocked(zone, x, y, colliders)) continue;
                        var tile = ZoneCollision.FootTile(zone, x, y);
                        var besideOpenFloor = Enumerable.Range(-1, 3).Any(ox => Enumerable.Range(-1, 3).Any(oy =>
                            (ox == 0 || oy == 0) && tile.X + ox >= 0 && tile.X + ox < zone.Width && tile.Y + oy >= 0 && tile.Y + oy < zone.Height && reach[tile.X + ox, tile.Y + oy] >= 0));
                        if (besideOpenFloor && !Reaches(zone, colliders, grid, x, y, zone.DefaultSpawnX, zone.DefaultSpawnY, seconds: 10 + zone.Width / 2)) stuck.Add($"{id} {prop.Id} ({x:0.00},{foot:0.00})");
                    }
                }
            }
        }
        Assert.True(stuck.Count == 0, "Nobody finds the way out from " + string.Join(", ", stuck));
    }

    private static bool Reaches(ZoneDefinition zone, IReadOnlyList<WorldRect> colliders, bool[,] grid, float x, float y, float targetX, float targetY, int seconds = 6)
    {
        const float step = 2.4f / 60f;
        for (var i = 0; i < 60 * seconds; i++)
        {
            if (CombatSystem.Hypot(targetX - x, targetY - y) < 1f && ZoneSweeps.HasClearLine(zone, x, y, targetX, targetY, colliders)) return true;
            var (wx, wy) = ZoneCollision.NextWaypoint(zone, grid, x, y, targetX, targetY);
            var length = Math.Max(0.001f, CombatSystem.Hypot(wx - x, wy - y));
            (x, y) = ZoneCollision.Move(zone, x, y, (wx - x) / length * step, (wy - y) / length * step, colliders);
        }
        return false;
    }

    /// <summary>Tries every way a player could walk until one gets clear of the person.</summary>
    private static bool SqueezesOut(ZoneDefinition zone, IReadOnlyList<WorldRect> colliders, int[,] free, float startX, float startY, NpcState npc)
    {
        const float tick = 1f / 60f;
        const float speed = Constants.PlayerWalkSpeed;
        var seen = new HashSet<(int, int)>();
        var open = new Queue<(float X, float Y)>([(startX, startY)]);
        while (open.TryDequeue(out var from))
        {
            var tile = ZoneCollision.FootTile(zone, from.X, from.Y);
            if (free[tile.X, tile.Y] >= 0) return true;
            for (var direction = 0; direction < 8; direction++)
            {
                var angle = direction * MathF.PI / 4f;
                float dx = MathF.Cos(angle), dy = MathF.Sin(angle);
                var (x, y) = from;
                for (var i = 0; i < 6; i++)
                {
                    (x, y) = ZoneCollision.Move(zone, x, y, dx * speed * tick, dy * speed * tick, colliders);
                    (x, y) = ActorBodies.NudgePast(zone, colliders, x, y, dx, dy, speed, npc.WorldX, npc.WorldY, tick);
                }
                if (seen.Add(((int)MathF.Round(x * 20f), (int)MathF.Round(y * 20f)))) open.Enqueue((x, y));
            }
        }
        return false;
    }

    [Fact]
    public void ADodgeAlwaysGetsOutBetweenEnemiesAndFurniture()
    {
        foreach (var id in new[] { CombatEncounterId.RooftopShowdown, CombatEncounterId.GangHangoutRaid, CombatEncounterId.SchoolFairFinale })
        {
            var layout = NewFight(id);
            var zone = WillowCreekWorld.GetZone(layout.Combat!.Zone);
            var colliders = ZoneCollision.GetColliders(zone, layout);
            var grid = ZoneCollision.NavGrid(zone, colliders);
            for (var y = 0; y < zone.Height; y++)
            {
                for (var x = 0; x < zone.Width; x++)
                {
                    if (!grid[x, y]) continue;
                    float startX = x + 0.5f, startY = WorldGeometry.WorldYForFoot(y + 0.5f);
                    var escaped = Enumerable.Range(0, 8).Any(direction => DodgeDistance(id, zone, colliders, startX, startY, direction) > 1.2f);
                    Assert.True(escaped, $"{id}: enemies and furniture trap a player at ({x},{y})");
                }
            }
        }
    }

    [Fact]
    public void RoccosFinishingLeapLandsAroundEveryCourtyardProp()
    {
        var zone = WillowCreekWorld.GetZone(ZoneId.Courtyard);
        var layout = NewFight(CombatEncounterId.EarlyBullyAmbush);
        var colliders = ZoneCollision.GetColliders(zone, layout);
        var grid = ZoneCollision.NavGrid(zone, colliders);
        var reach = ZoneCollision.Distances(zone, grid, ZoneCollision.FootTile(zone, zone.DefaultSpawnX, zone.DefaultSpawnY));
        var spots = new List<(float X, float Y)>();
        for (var y = 0; y < zone.Height; y++)
            for (var x = 0; x < zone.Width; x++)
                if (reach[x, y] >= 0) spots.Add((x + 0.5f, WorldGeometry.WorldYForFoot(y + 0.5f)));
        var open = spots.ToList();
        // Pressed up against every solid from each side
        foreach (var solid in PropLayout.For(zone, layout).SelectMany(p => p.Colliders))
        {
            float midX = solid.X + solid.W / 2, midFoot = solid.Y + solid.H / 2 + WorldGeometry.FootDepth / 2;
            (float X, float Foot)[] sides = [(solid.X - 0.3f, midFoot), (solid.Right + 0.3f, midFoot), (midX, solid.Y - 0.02f), (midX, solid.Bottom + WorldGeometry.FootDepth + 0.02f)];
            spots.AddRange(sides.Select(s => (s.X, WorldGeometry.WorldYForFoot(s.Foot))).Where(s => !ZoneCollision.FeetBlocked(zone, s.X, s.Item2, colliders)));
        }
        Assert.True(spots.Count > open.Count + 10, "the courtyard's props should be part of this test");

        var start = layout.Combat!.Enemies[0];
        var fromSpots = open.Where((_, i) => i % 41 == 0).Prepend((start.WorldX, start.WorldY)).ToList();
        foreach (var from in fromSpots)
        {
            foreach (var at in spots)
            {
                var where = $"Rocco from ({from.Item1:0.0},{from.Item2:0.0}) at a player on ({at.X:0.0},{at.Y:0.0})";
                var state = NewFight(CombatEncounterId.EarlyBullyAmbush);
                var player = state.LocalPlayer;
                var combat = state.Combat!;
                var rocco = combat.Enemies[0];
                (rocco.WorldX, rocco.WorldY) = from;
                (player.WorldX, player.WorldY) = at;
                rocco.Hp = RoccoFinisher.MinimumHealth(rocco);
                // Straight to the end of the taunt
                combat.Finisher = new RoccoFinisherState { Elapsed = RoccoFinisher.TauntSeconds };
                var landed = false;
                for (var i = 0; combat.Active && i < 60 * 5; i++)
                {
                    RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = new(HotbarSelect: -1) }, 1f / 60f, [], 0f);
                    if (landed || combat.Finisher.Stage != RoccoFinisherStage.Flattened) continue;
                    landed = true;
                    Assert.True(combat.GetOrCreatePlayerCombat(0).Downed, $"{where}: not flattened");
                    Assert.True(CombatSystem.Hypot(rocco.WorldX - player.WorldX, rocco.WorldY - player.WorldY) < 1f, $"{where}: landed away from the player");
                    Assert.False(ZoneCollision.FeetBlocked(zone, rocco.WorldX, rocco.WorldY, colliders), $"{where}: landed inside something solid");
                }
                Assert.True(landed && !combat.Active, $"{where}: the fight never ended");
                Assert.False(ZoneCollision.FeetBlocked(zone, player.WorldX, player.WorldY, colliders), $"{where}: the player woke up inside something solid");
            }
        }
    }

    private static float DodgeDistance(CombatEncounterId id, ZoneDefinition zone, IReadOnlyList<WorldRect> colliders, float x, float y, int direction)
    {
        var state = NewFight(id);
        var player = state.LocalPlayer;
        (player.WorldX, player.WorldY) = (x, y);
        state.Combat!.FairMaze = null;
        // Crowd every open side with enemies that hold their ground.
        var crowd = state.Combat.Enemies.ToList();
        var sides = new[] { (0.62f, 0f), (-0.62f, 0f), (0f, 0.62f), (0f, -0.62f) }
            .Where(s => !ZoneCollision.FeetBlocked(zone, x + s.Item1, y + s.Item2, colliders)).ToList();
        for (var i = 0; i < crowd.Count; i++)
        {
            crowd[i].StunTimer = 10f;
            if (i >= sides.Count) state.Combat.Enemies.Remove(crowd[i]);
            else (crowd[i].WorldX, crowd[i].WorldY) = (x + sides[i].Item1, y + sides[i].Item2);
        }

        var angle = direction * MathF.PI / 4f;
        var input = new RpgInputState(
            Right: MathF.Cos(angle) > 0.4f, Left: MathF.Cos(angle) < -0.4f, Down: MathF.Sin(angle) > 0.4f, Up: MathF.Sin(angle) < -0.4f,
            DodgePressed: true, HotbarSelect: -1);
        for (var i = 0; i < 40; i++)
        {
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = input with { DodgePressed = i == 0 } }, 1f / 60f, [], 0f);
        }
        return CombatSystem.Hypot(player.WorldX - x, player.WorldY - y);
    }

    private static GameState NewFight(CombatEncounterId id)
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        CombatSystem.StartEncounter(state, id, 0);
        return state;
    }
}
