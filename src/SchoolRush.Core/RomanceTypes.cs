namespace SchoolRush.Core;

public enum GiftTaste
{
    Disliked,
    Neutral,
    Liked,
    Loved
}

/// <summary>How well someone knows a player, which decides how they talk to them.</summary>
public enum Bond
{
    Stranger,
    Friend,
    /// <summary>Knows the new student is a grown detective.</summary>
    Confidant,
    Sweetheart,
    Partner
}

/// <summary>One player's history with one of the four grown-ups who can be courted.</summary>
public sealed class CandidateProgress
{
    /// <summary>0 to <see cref="RomanceSystem.MaxPoints"/>. The hearts follow from it.</summary>
    public int Points { get; set; }
    /// <summary>Whether they have been shown the badge. Until then a player is a student to them, and nothing can come of it.</summary>
    public bool BadgeRevealed { get; set; }
    /// <summary>The number of the day they last had a proper talk, or 0.</summary>
    public int LastChatDay { get; set; }
    public int LastGiftDay { get; set; }
    /// <summary>The week <see cref="GiftsThatWeek"/> counts for. A new week starts on Monday.</summary>
    public int GiftWeek { get; set; }
    public int GiftsThatWeek { get; set; }
    /// <summary>Everything they have been given, so the player knows what they think of it.</summary>
    public HashSet<string> TriedGifts { get; set; } = [];
    /// <summary>The heart events the two of them have had, by the hearts each one takes. See <see cref="RomanceEvents"/>.</summary>
    public HashSet<int> SeenEvents { get; set; } = [];
}

public sealed class PlayerRomanceState
{
    public Dictionary<NpcId, CandidateProgress> Candidates { get; set; } = RomanceSystem.Candidates.ToDictionary(id => id, _ => new CandidateProgress());
    /// <summary>Everyone this player is with, in the order they got together. There is room for all four.</summary>
    public List<NpcId> PartnerOrder { get; set; } = [];
}

/// <summary>Who each player is close to. Co-op players share a campaign but not their hearts.</summary>
public sealed class RomanceState
{
    public Dictionary<int, PlayerRomanceState> Players { get; set; } = RomanceSystem.PlayerIds.ToDictionary(id => id, _ => new PlayerRomanceState());
}

public enum RomanceAction
{
    Chat,
    GiveGift,
    Confess,
    StepBackToFriends
}

/// <summary>Something a player does with one of the candidates. A co-op guest sends it to the host, who checks it.</summary>
public sealed class RomanceRequest
{
    public RomanceAction Action { get; set; }
    public NpcId With { get; set; }
    public string? ItemId { get; set; }
}
