namespace SchoolRush.Core;

/// <summary>What the talking note is played on. The files are talk_{tone}.wav.</summary>
public enum TalkTone
{
    Soft,
    /// <summary>Rounder and darker, for deep voices.</summary>
    Mellow,
    Bright,
    /// <summary>Through a walkie-talkie the size of a sandwich.</summary>
    Radio,
    Whisper,
    /// <summary>From inside a police dog costume.</summary>
    Muffled,
    /// <summary>A wooden kalimba by an open window, for the two newest members of staff.</summary>
    Warm
}

/// <summary>One short sound of the panel itself, to start now. Pitch is in octaves, the way a sound effect takes it.</summary>
public readonly record struct TalkSound(string File, float Volume, float Pitch);

/// <summary>
/// How someone sounds while their words appear: one small, round note, played softly on an even beat. Pitch is in whole
/// semitones from the note in the file. Everyone stays close to that note and on one five-note scale, so the cast sounds
/// like one instrument and a talk between two people never clashes. Pace is letters a second. It changes how fast the
/// words appear, not the beat.
/// </summary>
public readonly record struct TalkVoice(TalkTone Tone, int Pitch, float Pace = TalkVoice.UsualPace, float Level = 1f)
{
    public const float UsualPace = 46f;
    /// <summary>Lower than this and one note rings into the next.</summary>
    public const int LowestPitch = -7;
    public const int HighestPitch = 7;

    /// <summary>For the soft knock of a page turning.</summary>
    public const string PageFile = "talk_page.wav";
    public const string Folder = "talk";
    public const int SampleRate = 44100;

    private const float DescribingLevel = 0.7f;
    private const float UsualVolume = 0.8f;
    private const float DecibelsPerSemitone = 0.25f;

    public string File => FileFor(Tone);

    /// <summary>Ears are duller to low notes, so those are played a little louder.</summary>
    public float Volume => Level * UsualVolume * MathF.Pow(10f, -Pitch * DecibelsPerSemitone / 20f);

    public static string FileFor(TalkTone tone) => $"talk_{tone.ToString().ToLowerInvariant()}.wav";

    public static IEnumerable<string> AllFiles => Enum.GetValues<TalkTone>().Select(FileFor).Append(PageFile);

    /// <summary>
    /// The voice for a line. A thing nobody says out loud, such as the state of a trophy case, is the detective reading
    /// it over in their own quiet voice.
    /// </summary>
    public static TalkVoice For(DialogueState line, int localPlayerId) => line.Who switch
    {
        null => Player(localPlayerId) with { Level = DescribingLevel },
        SceneCast.You or SceneCast.Partner when line.Look == SceneCast.Mascot => new(TalkTone.Muffled, 0),
        SceneCast.You or SceneCast.Partner => Player(line.Look?.Row ?? localPlayerId),
        SceneCast.Lou => new(TalkTone.Mellow, -5, 42f),
        SceneCast.LouRadio => new(TalkTone.Radio, -5, 42f),
        SceneCast.Mercer => new(TalkTone.Bright, -3, 43f),
        SceneCast.Danny => new(TalkTone.Soft, 2, 50f),
        SceneCast.DannyWhisper => new(TalkTone.Whisper, 2, 48f),
        SceneCast.Pembrook => new(TalkTone.Mellow, 2, 40f),
        SceneCast.Nadia => new(TalkTone.Bright, 2, 50f),
        SceneCast.Tessa => new(TalkTone.Soft, -3, 47f),
        SceneCast.Rocco => new(TalkTone.Mellow, -3, 42f),
        SceneCast.FirstYear => new(TalkTone.Bright, 5, 47f),
        SceneCast.Victor => new(TalkTone.Mellow, 0, 43f),
        SceneCast.Viper => new(TalkTone.Soft, -5, 40f),
        SceneCast.Boulder => new(TalkTone.Mellow, -7, 38f),
        SceneCast.Flash => new(TalkTone.Soft, 5, 50f),
        SceneCast.Ledger => new(TalkTone.Bright, -7, 43f),
        SceneCast.LookOut => new(TalkTone.Mellow, 7, 44f),
        SceneCast.Runner => new(TalkTone.Whisper, 5, 50f),
        SceneCast.Vance => new(TalkTone.Bright, -5, 43f),
        SceneCast.Kid => new(TalkTone.Bright, 7, 44f),
        SceneCast.ProudVisitor => new(TalkTone.Bright, 0, 47f),
        SceneCast.TubaPlayer => new(TalkTone.Soft, -7),
        SceneCast.Drummer => new(TalkTone.Mellow, 5),
        SceneCast.Trumpeter => new(TalkTone.Soft, 7),
        SceneCast.Clara => new(TalkTone.Warm, 2, 49f),
        SceneCast.Julian => new(TalkTone.Warm, -3, 44f),
        SceneCast.Thief => new(TalkTone.Whisper, -5, 42f),
        _ => throw new ArgumentOutOfRangeException(nameof(line), line.Who, null)
    };

    private static TalkVoice Player(int playerId) => playerId == 0 ? new(TalkTone.Soft, 0) : new(TalkTone.Bright, 0);
}
