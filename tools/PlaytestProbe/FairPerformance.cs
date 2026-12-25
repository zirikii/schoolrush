using SchoolRush.Core;
using SchoolRush.Tests;

namespace SchoolRush.PlaytestProbe;

/// <summary>
/// The end of Act 1, from the evening before the fair to the walk home, played with key presses at reading speed. It is
/// the same every time, so a film of it can be made in pieces. The player loses the second round once, on purpose.
/// </summary>
internal sealed class FairPerformance
{
    public const float Tick = ScenePlayer.TickSeconds;

    private static readonly (string About, int Answer)[] Answers =
    [
        ("Me first!", 0), ("Me next.", 1), ("I've got spare keys", 2), ("one proper talk", 1), ("about boats", 1)
    ];

    public FairPerformance()
    {
        State = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo, "Sam");
        while (SkillSystem.GetLevel(State, SkillId.Combat) < 5) SkillSystem.AwardXp(State, SkillId.Combat, 5);
        foreach (var milestone in Enum.GetValues<MilestoneId>().TakeWhile(m => m != MilestoneId.SchoolFairFinale))
        {
            foreach (var clue in CaseBoard.GetMilestone(State.CaseBoard, milestone)!.RequiredClues) CaseBoard.AddClue(State, clue, "Clue", "For the board", ZoneId.ClassroomsHallway, 0);
            CaseBoard.CompleteMilestone(State, milestone, 0);
        }
        CaseBoard.AddClue(State, "fair_maze_map", "Clue", "For the board", ZoneId.GangHangout, 0);
        foreach (var scene in Enum.GetValues<SceneId>().TakeWhile(s => s != SceneId.SettingUp).Where(s => s != SceneId.TrainWithLou)) State.SceneDays[scene] = 3;
        State.WorldFlags.UnionWith(["shed_gate_unlocked", SceneLibrary.MercerTruthFlag, "haiku_clap", "tea_drunk"]);
        foreach (var npc in State.Npcs.Where(n => n.Id is NpcId.Danny or NpcId.Nadia)) SchoolLifeSystems.AddFriendship(State, npc.Id, 320, []);
        (State.Sidekick.Recruited, State.Sidekick.Following) = (true, true);
        while (State.Clock.DayNumber < 12) RpgSimulation.Sleep(State, 0, []);
        State.Clock.MinuteOfDay = 17 * 60;
        RpgSimulation.RefreshNpcSchedules(State);
        State.ActiveDialogueByPlayer.Clear();
        (State.Suspicion, State.ToastTimer) = (0f, 0f);
        (State.LocalPlayer.Zone, State.LocalPlayer.WorldX, State.LocalPlayer.WorldY, State.LocalPlayer.Facing) = (ZoneId.Courtyard, 9.6f, 8.2f, Direction.E);
        (State.Sidekick.Zone, State.Sidekick.WorldX, State.Sidekick.WorldY) = (ZoneId.Courtyard, 8.6f, 8.2f);
    }

    public GameState State { get; }

    /// <summary>Advances the game one tick at a time and hands over the sounds of each.</summary>
    public IEnumerable<IReadOnlyList<SimSoundEvent>> Play()
    {
        foreach (var tick in Hold(1f)) yield return tick;
        var nadia = State.Npcs.First(n => n.Id == NpcId.Nadia);
        foreach (var tick in GoAndPress(nadia.WorldX, nadia.WorldY)) yield return tick;
        foreach (var tick in Scenes()) yield return tick;

        foreach (var tick in Hold(1.2f)) yield return tick;
        foreach (var tick in Leave(ZoneId.ClassroomsHallway)) yield return tick;
        foreach (var tick in Leave(ZoneId.Courtyard)) yield return tick;
        foreach (var tick in UseTheArch()) yield return tick;
        foreach (var tick in Scenes()) yield return tick;

        foreach (var tick in Fight(givesUpIn: FairPost.Mirrors)) yield return tick;
        foreach (var tick in Hold(3f)) yield return tick;
        foreach (var tick in UseTheArch()) yield return tick;
        foreach (var tick in Fight(givesUpIn: null)) yield return tick;
        foreach (var tick in Scenes()) yield return tick;

        foreach (var tick in Hold(7f)) yield return tick;
        RpgSimulation.DismissAct1Victory(State);
        foreach (var tick in Hold(1.5f)) yield return tick;
        foreach (var tick in Go(9.4f, 9.4f)) yield return tick;
        foreach (var tick in Go(6.6f, 6.4f)) yield return tick;
        foreach (var tick in Hold(2f)) yield return tick;
    }

    private IEnumerable<IReadOnlyList<SimSoundEvent>> Scenes()
    {
        while (State.Scene != null)
        {
            var player = new ScenePlayer(State)
            {
                WordsPerSecond = 5f,
                Pick = line => Answers.Where(a => line.CurrentText.Contains(a.About, StringComparison.Ordinal)).Select(a => a.Answer).FirstOrDefault()
            };
            while (State.Scene != null)
            {
                player.Events.Clear();
                player.Tick();
                yield return player.Events;
            }
        }
    }

    private IEnumerable<IReadOnlyList<SimSoundEvent>> Fight(FairPost? givesUpIn)
    {
        var fighter = new FairFighter(State, seed: 4);
        while (State.Combat is { Active: true, Fair: { } fair })
        {
            fighter.GivesUp = fair.Post == givesUpIn;
            yield return Step(fighter.Next(Tick));
        }
    }

    private IEnumerable<IReadOnlyList<SimSoundEvent>> UseTheArch()
    {
        var (x, y) = WillowCreekWorld.FairArchFront;
        foreach (var tick in Go(x, y)) yield return tick;
        for (var i = 0; i < 8; i++) yield return Step(new RpgInputState(Down: true));
        foreach (var tick in Hold(0.4f)) yield return tick;
        yield return Step(new RpgInputState(InteractPressed: true));
    }

    private IEnumerable<IReadOnlyList<SimSoundEvent>> GoAndPress(float x, float y)
    {
        while (SceneStage.Distance(State.LocalPlayer, x, y) > 1.2f) yield return Step(Toward(x, y));
        foreach (var tick in Hold(0.4f)) yield return tick;
        yield return Step(new RpgInputState(InteractPressed: true));
    }

    private IEnumerable<IReadOnlyList<SimSoundEvent>> Leave(ZoneId to)
    {
        var portal = WillowCreekWorld.GetZone(State.LocalPlayer.Zone).Portals.First(p => p.TargetZone == to);
        while (State.LocalPlayer.Zone != to) yield return Step(Toward(portal.TileX + portal.TileW / 2f, portal.TileY + portal.TileH / 2f - 0.2f));
        foreach (var tick in Hold(0.5f)) yield return tick;
    }

    private IEnumerable<IReadOnlyList<SimSoundEvent>> Go(float x, float y)
    {
        for (var i = 0; i < 900 && SceneStage.Distance(State.LocalPlayer, x, y) > 0.2f; i++) yield return Step(Toward(x, y));
    }

    private IEnumerable<IReadOnlyList<SimSoundEvent>> Hold(float seconds)
    {
        for (var i = 0; i < seconds / Tick; i++) yield return Step(new RpgInputState());
    }

    private RpgInputState Toward(float x, float y)
    {
        var me = State.LocalPlayer;
        var zone = WillowCreekWorld.GetZone(me.Zone);
        var bystanders = State.Npcs.Where(n => n.Zone == me.Zone && SceneStage.Distance(me, n.WorldX, n.WorldY) > 0.7f && MathF.Abs(n.WorldX - x) + MathF.Abs(n.WorldY - y) > 0.1f).Select(n => WorldGeometry.FootBox(n.WorldX, n.WorldY));
        var (toX, toY) = ZoneCollision.NextWaypoint(zone, ZoneCollision.NavGrid(zone, [.. ZoneCollision.GetColliders(zone, State), .. bystanders]), me.WorldX, me.WorldY, x, y);
        var (dx, dy) = (toX - me.WorldX, toY - me.WorldY);
        if (MathF.Abs(dx) + MathF.Abs(dy) < 0.06f) (dx, dy) = (x - me.WorldX, y - me.WorldY);
        return new RpgInputState(Up: dy < -0.05f, Down: dy > 0.05f, Left: dx < -0.05f, Right: dx > 0.05f);
    }

    private List<SimSoundEvent> Step(RpgInputState input)
    {
        var events = new List<SimSoundEvent>();
        RpgSimulation.Step(State, new Dictionary<int, RpgInputState> { [0] = input }, Tick, events);
        return events;
    }
}
