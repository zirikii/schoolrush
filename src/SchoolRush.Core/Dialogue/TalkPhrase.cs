namespace SchoolRush.Core;

/// <summary>
/// The notes under one run of words, from a breath to the next. A phrase is rendered and played as a single clip,
/// because sounds started one at a time only begin when the sound card next asks for more, and the beat limps.
/// </summary>
/// <param name="StartsLine">Whether it cuts off whatever is still talking. Later phrases wait for the one before them.</param>
public readonly record struct TalkPhrase(TalkVoice Voice, int Beats, float Volume, bool StartsLine = true)
{
    public const float BeatSeconds = 0.08f;

    /// <summary>Too little to hear as a tune, but enough that no two notes are quite the same.</summary>
    public const float DriftSemitones = 0.15f;
    private const float DriftLevel = 0.12f;
    private const float ThinkingLevel = 0.7f;
    /// <summary>A note needs this much of the phrase left, or it would trail after the words.</summary>
    private const float NoteSeconds = 0.05f;

    /// <summary>The phrase for the words from <paramref name="from"/> up to <paramref name="end"/>, or null for a silence such as "...".</summary>
    public static TalkPhrase? For(TalkVoice voice, string text, int from, int end)
    {
        if (!text[from..end].Any(char.IsLetterOrDigit)) return null;
        var seconds = (end - from) / voice.Pace;
        var beats = 1 + Math.Max(0, (int)((seconds - NoteSeconds) / BeatSeconds));
        return new TalkPhrase(voice, beats, voice.Volume * (text[0] == '(' ? ThinkingLevel : 1f), from == 0);
    }

    /// <summary>Plays the note once for each beat into a new clip, without the volume. The clip lasts for every beat, so whatever follows it stays off the last note.</summary>
    public short[] Render(short[] note, int sampleRate, Random random)
    {
        var beat = (int)MathF.Round(BeatSeconds * sampleRate);
        var slowest = MathF.Pow(2f, (Voice.Pitch - DriftSemitones) / 12f);
        var mix = new float[beat * (Beats - 1) + Math.Max(beat, (int)MathF.Ceiling(note.Length / slowest))];
        for (var i = 0; i < Beats; i++)
        {
            var speed = MathF.Pow(2f, (Voice.Pitch + DriftSemitones * (random.NextSingle() * 2f - 1f)) / 12f);
            var level = 1f - DriftLevel * random.NextSingle();
            for (var n = 0; n * speed < note.Length - 1; n++)
            {
                var at = (int)(n * speed);
                mix[i * beat + n] += level * float.Lerp(note[at], note[at + 1], n * speed - at);
            }
        }
        return Array.ConvertAll(mix, s => (short)Math.Clamp(s, short.MinValue, short.MaxValue));
    }
}
