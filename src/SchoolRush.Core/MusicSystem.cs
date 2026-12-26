namespace SchoolRush.Core;

public enum InstrumentKind
{
    Guitar,
    Piano,
    Glockenspiel,
    /// <summary>The whole band at once.</summary>
    Ensemble
}

public enum SongId
{
    WillowMorning,
    HallwayStroll,
    LanternsOnTheRoof,
    DetectivesEncore
}

public enum MusicRank
{
    RookieStrummer,
    BandRegular,
    Soloist,
    WillowMaestro
}

public enum RecitalMedal
{
    None,
    Bronze,
    Silver,
    Gold,
    StandingOvation
}

/// <param name="FromRank">The rank a player needs before they can learn it.</param>
public sealed record SongSpec(SongId Id, string Title, MusicRank FromRank, params InstrumentKind[] Instruments);

public sealed class SongProgress
{
    /// <summary>From 0 to 100.</summary>
    public float Mastery { get; set; }
    public int TimesPracticed { get; set; }
    public RecitalMedal BestMedal { get; set; }
}

/// <summary>A ribbon on the Music Room shelf, one for every recital.</summary>
public sealed class RecitalRibbon
{
    public int DayNumber { get; set; }
    public SongId Song { get; set; }
    public RecitalMedal Medal { get; set; }
}

public sealed class MusicState
{
    public int RankPoints { get; set; }
    public Dictionary<SongId, SongProgress> Songs { get; set; } = [];
    /// <summary>From 0 to 100. How ready the band is to go on stage.</summary>
    public float Readiness { get; set; }
    public bool PracticedToday { get; set; }
    public bool EasyMode { get; set; }
    public List<RecitalRibbon> Ribbons { get; set; } = [];
}

public enum MusicAction
{
    /// <summary>A practice piece has been played to the end.</summary>
    FinishPractice,
    /// <summary>A recital has been played to the end.</summary>
    FinishRecital,
    ToggleEasyMode
}

/// <summary>
/// Something a player does in the Music Room. Notes are judged where they are played, because a round trip to the host
/// would spoil the timing, so a co-op guest only sends how well the piece went.
/// </summary>
public sealed class MusicRequest
{
    public MusicAction Action { get; set; }
    public SongId Song { get; set; }
    public InstrumentKind Instrument { get; set; }
    /// <summary>The share of notes hit, from 0 to 1.</summary>
    public float Accuracy { get; set; }
}

/// <summary>Songs, ranks, practice and recitals in the Music Room.</summary>
public static class MusicSystem
{
    public const float ReadyForRecital = 60f;
    private const float FullPracticeMastery = 25f;
    private const float FullPracticeReadiness = 30f;
    private const int FullPracticePoints = 20;

    public static readonly IReadOnlyList<SongSpec> Songs =
    [
        new(SongId.WillowMorning, "Willow Morning", MusicRank.RookieStrummer, InstrumentKind.Guitar),
        new(SongId.HallwayStroll, "Hallway Stroll", MusicRank.BandRegular, InstrumentKind.Guitar, InstrumentKind.Piano),
        new(SongId.LanternsOnTheRoof, "Lanterns on the Roof", MusicRank.Soloist, InstrumentKind.Piano, InstrumentKind.Glockenspiel),
        new(SongId.DetectivesEncore, "Detective's Encore", MusicRank.WillowMaestro, InstrumentKind.Ensemble)
    ];

    private static readonly (MusicRank Rank, int Points, string Label)[] Ranks =
    [
        (MusicRank.RookieStrummer, 0, "Rookie Strummer"),
        (MusicRank.BandRegular, 60, "Band Regular"),
        (MusicRank.Soloist, 160, "Soloist"),
        (MusicRank.WillowMaestro, 300, "Willow Maestro")
    ];

    public static SongSpec Spec(SongId id) => Songs.First(s => s.Id == id);

    public static MusicRank RankOf(GameState state) => Ranks.Last(r => state.Music.RankPoints >= r.Points).Rank;

    public static int PointsFor(MusicRank rank) => Ranks.First(r => r.Rank == rank).Points;

    public static string Label(MusicRank rank) => Ranks.First(r => r.Rank == rank).Label;

    public static SongProgress ProgressOf(GameState state, SongId song) => state.Music.Songs.GetValueOrDefault(song) ?? new SongProgress();

    /// <summary>What the Music Room has to play at its tier: a guitar, then the piano, then everything.</summary>
    public static bool HasInstrument(GameState state, InstrumentKind instrument) =>
        CampusUpgrades.TierOf(state, CampusUpgradeKind.MusicRoom) >= instrument switch
        {
            InstrumentKind.Guitar => 1,
            InstrumentKind.Piano => 2,
            InstrumentKind.Glockenspiel or InstrumentKind.Ensemble => 3,
            _ => throw new ArgumentOutOfRangeException(nameof(instrument), instrument, null)
        };

    public static bool CanPlay(GameState state, SongId song, InstrumentKind instrument) =>
        Songs.FirstOrDefault(s => s.Id == song) is { } spec && spec.Instruments.Contains(instrument) && RankOf(state) >= spec.FromRank && HasInstrument(state, instrument);

    public static RecitalMedal MedalFor(float accuracy) => accuracy switch
    {
        >= 0.95f => RecitalMedal.StandingOvation,
        >= 0.85f => RecitalMedal.Gold,
        >= 0.70f => RecitalMedal.Silver,
        >= 0.40f => RecitalMedal.Bronze,
        _ => RecitalMedal.None
    };

    public static RecitalMedal BestMedal(GameState state) => state.Music.Ribbons.Select(r => r.Medal).DefaultIfEmpty().Max();

    /// <summary>Does what a player asked for, if they are there to do it, and returns whether anything happened.</summary>
    public static bool Apply(GameState state, int playerId, MusicRequest request, List<SimSoundEvent>? events = null)
    {
        if (state.Scene != null || state.Players.FirstOrDefault(p => p.PlayerId == playerId) is not { Zone: ZoneId.MusicRoom }) return false;
        var accuracy = float.IsFinite(request.Accuracy) ? Math.Clamp(request.Accuracy, 0f, 1f) : 0f;
        var done = request.Action switch
        {
            MusicAction.FinishPractice => CanPlay(state, request.Song, request.Instrument) && FinishPractice(state, request.Song, accuracy),
            MusicAction.FinishRecital => CanPlay(state, request.Song, request.Instrument) && FinishRecital(state, request.Song, accuracy, events),
            MusicAction.ToggleEasyMode => ToggleEasyMode(state),
            _ => false
        };
        if (done) events?.Add(SimSoundEvent.Interact);
        return done;
    }

    /// <summary>Uses a prop of the Music Room, and returns whether it is one.</summary>
    internal static bool Interact(GameState state, PlayerState player, ZoneProp prop, List<SimSoundEvent> events)
    {
        switch (prop.Kind)
        {
            case PropKind.GuitarStand:
                Say("Acoustic Guitar", "Property of whoever needs it", "You run a thumb down the strings. All six in tune. Somebody looks after this, and it isn't the school.");
                break;
            case PropKind.SheetMusicStand:
                Say("Sheet Music Stand", "Music Room", "\"Willow Morning\", in pencil, with half the notes rubbed out and written again. In the margin: SLOWER. LET THEM SING. - N.");
                break;
            case PropKind.MicStand:
                Say("Stage Microphone", "Music Room", "Tap, tap. Eighteen empty chairs look back at you. You've testified in front of worse crowds.");
                break;
            case PropKind.RibbonShelf when state.Music.Ribbons.Count > 0:
                Say("Recital Ribbon Shelf", "Music Room", $"{state.Music.Ribbons.Count} on the hooks so far. You straighten the newest one. It was already straight.");
                break;
            case PropKind.RibbonShelf:
                Say("Recital Ribbon Shelf", "Music Room", "A row of brass hooks, polished, with nothing on them yet. Nadia dusts them anyway.");
                break;
            default:
                return false;
        }
        events.Add(SimSoundEvent.Interact);
        return true;

        void Say(string title, string place, string line) => RpgSimulation.Describe(state, player.PlayerId, title, place, [line]);
    }

    /// <summary>The first piece of the day counts. After that it is only for fun.</summary>
    private static bool FinishPractice(GameState state, SongId song, float accuracy)
    {
        var progress = SongIn(state, song);
        progress.TimesPracticed++;
        if (state.Music.PracticedToday) return true;
        state.Music.PracticedToday = true;
        // Turning up is worth something even when it goes badly.
        var worth = 0.4f + 0.6f * accuracy;
        progress.Mastery = Math.Min(100f, progress.Mastery + FullPracticeMastery * worth * (MorningHelp.IsTuned(state) ? MorningHelp.TunedMastery : 1f));
        state.Music.Readiness = Math.Min(100f, state.Music.Readiness + FullPracticeReadiness * worth);
        state.Music.RankPoints += (int)MathF.Round(FullPracticePoints * worth * DormKeepsakes.MusicPoints(state));
        AcademicRecordSystem.Earn(state, SubjectId.Music, 5f * worth);
        return true;
    }

    private static bool FinishRecital(GameState state, SongId song, float accuracy, List<SimSoundEvent>? events)
    {
        if (state.Music.Readiness < ReadyForRecital) return false;
        var medal = MedalFor(RecitalCheering.Forgive(state, accuracy));
        var progress = SongIn(state, song);
        if (medal > progress.BestMedal) progress.BestMedal = medal;
        state.Music.Readiness = 0f;
        AcademicRecordSystem.AddCredit(state, SubjectId.Music, 4f + 2f * (int)medal);
        if (medal != RecitalMedal.None) state.Music.Ribbons.Add(new RecitalRibbon { DayNumber = state.Clock.DayNumber, Song = song, Medal = medal });
        RecitalCheering.Applaud(state, events);
        return true;
    }

    private static bool ToggleEasyMode(GameState state)
    {
        state.Music.EasyMode = !state.Music.EasyMode;
        return true;
    }

    private static SongProgress SongIn(GameState state, SongId song)
    {
        if (!state.Music.Songs.TryGetValue(song, out var progress)) state.Music.Songs[song] = progress = new SongProgress();
        return progress;
    }

    public static void StartNewDay(GameState state) => state.Music.PracticedToday = false;

    public static void Repair(GameState state)
    {
        var music = state.Music ??= new MusicState();
        (music.Songs, music.Ribbons) = (music.Songs ?? [], music.Ribbons ?? []);
        foreach (var song in music.Songs.Where(s => s.Value == null).Select(s => s.Key).ToList()) music.Songs.Remove(song);
        foreach (var song in music.Songs.Values) song.Mastery = Math.Clamp(song.Mastery, 0f, 100f);
        music.Ribbons.RemoveAll(r => r == null);
        (music.RankPoints, music.Readiness) = (Math.Max(0, music.RankPoints), Math.Clamp(music.Readiness, 0f, 100f));
    }
}
