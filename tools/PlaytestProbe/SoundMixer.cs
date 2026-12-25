using SchoolRush.Core;

namespace SchoolRush.PlaytestProbe;

/// <summary>Mixes what the game would play into one 44.1 kHz stereo WAV file, from the same decisions the speakers get.</summary>
internal sealed class SoundMixer
{
    public const int Rate = 44100;

    private readonly string _root;
    private readonly Dictionary<string, float[]> _clips = [];
    private readonly Dictionary<string, int> _music = [];
    private readonly List<(float[] Clip, double At, double Step, float Volume)> _effects = [];
    private readonly List<short> _out = [];
    private readonly Random _dice = new(1);
    private readonly AudioDirector _director;
    private int _voiceStarts;
    private int _voiceAt;
    private (short[] Notes, int At, float Volume)? _phrase;
    private float _phraseFade;

    public SoundMixer(string audioRoot, GameState state)
    {
        _root = audioRoot;
        _director = new AudioDirector(
            track => AudioCatalog.Locate(_root, AudioCatalog.AssetFor(track)),
            line => AudioCatalog.Locate(_root, AudioCatalog.AssetFor(line)) is { } path ? Clip(path).Length / 2f / Rate : 0f);
        _director.BeginCampaign(state, isNew: false);
    }

    public void Tick(GameState state, IEnumerable<SimSoundEvent> events, Conversation talk, float dt)
    {
        _director.Sfx.Add(events);
        foreach (var cue in _director.Update(dt, state, talk.IsTalking))
        {
            if (AudioCatalog.Locate(_root, AudioCatalog.AssetFor(cue.Clip)) is not { } path) continue;
            _effects.Add((Clip(path), 0, Math.Pow(2, AudioMix.PitchSpread(cue.Clip) * (_dice.NextSingle() * 2f - 1f)), cue.Volume));
        }

        foreach (var sound in talk.Sounds)
            _effects.Add((Clip(Path.Combine(_root, TalkVoice.Folder, sound.File)), 0, Math.Pow(2, sound.Pitch), sound.Volume * _director.TalkGain));

        var mix = new float[(int)MathF.Round(Rate * dt) * 2];
        foreach (var file in _director.Music.Audible)
        {
            var (clip, at, gain) = (Clip(file), _music.GetValueOrDefault(file), _director.MusicGain(file));
            for (var i = 0; i < mix.Length; i++) mix[i] += clip[(at + i) % clip.Length] * gain;
            _music[file] = (at + mix.Length) % clip.Length;
        }
        foreach (var file in _music.Keys.Except(_director.Music.Audible).ToList()) _music.Remove(file);

        if (_voiceStarts != _director.Voice.StartCount) (_voiceStarts, _voiceAt) = (_director.Voice.StartCount, 0);
        if (_director.Voice.Current is { } line)
        {
            var clip = Clip(AudioCatalog.Locate(_root, AudioCatalog.AssetFor(line))!);
            for (var i = 0; i < mix.Length && _voiceAt < clip.Length; i++) mix[i] += clip[_voiceAt++] * _director.VoiceGain;
        }

        AddPhrase(mix, talk, dt);
        for (var e = _effects.Count - 1; e >= 0; e--)
        {
            var (clip, at, step, volume) = _effects[e];
            for (var i = 0; i < mix.Length / 2 && (int)at < clip.Length / 2; i++, at += step)
                (mix[i * 2], mix[i * 2 + 1]) = (mix[i * 2] + clip[(int)at * 2] * volume, mix[i * 2 + 1] + clip[(int)at * 2 + 1] * volume);
            if ((int)at >= clip.Length / 2) _effects.RemoveAt(e);
            else _effects[e] = (clip, at, step, volume);
        }
        foreach (var sample in mix) _out.Add((short)(Math.Clamp(sample * 0.8f, -1f, 1f) * short.MaxValue));
    }

    /// <summary>The words' own sound, which fades quickly when they are hurried along.</summary>
    private void AddPhrase(float[] mix, Conversation talk, float dt)
    {
        const float fadeSeconds = 0.06f;
        if (talk.Phrase is { } next)
        {
            var note = WavHeader.TryReadSamples(Path.Combine(_root, TalkVoice.Folder, next.Voice.File))!;
            (_phrase, _phraseFade) = ((next.Render(note, TalkVoice.SampleRate, _dice), 0, next.Volume), 1f);
        }
        if (_phrase is not { } phrase) return;
        if (!talk.IsTalking) _phraseFade = Math.Max(0f, _phraseFade - dt / fadeSeconds);
        var gain = phrase.Volume * _director.TalkGain * _phraseFade / 32768f;
        for (var i = 0; i < mix.Length; i++)
        {
            var at = phrase.At + i / 2;
            if (at < phrase.Notes.Length) mix[i] += phrase.Notes[at] * gain;
        }
        _phrase = phrase with { At = phrase.At + mix.Length / 2 };
    }

    public void Save(string path)
    {
        using var writer = new BinaryWriter(File.Create(path));
        var bytes = _out.Count * 2;
        writer.Write("RIFF"u8);
        writer.Write(36 + bytes);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)2);
        writer.Write(Rate);
        writer.Write(Rate * 4);
        writer.Write((short)4);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(bytes);
        foreach (var sample in _out) writer.Write(sample);
    }

    /// <summary>A clip as 44.1 kHz stereo, whatever it was recorded in.</summary>
    private float[] Clip(string path)
    {
        if (_clips.TryGetValue(path, out var known)) return known;
        var header = WavHeader.TryRead(path) ?? throw new InvalidDataException(path);
        var file = File.ReadAllBytes(path);
        var data = file.AsSpan().IndexOf("data"u8) + 8;
        var frames = (int)(header.DataBytes / (header.Channels * 2));
        var clip = new float[(int)((long)frames * Rate / header.SampleRate) * 2];
        for (var i = 0; i < clip.Length; i++)
        {
            var frame = (int)((long)(i / 2) * header.SampleRate / Rate);
            clip[i] = BitConverter.ToInt16(file, data + (frame * header.Channels + i % header.Channels) * 2) / 32768f;
        }
        return _clips[path] = clip;
    }
}
