namespace SchoolRush.Core;

/// <summary>
/// The line this player is reading, letter by letter, and the voice that goes with it. It lives outside
/// <see cref="GameState"/>: each co-op player reads at their own speed, and a LAN guest hears every line although only
/// snapshots reach them.
/// </summary>
public sealed class Conversation
{
    /// <summary>Answers rest this long once the question is out, so the press that hurried it along cannot also pick one.</summary>
    public const float ChoiceRestSeconds = 0.25f;

    private const float CommaSeconds = 0.09f;
    private const float SentenceSeconds = 0.22f;
    private const float DotSeconds = 0.10f;
    private const float PageSeconds = 0.12f;
    private const float PageLevel = 0.45f;
    private const float PickLevel = 0.35f;
    private const float PickPitch = 7f / 12f;

    private readonly record struct Place(SceneId? Scene, int Beat, int Remark, string? Who, string Speaker, int Page, string Text);

    private readonly List<TalkSound> _sounds = [];
    private Place? _place;
    private string _text = "";
    private float _wait;
    private float _sinceDone;
    private int _choice;
    private int _phraseEnd;

    /// <summary>What is being said to this player: their own talk, or a remark in the fight, the recital or the round they are on.</summary>
    public DialogueState? Line { get; private set; }

    /// <summary>How many letters of the line can be read by now.</summary>
    public int Shown { get; private set; }
    public bool IsDone => Shown >= _text.Length;

    /// <summary>Whether a mouth should be moving.</summary>
    public bool IsTalking => Line != null && !IsDone;

    /// <summary>The run of words that began this frame, if one did.</summary>
    public TalkPhrase? Phrase { get; private set; }

    /// <summary>Sounds of the panel to start this frame.</summary>
    public IReadOnlyList<TalkSound> Sounds => _sounds;

    public bool CanAnswer => IsDone && _sinceDone >= ChoiceRestSeconds;

    public static DialogueState? LineFor(GameState state) =>
        RpgSimulation.GetDialogue(state, state.LocalPlayerId) ?? CombatRemarks.LineFor(state) ?? Recitals.LineFor(state) ?? CurfewWalk.LineFor(state);

    /// <summary>Tells one remark from the next where nobody has to turn the page.</summary>
    private static int RemarksMade(GameState state) =>
        CombatSystem.IsInActiveCombat(state, state.LocalPlayerId) ? state.Combat!.RemarksMade
        : Recitals.LineFor(state) != null ? state.Music.Recital!.RemarksMade
        : state.CurfewPatrol.Walk!.RemarksMade;

    /// <summary>Call once for each step of the world, after it.</summary>
    public void Update(GameState? state, float dt)
    {
        _sounds.Clear();
        Phrase = null;
        var line = state == null ? null : LineFor(state);
        if (state == null || line == null)
        {
            // Only a talk somebody closed makes a sound. A remark just fades.
            if (state != null && _place is { Remark: 0 }) _sounds.Add(new TalkSound(TalkVoice.PageFile, PageLevel, 0f));
            Forget();
            return;
        }

        var isRemark = RpgSimulation.GetDialogue(state, state.LocalPlayerId) == null;
        var place = new Place(state.Scene?.Id, state.Scene?.Beat ?? 0, isRemark ? RemarksMade(state) : 0, line.Who, line.Speaker, line.PageIndex, line.CurrentText);
        Line = line;
        if (place != _place)
        {
            var turnsPage = _place != null && !isRemark;
            if (turnsPage) _sounds.Add(new TalkSound(TalkVoice.PageFile, PageLevel, 0f));
            // The first word waits until the page has turned.
            (_place, _text, Shown, _wait, _sinceDone, _choice) = (place, line.CurrentText, 0, turnsPage ? PageSeconds : 0f, 0f, line.ChoiceIndex);
            _phraseEnd = 0;
        }
        if (line.ChoiceIndex != _choice)
        {
            _choice = line.ChoiceIndex;
            _sounds.Add(new TalkSound(TalkVoice.PageFile, PickLevel, PickPitch));
        }

        if (IsDone)
        {
            _sinceDone += dt;
            return;
        }
        var voice = TalkVoice.For(line, state.LocalPlayerId);
        _wait -= dt;
        while (_wait <= 0f && !IsDone)
        {
            if (Shown == _phraseEnd)
            {
                do _phraseEnd++; while (_phraseEnd < _text.Length && PauseAfter(_text, _phraseEnd - 1) == 0f);
                Phrase = TalkPhrase.For(voice, _text, Shown, _phraseEnd);
            }
            _wait += 1f / voice.Pace + PauseAfter(_text, Shown);
            Shown++;
        }
    }

    /// <summary>
    /// Takes the presses that belong to the words on screen: the first one shows the rest of a line, and only the next
    /// one goes on to turn the page or pick an answer.
    /// </summary>
    public RpgInputState Gate(GameState state, RpgInputState input)
    {
        if (RpgSimulation.GetDialogue(state, state.LocalPlayerId) is not { } line) return input;
        var held = input with { InteractPressed = false, HotbarSelect = -1 };
        if (!IsDone)
        {
            if (input.InteractPressed || input.HotbarSelect >= 0) Finish();
            return line.Choices.Count > 0 ? held with { Up = false, Down = false } : held;
        }
        return line.Choices.Count > 0 && !CanAnswer ? held : input;
    }

    /// <summary>Starts over in silence, for another campaign.</summary>
    public void Reset()
    {
        _sounds.Clear();
        Phrase = null;
        Forget();
    }

    private void Forget() => (Line, _place, _text, Shown) = (null, null, "", 0);

    /// <summary>Shows the whole line at once.</summary>
    public void Finish() => Shown = _text.Length;

    /// <summary>A breath after a comma or a sentence, but not after the last one, where the reader sets the pace.</summary>
    private static float PauseAfter(string text, int i)
    {
        if (i + 1 >= text.Length) return 0f;
        if (text[i] == '.' && text[i + 1] == '.') return DotSeconds;
        var closed = text[i + 1] is '"' or ')' && i + 2 < text.Length ? text[i + 2] : text[i + 1];
        if (closed != ' ') return 0f;
        return text[i] switch
        {
            '.' or '!' or '?' => SentenceSeconds,
            ',' or ':' or ';' => CommaSeconds,
            _ => 0f
        };
    }
}
