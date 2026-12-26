namespace SchoolRush.Core;

/// <summary>Turns a frame's worth of effects into the few worth hearing.</summary>
public sealed class SfxQueue
{
    /// <summary>Copies of one clip closer than this blur together.</summary>
    public const float RepeatSeconds = 0.06f;
    public const float AlertRepeatSeconds = 1f;

    private readonly Dictionary<SfxClip, float> _pending = [];
    private readonly Dictionary<SfxClip, float> _resting = [];

    public void Add(SfxCue cue) =>
        _pending[cue.Clip] = Math.Max(cue.Volume, _pending.GetValueOrDefault(cue.Clip));

    public void Add(IEnumerable<SimSoundEvent> events)
    {
        var batch = events.ToList();
        // A finished goal usually brings a clue and a level with it. The fanfare speaks for all of them.
        var fanfare = batch.Any(e => AudioCatalog.CueFor(e).Clip == SfxClip.QuestFanfare);
        foreach (var ev in batch)
        {
            if (fanfare && ev is SimSoundEvent.ClueFound or SimSoundEvent.SkillUp) continue;
            Add(AudioCatalog.CueFor(ev));
        }
    }

    public List<SfxCue> Take(float dt)
    {
        foreach (var clip in _resting.Keys.ToList())
        {
            _resting[clip] -= dt;
            if (_resting[clip] <= 0f) _resting.Remove(clip);
        }

        var cues = new List<SfxCue>();
        foreach (var (clip, volume) in _pending)
        {
            if (!_resting.TryAdd(clip, clip == SfxClip.SuspicionAlert ? AlertRepeatSeconds : RepeatSeconds)) continue;
            cues.Add(new SfxCue(clip, volume));
        }
        _pending.Clear();
        return cues;
    }
}

/// <summary>
/// Everything about the sound of the game except the speakers: what music, voice and effects should be
/// heard this frame and how loud. AudioBank plays the result.
/// </summary>
public sealed class AudioDirector(Func<MusicTrack, string?> musicFile, Func<VoiceLine, float> voiceSeconds)
{
    private readonly VoiceDirector _voices = new();
    private readonly MusicDucker _ducker = new();
    private float _hush = 1f;

    public MusicCrossfader Music { get; } = new();
    public VoiceChannel Voice { get; } = new(voiceSeconds);
    public SfxQueue Sfx { get; } = new();

    public float MusicDuck => _ducker.Level;
    /// <summary>The talking sound stands in for a voice, so it keeps quiet while there is a real one.</summary>
    public float TalkGain => Voice.Current == null ? AudioMix.TalkLevel : 0f;
    public float VoiceGain => Voice.Current is { } line ? AudioMix.VoiceLevel(line) * Voice.Gain : 0f;
    public float MusicGain(string file) => AudioMix.MusicLevel * Music.Gain(file) * _ducker.Level * _hush;

    public void BeginCampaign(GameState state, bool isNew)
    {
        Voice.Reset();
        _voices.Begin(state, isNew);
    }

    /// <summary>
    /// Advances one frame and returns the effects to start. Pass null while no campaign is on screen, and whether a
    /// line is up, which turns the music down a little.
    /// </summary>
    public List<SfxCue> Update(float dt, GameState? state, bool isTalking = false)
    {
        if (state == null) Voice.Reset();
        foreach (var line in _voices.Observe(state, dt)) Voice.Request(line);
        Voice.Update(dt);

        var speaking = Voice.Current != null;
        _ducker.Update(dt, speaking ? MusicDucker.DuckedLevel : isTalking ? AudioMix.MusicUnderTalk : 1f);

        var hushTo = state?.Scene is { } scene && SceneDirector.IsHushed(scene) ? AudioMix.HushedMusic
            // Two tunes at once are none, so the room's own music is all there is.
            : state != null && MusicSystem.IsMusicMade(state) ? 0f : 1f;
        _hush += Math.Clamp(hushTo - _hush, -dt / AudioMix.HushSeconds, dt / AudioMix.HushSeconds);

        var track = MusicSelector.Select(state);
        Music.Update(dt, musicFile(track), track == MusicTrack.CombatBrawl ? MusicCrossfader.CombatFadeSeconds : MusicCrossfader.FadeSeconds);

        var cues = Sfx.Take(dt);
        return speaking ? cues.ConvertAll(c => c with { Volume = c.Volume * AudioMix.SfxUnderVoice }) : cues;
    }
}
