using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SchoolRush.Core;

public static class Protocol
{
    public const string RoomCodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    public const int DiscoveryPort = 24766;
    public const int DefaultGamePort = 24765;

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static string GenerateRoomCode(Func<double>? rng = null)
    {
        rng ??= Random.Shared.NextDouble;
        Span<char> chars = stackalloc char[4];
        for (var i = 0; i < 4; i++)
        {
            chars[i] = RoomCodeAlphabet[(int)(rng() * RoomCodeAlphabet.Length) % RoomCodeAlphabet.Length];
        }
        return new string(chars);
    }

    /// <summary>The address that reaches everyone on the network this IPv4 address belongs to.</summary>
    public static IPAddress BroadcastAddress(IPAddress address, IPAddress mask) =>
        new(address.GetAddressBytes().Zip(mask.GetAddressBytes(), (a, m) => (byte)(a | ~m)).ToArray());

    public static string NormalizeRoomCode(string raw)
    {
        var chars = raw.Trim().ToUpperInvariant().Where(char.IsLetter).Take(4).ToArray();
        return new string(chars);
    }

    public static bool IsValidRoomCode(string code) =>
        code.Length == 4 && code.All(c => RoomCodeAlphabet.Contains(c) || (c >= 'A' && c <= 'Z'));

    public static string Encode(NetMessage message) => JsonSerializer.Serialize(message, JsonOptions);

    public static NetMessage? Decode(string raw)
    {
        try
        {
            return JsonSerializer.Deserialize<NetMessage>(raw, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

public sealed class NetMessage
{
    public const string GardenType = "garden_request";
    public const string MusicType = "music_request";
    public const string CampusType = "campus_request";
    public const string RomanceType = "romance_request";
    public const string GradesType = "grades_request";

    public string Type { get; set; } = "";
    public string? Name { get; set; }
    public string? HostName { get; set; }
    public int? PlayerId { get; set; }
    public bool? Up { get; set; }
    public bool? Down { get; set; }
    public bool? Left { get; set; }
    public bool? Right { get; set; }
    public bool? Sprint { get; set; }
    public bool? Interact { get; set; }
    public bool? Action { get; set; }
    public bool? Dodge { get; set; }
    public bool? Sneak { get; set; }
    public bool? LightAttack { get; set; }
    public bool? HeavyAttack { get; set; }
    public bool? Block { get; set; }
    public bool? Gadget { get; set; }
    public int? HotbarSelect { get; set; }
    public bool? Skip { get; set; }
    public RpgSnapshot? Snapshot { get; set; }
    public DormRequest? Dorm { get; set; }
    public AppearanceRequest? Look { get; set; }
    public GardenRequest? Garden { get; set; }
    public MusicRequest? Music { get; set; }
    public CampusRequest? Campus { get; set; }
    public RomanceRequest? Romance { get; set; }
    public GradesRequest? Grades { get; set; }

    public RpgInputState ToInput() => new(
        Up == true,
        Down == true,
        Left == true,
        Right == true,
        Sprint == true,
        Interact == true,
        Action == true,
        Dodge == true,
        Sneak == true,
        LightAttack == true,
        HeavyAttack == true,
        Block == true,
        Gadget == true,
        HotbarSelect ?? -1,
        Skip == true);

    public static NetMessage FromInput(int playerId, RpgInputState input) => new()
    {
        Type = "player_input",
        PlayerId = playerId,
        Up = input.Up,
        Down = input.Down,
        Left = input.Left,
        Right = input.Right,
        Sprint = input.Sprint,
        Interact = input.InteractPressed,
        Action = input.ActionPressed,
        Dodge = input.DodgePressed,
        Sneak = input.Sneak,
        LightAttack = input.LightAttackPressed,
        HeavyAttack = input.HeavyAttackPressed,
        Block = input.BlockHeld,
        Gadget = input.GadgetPressed,
        HotbarSelect = input.HotbarSelect >= 0 ? input.HotbarSelect : null,
        Skip = input.SkipPressed
    };
}

/// <summary>
/// Authoritative shared campaign snapshot sent from Host to Guest in 2-player LAN co-op.
/// Carries independent zones/positions for each player alongside the shared Case Board, clock, and skills.
/// </summary>
public sealed class RpgSnapshot
{
    public DayClock Clock { get; set; } = new();
    public List<PlayerState> Players { get; set; } = [];
    public SidekickState Sidekick { get; set; } = new();
    public List<NpcState> Npcs { get; set; } = [];
    public List<Passerby> Passersby { get; set; } = [];
    public Dictionary<SkillId, SkillProgress> Skills { get; set; } = [];
    public float Suspicion { get; set; }
    public int CoverBlownCount { get; set; }
    public int Money { get; set; }
    public CaseBoardState CaseBoard { get; set; } = new();
    public HashSet<string> WorldFlags { get; set; } = [];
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
    public string? ToastMessage { get; set; }
    public float ToastTimer { get; set; }
    public int ZoneTransitionCounter { get; set; }
    public List<FloatingCallout> Callouts { get; set; } = [];
    public DialogueState? GuestDialogue { get; set; }
    public bool GuestEditingDorm { get; set; }
    public bool GuestCustomizing { get; set; }
    /// <summary>The seed crate or the basket, while the guest has one of them open.</summary>
    public ActivityKind? GuestGardenWindow { get; set; }
    /// <summary>The report card the guest has open, or null when they aren't reading one.</summary>
    public ReportView? GuestReport { get; set; }
    /// <summary>The song book, or a song being played, when the guest has one of those open.</summary>
    public ActivityKind GuestMusic { get; set; }
    public string? ActiveEncounterId { get; set; }
    public CombatState? Combat { get; set; }
    public SceneState? Scene { get; set; }
    public Act1VictorySummary? Act1Victory { get; set; }
    /// <summary>Sounds since the last snapshot. The guest runs no simulation, so this is how it hears one.</summary>
    public List<SimSoundEvent> Sounds { get; set; } = [];

    public static RpgSnapshot Pack(GameState state) => new()
    {
        Clock = state.Clock,
        Players = state.Players,
        Sidekick = state.Sidekick,
        Npcs = state.Npcs,
        Passersby = state.Passersby,
        Skills = state.Skills,
        Suspicion = state.Suspicion,
        CoverBlownCount = state.CoverBlownCount,
        Money = state.Money,
        CaseBoard = state.CaseBoard,
        WorldFlags = state.WorldFlags,
        SceneDays = state.SceneDays,
        Inventory = state.Inventory,
        DormDecor = state.DormDecor,
        Dorm = state.Dorm,
        CurfewPatrol = state.CurfewPatrol,
        SchoolLife = state.SchoolLife,
        Garden = state.Garden,
        Animals = state.Animals,
        Music = state.Music,
        Grades = state.Grades,
        Campus = state.Campus,
        Romance = state.Romance,
        ToastMessage = state.ToastMessage,
        ToastTimer = state.ToastTimer,
        ZoneTransitionCounter = state.ZoneTransitionCounter,
        Callouts = state.Callouts,
        GuestDialogue = RpgSimulation.GetDialogue(state, 1),
        GuestEditingDorm = SchoolLifeSystems.GetSession(state, 1) is { Kind: ActivityKind.DormEditor },
        GuestCustomizing = SchoolLifeSystems.GetSession(state, 1) is { Kind: ActivityKind.Customizer },
        GuestGardenWindow = SchoolLifeSystems.GetSession(state, 1) is { Kind: ActivityKind.SeedCrate or ActivityKind.Basket } window ? window.Kind : null,
        GuestReport = SchoolLifeSystems.GetSession(state, 1) is { Kind: ActivityKind.ReportCard } reading ? reading.Report : null,
        GuestMusic = SchoolLifeSystems.GetSession(state, 1) is { Kind: ActivityKind.SongPicker or ActivityKind.Rhythm } music ? music.Kind : ActivityKind.None,
        ActiveEncounterId = state.ActiveEncounterId,
        Combat = state.Combat,
        Scene = state.Scene,
        Act1Victory = state.Act1Victory
    };

    public void ApplyToGuest(GameState state)
    {
        state.Clock = Clock;
        state.Players = Players;
        state.Sidekick = Sidekick;
        state.Npcs = Npcs;
        state.Passersby = Passersby;
        state.Skills = Skills;
        state.Suspicion = Suspicion;
        state.CoverBlownCount = CoverBlownCount;
        state.Money = Money;
        state.CaseBoard = CaseBoard;
        state.WorldFlags = WorldFlags;
        state.SceneDays = SceneDays;
        state.Inventory = Inventory;
        state.DormDecor = DormDecor;
        state.Dorm = Dorm;
        state.CurfewPatrol = CurfewPatrol;
        var open = SchoolLifeSystems.GetSession(state, 1);
        state.SchoolLife = SchoolLife;
        (state.Garden, state.Animals, state.Music, state.Grades, state.Campus, state.Romance) = (Garden, Animals, Music, Grades, Campus, Romance);
        // The host decides whether these windows are open. The cursor, carried item and draft look stay on the guest's side.
        if (GuestEditingDorm)
        {
            if (open is { Kind: ActivityKind.DormEditor }) state.SchoolLife.ActiveByPlayer[1] = open;
            else SchoolLifeSystems.OpenDormEditor(state, 1);
        }
        else if (GuestCustomizing)
        {
            if (open is { Kind: ActivityKind.Customizer }) state.SchoolLife.ActiveByPlayer[1] = open;
            else CharacterCustomization.Open(state, 1);
        }
        else if (GuestGardenWindow is { } window)
        {
            state.SchoolLife.ActiveByPlayer[1] = open?.Kind == window ? open : new PlayerActivitySession { Kind = window };
        }
        else if (GuestReport is { } report) SchoolLifeSystems.OpenReportCard(state, 1, report);
        else if (GuestMusic != ActivityKind.None)
        {
            if (open?.Kind == GuestMusic) state.SchoolLife.ActiveByPlayer[1] = open;
            else if (GuestMusic == ActivityKind.Rhythm) SchoolLifeSystems.OpenRhythm(state, 1);
            else SchoolLifeSystems.OpenSongPicker(state, 1);
        }
        state.ToastMessage = ToastMessage;
        state.ToastTimer = ToastTimer;
        state.ZoneTransitionCounter = ZoneTransitionCounter;
        state.Callouts = Callouts;
        state.ActiveDialogueByPlayer[1] = GuestDialogue;
        state.ActiveEncounterId = ActiveEncounterId;
        state.Combat = Combat;
        state.Scene = Scene;
        state.Act1Victory = Act1Victory;
    }
}
