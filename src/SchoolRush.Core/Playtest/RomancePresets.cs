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
