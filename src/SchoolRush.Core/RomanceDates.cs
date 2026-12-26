namespace SchoolRush.Core;

/// <param name="Name">What the date is called.</param>
/// <param name="Place">Where it is, for "meet me ...".</param>
/// <param name="From">The hour it can start from, up to but not including <paramref name="Until"/>.</param>
/// <param name="Meet">Where someone waits for the player to turn up.</param>
/// <param name="Host">Whose favourite place it is.</param>
public sealed record DateSpec(DateSpot Spot, SceneId Scene, string Name, string Place, int From, int Until, NpcPlacement Meet, NpcId Host)
{
    public int Stamina { get; init; }
    public int Calm { get; init; }
    public int CharmXp { get; init; }
    public int Readiness { get; init; }

    public string Hours => $"{From}:00-{Until}:00";
}

/// <summary>
/// Going out with somebody on campus: who can be asked and when, how they get there, and what a good hour does for two
/// people. They walk to the place themselves, and the date starts when the player comes and talks to them.
/// </summary>
public static class RomanceDates
{
    public const int HeartsNeeded = 4;
    public const int Points = 25;
    private const int LastMinute = 21 * 60 + 45;
    private const int Minutes = 45;

    public static readonly IReadOnlyList<DateSpec> Spots =
    [
        new(DateSpot.GardenStroll, SceneId.GardenStroll, "Garden Stroll", "in the School Garden", 7, 19, new(ZoneId.SchoolGarden, 14.2f, 6.6f, Direction.S), NpcId.Clara) { Stamina = 20, Calm = 8 },
        new(DateSpot.RooftopTea, SceneId.RooftopTea, "Rooftop Tea", "up on the Rooftop", 16, 19, new(ZoneId.Rooftop, 14.0f, 4.8f, Direction.S), NpcId.MrPembrook) { Stamina = 20, Calm = 10 },
        new(DateSpot.MusicDuet, SceneId.MusicDuet, "Music Room Duet", "in the Music Room", 8, 21, new(ZoneId.MusicRoom, 8.6f, 4.6f, Direction.S), NpcId.Julian) { CharmXp = 10, Readiness = 8 },
        new(DateSpot.WillowPicnic, SceneId.WillowPicnic, "Willow Picnic", "under the Courtyard willow", 8, 20, new(ZoneId.Courtyard, 16.4f, 6.2f, Direction.S), NpcId.MsMercer) { Stamina = 25, Calm = 6 }
    ];

    public static DateSpec Spec(DateSpot spot) => Spots.First(s => s.Spot == spot);

    public static DateSpec? SpecOf(SceneId scene) => Spots.FirstOrDefault(s => s.Scene == scene);

    public static bool DatedToday(GameState state, int playerId) => state.Romance.Players[playerId].LastDateDay == state.Clock.DayNumber;

    /// <summary>Whether going somewhere together comes up at all. Nobody on the staff takes a walk with somebody they think is sixteen.</summary>
    public static bool CanEverAsk(GameState state, int playerId, NpcId id) =>
        RomanceSystem.KnowsTheBadge(state, playerId, id) && RomanceSystem.Hearts(state, playerId, id) >= HeartsNeeded;

    /// <summary>Why someone can't go anywhere with this player for now, or null when they would love to.</summary>
    public static string? WhyNotNow(GameState state, int playerId, NpcId id)
    {
        if (StoryNeeds(state, id)) return "busy today";
        if (DatedToday(state, playerId)) return "again tomorrow";
        if (RomanceEvents.WaitsForTheShow(state)) return "after the recital";
        if (!RomanceSystem.IsPartner(state, playerId, id) && RomanceSystem.Of(state, playerId, id).DateWeek == state.Clock.Week) return "again on Monday";
        return state.Players.Any(p => p.PlayerId != playerId && PlanOf(state, p.PlayerId)?.With == id) ? "has plans today" : null;
    }

    /// <summary>Why a place can't be gone to for the rest of today, or null when it can.</summary>
    public static string? WhyNotThere(GameState state, int playerId, DateSpec spec) =>
        spec.Spot == DateSpot.RooftopTea && WillowCreekWorld.IsRoofTaken(state) ? "The roof is spoken for today, and not by anybody who brings a teapot."
        : !IsStillOn(state, spec) ? $"It's too late for that today. The {spec.Name} is on from {spec.From}:00 until {spec.Until}:00."
        : state.Players.FirstOrDefault(p => p.PlayerId != playerId && PlanOf(state, p.PlayerId)?.Spot == spec.Spot) is { } other ? $"{other.Name} is meeting somebody there today. Two's company."
        : null;

    private static bool IsStillOn(GameState state, DateSpec spec) =>
        state.Clock.Hour < spec.Until && !(spec.Spot == DateSpot.RooftopTea && WillowCreekWorld.IsRoofTaken(state));

    private static bool IsOpen(GameState state, DateSpec spec) => state.Clock.Hour >= spec.From && IsStillOn(state, spec);

    /// <summary>The date a player has agreed on for today and not been on yet.</summary>
    public static DatePlan? PlanOf(GameState state, int playerId) =>
        state.Romance.Players[playerId].Plan is { } plan && plan.Day == state.Clock.DayNumber && !DatedToday(state, playerId) && IsStillOn(state, Spec(plan.Spot)) ? plan : null;

    /// <summary>Where someone waits for a player who has asked them out, or null for anyone with nowhere to be. The story comes first.</summary>
    public static NpcPlacement? WaitsAt(GameState state, NpcId id)
    {
        if (!RomanceSystem.IsCandidate(id) || StoryNeeds(state, id)) return null;
        foreach (var player in state.Players)
            if (player.IsConnected && PlanOf(state, player.PlayerId) is { } plan && plan.With == id && IsOpen(state, Spec(plan.Spot))) return Spec(plan.Spot).Meet;
        return null;
    }

    private static bool StoryNeeds(GameState state, NpcId id) => id == NpcId.MsMercer && StoryPlan.IsWaitingToTalk(state, id);

    /// <summary>Asks someone to go somewhere. Those who are already there go at once, and everyone else walks over.</summary>
    public static bool AskOut(GameState state, int playerId, NpcState npc, DateSpot spot)
    {
        var spec = Spec(spot);
        if (!CanEverAsk(state, playerId, npc.Id) || WhyNotNow(state, playerId, npc.Id) != null || WhyNotThere(state, playerId, spec) != null) return false;
        var before = PlanOf(state, playerId);
        state.Romance.Players[playerId].Plan = new DatePlan { With = npc.Id, Spot = spot, Day = state.Clock.DayNumber };
        if (before != null && before.With != npc.Id) NpcWalks.Leave(state.Npcs.First(n => n.Id == before.With));
        if (StartIfHere(state, playerId, npc)) return true;

        NpcWalks.Leave(npc);
        RomanceTalk.Say(state, playerId, npc, [DateTalk.SeeYouThere(npc.Id)]);
        var when = state.Clock.Hour < spec.From ? $" from {spec.From}:00" : "";
        (state.ToastMessage, state.ToastTimer) = ($"Meet {npc.Name} {spec.Place}{when}.", 6f);
        return true;
    }

    /// <summary>Starts the date if this is who the player is meeting, and where.</summary>
    public static bool StartIfHere(GameState state, int playerId, NpcState npc)
    {
        if (RomanceEvents.WaitsForTheShow(state) || PlanOf(state, playerId) is not { } plan || plan.With != npc.Id || !IsOpen(state, Spec(plan.Spot)) || npc.Zone != Spec(plan.Spot).Meet.Zone) return false;
        Start(state, playerId, npc.Id, plan.Spot);
        return true;
    }

    public static void Start(GameState state, int playerId, NpcId id, DateSpot spot)
    {
        state.Romance.Players[playerId].Plan = null;
        SceneDirector.Start(state, Spec(spot).Scene, playerId);
        state.Scene!.With = id;
    }

    /// <summary>
    /// Takes up a date from a save again, from the start and with the same person. One that the co-op partner was on ends
    /// here, because they are not in the save.
    /// </summary>
    public static bool Resume(GameState state, SceneState saved)
    {
        if (SpecOf(saved.Id) is not { } spec) return false;
        if (saved.LeaderId != 0)
        {
            state.Scene = null;
            RpgSimulation.RefreshNpcSchedules(state);
        }
        else Start(state, 0, saved.With ?? spec.Host, spec.Spot);
        return true;
    }

    /// <summary>Who the date on screen is with. A date that nobody picked a guest for is with whoever's favourite place it is.</summary>
    public static NpcId? Guest(GameState state) =>
        state.Scene is { } scene ? scene.With ?? SpecOf(scene.Id)?.Host : null;

    /// <summary>What an hour together does: hearts, a rest, and a quieter mind. It counts once, however often the scene is started.</summary>
    internal static void Reward(SceneStage stage)
    {
        var (state, spec, id, player) = (stage.State, SpecOf(stage.Scene.Id)!, Guest(stage.State)!.Value, stage.Leader);
        if (DatedToday(state, player.PlayerId)) return;
        var progress = RomanceSystem.Of(state, player.PlayerId, id);
        state.Romance.Players[player.PlayerId].LastDateDay = progress.LastDateDay = state.Clock.DayNumber;
        progress.DateWeek = state.Clock.Week;
        progress.Dates[spec.Spot] = progress.Dates.GetValueOrDefault(spec.Spot) + 1;

        RomanceSystem.AddPoints(state, player.PlayerId, id, Points, stage.Events);
        player.Stamina = Math.Min(player.MaxStamina, player.Stamina + spec.Stamina);
        SkillSystem.AwardXp(state, SkillId.Charm, spec.CharmXp, stage.Events);
        state.Music.Readiness = Math.Min(100f, state.Music.Readiness + spec.Readiness);
        if (state.Suspicion > 0f && spec.Calm > 0) stage.LowerSuspicion(spec.Calm);

        var guest = stage.Actor(SceneCast.KeyOf(state, id));
        stage.Callout(guest.X, guest.Y - 1.1f, $"+{Points} with {guest.Name}", "#FFB0CC");
        if (spec.Stamina > 0) stage.Callout(player.WorldX, player.WorldY - 1.2f, $"+{spec.Stamina} Stamina", "#7FD87E");
        if (spec.CharmXp > 0) stage.Callout(player.WorldX, player.WorldY - 1.2f, $"+{spec.CharmXp} Charm, +{spec.Readiness} Readiness", "#F6D476");
        for (var i = 0; i < 3; i++) stage.Effect(SceneEffectKind.Heart, (guest.X + player.WorldX) * 0.5f - 0.5f + i * 0.5f, guest.Y - 1.5f - i % 2 * 0.35f, 1.2f + i * 0.2f);
    }

    /// <summary>An hour goes by. Nobody is kept out past curfew by somebody who likes them.</summary>
    internal static void PassTheTime(GameState state) =>
        state.Clock.MinuteOfDay = Math.Max(state.Clock.MinuteOfDay, Math.Min(LastMinute, state.Clock.MinuteOfDay + Minutes));

    private static readonly IReadOnlyList<ZoneProp> TeaTable =
    [
        SetOut("date_tea_crate", PropKind.TeaCrate, 13, 4),
        SetOut("date_stool_left", PropKind.CampStool, 12, 4),
        SetOut("date_stool_right", PropKind.CampStool, 14, 4)
    ];

    private static readonly IReadOnlyList<ZoneProp> Picnic =
    [
        SetOut("date_blanket", PropKind.PicnicBlanket, 17, 5),
        SetOut("date_basket", PropKind.PicnicBasket, 18, 5),
        SetOut("date_cushion_left", PropKind.GoldCushion, 17, 5),
        SetOut("date_cushion_right", PropKind.SageCushion, 19, 5)
    ];

    private static ZoneProp SetOut(string id, PropKind kind, int x, int y) => new() { Id = id, Kind = kind, TileX = x, TileY = y, Interactive = false };

    /// <summary>What is standing out for the date that is on, and gone again after it.</summary>
    public static IReadOnlyList<ZoneProp> SetOutIn(ZoneId zone, GameState state) => state.Scene is not { TableIsSet: true } scene ? [] : (scene.Id, zone) switch
    {
        (SceneId.RooftopTea, ZoneId.Rooftop) => TeaTable,
        (SceneId.WillowPicnic, ZoneId.Courtyard) => Picnic,
        _ => []
    };
}
