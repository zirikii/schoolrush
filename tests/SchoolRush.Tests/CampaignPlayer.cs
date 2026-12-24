using SchoolRush.Core;

namespace SchoolRush.Tests;

/// <summary>
/// Plays a solo campaign with key presses alone: it walks through doors, talks to people and uses props. Fights are
/// won by emptying the other side's health, because the fight tests cover how hard they are.
/// </summary>
public sealed class CampaignPlayer(GameState state)
{
    private const float Tick = ScenePlayer.TickSeconds;

    public Func<DialogueState, int> Pick { get; init; } = _ => 0;

    public float Seconds { get; private set; }

    /// <summary>Words shown so far, in scenes and in ordinary talk.</summary>
    public int Words { get; private set; }

    public void Go(ZoneId to)
    {
        var portal = Here.Portals.First(p => p.TargetZone == to);
        WalkTo(portal.TileX + portal.TileW / 2f, portal.TileY + portal.TileH / 2f - 0.2f, () => state.LocalPlayer.Zone == to);
        for (var i = 0; i < 20; i++) Step(default);
    }

    public void Talk(NpcId id)
    {
        var npc = state.Npcs.First(n => n.Id == id);
        Assert.Equal(state.LocalPlayer.Zone, npc.Zone);
        WalkTo(npc.WorldX, npc.WorldY, () => RpgSimulation.FindNearbyInteractable(state, 0)?.NpcId == id);
        Press();
    }

    /// <summary>Talks to Danny while he is following, which is wherever he has stopped.</summary>
    public void TalkToFollower()
    {
        for (var i = 0; i < 60; i++) Step(default);
        WalkTo(state.Sidekick.WorldX, state.Sidekick.WorldY, () => RpgSimulation.FindNearbyInteractable(state, 0)?.NpcId == NpcId.Danny);
        Press();
    }

    public void Use(string prop)
    {
        var at = PropLayout.For(Here, state).First(p => p.Id == prop);
        WalkTo(at.CenterX, at.CenterY, () => RpgSimulation.FindNearbyInteractable(state, 0)?.PropId == prop);
        Press();
    }

    public void Fight(CombatEncounterId id, bool win = true)
    {
        Assert.True(state.Combat is { Active: true } && state.Combat.EncounterId == id, $"{id} did not start");
        for (var i = 0; i < 6000 && state.Combat!.Active; i++)
        {
            if (win) foreach (var enemy in state.Combat.Enemies) enemy.Hp = 0f;
            Step(default);
        }
        Assert.False(state.Combat!.Active);
        Listen();
    }

    /// <summary>Reads and answers until nobody is talking and no scene is on.</summary>
    public void Listen()
    {
        while (state.Scene != null || RpgSimulation.HasActiveDialogue(state, 0))
        {
            if (state.Scene != null)
            {
                var scene = new ScenePlayer(state) { Pick = Pick };
                Assert.True(scene.PlayUntil(s => s.Scene == null), $"stuck in {state.Scene?.Id} at beat {state.Scene?.Beat}");
                Seconds += scene.Seconds;
                Words += scene.Lines.Sum(l => WordsIn(l.CurrentText));
                continue;
            }
            Words += WordsIn(RpgSimulation.GetDialogue(state, 0)!.CurrentText);
            Step(new RpgInputState(InteractPressed: true));
        }
    }

    private ZoneDefinition Here => WillowCreekWorld.GetZone(state.LocalPlayer.Zone);

    private static int WordsIn(string text) => text.Split(' ').Length;

    private void Press()
    {
        Step(new RpgInputState(InteractPressed: true));
        Listen();
    }

    private void WalkTo(float x, float y, Func<bool> arrived)
    {
        for (var i = 0; i < 6000 && !arrived(); i++)
        {
            var player = state.LocalPlayer;
            var bystanders = state.Npcs.Where(n => n.Zone == player.Zone && (n.WorldX, n.WorldY) != (x, y)).Select(n => WorldGeometry.FootBox(n.WorldX, n.WorldY));
            var nav = ZoneCollision.NavGrid(Here, [.. ZoneCollision.GetColliders(Here, state), .. bystanders]);
            var (toX, toY) = ZoneCollision.NextWaypoint(Here, nav, player.WorldX, player.WorldY, x, y);
            var (dx, dy) = (toX - player.WorldX, toY - player.WorldY);
            if (MathF.Abs(dx) + MathF.Abs(dy) < 0.06f) (dx, dy) = (x - player.WorldX, y - player.WorldY);
            Step(new RpgInputState(Up: dy < -0.05f, Down: dy > 0.05f, Left: dx < -0.05f, Right: dx > 0.05f));
        }
        Assert.True(arrived(), $"stuck in {state.LocalPlayer.Zone} at {state.LocalPlayer.WorldX:0.0},{state.LocalPlayer.WorldY:0.0} on the way to {x:0.0},{y:0.0}");
    }

    private void Step(RpgInputState input)
    {
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = input }, Tick, []);
        Seconds += Tick;
    }
}
