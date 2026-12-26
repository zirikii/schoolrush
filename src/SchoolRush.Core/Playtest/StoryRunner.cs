namespace SchoolRush.Core;

/// <summary>The answers a jump gives on the way. Every question gets the same one of its three answers.</summary>
public sealed record StoryChoices(int Answer = 0, NpcId LeftOut = NpcId.Danny);

/// <summary>
/// Plays the story forward in an instant, to start a playtest anywhere. It goes through the same doors, scenes, answers
/// and fight endings as a player would, so what a jump leaves behind is what playing up to there leaves behind.
/// </summary>
public static class StoryRunner
{
    private const float Tick = 1f / 60f;
    private const int MostMoments = 2000;
    private const int LongestEndingTicks = 60 * 30;

    /// <summary>Starts a new solo campaign and plays it up to a stop.</summary>
    public static GameState JumpTo(Act1Stop stop, StoryChoices choices, string? name = null, PlayerAppearance? look = null)
    {
        if (stop.Friend == choices.LeftOut) choices = choices with { LeftOut = StoryPlan.Training.First(t => t.Friend != stop.Friend).Friend };
        var state = RpgSimulation.CreateNewCampaign(p1Name: name, p1Look: look);
        SceneDirector.StartOpening(state);
        for (var i = 0; !stop.IsHere(state); i++)
        {
            if (i >= MostMoments || !Advance(state, choices)) throw new InvalidOperationException($"The story never got to \"{stop.Name}\". It stopped at {Describe(state)}.");
        }
        (state.ToastMessage, state.ToastTimer) = (null, 0f);
        state.Callouts.Clear();
        state.Grades.Unread.Clear();
        return state;
    }

    /// <summary>
    /// Finishes whatever is going on: the rest of a scene up to its next question, a question, a round, a fight, some talk,
    /// or the walk to the next goal. Returns false when the story is over.
    /// </summary>
    public static bool Advance(GameState state, StoryChoices choices) => Advance(state, choices, _ => choices.Answer, wholeScenes: true);

    /// <summary>As <see cref="Advance(GameState, StoryChoices)"/>, but only one line, walk or goal of a scene at a time. Questions get the answer that is highlighted.</summary>
    public static bool AdvanceOneBeat(GameState state, StoryChoices choices) => Advance(state, choices, line => line.ChoiceIndex, wholeScenes: false);

    public static string Describe(GameState state) =>
        state.Scene is { } scene ? $"{scene.Id}, beat {scene.Beat}"
        : state.Combat is { Active: true } combat ? $"the {combat.EncounterId} fight"
        : $"\"{StoryPlan.Next(state).Title}\" in the {state.LocalPlayer.Zone}, {state.Clock.FormatDayStamp()} {state.Clock.FormatTime()}";

    private static bool Advance(GameState state, StoryChoices choices, Func<DialogueState, int> answer, bool wholeScenes)
    {
        if (state.Act1Victory is { Showing: true }) RpgSimulation.DismissAct1Victory(state);
        else if (state.Scene != null) AdvanceScene(state, answer, wholeScenes);
        else if (state.Combat is { Active: true } combat) AdvanceFight(state, combat);
        else if (RpgSimulation.HasActiveDialogue(state, state.LocalPlayerId)) RpgSimulation.Interact(state, state.LocalPlayerId, []);
        else return RunErrand(state, choices);
        return true;
    }

    private static void AdvanceScene(GameState state, Func<DialogueState, int> answer, bool wholeScene)
    {
        if (SceneDirector.SkipBeat(state))
        {
            if (wholeScene) SceneDirector.Skip(state);
            return;
        }
        if (SceneDirector.Question(state) is { } question)
        {
            var pick = Math.Min(answer(RpgSimulation.GetDialogue(state, state.Scene!.LeaderId)!), question.Options.Length - 1);
            // An answer that puts the scene off would leave the story standing still.
            if (question.Options[pick].NotNow) pick = 0;
            StepScene(state, SceneDirector.MinimumChoiceSeconds, new RpgInputState(HotbarSelect: pick));
            return;
        }
        foreach (var player in state.Players)
            CharacterCustomization.Apply(state, player.PlayerId, new AppearanceRequest { Action = AppearanceAction.Confirm, Look = player.Appearance, Alias = player.Name });
        StepScene(state, Tick, NoInput);
    }

    private static void AdvanceFight(GameState state, CombatState combat)
    {
        if (combat.Lesson != null)
        {
            FightLesson.Dismiss(state, combat);
            return;
        }
        if (combat.Rounds is { BreakTimer: > 0f } resting)
        {
            resting.BreakTimer = Tick / 2f;
            StepFight(state);
            return;
        }
        if (combat.Rounds is { } rounds && rounds.Round < RooftopRounds.Count - 1)
        {
            var rocco = combat.Enemies[0];
            rocco.Hp = RooftopRounds.MinimumHealth(combat, rocco);
            for (var i = 0; i < LongestEndingTicks && rounds.BreakTimer <= 0f; i++) StepFight(state);
            return;
        }
        if (combat.Fair is { BreakTimer: > 0f } breather)
        {
            breather.BreakTimer = Tick / 2f;
            StepFight(state);
            return;
        }
        if (combat.Fair is { Round: < FairRounds.Count - 1 } fair)
        {
            var viper = combat.Enemies.First(e => e.IsBoss);
            viper.Hp = FairRounds.MinimumHealth(combat, viper);
            for (var i = 0; i < LongestEndingTicks && fair.BreakTimer <= 0f; i++) StepFight(state);
            return;
        }
        // Nobody can win the first Rocco fight. Running out its clock brings on the ending everyone gets.
        var isLost = combat.EncounterId == CombatEncounterId.EarlyBullyAmbush;
        if (isLost) combat.ElapsedSeconds = RoccoFinisher.FightTimeLimitSeconds;
        for (var i = 0; i < LongestEndingTicks && combat.Active; i++)
        {
            if (!isLost) foreach (var enemy in combat.Enemies) enemy.Hp = 0f;
            StepFight(state);
        }
        if (combat.Active) throw new InvalidOperationException($"The {combat.EncounterId} fight would not end.");
    }

    private static bool RunErrand(GameState state, StoryChoices choices)
    {
        if (StoryErrands.Next(state, choices.LeftOut) is not { } errand) return false;
        var player = state.LocalPlayer;
        if (SchoolLifeSystems.HasActiveSession(state, player.PlayerId)) SchoolLifeSystems.CloseSession(state, player.PlayerId);
        while (player.Zone != errand.Zone)
        {
            var door = StoryErrands.NextDoor(player.Zone, errand.Zone);
            if (!RpgSimulation.TryTransferZone(state, player, door, [])) throw new InvalidOperationException($"The door from {player.Zone} to {door.TargetZone} is shut.");
        }
        if (errand is { Person: null, Prop: null }) return true;
        StandBeside(state, errand);
        RpgSimulation.Interact(state, player.PlayerId, []);
        return true;
    }

    /// <summary>Starts below them, so a player who arrives by jump faces up at who they are talking to, or at another side if asked.</summary>
    internal static void StandBeside(GameState state, StoryErrand errand, float from = MathF.PI / 2f)
    {
        var player = state.LocalPlayer;
        var zone = WillowCreekWorld.GetZone(player.Zone);
        if (StoryErrands.Find(state, errand) is not { } target) throw new InvalidOperationException($"{errand} is not in the {player.Zone}.");
        var colliders = ZoneCollision.GetColliders(zone, state);
        foreach (var distance in new[] { 1.2f, 1.5f, 1f, 1.7f, 2f, 0.8f })
        {
            for (var i = 0; i < 16; i++)
            {
                var angle = from + i * MathF.PI / 8f;
                var (x, y) = (target.X + MathF.Cos(angle) * distance, target.Y + MathF.Sin(angle) * distance);
                if (ZoneCollision.NearestReachable(zone, x, y, colliders) != (x, y)) continue;
                (player.WorldX, player.WorldY, player.Facing) = (x, y, ActorMotion.FacingFor(target.X - x, target.Y - y));
                if (StoryErrands.InReach(state, errand)) return;
            }
        }
        throw new InvalidOperationException($"There is nowhere to stand beside {errand}.");
    }

    // The zero value of an input would press hotbar key 1, which is an answer in a scene and a gadget in a fight.
    private static readonly RpgInputState NoInput = new(HotbarSelect: -1);

    private static void StepScene(GameState state, float dt, RpgInputState input) =>
        SceneDirector.Step(state, new Dictionary<int, RpgInputState> { [state.Scene!.LeaderId] = input }, dt, []);

    private static void StepFight(GameState state) =>
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [state.LocalPlayerId] = NoInput }, Tick, [], minutesPerSecond: 0f);
}
