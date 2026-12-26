using System.Globalization;

namespace SchoolRush.Core;

/// <summary>One note of the tune. Higher notes sit further to the right, the way they do on a piano.</summary>
/// <param name="Beat">When it is played, in beats from the start.</param>
/// <param name="Beats">How long it is held on the page.</param>
public readonly record struct ChartNote(float Beat, float Beats, int Pitch, int Lane)
{
    /// <summary>Whether it falls between two beats. In Cozy Easy the band plays those by itself.</summary>
    public bool IsOffBeat => Beat != MathF.Floor(Beat);
}

/// <summary>What the rest of the band plays under the tune, for a number of beats.</summary>
public readonly record struct ChartChord(float Beat, float Beats, int Root, bool Minor)
{
    public int Third => Root + (Minor ? 3 : 4);
    public int Fifth => Root + 7;
}

public sealed record SongChart(SongId Song, float BeatsPerMinute, int BeatsInBar, IReadOnlyList<ChartNote> Notes, IReadOnlyList<ChartChord> Chords)
{
    public float SecondsPerBeat => 60f / BeatsPerMinute;

    public float Beats => Chords[^1].Beat + Chords[^1].Beats;

    /// <summary>From the first beat to the last, without the count-in.</summary>
    public float Seconds => Beats * SecondsPerBeat;
}

/// <summary>
/// The four songs, written out as tunes: a note name and how many beats it lasts, with - for a rest. The lanes come from
/// the pitch, so what the fingers do follows what the ear hears.
/// </summary>
public static class SongCharts
{
    public const int Lanes = 3;

    public static readonly IReadOnlyList<SongChart> All =
    [
        Write(SongId.WillowMorning, 76f, 4,
            "B4:1 D5:1 B4:2  C5:1 B4:1 G4:2  B4:1 D5:1 G5:2  F#5:1 E5:1 D5:2  E5:1 D5:1 B4:2 " +
            "C5:1 E5:1 D5:1 C5:1  A4:1 C5:1 B4:1 A4:1  B4:1 G4:3  C5:1 E5:1 D5:1 F#4:1  G4:4",
            "G:4 C:4 G:4 D:4 Em:4 C:4 D:4 G:4 C:2 D:2 G:4"),
        Write(SongId.HallwayStroll, 96f, 4,
            "E4:1 G4:1 A4:.5 G4:.5 E4:1  C5:2 A4:2  A4:1 C5:1 A4:2  G4:3 -:1  E4:1 G4:1 A4:.5 G4:.5 E4:1  C5:1 D5:1 E5:2 " +
            "D5:1 C5:1 A4:2  B4:3 -:1  C5:2 A4:2  G4:2 E4:2  D4:1 F4:1 G4:2  C5:4",
            "C:4 Am:4 F:4 G:4 C:4 Am:4 Dm:4 G:4 F:4 C:4 G:4 C:4"),
        Write(SongId.LanternsOnTheRoof, 90f, 3,
            "E5:2 C5:1  A4:3  G4:1 C5:1 E5:1  D5:3  E5:2 C5:1  F5:2 E5:1  D5:1 C5:1 B4:1  C5:3 " +
            "A4:1 C5:1 F5:1  E5:2 G5:1  D5:1.5 E5:.5 D5:1  C5:3  A4:2 C5:1  B4:1 D5:1 B4:1  C5:3",
            "Am:3 F:3 C:3 G:3 Am:3 F:3 G:3 Am:3 F:3 C:3 G:3 Am:3 F:3 G:3 C:3"),
        Write(SongId.DetectivesEncore, 94f, 4,
            "A4:1 D5:1 C5:.5 A4:.5 -:1  F4:1 G4:1 A4:2  Bb4:1 D5:1 Bb4:2  A4:1 C#5:1 E5:2  A4:1 D5:1 C5:.5 A4:.5 -:1  C5:1 F5:1 C5:2 " +
            "Bb4:1 A4:1 G4:2  A4:3 -:1  D5:2 Bb4:2  E5:2 C5:2  C#5:1 E5:1 A4:2  D5:4",
            "Dm:4 Dm:4 Gm:4 A:4 Dm:4 F:4 Gm:4 A:4 Bb:4 C:4 A:4 Dm:4")
    ];

    public static SongChart For(SongId song) => All.First(c => c.Song == song);

    private static SongChart Write(SongId song, float beatsPerMinute, int beatsInBar, string tune, string chords)
    {
        var played = new List<(float Beat, float Beats, int Pitch)>();
        foreach (var (name, beat, beats) in Read(tune))
            if (name != "-") played.Add((beat, beats, PitchOf(name)));
        var pitches = played.Select(n => n.Pitch).Distinct().Order().ToList();
        return new SongChart(song, beatsPerMinute, beatsInBar,
            [.. played.Select(n => new ChartNote(n.Beat, n.Beats, n.Pitch, pitches.IndexOf(n.Pitch) * Lanes / pitches.Count))],
            [.. Read(chords).Select(c => new ChartChord(c.Beat, c.Beats, PitchOf(c.Name.TrimEnd('m') + "3"), c.Name.EndsWith('m')))]);
    }

    private static IEnumerable<(string Name, float Beat, float Beats)> Read(string line)
    {
        var beat = 0f;
        foreach (var word in line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = word.Split(':');
            var beats = float.Parse(parts[1], CultureInfo.InvariantCulture);
            yield return (parts[0], beat, beats);
            beat += beats;
        }
    }

    /// <summary>The MIDI number of a note such as F#4.</summary>
    private static int PitchOf(string name) =>
        12 * (name[^1] - '0' + 1) + "C D EF G A B".IndexOf(name[0]) + (name[1] switch { '#' => 1, 'b' => -1, _ => 0 });
}
