using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush.PlaytestProbe;

/// <summary>
/// Sets up known physics situations with real simulation steps, draws them with the game's own renderers
/// and saves PNGs. Zone shots add an overlay: red solids, cyan and yellow feet, green exits.
/// Like FightProbe, it sticks to long-lived API so it can be compiled against an older commit.
/// </summary>
internal sealed class ShotProbe : Game
{
    private const int T = Constants.TileSize;
    private const int Zoom = 2;
    private const float TickSeconds = 1f / 60f;

    private readonly string _folder;
    private SpriteBatch _batch = null!;
    private ContentBank _art = null!;
    private PlayerSprites _players = null!;
    private ZoneRenderer _zones = null!;
    private CombatRenderer _combat = null!;
    private MinigameOverlay _overlay = null!;

    public ShotProbe(string folder)
    {
        _folder = folder;
        _ = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = 320, PreferredBackBufferHeight = 240, GraphicsProfile = GraphicsProfile.HiDef };
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _art = new ContentBank(GraphicsDevice);
        _players = new PlayerSprites(GraphicsDevice, _art);
        var skin = new UiSkin(_batch, _art, _players);
        var world = new WorldBatch(_batch);
        _zones = new ZoneRenderer(world, _art, _players);
        _combat = new CombatRenderer(world, _art, skin);
        _overlay = new MinigameOverlay(world, _art, skin, new CustomizerScreen(GraphicsDevice, _art, skin, _players), new GardenScreen(skin, _art));
    }

    protected override void Update(GameTime gameTime)
    {
        foreach (var id in Enum.GetValues<ZoneId>())
        {
            var zone = WillowCreekWorld.GetZone(id);
            Save($"zone-{id}", Explore(id, zone.DefaultSpawnX, zone.DefaultSpawnY), id, 0f, 0f, zone.Width, zone.Height, solids: true);
        }

        WalkIntoRocco();
        RaidCrowd();
        HeavyFromTooFar();
        ChargeLane();
        BehindASwing();
        SneakingInTorchlight();
        ExitDuringFight();
        FinaleOpening();
        RoccoFinisherMoves();
        PresetsInAFight();
        Exit();
    }

    private void WalkIntoRocco()
    {
        var state = Explore(ZoneId.Courtyard, 0f, 0f);
        var rocco = state.Npcs.First(n => n.Id == NpcId.Rocco);
        var p = state.LocalPlayer;
        (p.WorldX, p.WorldY) = (rocco.WorldX - 1.2f, rocco.WorldY);
        for (var i = 0; i < 16; i++) Step(state, new RpgInputState(Right: true));
        for (var i = 0; i < 60; i++) Step(state, new RpgInputState());
        SaveAround("bodies-walk-into-rocco", state, rocco.WorldX, rocco.WorldY);
    }

    private void RaidCrowd()
    {
        var state = Fight(CombatEncounterId.GangHangoutRaid);
        for (var i = 0; i < 60 * 8; i++)
        {
            state.LocalPlayer.Hp = state.LocalPlayer.MaxHp;
            Step(state, new RpgInputState());
        }
        SaveAround("bodies-raid-crowd", state, state.LocalPlayer.WorldX, state.LocalPlayer.WorldY);
    }

    private void HeavyFromTooFar()
    {
        var state = Fight(CombatEncounterId.EarlyBullyAmbush);
        var p = state.LocalPlayer;
        var rocco = state.Combat!.Enemies[0];
        (rocco.WorldX, rocco.WorldY, rocco.StunTimer) = (p.WorldX + 2.75f, p.WorldY, 2f);
        Step(state, new RpgInputState(Right: true, HeavyAttackPressed: true));
        for (var i = 0; i < 4; i++) Step(state, new RpgInputState());
        SaveAround("reach-heavy-at-2.75-tiles", state, p.WorldX + 1f, p.WorldY);
    }

    private void ChargeLane()
    {
        var state = Fight(CombatEncounterId.RooftopShowdown);
        var p = state.LocalPlayer;
        // Below the path: outside the lane, but inside the landing circle this move used to have
        var rocco = WindUp(state, EnemyMoveKind.ChargeTackle, 2.6f, 0f, secondsLeft: 0.10f);
        p.WorldY += 1.3f;
        SaveAround("charge-1-warning", state, p.WorldX + 1f, p.WorldY - 0.6f);
        for (var i = 0; i < 9; i++) Step(state, new RpgInputState());
        SaveAround("charge-2-moving", state, p.WorldX + 1f, p.WorldY - 0.6f);
        for (var i = 0; i < 12; i++) Step(state, new RpgInputState());
        SaveAround("charge-3-landed", state, p.WorldX + 1f, p.WorldY - 0.6f);
        Console.WriteLine($"charge: Rocco ended at x {rocco.WorldX:0.00}, Sam has {p.Hp:0} of {p.MaxHp:0} HP");
    }

    private void BehindASwing()
    {
        var state = Fight(CombatEncounterId.RooftopShowdown);
        var p = state.LocalPlayer;
        var rocco = WindUp(state, EnemyMoveKind.BasicSwing, 1.2f, 0f, secondsLeft: 0.10f);
        p.WorldX = rocco.WorldX + 1.1f;
        SaveAround("swing-1-warning-from-behind", state, rocco.WorldX, rocco.WorldY);
        for (var i = 0; i < 12; i++) Step(state, new RpgInputState());
        SaveAround("swing-2-result", state, rocco.WorldX, rocco.WorldY);
    }

    private void SneakingInTorchlight()
    {
        var state = Explore(ZoneId.ClassroomsHallway, 10.2f, 12.8f);
        state.Clock.MinuteOfDay = 22 * 60 + 30;
        CurfewStealth.Step(state, TickSeconds, []);
        var patrol = state.CurfewPatrol;
        (patrol.WorldX, patrol.WorldY, patrol.PauseTimer, patrol.FacingAngleRad) = (6f, 12.8f, 0f, 0f);
        state.LocalPlayer.IsSneaking = true;
        CurfewStealth.Step(state, TickSeconds, []);
        Save("torch-sneaking", state, ZoneId.ClassroomsHallway, 4f, 10f, 9f, 5f);
    }

    private void ExitDuringFight()
    {
        var state = Fight(CombatEncounterId.EarlyBullyAmbush);
        var exit = WillowCreekWorld.GetZone(ZoneId.Courtyard).Portals.First(x => x.TargetZone == ZoneId.ClassroomsHallway);
        SaveAround("exit-during-fight", state, exit.TileX + exit.TileW * 0.5f, exit.TileY + exit.TileH * 0.5f);
    }

    private void FinaleOpening()
    {
        var state = Fight(CombatEncounterId.SchoolFairFinale);
        for (var i = 0; i < 6; i++) Step(state, new RpgInputState());
        SaveAround("finale-opening", state, 13f, 6f);
    }

    private void RoccoFinisherMoves()
    {
        var state = Fight(CombatEncounterId.EarlyBullyAmbush);
        var p = state.LocalPlayer;
        var rocco = state.Combat!.Enemies[0];
        rocco.Hp = rocco.MaxHp * 0.3f;
        (p.WorldX, p.WorldY) = (rocco.WorldX - 3f, rocco.WorldY + 0.5f);
        // Sam keeps pacing and rolling, so the leap has to follow him
        for (var i = 1; i <= 140; i++)
        {
            var left = i % 60 < 30;
            Step(state, new RpgInputState(Left: left, Right: !left, DodgePressed: i % 20 == 0));
            if (i is 60 or 108 or 140)
                Save($"rocco-finisher-{(i == 60 ? "1-taunt" : i == 108 ? "2-leap" : "3-landed")}", state, ZoneId.Courtyard, 0f, 0f, 25f, 15f, hud: true);
        }
    }

    private void PresetsInAFight()
    {
        foreach (var preset in AppearanceCatalog.Presets)
        {
            var state = Fight(CombatEncounterId.EarlyBullyAmbush);
            var p = state.LocalPlayer;
            p.Appearance = preset.Look;
            var rocco = state.Combat!.Enemies[0];
            (rocco.WorldX, rocco.WorldY, rocco.StunTimer) = (p.WorldX + 1.9f, p.WorldY, 2f);
            Step(state, new RpgInputState(Right: true, HeavyAttackPressed: true));
            for (var i = 0; i < 4; i++) Step(state, new RpgInputState());
            SaveAround($"look-{preset.Name.Replace(' ', '-').ToLowerInvariant()}", state, p.WorldX + 0.6f, p.WorldY);
        }
    }

    private static CombatEnemy WindUp(GameState state, EnemyMoveKind move, float offsetX, float offsetY, float secondsLeft)
    {
        var p = state.LocalPlayer;
        var enemy = state.Combat!.Enemies[0];
        (enemy.WorldX, enemy.WorldY) = (p.WorldX + offsetX, p.WorldY + offsetY);
        (enemy.TargetX, enemy.TargetY) = (p.WorldX, p.WorldY);
        enemy.PendingMove = move;
        enemy.Facing = offsetX > 0f ? Direction.W : Direction.E;
        enemy.AiState = EnemyAiState.Windup;
        enemy.WindupDuration = 0.5f;
        enemy.StateTimer = secondsLeft;
        return enemy;
    }

    private static GameState Explore(ZoneId zone, float x, float y)
    {
        var state = RpgSimulation.CreateNewCampaign();
        state.Clock.MinuteOfDay = 10 * 60;
        RpgSimulation.RefreshNpcSchedules(state);
        var p = state.LocalPlayer;
        (p.Zone, p.WorldX, p.WorldY) = (zone, x, y);
        return state;
    }

    private static GameState Fight(CombatEncounterId id)
    {
        var state = RpgSimulation.CreateNewCampaign();
        CombatSystem.StartEncounter(state, id, 0).GetOrCreatePlayerCombat(0).InvulnTimer = 0f;
        return state;
    }

    private static void Step(GameState state, RpgInputState input) =>
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = input }, TickSeconds, [], minutesPerSecond: 0f);

    private void SaveAround(string name, GameState state, float x, float y) =>
        Save(name, state, state.LocalPlayer.Zone, x - 4f, y - 2.5f, 8f, 5f);

    private void Save(string name, GameState state, ZoneId zoneId, float x, float y, float w, float h, bool solids = false, bool hud = false)
    {
        foreach (var player in state.Players) _players.Wear(player.PlayerId, player.Appearance);
        var zone = WillowCreekWorld.GetZone(zoneId);
        using var target = new RenderTarget2D(GraphicsDevice, (int)(w * T * Zoom), (int)(h * T * Zoom));
        GraphicsDevice.SetRenderTarget(target);
        GraphicsDevice.Clear(Color.Black);
        _batch.Begin(samplerState: SamplerState.PointClamp,
            transformMatrix: Matrix.CreateTranslation(-MathF.Round(x * T), -MathF.Round(y * T), 0f) * Matrix.CreateScale(Zoom));
        _zones.DrawZone(state, zone, 0, 0, 1f, null, _overlay, _combat);
        if (solids)
        {
            foreach (var box in ZoneCollision.GetColliders(zone, state)) Outline(box, Color.Red);
            foreach (var portal in zone.Portals) Outline(portal.TriggerRect, Color.Lime);
            foreach (var npc in state.Npcs.Where(n => n.Zone == zoneId)) Outline(WorldGeometry.FootBox(npc.WorldX, npc.WorldY), Color.Yellow);
            foreach (var p in state.Players.Where(p => p.Zone == zoneId && p.IsConnected)) Outline(WorldGeometry.FootBox(p.WorldX, p.WorldY), Color.Cyan);
        }
        _batch.End();
        if (hud)
        {
            // Laid out for the game's 1600x960 screen, which is 25x15 tiles at this zoom
            _batch.Begin(samplerState: SamplerState.PointClamp);
            _combat.DrawCombatHud(state, 0, 0, 1f);
            _batch.End();
        }
        GraphicsDevice.SetRenderTarget(null);
        using var file = File.Create(Path.Combine(_folder, name + ".png"));
        target.SaveAsPng(file, target.Width, target.Height);
        Console.WriteLine($"saved {name}.png");
    }

    private void Outline(WorldRect box, Color color)
    {
        var r = new Rectangle((int)(box.X * T), (int)(box.Y * T), (int)(box.W * T), (int)(box.H * T));
        _batch.Draw(_art.Pixel, r, color * 0.25f);
        _batch.Draw(_art.Pixel, new Rectangle(r.X, r.Y, r.Width, 1), color);
        _batch.Draw(_art.Pixel, new Rectangle(r.X, r.Bottom - 1, r.Width, 1), color);
        _batch.Draw(_art.Pixel, new Rectangle(r.X, r.Y, 1, r.Height), color);
        _batch.Draw(_art.Pixel, new Rectangle(r.Right - 1, r.Y, 1, r.Height), color);
    }
}
