namespace SchoolRush.Core;

/// <summary>Whole situations with the four candidates, set up in one click. They are all for the player at this machine.</summary>
public static class RomancePresets
{
    public static readonly IReadOnlyList<(string Name, string Label, Action<GameState> Run)> All =
    [
        ("all-partners", "All four partners, 10 hearts", state => Everyone(state, RomanceSystem.MaxHearts)),
        ("ready-to-ask", "All four at 8 hearts, ready to ask", state =>
        {
            Everyone(state, RomanceSystem.ConfessionHearts);
            foreach (var id in RomanceSystem.Candidates) RomanceSystem.SetPartner(state, state.LocalPlayerId, id, false);
        }),
        ("presents", "Pack two of every present", state =>
        {
            foreach (var item in RomanceCatalog.Gifts) Pack(state, item, 2);
        }),
        ("pins", "Pack four blossom pins", state => BlossomPins.Pack(state, RomanceSystem.Candidates.Count)),
        ("caps", "Talk and give again today", state =>
        {
            foreach (var id in RomanceSystem.Candidates)
            {
                var progress = RomanceSystem.Of(state, state.LocalPlayerId, id);
                (progress.LastChatDay, progress.LastGiftDay, progress.GiftsThatWeek) = (0, 0, 0);
            }
            foreach (var npc in state.Npcs) npc.TalkedToday = false;
        }),
        ("start-over", "Start all four over", state =>
        {
            Everyone(state, 0);
            state.Romance.Players[state.LocalPlayerId] = new PlayerRomanceState();
        })
    ];

    /// <summary>Puts the player at someone's side, wherever their day has them, so neither stands in front of the other.</summary>
    public static void Visit(GameState state, NpcId id)
    {
        // A recital would send its audience off just as the player arrives.
        MusicSystem.StopEverything(state);
        // Someone on their way across campus would otherwise be gone by the time the player gets there.
        RpgSimulation.RefreshNpcSchedules(state);
        CampusPlaces.Go(state, state.Npcs.First(n => n.Id == id).Zone);
        StoryRunner.StandBeside(state, new StoryErrand(state.LocalPlayer.Zone, id), from: MathF.PI);
    }

    public static bool CanVisit(GameState state, NpcId id) =>
        CampusPlaces.CanGo(state) && WillowCreekWorld.ScheduledPlacement(id, state).Zone != WillowCreekWorld.OutOfSight.Zone;

    /// <summary>
    /// Plays one heart event from wherever the player is, with the hearts, the badge and the promises it takes. The one at 8
    /// hearts really hands over a pin, so it also shows what comes after.
    /// </summary>
    public static void PlayEvent(GameState state, HeartEvent heart)
    {
        if (!CampusPlaces.CanGo(state)) throw new InvalidOperationException("A scene or a fight is going on.");
        var playerId = state.LocalPlayerId;
        SchoolLifeSystems.CloseSession(state, playerId);
        RomanceSystem.SetHearts(state, playerId, heart.With, heart.Hearts);
        if (heart.Hearts <= RomanceSystem.ConfessionHearts) RomanceSystem.SetPartner(state, playerId, heart.With, false);
        if (heart.Hearts <= RomanceSystem.BadgeHearts) RomanceSystem.SetBadge(state, playerId, heart.With, false);
        // The day only ever moves forward in a scene, so one that wants the evening light needs it to be earlier now.
        if (RomanceEvents.IsTooLate(state, heart)) state.Clock.MinuteOfDay = NoonMinute;
        if (heart.Hearts == RomanceSystem.ConfessionHearts)
        {
            if (BlossomPins.InTheBag(state) == 0) BlossomPins.Pack(state, 1);
            RomanceSystem.Confess(state, playerId, heart.With);
        }
        RomanceEvents.Play(state, playerId, heart);
    }

    private const int NoonMinute = 12 * 60;

    private static void Everyone(GameState state, int hearts)
    {
        foreach (var id in RomanceSystem.Candidates) RomanceSystem.SetHearts(state, state.LocalPlayerId, id, hearts);
    }

    private static void Pack(GameState state, string item, int quantity)
    {
        var (label, description) = RomanceCatalog.Describe(item);
        SchoolLifeSystems.AddInventoryItem(state, item, label, description, quantity, isContraband: false);
    }
}
