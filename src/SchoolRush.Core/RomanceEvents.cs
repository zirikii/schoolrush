namespace SchoolRush.Core;

/// <summary>One of the moments that turn hearts into a story: the scene it plays, and how the talk menu offers it.</summary>
/// <param name="Hearts">How many hearts it takes. The one at 8 is the confession, which needs a pin instead of an invitation.</param>
/// <param name="Before">The hour it has to begin by, for scenes that want the last of the light.</param>
public sealed record HeartEvent(NpcId With, int Hearts, SceneId Scene, string Title, string Invitation, int Before = 22);

/// <summary>
/// The heart events of the four grown-ups at Willow Creek, at 2, 5, 8 and 10 hearts. They wait until the player picks them
/// from the talk menu, so nobody is ever pulled into one, and the story always goes first.
/// </summary>
public static class RomanceEvents
{
    public static readonly IReadOnlyList<int> Hearts = [2, RomanceSystem.BadgeHearts, RomanceSystem.ConfessionHearts, RomanceSystem.MaxHearts];

    public static readonly IReadOnlyList<HeartEvent> All =
    [
        new(NpcId.MsMercer, 2, SceneId.MercerRedInk, "Red Ink & Commas", "\"You wanted to see me about my notes?\""),
        new(NpcId.MsMercer, 5, SceneId.MercerBadge, "After-Hours Greenhouse", "Stay behind to help in the garden (this evening)", Before: 20),
        new(NpcId.MsMercer, 8, SceneId.MercerConfession, "A Question, Underlined", "Give her the pin"),
        new(NpcId.MsMercer, 10, SceneId.MercerFinale, "The Good Cups", "\"Tea in the garden?\" (this evening)", Before: 20),

        new(NpcId.MrPembrook, 2, SceneId.PembrookSteep, "A Proper Steep", "\"What's up on the roof, Mr. Pembrook?\""),
        new(NpcId.MrPembrook, 5, SceneId.PembrookBadge, "Sightlines & Teacups", "Join him on the roof (before curfew tonight)"),
        new(NpcId.MrPembrook, 8, SceneId.PembrookConfession, "The Landing Light", "Give him the pin"),
        new(NpcId.MrPembrook, 10, SceneId.PembrookFinale, "Official Security Stroll", "\"May I join your rounds?\" (late tonight)"),

        new(NpcId.Clara, 2, SceneId.ClaraRadish, "The Radish Suspect", "\"What happened to that radish?\""),
        new(NpcId.Clara, 5, SceneId.ClaraBadge, "Brass Valves & Badges", "\"Want me to look at that pump?\""),
        new(NpcId.Clara, 8, SceneId.ClaraConfession, "Sprig", "Give her the pin"),
        new(NpcId.Clara, 10, SceneId.ClaraFinale, "Lantern Night", "\"What's the ladder for?\" (after dark tonight)"),

        new(NpcId.Julian, 2, SceneId.JulianTempo, "Wrong Tempo, Good Instincts", "\"Sorry, was I humming?\""),
        new(NpcId.Julian, 5, SceneId.JulianBadge, "The Detective's Chord", "\"One more run-through?\""),
        new(NpcId.Julian, 8, SceneId.JulianConfession, "A Saved Seat", "Give him the pin"),
        new(NpcId.Julian, 10, SceneId.JulianFinale, "Golden Hour", "\"Is the song finished?\" (this evening)", Before: 20)
    ];

    public static HeartEvent For(NpcId id, int hearts) => All.First(e => e.With == id && e.Hearts == hearts);

    public static HeartEvent? OwnerOf(SceneId scene) => All.FirstOrDefault(e => e.Scene == scene);

    public static bool HasSeen(GameState state, int playerId, HeartEvent heart) =>
        RomanceSystem.Of(state, playerId, heart.With).SeenEvents.Contains(heart.Hearts);

    /// <summary>The next event the two of them are close enough for, or null. The confession is not one of them, because the player brings that up.</summary>
    public static HeartEvent? Next(GameState state, int playerId, NpcId id) => !RomanceSystem.IsCandidate(id) ? null
        : All.FirstOrDefault(e => e.With == id && e.Hearts != RomanceSystem.ConfessionHearts && !HasSeen(state, playerId, e)
            && RomanceSystem.Hearts(state, playerId, id) >= e.Hearts && (e.Hearts < RomanceSystem.MaxHearts || RomanceSystem.IsPartner(state, playerId, id)));

    public static bool IsTooLate(GameState state, HeartEvent heart) => state.Clock.Hour >= heart.Before;

    /// <summary>A scene stops the music and takes everybody along, so nothing starts while a co-op partner has an audience.</summary>
    public static bool WaitsForTheShow(GameState state) => state.Music.Recital != null;

    /// <summary>Whether someone gets the heart over their head. Anything the story wants from them comes first.</summary>
    public static bool IsWaiting(GameState state, int playerId, NpcId id) => CanBegin(state, playerId, id) && !StoryPlan.IsWaitingToTalk(state, id);

    private static bool CanBegin(GameState state, int playerId, NpcId id) =>
        state is { Scene: null, Combat: not { Active: true } } && !WaitsForTheShow(state) && Next(state, playerId, id) is { } next && !IsTooLate(state, next);

    /// <summary>
    /// Starts the event someone is waiting with. Returns whether it did. The talk menu only opens once the story has had its
    /// turn, so whatever is on the menu can always be picked.
    /// </summary>
    public static bool Begin(GameState state, int playerId, NpcId id)
    {
        if (!CanBegin(state, playerId, id)) return false;
        Play(state, playerId, Next(state, playerId, id)!);
        return true;
    }

    internal static void Play(GameState state, int playerId, HeartEvent heart) => SceneDirector.Start(state, heart.Scene, playerId);

    /// <summary>Everything up to a number of hearts has happened. Nobody can be further along than a scene they never had.</summary>
    internal static void MarkSeenUpTo(CandidateProgress progress, int hearts) => progress.SeenEvents.UnionWith(Hearts.Where(h => h <= hearts));

    /// <summary>
    /// When the scene is over, whoever it was with leaves from where they stand and walks back to their day through the
    /// real doors, like anybody else.
    /// </summary>
    internal static void PartWays(GameState state, SceneState scene)
    {
        if (OwnerOf(scene.Id) is not { } heart || scene.Find(SceneCast.KeyOf(state, heart.With)) is not { } actor) return;
        var npc = state.Npcs.First(n => n.Id == heart.With);
        (npc.Zone, npc.WorldX, npc.WorldY, npc.Facing, npc.Seated) = (state.GetPlayer(scene.LeaderId).Zone, actor.X, actor.Y, actor.Facing, false);
        NpcWalks.Leave(npc);
    }
}
