using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

/// <summary>
/// One or more checks per bug from the Act 1 physics audit, written only against API that predates the
/// fixes so the file can be dropped onto an older commit to see the bug.
/// </summary>
public class PhysicsRegressionTests
{
    private const float Tick = 1f / 60f;

    // ---- People have bodies -------------------------------------------------------------------

    [Fact]
    public void WalkingStraightAtSomeoneGoesAroundThem()
    {
        var state = Explore(ZoneId.Courtyard, 0f, 0f);
        var rocco = state.Npcs.First(n => n.Id == NpcId.Rocco);
        var p = state.GetPlayer(0);
        p.WorldX = rocco.WorldX - 1.6f;
        p.WorldY = rocco.WorldY;
        var closest = float.MaxValue;
        for (var i = 0; i < 90; i++)
        {
            Step(state, new RpgInputState(Right: true));
            closest = Math.Min(closest, Distance(p, rocco.WorldX, rocco.WorldY));
        }
        Assert.True(closest > 0.3f, $"Sam walked through Rocco (closest {closest:0.00} tiles)");
        Assert.True(p.WorldX > rocco.WorldX + 1f, "Rocco should not stop Sam from getting past");
    }

    [Fact]
    public void StandingInsideSomeoneDriftsApart()
    {
        var state = Explore(ZoneId.Courtyard, 0f, 0f);
        var rocco = state.Npcs.First(n => n.Id == NpcId.Rocco);
        var p = state.GetPlayer(0);
        p.WorldX = rocco.WorldX;
        p.WorldY = rocco.WorldY;
        for (var i = 0; i < 60; i++) Step(state, new RpgInputState());
        Assert.True(Distance(p, rocco.WorldX, rocco.WorldY) > 0.55f);
    }

    [Fact]
    public void EnemiesKeepApartWhenTheySurroundThePlayer()
    {
        var state = Fight(CombatEncounterId.GangHangoutRaid);
        var p = state.GetPlayer(0);
        for (var i = 0; i < 60 * 8; i++)
        {
            p.Hp = p.MaxHp;
            Step(state, new RpgInputState());
        }
        var enemies = state.Combat!.Enemies;
        for (var i = 0; i < enemies.Count; i++)
        {
            for (var j = i + 1; j < enemies.Count; j++)
            {
                var gap = CombatSystem.Hypot(enemies[i].WorldX - enemies[j].WorldX, enemies[i].WorldY - enemies[j].WorldY);
                Assert.True(gap > 0.5f, $"{enemies[i].Name} and {enemies[j].Name} are stacked ({gap:0.00} tiles)");
            }
        }
    }

    [Fact]
    public void EnemiesBlockWalkingButNotADodge()
    {
        float Cross(bool dodge)
        {
            var state = Fight(CombatEncounterId.RooftopShowdown);
            var p = state.GetPlayer(0);
            var rocco = state.Combat!.Enemies[0];
            rocco.WorldX = p.WorldX + 1f;
            rocco.WorldY = p.WorldY;
            rocco.StunTimer = 10f;
            var startX = rocco.WorldX;
            var closest = float.MaxValue;
            for (var i = 0; i < 20; i++)
            {
                Step(state, new RpgInputState(Right: true, DodgePressed: dodge && i == 0));
                closest = Math.Min(closest, Distance(p, rocco.WorldX, rocco.WorldY));
            }
            return dodge ? p.WorldX - startX : closest;
        }

        Assert.True(Cross(dodge: false) > 0.5f, "Walking should stop at Rocco's body");
        Assert.True(Cross(dodge: true) > 0.6f, "A dodge should come out on the far side of Rocco");
    }

    [Fact]
    public void ThreeEnemiesCannotHoldAPlayerInACorner()
    {
        var state = Fight(CombatEncounterId.GangHangoutRaid);
        var p = state.GetPlayer(0);
        var zone = WillowCreekWorld.GetZone(ZoneId.GangHangout);
        var colliders = ZoneCollision.GetColliders(zone, state);
        (p.WorldX, p.WorldY) = ZoneCollision.Move(zone, 2.5f, zone.Height - 2.5f, -3f, 3f, colliders);
        var (cornerX, cornerY) = (p.WorldX, p.WorldY);
        var spots = new[] { (0.6f, 0f), (0f, -0.6f), (0.45f, -0.45f) };
        for (var i = 0; i < 3; i++)
        {
            state.Combat!.Enemies[i].WorldX = cornerX + spots[i].Item1;
            state.Combat.Enemies[i].WorldY = cornerY + spots[i].Item2;
        }
        for (var i = 0; i < 90; i++)
        {
            p.Hp = p.MaxHp;
            Step(state, new RpgInputState(Up: true, Right: true, DodgePressed: i % 30 == 0));
        }
        Assert.True(Distance(p, cornerX, cornerY) > 2f, "A dodge must always get out of a corner");
    }

    [Fact]
    public void NobodyCanBeShovedIntoAWall()
    {
        var state = Fight(CombatEncounterId.GangHangoutRaid);
        var zone = WillowCreekWorld.GetZone(ZoneId.GangHangout);
        var colliders = ZoneCollision.GetColliders(zone, state);
        var p = state.GetPlayer(0);
        var rng = new Random(7);
        for (var i = 0; i < 60 * 40; i++)
        {
            p.Hp = p.MaxHp;
            foreach (var e in state.Combat!.Enemies) e.Hp = e.MaxHp;
            var roll = i / 20 % 8;
            Step(state, new RpgInputState(
                Up: roll is 0 or 1 or 7, Down: roll is 3 or 4 or 5, Left: roll is 5 or 6 or 7, Right: roll is 1 or 2 or 3,
                DodgePressed: rng.Next(40) == 0, HeavyAttackPressed: rng.Next(30) == 0, LightAttackPressed: rng.Next(12) == 0));
            Assert.False(ZoneCollision.FeetBlocked(zone, p.WorldX, p.WorldY, colliders), $"Sam is inside something solid at tick {i}");
            foreach (var e in state.Combat.Enemies)
                Assert.False(ZoneCollision.FeetBlocked(zone, e.WorldX, e.WorldY, colliders), $"{e.Name} is inside something solid at tick {i}");
        }
    }

    // ---- Charges and swings -------------------------------------------------------------------

    [Fact]
    public void ChargesCrossTheGroundInsteadOfJumping()
    {
        foreach (var move in new[] { EnemyMoveKind.ChargeTackle, EnemyMoveKind.MirrorDash })
        {
            var state = Fight(CombatEncounterId.RooftopShowdown);
            var p = state.GetPlayer(0);
            var rocco = WindUp(state, move, 3f, 0f);
            p.WorldY -= 2.5f;
            var startX = rocco.WorldX;
            var biggest = 0f;
            for (var i = 0; i < 20; i++)
            {
                var (x, y) = (rocco.WorldX, rocco.WorldY);
                Step(state, new RpgInputState());
                biggest = Math.Max(biggest, CombatSystem.Hypot(rocco.WorldX - x, rocco.WorldY - y));
            }
            Assert.True(startX - rocco.WorldX > 2f, "The charge should still cover its distance");
            Assert.True(biggest < 0.5f, $"{move} moved {biggest:0.00} tiles in one tick");
        }
    }

    [Fact]
    public void SteppingBehindASwingAvoidsIt()
    {
        var state = Fight(CombatEncounterId.RooftopShowdown);
        var p = state.GetPlayer(0);
        var rocco = WindUp(state, EnemyMoveKind.BasicSwing, 1f, 0f);
        p.WorldX = rocco.WorldX + 1f;
        for (var i = 0; i < 6; i++) Step(state, new RpgInputState());
        Assert.Equal(p.MaxHp, p.Hp);
    }

    // ---- Player attacks -----------------------------------------------------------------------

    [Fact]
    public void PunchesLandInFrontWithinArmsReachOnly()
    {
        Assert.True(LandsHit(1.4f, 0f, heavy: false), "A light attack should reach 1.4 tiles ahead");
        Assert.True(LandsHit(1.9f, 0f, heavy: true), "A heavy attack should reach 1.9 tiles ahead");
        Assert.False(LandsHit(2.3f, 0f, heavy: false), "A light attack should not reach 2.3 tiles");
        Assert.False(LandsHit(2.7f, 0f, heavy: true), "A heavy attack should not reach 2.7 tiles");
        Assert.False(LandsHit(-0.7f, 0f, heavy: false), "A light attack should not hit someone behind");
        Assert.False(LandsHit(-0.7f, 0f, heavy: true), "A heavy attack should not hit someone behind");
    }

    [Fact]
    public void PunchesDoNotGoThroughWalls()
    {
        var state = Fight(CombatEncounterId.SchoolFairFinale);
        var p = state.GetPlayer(0);
        var goon = state.Combat!.Enemies.First(e => e.Archetype == EnemyArchetype.RedChalkGoon);
        // Either side of the mirror wall column at x 7
        p.WorldX = 6.68f;
        p.WorldY = 12f;
        goon.WorldX = 8.3f;
        goon.WorldY = 12f;
        goon.StunTimer = 5f;
        p.Facing = Direction.E;
        Step(state, new RpgInputState(Right: true, HeavyAttackPressed: true));
        Assert.Equal(goon.MaxHp, goon.Hp);
    }

    [Fact]
    public void AShoveCoversTheSameGroundAtAnyStepLength()
    {
        float Shove(int stepsPerSecond)
        {
            var state = Fight(CombatEncounterId.RooftopShowdown);
            var p = state.GetPlayer(0);
            var rocco = state.Combat!.Enemies[0];
            rocco.WorldX = p.WorldX + 1f;
            rocco.WorldY = p.WorldY;
            rocco.StunTimer = 10f;
            rocco.KnockbackVx = 7f;
            var from = rocco.WorldX;
            for (var i = 0; i < stepsPerSecond; i++) RpgSimulation.Step(state, Inputs(new RpgInputState()), 1f / stepsPerSecond, [], 0f);
            return rocco.WorldX - from;
        }

        var at30 = Shove(30);
        var at144 = Shove(144);
        Assert.True(MathF.Abs(at30 - at144) < 0.02f, $"30 steps a second: {at30:0.000} tiles, 144: {at144:0.000}");
    }

    // ---- Presses during hit-stop --------------------------------------------------------------

    [Fact]
    public void PressesDuringTheHitFreezeStillHappen()
    {
        for (var delay = 1; delay <= 3; delay++)
        {
            Assert.Equal(1, AfterFreeze(delay, new RpgInputState(Left: true, DodgePressed: true)).Count(e => e == SimSoundEvent.DodgeRoll));
            Assert.Equal(1, AfterFreeze(delay, new RpgInputState(GadgetPressed: true)).Count(e => e == SimSoundEvent.GadgetThrow));
            Assert.Equal(1, AfterFreeze(delay, new RpgInputState(HeavyAttackPressed: true), clearCooldown: true).Count(e => e == SimSoundEvent.AttackHeavy));
        }
    }

    // ---- Curfew -------------------------------------------------------------------------------

    [Fact]
    public void AHallPassBuysTimeToLeave()
    {
        var state = Explore(ZoneId.ClassroomsHallway, 0f, 0f);
        state.Clock.MinuteOfDay = 22 * 60 + 30;
        state.Inventory.Add(new InventoryStack { ItemId = "fake_hall_pass", Label = "Forged Hall Pass", Quantity = 1 });
        var p = state.GetPlayer(0);
        var events = new List<SimSoundEvent>();
        CurfewStealth.Step(state, Tick, events);

        void StandInTheLight(float seconds)
        {
            for (var t = 0f; t < seconds && p.Zone == ZoneId.ClassroomsHallway; t += Tick)
            {
                state.CurfewPatrol.WorldX = 6f;
                state.CurfewPatrol.WorldY = 12.8f;
                state.CurfewPatrol.PauseTimer = 0f;
                state.CurfewPatrol.WaypointIndex = 1;
                p.WorldX = 8f;
                p.WorldY = 12.8f;
                CurfewStealth.Step(state, Tick, events);
            }
        }

        StandInTheLight(5f);
        Assert.DoesNotContain(state.Inventory, i => i.ItemId == "fake_hall_pass");
        Assert.Equal(ZoneId.ClassroomsHallway, p.Zone);
        StandInTheLight(4f);
        Assert.Equal(ZoneId.DormRoom, p.Zone);
    }

    // ---- Finale -------------------------------------------------------------------------------

    [Fact]
    public void ViperIsNotSoakedBeforeTheFinaleStarts()
    {
        var state = Fight(CombatEncounterId.SchoolFairFinale);
        var viper = state.Combat!.Enemies.First(e => e.IsBoss);
        for (var i = 0; i < 60 * 3; i++)
        {
            Step(state, new RpgInputState());
            Assert.Equal(viper.MaxHp, viper.Hp);
            Assert.DoesNotContain(state.Combat.AreaEffects, a => a.Kind == AreaEffectKind.DunkSplash);
        }
    }

    [Fact]
    public void AGoonReachesThePlayerFromEveryOpenTile()
    {
        foreach (var id in new[] { CombatEncounterId.GangHangoutRaid, CombatEncounterId.SchoolFairFinale })
        {
            var probe = Fight(id);
            var zone = WillowCreekWorld.GetZone(probe.Combat!.Zone);
            var colliders = ZoneCollision.GetColliders(zone, probe);
            var grid = ZoneCollision.NavGrid(zone, colliders);
            var stuck = new List<string>();
            for (var y = 0; y < zone.Height; y++)
            {
                for (var x = 0; x < zone.Width; x++)
                {
                    if (!grid[x, y]) continue;
                    var state = Fight(id);
                    var p = state.GetPlayer(0);
                    p.WorldX = x + 0.5f;
                    p.WorldY = y;
                    var goon = state.Combat!.Enemies.First(e => e.Archetype == EnemyArchetype.RedChalkGoon);
                    state.Combat.Enemies.RemoveAll(e => e != goon);
                    if (state.Combat.FairMaze != null) state.Combat.FairMaze.MarchingBands.Clear();
                    var reached = false;
                    for (var i = 0; i < 20 * 12 && !reached; i++)
                    {
                        RpgSimulation.Step(state, Inputs(new RpgInputState()), 0.05f, [], 0f);
                        reached = p.Hp < p.MaxHp;
                    }
                    if (!reached) stuck.Add($"({x},{y})");
                }
            }
            Assert.True(stuck.Count == 0, $"{id}: a goon never hit someone standing at {string.Join(" ", stuck)}");
        }
    }

    // ---- Walk cycle ---------------------------------------------------------------------------

    [Fact]
    public void LegsStopWhenTheBodyStops()
    {
        var state = Explore(ZoneId.Courtyard, 0f, 0f);
        var zone = WillowCreekWorld.GetZone(ZoneId.Courtyard);
        var p = state.GetPlayer(0);
        p.WorldX = zone.DefaultSpawnX;
        p.WorldY = zone.DefaultSpawnY;
        p.PortalCooldown = 100f;
        for (var i = 0; i < 20; i++) Step(state, new RpgInputState(Right: true));
        Assert.True(p.WalkPhase > 0.01f, "Walking should move the legs");
        Step(state, new RpgInputState());
        Assert.Equal(0f, p.WalkPhase);

        // Into the hedge along the bottom edge
        for (var i = 0; i < 60 * 8; i++)
        {
            p.PortalCooldown = 100f;
            Step(state, new RpgInputState(Down: true));
        }
        Assert.Equal(ZoneId.Courtyard, p.Zone);
        Assert.Equal(0f, p.WalkPhase);
    }

    [Fact]
    public void DannyStandsStillWhenHeHasCaughtUp()
    {
        var state = Explore(ZoneId.Courtyard, 8f, 7f);
        state.Sidekick.Recruited = true;
        state.Sidekick.Following = true;
        state.Sidekick.Zone = ZoneId.Courtyard;
        state.Sidekick.WorldX = 5f;
        state.Sidekick.WorldY = 7f;
        for (var i = 0; i < 10; i++) Step(state, new RpgInputState());
        Assert.True(state.Sidekick.WalkPhase > 0.01f);
        for (var i = 0; i < 120; i++) Step(state, new RpgInputState());
        Assert.Equal(0f, state.Sidekick.WalkPhase);
    }

    // ---- Prompts ------------------------------------------------------------------------------

    [Fact]
    public void FacingSomeoneOffersToTalkToThem()
    {
        var wrong = new List<string>();
        foreach (var id in Enum.GetValues<NpcId>())
        {
            var state = Explore(ZoneId.DormRoom, 0f, 0f);
            var npc = state.Npcs.First(n => n.Id == id);
            var zone = WillowCreekWorld.GetZone(npc.Zone);
            var colliders = ZoneCollision.GetColliders(zone, state);
            var p = state.GetPlayer(0);
            p.Zone = npc.Zone;
            foreach (var facing in Enum.GetValues<Direction>())
            {
                var (fx, fy) = CombatSystem.DirectionVector(facing);
                foreach (var gap in new[] { 0.7f, 1.0f })
                {
                    p.WorldX = npc.WorldX - fx * gap;
                    p.WorldY = npc.WorldY - fy * gap;
                    p.Facing = facing;
                    if (ZoneCollision.FeetBlocked(zone, p.WorldX, p.WorldY, colliders)) continue;
                    var prompt = RpgSimulation.FindNearbyInteractable(state, 0);
                    if (prompt?.NpcId != id) wrong.Add($"{npc.Name} from {gap} tiles facing {facing}: {prompt?.Label}");
                }
            }
        }
        Assert.True(wrong.Count == 0, string.Join("; ", wrong));
    }

    [Fact]
    public void EveryUsablePropCanStillBeChosen()
    {
        for (var hour = 7; hour <= 23; hour += 4)
        {
            var state = Explore(ZoneId.DormRoom, 0f, 0f);
            state.Clock.MinuteOfDay = hour * 60;
            RpgSimulation.RefreshNpcSchedules(state);
            var p = state.GetPlayer(0);
            foreach (var zoneId in new[] { ZoneId.DormRoom, ZoneId.ClassroomsHallway, ZoneId.Courtyard, ZoneId.Rooftop, ZoneId.GangHangout })
            {
                var zone = WillowCreekWorld.GetZone(zoneId);
                var colliders = ZoneCollision.GetColliders(zone, state);
                p.Zone = zoneId;
                foreach (var prop in zone.Props.Where(x => x.Interactive))
                {
                    var found = false;
                    for (var dy = -2f; dy <= 2f && !found; dy += 0.25f)
                    {
                        for (var dx = -2f; dx <= 2f && !found; dx += 0.25f)
                        {
                            p.WorldX = prop.CenterX + dx;
                            p.WorldY = prop.CenterY + dy;
                            if (ZoneCollision.FeetBlocked(zone, p.WorldX, p.WorldY, colliders)) continue;
                            p.Facing = MathF.Abs(dx) > MathF.Abs(dy) ? (dx > 0f ? Direction.W : Direction.E) : (dy > 0f ? Direction.N : Direction.S);
                            found = RpgSimulation.FindNearbyInteractable(state, 0)?.PropId == prop.Id;
                        }
                    }
                    Assert.True(found, $"{prop.Label} in {zoneId} can no longer be chosen at {hour}:00");
                }
            }
        }
    }

    // ---- Helpers ------------------------------------------------------------------------------

    private static GameState Explore(ZoneId zone, float x, float y)
    {
        var state = RpgSimulation.CreateNewCampaign();
        state.Clock.MinuteOfDay = 10 * 60;
        RpgSimulation.RefreshNpcSchedules(state);
        var p = state.GetPlayer(0);
        p.Zone = zone;
        p.WorldX = x;
        p.WorldY = y;
        return state;
    }

    private static GameState Fight(CombatEncounterId id)
    {
        var state = RpgSimulation.CreateNewCampaign();
        var combat = CombatSystem.StartEncounter(state, id, 0);
        combat.GetOrCreatePlayerCombat(0).InvulnTimer = 0f;
        return state;
    }

    /// <summary>Puts the rooftop boss a few ticks from finishing a move aimed at the player.</summary>
    private static CombatEnemy WindUp(GameState state, EnemyMoveKind move, float offsetX, float offsetY)
    {
        var p = state.GetPlayer(0);
        var enemy = state.Combat!.Enemies[0];
        enemy.WorldX = p.WorldX + offsetX;
        enemy.WorldY = p.WorldY + offsetY;
        enemy.TargetX = p.WorldX;
        enemy.TargetY = p.WorldY;
        enemy.PendingMove = move;
        enemy.AiState = EnemyAiState.Windup;
        enemy.WindupDuration = 0.5f;
        enemy.StateTimer = 0.05f;
        return enemy;
    }

    private static bool LandsHit(float offsetX, float offsetY, bool heavy)
    {
        var state = Fight(CombatEncounterId.RooftopShowdown);
        var p = state.GetPlayer(0);
        var rocco = state.Combat!.Enemies[0];
        rocco.WorldX = p.WorldX + offsetX;
        rocco.WorldY = p.WorldY + offsetY;
        rocco.StunTimer = 5f;
        // Holding a direction keeps the swing pointing that way
        Step(state, new RpgInputState(Right: true, LightAttackPressed: !heavy, HeavyAttackPressed: heavy));
        return rocco.Hp < rocco.MaxHp;
    }

    /// <summary>Lands a hit, presses something a few ticks into the freeze, and returns what happened after.</summary>
    private static List<SimSoundEvent> AfterFreeze(int delayTicks, RpgInputState press, bool clearCooldown = false)
    {
        var state = Fight(CombatEncounterId.RooftopShowdown);
        var p = state.GetPlayer(0);
        var rocco = state.Combat!.Enemies[0];
        rocco.WorldX = p.WorldX + 1f;
        rocco.WorldY = p.WorldY;
        rocco.StunTimer = 5f;
        Step(state, new RpgInputState(Right: true, LightAttackPressed: true));
        Assert.True(state.Combat.HitStopTimer > 0.03f, "The hit should freeze the fight");
        state.Combat.HitStopTimer = 0.08f;
        if (clearCooldown) state.Combat.GetOrCreatePlayerCombat(0).AttackCooldown = 0f;
        for (var i = 1; i < delayTicks; i++) Step(state, new RpgInputState());
        var events = new List<SimSoundEvent>();
        RpgSimulation.Step(state, Inputs(press), Tick, events, 0f);
        for (var i = 0; i < 12; i++) RpgSimulation.Step(state, Inputs(new RpgInputState()), Tick, events, 0f);
        return events;
    }

    private static float Distance(PlayerState p, float x, float y) => CombatSystem.Hypot(p.WorldX - x, p.WorldY - y);

    private static Dictionary<int, RpgInputState> Inputs(RpgInputState input) => new() { [0] = input };

    private static void Step(GameState state, RpgInputState input) => RpgSimulation.Step(state, Inputs(input), Tick, [], 0f);
}
