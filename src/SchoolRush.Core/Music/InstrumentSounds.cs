namespace SchoolRush.Core;

/// <summary>What one sound of the band is made on.</summary>
public enum InstrumentVoice
{
    Guitar,
    Piano,
    Glockenspiel,
    Woodblock,
    Drum,
    Brush,
    /// <summary>A finger on a string that isn't ringing, for a press with no note under it.</summary>
    Dull,
    PoliteApplause,
    WildApplause
}

/// <summary>One sound of the band, to start now. Pitch is a MIDI note, where 60 is middle C. Only the pitched instruments read it.</summary>
public readonly record struct NoteSound(InstrumentVoice Voice, int Pitch, float Volume);

/// <summary>
/// The recordings behind the band, all made by tools/build_music_notes.py. Pitched instruments have one an octave, so no
/// note is ever moved further than half an octave from how it was made.
/// </summary>
public static class InstrumentSounds
{
    public const string Folder = "instruments";

    /// <summary>The pitches each instrument was made at, or none for one with a single sound.</summary>
    private static int[] MadeAt(InstrumentVoice voice) => voice switch
    {
        InstrumentVoice.Guitar or InstrumentVoice.Piano => [48, 60, 72],
        InstrumentVoice.Glockenspiel => [72, 84],
        InstrumentVoice.Woodblock or InstrumentVoice.Drum or InstrumentVoice.Brush or InstrumentVoice.Dull or
            InstrumentVoice.PoliteApplause or InstrumentVoice.WildApplause => [],
        _ => throw new ArgumentOutOfRangeException(nameof(voice), voice, null)
    };

    private static string NameOf(InstrumentVoice voice) => voice switch
    {
        InstrumentVoice.PoliteApplause => "applause_polite",
        InstrumentVoice.WildApplause => "applause_wild",
        _ => voice.ToString().ToLowerInvariant()
    };

    public static IEnumerable<string> AllFiles => Enum.GetValues<InstrumentVoice>().SelectMany(v =>
        MadeAt(v) is { Length: > 0 } pitches ? pitches.Select(p => $"{NameOf(v)}_{p}.wav") : [$"{NameOf(v)}.wav"]);

    /// <summary>The recording to play for a sound, and how far to move it, in octaves the way a sound effect takes it.</summary>
    public static (string File, float Pitch) Locate(NoteSound sound)
    {
        var pitches = MadeAt(sound.Voice);
        if (pitches.Length == 0) return ($"{NameOf(sound.Voice)}.wav", 0f);
        var nearest = pitches.MinBy(p => Math.Abs(p - sound.Pitch));
        return ($"{NameOf(sound.Voice)}_{nearest}.wav", Math.Clamp((sound.Pitch - nearest) / 12f, -1f, 1f));
    }
}
