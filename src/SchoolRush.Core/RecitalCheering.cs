namespace SchoolRush.Core;

/// <summary>
/// Everyone a player is with comes to hear them play. They get the front row, the other friends make room for them, and
/// the notes are easier to hit with a friendly face to play to.
/// </summary>
public static class RecitalCheering
{
    /// <summary>On top of what the medal is worth to everyone who came.</summary>
    public const int Points = 15;
    private const float BaseForgiveness = 0.08f;
    private const float PerExtraPartner = 0.02f;
    private const float MostForgiveness = 0.14f;
    private const float CheerSeconds = 4f;

    private static readonly (NpcId Id, string Hello, string Cheer)[] Cheers =
    [
        (NpcId.MsMercer, "I have marked nothing this evening. I want that noted. I came to listen, and to sit where you can see me.", "Bravo! Full marks!"),
        (NpcId.MrPembrook, "I have left a note on the dormitory door. \"Gone to hear somebody wonderful. Back by curfew.\"", "Encore! ...Quietly!"),
        (NpcId.Clara, "Front row! FRONT ROW! I've washed my hands and everything! Look! Both of them!", "THAT'S MY PERSON!"),
        (NpcId.Julian, "I'm sitting down for this one. I never sit down. My knees don't know what to do. Go on. I've got you.", "In tune! ALL of it!")
    ];

    /// <summary>Everyone who comes for these players: all of their partners, in the order they got together.</summary>
    public static IReadOnlyList<NpcId> WhoComes(GameState state) =>
        [.. state.Players.Where(p => p.IsConnected).SelectMany(p => state.Romance.Players[p.PlayerId].PartnerOrder).Distinct()];

    /// <summary>How much wider the timing is on every note, from 0 for nobody to 0.14 for all four.</summary>
    public static float Forgiveness(int cheering) =>
        cheering <= 0 ? 0f : Math.Min(MostForgiveness, BaseForgiveness + PerExtraPartner * (cheering - 1));

    /// <summary>
    /// Gives everyone a chair of their own. Partners take the front row from the left. A friend whose chair that was moves
    /// along the row if there is room, and otherwise sits right behind it. Nobody gets the end of the second row, which
    /// Julian keeps for the player.
    /// </summary>
    public static Dictionary<NpcId, int> SeatEveryone(IReadOnlyList<NpcId> partners, IEnumerable<(NpcId Who, int Seat)> friends)
    {
        var row = MusicRoom.SeatsInARow;
        var seats = partners.Select((id, i) => (id, i)).ToDictionary(p => p.id, p => p.i);
        var others = friends.Where(f => !seats.ContainsKey(f.Who)).ToList();
        foreach (var (who, seat) in others.Where(f => f.Seat >= partners.Count)) seats[who] = seat;
        foreach (var (who, seat) in others.Where(f => f.Seat < partners.Count))
            seats[who] = Enumerable.Range(partners.Count, row - partners.Count).Where(s => !seats.ContainsValue(s)).Append(seat + row).First();
        return seats;
    }

    public static string? HelloFrom(NpcId id) => Cheers.Where(c => c.Id == id).Select(c => c.Hello).FirstOrDefault();

    /// <summary>What a full front row is good for, for the wait before the first note, or null when nobody is there for the players.</summary>
    public static string? WhatItDoes(RecitalState recital) => recital.Cheering.Count == 0 ? null
        : $"{(recital.Cheering.Count == 1 ? "Your partner is" : $"{recital.Cheering.Count} partners are")} in the front row. Timing is {recital.Forgiveness * 100f:0}% kinder.";

    /// <summary>The last note has gone, and everybody in the front row has something to shout.</summary>
    internal static void Cheer(GameState state, RecitalState recital)
    {
        foreach (var (id, _, cheer) in Cheers)
        {
            if (!recital.Cheering.Contains(id) || Recitals.SeatFor(state, id) is not { } seat) continue;
            RpgSimulation.AddCallout(state, seat.Zone, seat.X, seat.Y - 1.1f, cheer, "#FFD9E6");
            state.Callouts[^1].Duration = CheerSeconds;
        }
    }

    /// <summary>They are all a little closer to the person they came for, whatever the judges made of it.</summary>
    internal static void Thank(GameState state, RecitalState recital, List<SimSoundEvent> events)
    {
        foreach (var player in state.Players.Where(p => p.IsConnected && p.Zone == ZoneId.MusicRoom))
            foreach (var id in recital.Cheering.Where(id => RomanceSystem.IsPartner(state, player.PlayerId, id)))
                RomanceSystem.AddPoints(state, player.PlayerId, id, Points, events);
    }
}
