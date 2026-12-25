namespace SchoolRush.Core;

/// <summary>What a scene script can do to the game while it runs.</summary>
public sealed class SceneStage(GameState state, SceneState scene, List<SimSoundEvent> events)
{
    /// <summary>Scripted scares stop here, so a scene can never blow someone's cover.</summary>
    public const float SafeSuspicion = 60f;

    public GameState State => state;
    public SceneState Scene => scene;
    public List<SimSoundEvent> Events => events;
    public PlayerState Leader => state.GetPlayer(scene.LeaderId);
    public IEnumerable<PlayerState> Players => state.Players.Where(p => p.IsConnected);

    public SceneActor Actor(string key) => scene.Find(key) ?? throw new InvalidOperationException($"{key} is not on stage");

    public SceneActor Place(string key, float x, float y, Direction facing = Direction.S)
    {
        var member = SceneCast.Get(key);
        return Place(key, member.Name, member.Look, x, y, facing, member.Npc);
    }

    public SceneActor Place(string key, string name, CastLook look, float x, float y, Direction facing = Direction.S, NpcId? npc = null)
    {
        Remove(key);
        var actor = new SceneActor { Key = key, Name = name, Look = look, X = x, Y = y, Facing = facing, Npc = npc, InTheWay = key != SceneCast.Trunk };
        scene.Actors.Add(actor);
        return actor;
    }

    /// <summary>Brings one of the regulars on stage from wherever their day has put them.</summary>
    public SceneActor TakeOver(string key)
    {
        var npc = state.Npcs.First(n => n.Id == SceneCast.Get(key).Npc);
        var actor = Place(key, npc.WorldX, npc.WorldY, npc.Facing);
        actor.Seated = npc.Seated;
        return actor;
    }

    /// <summary>Marks a prop as somewhere to go, wherever the player has moved it to.</summary>
    public void MarkProp(string key, string propId)
    {
        var prop = PropLayout.For(WillowCreekWorld.GetZone(Leader.Zone), state).First(p => p.Id == propId);
        MarkSpot(key, prop.CenterX, prop.CenterY);
    }

    public void MarkSpot(string key, float x, float y) =>
        Place(key, "", new CastLook(CastSheet.Unseen, 0), x, y).InTheWay = false;

    /// <summary>Draws a mark on the ground that players can walk over and look at.</summary>
    public void MarkPicture(string key, SetPiece picture, float x, float y) =>
        Place(key, "", SceneCast.LookOf(picture), x, y).InTheWay = false;

    /// <summary>Sets someone off along a path without waiting for them.</summary>
    public void Send(string key, float speed, params ScenePoint[] path)
    {
        var actor = Actor(key);
        (actor.Path, actor.Speed, actor.Following) = ([.. path], speed, false);
    }

    /// <summary>Turns someone to look at a player, wherever that player has got to.</summary>
    public void Watch(SceneActor actor, PlayerState player) =>
        actor.Facing = ActorMotion.Turn(actor.Facing, player.WorldX - actor.X, player.WorldY - actor.Y);

    /// <summary>
    /// A clear place to stop and talk to the leader: in front of them if there is room for a person there, or as near to
    /// that as there is.
    /// </summary>
    public ScenePoint BesideLeader(string key)
    {
        const float away = 1.1f, elbowRoom = 0.7f;
        var zone = WillowCreekWorld.GetZone(Leader.Zone);
        var colliders = ZoneCollision.GetColliders(zone, state);
        ScenePoint[] around = [new(0.6f, 0.95f), new(-0.6f, 0.95f), new(away, 0f), new(-away, 0f), new(0f, -away)];
        foreach (var offset in around)
        {
            var spot = new ScenePoint(Leader.WorldX + offset.X, Leader.WorldY + offset.Y);
            var taken = ZoneCollision.FeetBlocked(zone, spot.X, spot.Y, colliders)
                || scene.Actors.Any(a => a.Key != key && a.InTheWay && CombatSystem.Hypot(a.X - spot.X, a.Y - spot.Y) < elbowRoom)
                || Players.Any(p => Distance(p, spot.X, spot.Y) < elbowRoom);
            if (!taken) return spot;
        }
        return OpenFloor(Leader.Zone, Leader.WorldX + away, Leader.WorldY);
    }

    /// <summary>The corners someone turns on their way to a spot, round the furniture and everybody who is standing about.</summary>
    public ScenePoint[] WayTo(string key, ScenePoint to)
    {
        // Feet are thin from front to back, so with less room than this a step from one tile to the next could pass right through somebody.
        const float elbowRoom = 0.3f;
        const int mostCorners = 12;
        var zone = WillowCreekWorld.GetZone(Leader.Zone);
        var people = scene.Actors.Where(a => a.Key != key && a.InTheWay).Select(a => (a.X, a.Y)).Concat(Players.Select(p => (X: p.WorldX, Y: p.WorldY)))
            .Select(p => WorldGeometry.FootBox(p.X, p.Y))
            .Select(b => new WorldRect(b.X - elbowRoom, b.Y - elbowRoom, b.W + elbowRoom * 2f, b.H + elbowRoom * 2f));
        List<WorldRect> colliders = [.. ZoneCollision.GetColliders(zone, state), .. people];
        var path = new List<ScenePoint>();
        var at = new ScenePoint(Actor(key).X, Actor(key).Y);
        while (path.Count < mostCorners && !ZoneSweeps.CanWalkStraight(zone, at.X, at.Y, to.X, to.Y, colliders))
        {
            var (x, y) = ZoneCollision.FurthestWaypoint(zone, colliders, at.X, at.Y, to.X, to.Y);
            path.Add(at = new ScenePoint(x, y));
        }
        return [.. path, to];
    }

    /// <summary>Has someone keep up with the leader, around whatever is in the way.</summary>
    public void Follow(string key, float dt)
    {
        var actor = Actor(key);
        actor.Path.Clear();
        actor.Following = true;
        var zone = WillowCreekWorld.GetZone(Leader.Zone);
        var at = Companion.Step(zone, ZoneCollision.GetColliders(zone, state), new(actor.X, actor.Y, actor.Facing, actor.WalkPhase, actor.Via), Leader, Constants.PlayerSprintSpeed, dt);
        (actor.X, actor.Y, actor.Facing, actor.WalkPhase, actor.Via) = (at.X, at.Y, at.Facing, at.WalkPhase, at.Via);
    }

    /// <summary>The closest clear floor to a point, given how the players have arranged the room.</summary>
    public ScenePoint OpenFloor(ZoneId id, float x, float y)
    {
        var zone = WillowCreekWorld.GetZone(id);
        var (openX, openY) = ZoneCollision.NearestReachable(zone, x, y, ZoneCollision.GetColliders(zone, state));
        return new ScenePoint(openX, openY);
    }

    public void Remove(string key) => scene.Actors.RemoveAll(a => a.Key == key);

    /// <summary>Turns someone and the leader to look at each other.</summary>
    public void Meet(string key)
    {
        var actor = Actor(key);
        actor.Facing = ActorMotion.FacingFor(Leader.WorldX - actor.X, Leader.WorldY - actor.Y);
        Leader.Facing = ActorMotion.FacingFor(actor.X - Leader.WorldX, actor.Y - Leader.WorldY);
    }

    /// <summary>Moves both players to a zone, with a cut. Nothing still in the air comes along.</summary>
    public void CutTo(ZoneId zone, ScenePoint leader, ScenePoint partner, Direction facing)
    {
        foreach (var player in state.Players)
        {
            var at = player.PlayerId == scene.LeaderId ? leader : partner;
            (player.Zone, player.WorldX, player.WorldY, player.Facing) = (zone, at.X, at.Y, facing);
        }
        scene.Effects.Clear();
        state.ZoneTransitionCounter++;
    }

    /// <summary>Puts everyone back at the start of a stretch they have to try again.</summary>
    public void SendBack(ScenePoint to)
    {
        var zone = Leader.Zone;
        CutTo(zone, OpenFloor(zone, to.X, to.Y), OpenFloor(zone, to.X, to.Y + 0.9f), Leader.Facing);
    }

    /// <summary>Ends the scene here, as if it had never started, so it can be offered again.</summary>
    public void CallOff()
    {
        state.ActiveDialogueByPlayer.Clear();
        state.Scene = null;
    }

    /// <summary>Brings a co-op partner over when they are somewhere else.</summary>
    public void FetchPartner(ScenePoint near)
    {
        foreach (var player in state.Players)
        {
            if (player.PlayerId == scene.LeaderId || player.Zone == Leader.Zone && Distance(player, near.X, near.Y) < 3f) continue;
            (player.Zone, player.WorldX, player.WorldY) = (Leader.Zone, near.X, near.Y);
            state.ZoneTransitionCounter++;
        }
    }

    /// <summary>Moves the day on to a time, unless it is later than that already, and everyone to where they are by then.</summary>
    public void SkipTo(int hour, int minute)
    {
        state.Clock.MinuteOfDay = Math.Max(state.Clock.MinuteOfDay, hour * 60 + minute);
        RpgSimulation.RefreshNpcSchedules(state);
    }

    public void Caption(string title, string detail) =>
        (scene.Caption, scene.CaptionDetail, scene.CaptionTime) = (title, detail, SceneDirector.CaptionSeconds);

    public void Effect(SceneEffectKind kind, float x, float y, float seconds = 1f) =>
        scene.Effects.Add(new SceneEffect { Kind = kind, X = x, Y = y, Duration = seconds });

    public void Callout(float x, float y, string text, string color) =>
        RpgSimulation.AddCallout(state, Leader.Zone, x, y, text, color);

    /// <summary>A few words over someone's head, up for long enough to read on the run.</summary>
    public void Shout(SceneActor actor, string text)
    {
        Callout(actor.X, actor.Y - 1f, text, "#FFF6E4");
        state.Callouts[^1].Duration = 2.4f;
    }

    public void RaiseSuspicion(float amount)
    {
        var raised = Math.Max(state.Suspicion, Math.Min(SafeSuspicion, state.Suspicion + amount));
        if (raised <= state.Suspicion) return;
        Callout(Leader.WorldX, Leader.WorldY - 0.6f, $"+{raised - state.Suspicion:0} Suspicion", "#FF8276");
        state.Suspicion = raised;
        events.Add(SimSoundEvent.SuspicionUp);
    }

    public void LowerSuspicion(float amount)
    {
        SuspicionSystem.Reduce(state, amount);
        Callout(Leader.WorldX, Leader.WorldY - 0.6f, $"-{amount:0} Suspicion", "#7FD87E");
        events.Add(SimSoundEvent.QuizCorrect);
    }

    public bool AnyoneNear(string key, float distance)
    {
        var actor = Actor(key);
        return Players.Any(p => Distance(p, actor.X, actor.Y) <= distance);
    }

    public static float Distance(PlayerState player, float x, float y) => CombatSystem.Hypot(player.WorldX - x, player.WorldY - y);

    /// <summary>Drags something along behind someone, like a trunk on one good wheel.</summary>
    public void Drag(string key, float ownerX, float ownerY, float dt)
    {
        const float rope = 1.15f;
        var load = Actor(key);
        var (dx, dy) = (ownerX - load.X, ownerY - load.Y);
        var distance = CombatSystem.Hypot(dx, dy);
        if (distance <= rope) return;
        var pull = Math.Min(distance - rope, 7f * dt);
        load.X += dx / distance * pull;
        load.Y += dy / distance * pull;
    }
}
