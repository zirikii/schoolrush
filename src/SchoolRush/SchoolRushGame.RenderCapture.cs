using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>The still pictures of <see cref="RenderShowcase"/>, for comparing how two versions of the game draw the same thing.</summary>
public sealed partial class SchoolRushGame
{
    private int _showcaseFrame;

    private void RunCaptureRender()
    {
        if (_capture == null) return;
        const int frames = RenderShowcase.SettleFrames;
        _capture.ShotDue = null;
        var (index, frame) = Math.DivRem(_showcaseFrame++, frames);
        if (index >= RenderShowcase.Spots.Count)
        {
            Exit();
            return;
        }
        var spot = RenderShowcase.Spots[index];
        if (frame == 0) Enter(RenderShowcase.SetUp(spot), isNew: true);
        _time = RenderShowcase.StartTime + frame * RenderShowcase.FrameSeconds;
        if (frame == frames - 1) _capture.ShotDue = spot.Id;
    }

    /// <summary>
    /// Draws every showcase place with this computer's graphics, and says how long a frame takes from start to finish. A
    /// driver that is too old for the lighting passes, because the game then draws the simple way.
    /// </summary>
    private IEnumerable<SelfCheck.Check> CheckLighting(string folder)
    {
        const int warmUp = 10, timed = 20, enoughColours = 250;
        if (_stage.Pipeline is not { } pipeline)
        {
            yield return new("Lighting", !GraphicsDevice.IsCoreProfile || _options.Graphics == GraphicsMode.Classic, $"simple graphics, because {_stage.Problem}");
            yield break;
        }
        var target = _worldTarget!;
        var pixels = new Color[target.Width * target.Height];
        foreach (var spot in RenderShowcase.Spots)
        {
            var state = RenderShowcase.SetUp(spot);
            foreach (var player in state.Players) _players.Wear(player.PlayerId, player.Appearance);
            var zone = WillowCreekWorld.GetZone(spot.Zone);
            var (x, y) = WorldCamera.Target(state);
            var (watch, slowest, garbage) = (new Stopwatch(), 0.0, 0L);
            for (var frame = 0; frame < warmUp + timed; frame++)
            {
                var before = watch.Elapsed.TotalMilliseconds;
                if (frame >= warmUp) watch.Start();
                _stage.Draw(_zoneRenderer, state, zone, x, y, RenderShowcase.StartTime + frame * RenderShowcase.FrameSeconds, null, null, null, target);
                // Reading a pixel back waits until the graphics card is done.
                target.GetData(0, new Rectangle(0, 0, 1, 1), pixels, 0, 1);
                watch.Stop();
                if (frame < warmUp) continue;
                slowest = Math.Max(slowest, watch.Elapsed.TotalMilliseconds - before);
                garbage = Math.Max(garbage, _stage.LightingGarbage);
            }
            target.GetData(pixels);
            using (var file = File.Create(Path.Combine(folder, $"lighting-{spot.Id}.png"))) target.SaveAsPng(file, target.Width, target.Height);
            var colours = MemoryMarshal.Cast<Color, uint>(pixels).ToArray().Distinct().Take(enoughColours).Count();
            yield return new($"Lighting ({spot.Id})", colours >= enoughColours && garbage == 0,
                $"{watch.Elapsed.TotalMilliseconds / timed:0.0} ms a frame, {slowest:0.0} at most, {pipeline.DrawCalls} draw calls, {pipeline.Quads} pictures, {garbage} bytes of garbage, {(colours >= enoughColours ? $"{enoughColours}+" : colours)} colours");
        }
    }
}
