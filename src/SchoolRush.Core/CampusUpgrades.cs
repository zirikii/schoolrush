namespace SchoolRush.Core;

public enum CampusUpgradeKind
{
    GardenBeds,
    AnimalPen,
    MusicRoom,
    HallwayPlanters
}

public sealed class CampusState
{
    /// <summary>The tier of each part of the campus that isn't on its first any more.</summary>
    public Dictionary<CampusUpgradeKind, int> Tiers { get; set; } = [];
    public int HarvestsDonated { get; set; }
}

/// <param name="Cost">What it costs, or null when money can't buy it.</param>
/// <param name="Earned">When it comes free, or null when it never does.</param>
public sealed record CampusUpgradeSpec(CampusUpgradeKind Kind, int Tier, string Label, int? Cost, Func<GameState, bool>? Earned = null);

/// <summary>Asks for the next tier of one part of the campus.</summary>
public sealed class CampusRequest
{
    public CampusUpgradeKind Upgrade { get; set; }
}

/// <summary>
/// Everything about the campus that gets better in steps. A <see cref="ZoneProp"/> with an <see cref="PropTiers"/> only
/// stands on its map at those tiers, so an upgrade changes what people see and what they bump into at the same moment.
/// </summary>
public static class CampusUpgrades
{
    public const int HarvestsForPlanters = 3;

    public static readonly IReadOnlyList<CampusUpgradeSpec> All =
    [
        new(CampusUpgradeKind.GardenBeds, 2, "Third Bed & Brass Pump", 140),
        new(CampusUpgradeKind.GardenBeds, 3, "School Greenhouse", 260),
        new(CampusUpgradeKind.AnimalPen, 2, "Painted Barn Coop", 150),
        new(CampusUpgradeKind.AnimalPen, 3, "Willow Pavilion Pen", 280),
        new(CampusUpgradeKind.MusicRoom, 2, "Cedar Panels & Piano", 130, s => MusicSystem.BestMedal(s) >= RecitalMedal.Silver),
        new(CampusUpgradeKind.MusicRoom, 3, "Velvet Stage & Full Band", 240, s => MusicSystem.BestMedal(s) >= RecitalMedal.Gold),
        new(CampusUpgradeKind.HallwayPlanters, 2, "Seasonal Hallway Planters", null, s => s.Campus.HarvestsDonated >= HarvestsForPlanters)
    ];

    public static int TierOf(GameState state, CampusUpgradeKind kind) => Math.Clamp(state.Campus.Tiers.GetValueOrDefault(kind, 1), 1, TopTier(kind));

    public static int TopTier(CampusUpgradeKind kind) => All.Where(u => u.Kind == kind).Max(u => u.Tier);

    /// <summary>The next step for one part of the campus, or null when it is as good as it gets.</summary>
    public static CampusUpgradeSpec? Next(GameState state, CampusUpgradeKind kind) => All.FirstOrDefault(u => u.Kind == kind && u.Tier == TierOf(state, kind) + 1);

    /// <summary>What the next step costs this campaign: nothing once it is earned, or null when it can't be had yet.</summary>
    public static int? PriceOf(GameState state, CampusUpgradeSpec upgrade) => upgrade.Earned?.Invoke(state) == true ? 0 : upgrade.Cost;

    /// <summary>Pays for the next tier and builds it, and returns whether that happened.</summary>
    public static bool Upgrade(GameState state, CampusUpgradeKind kind, List<SimSoundEvent>? events = null)
    {
        if (Next(state, kind) is not { } next || PriceOf(state, next) is not { } price || state.Money < price) return false;
        state.Money -= price;
        SetTier(state, kind, next.Tier);
        events?.Add(SimSoundEvent.SkillUp);
        return true;
    }

    /// <summary>Builds one part of the campus to a tier, and moves anyone standing where something new goes up.</summary>
    public static void SetTier(GameState state, CampusUpgradeKind kind, int tier)
    {
        state.Campus.Tiers[kind] = Math.Clamp(tier, 1, TopTier(kind));
        // Something that works by itself is switched on the day it is fitted.
        if (kind == CampusUpgradeKind.GardenBeds) GardenSystem.RunDripHoses(state);
        if (kind == CampusUpgradeKind.AnimalPen) AnimalSystem.RunAutoFeeder(state);
        RpgSimulation.FreeBlockedPlayers(state);
    }

    public static bool Apply(GameState state, CampusRequest request, List<SimSoundEvent>? events = null) =>
        state.Scene == null && Enum.IsDefined(request.Upgrade) && Upgrade(state, request.Upgrade, events);

    public static void Repair(GameState state)
    {
        var campus = state.Campus ??= new CampusState();
        campus.Tiers ??= [];
        foreach (var kind in campus.Tiers.Keys.ToList()) campus.Tiers[kind] = TierOf(state, kind);
        campus.HarvestsDonated = Math.Max(0, campus.HarvestsDonated);
    }
}

/// <summary>The tiers of an upgrade that a prop stands there for.</summary>
public readonly record struct PropTiers(CampusUpgradeKind Upgrade, int From, int To = int.MaxValue)
{
    public bool Includes(GameState state) => CampusUpgrades.TierOf(state, Upgrade) is var tier && tier >= From && tier <= To;

    /// <summary>Whether both props could ever stand on the map together.</summary>
    public bool CanMeet(PropTiers other) => Upgrade != other.Upgrade || From <= other.To && other.From <= To;
}

/// <summary>The one place where the garden, the pen, the band, the grades and the campus join the rest of the game.</summary>
public static class CozyLife
{
    /// <summary>Every way into a new morning runs this: a night's sleep, passing out, or a blown cover.</summary>
    public static void StartNewDay(GameState state)
    {
        GardenSystem.StartNewDay(state);
        AnimalSystem.StartNewDay(state);
        MusicSystem.StartNewDay(state);
        AcademicRecordSystem.StartNewDay(state);
        MorningHelp.StartNewDay(state);
    }

    /// <summary>Makes what came out of a save whole again, whatever was missing from it.</summary>
    public static void Repair(GameState state)
    {
        CampusUpgrades.Repair(state);
        GardenSystem.Repair(state);
        AnimalSystem.Repair(state);
        MusicSystem.Repair(state);
        AcademicRecordSystem.Repair(state);
        RomanceSystem.Repair(state);
    }

    /// <summary>Hands over what has been earned since the last look: new things for the dorm, and a report card to read.</summary>
    public static void Step(GameState state, List<SimSoundEvent> events)
    {
        if (state.Scene != null || state.Combat is { Active: true }) return;
        DormCustomization.UnlockEarnedDecor(state, events);
        AcademicRecordSystem.HandOutReportCards(state, events);
    }

    /// <summary>Uses a prop that belongs to the garden, the band, the grades or the campus, and returns whether it is one.</summary>
    internal static bool Interact(GameState state, PlayerState player, ZoneProp prop, List<SimSoundEvent> events) =>
        GardenSystem.Interact(state, player, prop, events) || MusicSystem.Interact(state, player, prop, events) || HallwayFittings.Interact(state, player, prop, events)
        || DormKeepsakes.Interact(state, player, prop, events);

    /// <summary>Runs a player's garden, music, grades, campus or romance request on the game that decides, which in co-op is the host's.</summary>
    /// <returns>Whether the message was one of these.</returns>
    public static bool Apply(GameState state, int playerId, NetMessage message, List<SimSoundEvent>? events = null)
    {
        switch (message)
        {
            case { Type: NetMessage.GardenType, Garden: { } garden }:
                GardenSystem.Apply(state, playerId, garden, events);
                return true;
            case { Type: NetMessage.MusicType, Music: { } music }:
                MusicSystem.Apply(state, playerId, music, events);
                return true;
            case { Type: NetMessage.CampusType, Campus: { } campus }:
                CampusUpgrades.Apply(state, campus, events);
                return true;
            case { Type: NetMessage.GradesType, Grades: { } grades }:
                AcademicRecordSystem.Apply(state, playerId, grades, events);
                return true;
            case { Type: NetMessage.RomanceType, Romance: { } romance }:
                RomanceSystem.Apply(state, playerId, romance, events);
                return true;
            default:
                return false;
        }
    }
}
