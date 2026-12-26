using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// Draws the world picture with the best graphics this computer has: lit by <see cref="WorldPipeline"/>, or painted straight
/// on the way it was before there was one.
/// </summary>
public sealed class WorldStage : IDisposable
{
    private static readonly Color Backstage = new(44, 28, 18);
    /// <summary>A view that moves further than this between two frames has been put somewhere else.</summary>
    private const float Leap = 96f;

    private readonly SpriteBatch _sprites;
    private readonly MaterialBank? _materials;
    private readonly WorldPipeline? _pipeline;
    private ZoneId? _zone;
    private GameState? _state;
    private float _time;
    private Vector2 _origin;

    public WorldStage(GraphicsDevice device, SpriteBatch sprites, ContentBank art, PlayerSprites players, GraphicsMode mode)
    {
        _sprites = sprites;
        Batch = new WorldBatch(sprites);
        if (mode == GraphicsMode.Classic)
        {
            Problem = "simple graphics were asked for";
            return;
        }
        _materials = new MaterialBank(device, art);
        _pipeline = WorldPipeline.TryCreate(device, _materials, mustBeFast: mode == GraphicsMode.Auto, out var problem);
        Problem = problem;
        if (_pipeline != null) players.Painted = _materials.Repaint;
        else
        {
            _materials.Dispose();
            _materials = null;
        }
    }

    /// <summary>What everything in the world draws through.</summary>
    public WorldBatch Batch { get; }

    public WorldPipeline? Pipeline => _pipeline;

    /// <summary>Why there is no lighting, or null when there is.</summary>
    public string? Problem { get; }

    /// <summary>Bytes the last frame's lighting left for the garbage collector, which should be none.</summary>
    public long LightingGarbage { get; private set; }

    public void Draw(ZoneRenderer zones, GameState state, ZoneDefinition zone, float camX, float camY, float time, InteractablePrompt? prompt, MinigameOverlay? overlay, CombatRenderer? combat, RenderTarget2D target)
    {
        var device = _sprites.GraphicsDevice;
        if (_pipeline == null)
        {
            device.SetRenderTarget(target);
            device.Clear(Backstage);
            _sprites.Begin(samplerState: SamplerState.PointClamp);
            zones.DrawZone(state, zone, camX, camY, time, prompt, overlay, combat);
            _sprites.End();
            return;
        }

        var origin = new Vector2(-(int)MathF.Round(camX), -(int)MathF.Round(camY));
        var cut = _zone != zone.Id || !ReferenceEquals(_state, state) || time < _time || time - _time > 0.5f || Vector2.Distance(origin, _origin) > Leap;
        (_zone, _state, _time, _origin) = (zone.Id, state, time, origin);
        Batch.Begin(origin, cut);
        try
        {
            zones.DrawZone(state, zone, camX, camY, time, prompt, overlay, combat);
        }
        finally
        {
            Batch.End();
        }
        var allocated = GC.GetAllocatedBytesForCurrentThread();
        _pipeline.Render(Batch, zones.Light, origin, new Vector2(zone.Width * Constants.TileSize, zone.Height * Constants.TileSize), time, cut, target);
        LightingGarbage = GC.GetAllocatedBytesForCurrentThread() - allocated;
    }

    public void Dispose()
    {
        _pipeline?.Dispose();
        _materials?.Dispose();
    }
}
