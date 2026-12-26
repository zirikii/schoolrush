namespace SchoolRush.Core;

public enum NoteResult
{
    Waiting,
    Perfect,
    Good,
    Missed,
    /// <summary>Played by the band, because it falls between two beats and the player has one button.</summary>
    Carried
}

/// <summary>
/// One song being played on one player's own machine. It counts in, moves along with time, judges presses and says which
/// notes to sound. It never touches the campaign: only the result is sent there.
/// </summary>
public sealed class RhythmSession
{
    public const int CountInBeats = 4;
    /// <summary>For the last note to ring out.</summary>
    public const float TailSeconds = 1.4f;
    private const float GoodWorth = 0.65f;

    private const float TuneVolume = 0.85f;
    private const float BandVolume = 0.34f;

    private readonly NoteResult[] _results;
    private readonly float[] _playedAgo;
    private readonly List<NoteSound> _sounds = [];
    private int _halfBeatsPlayed;

    public RhythmSession(SongId song, InstrumentKind instrument, bool easy, int part = 0, bool forRecital = false, float forgiveness = 0f)
    {
        (Chart, Instrument, Easy, Part, ForRecital, Forgiveness) = (SongCharts.For(song), instrument, easy, part, forRecital, forgiveness);
        _results = new NoteResult[Chart.Notes.Count];
        _playedAgo = new float[Chart.Notes.Count];
        Seconds = -CountInBeats * Chart.SecondsPerBeat;
        _halfBeatsPlayed = -CountInBeats * 2;
    }

    public SongChart Chart { get; }
    public InstrumentKind Instrument { get; }
    public bool Easy { get; }
    /// <summary>Which song of a medley this is.</summary>
    public int Part { get; }
    public bool ForRecital { get; }
    /// <summary>How much wider the timing is than usual, as a share of it. See <see cref="RecitalCheering"/>.</summary>
    public float Forgiveness { get; }

    /// <summary>Where the song is. Below zero is the count-in.</summary>
    public float Seconds { get; private set; }
    public float Beat => Seconds / Chart.SecondsPerBeat;
    public bool Finished => Seconds >= Chart.Seconds + TailSeconds;

    public int Perfects { get; private set; }
    public int Goods { get; private set; }
    public int Misses { get; private set; }
    public int Streak { get; private set; }
    public int BestStreak { get; private set; }

    /// <summary>The last note that was judged, for showing how it went, and how long ago that was.</summary>
    public (NoteResult Result, int Lane, float Ago)? Last { get; private set; }

    /// <summary>How long ago each lane was pressed, for lighting it up.</summary>
    public float[] PressedAgo { get; } = [9f, 9f, 9f];

    /// <summary>What to start playing this frame.</summary>
    public IReadOnlyList<NoteSound> Sounds => _sounds;

    /// <summary>How close a press has to be, in seconds. One button leaves more room, so nobody is kept out of the band.</summary>
    public float PerfectWindow => (Easy ? 0.11f : 0.065f) * (1f + Forgiveness);
    public float GoodWindow => (Easy ? 0.26f : 0.15f) * (1f + Forgiveness);

    /// <summary>The share of the tune played so far, from 0 to 1. A good note is worth two thirds of a perfect one.</summary>
    public float Accuracy => Judged == 0 ? 0f : (Perfects + Goods * GoodWorth) / Judged;
    public float Progress => Math.Clamp(Seconds / Chart.Seconds, 0f, 1f);
    private int Judged => Perfects + Goods + Misses;

    public NoteResult ResultOf(int note) => _results[note];

    /// <summary>Seconds since a note was played, for its burst of light.</summary>
    public float PlayedAgo(int note) => _playedAgo[note];

    public bool IsForPlayer(int note) => !Easy || !Chart.Notes[note].IsOffBeat;

    public float TimeOf(int note) => Chart.Notes[note].Beat * Chart.SecondsPerBeat;

    /// <summary>The next note a player has to press, or -1 after the last.</summary>
    public int NextNote()
    {
        for (var i = 0; i < _results.Length; i++)
            if (_results[i] == NoteResult.Waiting && IsForPlayer(i)) return i;
        return -1;
    }

    /// <summary>Moves the song on. Presses belong after this, so they are judged against the frame they were seen in.</summary>
    public void Step(float dt)
    {
        _sounds.Clear();
        if (Finished) return;
        Seconds += dt;
        for (var lane = 0; lane < PressedAgo.Length; lane++) PressedAgo[lane] += dt;
        for (var i = 0; i < _playedAgo.Length; i++) if (_results[i] != NoteResult.Waiting) _playedAgo[i] += dt;
        if (Last is { } last) Last = last with { Ago = last.Ago + dt };

        PlayTheBand();
        for (var i = 0; i < _results.Length; i++)
        {
            if (_results[i] != NoteResult.Waiting) continue;
            if (!IsForPlayer(i) && Seconds >= TimeOf(i))
            {
                _results[i] = NoteResult.Carried;
                Sound(Chart.Notes[i], TuneVolume * 0.8f);
            }
            else if (IsForPlayer(i) && Seconds > TimeOf(i) + GoodWindow) Judge(i, NoteResult.Missed);
        }
    }

    /// <summary>A press of one lane, or of the single button in Cozy Easy, where the lane makes no difference.</summary>
    public NoteResult? Press(int lane)
    {
        if (Finished || Seconds < -GoodWindow || lane is < 0 or >= SongCharts.Lanes) return null;
        PressedAgo[lane] = 0f;
        var nearest = -1;
        for (var i = 0; i < _results.Length; i++)
        {
            if (_results[i] != NoteResult.Waiting || !IsForPlayer(i) || !Easy && Chart.Notes[i].Lane != lane || MathF.Abs(TimeOf(i) - Seconds) > GoodWindow) continue;
            if (nearest < 0 || MathF.Abs(TimeOf(i) - Seconds) < MathF.Abs(TimeOf(nearest) - Seconds)) nearest = i;
        }
        if (nearest < 0)
        {
            // Pressing everything all the time is not playing. In Cozy Easy an extra tap costs nothing.
            if (!Easy) Streak = 0;
            _sounds.Add(new NoteSound(InstrumentVoice.Dull, 0, 0.5f));
            return null;
        }
        if (Easy) PressedAgo[Chart.Notes[nearest].Lane] = 0f;
        var result = MathF.Abs(TimeOf(nearest) - Seconds) <= PerfectWindow ? NoteResult.Perfect : NoteResult.Good;
        Judge(nearest, result);
        Sound(Chart.Notes[nearest], result == NoteResult.Perfect ? TuneVolume : TuneVolume * 0.7f);
        return result;
    }

    private void Judge(int note, NoteResult result)
    {
        _results[note] = result;
        _playedAgo[note] = 0f;
        Last = (result, Chart.Notes[note].Lane, 0f);
        if (result == NoteResult.Missed)
        {
            Misses++;
            Streak = 0;
            return;
        }
        if (result == NoteResult.Perfect) Perfects++;
        else Goods++;
        BestStreak = Math.Max(BestStreak, ++Streak);
    }

    private void Sound(ChartNote note, float volume)
    {
        switch (Instrument)
        {
            case InstrumentKind.Guitar:
                _sounds.Add(new NoteSound(InstrumentVoice.Guitar, note.Pitch, volume));
                break;
            case InstrumentKind.Piano:
                _sounds.Add(new NoteSound(InstrumentVoice.Piano, note.Pitch, volume));
                break;
            case InstrumentKind.Glockenspiel:
                _sounds.Add(new NoteSound(InstrumentVoice.Glockenspiel, note.Pitch + 12, volume * 0.8f));
                break;
            case InstrumentKind.Ensemble:
                _sounds.Add(new NoteSound(InstrumentVoice.Guitar, note.Pitch, volume));
                _sounds.Add(new NoteSound(InstrumentVoice.Glockenspiel, note.Pitch + 12, volume * 0.35f));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(Instrument), Instrument, null);
        }
    }

    /// <summary>
    /// The count-in, and then a broken chord under the tune, one note each half beat. It carries on through missed notes,
    /// so a rough patch still sounds like the song.
    /// </summary>
    private void PlayTheBand()
    {
        var now = (int)MathF.Floor(Beat * 2f + 0.001f);
        while (_halfBeatsPlayed <= now)
        {
            var half = _halfBeatsPlayed++;
            var onBeat = half % 2 == 0;
            if (half < 0)
            {
                if (onBeat) _sounds.Add(new NoteSound(InstrumentVoice.Woodblock, 0, half == -CountInBeats * 2 ? 0.8f : 0.55f));
                continue;
            }
            var beat = half / 2f;
            if (beat >= Chart.Beats) continue;
            var chord = Chart.Chords.Last(c => c.Beat <= beat);
            var voice = Instrument is InstrumentKind.Guitar ? InstrumentVoice.Guitar : InstrumentVoice.Piano;
            var into = half - (int)(chord.Beat * 2f);
            var pitch = (into % 4) switch { 0 => chord.Root, 2 => chord.Third + 12, _ => chord.Fifth };
            _sounds.Add(new NoteSound(voice, pitch, into == 0 ? BandVolume * 1.35f : onBeat ? BandVolume : BandVolume * 0.7f));
            if (Instrument != InstrumentKind.Ensemble || !onBeat) continue;
            var inBar = (int)beat % Chart.BeatsInBar;
            _sounds.Add(inBar % 2 == 0 ? new NoteSound(InstrumentVoice.Drum, 0, 0.55f) : new NoteSound(InstrumentVoice.Brush, 0, 0.5f));
        }
    }
}

/// <summary>Plays a song by itself, as well as it is told to. For the playtest tools, tests, and hearing a partner play.</summary>
public static class RhythmBot
{
    /// <summary>The lane to press now, or -1. How far off each press is depends only on the note, so a run can be repeated.</summary>
    public static int LaneToPress(RhythmSession session, float skill)
    {
        var next = session.NextNote();
        if (next < 0) return -1;
        var luck = Scatter(next, (int)session.Chart.Song);
        // Anything the player would miss, or hit late, comes from the same dice.
        if (luck >= skill + (1f - skill) * 0.7f) return -1;
        var late = luck < skill ? 0f : (session.PerfectWindow + session.GoodWindow) * 0.5f;
        return session.Seconds >= session.TimeOf(next) + late ? session.Chart.Notes[next].Lane : -1;
    }

    private static float Scatter(int note, int song)
    {
        var h = (uint)(note * 374761393 + (song + 3) * 668265263);
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) % 1000) / 1000f;
    }
}
