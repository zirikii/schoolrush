using System.Text.Json.Serialization;

namespace SchoolRush.Core;

public enum SceneId
{
    CivicDay,
    StudentId,
    TheGate,
    PelicanBriefing,
    PopQuiz,
    TakeTheHeat,
    FirstNight,
    BleachersLunch,
    BandPractice,
    RoccoShakedown,
    NineSeconds,
    IcePack,
    TrainWithLou,
    TrainWithNadia,
    TrainWithTessa,
    TrainWithDanny,
    AfterCurfew,
    TheHaiku,
    OnTheRoof,
    WhatRoccoOwes,
    FairKeyLead,
    TubaCaseLead,
    ChalkCuffLead,
    PinTheSuspect,
    MercerKnows,
    InsideTheShed,
    ViperGetsAway,
    DannyFindsTheBadge,
    EmptySeat,
    FullBench,
    SettingUp,
    LanternNight,
    FairOpens,
    VipersShow,
    Goodbyes,
    MercerRedInk,
    MercerBadge,
    MercerConfession,
    MercerFinale,
    PembrookSteep,
    PembrookBadge,
    PembrookConfession,
    PembrookFinale,
    ClaraRadish,
    ClaraBadge,
    ClaraConfession,
    ClaraFinale,
    JulianTempo,
    JulianBadge,
    JulianConfession,
    JulianFinale,
    GardenStroll,
    RooftopTea,
    MusicDuet,
    WillowPicnic
}

/// <summary>What fills the screen behind a scene: the zone the players stand in, the Chief's video call, or the corkboard up close.</summary>
public enum SceneBackdrop { World, VideoCall, CaseBoard }

/// <summary>What every player wears for a scene instead of their own clothes.</summary>
public enum SceneCostume { None, Mascot }

public enum SceneEffectKind { RedChalk, Confetti, Alert, Heart, Stars, Note, Sponge, Splash, ChalkRing, Leaf }

/// <summary>
/// What someone is holding up for the players to see. Danny takes most of the photos, and the posters are Viper's. The
/// group photo is bigger than the rest, because everybody is in it. See <see cref="GroupPhoto"/>. The badge and the pin are
/// the leader's own.
/// </summary>
public enum ScenePhoto { None, Thumb, Blur, Dog, Sleeve, Posters, Group, Badge, Pin }

/// <summary>
/// Which sheet a person or set piece is drawn from. Act1 rows 0 and 1 are the players in what they wear. Unseen is for
/// a spot in the room to go to, which only gets a marker.
/// </summary>
public enum CastSheet { Act1, School, Story, SetPiece, Unseen, Crew, Romance }

public readonly record struct CastLook(CastSheet Sheet, int Row);

/// <summary>The order of the 64x64 pictures in the last row of Content/act1-story.png.</summary>
public enum SetPiece { BadgeStand, EmptyStand, FallenMascot, Trunk, ChalkArrow, ChalkSnake, ChalkTally, EmptyCase, PoliceBadge, TubaCase, LanternAmber, LanternRose, LanternDark, FullCase }

/// <summary>Someone or something on stage for a scene. A regular on stage hides their everyday self.</summary>
public sealed class SceneActor
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public CastLook Look { get; set; }
    public NpcId? Npc { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public Direction Facing { get; set; } = Direction.S;
    public float WalkPhase { get; set; }
    public float Speed { get; set; }
    public List<ScenePoint> Path { get; set; } = [];
    /// <summary>Whether players walk around it, like they do around any bystander.</summary>
    public bool InTheWay { get; set; } = true;
    public bool Seated { get; set; }
    /// <summary>Keeping up with the leader for this beat, so they have no path of their own.</summary>
    public bool Following { get; set; }
    /// <summary>The corner a follower is walking to on their way round something, if they are.</summary>
    public ScenePoint? Via { get; set; }
    /// <summary>On their way out: they are gone once they get to the end of their path.</summary>
    public bool Leaving { get; set; }
}

public readonly record struct ScenePoint(float X, float Y);

public readonly record struct CameraMove(ScenePoint From, ScenePoint To, float Seconds, bool HandsBack, float Elapsed = 0f);

public sealed class SceneEffect
{
    public SceneEffectKind Kind { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Age { get; set; }
    public float Duration { get; set; } = 1f;
}

/// <summary>
/// The story scene being played, shared by both players. It holds everything needed to draw it, because a
/// co-op guest only sees snapshots. A save made mid-scene starts that scene again.
/// </summary>
public sealed class SceneState
{
    public SceneId Id { get; set; }
    /// <summary>Whoever started the talk. They turn the pages and make the choices.</summary>
    public int LeaderId { get; set; }
    /// <summary>The day the scene began on. A scene can end on the next one.</summary>
    public int Day { get; set; }
    public int Beat { get; set; }
    public bool BeatEntered { get; set; }
    public float BeatTime { get; set; }
    public List<SceneActor> Actors { get; set; } = [];
    public List<SceneEffect> Effects { get; set; } = [];
    public SceneBackdrop Backdrop { get; set; }
    public SceneCostume Costume { get; set; }
    public bool PlayersFallen { get; set; }
    /// <summary>Class is on: the players sit at homeroom desks, and so does everyone else.</summary>
    public bool PlayersSeated { get; set; }
    /// <summary>The leader is sitting down, facing out. On a date, the two of them share a bench or a blanket.</summary>
    public bool LeaderSits { get; set; }
    /// <summary>Who a date is with, or null for every other scene.</summary>
    public NpcId? With { get; set; }
    /// <summary>What a date brings along is standing out: the tea crate and stools, or the blanket and basket.</summary>
    public bool TableIsSet { get; set; }
    /// <summary>The scene has the place to itself, so nobody who happens to be there is seen or in the way.</summary>
    public bool JustTheCast { get; set; }
    public bool ShowsSuspicion { get; set; }
    public ScenePhoto Photo { get; set; }
    /// <summary>The last person or spot a player went up to, when there was more than one to choose from.</summary>
    public string? Found { get; set; }
    /// <summary>People who have had their turn. They stay on stage, but nobody is sent to talk to them again.</summary>
    public List<string> Met { get; set; } = [];
    public string? Goal { get; set; }
    /// <summary>How far along a timed goal is, from 0 to 1, or null when it has no timer.</summary>
    public float? GoalProgress { get; set; }
    public string? Caption { get; set; }
    public string? CaptionDetail { get; set; }
    public float CaptionTime { get; set; }
    /// <summary>What the picture is centred on while the scene films something other than the player, or null.</summary>
    public ScenePoint? Camera { get; set; }
    /// <summary>How far the black bars of a film have slid in, from 0 to 1. They are there whenever the scene has the camera.</summary>
    public float Bars { get; set; }
    /// <summary>How dark the picture is, from 0 to 1 for black.</summary>
    public float Shade { get; set; }
    /// <summary>What the storyteller is saying over the picture.</summary>
    public string? Narration { get; set; }

    /// <summary>The camera move that is under way, if there is one.</summary>
    [JsonIgnore]
    public CameraMove? Move { get; set; }

    /// <summary>The sweep of the rhythm bar that already had its tap, so every sweep gets one try.</summary>
    [JsonIgnore]
    public int TappedSweep { get; set; }

    /// <summary>Where the wet sponge in the air will land, or null between throws.</summary>
    [JsonIgnore]
    public ScenePoint? Sponge { get; set; }

    /// <summary>When in this beat the sponge lands, or the next one is thrown.</summary>
    [JsonIgnore]
    public float SpongeTime { get; set; }

    [JsonIgnore]
    public int HeldVertical { get; set; }

    /// <summary>Whether this look at the crib sheet, or this step, has already been noticed, so one slip costs one scare.</summary>
    [JsonIgnore]
    public bool PeekNoticed { get; set; }

    public SceneActor? Find(string key) => Actors.FirstOrDefault(a => a.Key == key);

    /// <summary>Whether one of the regulars is not standing where their day has put them: they are in the scene, or the scene has the place to itself.</summary>
    public bool Hides(NpcId id) => JustTheCast || Actors.Any(a => a.Npc == id);
}

/// <summary>One step of a scene. <see cref="When"/> leaves the step out for players who chose differently.</summary>
public abstract record SceneBeat
{
    public Func<GameState, bool>? When { get; init; }
}

/// <summary>One line of dialogue. {name} and {first} become the leader's name, and {partner} the other player's.</summary>
public sealed record Say(string Who, string Text) : SceneBeat
{
    public VoiceLine? Voice { get; init; }
}

public sealed record SceneChoice(string Text, string Flag)
{
    /// <summary>Puts the scene off instead of playing it, so it can be offered again.</summary>
    public bool NotNow { get; init; }
}

/// <summary>A line the leader answers. The answer is kept as a world flag, so later scenes can bring it up.</summary>
public sealed record Choose(string Who, string Text, params SceneChoice[] Options) : SceneBeat;

/// <summary>Changes the stage at once. It also runs when the scene is skipped, so consequences belong here.</summary>
public sealed record Act(Action<SceneStage> Do) : SceneBeat;

/// <summary>
/// Sends someone along a path. The scene carries on meanwhile unless <see cref="Wait"/> is set. With no path it
/// only waits for a walk that has already started. <see cref="To"/> works the path out when the walk begins, for going up
/// to someone who could be standing anywhere.
/// </summary>
public sealed record Walk(string Who, params ScenePoint[] Path) : SceneBeat
{
    public float Speed { get; init; } = 3.4f;
    public bool Wait { get; init; }
    /// <summary>They walk off stage. The path should end at a doorway or out of sight.</summary>
    public bool Leaves { get; init; }
    public Func<SceneStage, ScenePoint[]>? To { get; init; }
}

/// <summary>
/// Takes the players the last few steps somewhere, whatever keys they hold, until everyone is there or can get no closer.
/// </summary>
public sealed record Carry(Func<SceneStage, PlayerState, ScenePoint> To, float Speed) : SceneBeat;

public sealed record Pause(float Seconds) : SceneBeat;

/// <summary>
/// A line from the storyteller over a filmed part of a scene. It moves on by itself, or at once when the leader presses talk.
/// </summary>
public sealed record Narrate(string Text, float Seconds) : SceneBeat
{
    public Action<SceneStage, float>? EachTick { get; init; }
}

/// <summary>
/// Glides the camera somewhere, easing in and out. The scene carries on meanwhile. With no place to go it
/// glides to the leader, and the scene waits until the players have the picture back.
/// </summary>
public sealed record Pan(ScenePoint? To, float Seconds) : SceneBeat;

/// <summary>Darkens the picture to black at 1, or clears it at 0.</summary>
public sealed record Fade(float To, float Seconds) : SceneBeat;

/// <summary>Gives the players control until the goal is met.</summary>
public sealed record Explore(string Goal, Func<SceneStage, bool> Done) : SceneBeat
{
    public float Pace { get; init; } = 1f;
    public Action<SceneStage, float>? EachTick { get; init; }
}

/// <summary>
/// Gives the players control until one of them talks to someone. That player leads from then on. With several people or
/// spots, any that are still on stage will do, and <see cref="SceneState.Found"/> says which it was.
/// </summary>
public sealed record TalkTo(string Goal, params string[] Who) : SceneBeat
{
    public float Pace { get; init; } = 1f;
    /// <summary>Only the leader can do it, because it is their date.</summary>
    public bool LeaderOnly { get; init; }
    public Action<SceneStage, float>? EachTick { get; init; }
}

/// <summary>Everyone has to let go of the movement keys for a while. Fidgeting starts the wait again.</summary>
public sealed record HoldStill(string Goal, float Seconds) : SceneBeat;

/// <summary>
/// The leader reads a crib sheet by holding the down key while someone is turned away. Reading on while they look costs
/// Suspicion and some progress, but never the scene. It is remembered as a flag.
/// </summary>
public sealed record Peek(string Goal, string Watcher, float Seconds, string CaughtFlag) : SceneBeat;

/// <summary>
/// A marker sweeps along a bar, and anyone tapping the talk key while it is in the middle counts as a hit. Every sweep gets
/// one try, and a miss costs nothing but the sweep. The middle grows for anyone who takes a while.
/// </summary>
public sealed record KeepTime(string Goal, int Hits, float SweepsPerSecond, Action<SceneStage, int> OnHit) : SceneBeat;

/// <summary>
/// Wet sponges fly at the players one at a time, each at the ring on the ground where it will land. Stepping out of the
/// ring counts. Getting wet costs nothing and is remembered as a flag. After half a minute the bucket is empty, which is
/// remembered too, so nobody can be stuck here.
/// </summary>
public sealed record Dodge(string Goal, int Needed, string WetFlag, string EmptyFlag) : SceneBeat;

/// <summary>
/// The players creep to a spot while someone is turned away, and freeze while they look. Moving then sends everyone back
/// to the start. It is practice, so it costs nothing else, and after half a minute it stops costing even that.
/// </summary>
public sealed record Creep(string Goal, string Watcher, string Spot, ScenePoint From) : SceneBeat
{
    public float Pace { get; init; } = 0.4f;
}

/// <summary>Where Mr. Pembrook's round begins, and which of his waypoints he walks to first.</summary>
public readonly record struct PatrolStart(float X, float Y, int Next);

/// <summary>
/// The players cross the hallway while Mr. Pembrook walks his real curfew round. Being caught sends everyone back to the
/// start of the stretch for a little Suspicion, unless <see cref="LetsOff"/> says he looks away this time. His torch
/// gets dimmer with every catch and then goes out, so nobody can be stuck here.
/// </summary>
public sealed record SlipPast(string Goal, string Spot, ScenePoint From, PatrolStart Patrol, Func<SceneStage, bool> LetsOff) : SceneBeat
{
    public Action<SceneStage, float>? EachTick { get; init; }
}

/// <summary>Opens the student ID form, which is the character customizer, for every player and waits until all of them have filled it in.</summary>
public sealed record FillInStudentId : SceneBeat;

/// <summary>Music is the sneaking track when the scene is about staying undercover, and the school track otherwise. Fights bring their own.</summary>
public sealed record SceneScript(MusicTrack Music, SceneId? Next, IReadOnlyList<SceneBeat> Beats)
{
    /// <summary>The music drops to almost nothing, for the talks nobody should tap a foot to.</summary>
    public bool Hushed { get; init; }

    /// <summary>The scene says for itself what it does for anyone's stamina. Any other scene is as good as a rest.</summary>
    public bool KeepsStamina { get; init; }
}
