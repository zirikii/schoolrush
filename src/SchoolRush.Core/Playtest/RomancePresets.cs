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
        ("pins", "Pack four blossom pins", state => Pack(state, RomanceSystem.ConfessionItemId, RomanceSystem.Candidates.Count)),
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
            ("front-row", "Fill the front row", together ? () => FillTheFrontRow(state!) : null),
            ("recital", "Finish a recital", together && state!.LocalPlayer.Zone == ZoneId.MusicRoom && state.Music.Readiness >= MusicSystem.ReadyForRecital ? () => FinishARecital(state!) : null)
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

    /// <summary>The band is ready after the player has come in, so everybody else can be seen arriving.</summary>
    private static void FillTheFrontRow(GameState state)
    {
        state.Music.Readiness = 0f;
        if (!state.Clock.IsBetween(RecitalCheering.From, RecitalCheering.Until)) state.Clock.MinuteOfDay = 16 * 60;
        CampusPlaces.Go(state, ZoneId.MusicRoom);
        state.Music.Readiness = 100f;
    }

    private static void FinishARecital(GameState state) =>
        MusicSystem.Apply(state, state.LocalPlayerId, new MusicRequest { Action = MusicAction.FinishRecital, Accuracy = 0.82f }, []);

    /// <summary>Puts the player right beside someone, wherever their day has them.</summary>
    public static void Visit(GameState state, NpcId id)
    {
        CampusPlaces.Go(state, state.Npcs.First(n => n.Id == id).Zone);
        StoryRunner.StandBeside(state, new StoryErrand(state.LocalPlayer.Zone, id));
    }

    public static bool CanVisit(GameState state, NpcId id) =>
        CampusPlaces.CanGo(state) && state.Npcs.First(n => n.Id == id).Zone != WillowCreekWorld.OutOfSight.Zone;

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
