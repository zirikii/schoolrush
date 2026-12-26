namespace SchoolRush.Core;

/// <summary>
/// Everyone a player is with comes to hear them play. They take the front row when the band is ready for a recital, and
/// notes are easier to hit with a friendly face to play to.
/// </summary>
public static class RecitalCheering
{
    public const int Points = 15;
    private const float BaseForgiveness = 0.08f;
    private const float PerExtraPartner = 0.02f;
    private const float MostForgiveness = 0.14f;
    private const float ApplauseSeconds = 4f;
    private const int From = 8, Until = 22;

    private static readonly (NpcId Id, string Cheer)[] Cheers =
        [(NpcId.MsMercer, "Bravo! Full marks!"), (NpcId.MrPembrook, "Encore! ...Quietly!"), (NpcId.Clara, "THAT'S MY PERSON!"), (NpcId.Julian, "In tune! ALL of it!")];

    /// <summary>Everyone who comes when these players play: all of their partners, in the order they got together.</summary>
    public static IReadOnlyList<NpcId> Audience(GameState state) =>
        [.. state.Players.Where(p => p.IsConnected).SelectMany(p => state.Romance.Players[p.PlayerId].PartnerOrder).Distinct()];

    /// <summary>How much more room for error there is on every note, from 0 for nobody to 0.14 for three or more.</summary>
    public static float Forgiveness(int cheering) =>
        cheering <= 0 ? 0f : Math.Min(MostForgiveness, BaseForgiveness + PerExtraPartner * (cheering - 1));

    public static float Forgiveness(GameState state) => Forgiveness(Audience(state).Count);

    /// <summary>What a recital counts as: some of what was missed is forgiven.</summary>
    public static float Forgive(GameState state, float accuracy) => accuracy + (1f - accuracy) * Forgiveness(state);

    /// <summary>A partner's seat in the front row while a player is about to play or has just finished, or null when there is no show.</summary>
    public static NpcPlacement? SeatFor(GameState state, NpcId id)
    {
        if (!RomanceSystem.IsCandidate(id) || !IsShowOn(state) || id == NpcId.MsMercer && StoryPlan.IsWaitingToTalk(state, id)) return null;
        var seat = Audience(state).ToList().IndexOf(id);
        return seat < 0 ? null : MusicRoom.Seats[seat];
    }

    /// <summary>Two people with the room to themselves are left alone in it.</summary>
    private static bool IsShowOn(GameState state) =>
        !(state.Scene is { } scene && RomanceDates.SpecOf(scene.Id) != null) &&
        !state.Players.Any(p => RomanceDates.PlanOf(state, p.PlayerId) is { Spot: DateSpot.MusicDuet }) &&
        (state.Music.Readiness >= MusicSystem.ReadyForRecital || state.Romance.Applause > 0f)
        && state.Clock.IsBetween(From, Until) && state.Players.Any(p => p.IsConnected && p.Zone == ZoneId.MusicRoom);

    /// <summary>
    /// Sends people to their seats one after another, like an audience and not like a queue that has fallen over, and home
    /// again with a moment between them.
    /// </summary>
    public static void Step(GameState state, float dt)
    {
        const float between = 0.9f;
        state.Romance.Applause = Math.Max(0f, state.Romance.Applause - dt);
        var people = RomanceSystem.Candidates.Select(id => state.Npcs.First(n => n.Id == id)).ToList();
        var someoneIsComing = people.Any(n => n.WalkSeconds != 0f && SeatFor(state, n.Id) != null);
        var leaving = 0;
        foreach (var npc in people.Where(n => n.WalkSeconds == 0f))
        {
            var isInTheRow = npc.Zone == ZoneId.MusicRoom && MusicRoom.Seats.Any(s => (s.X, s.Y) == (npc.WorldX, npc.WorldY));
            if (SeatFor(state, npc.Id) != null)
            {
                if (isInTheRow || someoneIsComing) continue;
                NpcWalks.Leave(state, npc);
                someoneIsComing = true;
            }
            else if (isInTheRow)
            {
                NpcWalks.Leave(state, npc);
                npc.WalkSeconds = -between * leaving++ - 0.01f;
            }
        }
    }

    /// <summary>The last note has gone. Everybody who came is on their feet, and a little closer to the person they came for.</summary>
    internal static void Applaud(GameState state, List<SimSoundEvent>? events)
    {
        if (Audience(state).Count == 0) return;
        state.Romance.Applause = ApplauseSeconds;
        foreach (var player in state.Players.Where(p => p.IsConnected && p.Zone == ZoneId.MusicRoom))
            foreach (var id in state.Romance.Players[player.PlayerId].PartnerOrder) RomanceSystem.AddPoints(state, player.PlayerId, id, Points, events);
        foreach (var (id, cheer) in Cheers)
        {
            if (SeatFor(state, id) is not { } seat) continue;
            RpgSimulation.AddCallout(state, seat.Zone, seat.X, seat.Y - 0.7f - Audience(state).ToList().IndexOf(id) % 2 * 0.5f, cheer, "#FFB0CC");
            state.Callouts[^1].Duration = ApplauseSeconds - 1f;
        }
        (state.ToastMessage, state.ToastTimer) = ($"The front row is on its feet! +{Points} with everybody who came to cheer.", 5f);
    }
}
