using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;
using SchoolRush.Tests;

namespace SchoolRush.PlaytestProbe;

/// <summary>
/// Plays the story scenes with key presses and saves the whole screen, HUD included, at every new line, goal and
/// caption. The window size is a parameter, so the same pictures show how a scene scales.
/// </summary>
internal sealed class StoryProbe : Game
{
    private readonly string _folder;
    private readonly ScreenView _view;
    private readonly GameSettings _settings = new();
    private SpriteBatch _batch = null!;
    private PlayerSprites _players = null!;
    private UiSkin _skin = null!;
    private ZoneRenderer _zones = null!;
    private CombatRenderer _combat = null!;
    private MinigameOverlay _overlay = null!;
    private RpgHud _hud = null!;
    // The graphics card only frees a picture between frames, and this whole run is one frame, so every shot reuses these.
    private RenderTarget2D _world = null!;
    private RenderTarget2D _window = null!;

    public StoryProbe(string folder, int width, int height)
    {
        (_folder, _view) = (folder, ScreenView.Fit(width, height));
        _ = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = 320, PreferredBackBufferHeight = 240, GraphicsProfile = GraphicsProfile.HiDef };
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        var art = new ContentBank(GraphicsDevice);
        _players = new PlayerSprites(GraphicsDevice, art);
        _skin = new UiSkin(_batch, art, _players) { View = _view };
        _zones = new ZoneRenderer(_batch, art, _players);
        _combat = new CombatRenderer(_batch, art, _skin);
        _overlay = new MinigameOverlay(_batch, art, _skin, new CustomizerScreen(GraphicsDevice, art, _skin, _players));
        _hud = new RpgHud(_skin, _players);
        _world = new RenderTarget2D(GraphicsDevice, Constants.LogicalWidth, Constants.LogicalHeight);
        _window = new RenderTarget2D(GraphicsDevice, _view.WindowW, _view.WindowH);
    }

    protected override void Update(GameTime gameTime)
    {
        foreach (var scene in Enum.GetValues<SceneId>()) _settings.SeenScenes.Add(scene);
        for (var pick = 0; pick < 3; pick++) PlayTheScenes($"answer{pick + 1}", MultiplayerMode.Solo, pick);
        PlayTheScenes("coop-caught", MultiplayerMode.Host, 1, careless: true);
        Exit();
    }

    /// <summary>Every scene from Civic Day to the full bench. Walking between them is left to the playthrough test.</summary>
    private void PlayTheScenes(string name, MultiplayerMode mode, int pick, bool careless = false)
    {
        var state = RpgSimulation.CreateNewCampaign(mode, "Sam", "Jules");
        SceneDirector.StartOpening(state);
        Play($"{name}-1-opening", state, pick);
        CaseBoard.CompleteMilestone(state, MilestoneId.TransferArrival, 0);
        StandBy(state, NpcId.UncleLou);
        SceneDirector.Start(state, SceneId.PelicanBriefing, 0);
        Play($"{name}-2-pelican", state, pick);
        StandBy(state, NpcId.MsMercer);
        SceneDirector.Start(state, SceneId.PopQuiz, 0);
        Play($"{name}-3-school", state, pick, careless);
        SceneDirector.Start(state, SceneId.FirstNight, 0);
        Play($"{name}-4-night", state, pick);
        Save($"{name}-5-morning", state);
        foreach (var (part, id) in new[] { ("6-lunch", SceneId.BleachersLunch), ("7-band", SceneId.BandPractice), ("8-rocco", SceneId.RoccoShakedown) })
        {
            SceneDirector.Start(state, id, 0);
            Play($"{name}-{part}", state, pick);
        }
        PlayLesson($"{name}-9-lesson", state);
        SceneDirector.Start(state, SceneId.NineSeconds, 0);
        Play($"{name}-9-roof", state, pick);

        foreach (var (training, friend) in StoryPlan.Training)
        {
            StandBy(state, friend);
            SceneDirector.Start(state, training, 0);
            Play($"{name}-a-{friend}", state, pick, careless);
            if (StoryPlan.Played(state, training)) continue;
            SchoolLifeSystems.CloseSession(state, 0);
            SceneDirector.Start(state, training, 0);
            Play($"{name}-a-{friend}-another-day", state, 0);
        }
        SceneDirector.Start(state, SceneId.AfterCurfew, 0);
        Play($"{name}-b-night", state, pick, careless);
        Save($"{name}-b-roof-day", state);
        SceneDirector.Start(state, SceneId.OnTheRoof, 0);
        Play($"{name}-c-crowd", state, pick);
        PlayRounds($"{name}-d-rounds", state);
        Play($"{name}-e-owes", state, pick);
        PlayTheCase(name, state, pick, careless);
    }

    /// <summary>The leads, the corkboard, the shed with its fight, and what happens after Danny finds the badge.</summary>
    private void PlayTheCase(string name, GameState state, int pick, bool careless)
    {
        RpgSimulation.Sleep(state, 0, []);
        foreach (var (lead, friend, zone) in StoryPlan.Leads)
        {
            if (friend != NpcId.Danny) StandBy(state, friend);
            else (state.LocalPlayer.Zone, state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (zone, 12f, 5f);
            SceneDirector.Start(state, lead, 0);
            Play($"{name}-f-{friend}", state, pick);
        }
        PlayUntilSettled($"{name}-g-board", state, SceneId.PinTheSuspect, pick);
        RpgSimulation.Sleep(state, 0, []);
        SceneDirector.Start(state, SceneId.MercerKnows, 0);
        Play($"{name}-h-mercer", state, pick);
        RpgSimulation.Sleep(state, 0, []);
        StandBy(state, NpcId.Rocco);
        Save($"{name}-i-gate", state);
        PlayUntilSettled($"{name}-i-shed", state, SceneId.InsideTheShed, pick);
        for (var i = 0; i < 60 * 9; i++)
        {
            state.LocalPlayer.Hp = state.LocalPlayer.MaxHp;
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = new(Right: i % 60 < 12, LightAttackPressed: i % 14 == 0, HotbarSelect: -1) }, ScenePlayer.TickSeconds, []);
            if (i % 60 == 40) Save($"{name}-j-raid-{i / 60}", state);
        }
        foreach (var enemy in state.Combat!.Enemies) enemy.Hp = 0f;
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState>(), ScenePlayer.TickSeconds, []);
        Play($"{name}-k-note", state, pick);
        foreach (var (part, id) in new[] { ("l-badge", SceneId.DannyFindsTheBadge), ("m-exam", SceneId.EmptySeat), ("n-bench", SceneId.FullBench) })
        {
            SceneDirector.Start(state, id, 0);
            Play($"{name}-{part}", state, pick);
        }
        Save($"{name}-o-after", state);
        PlayTheFair(name, state, pick);
    }

    /// <summary>The evening before the fair, the fair, all three rounds with Viper, and the goodbyes.</summary>
    private void PlayTheFair(string name, GameState state, int pick)
    {
        SceneDirector.Start(state, SceneId.SettingUp, 0);
        Play($"{name}-p-lanterns", state, pick);
        SceneDirector.Start(state, SceneId.FairOpens, 0);
        Play($"{name}-q-fair", state, pick);
        for (var i = 0; state.Combat is { Active: true, Fair: { } fair } combat; i++)
        {
            var viper = combat.Enemies.First(e => e.IsBoss);
            state.LocalPlayer.Hp = state.LocalPlayer.MaxHp;
            if (i % 600 == 599) viper.Hp = MathF.Max(0f, FairRounds.MinimumHealth(combat, viper));
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = new(Up: i < 60, Left: i % 180 is > 20 and < 30, Right: i % 180 is > 110 and < 120, InteractPressed: i % 200 == 150, LightAttackPressed: i % 14 == 0, HotbarSelect: -1) }, ScenePlayer.TickSeconds, []);
            if (i % 60 == 40) Save($"{name}-r-rounds-{i / 60:000}-round{fair.Round + 1}", state);
        }
        Play($"{name}-s-goodbyes", state, pick);
        Save($"{name}-t-summary", state);
        RpgSimulation.DismissAct1Victory(state);
        Save($"{name}-u-after", state);
    }

    /// <summary>Plays a scene that can be put off, and if this answer does, plays it again with the first one.</summary>
    private void PlayUntilSettled(string name, GameState state, SceneId id, int pick)
    {
        SceneDirector.Start(state, id, 0);
        Play(name, state, pick);
        if (StoryPlan.Played(state, id)) return;
        SceneDirector.Start(state, id, 0);
        Play($"{name}-another-go", state, 0);
    }

    /// <summary>Shows each round and each break between them, with Rocco worn down at the end of every round.</summary>
    private void PlayRounds(string name, GameState state)
    {
        for (var i = 0; state.Combat is { Active: true, Rounds: { } rounds } combat; i++)
        {
            var rocco = combat.Enemies[0];
            if (i % 400 == 399) rocco.Hp = MathF.Max(0f, RooftopRounds.MinimumHealth(combat, rocco));
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = new(Left: i % 180 is > 20 and < 30, Right: i % 180 is > 110 and < 120, DodgePressed: i % 90 == 25, LightAttackPressed: i % 14 == 0, HotbarSelect: -1) }, ScenePlayer.TickSeconds, []);
            if (i % 60 == 40) Save($"{name}-{i / 60:000}-round{rounds.Round + 1}", state);
        }
    }

    /// <summary>Lets the lessons run, with a picture every two seconds, then leaves the fight.</summary>
    private void PlayLesson(string name, GameState state)
    {
        for (var i = 0; state.Combat!.Lesson != null; i++)
        {
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = new(BlockHeld: i % 240 > 120, HotbarSelect: -1) }, ScenePlayer.TickSeconds, []);
            if (i % 120 == 60) Save($"{name}-{i / 120:000}", state);
        }
        Save($"{name}-end", state);
        state.Combat = null;
        CaseBoard.CompleteMilestone(state, MilestoneId.EarlyBullyBeatdown, 0);
        CaseBoard.AddClue(state, "rocco_turf", "Rocco's Courtyard Ambush", "A red chalk mark.", ZoneId.Courtyard, 0);
    }

    private static void StandBy(GameState state, NpcId id)
    {
        var npc = state.Npcs.First(n => n.Id == id);
        (state.LocalPlayer.Zone, state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (npc.Zone, npc.WorldX + 1.2f, npc.WorldY + 0.3f);
    }

    private void Play(string name, GameState state, int pick, bool careless = false)
    {
        var player = new ScenePlayer(state) { Pick = _ => pick, Careless = careless };
        var shot = 0;
        string? shown = null;
        while (state.Scene is { } scene)
        {
            player.Tick();
            var now = $"{scene.Id}|{RpgSimulation.GetDialogue(state, 0)?.CurrentText}|{scene.Goal}|{SchoolLifeSystems.HasActiveSession(state, 0)}";
            var settled = scene.BeatTime is > 0.1f and < 0.12f || scene.Goal != null && (int)(scene.BeatTime / ScenePlayer.TickSeconds) % 60 == 30;
            if (state.Scene != scene || !settled || now == shown && scene.Goal == null) continue;
            shown = now;
            Save($"{name}-{shot++:000}-{scene.Id}", state);
        }
        Console.WriteLine($"{name}: {player.Lines.Count} lines, {player.Seconds:0} seconds at reading speed zero, {shot} pictures");
    }

    private void Save(string name, GameState state)
    {
        foreach (var player in state.Players) _players.Wear(player.PlayerId, player.Appearance);
        var zone = WillowCreekWorld.GetZone(state.LocalPlayer.Zone);
        var (camX, camY) = ZoneCamera.Target(state);

        GraphicsDevice.SetRenderTarget(_world);
        GraphicsDevice.Clear(new Color(44, 28, 18));
        _batch.Begin(samplerState: SamplerState.PointClamp);
        _zones.DrawZone(state, zone, camX, camY, 1f, null, _overlay, _combat);
        _batch.End();

        GraphicsDevice.SetRenderTarget(_window);
        GraphicsDevice.Clear(new Color(44, 28, 18));
        var fit = Matrix.CreateScale(_view.Scale) * Matrix.CreateTranslation(_view.OffsetX, _view.OffsetY, 0f);
        _batch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: fit);
        _batch.Draw(_world, new Rectangle(0, 0, HudLayout.DesignWidth, HudLayout.DesignHeight), Color.White);
        var busy = SchoolLifeSystems.HasActiveSession(state, 0);
        _hud.DrawWorldChrome(state, _settings, null, 0, 0, busy, 1f, _combat);
        if (busy) _overlay.DrawOverlay(state, 0, 0, 1f);
        _batch.End();
        GraphicsDevice.SetRenderTarget(null);
        using var file = File.Create(Path.Combine(_folder, name + ".png"));
        _window.SaveAsPng(file, _window.Width, _window.Height);
    }
}
