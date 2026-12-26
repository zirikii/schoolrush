using System.Runtime.CompilerServices;
using System.Text.Json;
using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class AudioAssetTests
{
    private const int ShippedEventCount = 18;
    private static readonly string[] LocalChimes = ["romance_heart_chime.wav", "romance_confession.wav"];

    [Fact]
    public void AllThirtyClipsAreInTheManifestWithValidWavHeaders()
    {
        var entries = Manifest().ToDictionary(e => e.File);
        Assert.Equal(30, entries.Count);
        Assert.Equal(30 + LocalChimes.Length, AllAssets().Count);

        foreach (var (asset, channels) in AllAssets().Where(a => !LocalChimes.Contains(a.Asset.File)))
        {
            var file = "src/SchoolRush/Content/audio/" + asset.File.Replace('\\', '/');
            Assert.True(entries.TryGetValue(file, out var entry), $"{file} is not in the manifest");
            var path = Path.Combine(AudioRoot(), asset.File);
            var header = WavHeader.TryRead(path);
            Assert.True(header != null, $"{file} has no playable WAV header");
            Assert.Equal(channels, header!.Channels);
            Assert.Equal(44100, header.SampleRate);
            Assert.Equal(entry!.Bytes, new FileInfo(path).Length);
            Assert.True(Math.Abs(entry.Seconds - header.Seconds) < 0.02f, $"{file} is {header.Seconds}s, manifest says {entry.Seconds}s");
        }
    }

    /// <summary>The ones tools/build_romance_sfx.py makes. They are short, and quiet enough to sit under the talking.</summary>
    [Fact]
    public void TheRomanceChimesAreMadeHereAndPlayable()
    {
        foreach (var (file, longest) in LocalChimes.Zip([1.2f, 3f]))
        {
            var header = WavHeader.TryRead(Path.Combine(AudioRoot(), file));
            Assert.True(header != null, $"{file} has no playable WAV header");
            Assert.Equal((1, 44100), (header!.Channels, header.SampleRate));
            Assert.True(header.Seconds > 0.4f && header.Seconds < longest, $"{file} is {header.Seconds}s");
        }
        Assert.Equal(LocalChimes, new[] { SimSoundEvent.RomanceHeart, SimSoundEvent.RomanceConfess }.Select(e => AudioCatalog.AssetFor(AudioCatalog.CueFor(e).Clip).File).ToArray());
    }

    [Fact]
    public void EveryFallbackFileShipsAndIsPlayable()
    {
        foreach (var (asset, _) in AllAssets().Where(a => a.Asset.Fallback != null))
            Assert.True(WavHeader.TryRead(Path.Combine(AudioRoot(), asset.Fallback!)) != null, asset.Fallback!);
    }

    [Fact]
    public void EverySimEventPlaysTheClipTheManifestGivesIt()
    {
        var byEvent = Manifest()
            .SelectMany(e => e.Events.Select(name => (Event: Enum.Parse<SimSoundEvent>(name), e.Id)))
            .ToLookup(e => e.Event, e => e.Id);

        var events = Enum.GetValues<SimSoundEvent>();
        Assert.True(events.Length >= ShippedEventCount);
        var unmapped = new List<SimSoundEvent>();
        foreach (var ev in events)
        {
            var cue = AudioCatalog.CueFor(ev);
            Assert.True(cue.Volume is >= 0.55f and <= 0.70f, $"{ev} plays at {cue.Volume}");
            var clip = Path.GetFileNameWithoutExtension(AudioCatalog.AssetFor(cue.Clip).File);
            if (byEvent.Contains(ev)) Assert.True(byEvent[ev].Contains(clip), $"{ev} plays {clip}");
            else unmapped.Add(ev);
        }

        // The manifest names no clip for a gadget throw, nor for the five events added for it, nor for the local chimes
        Assert.Equal(
            [SimSoundEvent.GadgetThrow, SimSoundEvent.EnemyKo, SimSoundEvent.EnemyDash, SimSoundEvent.FurniturePlaced, SimSoundEvent.QuizCorrect, SimSoundEvent.QuizWrong, SimSoundEvent.RomanceHeart, SimSoundEvent.RomanceConfess],
            unmapped);
    }

    [Fact]
    public void EveryEffectIsReachableAndLightAndHeavyHitsDiffer()
    {
        var reached = Enum.GetValues<SimSoundEvent>().Select(e => AudioCatalog.CueFor(e).Clip).ToHashSet();
        reached.Add(SfxClip.MenuConfirm); // played by the menus
        Assert.Equal(Enum.GetValues<SfxClip>().Length, reached.Count);
        Assert.NotEqual(AudioCatalog.CueFor(SimSoundEvent.AttackLight).Clip, AudioCatalog.CueFor(SimSoundEvent.AttackHeavy).Clip);
        Assert.NotEqual(AudioCatalog.CueFor(SimSoundEvent.EnemyDash).Clip, AudioCatalog.CueFor(SimSoundEvent.DodgeRoll).Clip);
    }

    [Fact]
    public void MissingOrDamagedClipsFallBackAndVoicesGoQuiet()
    {
        var root = Directory.CreateTempSubdirectory("schoolrush-audio").FullName;
        try
        {
            var asset = AudioCatalog.AssetFor(SfxClip.PunchHit);
            Assert.True(AudioCatalog.Locate(root, asset) == null, "nothing to play");

            var fallback = Path.Combine(root, asset.Fallback!);
            File.Copy(Path.Combine(AudioRoot(), asset.Fallback!), fallback);
            Assert.Equal(fallback, AudioCatalog.Locate(root, asset) ?? "nothing");

            var wanted = Path.Combine(root, asset.File);
            Directory.CreateDirectory(Path.GetDirectoryName(wanted)!);
            var good = File.ReadAllBytes(Path.Combine(AudioRoot(), asset.File));
            foreach (var damaged in new[] { [], good[..20], good[..^500], new byte[200] })
            {
                File.WriteAllBytes(wanted, damaged);
                Assert.Equal(fallback, AudioCatalog.Locate(root, asset) ?? "nothing");
            }
            File.WriteAllBytes(wanted, good);
            Assert.Equal(wanted, AudioCatalog.Locate(root, asset) ?? "nothing");

            foreach (var line in Enum.GetValues<VoiceLine>())
                Assert.True(AudioCatalog.Locate(root, AudioCatalog.AssetFor(line)) == null, $"{line} has no stand-in");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    internal static string AudioRoot([CallerFilePath] string thisFile = "") =>
        Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "..", "src", "SchoolRush", "Content", "audio");

    private static List<(AudioAsset Asset, int Channels)> AllAssets() =>
    [
        .. Enum.GetValues<MusicTrack>().Select(t => (AudioCatalog.AssetFor(t), 2)),
        .. Enum.GetValues<SfxClip>().Select(c => (AudioCatalog.AssetFor(c), 1)),
        .. Enum.GetValues<VoiceLine>().Select(l => (AudioCatalog.AssetFor(l), 1))
    ];

    private sealed record ManifestEntry(string Id, string File, long Bytes, float Seconds, string[] Events);

    private static List<ManifestEntry> Manifest()
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(AudioRoot(), "elevenlabs", "audio-manifest.json")));
        return json.RootElement.GetProperty("assets").EnumerateArray().Select(a => new ManifestEntry(
            a.GetProperty("id").GetString()!,
            a.GetProperty("file").GetString()!,
            a.GetProperty("bytes").GetInt64(),
            a.GetProperty("duration_seconds").GetSingle(),
            a.TryGetProperty("events", out var events) ? events.EnumerateArray().Select(e => e.GetString()!).ToArray() : [])).ToList();
    }
}
