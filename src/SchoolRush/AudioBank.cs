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
    private readonly Dictionary<string, SoundEffect> _talkEffects = [];
    private readonly Dictionary<string, short[]> _talkNotes = [];
    private readonly Dictionary<string, SoundEffectInstance> _playingMusic = [];
    private readonly List<TalkSound> _talkSounds = [];
    private readonly Dictionary<string, SoundEffect> _instruments = [];
    private readonly List<NoteSound> _notes = [];
    private TalkPhrase? _phrase;
    private TalkPhrase? _waitingPhrase;
    private TalkPlayer? _talk;
    private bool _isTalking;
    private readonly AudioDirector _director;
    private readonly Random _random = new();
    private SoundEffectInstance? _playingVoice;
    private int _voiceStarts;
    private bool _hasDevice;
    private bool _muted;
    private float _volume = 0.8f;

    private readonly SoundMixer? _film;

    /// <param name="film">Gets everything there is to hear for a recording, muted or not.</param>
    public AudioBank(bool muted, SoundMixer? film = null)
    {
        _film = film;
        _muted = muted;
        _hasDevice = TryOpenDevice();
        if (_hasDevice) LoadClips(Path.Combine(ContentBank.ContentRoot, "audio"));
        _director = new AudioDirector(
            track => _music.GetValueOrDefault(track) ?? film?.FileFor(track),
            line => _voices.TryGetValue(line, out var clip) ? (float)clip.Duration.TotalSeconds : film?.SecondsOf(line) ?? 0f);
        ApplyMasterVolume();
    }

    public bool Muted => _muted || !_hasDevice;

    /// <summary>Why the game is silent on this machine, or null while sound works.</summary>
    public string? DeviceError { get; private set; }

    /// <summary>Clips that could be loaded, out of all the music, effects, voices and instruments there are.</summary>
    public (int Loaded, int Expected) ClipCount => (_music.Count + _sfx.Count + _voices.Count + _instruments.Count,
        Enum.GetValues<MusicTrack>().Length + Enum.GetValues<SfxClip>().Length + Enum.GetValues<VoiceLine>().Length + InstrumentSounds.AllFiles.Count());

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

    /// <summary>The voice of the line on screen, once for each step it takes. Without this call it falls silent.</summary>
    public void Talk(Conversation conversation)
    {
        _isTalking = conversation.IsTalking;
        _phrase = conversation.Phrase ?? _phrase;
        _talkSounds.AddRange(conversation.Sounds);
    }

    /// <summary>Notes from the Music Room. They are part of the game and not of the music, so they keep their level under a voice.</summary>
    public void PlayNotes(IEnumerable<NoteSound> notes) => _notes.AddRange(notes);

    /// <summary>Call once a frame, after the frame's sounds are in. Pass null while no campaign is on screen.</summary>
    public void Update(float dt, GameState? state)
    {
        var cues = _director.Update(dt, state, _isTalking);
        var talkSounds = _talkSounds.ToList();
        var (phrase, isTalking) = (_phrase, _isTalking);
        _talkSounds.Clear();
        var notes = _notes.ToList();
        _notes.Clear();
        (_phrase, _isTalking) = (null, false);
        _film?.Tick(_director, cues, talkSounds, notes, phrase, isTalking, dt);
        if (!_hasDevice) return;
        try
        {
            UpdateMusic();
            UpdateVoice();
            UpdateTalk(phrase, isTalking, dt);
            foreach (var cue in cues) PlayEffect(cue);
            foreach (var sound in talkSounds)
            {
                if (_talkEffects.TryGetValue(sound.File, out var effect)) effect.Play(sound.Volume * _director.TalkGain, sound.Pitch, 0f);
            }
            foreach (var note in notes)
            {
                var (file, pitch) = InstrumentSounds.Locate(note);
                if (_instruments.TryGetValue(file, out var effect)) effect.Play(note.Volume * AudioMix.NoteLevel, pitch, 0f);
            }
        }
        catch (Exception ex) when (ex is ExternalException or InvalidOperationException)
        {
            // Losing the sound card mid-game must not end the game.
            _hasDevice = false;
            DeviceError = ex.Message;
        }
    }

    public void Dispose()
    {
        _playingVoice?.Dispose();
        _talk?.Dispose();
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

    private void UpdateTalk(TalkPhrase? phrase, bool isTalking, float dt)
    {
        if (_talk?.Update(isTalking, _director.TalkGain, dt) == false) StopTalk();
        _waitingPhrase = isTalking ? phrase ?? _waitingPhrase : null;
        // After a slow frame the words catch up at once but the sound can't, so the next phrase may come too early.
        if (_waitingPhrase is not { } next || (_talk != null && !next.StartsLine)) return;
        _waitingPhrase = null;
        StopTalk();
        if (!_talkNotes.TryGetValue(next.Voice.File, out var note)) return;
        _talk = new TalkPlayer(next, next.Render(note, TalkVoice.SampleRate, _random));
        _talk.Update(isTalking, _director.TalkGain, dt);
    }

    private void StopTalk()
    {
        _talk?.Dispose();
        _talk = null;
    }

    private void PlayEffect(SfxCue cue)
    {
        if (!_sfx.TryGetValue(cue.Clip, out var effect)) return;
        var pitch = AudioMix.PitchSpread(cue.Clip) * (_random.NextSingle() * 2f - 1f);
        effect.Play(cue.Volume, pitch, 0f);
    }

    private bool TryOpenDevice()
    {
        try
        {
            SoundEffect.Initialize();
            return true;
        }
        catch (Exception ex)
        {
            DeviceError = ex.Message;
            Console.Error.WriteLine($"Playing without sound: {ex.Message}");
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
            if (Load(Path.Combine(root, TalkVoice.Folder, file)) is not { } path) continue;
            _talkEffects[file] = _effects[path];
            if (WavHeader.TryReadSamples(path) is { } samples) _talkNotes[file] = samples;
        }
        foreach (var file in InstrumentSounds.AllFiles)
        {
            if (Load(Path.Combine(root, InstrumentSounds.Folder, file)) is { } path) _instruments[file] = _effects[path];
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

/// <summary>One phrase of the talking sound. It ends with the words, or fades quickly when they are hurried along or left.</summary>
internal sealed class TalkPlayer : IDisposable
{
    private const float FadeSeconds = 0.06f;

    private readonly SoundEffect _clip;
    private readonly SoundEffectInstance _instance;
    private readonly float _volume;
    private float _fade = 1f;
    private bool _started;

    public TalkPlayer(TalkPhrase phrase, short[] samples)
    {
        _clip = new SoundEffect(MemoryMarshal.AsBytes<short>(samples).ToArray(), TalkVoice.SampleRate, AudioChannels.Mono);
        _instance = _clip.CreateInstance();
        _volume = phrase.Volume;
    }

    /// <summary>Returns false once there is nothing left to hear.</summary>
    public bool Update(bool isTalking, float gain, float dt)
    {
        if (!isTalking) _fade = Math.Max(0f, _fade - dt / FadeSeconds);
        _instance.Volume = _volume * gain * _fade;
        if (!_started) _instance.Play();
        _started = true;
        return _fade > 0f && _instance.State == SoundState.Playing;
    }

    public void Dispose()
    {
        _instance.Dispose();
        _clip.Dispose();
    }
}
