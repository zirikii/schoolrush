using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush.PlaytestProbe;

/// <summary>
/// Films <see cref="FairPerformance"/> at 30 pictures a second, with sound. Every part plays the whole thing and only draws
/// its own share, so several can run side by side. Part 0 also mixes the sound and prints when each scene starts.
/// </summary>
internal sealed class FilmProbe : Game
{
    private const int TicksPerPicture = 2;

    private readonly string _file;
    private readonly int _part;
    private readonly int _parts;
    private ScreenPainter _painter = null!;

    public FilmProbe(string file, int part, int parts)
    {
        (_file, _part, _parts) = (file, part, parts);
        _ = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = 320, PreferredBackBufferHeight = 240, GraphicsProfile = GraphicsProfile.HiDef };
    }

    protected override void LoadContent() =>
        _painter = new ScreenPainter(GraphicsDevice, ScreenView.Fit(HudLayout.DesignWidth, HudLayout.DesignHeight));

    protected override void Update(GameTime gameTime)
    {
        var ticks = _part == 0 ? MixTheSound() : new FairPerformance().Play().Count();
        var pictures = ticks / TicksPerPicture;
        Film(pictures * _part / _parts, pictures * (_part + 1) / _parts);
        Exit();
    }

    private int MixTheSound()
    {
        var performance = new FairPerformance();
        var state = performance.State;
        var mixer = new SoundMixer(Path.Combine(ContentBank.ContentRoot, "audio"));
        var director = mixer.NewDirector();
        director.BeginCampaign(state, isNew: false);
        var talk = new Conversation();
        var (ticks, chapter) = (0, "");
        foreach (var events in performance.Play())
        {
            talk.Update(state, FairPerformance.Tick);
            director.Sfx.Add(events);
            mixer.Tick(director, director.Update(FairPerformance.Tick, state, talk.IsTalking), talk.Sounds, [], talk.Phrase, talk.IsTalking, FairPerformance.Tick);
            var now = state.Scene is { } scene ? scene.Id.ToString() : state.Combat is { Active: true, Fair: { } fair } ? $"Round {fair.Round + 1}" : state.Act1Victory is { Showing: true } ? "Summary" : state.LocalPlayer.Zone.ToString();
            if (now != chapter) Console.WriteLine($"{TimeSpan.FromSeconds(ticks * FairPerformance.Tick):mm\\:ss\\.f} {chapter = now}");
            ticks++;
        }
        mixer.Save(Path.ChangeExtension(_file, ".wav"));
        Console.WriteLine($"{TimeSpan.FromSeconds(ticks * FairPerformance.Tick):mm\\:ss\\.f} end");
        return ticks;
    }

    private void Film(int from, int to)
    {
        var size = $"{_painter.Picture.Width}x{_painter.Picture.Height}";
        using var encoder = Process.Start(new ProcessStartInfo("ffmpeg", $"-y -loglevel error -f rawvideo -pix_fmt rgba -s {size} -r 30 -i - -c:v libx264 -preset medium -crf 20 -pix_fmt yuv420p -threads 1 \"{_file}\"") { RedirectStandardInput = true })!;
        var pixels = new byte[_painter.Picture.Width * _painter.Picture.Height * 4];
        var performance = new FairPerformance();
        var state = performance.State;
        var talk = new Conversation();
        var (cameraX, cameraY) = WorldCamera.Target(state);
        var (tick, fade, cuts) = (0, 1f, state.ZoneTransitionCounter);
        foreach (var _ in performance.Play())
        {
            fade = Math.Max(0f, fade - FairPerformance.Tick * 3.8f);
            talk.Update(state, FairPerformance.Tick);
            var (toX, toY) = WorldCamera.Target(state);
            if (cuts != state.ZoneTransitionCounter) (cuts, fade, cameraX, cameraY) = (state.ZoneTransitionCounter, 1f, toX, toY);
            else (cameraX, cameraY) = (cameraX + (toX - cameraX) * FairPerformance.Tick * 10f, cameraY + (toY - cameraY) * FairPerformance.Tick * 10f);

            var picture = tick / TicksPerPicture;
            if (tick++ % TicksPerPicture != 0 || picture < from) continue;
            if (picture >= to) break;
            _painter.Paint(state, talk, cameraX, cameraY, tick * FairPerformance.Tick, fade);
            _painter.Picture.GetData(pixels);
            encoder.StandardInput.BaseStream.Write(pixels);
        }
        encoder.StandardInput.Close();
        encoder.WaitForExit();
        Console.WriteLine($"part {_part}: pictures {from} to {to}");
    }
}
