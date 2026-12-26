namespace SchoolRush.Core;

/// <summary>Puts a playtester straight in front of a song or an audience, with whatever that needs already earned.</summary>
public static class MusicPlaytest
{
    private const int ShowTimeHour = 18;

    /// <summary>Picks up the right instrument and starts to play.</summary>
    public static void Practise(GameState state, SongId song)
    {
        SetUp(state, song);
        MusicSystem.Apply(state, state.LocalPlayerId, new MusicRequest { Action = MusicAction.StartPractice, Song = song, Instrument = MusicSystem.InstrumentFor(state, song, InstrumentKind.Guitar) });
    }

    /// <summary>Calls everyone in for the hardest song the player can play, or for that and one more.</summary>
    public static void Perform(GameState state, bool medley)
    {
        // A medley takes two songs, and a beginner has one.
        if (medley) state.Music.RankPoints = Math.Max(state.Music.RankPoints, MusicSystem.PointsFor(MusicSystem.Songs[1].FromRank));
        var song = MusicSystem.Songs.Last(s => MusicSystem.WhyLocked(state, s.Id) == null || s.Id == SongId.WillowMorning).Id;
        SetUp(state, song);
        state.Music.Readiness = 100f;
        state.Clock.MinuteOfDay = ShowTimeHour * 60;
        RpgSimulation.RefreshNpcSchedules(state);
        MusicSystem.Apply(state, state.LocalPlayerId, new MusicRequest { Action = MusicAction.BeginRecital, Song = song, Instrument = MusicSystem.InstrumentFor(state, song, InstrumentKind.Guitar), Medley = medley });
    }

    /// <summary>Goes to the Music Room as it is at one tier.</summary>
    public static void Visit(GameState state, int tier)
    {
        CampusPlaces.Go(state, ZoneId.MusicRoom);
        CampusUpgrades.SetTier(state, CampusUpgradeKind.MusicRoom, tier);
    }

    /// <summary>Turns the best result of a song up or down by one star.</summary>
    public static void TurnStars(GameState state, SongId song, int by)
    {
        if (!state.Music.Songs.TryGetValue(song, out var progress)) state.Music.Songs[song] = progress = new SongProgress();
        progress.BestAccuracy = Math.Clamp(progress.Stars + by, 0, 3) switch { 0 => 0f, 1 => 0.5f, 2 => 0.8f, _ => 1f };
        progress.Mastery = progress.Stars * 100f / 3f;
    }

    private static void SetUp(GameState state, SongId song)
    {
        var spec = MusicSystem.Spec(song);
        CampusPlaces.Go(state, ZoneId.MusicRoom);
        state.Music.RankPoints = Math.Max(state.Music.RankPoints, MusicSystem.PointsFor(spec.FromRank));
        for (var tier = CampusUpgrades.TierOf(state, CampusUpgradeKind.MusicRoom); !spec.Instruments.Any(i => MusicSystem.HasInstrument(state, i)); tier++)
            CampusUpgrades.SetTier(state, CampusUpgradeKind.MusicRoom, tier + 1);
    }
}
