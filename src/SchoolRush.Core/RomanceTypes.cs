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
    /// <summary>The number of the day of their last date, or 0.</summary>
    public int LastDateDay { get; set; }
    /// <summary>The week they last went on a date, or 0.</summary>
    public int DateWeek { get; set; }
    /// <summary>How often the two of them have been to each place, so it has something new to say the next time.</summary>
    public Dictionary<DateSpot, int> Dates { get; set; } = [];
}

/// <summary>The four places on campus made for two.</summary>
public enum DateSpot
{
    GardenStroll,
    RooftopTea,
    MusicDuet,
    WillowPicnic
}

/// <summary>A date somebody has said yes to and is on their way to. It is only good for the day it was made.</summary>
public sealed class DatePlan
{
    public NpcId With { get; set; }
    public DateSpot Spot { get; set; }
    public int Day { get; set; }
}

/// <summary>A partner who called before the player was up. What they did is found when the player is next at home.</summary>
public sealed class MorningVisit
{
    public NpcId Helper { get; set; }
    public int Day { get; set; }
}

public sealed class PlayerRomanceState
{
    public Dictionary<NpcId, CandidateProgress> Candidates { get; set; } = RomanceSystem.Candidates.ToDictionary(id => id, _ => new CandidateProgress());
    /// <summary>Everyone this player is with, in the order they got together. There is room for all four.</summary>
    public List<NpcId> PartnerOrder { get; set; } = [];
    public DatePlan? Plan { get; set; }
    /// <summary>The number of the day of the last date with anybody, or 0.</summary>
    public int LastDateDay { get; set; }
    /// <summary>The partner who always gets the morning visit, or null when they take turns.</summary>
    public NpcId? PinnedMorningHelper { get; set; }
    /// <summary>Whose turn it is in <see cref="PartnerOrder"/>, counting on past the end.</summary>
    public int NextHelper { get; set; }
    public MorningVisit? Visit { get; set; }
}

/// <summary>Who each player is close to. Co-op players share a campaign but not their hearts.</summary>
public sealed class RomanceState
{
    public Dictionary<int, PlayerRomanceState> Players { get; set; } = RomanceSystem.PlayerIds.ToDictionary(id => id, _ => new PlayerRomanceState());
    /// <summary>The number of the day Ms. Mercer or Julian last vouched for the players, or 0. One alibi a day is all the staff room believes.</summary>
    public int AlibiDay { get; set; }
    /// <summary>The number of the day Julian last tuned the instruments, or 0.</summary>
    public int TunedDay { get; set; }
}

public enum RomanceAction
{
    Chat,
    GiveGift,
    Confess,
    StepBackToFriends,
    AskOut,
    /// <summary>Makes someone the one who calls in the morning, or goes back to taking turns.</summary>
    PinHelper,
    /// <summary>Goes round with Mr. Pembrook after curfew.</summary>
    WalkTheRound,
    /// <summary>The same choice as <see cref="PinHelper"/>, written down in the planner instead of said to somebody's face.</summary>
    PlanMornings
}

/// <summary>Something a player does with one of the candidates. A co-op guest sends it to the host, who checks it.</summary>
public sealed class RomanceRequest
{
    public RomanceAction Action { get; set; }
    public NpcId With { get; set; }
    public string? ItemId { get; set; }
    public DateSpot? Spot { get; set; }
}
