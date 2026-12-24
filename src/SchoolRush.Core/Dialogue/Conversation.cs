namespace SchoolRush.Core;

/// <summary>
/// The line this player is reading, letter by letter, and the voice that goes with it. It lives outside
/// <see cref="GameState"/>: each co-op player reads at their own speed, and a LAN guest hears every line although only
/// snapshots reach them.
/// </summary>
public sealed class Conversation(int seed = 204)
{
    /// <summary>Answers rest this long once the question is out, so the press that hurried it along cannot also pick one.</summary>
    public const float ChoiceRestSeconds = 0.25f;

    private const float CommaSeconds = 0.09f;
    private const float SentenceSeconds = 0.22f;
    private const float DotSeconds = 0.10f;
    private const float PageLevel = 0.55f;
    private const float PickLevel = 0.4f;
    private const float PickPitch = 0.35f;

    private readonly record struct Place(SceneId? Scene, int Beat, int Remark, string? Who, string Speaker, int Page, string Text);

    private readonly TalkCadence _cadence = new(seed);
    private readonly List<TalkSound> _sounds = [];
    private Place? _place;
    private string _text = "";
    private float _wait;
    private float _sinceDone;
    private int _choice;

    /// <summary>What is being said to this player: their own talk, or a remark in the fight they are in.</summary>
    public DialogueState? Line { get; private set; }

    /// <summary>How many letters of the line can be read by now.</summary>
    public int Shown { get; private set; }
    public bool IsDone => Shown >= _text.Length;

    /// <summary>Whether a mouth should be moving.</summary>
    public bool IsTalking => Line != null && !IsDone;

    /// <summary>Sounds to start this frame.</summary>
    public IReadOnlyList<TalkSound> Sounds => _sounds;

    public bool CanAnswer => IsDone && _sinceDone >= ChoiceRestSeconds;

    public static DialogueState? LineFor(GameState state) =>
        RpgSimulation.GetDialogue(state, state.LocalPlayerId) ?? CombatRemarks.LineFor(state);

    /// <summary>Call once for each step of the world, after it.</summary>
    public void Update(GameState? state, float dt)
    {
        _sounds.Clear();
        var line = state == null ? null : LineFor(state);
        if (state == null || line == null)
        {
            // Only a talk somebody closed makes a sound. A remark just fades.
            if (state != null && _place is { Remark: 0 }) _sounds.Add(new TalkSound(TalkVoice.PageFile, PageLevel, 0f));
            Forget();
            return;
        }

        var isRemark = RpgSimulation.GetDialogue(state, state.LocalPlayerId) == null;
        var place = new Place(state.Scene?.Id, state.Scene?.Beat ?? 0, isRemark ? state.Combat!.RemarksMade : 0, line.Who, line.Speaker, line.PageIndex, line.CurrentText);
        Line = line;
        if (place != _place)
        {
            if (_place != null && !isRemark) _sounds.Add(new TalkSound(TalkVoice.PageFile, PageLevel, 0f));
            (_place, _text, Shown, _wait, _sinceDone, _choice) = (place, line.CurrentText, 0, 0f, 0f, line.ChoiceIndex);
            _cadence.Rest();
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
        var before = Shown;
        _wait -= dt;
        while (_wait <= 0f && !IsDone)
        {
            _wait += 1f / voice.Pace + PauseAfter(_text, Shown);
            Shown++;
        }
        if (_cadence.Say(voice, _text, before, Shown, dt) is { } syllable) _sounds.Add(syllable);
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
