namespace SchoolRush.Core;

/// <summary>Mr. Pembrook's round with somebody beside him. It is part of his patrol, so a co-op partner sees all of it.</summary>
public sealed class CurfewWalkState
{
    public int PlayerId { get; set; }
    /// <summary>How many corners are left, with the last one outside Dorm 204.</summary>
    public int StopsLeft { get; set; }
    public string Remark { get; set; } = "";
    public float RemarkSecondsLeft { get; set; }
    /// <summary>Goes up with every remark, so two that read the same still count as two.</summary>
    public int RemarksMade { get; set; }
    /// <summary>How long he has been waiting for the player to catch up.</summary>
    public float WaitedSeconds { get; set; }
}

/// <summary>
/// What Mr. Pembrook does for a partner after curfew. Until 23:00 they are down in his log as the second officer, so
/// nobody is looking for them, and once a night they can walk the round with him.
/// </summary>
public static class CurfewWalk
{
    public const int From = 22, Until = 23;
    public const int Points = 10;
    public const int Calm = 6;
    /// <summary>For getting home once the hour is over.</summary>
    public const float GraceSeconds = 12f;
    /// <summary>Slower than his usual round. He is in no hurry tonight.</summary>
    public const float StrollSpeed = 1.75f;
    public const float StopSeconds = 1.7f;
    private const float RemarkSeconds = 4.6f;
    private const float FallingBehind = 3.2f;
    private const float LongestWait = 9f;
    private const int FewestStops = 3;
    /// <summary>An evening goes slowly in good company. At the usual pace the hour would be over before the round is.</summary>
    private const float PaceOfTime = 0.25f;

    /// <summary>What he says at each corner of the round, about what is there. The two take turns by day.</summary>
    private static readonly string[][] AtEachCorner =
    [
        ["Your door. I always slow down here. I tell the log it is because of the draught.", "Room 204. The quietest light on the corridor. I have looked at it every night since you came."],
        ["Listen. Forty students asleep, and one pretending. That is second floor left. He is on chapter nine.", "This board creaks. I have never had it mended. After twelve years it is the only one that says good evening."],
        ["Locker 31 has a sandwich in it. I do not need the torch to know that. Nor do you, I see.", "Somebody has oiled every hinge on this row. I should be suspicious. I am only grateful."],
        ["The trophy case. I won one of those. \"Best Kept Torch.\" There were two entries, and one was a lamp.", "Mind the stairs. The roof is up there, and the kettle. Not tonight. But I like to know it is there."],
        ["Homeroom 2B. Every chair on its table. I used to count them. Tonight I seem to have lost my place.", "The janitor's closet is humming again. He tells me it is the boiler. The boiler does not know that song."],
        ["I have walked this corridor four thousand times. It was never this short.", "You are very good at this. You walk like somebody who listens. I noticed it the first night, and wrote it down."]
    ];

    private const string Hello = "Then I shall put you in the log. \"Two officers.\" Stay on my left, would you? The torch pulls to the right.";
    private const string Goodnight = "And here we are at your door. All quiet. All safe. Goodnight, my dear. The landing light stays on.";

    public static bool IsHisHour(GameState state) => state.Clock.IsBetween(From, Until);

    /// <summary>Whether a player may be out right now, because Mr. Pembrook has them down for his round.</summary>
    public static bool HasPass(GameState state, int playerId) => IsHisHour(state) && RomanceSystem.IsPartner(state, playerId, NpcId.MrPembrook);

    public static bool CanAsk(GameState state, int playerId) =>
        HasPass(state, playerId) && state.CurfewPatrol is { Active: true, Walk: null } patrol && !patrol.WalkedPlayerIdsTonight.Contains(playerId);

    /// <summary>Game minutes to each second. It never gets to the end of the hour before the two of them are at the door.</summary>
    public static float MinutesPerSecond(GameState state, float usual) =>
        state.CurfewPatrol.Walk == null ? usual
        : state.Clock.MinuteOfDay >= Until * 60 - 1 ? 0f
        : usual * PaceOfTime;

    public static bool Begin(GameState state, int playerId)
    {
        if (!CanAsk(state, playerId)) return false;
        var patrol = state.CurfewPatrol;
        var corners = CurfewStealth.PatrolWaypoints.Length;
        var stops = (corners - patrol.WaypointIndex) % corners + 1;
        patrol.WalkedPlayerIdsTonight.Add(playerId);
        patrol.Walk = new CurfewWalkState { PlayerId = playerId, StopsLeft = stops < FewestStops ? stops + corners : stops };
        Say(patrol.Walk, Hello);
        patrol.PauseTimer = StopSeconds;
        return true;
    }

    /// <summary>Keeps the passes and the walk up to date. Returns whether he stands still for now.</summary>
    internal static bool Step(GameState state, float dt)
    {
        var patrol = state.CurfewPatrol;
        StepPasses(state, patrol);
        var isTalking = state.Players.Any(p => IsTalkingTo(state, patrol, p));
        if (patrol.Walk is not { } walk) return isTalking;

        var player = state.GetPlayer(walk.PlayerId);
        if (!player.IsConnected || !HasPass(state, walk.PlayerId))
        {
            patrol.Walk = null;
            return false;
        }
        if (isTalking) return true;
        walk.RemarkSecondsLeft = Math.Max(0f, walk.RemarkSecondsLeft - dt);
        if (walk.StopsLeft == 0)
        {
            if (walk.RemarkSecondsLeft == 0f) patrol.Walk = null;
            return true;
        }

        var isBeside = player.Zone == patrol.Zone && CombatSystem.Hypot(player.WorldX - patrol.WorldX, player.WorldY - patrol.WorldY) <= FallingBehind;
        walk.WaitedSeconds = isBeside ? 0f : walk.WaitedSeconds + dt;
        if (walk.WaitedSeconds < LongestWait) return !isBeside;
        patrol.Walk = null;
        (state.ToastMessage, state.ToastTimer) = ("Mr. Pembrook walks on. You are still on his round until 23:00.", 5f);
        return false;
    }

    /// <summary>He has reached a corner, and has something to say about it.</summary>
    internal static void ReachCorner(GameState state, int corner, List<SimSoundEvent> events)
    {
        var patrol = state.CurfewPatrol;
        if (patrol.Walk is not { StopsLeft: > 0 } walk) return;
        patrol.PauseTimer = StopSeconds;
        if (--walk.StopsLeft > 0)
        {
            Say(walk, AtEachCorner[corner][state.Clock.DayNumber % 2]);
            return;
        }
        Say(walk, Goodnight);
        RomanceSystem.AddPoints(state, walk.PlayerId, NpcId.MrPembrook, Points, events);
        SuspicionSystem.Reduce(state, Calm);
        RpgSimulation.AddCallout(state, patrol.Zone, patrol.WorldX, patrol.WorldY - 1.1f, $"+{Points} with Mr. Pembrook", "#FFB0CC");
        RpgSimulation.AddCallout(state, patrol.Zone, patrol.WorldX, patrol.WorldY - 0.6f, $"-{Calm} Suspicion", "#7FD87E");
        events.Add(SimSoundEvent.RomanceHeart);
    }

    /// <summary>When the hour is over, whoever is still out gets a moment to go home before he has to look for them.</summary>
    private static void StepPasses(GameState state, WardenPatrolState patrol)
    {
        foreach (var player in state.Players.Where(p => p.IsConnected))
        {
            if (HasPass(state, player.PlayerId)) patrol.PassHolders.Add(player.PlayerId);
            else if (patrol.PassHolders.Remove(player.PlayerId) && !WillowCreekWorld.GetZone(player.Zone).IsSafeZone)
            {
                patrol.ExcusedSeconds[player.PlayerId] = GraceSeconds;
                (state.ToastMessage, state.ToastTimer) = ("23:00. \"Home now, please. I shall count to twelve, slowly.\"", 6f);
            }
        }
    }

    private static bool IsTalkingTo(GameState state, WardenPatrolState patrol, PlayerState player) =>
        player.IsConnected && player.Zone == patrol.Zone && HasPass(state, player.PlayerId) && RpgSimulation.GetDialogue(state, player.PlayerId)?.Who == SceneCast.Pembrook
        && CombatSystem.Hypot(player.WorldX - patrol.WorldX, player.WorldY - patrol.WorldY) < NpcWalks.TalkingDistance;

    /// <summary>Whoever he should be looking at instead of down the corridor, or null.</summary>
    internal static PlayerState? Company(GameState state)
    {
        var patrol = state.CurfewPatrol;
        if (state.Players.FirstOrDefault(p => IsTalkingTo(state, patrol, p)) is { } talking) return talking;
        return patrol.Walk is { } walk && (walk.StopsLeft == 0 || walk.WaitedSeconds > 0f) && state.GetPlayer(walk.PlayerId) is var beside && beside.Zone == patrol.Zone ? beside : null;
    }

    /// <summary>Whether the local player is out with him right now.</summary>
    public static bool IsWalking(GameState state) =>
        state.CurfewPatrol.Walk is { } walk && walk.PlayerId == state.LocalPlayerId && state.LocalPlayer.Zone == state.CurfewPatrol.Zone;

    /// <summary>What he is saying to the local player on the way round, or null.</summary>
    public static DialogueState? LineFor(GameState state)
    {
        if (!IsWalking(state) || state.CurfewPatrol.Walk is not { RemarkSecondsLeft: > 0f } walk) return null;
        var (name, role, look) = SceneCast.KnownAs(state, state.Npcs.First(n => n.Id == NpcId.MrPembrook));
        return new DialogueState { Who = SceneCast.Pembrook, Speaker = name, Role = role, Look = look, Pages = [walk.Remark] };
    }

    private static void Say(CurfewWalkState walk, string text) =>
        (walk.Remark, walk.RemarkSecondsLeft, walk.RemarksMade) = (text, RemarkSeconds, walk.RemarksMade + 1);
}
