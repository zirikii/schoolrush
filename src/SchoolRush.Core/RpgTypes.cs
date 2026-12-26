using System.Text.Json.Serialization;

namespace SchoolRush.Core;

public enum Direction
{
    N,
    E,
    S,
    W
}

public enum ZoneId
{
    DormRoom,
    ClassroomsHallway,
    Courtyard,
    Rooftop,
    GangHangout,
    SchoolFairMaze,
    /// <summary>Only story scenes happen here.</summary>
    CivicDay,
    /// <summary>Only story scenes happen here.</summary>
    SchoolGate,
    /// <summary>Only story scenes happen here.</summary>
    PoliceStation,
    SchoolGarden,
    MusicRoom
}

public enum DayOfWeekId
{
    Mon,
    Tue,
    Wed,
    Thu,
    Fri,
    Sat,
    Sun
}

public enum SkillId
{
    Academics,
    Combat,
    Stealth,
    Investigation,
    Charm
}

public enum MilestoneId
{
    TransferArrival,
    HandlerBriefing,
    CaughtCheating,
    CoverForSidekick,
    EarlyBullyBeatdown,
    TrainAndLevelUp,
    RooftopShowdown,
    GangLeaderLead,
    SchoolFairFinale
}

public enum NpcId
{
    UncleLou,
    MsMercer,
    Danny,
    Rocco,
    MrPembrook,
    Tessa,
    Nadia,
    ViperCrane,
    /// <summary>The ecology fellow who keeps the School Garden.</summary>
    Clara,
    /// <summary>The visiting music director.</summary>
    Julian
}

public enum PropKind
{
    Bed,
    StudyDesk,
    PunchingBag,
    ClueCorkboard,
    SecretStash,
    DormPoster,
    DormRug,
    DormLamp,
    Wardrobe,
    HomeroomDesk,
    TeacherPodium,
    StudentLockers,
    JanitorCloset,
    ClubSignboard,
    NoticeBoard,
    TrophyCase,
    VendingStash,
    FairgroundArch,
    TrainingBench,
    WillowTree,
    ShedGate,
    FlowerPlanter,
    SparringMat,
    LookoutRail,
    AirVent,
    WaterTower,
    BadgeLockbox,
    RedChalkGraffiti,
    CrateBarricade,
    BoilerConsole,
    CottonCandyStall,
    FunhouseMirror,
    DunkTank,
    ConfettiCannon,
    HomeroomChair,
    MopBucket,
    SideDoor,

    // The School Garden.
    GardenGate,
    TimberFence,
    TimberFenceCorner,
    PenGate,
    GardenBed,
    StakedGround,
    SeedCrate,
    WaterBarrel,
    ToolRack,
    HenCoop,
    RabbitHutch,
    HayTrough,
    StrawBedding,
    Scarecrow,

    // The Music Room.
    GuitarStand,
    MusicStool,
    SheetMusicStand,
    MicStand,
    StageLamp,
    RibbonShelf,
    InstrumentCases,

    // What the garden and the pen are built up to.
    BrassPump,
    DripManifold,
    GreenhouseSide,
    GreenhouseFront,
    EggBasket,
    CloverBasket,
    CloverPatch,
    PaintedCoop,
    PaintedHutch,
    PavilionCoop,
    AutoFeeder,

    // What grades and school life put up in the hallway and the dorm.
    HonorPlaque,
    BarePlanter,
    MarigoldPlanter,
    LavenderPlanter,
    ChamomilePot,
    RecitalPoster,
    HonorRibbonShelf,
    BunnyCushion,
    FairyLights,

    // What the Music Room is built up to.
    UprightPiano,
    DrumKit,
    GlockenspielRig,
    TrophyStand,

    // What a date brings along.
    TeaCrate,
    CampStool,
    PicnicBlanket,
    PicnicBasket,
    GoldCushion,
    SageCushion,

    // What the partners give at 10 hearts, for the dorm.
    InkwellTable,
    TeasetTable,
    HerbariumEasel,
    SignedSongStand
}

public enum ZoneTileKind
{
    DormFloor,
    DormRug,
    DormWall,
    ClassroomPlank,
    HallwayTile,
    IndoorWall,
    IndoorWainscot,
    Grass,
    GrassLeaves,
    CobblePath,
    BrickWall,
    HedgeWall,
    RoofConcrete,
    RoofSparringLine,
    RoofParapet,
    ShedConcrete,
    ShedWall,
    StairsUp,
    StairsDown,
    PortalMat,
    FairGround,
    MirrorWall,
    /// <summary>Open ground in a zone whose floor is one painted picture.</summary>
    PaintedGround,
    /// <summary>Anything solid in a zone whose floor is one painted picture.</summary>
    PaintedWall,
    /// <summary>A low platform, one step up. People walk on and off it.</summary>
    StageBoards
}

public enum MultiplayerMode
{
    Solo,
    Host,
    Guest
}

public enum SimSoundEvent
{
    DoorTransition,
    Interact,
    ClueFound,
    SkillUp,
    SuspicionUp,
    CoverBlown,
    MilestoneComplete,
    Sleep,
    DialogueAdvance,
    Error,
    AttackLight,
    AttackHeavy,
    DodgeRoll,
    BlockParry,
    GadgetThrow,
    EnemyHit,
    PlayerHurt,
    BossVictory,
    EnemyKo,
    EnemyDash,
    FurniturePlaced,
    QuizCorrect,
    QuizWrong,
    WaterPour,
    SeedPlanted,
    HarvestPop,
    HenCluck,
    BunnySqueak,
    StrawRustle,
    /// <summary>One of the four grown-ups got a heart closer.</summary>
    RomanceHeart,
    /// <summary>One of them said yes.</summary>
    RomanceConfess
}

public readonly record struct RpgInputState(
    bool Up = false,
    bool Down = false,
    bool Left = false,
    bool Right = false,
    bool Sprint = false,
    bool InteractPressed = false,
    bool ActionPressed = false,
    bool DodgePressed = false,
    bool Sneak = false,
    bool LightAttackPressed = false,
    bool HeavyAttackPressed = false,
    bool BlockHeld = false,
    bool GadgetPressed = false,
    int HotbarSelect = -1,
    bool SkipPressed = false);

public sealed class PlayerState
{
    public int PlayerId { get; set; }
    public string Name { get; set; } = "Sam Reyes";
    public int SpriteRow { get; set; } = 0;
    public PlayerAppearance Appearance { get; set; } = PlayerAppearance.Sam;
    public ZoneId Zone { get; set; } = ZoneId.DormRoom;
    public float WorldX { get; set; } = 4.5f;
    public float WorldY { get; set; } = 6.5f;
    public Direction Facing { get; set; } = Direction.S;
    public float WalkPhase { get; set; }
    public float Hp { get; set; } = 100f;
    public float MaxHp { get; set; } = 100f;
    public float Stamina { get; set; } = 100f;
    public float MaxStamina { get; set; } = 100f;
    public int HotbarIndex { get; set; }
    public string? EquippedGadget { get; set; }
    public bool IsConnected { get; set; } = true;
    public float PortalCooldown { get; set; }
    public bool IsSneaking { get; set; }
    public bool IsHidden { get; set; }
    /// <summary>The packet they last chose to plant from.</summary>
    public CropKind? SeedInHand { get; set; }
    /// <summary>What they are playing in the Music Room, or null with empty hands.</summary>
    public Performance? Performance { get; set; }
}

public sealed class SidekickState
{
    public NpcId NpcId { get; set; } = NpcId.Danny;
    public bool Recruited { get; set; }
    public bool Following { get; set; }
    public ZoneId Zone { get; set; } = ZoneId.ClassroomsHallway;
    public float WorldX { get; set; } = 10.5f;
    public float WorldY { get; set; } = 9.5f;
    public Direction Facing { get; set; } = Direction.S;
    public float WalkPhase { get; set; }
    /// <summary>The corner he is walking to on his way round something, if he is.</summary>
    public ScenePoint? Via { get; set; }
}

public sealed class NpcState : IWalker
{
    public NpcId Id { get; set; }
    public string Name { get; set; } = "";
    public string Role { get; set; } = "";
    public int SpriteRow { get; set; }
    public ZoneId Zone { get; set; }
    public float WorldX { get; set; }
    public float WorldY { get; set; }
    public Direction Facing { get; set; } = Direction.S;
    public bool Seated { get; set; }
    public float WalkPhase { get; set; }
    public float WalkSeconds { get; set; }
    public bool TalkedToday { get; set; }
    public int FriendshipHearts { get; set; }
    public int FriendshipPoints { get; set; }
}

public sealed class DialogueState
{
    public string Speaker { get; set; } = "";
    public string Role { get; set; } = "";
    /// <summary>The <see cref="SceneCast"/> key of whoever is talking, or null when a thing is only being described.</summary>
    public string? Who { get; set; }
    /// <summary>The portrait to show, or null for a thing.</summary>
    public CastLook? Look { get; set; }
    /// <summary>The recording of this line, if there is one.</summary>
    public VoiceLine? Voice { get; set; }
    /// <summary>In a story scene, the only player who can turn the page or pick an answer.</summary>
    public int? LeaderId { get; set; }
    /// <summary>Answers to pick from, or empty for a plain line.</summary>
    public List<string> Choices { get; set; } = [];
    public int ChoiceIndex { get; set; }
    /// <summary>What the answers do outside a story scene. Only the host needs to know.</summary>
    [JsonIgnore]
    public TalkMenu? Menu { get; set; }
    /// <summary>The way the player was holding when the answers were last looked at, or null before that.</summary>
    [JsonIgnore]
    public int? HeldVertical { get; set; }
    public List<string> Pages { get; set; } = [];
    public int PageIndex { get; set; }
    /// <summary>The window that opens once this has been said.</summary>
    public ActivityKind Then { get; set; }
    public string CurrentText => PageIndex >= 0 && PageIndex < Pages.Count ? Pages[PageIndex] : "";
    public bool HasMore => PageIndex + 1 < Pages.Count;
}

public sealed class FloatingCallout
{
    public ZoneId Zone { get; set; }
    public float WorldX { get; set; }
    public float WorldY { get; set; }
    public string Text { get; set; } = "";
    public string ColorHex { get; set; } = "#FFF6E4";
    public float Age { get; set; }
    public float Duration { get; set; } = 1.6f;
}

public sealed class InventoryStack
{
    public string ItemId { get; set; } = "";
    public string Label { get; set; } = "";
    public string Description { get; set; } = "";
    public int Quantity { get; set; } = 1;
    public bool IsContraband { get; set; }
}

/// <summary>Dorm room furniture and decor placement record.</summary>
public sealed class DormPlacement
{
    public string Id { get; set; } = "";
    public PropKind Kind { get; set; }
    public int TileX { get; set; }
    public int TileY { get; set; }
    public Direction Facing { get; set; } = Direction.S;
}

public sealed class InteractablePrompt
{
    public string Label { get; set; } = "";
    public float WorldX { get; set; }
    public float WorldY { get; set; }
    public bool IsNpc { get; set; }
    public NpcId? NpcId { get; set; }
    public string? PropId { get; set; }
    public string? PortalId { get; set; }
    public string? SceneKey { get; set; }
    /// <summary>The garden plot it is about, by number.</summary>
    public int? Plot { get; set; }
    public string? AnimalId { get; set; }
}

public sealed class GameState
{
    public int SaveVersion { get; set; } = Constants.SaveSchemaVersion;
    public string CampaignName { get; set; } = "Act 1: Willow Creek Boarding High";
    public MultiplayerMode Mode { get; set; } = MultiplayerMode.Solo;
    public int LocalPlayerId { get; set; }
    public DayClock Clock { get; set; } = new();
    public List<PlayerState> Players { get; set; } = [];
    public SidekickState Sidekick { get; set; } = new();
    public List<NpcState> Npcs { get; set; } = [];
    /// <summary>Classmates on their way out. Empty except just after class.</summary>
    public List<Passerby> Passersby { get; set; } = [];
    public Dictionary<SkillId, SkillProgress> Skills { get; set; } = [];
    public float Suspicion { get; set; }
    public int CoverBlownCount { get; set; }
    public int PassOutCount { get; set; }
    public bool JanitorAlibiUsedToday { get; set; }
    public bool CurfewWarnedToday { get; set; }
    public int Money { get; set; } = Constants.StartingMoney;
    public CaseBoardState CaseBoard { get; set; } = new();
    public HashSet<string> WorldFlags { get; set; } = [];
    /// <summary>The story scenes that have been played, with the day each one began on.</summary>
    public Dictionary<SceneId, int> SceneDays { get; set; } = [];
    public List<InventoryStack> Inventory { get; set; } = [];
    public List<DormPlacement> DormDecor { get; set; } = [];
    public DormState Dorm { get; set; } = new();
    public WardenPatrolState CurfewPatrol { get; set; } = new();
    public SchoolLifeState SchoolLife { get; set; } = new();
    public GardenState Garden { get; set; } = new();
    public AnimalPenState Animals { get; set; } = new();
    public MusicState Music { get; set; } = new();
    public AcademicRecordState Grades { get; set; } = new();
    public CampusState Campus { get; set; } = new();
    public RomanceState Romance { get; set; } = new();
    public HashSet<string> ClubsJoined { get; set; } = [];
    public int ExamsPassed { get; set; }
    public string? ActiveEncounterId { get; set; }
    public CombatState? Combat { get; set; }
    /// <summary>The story scene being played. The rest of the world waits for it.</summary>
    public SceneState? Scene { get; set; }
    public Act1VictorySummary? Act1Victory { get; set; }
    public string? ToastMessage { get; set; }
    public float ToastTimer { get; set; }
    public int ZoneTransitionCounter { get; set; }
    public List<FloatingCallout> Callouts { get; set; } = [];

    [JsonIgnore]
    public Dictionary<int, DialogueState?> ActiveDialogueByPlayer { get; set; } = [];

    public PlayerState GetPlayer(int playerId) =>
        Players.FirstOrDefault(p => p.PlayerId == playerId) ?? Players[0];

    public PlayerState LocalPlayer => GetPlayer(LocalPlayerId);
}
