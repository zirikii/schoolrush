using System.Text.Json.Serialization;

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
    /// <summary>The best it has ever gone, from 0 to 1, in practice or on stage.</summary>
    public float BestAccuracy { get; set; }
    [JsonIgnore]
    public int Stars => MusicSystem.StarsFor(BestAccuracy);
    public RecitalMedal BestMedal { get; set; }
}

/// <summary>A ribbon on the Music Room shelf, one for every recital.</summary>
public sealed class RecitalRibbon
{
    public int DayNumber { get; set; }
    public SongId Song { get; set; }
    public RecitalMedal Medal { get; set; }
    /// <summary>Two songs in one evening. The ribbon gets a second tail.</summary>
    public bool Medley { get; set; }
    /// <summary>The partners who had the front row that evening, so they remember it from there.</summary>
    public List<NpcId> Cheering { get; set; } = [];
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
    /// <summary>The recital that is under way, if there is one.</summary>
    public RecitalState? Recital { get; set; }
    /// <summary>Every song anyone has started, which is where <see cref="Performance.Take"/> comes from.</summary>
    public int TakesStarted { get; set; }
}

public enum MusicAction
{
    /// <summary>A practice piece has been played to the end.</summary>
    FinishPractice,
    /// <summary>A song of a recital has been played to the end.</summary>
    FinishRecital,
    ToggleEasyMode,
    /// <summary>Closes the song book.</summary>
    Leave,
    StartPractice,
    /// <summary>Puts the instrument down in the middle of a practice piece.</summary>
    StopPlaying,
    BeginRecital,
    /// <summary>How a recital song is going so far, for the audience to answer.</summary>
    Report,
    /// <summary>Has everyone sit down at once.</summary>
    Hurry,
    TakeBow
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
    /// <summary>The most notes hit in a row.</summary>
    public int Streak { get; set; }
    /// <summary>For a recital of two songs.</summary>
    public bool Medley { get; set; }
}

/// <summary>Songs, ranks, practice and recitals in the Music Room.</summary>
public static class MusicSystem
{
    public const float ReadyForRecital = 60f;
    private const float FullPracticeMastery = 25f;
    private const float FullPracticeReadiness = 30f;
    private const int FullPracticePoints = 20;
    private const int FullPracticeCharm = 14;
    private const int FullPracticeHearts = 6;
    private const float FullPracticeCredit = 5f;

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

    /// <summary>From 0 to 3.</summary>
    public static int StarsFor(float accuracy) => accuracy switch { >= 0.9f => 3, >= 0.7f => 2, >= 0.4f => 1, _ => 0 };

    /// <summary>The instrument to play a song on: the one that was asked for, or the first in the room that can.</summary>
    public static InstrumentKind InstrumentFor(GameState state, SongId song, InstrumentKind wanted) =>
        CanPlay(state, song, wanted) ? wanted : Spec(song).Instruments.Where(i => CanPlay(state, song, i)).DefaultIfEmpty(Spec(song).Instruments[0]).First();

    /// <summary>What keeps a song from being played, or null.</summary>
    public static string? WhyLocked(GameState state, SongId song)
    {
        var spec = Spec(song);
        if (spec.Instruments.Any(i => CanPlay(state, song, i))) return null;
        return RankOf(state) < spec.FromRank ? $"Opens at {Label(spec.FromRank)}" : $"Needs the {spec.Instruments[0].ToString().ToLowerInvariant()}";
    }

    /// <summary>The song that follows in a medley: the next one up that can be played, or null when there is only one.</summary>
    public static SongId? SecondSong(GameState state, SongId first)
    {
        var playable = Songs.Select(s => s.Id).Where(id => WhyLocked(state, id) == null).ToList();
        var at = playable.IndexOf(first);
        return at < 0 || playable.Count < 2 ? null : playable[(at + 1) % playable.Count];
    }

    public static RecitalMedal BestMedal(GameState state) => state.Music.Ribbons.Select(r => r.Medal).DefaultIfEmpty().Max();

    /// <summary>Does what a player asked for, if they are there to do it, and returns whether anything happened.</summary>
    public static bool Apply(GameState state, int playerId, MusicRequest request, List<SimSoundEvent>? events = null)
    {
        if (state.Scene != null || state.Players.FirstOrDefault(p => p.PlayerId == playerId) is not { Zone: ZoneId.MusicRoom }) return false;
        var accuracy = float.IsFinite(request.Accuracy) ? Math.Clamp(request.Accuracy, 0f, 1f) : 0f;
        var player = state.GetPlayer(playerId);
        var done = request.Action switch
        {
            MusicAction.FinishPractice => FinishPractice(state, player, request.Song, accuracy, events ?? []),
            MusicAction.FinishRecital => state.Music.Recital?.Song == request.Song && Recitals.FinishSong(state, accuracy, playerId),
            MusicAction.ToggleEasyMode => ToggleEasyMode(state),
            MusicAction.Leave => Leave(state, player),
            MusicAction.StartPractice => StartPractice(state, player, request.Song, request.Instrument),
            MusicAction.StopPlaying => StopPlaying(state, player),
            MusicAction.BeginRecital => IsFree(state) && CanPlay(state, request.Song, request.Instrument) && Recitals.Begin(state, player, request.Song, request.Instrument, request.Medley),
            MusicAction.Report => Recitals.Report(state, playerId, accuracy, request.Streak),
            MusicAction.Hurry => Recitals.Hurry(state, playerId),
            MusicAction.TakeBow => Recitals.TakeABow(state, playerId),
            _ => false
        };
        // The band makes its own noise. Everything else in the song book clicks like the rest of the school.
        if (done && request.Action is MusicAction.ToggleEasyMode or MusicAction.Leave or MusicAction.StartPractice or MusicAction.BeginRecital or MusicAction.TakeBow) events?.Add(SimSoundEvent.Interact);
        return done;
    }

    /// <summary>Whether nobody is playing. There is one band and one room.</summary>
    public static bool IsFree(GameState state) => state.Music.Recital == null && state.Players.All(p => p.Performance == null);

    /// <summary>Whether the local player can hear somebody play, or is about to.</summary>
    public static bool IsMusicMade(GameState state) => state.LocalPlayer.Zone == ZoneId.MusicRoom && !IsFree(state);

    private static bool Leave(GameState state, PlayerState player)
    {
        if (SchoolLifeSystems.GetSession(state, player.PlayerId) is not { Kind: ActivityKind.SongPicker }) return false;
        SchoolLifeSystems.CloseSession(state, player.PlayerId);
        return true;
    }

    private static bool StartPractice(GameState state, PlayerState player, SongId song, InstrumentKind instrument)
    {
        if (!IsFree(state) || !CanPlay(state, song, instrument)) return false;
        Performers.Begin(state, player, song, instrument, forRecital: false);
        SchoolLifeSystems.OpenRhythm(state, player.PlayerId);
        return true;
    }

    private static bool StopPlaying(GameState state, PlayerState player)
    {
        if (player.Performance is not { ForRecital: false } performance) return false;
        player.Performance = null;
        SchoolLifeSystems.OpenSongPicker(state, player.PlayerId, performance.Song, performance.Instrument);
        return true;
    }

    /// <summary>Puts every instrument down, for a scene, a new day or a loaded game.</summary>
    public static void StopEverything(GameState state)
    {
        Recitals.End(state);
        foreach (var player in state.Players.Where(p => p.Performance != null))
        {
            player.Performance = null;
            SchoolLifeSystems.CloseSession(state, player.PlayerId);
        }
    }

    /// <summary>Uses a prop of the Music Room, and returns whether it is one.</summary>
    internal static bool Interact(GameState state, PlayerState player, ZoneProp prop, List<SimSoundEvent> events)
    {
        switch (prop.Kind)
        {
            case PropKind.GuitarStand:
                Open(InstrumentKind.Guitar, "You run a thumb down the strings. All six in tune. Somebody looks after this, and it isn't the school.");
                break;
            case PropKind.SheetMusicStand:
                Open(InstrumentKind.Guitar, "In the margin, in pencil: SLOWER. LET THEM SING. - N.");
                break;
            case PropKind.UprightPiano:
                Open(InstrumentKind.Piano, "One key sticks. Somebody has put a paper star on it, so you know which.");
                break;
            case PropKind.GlockenspielRig:
                Open(InstrumentKind.Glockenspiel, "Every bar has been polished. It sounds like a very small, very polite fire alarm.");
                break;
            case PropKind.DrumKit:
                Open(InstrumentKind.Ensemble, "There's a cushion in the big drum. It says PROPERTY OF THE STAFF ROOM.");
                break;
            case PropKind.MicStand:
                Open(InstrumentKind.Guitar, "Tap, tap. Eighteen empty chairs look back at you. You've testified in front of worse crowds.");
                break;
            case PropKind.TrophyStand:
                Say("Golden Music Trophy", "Music Room", "\"WILLOW CREEK, FOR PLAYING ANYWAY.\" Nadia had it engraved before anybody had won it.");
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

        void Open(InstrumentKind instrument, string note)
        {
            // While somebody is playing, everyone else keeps their hands off.
            if (!IsFree(state)) return;
            var song = Songs.Where(s => CanPlay(state, s.Id, instrument)).Select(s => s.Id).DefaultIfEmpty(SongId.WillowMorning).Last();
            SchoolLifeSystems.OpenSongPicker(state, player.PlayerId, song, instrument, note);
        }

        void Say(string title, string place, string line) => RpgSimulation.Describe(state, player.PlayerId, title, place, [line]);
    }

    /// <summary>The first piece of the day counts. After that it is only for fun, and for the stars.</summary>
    private static bool FinishPractice(GameState state, PlayerState player, SongId song, float accuracy, List<SimSoundEvent> events)
    {
        if (player.Performance is not { ForRecital: false } performance || performance.Song != song) return false;
        StopPlaying(state, player);
        var progress = SongIn(state, song);
        progress.TimesPracticed++;
        progress.BestAccuracy = Math.Max(progress.BestAccuracy, accuracy);
        if (state.Music.PracticedToday) return true;
        state.Music.PracticedToday = true;
        // Turning up is worth something even when it goes badly.
        var worth = 0.4f + 0.6f * accuracy;
        var rank = RankOf(state);
        progress.Mastery = Math.Min(100f, progress.Mastery + FullPracticeMastery * worth * (MorningHelp.IsTuned(state) ? MorningHelp.TunedMastery : 1f));
        state.Music.Readiness = Math.Min(100f, state.Music.Readiness + FullPracticeReadiness * worth);
        state.Music.RankPoints += (int)MathF.Round(FullPracticePoints * worth * DormKeepsakes.MusicPoints(state));
        SkillSystem.AwardXp(state, SkillId.Charm, (int)MathF.Round(FullPracticeCharm * worth), events);
        SchoolLifeSystems.AddFriendship(state, NpcId.Nadia, (int)MathF.Round(FullPracticeHearts * worth), events);
        AcademicRecordSystem.Earn(state, SubjectId.Music, FullPracticeCredit * worth);
        AnnounceRank(state, rank);
        return true;
    }

    /// <summary>Hangs the ribbon and puts the evening on the record. A night without a medal leaves the band as ready as it was.</summary>
    internal static void Award(GameState state, RecitalState recital)
    {
        for (var i = 0; i < recital.Accuracies.Count; i++)
        {
            var progress = SongIn(state, recital.Songs[i]);
            progress.BestAccuracy = Math.Max(progress.BestAccuracy, recital.Accuracies[i]);
            if (recital.Medal > progress.BestMedal) progress.BestMedal = recital.Medal;
        }
        if (recital.Medal == RecitalMedal.None) return;
        var rank = RankOf(state);
        state.Music.Readiness = 0f;
        state.Music.RankPoints += 25 + (int)recital.Medal * 10;
        state.Music.Ribbons.Add(new RecitalRibbon { DayNumber = state.Clock.DayNumber, Song = recital.Songs[0], Medal = recital.Medal, Medley = recital.Songs.Count > 1, Cheering = [.. recital.Cheering] });
        AnnounceRank(state, rank);
    }

    private static void AnnounceRank(GameState state, MusicRank before)
    {
        if (RankOf(state) is var now && now > before) (state.ToastMessage, state.ToastTimer) = ($"New music rank: {Label(now)}!", 5f);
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

    public static void StartNewDay(GameState state)
    {
        StopEverything(state);
        state.Music.PracticedToday = false;
    }

    public static void Repair(GameState state)
    {
        var music = state.Music ??= new MusicState();
        (music.Songs, music.Ribbons) = (music.Songs ?? [], music.Ribbons ?? []);
        foreach (var song in music.Songs.Where(s => s.Value == null).Select(s => s.Key).ToList()) music.Songs.Remove(song);
        foreach (var song in music.Songs.Values) (song.Mastery, song.BestAccuracy) = (Math.Clamp(song.Mastery, 0f, 100f), Math.Clamp(song.BestAccuracy, 0f, 1f));
        music.Ribbons.RemoveAll(r => r == null);
        foreach (var ribbon in music.Ribbons) ribbon.Cheering ??= [];
        (music.RankPoints, music.Readiness) = (Math.Max(0, music.RankPoints), Math.Clamp(music.Readiness, 0f, 100f));
        if (music.Recital is { } recital) (recital.Audience, recital.Cheering, recital.Seats) = (recital.Audience ?? [], recital.Cheering ?? [], recital.Seats ?? []);
        // Half a song can't be picked up again, so everyone goes home and the band is still ready.
        StopEverything(state);
    }
}
