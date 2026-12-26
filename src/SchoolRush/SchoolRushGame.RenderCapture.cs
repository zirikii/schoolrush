using System.Diagnostics;
using System.Runtime;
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
        const int warmUp = 8, timed = 16, enoughColours = 250;
        const double longEnough = 4000;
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
            var (watch, slowest, garbage, count) = (new Stopwatch(), 0.0, 0L, 0);
            var started = Stopwatch.GetTimestamp();
            // A collection would count what is left of a thread's buffer as used. So there is none until this is over.
            var quiet = GC.TryStartNoGCRegion(64 << 20);
            for (var frame = 0; frame < warmUp + timed; frame++)
            {
                // Software that draws a frame in a second has shown what it can do after a few.
                if (count >= 2 && Stopwatch.GetElapsedTime(started).TotalMilliseconds > longEnough) break;
                if (frame is > 0 and < warmUp && Stopwatch.GetElapsedTime(started).TotalMilliseconds > longEnough / 2) frame = warmUp;
                var before = watch.Elapsed.TotalMilliseconds;
                if (frame >= warmUp) watch.Start();
                _stage.Draw(_zoneRenderer, state, zone, x, y, RenderShowcase.StartTime + frame * RenderShowcase.FrameSeconds, null, null, null, target);
                // Reading a pixel back waits until the graphics card is done.
                target.GetData(0, new Rectangle(0, 0, 1, 1), pixels, 0, 1);
                watch.Stop();
                if (frame < warmUp) continue;
                count++;
                slowest = Math.Max(slowest, watch.Elapsed.TotalMilliseconds - before);
                garbage = Math.Max(garbage, _stage.LightingGarbage);
            }
            if (quiet && GCSettings.LatencyMode == GCLatencyMode.NoGCRegion) GC.EndNoGCRegion();
            target.GetData(pixels);
            using (var file = File.Create(Path.Combine(folder, $"lighting-{spot.Id}.png"))) target.SaveAsPng(file, target.Width, target.Height);
            var colours = MemoryMarshal.Cast<Color, uint>(pixels).ToArray().Distinct().Take(enoughColours).Count();
            yield return new($"Lighting ({spot.Id})", colours >= enoughColours && garbage == 0,
                $"{watch.Elapsed.TotalMilliseconds / count:0.0} ms a frame, {slowest:0.0} at most, {pipeline.DrawCalls} draw calls, {pipeline.Quads} pictures, {garbage} bytes of garbage, {(colours >= enoughColours ? $"{enoughColours}+" : colours)} colours");
        }
    }
}
