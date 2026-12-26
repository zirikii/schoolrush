namespace SchoolRush.Core;

/// <summary>Runs story scenes. While one is on, it replaces the ordinary world step, so the clock and patrols wait.</summary>
public static class SceneDirector
{
    public const float CaptionSeconds = 4f;
    /// <summary>A line stays up at least this long, so one press never turns two pages.</summary>
    private const float MinimumLineSeconds = 0.12f;
    /// <summary>Longer for choices, so mashing through the talk cannot pick an answer.</summary>
    public const float MinimumChoiceSeconds = 0.4f;
    private const float LetGoSeconds = 0.6f;

    /// <summary>How long someone faces the board, turns, and watches the class. The turn is the warning to let go.</summary>
    private const float AwaySeconds = 2.6f;
    private const float TurningSeconds = 0.7f;
    private const float WatchingSeconds = 1.5f;

    private const float SpotReach = 1.2f;

    /// <summary>How wide a wet sponge lands, and how long it is in the air. Each dodge makes the next one quicker.</summary>
    public const float SplashRadius = 0.85f;
    private const float FirstFlightSeconds = 1.15f;
    private const float LastFlightSeconds = 0.75f;
    private const float BetweenSpongesSeconds = 0.5f;

    /// <summary>How long a training game goes on before it lets a player through who never gets the hang of it.</summary>
    private const float PatienceSeconds = 30f;

    private const float BarsSlideSeconds = 0.7f;

    private const float CaughtSuspicion = 4f;
    private const float DimmerEachCatch = 0.75f;
    /// <summary>A torch dimmer than this goes out, so after a few catches anybody can walk past him.</summary>
    private const float ShortestBeam = 1.6f;
    private const float LookAwaySeconds = 3.5f;

    /// <summary>The part of the rhythm bar that counts, as in a club session, and when it starts and stops growing to fill the bar.</summary>
    private const float RhythmFrom = 0.34f;
    private const float RhythmTo = 0.66f;
    private const float RhythmEasesAfterSeconds = 12f;
    private const float RhythmFillsAfterSeconds = 24f;

    /// <summary>Opens a new campaign on Civic Day. The scenes end in the dorm on Monday morning, where the campaign starts without them.</summary>
    public static void StartOpening(GameState state)
    {
        Start(state, SceneId.CivicDay, leaderId: 0);
        state.Scene!.Shade = 1f;
    }

    /// <summary>World flag for a campaign whose opening has been played.</summary>
    public const string OpeningDoneFlag = "opening_done";

    public static void Start(GameState state, SceneId id, int leaderId)
    {
        MusicSystem.StopEverything(state);
        state.ActiveDialogueByPlayer.Clear();
        state.SchoolLife.ActiveByPlayer.Clear();
        (state.ToastMessage, state.ToastTimer) = (null, 0f);
        NpcWalks.MakeWayForScene(state);
        state.Scene = new SceneState { Id = id, LeaderId = leaderId, Day = state.Clock.DayNumber };
    }

    public static MusicTrack MusicFor(SceneState scene) => SceneLibrary.Get(scene.Id).Music;

    public static bool IsHushed(SceneState scene) => SceneLibrary.Get(scene.Id).Hushed;

    public static void Step(GameState state, IReadOnlyDictionary<int, RpgInputState> inputs, float dt, List<SimSoundEvent> events)
    {
        if (state.Scene is not { } scene) return;
        if (inputs.GetValueOrDefault(scene.LeaderId).SkipPressed)
        {
            Skip(state);
            return;
        }
        var stage = new SceneStage(state, scene, events);
        scene.CaptionTime = scene.Photo == ScenePhoto.None ? Math.Max(0f, scene.CaptionTime - dt) : 0f;
        foreach (var effect in scene.Effects) effect.Age += dt;
        scene.Effects.RemoveAll(e => e.Age >= e.Duration);
        foreach (var actor in scene.Actors) StepActor(actor, dt);
        scene.Actors.RemoveAll(a => a is { Leaving: true, Path.Count: 0 });
        if (Current(scene) is not SlipPast && scene.Find(SceneCast.Pembrook) is { } warden) CurfewStealth.CarryLight(state.CurfewPatrol, warden);

        StepCamera(scene, dt);

        scene.BeatTime += dt;
        while (state.Scene == scene && RunBeat(stage, inputs, dt)) Advance(stage);
    }

    /// <summary>
    /// Fast-forwards to the next choice, the ID form or the end of the scene. Everything the scene changes still happens.
    /// </summary>
    public static void Skip(GameState state)
    {
        if (state.Scene is not { } scene) return;
        // The sounds of a whole scene at once would only be noise.
        var stage = new SceneStage(state, scene, []);
        while (state.Scene == scene)
        {
            if (!FinishBeat(stage)) return;
        }
    }

    /// <summary>Fast-forwards just the line, walk or goal that is on. Returns false when it is a question or the ID form.</summary>
    public static bool SkipBeat(GameState state) =>
        state.Scene is { } scene && FinishBeat(new SceneStage(state, scene, []));

    /// <summary>The question on screen, if the scene has stopped at one.</summary>
    public static Choose? Question(GameState state) =>
        state.Scene is { BeatEntered: true } scene ? Current(scene) as Choose : null;

    private static bool FinishBeat(SceneStage stage)
    {
        var (state, scene) = (stage.State, stage.Scene);
        var beat = Current(scene);
        if (Applies(state, beat))
        {
            if (!scene.BeatEntered) Enter(stage, beat);
            if (beat is Choose or FillInStudentId) return false;
            if (beat is Walk walk) FinishWalk(stage, walk.Who);
            if (beat is Carry carry)
            {
                foreach (var player in stage.Players) (player.WorldX, player.WorldY) = carry.To(stage, player);
            }
            if (beat is Fade fade) scene.Shade = fade.To;
            if (beat is Pan) FinishMove(scene);
            if (beat is TalkTo) scene.Found = TalkTargets(state).First().Key;
        }
        Advance(stage);
        return true;
    }

    /// <summary>Lets the host carry on alone when the co-op partner's connection drops mid-scene.</summary>
    public static void PartnerLeft(GameState state)
    {
        if (state.GetPlayer(1) is { PlayerId: 1, Performance: not null } partner) partner.Performance = null;
        if (state.Scene is not { } scene) return;
        if (scene.With != null && scene.LeaderId != 0)
        {
            // Nobody finishes somebody else's date for them.
            state.ActiveDialogueByPlayer.Clear();
            state.Scene = null;
            RpgSimulation.RefreshNpcSchedules(state);
            return;
        }
        scene.LeaderId = 0;
        if (state.SchoolLife.ActiveByPlayer.ContainsKey(1)) SchoolLifeSystems.CloseSession(state, 1);
    }

    /// <summary>What the picture is centred on: whatever the scene films, or else this player.</summary>
    public static ScenePoint LooksAt(GameState state) =>
        state.Scene?.Camera ?? new ScenePoint(state.LocalPlayer.WorldX, state.LocalPlayer.WorldY);

    /// <summary>Whether a player who has filled in their ID form is waiting for the other one to finish.</summary>
    public static bool WaitsForAnotherForm(GameState state) =>
        state.Scene is { } scene && Current(scene) is FillInStudentId && !SchoolLifeSystems.HasActiveSession(state, state.LocalPlayerId);

    /// <summary>Everyone, or every spot, a scene is waiting for a player to go up to.</summary>
    public static IReadOnlyList<SceneActor> TalkTargets(GameState state) =>
        state.Scene is { } scene ? SpotsOf(Current(scene)).Except(scene.Met).Select(scene.Find).OfType<SceneActor>().ToList() : [];

    private static string[] SpotsOf(SceneBeat beat) => beat switch
    {
        TalkTo talk => talk.Who,
        Creep creep => [creep.Spot],
        SlipPast slip => [slip.Spot],
        _ => []
    };

    /// <summary>Where the marker on the rhythm bar is, from 0 to 1, or null when nobody is keeping time.</summary>
    public static float? RhythmMarker(GameState state)
    {
        if (state.Scene is not { } scene || Current(scene) is not KeepTime keep) return null;
        var sweeps = scene.BeatTime * keep.SweepsPerSecond;
        return (int)sweeps % 2 == 0 ? sweeps % 1f : 1f - sweeps % 1f;
    }

    /// <summary>
    /// The part of the rhythm bar that counts right now. A sweep gets one try, so someone hammering the key spends every try at
    /// the edge. The part grows until even that counts, so nobody is stuck here.
    /// </summary>
    public static (float From, float To) RhythmWindow(SceneState scene)
    {
        var eased = Math.Clamp((scene.BeatTime - RhythmEasesAfterSeconds) / (RhythmFillsAfterSeconds - RhythmEasesAfterSeconds), 0f, 1f);
        return (RhythmFrom * (1f - eased), RhythmTo + (1f - RhythmTo) * eased);
    }

    /// <summary>The person a player can talk to right now, while a scene is waiting for that.</summary>
    public static InteractablePrompt? Prompt(GameState state, int playerId)
    {
        const float spotAllowance = 0.35f;
        var player = state.GetPlayer(playerId);
        if (state.Scene is not { } scene || Current(scene) is not TalkTo talk || talk.LeaderOnly && playerId != scene.LeaderId) return null;
        if (TalkTargets(state).MinBy(a => SceneStage.Distance(player, a.X, a.Y)) is not { } actor) return null;
        var reach = Constants.InteractRadius + (actor.Look.Sheet is CastSheet.Unseen or CastSheet.SetPiece ? spotAllowance : 0f);
        if (SceneStage.Distance(player, actor.X, actor.Y) > reach) return null;
        return new InteractablePrompt { Label = $"[Space] Talk to {actor.Name}", WorldX = actor.X, WorldY = actor.Y, IsNpc = true, NpcId = actor.Npc, SceneKey = actor.Key };
    }

    private static SceneBeat Current(SceneState scene) => SceneLibrary.Get(scene.Id).Beats[scene.Beat];

    private static bool Applies(GameState state, SceneBeat beat) => beat.When == null || beat.When(state);

    /// <summary>Returns true once the beat is over.</summary>
    private static bool RunBeat(SceneStage stage, IReadOnlyDictionary<int, RpgInputState> inputs, float dt)
    {
        var (state, scene) = (stage.State, stage.Scene);
        var beat = Current(scene);
        if (!Applies(state, beat)) return true;
        if (!scene.BeatEntered) Enter(stage, beat);
        // The zero value of an input would press hotbar key 1, which is an answer here.
        var lead = inputs.TryGetValue(scene.LeaderId, out var input) ? input : new RpgInputState(HotbarSelect: -1);

        switch (beat)
        {
            case Say:
                if (!lead.InteractPressed || scene.BeatTime < MinimumLineSeconds) return false;
                return true;

            case Choose choose:
                return StepChoice(stage, choose, lead);

            case Act:
                return true;

            case Walk walk:
                return !walk.Wait || scene.Find(walk.Who) is not { Path.Count: > 0 };

            case Carry carry:
                return StepCarry(stage, carry, dt);

            case Pause pause:
                return scene.BeatTime >= pause.Seconds;

            case Narrate narrate:
                narrate.EachTick?.Invoke(stage, dt);
                return scene.BeatTime >= narrate.Seconds || lead.InteractPressed && scene.BeatTime >= MinimumLineSeconds;

            case Pan pan:
                return pan.To != null || scene.Move == null;

            case Fade fade:
                scene.Shade = scene.Shade < fade.To ? Math.Min(fade.To, scene.Shade + dt / fade.Seconds) : Math.Max(fade.To, scene.Shade - dt / fade.Seconds);
                return scene.Shade == fade.To;

            case Explore explore:
                MovePlayers(stage, inputs, explore.Pace, dt);
                explore.EachTick?.Invoke(stage, dt);
                return explore.Done(stage);

            case TalkTo talk:
                MovePlayers(stage, inputs, talk.Pace, dt);
                talk.EachTick?.Invoke(stage, dt);
                // The press that closed the last line must not also start this, when the player is already standing in reach.
                if (scene.BeatTime < MinimumLineSeconds) return false;
                foreach (var player in stage.Players)
                {
                    if (!inputs.GetValueOrDefault(player.PlayerId).InteractPressed || Prompt(state, player.PlayerId) is not { } prompt) continue;
                    (scene.LeaderId, scene.Found) = (player.PlayerId, prompt.SceneKey);
                    stage.Events.Add(SimSoundEvent.Interact);
                    return true;
                }
                return false;

            case HoldStill hold:
                return StepHoldStill(stage, hold, inputs, dt);

            case Peek peek:
                return StepPeek(stage, peek, lead.Down, dt);

            case KeepTime keep:
                return StepRhythm(stage, keep, inputs);

            case Dodge dodge:
                return StepDodge(stage, dodge, inputs, dt);

            case Creep creep:
                return StepCreep(stage, creep, inputs, dt);

            case SlipPast slip:
                return StepSlipPast(stage, slip, inputs, dt);

            case FillInStudentId:
                return stage.Players.All(p => !SchoolLifeSystems.HasActiveSession(state, p.PlayerId));

            default:
                throw new ArgumentOutOfRangeException(nameof(stage), beat, null);
        }
    }

    private static void Enter(SceneStage stage, SceneBeat beat)
    {
        var (state, scene) = (stage.State, stage.Scene);
        scene.BeatEntered = true;
        switch (beat)
        {
            case Say say:
                Speak(stage, say.Who, say.Text, say.Voice, []);
                return;
            case Choose choose:
                Speak(stage, choose.Who, choose.Text, null, choose.Options.Select(o => WithNames(state, scene, o.Text)).ToList());
                return;
            case Act act:
                act.Do(stage);
                return;
            case Walk walk:
                var path = walk.To?.Invoke(stage) ?? walk.Path;
                if (path.Length == 0) return;
                stage.Send(walk.Who, walk.Speed, path);
                stage.Actor(walk.Who).Leaving = walk.Leaves;
                return;
            case Explore explore:
                scene.Goal = explore.Goal;
                return;
            case TalkTo talk:
                scene.Goal = talk.Goal;
                return;
            case HoldStill hold:
                (scene.Goal, scene.GoalProgress) = (hold.Goal, 0f);
                return;
            case Peek peek:
                (scene.Goal, scene.GoalProgress, scene.PeekNoticed) = (peek.Goal, 0f, false);
                return;
            case KeepTime keep:
                (scene.Goal, scene.GoalProgress, scene.TappedSweep) = (keep.Goal, 0f, -1);
                return;
            case Dodge dodge:
                (scene.Goal, scene.GoalProgress, scene.Sponge, scene.SpongeTime) = (dodge.Goal, 0f, null, BetweenSpongesSeconds);
                return;
            case Creep creep:
                (scene.Goal, scene.PeekNoticed) = (creep.Goal, false);
                return;
            case SlipPast slip:
                scene.Goal = slip.Goal;
                state.CurfewPatrol.ConeRange = CurfewStealth.FullConeRange;
                CurfewStealth.StartRound(state.CurfewPatrol, slip.Patrol);
                return;
            case FillInStudentId:
                foreach (var player in stage.Players) CharacterCustomization.Open(state, player.PlayerId);
                return;
            case Narrate narrate:
                scene.Narration = narrate.Text;
                return;
            case Pan pan:
                var from = scene.Camera ?? LooksAt(state);
                (scene.Camera, scene.Move) = (from, new CameraMove(from, pan.To ?? new(stage.Leader.WorldX, stage.Leader.WorldY), pan.Seconds, HandsBack: pan.To == null));
                return;
            case Pause or Carry or Fade:
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(beat), beat, null);
        }
    }

    private static void Advance(SceneStage stage)
    {
        var (state, scene) = (stage.State, stage.Scene);
        if (state.Scene != scene) return;
        state.ActiveDialogueByPlayer.Clear();
        foreach (var player in state.Players) player.WalkPhase = 0f;
        foreach (var actor in scene.Actors.Where(a => a.Following)) (actor.Following, actor.WalkPhase) = (false, 0f);
        (scene.BeatEntered, scene.BeatTime, scene.Goal, scene.GoalProgress, scene.Narration) = (false, 0f, null, null, null);
        scene.Beat++;
        var script = SceneLibrary.Get(scene.Id);
        if (scene.Beat < script.Beats.Count) return;

        if (!script.KeepsStamina) foreach (var player in state.Players) player.Stamina = player.MaxStamina;
        state.SceneDays[scene.Id] = scene.Day;
        if (script.Next is { } next)
        {
            Start(state, next, scene.LeaderId);
            // A scene that ends in the dark stays dark until the next one has set its stage.
            state.Scene!.Shade = scene.Shade;
        }
        else state.Scene = null;
        RpgSimulation.RefreshNpcSchedules(state);
        if (state.Scene == null) RomanceEvents.PartWays(state, scene);
    }

    private static void Speak(SceneStage stage, string who, string text, VoiceLine? voice, List<string> choices)
    {
        var (state, scene) = (stage.State, stage.Scene);
        var member = who switch
        {
            SceneCast.You => PlayerAsMember(state, stage.Leader, scene),
            SceneCast.Partner => PlayerAsMember(state, stage.Players.First(p => p.PlayerId != scene.LeaderId), scene),
            _ => SceneCast.Get(who)
        };
        var line = new DialogueState
        {
            Who = who,
            Speaker = member.Name,
            Role = who == SceneCast.You && text.StartsWith('(') ? "Thinking" : member.Role,
            Look = member.Look,
            Pages = [WithNames(state, scene, text)],
            Voice = voice,
            LeaderId = scene.LeaderId,
            Choices = choices
        };
        foreach (var player in stage.Players) state.ActiveDialogueByPlayer[player.PlayerId] = line;
    }

    private static SceneCast.Member PlayerAsMember(GameState state, PlayerState player, SceneState scene) => scene switch
    {
        { Costume: SceneCostume.Mascot } => new(SceneCast.NameOf(state, player), "Willow Creek Police", SceneCast.Mascot),
        { With: not null } => new(player.Name, "Off duty", new(CastSheet.Act1, player.PlayerId)),
        { Id: SceneId.Goodbyes } => new(player.Name, "Detective", new(CastSheet.Act1, player.PlayerId)),
        { Id: SceneId.StudentId } or { Backdrop: SceneBackdrop.VideoCall } => new(player.Name, "Junior officer", new(CastSheet.Act1, player.PlayerId)),
        _ when RomanceEvents.OwnerOf(scene.Id) is { } heart && RomanceSystem.KnowsTheBadge(state, player.PlayerId, heart.With) => new(player.Name, "Detective", new(CastSheet.Act1, player.PlayerId)),
        _ => new(player.Name, "New student", new(CastSheet.Act1, player.PlayerId))
    };

    private static string WithNames(GameState state, SceneState scene, string text)
    {
        var name = SceneCast.NameOf(state, state.GetPlayer(scene.LeaderId));
        var partner = state.Players.FirstOrDefault(p => p.PlayerId != scene.LeaderId) is { } other ? SceneCast.NameOf(state, other) : null;
        return text.Replace("{partner}", partner).Replace("{name}", name).Replace("{first}", name.Split(' ')[0]);
    }

    private static bool StepChoice(SceneStage stage, Choose choose, RpgInputState lead)
    {
        var (state, scene) = (stage.State, stage.Scene);
        if (RpgSimulation.GetDialogue(state, scene.LeaderId) is not { } line) return true;

        var vertical = (lead.Down ? 1 : 0) - (lead.Up ? 1 : 0);
        if (vertical != 0 && vertical != scene.HeldVertical)
            line.ChoiceIndex = (line.ChoiceIndex + vertical + choose.Options.Length) % choose.Options.Length;
        scene.HeldVertical = vertical;

        if (scene.BeatTime < MinimumChoiceSeconds) return false;
        var picked = lead.HotbarSelect >= 0 && lead.HotbarSelect < choose.Options.Length ? lead.HotbarSelect
            : lead.InteractPressed ? line.ChoiceIndex
            : -1;
        if (picked < 0) return false;
        foreach (var option in choose.Options) state.WorldFlags.Remove(option.Flag);
        state.WorldFlags.Add(choose.Options[picked].Flag);
        stage.Events.Add(SimSoundEvent.Interact);
        return true;
    }

    private static bool StepHoldStill(SceneStage stage, HoldStill hold, IReadOnlyDictionary<int, RpgInputState> inputs, float dt)
    {
        var scene = stage.Scene;
        // Whoever was still walking when the teacher looked over gets a moment to stop.
        if (scene.BeatTime < LetGoSeconds) return false;
        if (AnyoneMoving(stage, inputs))
        {
            if (scene.GoalProgress > 0f)
            {
                stage.RaiseSuspicion(4f);
                stage.Effect(SceneEffectKind.Alert, stage.Leader.WorldX, stage.Leader.WorldY - 1.7f, 0.7f);
            }
            scene.GoalProgress = 0f;
            return false;
        }
        scene.GoalProgress = Math.Min(1f, (scene.GoalProgress ?? 0f) + dt / hold.Seconds);
        return scene.GoalProgress >= 1f;
    }

    private static bool StepPeek(SceneStage stage, Peek peek, bool looking, float dt)
    {
        var scene = stage.Scene;
        var watcher = stage.Actor(peek.Watcher);
        var facing = LookAround(stage, watcher);

        if (!looking || facing != Direction.S) scene.PeekNoticed = false;
        if (!looking) return false;
        if (facing != Direction.S)
        {
            scene.GoalProgress = Math.Min(1f, (scene.GoalProgress ?? 0f) + dt / peek.Seconds);
            if (scene.GoalProgress < 1f) return false;
            watcher.Facing = Direction.S;
            return true;
        }
        if (scene.PeekNoticed) return false;
        scene.PeekNoticed = true;
        scene.GoalProgress = Math.Max(0f, (scene.GoalProgress ?? 0f) - 0.25f);
        stage.State.WorldFlags.Add(peek.CaughtFlag);
        stage.RaiseSuspicion(6f);
        stage.Effect(SceneEffectKind.Alert, stage.Leader.WorldX, stage.Leader.WorldY - 1.7f, 0.7f);
        return false;
    }

    /// <summary>Turns someone away, half round with a warning, and then towards the players, over and over.</summary>
    private static Direction LookAround(SceneStage stage, SceneActor watcher)
    {
        var moment = stage.Scene.BeatTime % (AwaySeconds + TurningSeconds + WatchingSeconds);
        var facing = moment < AwaySeconds ? Direction.N : moment < AwaySeconds + TurningSeconds ? Direction.E : Direction.S;
        if (facing == Direction.E && watcher.Facing != facing) stage.Effect(SceneEffectKind.Alert, watcher.X, watcher.Y - 1.8f, TurningSeconds);
        return watcher.Facing = facing;
    }

    private static bool AnyoneMoving(SceneStage stage, IReadOnlyDictionary<int, RpgInputState> inputs) =>
        stage.Players.Any(p => inputs.GetValueOrDefault(p.PlayerId) is { Up: true } or { Down: true } or { Left: true } or { Right: true });

    private static bool StepDodge(SceneStage stage, Dodge dodge, IReadOnlyDictionary<int, RpgInputState> inputs, float dt)
    {
        var scene = stage.Scene;
        MovePlayers(stage, inputs, 1f, dt);
        if (scene.BeatTime < scene.SpongeTime) return false;
        var done = scene.GoalProgress ?? 0f;
        if (scene.Sponge is not { } mark)
        {
            if (scene.BeatTime > PatienceSeconds)
            {
                stage.State.WorldFlags.Add(dodge.EmptyFlag);
                return true;
            }
            var players = stage.Players.ToList();
            var target = players[(int)scene.BeatTime % players.Count];
            var flight = FirstFlightSeconds + (LastFlightSeconds - FirstFlightSeconds) * done;
            (scene.Sponge, scene.SpongeTime) = (new ScenePoint(target.WorldX, target.WorldY), scene.BeatTime + flight);
            stage.Effect(SceneEffectKind.Sponge, target.WorldX, target.WorldY, flight);
            stage.Events.Add(SimSoundEvent.GadgetThrow);
            return false;
        }

        (scene.Sponge, scene.SpongeTime) = (null, scene.BeatTime + BetweenSpongesSeconds);
        if (stage.Players.FirstOrDefault(p => SceneStage.Distance(p, mark.X, mark.Y) < SplashRadius) is { } wet)
        {
            stage.State.WorldFlags.Add(dodge.WetFlag);
            stage.Callout(wet.WorldX, wet.WorldY - 1f, "SPLAT!", "#7EC8E3");
            stage.Events.Add(SimSoundEvent.EnemyHit);
            return false;
        }
        var count = (int)MathF.Round(done * dodge.Needed) + 1;
        scene.GoalProgress = (float)count / dodge.Needed;
        stage.Callout(mark.X, mark.Y - 0.6f, count >= dodge.Needed ? "Dry!" : "Missed!", "#7FD87E");
        stage.Events.Add(SimSoundEvent.QuizCorrect);
        return count >= dodge.Needed;
    }

    private static bool StepCreep(SceneStage stage, Creep creep, IReadOnlyDictionary<int, RpgInputState> inputs, float dt)
    {
        var scene = stage.Scene;
        if (LookAround(stage, stage.Actor(creep.Watcher)) != Direction.S)
        {
            scene.PeekNoticed = false;
            MovePlayers(stage, inputs, creep.Pace, dt);
            return stage.AnyoneNear(creep.Spot, SpotReach);
        }
        foreach (var player in stage.Players) player.WalkPhase = 0f;
        if (scene.PeekNoticed || !AnyoneMoving(stage, inputs)) return false;
        scene.PeekNoticed = true;
        if (scene.BeatTime > PatienceSeconds)
        {
            stage.Callout(stage.Leader.WorldX, stage.Leader.WorldY - 1f, "He thinks you're a fern!", "#7FD87E");
            return false;
        }
        stage.SendBack(creep.From);
        stage.Callout(stage.Leader.WorldX, stage.Leader.WorldY - 1f, "Seen! Back you go.", "#F6D476");
        stage.Events.Add(SimSoundEvent.Error);
        return false;
    }

    private static bool StepSlipPast(SceneStage stage, SlipPast slip, IReadOnlyDictionary<int, RpgInputState> inputs, float dt)
    {
        var patrol = stage.State.CurfewPatrol;
        MovePlayers(stage, inputs, 1f, dt);
        slip.EachTick?.Invoke(stage, dt);
        var caught = CurfewStealth.StepRound(stage.State, dt);
        CurfewStealth.WalkWithLight(patrol, stage.Actor(SceneCast.Pembrook));
        if (caught == null) return stage.AnyoneNear(slip.Spot, SpotReach);

        stage.Effect(SceneEffectKind.Alert, caught.WorldX, caught.WorldY - 1.7f, 0.9f);
        if (slip.LetsOff(stage))
        {
            foreach (var player in stage.Players) patrol.ExcusedSeconds[player.PlayerId] = LookAwaySeconds;
            return false;
        }
        stage.RaiseSuspicion(CaughtSuspicion);
        patrol.ConeRange *= DimmerEachCatch;
        CurfewStealth.StartRound(patrol, slip.Patrol);
        if (patrol.ConeRange < ShortestBeam)
        {
            patrol.ConeRange = 0f;
            stage.Callout(patrol.WorldX, patrol.WorldY - 1f, "*click* (flat batteries)", "#F6D476");
        }
        stage.SendBack(slip.From);
        return false;
    }

    private static bool StepRhythm(SceneStage stage, KeepTime keep, IReadOnlyDictionary<int, RpgInputState> inputs)
    {
        var scene = stage.Scene;
        var sweep = (int)(scene.BeatTime * keep.SweepsPerSecond);
        if (scene.BeatTime < MinimumLineSeconds || scene.TappedSweep == sweep) return false;
        if (!stage.Players.Any(p => inputs.GetValueOrDefault(p.PlayerId).InteractPressed)) return false;
        scene.TappedSweep = sweep;
        var (from, to) = RhythmWindow(scene);
        if (RhythmMarker(stage.State) is not { } marker || marker < from || marker > to)
        {
            stage.Callout(stage.Leader.WorldX, stage.Leader.WorldY - 1f, "Nearly!", "#F6D476");
            stage.Events.Add(SimSoundEvent.Error);
            return false;
        }
        var hits = (int)MathF.Round((scene.GoalProgress ?? 0f) * keep.Hits) + 1;
        scene.GoalProgress = (float)hits / keep.Hits;
        keep.OnHit(stage, hits);
        stage.Events.Add(SimSoundEvent.QuizCorrect);
        return hits >= keep.Hits;
    }

    private static void MovePlayers(SceneStage stage, IReadOnlyDictionary<int, RpgInputState> inputs, float pace, float dt)
    {
        foreach (var player in stage.Players)
            RpgSimulation.WalkPlayer(stage.State, player, inputs.GetValueOrDefault(player.PlayerId), dt, pace);
    }

    private static bool StepCarry(SceneStage stage, Carry carry, float dt)
    {
        const float stuck = 0.001f;
        var zone = WillowCreekWorld.GetZone(stage.Leader.Zone);
        var colliders = ZoneCollision.GetColliders(zone, stage.State);
        var there = true;
        foreach (var player in stage.Players)
        {
            var to = carry.To(stage, player);
            var (fromX, fromY) = (player.WorldX, player.WorldY);
            var (dx, dy) = (to.X - fromX, to.Y - fromY);
            var distance = CombatSystem.Hypot(dx, dy);
            if (distance > stuck)
            {
                var step = Math.Min(distance, carry.Speed * dt);
                (player.WorldX, player.WorldY) = ZoneCollision.Move(zone, fromX, fromY, dx / distance * step, dy / distance * step, colliders);
                player.Facing = ActorMotion.Turn(player.Facing, dx, dy);
            }
            player.WalkPhase = ActorMotion.AdvanceWalk(player.WalkPhase, fromX, fromY, player.WorldX, player.WorldY);
            there &= CombatSystem.Hypot(player.WorldX - fromX, player.WorldY - fromY) < stuck || SceneStage.Distance(player, to.X, to.Y) < stuck;
        }
        return there;
    }

    private static void StepActor(SceneActor actor, float dt)
    {
        if (actor.Following) return;
        var left = actor.Speed * dt;
        var (fromX, fromY) = (actor.X, actor.Y);
        while (actor.Path.Count > 0 && left > 0f)
        {
            var to = actor.Path[0];
            var (dx, dy) = (to.X - actor.X, to.Y - actor.Y);
            var distance = CombatSystem.Hypot(dx, dy);
            if (distance > 0.001f) actor.Facing = ActorMotion.Turn(actor.Facing, dx, dy);
            if (distance <= left)
            {
                (actor.X, actor.Y) = (to.X, to.Y);
                actor.Path.RemoveAt(0);
                left -= distance;
                continue;
            }
            actor.X += dx / distance * left;
            actor.Y += dy / distance * left;
            left = 0f;
        }
        actor.WalkPhase = ActorMotion.AdvanceWalk(actor.WalkPhase, fromX, fromY, actor.X, actor.Y);
    }

    private static void StepCamera(SceneState scene, float dt)
    {
        var bars = scene.Camera == null ? -dt : dt;
        scene.Bars = Math.Clamp(scene.Bars + bars / BarsSlideSeconds, 0f, 1f);
        if (scene.Move is not { } move) return;
        var elapsed = Math.Min(move.Seconds, move.Elapsed + dt);
        var t = elapsed / move.Seconds;
        var eased = t * t * (3f - 2f * t);
        scene.Move = move with { Elapsed = elapsed };
        scene.Camera = new ScenePoint(move.From.X + (move.To.X - move.From.X) * eased, move.From.Y + (move.To.Y - move.From.Y) * eased);
        if (elapsed >= move.Seconds) FinishMove(scene);
    }

    private static void FinishMove(SceneState scene)
    {
        if (scene.Move is not { } move) return;
        (scene.Camera, scene.Move) = (move.HandsBack ? null : move.To, null);
    }

    private static void FinishWalk(SceneStage stage, string who)
    {
        if (stage.Scene.Find(who) is not { Path.Count: > 0 } actor) return;
        (actor.X, actor.Y) = (actor.Path[^1].X, actor.Path[^1].Y);
        actor.Path.Clear();
        if (actor.Leaving) stage.Remove(who);
    }
}
