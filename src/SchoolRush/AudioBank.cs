using Microsoft.Xna.Framework.Audio;
using SchoolRush.Core;

namespace SchoolRush;

public sealed class AudioBank : IDisposable
{
    private readonly Dictionary<string, SoundEffect> _sfx = [];
    private SoundEffectInstance? _music;
    public bool Muted { get; private set; }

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
            _music.Volume = 0.28f;
            if (!Muted) _music.Play();
        }
    }

    public void ToggleMute()
    {
        Muted = !Muted;
        if (_music == null) return;
        if (Muted) _music.Pause();
        else _music.Resume();
    }

    public void Play(string name, float volume = 0.7f)
    {
        if (Muted) return;
        if (_sfx.TryGetValue(name, out var sfx)) sfx.Play(volume, 0f, 0f);
    }

    public void PlayEvents(IEnumerable<SimSoundEvent> events)
    {
        foreach (var ev in events)
        {
            switch (ev)
            {
                case SimSoundEvent.Bell: Play("bell"); break;
                case SimSoundEvent.HandAnswered:
                case SimSoundEvent.WakeUp:
                case SimSoundEvent.AirplaneCaught:
                case SimSoundEvent.QuietChatter:
                case SimSoundEvent.Whiteboard:
                    Play("success", 0.45f);
                    break;
                case SimSoundEvent.PopQuiz: Play("quiz"); break;
                case SimSoundEvent.Dash: Play("dash", 0.4f); break;
                case SimSoundEvent.ExamFanfare: Play("fanfare"); break;
                case SimSoundEvent.Combo: Play("success", 0.7f); break;
                case SimSoundEvent.PeriodEvent: Play("quiz", 0.5f); break;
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
