using SchoolRush.Core;

namespace SchoolRush.Tests;

/// <summary>People on stage move like people: they keep their stride, turn once, use the doors and walk round the furniture.</summary>
public sealed class SceneMotionTests
{
    private const float Tick = ScenePlayer.TickSeconds;
    private const string Thief = "thief";

    /// <summary>The most anyone covers in one tick. Further than this is a jump.</summary>
    private const float LongestStride = 0.25f;

    private const float Moving = 0.004f;

    [Fact]
    public void TheThiefRunsSteadilyAheadOfAnyKindOfPlayer()
    {
        Chase("runs", 7f, 11f);
        Chase("walks", 10f, 15f);
        Chase("walks, then runs", 7f, 13f);
        Chase("stops and starts", 9f, 16f);
        Chase("waits, then runs", 10f, 17f);
    }

    private static void Chase(string style, float shortest, float longest)
    {
        var state = AtTheChase();
        var scene = state.Scene!;
        var player = state.LocalPlayer;
        var thief = scene.Find(Thief)!;
        var (turns, stops, farthest, seconds) = (0, 0, 0f, 0f);
        var (facing, x, speed) = (thief.Facing, thief.X, 0f);
        while (scene.Goal?.StartsWith("Chase", StringComparison.Ordinal) == true && seconds < 40f)
        {
            var go = style switch { "stops and starts" => seconds % 3f < 2f, "waits, then runs" => seconds > 5f, _ => true };
            var run = style switch { "walks" => false, "walks, then runs" => seconds > 4f, _ => true };
            var lane = player.WorldX is > 20f and < 38f ? 9.4f : 7.8f;
            Step(state, new RpgInputState(Right: go, Up: go && player.WorldY > lane + 0.05f, Down: go && player.WorldY < lane - 0.05f, Sprint: run));
            seconds += Tick;
            if (scene.Find(Thief) == null) continue;

            var now = (thief.X - x) / Tick;
            if (thief.Facing != facing) turns++;
            if (speed > 0.05f && now <= 0.05f) stops++;
            Assert.True(MathF.Abs(now - speed) < 2.2f || seconds < 0.1f, $"{style}: he goes from {speed:0.0} to {now:0.0} tiles a second at once");
            Assert.True(thief.X - player.WorldX > 0.6f, "He should stay out of reach");
            farthest = Math.Max(farthest, thief.X - player.WorldX);
            (facing, x, speed) = (thief.Facing, thief.X, now);
        }

        Assert.True(seconds >= shortest && seconds <= longest, $"{style}: the chase lasts {seconds:0.0} seconds");
        Assert.True(farthest < 13f, $"{style}: he gets {farthest:0.0} tiles ahead, which is off the screen");
        // He turns to run, then looks back and turns again for each breather. Nobody who keeps moving gives him time for one.
        Assert.True(stops <= (style is "stops and starts" or "waits, then runs" ? 1 : 0), $"{style}: he stops {stops} times");
        Assert.True(turns <= 1 + stops * 2, $"{style}: he turns {turns} times for {stops} stops");
    }

    [Fact]
    public void EveryoneInASceneMovesLikeAPersonInARealPlace()
    {
        var wrong = new SortedSet<string>();
        for (var pick = 0; pick < 3; pick++)
            foreach (var id in Enum.GetValues<SceneId>())
                Watch(id, pick, wrong);
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    }

    [Fact]
    public void DannyKeepsPaceWithoutTwitching()
    {
        WanderWithDanny(sneak: false, sprint: false);
        WanderWithDanny(sneak: false, sprint: true);
        WanderWithDanny(sneak: true, sprint: false);
    }

    private static void WanderWithDanny(bool sneak, bool sprint)
    {
        var state = RpgSimulation.CreateNewCampaign();
        var (player, danny) = (state.LocalPlayer, state.Sidekick);
        (player.Zone, player.WorldX, player.WorldY) = (ZoneId.Courtyard, 8f, 7f);
        (danny.Recruited, danny.Following, danny.Zone, danny.WorldX, danny.WorldY) = (true, true, ZoneId.Courtyard, 6f, 7f);
        var random = new Random(3);
        var (stops, quickTurns, heading, turnedAt) = (0, 0, 0f, -9f);
        var (x, y, facing, walking) = (danny.WorldX, danny.WorldY, danny.Facing, false);
        for (var i = 0; i < 60 * 30; i++)
        {
            if (i % 70 == 0) heading = random.Next(8) * MathF.PI / 4f;
            var (dx, dy) = (MathF.Cos(heading), MathF.Sin(heading));
            Step(state, new RpgInputState(Up: dy < -0.3f, Down: dy > 0.3f, Left: dx < -0.3f, Right: dx > 0.3f, Sneak: sneak, Sprint: sprint));
            if (player.Zone != ZoneId.Courtyard) (player.Zone, player.WorldX, player.WorldY) = (ZoneId.Courtyard, 8f, 7f);

            var moves = CombatSystem.Hypot(danny.WorldX - x, danny.WorldY - y) > Moving;
            if (walking && !moves) stops++;
            if (danny.Facing != facing)
            {
                if (i * Tick - turnedAt < 0.2f) quickTurns++;
                turnedAt = i * Tick;
            }
            (x, y, facing, walking) = (danny.WorldX, danny.WorldY, danny.Facing, moves);
        }

        // The player changes direction 26 times, so that is about how often he has a reason to pull up.
        Assert.True(stops <= 30, $"He stops {stops} times in half a minute");
        Assert.True(quickTurns <= 10, $"He flicks round {quickTurns} times in half a minute");
    }

    [Fact]
    public void SomeoneOnADiagonalKeepsFacingTheWayTheyWere()
    {
        Assert.Equal(Direction.E, ActorMotion.Turn(Direction.E, 1f, 1.1f));
        Assert.Equal(Direction.S, ActorMotion.Turn(Direction.S, 1.1f, 1f));
        Assert.Equal(Direction.S, ActorMotion.Turn(Direction.E, 1f, 1.5f));
        Assert.Equal(Direction.W, ActorMotion.Turn(Direction.E, -1f, 0.2f));
        Assert.Equal(Direction.S, ActorMotion.Turn(Direction.N, 0.2f, 1f));
        Assert.Equal(Direction.W, ActorMotion.Turn(Direction.W, 0f, 0f));
    }

    private static void Watch(SceneId id, int pick, SortedSet<string> wrong)
    {
        // Two quick turns or stops in one scene can be somebody changing their mind. More than that is a twitch.
        const int oftenEnoughToSee = 2;
        const float touching = 0.4f;
        var state = RpgSimulation.CreateNewCampaign();
        if (id != SceneId.CivicDay) StandBesideWhoeverStarts(state, id);
        SceneDirector.Start(state, id, 0);
        var player = new ScenePlayer(state) { Pick = _ => pick };
        var before = new Dictionary<string, Seen>();
        var twitches = new Dictionary<string, int>();
        var cuts = state.ZoneTransitionCounter;
        var (px, py) = (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY);
        while (state.Scene?.Id == id && player.Seconds < 200f)
        {
            player.Tick();
            if (state.Scene is not { } scene || scene.Id != id) return;
            var you = state.LocalPlayer;
            var cut = cuts != state.ZoneTransitionCounter;
            cuts = state.ZoneTransitionCounter;
            if (cut) before.Clear();
            else if (CombatSystem.Hypot(you.WorldX - px, you.WorldY - py) > LongestStride) Report("the player jumps");
            (px, py) = (you.WorldX, you.WorldY);
            if (scene.Backdrop != SceneBackdrop.World) continue;

            var zone = WillowCreekWorld.GetZone(you.Zone);
            var solids = ZoneCollision.GetColliders(zone, state);
            if (!scene.PlayersSeated && !scene.LeaderSits && ZoneCollision.FeetBlocked(zone, you.WorldX, you.WorldY, solids)) Report("the player stands in something solid");
            // Lou on the dunk tank is in no one's way. He sits in it, and falls in.
            var people = scene.Actors.Where(a => a.InTheWay && a.Look.Sheet is not (CastSheet.Unseen or CastSheet.SetPiece)).ToList();
            foreach (var actor in people)
            {
                var goingOut = actor.Leaving && actor.X > zone.Width - 1.4f;
                if (!actor.Seated && !goingOut && ZoneCollision.FeetBlocked(zone, actor.X, actor.Y, solids)) Report($"{actor.Key} stands in something solid");
                if (!scene.PlayersSeated && SceneStage.Distance(you, actor.X, actor.Y) < touching) Report($"{actor.Key} stands in the player");
                foreach (var other in people.Where(o => string.CompareOrdinal(actor.Key, o.Key) < 0 && CombatSystem.Hypot(actor.X - o.X, actor.Y - o.Y) < touching))
                    Report($"{actor.Key} stands in {other.Key}");

                var seen = new Seen(actor.X, actor.Y, actor.Facing, false, actor.Leaving, -9f, -9f);
                if (before.TryGetValue(actor.Key, out var was))
                {
                    var moved = CombatSystem.Hypot(actor.X - was.X, actor.Y - was.Y);
                    if (moved > LongestStride) Report($"{actor.Key} jumps");
                    seen = seen with { Moves = moved > Moving, TurnedAt = was.TurnedAt, SteppedAt = was.SteppedAt };
                    if (seen.Facing != was.Facing)
                    {
                        if (player.Seconds - was.TurnedAt < 0.25f) Twitch($"{actor.Key} keeps turning");
                        seen = seen with { TurnedAt = player.Seconds };
                    }
                    if (seen.Moves != was.Moves)
                    {
                        if (player.Seconds - was.SteppedAt < 0.2f) Twitch($"{actor.Key} keeps stopping and starting");
                        seen = seen with { SteppedAt = player.Seconds };
                    }
                }
                before[actor.Key] = seen;
            }
            // Viper comes and goes in a cloud of chalk, which is the one way to disappear that people can see for themselves.
            foreach (var (key, was) in before.Where(b => people.All(a => a.Key != b.Key)).ToList())
            {
                if (!was.Leaving && !scene.Effects.Any(e => e.Kind == SceneEffectKind.RedChalk && CombatSystem.Hypot(e.X - was.X, e.Y - was.Y) < 1f)) Report($"{key} vanishes in full view");
                before.Remove(key);
            }

            void Report(string what) => wrong.Add($"{id}, beat {scene.Beat}: {what}");
            void Twitch(string what)
            {
                twitches[what] = twitches.GetValueOrDefault(what) + 1;
                if (twitches[what] > oftenEnoughToSee) Report(what);
            }
        }
    }

    private static void StandBesideWhoeverStarts(GameState state, SceneId id)
    {
        var who = id switch
        {
            SceneId.PopQuiz => NpcId.MsMercer,
            SceneId.TrainWithNadia or SceneId.BandPractice => NpcId.Nadia,
            SceneId.TrainWithTessa => NpcId.Tessa,
            SceneId.BleachersLunch => NpcId.Danny,
            _ => NpcId.UncleLou
        };
        var npc = state.Npcs.First(n => n.Id == who);
        var player = state.LocalPlayer;
        (player.Zone, player.WorldX, player.WorldY) = (npc.Zone, npc.WorldX + 1.2f, npc.WorldY + 0.3f);
    }

    private static GameState AtTheChase()
    {
        var state = RpgSimulation.CreateNewCampaign();
        SceneDirector.StartOpening(state);
        var player = new ScenePlayer(state);
        Assert.True(player.PlayUntil(s => s.Scene!.Goal?.StartsWith("Chase", StringComparison.Ordinal) == true));
        return state;
    }

    private static void Step(GameState state, RpgInputState input) =>
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = input with { HotbarSelect = -1 } }, Tick, [], minutesPerSecond: 0f);

    private readonly record struct Seen(float X, float Y, Direction Facing, bool Moves, bool Leaving, float TurnedAt, float SteppedAt);
}
