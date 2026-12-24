using Microsoft.Xna.Framework.Audio;
using SchoolRush.Core;

namespace SchoolRush;

public sealed class AudioBank : IDisposable
{
    private readonly Dictionary<string, SoundEffect> _sfx = [];
    private SoundEffectInstance? _music;
    public bool Muted { get; private set; }
    public float Volume { get; private set; } = 0.8f;

    public AudioBank(bool muted)
    {
        Muted = muted;
        foreach (var name in new[] { "bell", "click", "place", "dash", "quiz", "success", "fanfare", "music" })
        {
            var path = Path.Combine(ContentBank.ContentRoot, "audio", name + ".wav");
            if (!File.Exists(path)) continue;
            try
            {
                using var stream = File.OpenRead(path);
                _sfx[name] = SoundEffect.FromStream(stream);
            }
            catch (Exception)
            {
                Muted = true;
                return;
            }
        }
        if (_sfx.TryGetValue("music", out var music))
        {
            _music = music.CreateInstance();
            _music.IsLooped = true;
            _music.Volume = 0.25f * Volume;
            if (!Muted) _music.Play();
        }
    }

    public void ToggleMute() => SetMuted(!Muted);

    public void SetMuted(bool muted)
    {
        Muted = muted;
        ApplyMusic();
    }

    public void SetVolume(float volume)
    {
        Volume = Math.Clamp(volume, 0f, 1f);
        ApplyMusic();
    }

    public void Play(string name, float volume = 0.7f)
    {
        if (Muted || Volume <= 0f) return;
        if (_sfx.TryGetValue(name, out var sfx)) sfx.Play(volume * Volume, 0f, 0f);
    }

    private void ApplyMusic()
    {
        if (_music == null) return;
        _music.Volume = 0.25f * Volume;
        if (Muted || Volume <= 0f) _music.Pause();
        else _music.Resume();
    }

    public void PlayEvents(IEnumerable<SimSoundEvent> events)
    {
        foreach (var ev in events)
        {
            switch (ev)
            {
                case SimSoundEvent.DoorTransition: Play("place", 0.5f); break;
                case SimSoundEvent.Interact: Play("click", 0.45f); break;
                case SimSoundEvent.ClueFound: Play("quiz", 0.65f); break;
                case SimSoundEvent.SkillUp: Play("success", 0.7f); break;
                case SimSoundEvent.SuspicionUp: Play("dash", 0.45f); break;
                case SimSoundEvent.CoverBlown: Play("bell", 0.75f); break;
                case SimSoundEvent.MilestoneComplete: Play("fanfare", 0.75f); break;
                case SimSoundEvent.Sleep: Play("bell", 0.5f); break;
                case SimSoundEvent.DialogueAdvance: Play("click", 0.35f); break;
                case SimSoundEvent.Error: Play("dash", 0.3f); break;
                case SimSoundEvent.AttackLight: Play("click", 0.55f); break;
                case SimSoundEvent.AttackHeavy: Play("place", 0.7f); break;
                case SimSoundEvent.DodgeRoll: Play("dash", 0.55f); break;
                case SimSoundEvent.BlockParry: Play("bell", 0.65f); break;
                case SimSoundEvent.GadgetThrow: Play("quiz", 0.6f); break;
                case SimSoundEvent.EnemyHit: Play("place", 0.65f); break;
                case SimSoundEvent.PlayerHurt: Play("dash", 0.75f); break;
                case SimSoundEvent.BossVictory: Play("fanfare", 0.85f); break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(events), ev, null);
            }
        }
    }

    public void Dispose()
    {
        _music?.Dispose();
        foreach (var sfx in _sfx.Values) sfx.Dispose();
    }
}
