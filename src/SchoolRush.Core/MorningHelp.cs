namespace SchoolRush.Core;

/// <summary>
/// Partners who call before the player is up. There is one visit a morning at the most, however many of them there are:
/// more partners only make it likelier. They take turns, unless the player has asked one of them in particular.
/// </summary>
public static class MorningHelp
{
    public const int AlibiCalm = 10;
    public const int StudySheetKnowledge = 15;
    public const float TeaStamina = 25f;
    public const int PlotsWatered = 6;
    public const float TunedMastery = 1.2f;

    /// <summary>How likely a visit is, in percent: 35 with one partner, up to 80 with all four.</summary>
    public static int ChanceFor(int partners) => partners <= 0 ? 0 : 20 + 15 * Math.Min(partners, RomanceSystem.Candidates.Count);

    /// <summary>
    /// Settles whether anybody calls this morning. The day decides it, so loading a save again changes nothing. In co-op
    /// the players take turns at being asked first, and one visit is still the most there is.
    /// </summary>
    public static void StartNewDay(GameState state)
    {
        var day = state.Clock.DayNumber;
        foreach (var romance in state.Romance.Players.Values) romance.Visit = null;
        var awake = state.Players.Where(p => p.IsConnected).ToList();
        for (var i = 0; i < awake.Count; i++)
        {
            var player = awake[(day + i) % awake.Count].PlayerId;
            if (Roll(day, player) >= ChanceFor(state.Romance.Players[player].PartnerOrder.Count)) continue;
            Send(state, player);
            return;
        }
    }

    /// <summary>Has whoever's turn it is call this morning.</summary>
    public static void Send(GameState state, int playerId)
    {
        if (NextHelper(state, playerId) is { } helper) state.Romance.Players[playerId].Visit = new MorningVisit { Helper = helper, Day = state.Clock.DayNumber };
    }

    /// <summary>Who calls next, or null for someone who is with nobody.</summary>
    public static NpcId? NextHelper(GameState state, int playerId)
    {
        var romance = state.Romance.Players[playerId];
        return romance.PinnedMorningHelper is { } pinned && romance.PartnerOrder.Contains(pinned) ? pinned
            : romance.PartnerOrder.Count > 0 ? romance.PartnerOrder[romance.NextHelper % romance.PartnerOrder.Count]
            : null;
    }

    /// <summary>Whether there is anything to choose, and this is one of those it could be.</summary>
    public static bool CanChoose(GameState state, int playerId, NpcId id) =>
        state.Romance.Players[playerId].PartnerOrder is { Count: > 1 } partners && partners.Contains(id);

    /// <summary>Asks one partner to be the one who calls, or everyone to take turns again. Returns whether they are the one now.</summary>
    public static bool TogglePin(GameState state, int playerId, NpcId id)
    {
        var romance = state.Romance.Players[playerId];
        romance.PinnedMorningHelper = romance.PinnedMorningHelper == id ? null : id;
        return romance.PinnedMorningHelper == id;
    }

    /// <summary>Finds the note once a player is at home, on their feet and not talking to anybody.</summary>
    public static void Step(GameState state, List<SimSoundEvent> events)
    {
        if (state.Combat is { Active: true }) return;
        foreach (var player in state.Players)
        {
            var romance = state.Romance.Players[player.PlayerId];
            if (romance.Visit is not { } visit || !player.IsConnected || player.Zone != ZoneId.DormRoom) continue;
            if (RpgSimulation.HasActiveDialogue(state, player.PlayerId) || SchoolLifeSystems.HasActiveSession(state, player.PlayerId)) continue;
            romance.Visit = null;
            if (visit.Day != state.Clock.DayNumber || !romance.PartnerOrder.Contains(visit.Helper)) continue;
            if (romance.PinnedMorningHelper != visit.Helper) romance.NextHelper = (romance.NextHelper + 1) % romance.PartnerOrder.Count;
            FindTheNote(state, player, visit.Helper, events);
        }
    }

    private static void FindTheNote(GameState state, PlayerState player, NpcId helper, List<SimSoundEvent> events)
    {
        var name = state.Npcs.First(n => n.Id == helper).Name;
        var (done, line) = Help(state, player, helper);
        if (helper is NpcId.MsMercer or NpcId.Julian && VouchFor(state, player.PlayerId)) done += $", -{AlibiCalm} Suspicion";
        RpgSimulation.OpenDialogue(state, player.PlayerId, SceneCast.KeyOf(state, helper), SceneCast.Get(SceneCast.KeyOf(state, helper)) with { Role = "A note by the door" }, [line]);
        (state.ToastMessage, state.ToastTimer) = ($"{name} called early: {done}.", 6f);
        events.Add(SimSoundEvent.QuizCorrect);
    }

    private static (string Done, string Line) Help(GameState state, PlayerState player, NpcId helper)
    {
        switch (helper)
        {
            case NpcId.MsMercer:
                state.SchoolLife.Knowledge = Math.Min(100, state.SchoolLife.Knowledge + StudySheetKnowledge);
                return ($"+{StudySheetKnowledge} Knowledge",
                    "Your study sheet for today. I have marked the difficult parts in red and the lovely parts in green. If anyone asks where you were yesterday, you were with me, and you were diligent. - E.");
            case NpcId.MrPembrook:
                player.MaxStamina += TeaStamina;
                player.Stamina = Math.Min(player.MaxStamina, player.Stamina + TeaStamina);
                return ($"+{TeaStamina:0} Stamina",
                    "Chamomile, in the flask. It has had its four minutes. You were asleep, and I did not like to knock, so I have been walking very quietly past your door. Twice. - A.P.");
            case NpcId.Clara:
                var chores = DoTheChores(state);
                var treat = state.Clock.DayNumber % 2 == 0 ? GardenSystem.Spec(CropKind.SunBerry).ItemId : GardenShop.EggId;
                GardenSystem.Store(state, treat, 1);
                return ($"{chores}+1 {GardenShop.Good(treat)!.Label}",
                    "Morning, sleepyhead! I did your garden jobs on the way past. Sorry about the mud on the step. And the mud on the door. The present's for breakfast. It isn't mud! - Clara");
            case NpcId.Julian:
                state.Romance.TunedDay = state.Clock.DayNumber;
                return ("+20% Song Mastery today",
                    "Tuned everything before the birds were up, so whatever you play today is going to sing. Also, I told the office you were at rehearsal. You were AMAZING at rehearsal. - J.");
            default:
                throw new ArgumentOutOfRangeException(nameof(helper), helper, null);
        }
    }

    /// <summary>Waters what is thirsty. On a morning when nothing is, the animals get their hay instead.</summary>
    private static string DoTheChores(GameState state)
    {
        var thirsty = Enumerable.Range(0, GardenSystem.PlotCount).Where(i => GardenSystem.IsOpen(state, i)).Select(i => state.Garden.Plots[i])
            .Where(p => p is { Crop: not null, Watered: false }).Take(PlotsWatered).ToList();
        foreach (var plot in thirsty) plot.Watered = true;
        if (thirsty.Count > 0) return thirsty.Count == 1 ? "1 plot watered, " : $"{thirsty.Count} plots watered, ";
        if (state.Animals.TroughFilled) return "";
        state.Animals.TroughFilled = true;
        return "hay trough filled, ";
    }

    /// <summary>
    /// Ms. Mercer or Julian tells the office where the player was. The office believes it once a day, whichever of them it
    /// comes from and however many players they say it about.
    /// </summary>
    public static bool VouchFor(GameState state, int playerId)
    {
        if (state.Suspicion <= 0f || state.Romance.AlibiDay == state.Clock.DayNumber) return false;
        state.Romance.AlibiDay = state.Clock.DayNumber;
        SuspicionSystem.Reduce(state, AlibiCalm);
        var player = state.GetPlayer(playerId);
        RpgSimulation.AddCallout(state, player.Zone, player.WorldX, player.WorldY - 0.9f, $"Alibi! -{AlibiCalm} Suspicion", "#7FD87E");
        return true;
    }

    public static bool IsTuned(GameState state) => state.Romance.TunedDay == state.Clock.DayNumber;

    /// <summary>From 0 to 99, always the same for the same player on the same day.</summary>
    public static int Roll(int day, int playerId)
    {
        unchecked
        {
            var mixed = (uint)day * 374761393u + (uint)playerId * 668265263u + 2654435769u;
            mixed = (mixed ^ mixed >> 13) * 1274126177u;
            return (int)((mixed ^ mixed >> 16) % 100u);
        }
    }
}
