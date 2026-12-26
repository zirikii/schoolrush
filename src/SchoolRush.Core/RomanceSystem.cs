namespace SchoolRush.Core;

/// <summary>
/// Hearts from 0 to 10 with the four grown-ups at Willow Creek. Two gates keep it honest: nobody warms to a player past
/// 5 hearts before they have seen the badge, and nobody goes past 8 before they have been asked. Hearts never fade, and
/// being with one of them takes nothing away from the others.
/// </summary>
public static class RomanceSystem
{
    public static readonly IReadOnlyList<NpcId> Candidates = [NpcId.MsMercer, NpcId.MrPembrook, NpcId.Clara, NpcId.Julian];
    public static readonly IReadOnlyList<int> PlayerIds = [0, 1];

    public const int MaxHearts = 10;
    public const int BadgeHearts = 5;
    public const int ConfessionHearts = 8;
    public const int MaxPoints = ConfessionPoints + (MaxHearts - ConfessionHearts) * PartnerPointsPerHeart;

    public const int ChatPoints = 10;
    public const int GiftsPerWeek = 2;
    public const string ConfessionItemId = "willow_blossom_pin";
    public const string ConfessionItemLabel = "Willow Pressed-Blossom Pin";

    private const int BadgePoints = BadgeHearts * SchoolLifeSystems.PointsPerHeart;
    private const int ConfessionPoints = BadgePoints + (ConfessionHearts - BadgeHearts) * CourtingPointsPerHeart;
    private const int CourtingPointsPerHeart = 30;
    private const int PartnerPointsPerHeart = 35;
    private const int SweetheartHearts = 6;

    public static bool IsCandidate(NpcId id) => Candidates.Contains(id);

    public static CandidateProgress Of(GameState state, int playerId, NpcId id) => state.Romance.Players[playerId].Candidates[id];

    public static int HeartsFor(int points) =>
        points <= BadgePoints ? points / SchoolLifeSystems.PointsPerHeart
        : points <= ConfessionPoints ? BadgeHearts + (points - BadgePoints) / CourtingPointsPerHeart
        : ConfessionHearts + (points - ConfessionPoints) / PartnerPointsPerHeart;

    public static int PointsFor(int hearts) =>
        hearts <= BadgeHearts ? hearts * SchoolLifeSystems.PointsPerHeart
        : hearts <= ConfessionHearts ? BadgePoints + (hearts - BadgeHearts) * CourtingPointsPerHeart
        : ConfessionPoints + (hearts - ConfessionHearts) * PartnerPointsPerHeart;

    public static int Hearts(GameState state, int playerId, NpcId id) => HeartsFor(Of(state, playerId, id).Points);

    public static bool IsPartner(GameState state, int playerId, NpcId id) => state.Romance.Players[playerId].PartnerOrder.Contains(id);

    /// <summary>Whether they know what the player does for a living. Ms. Mercer may have been told in the story.</summary>
    public static bool KnowsTheBadge(GameState state, int playerId, NpcId id) =>
        Of(state, playerId, id).BadgeRevealed || id == NpcId.MsMercer && state.WorldFlags.Contains(SceneLibrary.MercerTruthFlag);

    /// <summary>As far as this can go until the player shows the badge, or asks.</summary>
    public static int PointCap(GameState state, int playerId, NpcId id) =>
        !KnowsTheBadge(state, playerId, id) ? BadgePoints
        : !IsPartner(state, playerId, id) ? ConfessionPoints
        : MaxPoints;

    public static bool IsWaitingForBadge(GameState state, int playerId, NpcId id) =>
        !KnowsTheBadge(state, playerId, id) && Of(state, playerId, id).Points >= BadgePoints;

    public static bool IsReadyToConfess(GameState state, int playerId, NpcId id) =>
        KnowsTheBadge(state, playerId, id) && !IsPartner(state, playerId, id) && Of(state, playerId, id).Points >= ConfessionPoints;

    public static Bond BondWith(GameState state, int playerId, NpcId id) =>
        IsPartner(state, playerId, id) ? Bond.Partner
        : !KnowsTheBadge(state, playerId, id) ? Hearts(state, playerId, id) >= 2 ? Bond.Friend : Bond.Stranger
        : Hearts(state, playerId, id) >= SweetheartHearts ? Bond.Sweetheart
        : Bond.Confidant;

    /// <summary>What the cast page says about where the two of them stand, or null when there is nothing to say yet.</summary>
    public static string? Standing(GameState state, int playerId, NpcId id) =>
        IsWaitingForBadge(state, playerId, id) ? "Wonders who you really are"
        : RomanceEvents.Next(state, playerId, id) != null ? "Has something to show you"
        : IsPartner(state, playerId, id) ? "The two of you are together"
        : IsReadyToConfess(state, playerId, id) ? "Waiting for somebody to say it"
        : null;

    public static int GiftsThisWeek(GameState state, int playerId, NpcId id) =>
        Of(state, playerId, id) is var progress && progress.GiftWeek == state.Clock.Week ? progress.GiftsThatWeek : 0;

    public static bool GaveGiftToday(GameState state, int playerId, NpcId id) => Of(state, playerId, id).LastGiftDay == state.Clock.DayNumber;

    public static bool CanGiveGift(GameState state, int playerId, NpcId id) =>
        !GaveGiftToday(state, playerId, id) && GiftsThisWeek(state, playerId, id) < GiftsPerWeek;

    /// <summary>Does what a player asked for, if they are there to do it, and returns whether anything happened.</summary>
    public static bool Apply(GameState state, int playerId, RomanceRequest request, List<SimSoundEvent>? events = null)
    {
        if (state.Scene != null || !IsCandidate(request.With) || state.Players.FirstOrDefault(p => p.PlayerId == playerId) is not { } player) return false;
        if (CombatSystem.IsInActiveCombat(state, playerId) || SchoolLifeSystems.HasActiveSession(state, playerId)) return false;
        if (request.Action == RomanceAction.PlanMornings)
        {
            if (!MorningHelp.CanChoose(state, playerId, request.With)) return false;
            MorningHelp.TogglePin(state, playerId, request.With);
            return true;
        }
        var npc = state.Npcs.First(n => n.Id == request.With);
        if (npc.Zone != player.Zone || CombatSystem.Hypot(npc.WorldX - player.WorldX, npc.WorldY - player.WorldY) > NpcWalks.TalkingDistance) return false;
        switch (request.Action)
        {
            case RomanceAction.Chat:
                var hasNews = npc.Id == NpcId.MsMercer && AcademicRecordSystem.HasNewsFromMercer(state, Of(state, playerId, npc.Id).LastChatDay);
                Chat(state, playerId, request.With, events);
                if (hasNews) RomanceTalk.Say(state, playerId, npc, AcademicRecordSystem.ProudOfYou(state, playerId));
                else RomanceTalk.SayChat(state, playerId, npc);
                return true;
            case RomanceAction.GiveGift when request.ItemId is { } item && GiveGift(state, playerId, request.With, item, events) is { } taste:
                RomanceTalk.SayThanks(state, playerId, npc, item, taste);
                return true;
            case RomanceAction.Confess:
                // The answer is settled before the scene that shows it, so nothing can take the pin and not the promise.
                if (RomanceEvents.WaitsForTheShow(state) || !Confess(state, playerId, request.With, events)) return false;
                RomanceEvents.Play(state, playerId, RomanceEvents.For(request.With, ConfessionHearts));
                return true;
            case RomanceAction.StepBackToFriends:
                if (!StepBackToFriends(state, playerId, request.With)) return false;
                RomanceTalk.SayStillFriends(state, playerId, npc);
                return true;
            case RomanceAction.AskOut when request.Spot is { } spot && Enum.IsDefined(spot):
                return RomanceDates.AskOut(state, playerId, npc, spot);
            case RomanceAction.PinHelper when IsPartner(state, playerId, request.With):
                RomanceTalk.Say(state, playerId, npc, [RomanceCatalog.AboutMornings(npc.Id, MorningHelp.TogglePin(state, playerId, npc.Id))]);
                return true;
            case RomanceAction.WalkTheRound when npc.Id == NpcId.MrPembrook:
                return CurfewWalk.Begin(state, playerId);
            default:
                return false;
        }
    }

    /// <summary>The first talk of a day brings two people a little closer. Returns whether this was it.</summary>
    public static bool Chat(GameState state, int playerId, NpcId id, List<SimSoundEvent>? events = null)
    {
        if (id is NpcId.MsMercer or NpcId.Julian && IsPartner(state, playerId, id)) MorningHelp.VouchFor(state, playerId);
        var progress = Of(state, playerId, id);
        if (progress.LastChatDay == state.Clock.DayNumber) return false;
        progress.LastChatDay = state.Clock.DayNumber;
        AddPoints(state, playerId, id, ChatPoints, events);
        return true;
    }

    /// <summary>Hands over one of an item, and returns what they thought of it, or null when they can't be given it now.</summary>
    public static GiftTaste? GiveGift(GameState state, int playerId, NpcId id, string itemId, List<SimSoundEvent>? events = null)
    {
        if (!CanGiveGift(state, playerId, id) || !RomanceCatalog.IsGift(itemId) || !SchoolLifeSystems.TakeInventoryItem(state, itemId)) return null;
        var progress = Of(state, playerId, id);
        progress.GiftsThatWeek = GiftsThisWeek(state, playerId, id) + 1;
        (progress.GiftWeek, progress.LastGiftDay) = (state.Clock.Week, state.Clock.DayNumber);
        progress.TriedGifts.Add(itemId);

        var taste = RomanceCatalog.TasteOf(id, itemId);
        AddPoints(state, playerId, id, RomanceCatalog.PointsFor(taste), events);
        events?.Add(SimSoundEvent.Interact);
        return taste;
    }

    /// <summary>Asks someone to be together, with a pin that is theirs to keep. Whoever the player is already with stays with them.</summary>
    public static bool Confess(GameState state, int playerId, NpcId id, List<SimSoundEvent>? events = null)
    {
        if (!IsReadyToConfess(state, playerId, id) || !SchoolLifeSystems.TakeInventoryItem(state, ConfessionItemId)) return false;
        state.Romance.Players[playerId].PartnerOrder.Add(id);
        RomanceEvents.MarkSeenUpTo(Of(state, playerId, id), ConfessionHearts);
        events?.Add(SimSoundEvent.RomanceHeart);
        return true;
    }

    /// <summary>Goes back to being close friends with one partner, on good terms. Nobody else is affected.</summary>
    public static bool StepBackToFriends(GameState state, int playerId, NpcId id)
    {
        if (!state.Romance.Players[playerId].PartnerOrder.Remove(id)) return false;
        if (state.Romance.Players[playerId].PinnedMorningHelper == id) state.Romance.Players[playerId].PinnedMorningHelper = null;
        Of(state, playerId, id).Points = ConfessionPoints;
        MirrorFriendship(state, id);
        return true;
    }

    /// <summary>Something both players were there for brings each of them closer. Returns the most hearts anyone gained.</summary>
    internal static int AddPointsForEveryone(GameState state, NpcId id, int points, List<SimSoundEvent>? events) =>
        state.Players.Select(p => AddPoints(state, p.PlayerId, id, points, events)).DefaultIfEmpty().Max();

    /// <summary>Adds points up to the next gate, and returns the hearts gained.</summary>
    public static int AddPoints(GameState state, int playerId, NpcId id, int points, List<SimSoundEvent>? events)
    {
        var progress = Of(state, playerId, id);
        var before = HeartsFor(progress.Points);
        progress.Points = Math.Clamp(progress.Points + points, progress.Points, Math.Max(progress.Points, PointCap(state, playerId, id)));
        MirrorFriendship(state, id);
        var gained = HeartsFor(progress.Points) - before;
        if (gained <= 0) return 0;
        var name = state.Npcs.First(n => n.Id == id).Name;
        var who = state.Players.Count > 1 ? $"{state.GetPlayer(playerId).Name} and {name}" : name;
        var present = DormKeepsakes.HandOver(state, playerId, id) ? " +Keepsake" : "";
        (state.ToastMessage, state.ToastTimer) = ($"{who}: {before + gained} of {MaxHearts} hearts!{present}", 4f);
        events?.Add(SimSoundEvent.RomanceHeart);
        return gained;
    }

    /// <summary>Everything that asks how friendly someone is, such as their perk, goes by whoever knows them best.</summary>
    private static void MirrorFriendship(GameState state, NpcId id)
    {
        if (state.Npcs.FirstOrDefault(n => n.Id == id) is not { } npc) return;
        npc.FriendshipPoints = Math.Min(BadgePoints, state.Players.Select(p => Of(state, p.PlayerId, id).Points).DefaultIfEmpty().Max());
        npc.FriendshipHearts = npc.FriendshipPoints / SchoolLifeSystems.PointsPerHeart;
    }

    /// <summary>Puts someone at a number of hearts for a playtest, with the badge and the promise that go with it.</summary>
    public static void SetHearts(GameState state, int playerId, NpcId id, int hearts)
    {
        hearts = Math.Clamp(hearts, 0, MaxHearts);
        if (hearts > BadgeHearts) Of(state, playerId, id).BadgeRevealed = true;
        if (hearts > ConfessionHearts) SetPartner(state, playerId, id, true);
        else if (hearts < ConfessionHearts) state.Romance.Players[playerId].PartnerOrder.Remove(id);
        var progress = Of(state, playerId, id);
        progress.Points = PointsFor(hearts);
        // Whatever these hearts unlock is still to come, and everything before it has happened.
        progress.SeenEvents.Clear();
        RomanceEvents.MarkSeenUpTo(progress, hearts - 1);
        DormKeepsakes.HandOver(state, playerId, id);
        MirrorFriendship(state, id);
    }

    /// <summary>Shows or takes back the badge for a playtest. Without it nobody is past the first gate.</summary>
    public static void SetBadge(GameState state, int playerId, NpcId id, bool shown)
    {
        var progress = Of(state, playerId, id);
        progress.BadgeRevealed = shown;
        if (shown) RomanceEvents.MarkSeenUpTo(progress, BadgeHearts);
        else progress.SeenEvents.RemoveWhere(hearts => hearts >= BadgeHearts);
        if (!KnowsTheBadge(state, playerId, id)) SetHearts(state, playerId, id, Math.Min(BadgeHearts, Hearts(state, playerId, id)));
    }

    public static void SetPartner(GameState state, int playerId, NpcId id, bool together)
    {
        if (!together)
        {
            StepBackToFriends(state, playerId, id);
            return;
        }
        if (IsPartner(state, playerId, id)) return;
        var progress = Of(state, playerId, id);
        (progress.BadgeRevealed, progress.Points) = (true, Math.Max(ConfessionPoints, progress.Points));
        RomanceEvents.MarkSeenUpTo(progress, ConfessionHearts);
        state.Romance.Players[playerId].PartnerOrder.Add(id);
        MirrorFriendship(state, id);
    }

    /// <summary>
    /// Fills in whatever a save lacks. Someone who was already a friend before there was any of this starts from that
    /// friendship, for both players.
    /// </summary>
    public static void Repair(GameState state)
    {
        var romance = state.Romance ??= new RomanceState();
        romance.Players ??= [];
        foreach (var playerId in PlayerIds)
        {
            if (!romance.Players.TryGetValue(playerId, out var player) || player == null) romance.Players[playerId] = player = new PlayerRomanceState { Candidates = [] };
            player.Candidates ??= [];
            player.PartnerOrder = [.. (player.PartnerOrder ?? []).Where(IsCandidate).Distinct()];
            foreach (var id in Candidates)
            {
                if (!player.Candidates.TryGetValue(id, out var progress) || progress == null) player.Candidates[id] = progress = FromFriendship(state, id);
                progress.Dates = (progress.Dates ?? []).Where(d => Enum.IsDefined(d.Key) && d.Value > 0).ToDictionary();
                progress.TriedGifts = [.. (progress.TriedGifts ?? []).Where(RomanceCatalog.IsGift)];
                progress.GiftsThatWeek = Math.Clamp(progress.GiftsThatWeek, 0, GiftsPerWeek);
                if (player.PartnerOrder.Contains(id)) progress.BadgeRevealed = true;
                progress.SeenEvents = [.. (progress.SeenEvents ?? []).Where(RomanceEvents.Hearts.Contains)];
                // Version 5 saves from before the heart events may be past some of them already.
                if (progress.BadgeRevealed) RomanceEvents.MarkSeenUpTo(progress, player.PartnerOrder.Contains(id) ? ConfessionHearts : BadgeHearts);
                var least = player.PartnerOrder.Contains(id) ? ConfessionPoints : 0;
                progress.Points = Math.Clamp(progress.Points, least, PointCap(state, playerId, id));
                DormKeepsakes.HandOver(state, playerId, id);
            }
            if (player.Plan is { } plan && !(IsCandidate(plan.With) && Enum.IsDefined(plan.Spot))) player.Plan = null;
            if (player.PinnedMorningHelper is { } pinned && !player.PartnerOrder.Contains(pinned)) player.PinnedMorningHelper = null;
            if (player.Visit is { } visit && !player.PartnerOrder.Contains(visit.Helper)) player.Visit = null;
            player.NextHelper = Math.Max(0, player.NextHelper);
        }
        foreach (var id in Candidates) MirrorFriendship(state, id);
    }

    private static CandidateProgress FromFriendship(GameState state, NpcId id)
    {
        if (state.Npcs.FirstOrDefault(n => n.Id == id) is not { } npc) return new CandidateProgress();
        return new CandidateProgress
        {
            Points = Math.Max(npc.FriendshipPoints, npc.FriendshipHearts * SchoolLifeSystems.PointsPerHeart),
            LastChatDay = npc.TalkedToday ? state.Clock.DayNumber : 0,
            LastGiftDay = state.SchoolLife.GiftedToday.Contains(id) ? state.Clock.DayNumber : 0
        };
    }
}
