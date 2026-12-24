namespace SchoolRush.Core;

public sealed class ClueEntry
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    public ZoneId FoundZone { get; set; }
    public int FoundDay { get; set; }
    public int DiscoveredByPlayerId { get; set; }
}

public sealed class MilestoneNode
{
    public MilestoneId Id { get; set; }
    public int Order { get; set; }
    public string Title { get; set; } = "";
    public string ObjectiveText { get; set; } = "";
    public ZoneId TargetZone { get; set; }
    public MilestoneId? RequiredPrevious { get; set; }
    public List<string> RequiredClues { get; set; } = [];
    public Dictionary<SkillId, int> RequiredSkills { get; set; } = [];
    public bool Completed { get; set; }
    public int? CompletedDay { get; set; }
    public List<int> CompletedByPlayers { get; set; } = [];
    public bool TagTeamBonus { get; set; }
}

public sealed class ObjectiveCreditEntry
{
    public string Key { get; set; } = "";
    public ZoneId Zone { get; set; }
    public List<int> PlayerIds { get; set; } = [];
    public bool TagTeamed { get; set; }
}

public sealed class CaseBoardState
{
    public List<ClueEntry> Clues { get; set; } = [];
    public List<MilestoneNode> Milestones { get; set; } = [];
    public List<string> IncidentLog { get; set; } = [];
    public List<ObjectiveCreditEntry> ObjectiveCredits { get; set; } = [];
    public MilestoneId PinnedMilestoneId { get; set; } = MilestoneId.TransferArrival;
    public bool CombatReady { get; set; }
}

public static class CaseBoard
{
    public static CaseBoardState CreateAct1Board() => new()
    {
        PinnedMilestoneId = MilestoneId.TransferArrival,
        Milestones =
        [
            new MilestoneNode
            {
                Id = MilestoneId.TransferArrival,
                Order = 1,
                Title = "New Kid on Campus",
                ObjectiveText = "Inspect your Dorm Clue Corkboard or step out into the Classrooms Hallway.",
                TargetZone = ZoneId.DormRoom
            },
            new MilestoneNode
            {
                Id = MilestoneId.HandlerBriefing,
                Order = 2,
                Title = "Mop Bucket Briefing",
                ObjectiveText = "Find your handler Uncle Lou by the Janitor Closet in Classrooms Hallway.",
                TargetZone = ZoneId.ClassroomsHallway,
                RequiredPrevious = MilestoneId.TransferArrival
            },
            new MilestoneNode
            {
                Id = MilestoneId.CaughtCheating,
                Order = 3,
                Title = "Red Pen Radar",
                ObjectiveText = "Report to Homeroom 2B and talk to Ms. Evelyn Mercer (try not to blow cover).",
                TargetZone = ZoneId.ClassroomsHallway,
                RequiredPrevious = MilestoneId.HandlerBriefing,
                RequiredClues = ["badge_stolen"]
            },
            new MilestoneNode
            {
                Id = MilestoneId.CoverForSidekick,
                Order = 4,
                Title = "Take the Heat",
                ObjectiveText = "Talk to classmate Danny Okafor and cover for him to earn a loyal sidekick.",
                TargetZone = ZoneId.ClassroomsHallway,
                RequiredPrevious = MilestoneId.CaughtCheating,
                RequiredClues = ["mercer_probation"]
            },
            new MilestoneNode
            {
                Id = MilestoneId.EarlyBullyBeatdown,
                Order = 5,
                Title = "Courtyard Ambush",
                ObjectiveText = "Follow Danny's locker tip into the Courtyard and confront Rocco Kowalski.",
                TargetZone = ZoneId.Courtyard,
                RequiredPrevious = MilestoneId.CoverForSidekick,
                RequiredClues = ["locker_whisper"]
            },
            new MilestoneNode
            {
                Id = MilestoneId.TrainAndLevelUp,
                Order = 6,
                Title = "Training Montage",
                ObjectiveText = "Train at your own pace: reach Combat Lv 2 AND (Investigation Lv 2 or Stealth Lv 2).",
                TargetZone = ZoneId.DormRoom,
                RequiredPrevious = MilestoneId.EarlyBullyBeatdown,
                RequiredClues = ["rocco_turf"],
                RequiredSkills = new Dictionary<SkillId, int> { [SkillId.Combat] = 2 }
            },
            new MilestoneNode
            {
                Id = MilestoneId.RooftopShowdown,
                Order = 7,
                Title = "Showdown on the Roof",
                ObjectiveText = "Head to the Rooftop sparring mat and challenge Rocco to a fair rematch.",
                TargetZone = ZoneId.Rooftop,
                RequiredPrevious = MilestoneId.TrainAndLevelUp,
                RequiredSkills = new Dictionary<SkillId, int> { [SkillId.Combat] = 2 }
            },
            new MilestoneNode
            {
                Id = MilestoneId.GangLeaderLead,
                Order = 8,
                Title = "Inside the Red Chalk Shed",
                ObjectiveText = "Enter the Gang Hangout behind the Courtyard hedge and inspect the Badge Lockbox.",
                TargetZone = ZoneId.GangHangout,
                RequiredPrevious = MilestoneId.RooftopShowdown,
                RequiredClues = ["viper_shed"]
            },
            new MilestoneNode
            {
                Id = MilestoneId.SchoolFairFinale,
                Order = 9,
                Title = "Chaos at the School Fair",
                ObjectiveText = "Confront Victor 'Viper' Crane at the Courtyard Fairground Arch to recover the badge!",
                TargetZone = ZoneId.Courtyard,
                RequiredPrevious = MilestoneId.GangLeaderLead,
                RequiredClues = ["fair_maze_map"]
            }
        ]
    };

    public static MilestoneNode? GetMilestone(CaseBoardState board, MilestoneId id) =>
        board.Milestones.FirstOrDefault(m => m.Id == id);

    public static MilestoneNode ActiveMilestone(CaseBoardState board)
    {
        var pinned = GetMilestone(board, board.PinnedMilestoneId);
        if (pinned != null && !pinned.Completed) return pinned;
        return board.Milestones.FirstOrDefault(m => !m.Completed) ?? board.Milestones[^1];
    }

    public static bool IsCompleted(CaseBoardState board, MilestoneId id) =>
        GetMilestone(board, id)?.Completed == true;

    public static bool HasClue(CaseBoardState board, string clueId) =>
        board.Clues.Any(c => c.Id == clueId);

    public static bool AddClue(
        GameState state,
        string id,
        string title,
        string summary,
        ZoneId zone,
        int playerId,
        List<SimSoundEvent>? events = null)
    {
        if (HasClue(state.CaseBoard, id)) return false;
        state.CaseBoard.Clues.Add(new ClueEntry
        {
            Id = id,
            Title = title,
            Summary = summary,
            FoundZone = zone,
            FoundDay = state.Clock.DayNumber,
            DiscoveredByPlayerId = playerId
        });
        CreditObjective(state, playerId, "clue:" + id, zone);
        SkillSystem.AwardXp(state, SkillId.Investigation, 18, events);
        events?.Add(SimSoundEvent.ClueFound);
        return true;
    }

    public static bool CanComplete(GameState state, MilestoneId id)
    {
        var node = GetMilestone(state.CaseBoard, id);
        if (node == null || node.Completed) return false;
        if (node.RequiredPrevious != null && !IsCompleted(state.CaseBoard, node.RequiredPrevious.Value))
            return false;
        foreach (var clue in node.RequiredClues)
        {
            if (!HasClue(state.CaseBoard, clue)) return false;
        }
        foreach (var req in node.RequiredSkills)
        {
            if (!SkillSystem.PassesCheck(state, req.Key, req.Value)) return false;
        }
        if (id == MilestoneId.TrainAndLevelUp)
        {
            var hasIntelOrSneak =
                SkillSystem.PassesCheck(state, SkillId.Investigation, 2) ||
                SkillSystem.PassesCheck(state, SkillId.Stealth, 2);
            if (!hasIntelOrSneak) return false;
        }
        if (id == MilestoneId.SchoolFairFinale && state.CaseBoard.Clues.Count < 4)
            return false;
        return true;
    }

    /// <summary>
    /// Credits an objective or clue on the shared Case Board.
    /// Supports both split-zone co-op (each player completes work in different zones)
    /// and tag-team co-op (both players in the same zone share a tag-team bonus).
    /// </summary>
    public static bool CreditObjective(GameState state, int playerId, string objectiveKey, ZoneId zone)
    {
        var entry = state.CaseBoard.ObjectiveCredits.FirstOrDefault(e => e.Key == objectiveKey);
        if (entry == null)
        {
            entry = new ObjectiveCreditEntry { Key = objectiveKey, Zone = zone };
            state.CaseBoard.ObjectiveCredits.Add(entry);
        }
        if (!entry.PlayerIds.Contains(playerId)) entry.PlayerIds.Add(playerId);

        var tagTeam = false;
        foreach (var other in state.Players)
        {
            if (other.PlayerId != playerId && other.IsConnected && other.Zone == zone)
            {
                if (!entry.PlayerIds.Contains(other.PlayerId)) entry.PlayerIds.Add(other.PlayerId);
                entry.TagTeamed = true;
                tagTeam = true;
            }
        }
        return tagTeam;
    }

    public static bool CompleteMilestone(
        GameState state,
        MilestoneId id,
        int actorPlayerId,
        List<SimSoundEvent>? events = null)
    {
        if (!CanComplete(state, id)) return false;
        var node = GetMilestone(state.CaseBoard, id)!;
        var actor = state.GetPlayer(actorPlayerId);
        var tagTeam = CreditObjective(state, actorPlayerId, "milestone:" + id, actor.Zone);

        node.Completed = true;
        node.CompletedDay = state.Clock.DayNumber;
        if (!node.CompletedByPlayers.Contains(actorPlayerId)) node.CompletedByPlayers.Add(actorPlayerId);
        if (tagTeam)
        {
            foreach (var p in state.Players.Where(p => p.IsConnected && p.Zone == actor.Zone))
            {
                if (!node.CompletedByPlayers.Contains(p.PlayerId)) node.CompletedByPlayers.Add(p.PlayerId);
            }
            node.TagTeamBonus = true;
            state.Money += 20;
            SkillSystem.AwardXp(state, SkillId.Charm, 15, events);
        }

        state.Money += 25;
        if (id == MilestoneId.TrainAndLevelUp) state.CaseBoard.CombatReady = true;
        if (id == MilestoneId.SchoolFairFinale) state.WorldFlags.Add("act1_complete");

        var next = state.CaseBoard.Milestones.FirstOrDefault(m => !m.Completed);
        if (next != null) state.CaseBoard.PinnedMilestoneId = next.Id;
        state.ToastMessage = tagTeam
            ? $"Milestone complete (Co-op Tag-Team +$20): {node.Title}"
            : $"Milestone complete: {node.Title}";
        state.ToastTimer = 4.5f;
        events?.Add(SimSoundEvent.MilestoneComplete);
        return true;
    }

    public static int CompletedCount(CaseBoardState board) => board.Milestones.Count(m => m.Completed);
}
