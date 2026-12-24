using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Audio;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// Loads the clips and plays what AudioDirector decides. Without a sound device it loads nothing and
/// every call does nothing.
/// </summary>
public sealed class AudioBank : IDisposable
{
    private readonly Dictionary<string, SoundEffect> _effects = [];
    private readonly Dictionary<MusicTrack, string> _music = [];
    private readonly Dictionary<SfxClip, SoundEffect> _sfx = [];
    private readonly Dictionary<VoiceLine, SoundEffect> _voices = [];
    private readonly Dictionary<string, SoundEffect> _talk = [];
    private readonly Dictionary<string, SoundEffectInstance> _playingMusic = [];
    private readonly List<TalkSound> _syllables = [];
    private bool _isTalking;
    private readonly AudioDirector _director;
    private readonly Random _random = new();
    private SoundEffectInstance? _playingVoice;
    private int _voiceStarts;
    private bool _hasDevice;
    private bool _muted;
    private float _volume = 0.8f;

    public AudioBank(bool muted)
    {
        _muted = muted;
        _hasDevice = TryOpenDevice();
        if (_hasDevice) LoadClips(Path.Combine(ContentBank.ContentRoot, "audio"));
        _director = new AudioDirector(
            track => _music.GetValueOrDefault(track),
            line => _voices.TryGetValue(line, out var clip) ? (float)clip.Duration.TotalSeconds : 0f);
        ApplyMasterVolume();
    }

    public bool Muted => _muted || !_hasDevice;

    public void SetMuted(bool muted)
    {
        _muted = muted;
        ApplyMasterVolume();
    }

    public void SetVolume(float volume)
    {
        _volume = volume;
        ApplyMasterVolume();
    }

    /// <summary>A new campaign opens with Sam's introduction. A loaded one carries on in silence.</summary>
    public void BeginCampaign(GameState state, bool isNew) => _director.BeginCampaign(state, isNew);

    public void Play(SfxClip clip, float volume = AudioMix.SfxLevel) => _director.Sfx.Add(new SfxCue(clip, volume));

    public void PlayEvents(IEnumerable<SimSoundEvent> events) => _director.Sfx.Add(events);

    /// <summary>The voice of the line on screen, once for each step it takes.</summary>
    public void Talk(Conversation conversation)
    {
        _isTalking = conversation.IsTalking;
        _syllables.AddRange(conversation.Sounds);
    }

    /// <summary>Call once a frame, after the frame's sounds are in. Pass null while no campaign is on screen.</summary>
    public void Update(float dt, GameState? state)
    {
        var cues = _director.Update(dt, state, _isTalking);
        var syllables = _syllables.ToList();
        _syllables.Clear();
        _isTalking = false;
        if (!_hasDevice) return;
        try
        {
            UpdateMusic();
            UpdateVoice();
            foreach (var cue in cues) PlayEffect(cue);
            foreach (var sound in syllables)
            {
                if (_talk.TryGetValue(sound.File, out var effect)) effect.Play(sound.Volume * _director.TalkGain, sound.Pitch, 0f);
            }
        }
        catch (Exception ex) when (ex is ExternalException or InvalidOperationException)
        {
            // Losing the sound card mid-game must not end the game.
            _hasDevice = false;
        }
    }

    public void Dispose()
    {
        _playingVoice?.Dispose();
        foreach (var instance in _playingMusic.Values) instance.Dispose();
        foreach (var effect in _effects.Values) effect.Dispose();
    }

    // The master volume also reaches sounds that are already playing.
    private void ApplyMasterVolume() => SoundEffect.MasterVolume = AudioMix.MasterGain(_volume, _muted);

    private void UpdateMusic()
    {
        var audible = _director.Music.Audible;
        foreach (var file in _playingMusic.Keys.Except(audible).ToList())
        {
            _playingMusic[file].Dispose();
            _playingMusic.Remove(file);
        }
        foreach (var file in audible)
        {
            var starting = !_playingMusic.TryGetValue(file, out var instance);
            if (starting)
            {
                instance = _effects[file].CreateInstance();
                instance.IsLooped = true;
                _playingMusic[file] = instance;
            }
            instance!.Volume = _director.MusicGain(file);
            if (starting) instance.Play();
        }
    }

    private void UpdateVoice()
    {
        if (_voiceStarts != _director.Voice.StartCount || _director.Voice.Current == null)
        {
            _playingVoice?.Dispose();
            _playingVoice = null;
        }
        if (_director.Voice.Current is not { } line) return;

        var starting = _playingVoice == null;
        _playingVoice ??= _voices[line].CreateInstance();
        _playingVoice.Volume = _director.VoiceGain;
        if (starting) _playingVoice.Play();
        _voiceStarts = _director.Voice.StartCount;
    }

    private void PlayEffect(SfxCue cue)
    {
        if (!_sfx.TryGetValue(cue.Clip, out var effect)) return;
        var pitch = AudioMix.PitchSpread(cue.Clip) * (_random.NextSingle() * 2f - 1f);
        effect.Play(cue.Volume, pitch, 0f);
    }

    private static bool TryOpenDevice()
    {
        try
        {
            SoundEffect.Initialize();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private void LoadClips(string root)
    {
        foreach (var track in Enum.GetValues<MusicTrack>())
        {
            if (Load(root, AudioCatalog.AssetFor(track)) is { } path) _music[track] = path;
        }
        foreach (var clip in Enum.GetValues<SfxClip>())
        {
            if (Load(root, AudioCatalog.AssetFor(clip)) is { } path) _sfx[clip] = _effects[path];
        }
        foreach (var file in TalkVoice.AllFiles)
        {
            if (Load(Path.Combine(root, TalkVoice.Folder, file)) is { } path) _talk[file] = _effects[path];
        }
        foreach (var line in Enum.GetValues<VoiceLine>())
        {
            if (Load(root, AudioCatalog.AssetFor(line)) is { } path) _voices[line] = _effects[path];
        }
    }

    /// <summary>Returns the path the clip was loaded from. Clips that share a fallback file share one buffer.</summary>
    private string? Load(string root, AudioAsset asset) => AudioCatalog.Locate(root, asset) is { } path ? Load(path) : null;

    private string? Load(string path)
    {
        if (!_hasDevice) return null;
        if (_effects.ContainsKey(path)) return path;
        try
        {
            using var stream = File.OpenRead(path);
            _effects[path] = SoundEffect.FromStream(stream);
            return path;
        }
        catch (NoAudioHardwareException)
        {
            _hasDevice = false;
            return null;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or ArgumentException or NotSupportedException or InvalidOperationException)
        {
            return null;
        }
    }
}
