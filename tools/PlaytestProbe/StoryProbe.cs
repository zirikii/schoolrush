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
    }

    protected override void Update(GameTime gameTime)
    {
        foreach (var scene in Enum.GetValues<SceneId>()) _settings.SeenScenes.Add(scene);
        for (var pick = 0; pick < 3; pick++) PlayTheScenes($"answer{pick + 1}", MultiplayerMode.Solo, pick);
        PlayTheScenes("coop-caught", MultiplayerMode.Host, 1, careless: true);
        Exit();
    }

    /// <summary>Every scene from Civic Day to the ice pack on the roof. Walking between them is left to the playthrough test.</summary>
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
        var mapW = zone.Width * WorldGeometry.Tile;
        var camX = mapW <= Constants.LogicalWidth
            ? -(Constants.LogicalWidth - mapW) * 0.5f
            : Math.Clamp(state.LocalPlayer.WorldX * WorldGeometry.Tile - Constants.LogicalWidth * 0.5f, 0f, mapW - Constants.LogicalWidth);

        using var world = new RenderTarget2D(GraphicsDevice, Constants.LogicalWidth, Constants.LogicalHeight);
        GraphicsDevice.SetRenderTarget(world);
        GraphicsDevice.Clear(Color.Black);
        _batch.Begin(samplerState: SamplerState.PointClamp);
        _zones.DrawZone(state, zone, camX, 0f, 1f, null, _overlay, _combat);
        _batch.End();

        using var window = new RenderTarget2D(GraphicsDevice, _view.WindowW, _view.WindowH);
        GraphicsDevice.SetRenderTarget(window);
        GraphicsDevice.Clear(new Color(44, 28, 18));
        var fit = Matrix.CreateScale(_view.Scale) * Matrix.CreateTranslation(_view.OffsetX, _view.OffsetY, 0f);
        _batch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: fit);
        _batch.Draw(world, new Rectangle(0, 0, HudLayout.DesignWidth, HudLayout.DesignHeight), Color.White);
        var busy = SchoolLifeSystems.HasActiveSession(state, 0);
        _hud.DrawWorldChrome(state, _settings, null, 0, 0, busy, 1f, _combat);
        if (busy) _overlay.DrawOverlay(state, 0, 0, 1f);
        _batch.End();
        GraphicsDevice.SetRenderTarget(null);
        using var file = File.Create(Path.Combine(_folder, name + ".png"));
        window.SaveAsPng(file, window.Width, window.Height);
    }
}
