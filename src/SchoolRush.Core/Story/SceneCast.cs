namespace SchoolRush.Core;

/// <summary>Who can speak or stand in a scene, by the short key the scripts use.</summary>
public static class SceneCast
{
    /// <summary>The player who leads the scene, and their co-op partner.</summary>
    public const string You = "you";
    public const string Partner = "partner";

    public const string Lou = "lou";
    public const string LouRadio = "lou_radio";
    public const string Mercer = "mercer";
    public const string Danny = "danny";
    public const string DannyWhisper = "danny_whisper";
    public const string Pembrook = "pembrook";
    public const string Nadia = "nadia";
    public const string Tessa = "tessa";
    public const string Victor = "victor";
    public const string Vance = "vance";
    public const string Kid = "kid";
    public const string ProudVisitor = "visitor_8";
    public const string TubaPlayer = "tuba_player";
    public const string Drummer = "drummer";
    public const string Trumpeter = "trumpeter";
    public const string Thief = "thief";
    public const string Stand = "stand";
    public const string Trunk = "trunk";
    public const string Rocco = "rocco";
    public const string FirstYear = "first_year";
    public const string Viper = "viper";
    public const string Boulder = "boulder";
    public const string Flash = "flash";
    public const string Ledger = "ledger";
    public const string LookOut = "look_out";
    public const string Runner = "runner";
    public const string Clara = "clara";
    public const string Julian = "julian";

    public static readonly CastLook Mascot = new(CastSheet.Story, 0);
    public static readonly CastLook VictorLook = new(CastSheet.Story, 6);
    public static readonly CastLook BoulderLook = new(CastSheet.Crew, 0);
    public static readonly CastLook FlashLook = new(CastSheet.Crew, 1);
    public static readonly CastLook LedgerLook = new(CastSheet.Crew, 2);

    public sealed record Member(string Name, string Role, CastLook Look, NpcId? Npc = null);

    public static CastLook LookOf(SetPiece piece) => new(CastSheet.SetPiece, (int)piece);

    public static Member Get(string key) => key switch
    {
        Lou => new("Uncle Lou", "Handler / Janitor", new(CastSheet.Act1, 2), NpcId.UncleLou),
        LouRadio => new("Uncle Lou", "On the radio", new(CastSheet.Act1, 2)),
        Mercer => new("Ms. Mercer", "Homeroom Teacher", new(CastSheet.Act1, 3), NpcId.MsMercer),
        Danny => new("Danny Okafor", "Photo Club", new(CastSheet.Act1, 4), NpcId.Danny),
        DannyWhisper => new("Danny Okafor", "Whispering", new(CastSheet.Act1, 4)),
        Pembrook => new("Mr. Pembrook", "Dorm Warden", new(CastSheet.Act1, 6), NpcId.MrPembrook),
        Nadia => new("Nadia Al-Mansoor", "Welcome Committee (all of it)", new(CastSheet.Act1, 8), NpcId.Nadia),
        Tessa => new("Tessa Nguyen", "Supply Exchange", new(CastSheet.Act1, 7), NpcId.Tessa),
        Rocco => new("Rocco Kowalski", "Varsity Bully", new(CastSheet.Act1, 5), NpcId.Rocco),
        FirstYear => new("Pip", "First-year", new(CastSheet.Story, 8)),
        Victor => new("Victor Crane", "Senior", VictorLook, NpcId.ViperCrane),
        Viper => new("Viper Crane", "Used to be Victor", new(CastSheet.Act1, 9), NpcId.ViperCrane),
        Boulder => new("Boulder", "Viper's crew", BoulderLook),
        Flash => new("Flash", "Viper's crew", FlashLook),
        Ledger => new("Ledger", "Viper's crew. Keeps the book.", LedgerLook),
        LookOut => new("Look-Out", "Started on Tuesday", FlashLook),
        Clara => new("Clara Osei", "School Garden Keeper", new(CastSheet.Romance, 0), NpcId.Clara),
        Julian => new("Julian Brooks", "Music Director", new(CastSheet.Romance, 1), NpcId.Julian),
        Runner => new("Runner", "Started this morning", BoulderLook),
        Vance => new("Chief Vance", "Chief of Police", new(CastSheet.Story, 5)),
        Kid => new("Small Visitor", "Age seven", new(CastSheet.Story, 7)),
        ProudVisitor => new("Proud Visitor", "Here since nine", new(CastSheet.School, 8)),
        TubaPlayer => new("Tuba Player", "Marching band", new(CastSheet.Story, 2)),
        Drummer => new("Drummer", "Marching band", new(CastSheet.Story, 3)),
        Trumpeter => new("Trumpeter", "Marching band", new(CastSheet.Story, 4)),
        Thief => new("???", "", new(CastSheet.Story, 1)),
        Stand => new("", "", LookOf(SetPiece.BadgeStand)),
        Trunk => new("", "", LookOf(SetPiece.Trunk)),
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null)
    };

    /// <summary>What everyone calls a player. Nobody knows who is inside the police dog until the head comes off.</summary>
    public static string NameOf(GameState state, PlayerState player) =>
        state.Scene is not { Costume: SceneCostume.Mascot } ? player.Name
        : player.PlayerId == 0 ? "Dog Mascot"
        : $"Dog Mascot {player.PlayerId + 1}";

    /// <summary>
    /// How the players know someone so far. Everyone thinks Victor Crane is a helpful senior until they find him in
    /// the Red Chalk shed.
    /// </summary>
    public static (string Name, string Role, CastLook Look) KnownAs(GameState state, NpcState npc)
    {
        if (npc.Id == NpcId.ViperCrane && !IsViperUnmasked(state))
        {
            var victor = Get(Victor);
            return (victor.Name, victor.Role, victor.Look);
        }
        return (npc.Name, npc.Role, new(npc.Id is NpcId.Clara or NpcId.Julian ? CastSheet.Romance : CastSheet.Act1, npc.SpriteRow));
    }

    /// <summary>What the player calls someone. The staff who are always Mr. and Ms. stay that way.</summary>
    public static string ShortName(NpcState npc) => npc.Id is NpcId.MsMercer or NpcId.MrPembrook or NpcId.UncleLou ? npc.Name : npc.Name.Split(' ')[0];

    /// <summary>The key a friend, or not quite a friend, speaks under outside the scenes.</summary>
    public static string KeyOf(GameState state, NpcId id) => id switch
    {
        NpcId.UncleLou => Lou,
        NpcId.MsMercer => Mercer,
        NpcId.Danny => Danny,
        NpcId.Rocco => Rocco,
        NpcId.MrPembrook => Pembrook,
        NpcId.Tessa => Tessa,
        NpcId.Nadia => Nadia,
        NpcId.ViperCrane => IsViperUnmasked(state) ? Viper : Victor,
        NpcId.Clara => Clara,
        NpcId.Julian => Julian,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
    };

    public static bool IsViperUnmasked(GameState state) =>
        StoryPlan.Played(state, SceneId.InsideTheShed) || CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.GangLeaderLead);

    /// <summary>Where the cast page says someone is. Nobody can be looked up while the story keeps them out of sight.</summary>
    public static string WhereIs(GameState state, NpcState npc) =>
        npc.Zone != WillowCreekWorld.OutOfSight.Zone ? WillowCreekWorld.GetZone(npc.Zone).DisplayName
        : npc.Id == NpcId.ViperCrane && !IsViperUnmasked(state) ? "Around campus"
        : StoryPlan.FairIsHoldingOut(state) && npc.Id != NpcId.ViperCrane ? "At the fair"
        : "Nobody has seen them";
}
