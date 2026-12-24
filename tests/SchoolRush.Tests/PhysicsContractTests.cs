using System.Text.Json;
using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

/// <summary>Checks on the shared pieces behind the physics fixes: strike shapes, body layers, guest input, saves.</summary>
public class PhysicsContractTests
{
    private const float Tick = 1f / 60f;

    [Fact]
    public void EveryEnemyMoveHitsExactlyTheGroundItWarnsAbout()
    {
        foreach (var move in Enum.GetValues<EnemyMoveKind>())
        {
            var inside = 0;
            for (var dy = -3.5f; dy <= 3.5f; dy += 0.5f)
            {
                for (var dx = -4.5f; dx <= 3.5f; dx += 0.5f)
                {
                    if (CombatSystem.Hypot(dx, dy) < ActorBodies.ContactDistance) continue;
                    var state = Fight(CombatEncounterId.RooftopShowdown);
                    var zone = WillowCreekWorld.GetZone(ZoneId.Rooftop);
                    var colliders = new List<WorldRect>(ZoneCollision.GetColliders(zone, state));
                    var p = state.GetPlayer(0);
                    var enemy = state.Combat!.Enemies[0];
                    enemy.WorldX = 9.5f;
                    enemy.WorldY = 7.2f;
                    enemy.TargetX = 7.7f;
                    enemy.TargetY = 7.5f;
                    enemy.PendingMove = move;
                    enemy.AiState = EnemyAiState.Windup;
                    enemy.WindupDuration = 0.5f;
                    enemy.StateTimer = 0.01f;
                    p.WorldX = enemy.WorldX + dx;
                    p.WorldY = enemy.WorldY + dy;
                    if (ZoneCollision.FeetBlocked(zone, p.WorldX, p.WorldY, colliders)) continue;
                    if (!ZoneSweeps.HasClearLine(zone, enemy.WorldX, enemy.WorldY, p.WorldX, p.WorldY, colliders)) continue;

                    var warned = CombatShapes.ForEnemy(enemy, zone, colliders).Contains(p.WorldX, p.WorldY);
                    for (var i = 0; i < 14; i++) Step(state, new RpgInputState());
                    var hit = p.Hp < p.MaxHp;
                    Assert.True(warned == hit, $"{move} at ({dx:0.0},{dy:0.0}): warned {warned}, hit {hit}");
                    if (warned) inside++;
                }
            }
            Assert.True(inside > 3, $"{move} should cover some ground");
        }
    }

    [Fact]
    public void AChargeStopsAtWallsAndSoDoesItsWarning()
    {
        var state = Fight(CombatEncounterId.SchoolFairFinale);
        var zone = WillowCreekWorld.GetZone(ZoneId.SchoolFairMaze);
        var colliders = ZoneCollision.GetColliders(zone, state);
        var enemy = state.Combat!.Enemies[0];
        enemy.WorldX = 6.4f;
        enemy.WorldY = 12f;
        enemy.TargetX = 9f;
        enemy.TargetY = 12f;
        enemy.PendingMove = EnemyMoveKind.MirrorDash;
        var lane = CombatShapes.ForEnemy(enemy, zone, colliders);
        Assert.True(lane.X + lane.DirX * lane.Reach < 7f, "The lane should end at the mirror wall");
    }

    [Fact]
    public void BodyLayerMatrixIsTheSameBothWays()
    {
        var layers = Enum.GetValues<BodyLayer>();
        foreach (var a in layers)
            foreach (var b in layers)
                Assert.Equal(ActorBodies.Between(a, b), ActorBodies.Between(b, a));
        foreach (var other in layers)
        {
            Assert.Equal(BodyContact.Ignore, ActorBodies.Between(BodyLayer.RollingPlayer, other));
            Assert.Equal(BodyContact.Ignore, ActorBodies.Between(BodyLayer.Downed, other));
        }
        Assert.NotEqual(BodyContact.Block, ActorBodies.Between(BodyLayer.Player, BodyLayer.Bystander));
        Assert.NotEqual(BodyContact.Block, ActorBodies.Between(BodyLayer.Player, BodyLayer.Follower));
        Assert.NotEqual(BodyContact.Block, ActorBodies.Between(BodyLayer.Player, BodyLayer.Player));
    }

    [Fact]
    public void APersonStandingInADoorwayCannotSealIt()
    {
        var zone = WillowCreekWorld.GetZone(ZoneId.Rooftop);
        // A gap one body wide, with someone standing in the middle of it
        var door = new List<WorldRect> { new(8f, 0f, 1f, 7.2f), new(8f, 7.6f, 1f, 6f) };
        const float speed = Constants.PlayerWalkSpeed * 0.62f;
        foreach (var dir in new[] { 1f, -1f })
        {
            var (x, y) = (8.5f - dir * 1.5f, 7f);
            for (var i = 0; i < 60 * 4; i++)
            {
                (x, y) = ZoneCollision.Move(zone, x, y, dir * speed * Tick, 0f, door);
                (x, y) = ActorBodies.NudgePast(zone, door, x, y, dir, 0f, speed, 8.5f, 7f, Tick);
            }
            Assert.True((x - 8.5f) * dir > 1f, $"Someone in a doorway stopped a sneaking player at x {x:0.00}");
        }
    }

    [Fact]
    public void AGuestPressIsNeverLostBetweenSends()
    {
        var sender = new GuestInputSender();
        var pressed = 0;
        var received = 0;
        var hostInput = new RpgInputState(HotbarSelect: -1);
        var rng = new Random(3);
        for (var frame = 0; frame < 600; frame++)
        {
            var press = rng.Next(7) == 0;
            if (press) pressed++;
            var sent = sender.Next(new RpgInputState(Right: true, DodgePressed: press, HotbarSelect: -1), Tick, connected: true);
            if (sent is { } message) hostInput = GuestInput.Merge(hostInput, Protocol.Decode(Protocol.Encode(NetMessage.FromInput(1, message)))!.ToInput());
            if (hostInput.DodgePressed) received++;
            hostInput = GuestInput.WithoutPresses(hostInput);
            Assert.True(frame < 4 || hostInput.Right, "Held keys stay held between sends");
        }
        Assert.True(pressed > 50);
        Assert.Equal(pressed, received);
    }

    [Fact]
    public void TwoGuestMessagesInOneHostFrameKeepBothPresses()
    {
        var merged = GuestInput.Merge(
            new RpgInputState(Left: true, DodgePressed: true, HotbarSelect: 2),
            new RpgInputState(Right: true, LightAttackPressed: true, HotbarSelect: -1));
        Assert.True(merged is { DodgePressed: true, LightAttackPressed: true, Right: true, Left: false, HotbarSelect: 2 });
    }

    [Fact]
    public void TheBrightPartOfTheTorchIsWherePembrookSeesYou()
    {
        var state = RpgSimulation.CreateNewCampaign();
        state.Clock.MinuteOfDay = 22 * 60 + 30;
        var p = state.GetPlayer(0);
        p.Zone = ZoneId.ClassroomsHallway;
        CurfewStealth.Step(state, Tick, []);
        var patrol = state.CurfewPatrol;
        patrol.WorldX = 6f;
        patrol.WorldY = 12.8f;
        patrol.FacingAngleRad = 0f;
        var zone = WillowCreekWorld.GetZone(ZoneId.ClassroomsHallway);
        var colliders = ZoneCollision.GetColliders(zone, state);
        foreach (var sneaking in new[] { false, true })
        {
            p.IsSneaking = sneaking;
            var bright = CurfewStealth.ComputeFlashlightConePoints(patrol, zone, state, 18, CurfewStealth.EffectiveDetectionRange(state, p));
            var edge = bright[10].X;
            p.WorldY = 12.8f;
            p.WorldX = edge - 0.1f;
            Assert.True(CurfewStealth.IsPlayerInsideCone(state, zone, patrol, p, colliders));
            p.WorldX = edge + 0.1f;
            Assert.False(CurfewStealth.IsPlayerInsideCone(state, zone, patrol, p, colliders));
        }
    }

    [Fact]
    public void ExitsReadAsClosedOnlyWhereTheFightIs()
    {
        var state = Fight(CombatEncounterId.EarlyBullyAmbush);
        Assert.True(CombatSystem.ExitsClosed(state, ZoneId.Courtyard));
        Assert.False(CombatSystem.ExitsClosed(state, ZoneId.ClassroomsHallway));
        state.Combat!.Active = false;
        Assert.False(CombatSystem.ExitsClosed(state, ZoneId.Courtyard));
    }

    [Fact]
    public void AMidChargeFightSurvivesSavingAndOldSavesStillLoad()
    {
        var state = Fight(CombatEncounterId.RooftopShowdown);
        var enemy = state.Combat!.Enemies[0];
        enemy.PendingMove = EnemyMoveKind.ChargeTackle;
        enemy.AiState = EnemyAiState.Windup;
        enemy.StateTimer = 0.01f;
        enemy.TargetX = enemy.WorldX - 2f;
        enemy.TargetY = enemy.WorldY;
        for (var i = 0; i < 3; i++) Step(state, new RpgInputState());
        Assert.Equal(EnemyAiState.Dash, enemy.AiState);
        state.CurfewPatrol.ExcusedSeconds[1] = 3f;

        var json = JsonSerializer.Serialize(state, Protocol.JsonOptions);
        var loaded = JsonSerializer.Deserialize<GameState>(json, Protocol.JsonOptions)!;
        Assert.Equal(enemy.DashToX, loaded.Combat!.Enemies[0].DashToX);
        Assert.True(loaded.CurfewPatrol.IsExcused(1));
        for (var i = 0; i < 60; i++) Step(loaded, new RpgInputState());

        var old = JsonSerializer.Deserialize<WardenPatrolState>("{\"active\":true}", Protocol.JsonOptions)!;
        Assert.False(old.IsExcused(0));
        var oldEnemy = JsonSerializer.Deserialize<CombatEnemy>("{\"aiState\":\"windup\"}", Protocol.JsonOptions)!;
        Assert.Empty(oldEnemy.DashMetPlayerIds);
    }

    [Fact]
    public void AParryStopsACharge()
    {
        var state = Fight(CombatEncounterId.RooftopShowdown);
        var p = state.GetPlayer(0);
        var enemy = state.Combat!.Enemies[0];
        enemy.WorldX = p.WorldX + 2f;
        enemy.WorldY = p.WorldY;
        enemy.TargetX = p.WorldX;
        enemy.TargetY = p.WorldY;
        enemy.PendingMove = EnemyMoveKind.ChargeTackle;
        enemy.AiState = EnemyAiState.Windup;
        enemy.StateTimer = 0.03f;
        for (var i = 0; i < 12; i++) Step(state, new RpgInputState(BlockHeld: true));
        Assert.Equal(p.MaxHp, p.Hp);
        Assert.Equal(EnemyAiState.Stunned, enemy.AiState);
        Assert.True(enemy.WorldX > p.WorldX, "A parried charge should not carry on through the player");
    }

    private static GameState Fight(CombatEncounterId id)
    {
        var state = RpgSimulation.CreateNewCampaign();
        var combat = CombatSystem.StartEncounter(state, id, 0);
        combat.GetOrCreatePlayerCombat(0).InvulnTimer = 0f;
        return state;
    }

    private static void Step(GameState state, RpgInputState input) =>
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = input }, Tick, [], 0f);
}
