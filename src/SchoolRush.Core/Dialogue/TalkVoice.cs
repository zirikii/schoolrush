namespace SchoolRush.Core;

/// <summary>A set of five recorded syllables that share a tone of voice. The files are talk_{bank}_{vowel}.wav.</summary>
public enum TalkBank
{
    Low,
    Mid,
    Bright,
    /// <summary>Through a walkie-talkie the size of a sandwich.</summary>
    Radio,
    Whisper,
    /// <summary>From inside a police dog costume.</summary>
    Muffled
}

/// <summary>One short sound to start now. Pitch is in octaves, the way a sound effect takes it.</summary>
public readonly record struct TalkSound(string File, float Volume, float Pitch);

/// <summary>
/// How someone sounds while their words appear. Pitch and Spread are in semitones: where the voice sits in its bank,
/// and how far it wanders from there. Pace is letters a second.
/// </summary>
public readonly record struct TalkVoice(TalkBank Bank, float Pitch, float Spread = 1f, float Pace = TalkVoice.UsualPace, float Level = 1f)
{
    public const float UsualPace = 46f;

    /// <summary>For the soft knock of a page turning.</summary>
    public const string PageFile = "talk_page.wav";
    public const string Folder = "talk";
    public const string Vowels = "aeiou";

    private const float DescribingLevel = 0.6f;

    public static string FileFor(TalkBank bank, char vowel) => $"talk_{bank.ToString().ToLowerInvariant()}_{vowel}.wav";

    public static IEnumerable<string> AllFiles =>
        Enum.GetValues<TalkBank>().SelectMany(bank => Vowels.Select(vowel => FileFor(bank, vowel))).Append(PageFile);

    /// <summary>
    /// The voice for a line. A thing nobody says out loud, such as the state of a trophy case, is the detective reading
    /// it over in their own quiet voice.
    /// </summary>
    public static TalkVoice For(DialogueState line, int localPlayerId) => line.Who switch
    {
        null => Player(localPlayerId) with { Level = DescribingLevel },
        SceneCast.You or SceneCast.Partner when line.Look == SceneCast.Mascot => new(TalkBank.Muffled, 0f, 1.2f),
        SceneCast.You or SceneCast.Partner => Player(line.Look?.Row ?? localPlayerId),
        SceneCast.Lou => new(TalkBank.Low, 0f, 1f, 42f),
        SceneCast.LouRadio => new(TalkBank.Radio, 0f, 1f, 42f),
        SceneCast.Mercer => new(TalkBank.Bright, -4.5f, 0.7f, 43f),
        SceneCast.Danny => new(TalkBank.Mid, 2.5f, 1.6f, 52f),
        SceneCast.DannyWhisper => new(TalkBank.Whisper, 2.5f, 1.3f, 50f),
        SceneCast.Pembrook => new(TalkBank.Low, 3f, 0.6f, 40f),
        SceneCast.Nadia => new(TalkBank.Bright, 1f, 1.5f, 52f),
        SceneCast.Tessa => new(TalkBank.Bright, -2f, 0.6f, 48f),
        SceneCast.Rocco => new(TalkBank.Low, -2f, 1.2f, 42f),
        SceneCast.FirstYear => new(TalkBank.Bright, 4f, 1.4f, 48f),
        SceneCast.Victor => new(TalkBank.Mid, -0.5f, 0.8f, 43f),
        SceneCast.Viper => new(TalkBank.Mid, -3.5f, 0.8f, 40f),
        SceneCast.Boulder => new(TalkBank.Low, -4f, 0.6f, 38f),
        SceneCast.Flash => new(TalkBank.Mid, 3.5f, 1.4f, 52f),
        SceneCast.Ledger => new(TalkBank.Mid, -2f, 0.5f, 43f),
        SceneCast.Vance => new(TalkBank.Bright, -6f, 0.8f, 43f),
        SceneCast.Kid => new(TalkBank.Bright, 5f, 1.6f, 44f),
        SceneCast.TubaPlayer => new(TalkBank.Low, 1.5f),
        SceneCast.Drummer => new(TalkBank.Mid, 0f),
        SceneCast.Trumpeter => new(TalkBank.Bright, -1f),
        SceneCast.Thief => new(TalkBank.Low, 1f, 0.6f, 42f, 0.8f),
        _ => throw new ArgumentOutOfRangeException(nameof(line), line.Who, null)
    };

    private static TalkVoice Player(int playerId) => playerId == 0 ? new(TalkBank.Mid, 0.5f) : new(TalkBank.Bright, -2.5f);
}

/// <summary>
/// Turns letters into speech as they appear: about one soft syllable for each syllable, coloured by its own vowel, with
/// the pitch falling at the end of a sentence and rising at the end of a question.
/// </summary>
public sealed class TalkCadence(int seed)
{
    /// <summary>Syllables closer than this run together into a buzz.</summary>
    public const float ShortestGapSeconds = 0.085f;

    private const int EndingLetters = 9;
    private const float FallSemitones = -1.8f;
    private const float RiseSemitones = 3f;
    private const float LiftSemitones = 1.2f;
    private const float QuietLevel = 0.7f;

    private readonly Random _random = new(seed);
    private float _sinceLast = float.MaxValue;
    private char _lastVowel;

    /// <summary>The next line may start at once, even right after the last one.</summary>
    public void Rest() => _sinceLast = float.MaxValue;

    /// <summary>The syllable to say for the letters that have just appeared, if one is due.</summary>
    public TalkSound? Say(TalkVoice voice, string text, int from, int to, float dt)
    {
        if (_sinceLast < float.MaxValue) _sinceLast += dt;
        for (var i = from; i < to; i++)
        {
            if (_sinceLast < ShortestGapSeconds || !StartsSyllable(text, i)) continue;
            _sinceLast = 0f;
            return Syllable(voice, text, i);
        }
        return null;
    }

    public static bool StartsSyllable(string text, int i)
    {
        if (IsVowel(text[i])) return i == 0 || !IsVowel(text[i - 1]);
        if (!char.IsLetterOrDigit(text[i])) return false;
        // Numbers, and words like "Hmm", have no vowel to wait for.
        var start = i;
        while (start > 0 && char.IsLetterOrDigit(text[start - 1])) start--;
        if (start != i) return false;
        var end = i;
        while (end < text.Length && char.IsLetterOrDigit(text[end])) end++;
        return !text[start..end].Any(IsVowel);
    }

    private TalkSound Syllable(TalkVoice voice, string text, int i)
    {
        var vowel = char.ToLowerInvariant(text[i]);
        if (!TalkVoice.Vowels.Contains(vowel)) vowel = vowel == 'y' ? 'i' : 'u';
        // The same sample twice in a row is what makes a talking sound mechanical.
        if (vowel == _lastVowel) vowel = TalkVoice.Vowels[(TalkVoice.Vowels.IndexOf(vowel) + 1 + _random.Next(TalkVoice.Vowels.Length - 1)) % TalkVoice.Vowels.Length];
        _lastVowel = vowel;

        var semitones = voice.Pitch + voice.Spread * (_random.NextSingle() * 2f - 1f) + Tune(text, i);
        var volume = voice.Level * (0.88f + 0.12f * _random.NextSingle());
        if (text[0] == '(') volume *= QuietLevel;
        return new TalkSound(TalkVoice.FileFor(voice.Bank, vowel), volume, Math.Clamp(semitones / 12f, -1f, 1f));
    }

    private static float Tune(string text, int i)
    {
        var end = text.AsSpan(i).IndexOfAny('.', '!', '?');
        if (end < 0 || end > EndingLetters) return 0f;
        return text[i + end] switch
        {
            '?' => RiseSemitones * (1f - (float)end / EndingLetters),
            '!' => LiftSemitones,
            _ => FallSemitones * (1f - (float)end / EndingLetters)
        };
    }

    private static bool IsVowel(char c) => char.ToLowerInvariant(c) is 'a' or 'e' or 'i' or 'o' or 'u' or 'y';
}
