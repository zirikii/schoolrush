using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush.PlaytestProbe;

/// <summary>
/// Draws the whole screen, HUD included, the way the game does. The graphics card only frees a picture between frames,
/// and a whole run is one frame, so every picture reuses the same two targets.
/// </summary>
internal sealed class ScreenPainter
{
    private static readonly Color Backstage = new(44, 28, 18);

    private readonly GraphicsDevice _device;
    private readonly ScreenView _view;
    private readonly SpriteBatch _batch;
    private readonly PlayerSprites _players;
    private readonly UiSkin _skin;
    private readonly ZoneRenderer _zones;
    private readonly CombatRenderer _combat;
    private readonly MinigameOverlay _overlay;
    private readonly RpgHud _hud;
    private readonly RenderTarget2D _world;

    public ScreenPainter(GraphicsDevice device, ScreenView view)
    {
        (_device, _view, _batch) = (device, view, new SpriteBatch(device));
        var art = new ContentBank(device);
        _players = new PlayerSprites(device, art);
        _skin = new UiSkin(_batch, art, _players) { View = view };
        var world = new WorldBatch(_batch);
        _zones = new ZoneRenderer(world, art, _players);
        _combat = new CombatRenderer(world, art, _skin);
        var garden = new GardenScreen(_skin, art);
        _overlay = new MinigameOverlay(world, art, _skin, new CustomizerScreen(device, art, _skin, _players), garden);
        _hud = new RpgHud(_skin, _players, garden, new PlannerOverlay(_skin, art));
        _world = new RenderTarget2D(device, Constants.LogicalWidth, Constants.LogicalHeight);
        Picture = new RenderTarget2D(device, view.WindowW, view.WindowH);
    }

    public GameSettings Settings { get; } = new();

    public RenderTarget2D Picture { get; }

    public void Paint(GameState state, Conversation talk, float cameraX, float cameraY, float time, float fade = 0f)
    {
        foreach (var player in state.Players) _players.Wear(player.PlayerId, player.Appearance);
        var zone = WillowCreekWorld.GetZone(state.LocalPlayer.Zone);
        var busy = SchoolLifeSystems.HasActiveSession(state, state.LocalPlayerId);
        var prompt = busy || RpgSimulation.HasActiveDialogue(state, state.LocalPlayerId) || CombatSystem.IsInActiveCombat(state, state.LocalPlayerId)
            ? null
            : RpgSimulation.FindNearbyInteractable(state, state.LocalPlayerId);

        _device.SetRenderTarget(_world);
        _device.Clear(Backstage);
        _batch.Begin(samplerState: SamplerState.PointClamp);
        var (shakeX, shakeY) = CombatSystem.GetCameraShakeOffset(state.Combat, time);
        _zones.DrawZone(state, zone, cameraX + shakeX, cameraY + shakeY, time, prompt, _overlay, _combat);
        _batch.End();

        _device.SetRenderTarget(Picture);
        _device.Clear(Backstage);
        var fit = Matrix.CreateScale(_view.Scale) * Matrix.CreateTranslation(_view.OffsetX, _view.OffsetY, 0f);
        _batch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: fit);
        _batch.Draw(_world, new Rectangle(0, 0, HudLayout.DesignWidth, HudLayout.DesignHeight), Color.White);
        if (fade > 0.01f) _skin.Dim(Math.Clamp(fade, 0f, 0.85f));
        _hud.DrawWorldChrome(state, Settings, talk, prompt, 0, 0, busy, time, _combat);
        if (busy) _overlay.DrawOverlay(state, 0, 0, time);
        _batch.End();
        _device.SetRenderTarget(null);
    }
}
