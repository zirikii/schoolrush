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
        ("caps", "Talk, give and go out again today", state =>
        {
            foreach (var id in RomanceSystem.Candidates)
            {
                var progress = RomanceSystem.Of(state, state.LocalPlayerId, id);
                (progress.LastChatDay, progress.LastGiftDay, progress.GiftsThatWeek, progress.DateWeek) = (0, 0, 0, 0);
            }
            state.Romance.Players[state.LocalPlayerId].LastDateDay = 0;
            foreach (var npc in state.Npcs) npc.TalkedToday = false;
        }),
        ("start-over", "Start all four over", state =>
        {
            Everyone(state, 0);
            state.Romance.Players[state.LocalPlayerId] = new PlayerRomanceState();
        })
    ];

    /// <summary>What the partners do for a player, each in one click. An action is null while it can't be done.</summary>
    public static IReadOnlyList<(string Name, string Label, Action? Run)> Outings(GameState? state)
    {
        var free = state != null && CampusPlaces.CanGo(state);
        var together = free && state!.Romance.Players[state.LocalPlayerId].PartnerOrder.Count > 0;
        return
        [
            .. RomanceDates.Spots.Select(s => ($"date-{s.Spot}", s.Name, free ? () => GoOut(state!, s) : (Action?)null)),
            ("morning-help", "Morning help now", together ? () => WakeUpToHelp(state!) : null),
            ("front-row", "Fill the front row", together ? () => MusicPlaytest.Perform(state!, medley: false) : null),
            ("inspection", "Dorm inspection", free ? () => BeInspected(state!) : null),
            ("curfew-walk", "Curfew walk", free ? () => MeetHimAfterCurfew(state!) : null)
        ];
    }

    /// <summary>
    /// Starts a date right away, at an hour when it is on. Every click brings whoever has been there least, beginning with
    /// the person whose favourite place it is, so four clicks show all four.
    /// </summary>
    private static void GoOut(GameState state, DateSpec spec)
    {
        var player = state.LocalPlayerId;
        GoOnADate(state, RomanceSystem.Candidates.OrderBy(id => RomanceSystem.Of(state, player, id).Dates.GetValueOrDefault(spec.Spot)).ThenBy(id => id != spec.Host).First(), spec.Spot);
    }

    public static void GoOnADate(GameState state, NpcId with, DateSpot spot)
    {
        var (player, spec) = (state.LocalPlayerId, RomanceDates.Spec(spot));
        if (!RomanceDates.CanEverAsk(state, player, with)) RomanceSystem.SetHearts(state, player, with, RomanceDates.HeartsNeeded + 1);
        state.Romance.Players[player].LastDateDay = 0;
        if (state.Clock.Hour < spec.From || state.Clock.Hour >= spec.Until) state.Clock.MinuteOfDay = Math.Max(spec.From, 16) * 60;
        CampusPlaces.Go(state, spec.Meet.Zone);
        RomanceDates.Start(state, player, with, spec.Spot);
    }

    private static void WakeUpToHelp(GameState state)
    {
        state.Clock.MinuteOfDay = 7 * 60;
        CampusPlaces.Go(state, ZoneId.DormRoom);
        MorningHelp.Send(state, state.LocalPlayerId);
    }

    /// <summary>The corkboard is in plain sight, which is what he is not looking at.</summary>
    private static void BeInspected(GameState state)
    {
        BeWith(state, NpcId.MrPembrook);
        CampusPlaces.Go(state, ZoneId.DormRoom);
        state.Dorm.CorkboardDisguised = false;
        DormCustomization.RunSurpriseInspection(state, state.LocalPlayerId, attemptCharmTalk: true);
    }

    /// <summary>A few minutes past curfew, at his side, with the round still to walk.</summary>
    private static void MeetHimAfterCurfew(GameState state)
    {
        BeWith(state, NpcId.MrPembrook);
        MusicSystem.StopEverything(state);
        CurfewStealth.ResetForNewDay(state);
        (state.Clock.MinuteOfDay, state.CurfewWarnedToday) = (CurfewWalk.From * 60 + 5, true);
        CampusPlaces.Go(state, ZoneId.ClassroomsHallway);
        CurfewStealth.Step(state, 1f / 60f, []);
        StoryRunner.StandBeside(state, new StoryErrand(ZoneId.ClassroomsHallway, NpcId.MrPembrook), from: 0f);
    }

    private static void BeWith(GameState state, NpcId id)
    {
        if (!RomanceSystem.IsPartner(state, state.LocalPlayerId, id)) RomanceSystem.SetHearts(state, state.LocalPlayerId, id, RomanceSystem.ConfessionHearts + 1);
    }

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
