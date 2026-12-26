namespace SchoolRush.Core;

/// <summary>One place to take a picture of: where the player stands, the minute of the day, and what is set up first.</summary>
public sealed record RenderSpot(string Id, ZoneId Zone, float X, float Y, Direction Facing, int Minute, Action<GameState>? Prepare = null);

/// <summary>
/// The places the picture is judged by. Everything about them is fixed, from the campaign to the clock, so pictures from two
/// versions of the game show the same thing and differ only in how it is drawn.
/// </summary>
public static class RenderShowcase
{
    /// <summary>How many frames a place is on screen before its picture, so anything that settles over time has settled.</summary>
    public const int SettleFrames = 40;
    /// <summary>Where the animation clock stands when a place comes on.</summary>
    public const float StartTime = 12f;
    public const float FrameSeconds = 1f / 60f;

    public static readonly IReadOnlyList<RenderSpot> Spots =
    [
        new("courtyard", ZoneId.Courtyard, 14.4f, 7.4f, Direction.S, 17 * 60 + 30),
        new("garden", ZoneId.SchoolGarden, 15.6f, 7.7f, Direction.S, 10 * 60, RipeGarden),
        new("hallway", ZoneId.ClassroomsHallway, 17.4f, 7.2f, Direction.S, 15 * 60 + 30, s => CampusUpgrades.SetTier(s, CampusUpgradeKind.HallwayPlanters, 2)),
        new("music-room", ZoneId.MusicRoom, 12.4f, 6.3f, Direction.S, 18 * 60 + 30, s => CampusUpgrades.SetTier(s, CampusUpgradeKind.MusicRoom, 3)),
        new("dorm", ZoneId.DormRoom, 7.6f, 6.4f, Direction.S, 20 * 60 + 30, CozyDorm),
        new("courtyard-night", ZoneId.Courtyard, 7.6f, 8.4f, Direction.S, 21 * 60)
    ];

    public static GameState SetUp(RenderSpot spot)
    {
        var state = RpgSimulation.CreateNewCampaign();
        state.WorldFlags.Add("shed_gate_unlocked");
        spot.Prepare?.Invoke(state);
        state.Clock.MinuteOfDay = spot.Minute;
        var player = state.LocalPlayer;
        (player.Zone, player.WorldX, player.WorldY, player.Facing) = (spot.Zone, spot.X, spot.Y, spot.Facing);
        RpgSimulation.RefreshNpcSchedules(state);
        (state.ToastMessage, state.ToastTimer) = (null, 0f);
        return state;
    }

    private static void RipeGarden(GameState state)
    {
        foreach (var id in new[] { "stages", "ripe", "pavilion" }) GardenPresets.All.First(p => p.Id == id).Apply(state);
    }

    private static void CozyDorm(GameState state)
    {
        DormCustomization.UpgradeStudyDesk(state);
        DormCustomization.TryPlaceItem(state, PropKind.DormLamp, 4, 3, out _);
        DormCustomization.TryPlaceItem(state, PropKind.DormRug, 9, 6, out _);
        DormCustomization.TryPlaceItem(state, PropKind.DormPoster, 4, 1, out _);
    }
}
