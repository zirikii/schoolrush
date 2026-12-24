namespace SchoolRush.Core;

public sealed class DormState
{
    public bool CorkboardDisguised { get; set; }
    public bool SecretStashHidden { get; set; } = true;
    public int StudyDeskTier { get; set; } = 1;
    public int PunchingBagTier { get; set; } = 1;
    public int LastInspectionDay { get; set; }
    public int InspectionsPassed { get; set; }
    public int InspectionsFailed { get; set; }
    public List<string> OwnedDecorIds { get; set; } = ["poster_band"];
    public DormInspectionResult? LastInspection { get; set; }
}

public sealed class DormInspectionResult
{
    public int DayNumber { get; set; }
    public bool Passed { get; set; }
    public bool CorkboardExposed { get; set; }
    public bool ContrabandExposed { get; set; }
    public bool CharmMitigated { get; set; }
    public bool PembrookLeniencyApplied { get; set; }
    public float SuspicionAdded { get; set; }
    public string Summary { get; set; } = "";
}

public sealed record DormCatalogSpec(
    string ItemId,
    string Label,
    PropKind Kind,
    int TileW,
    int TileH,
    bool Solid,
    int CozyPoints,
    string BonusText);

/// <summary>
/// Dorm Room 204 customization: placeable/upgradeable furniture, disguised clue corkboard,
/// secret contraband stash, cozy morning bonuses, and Mr. Pembrook's surprise inspections.
/// </summary>
public static class DormCustomization
{
    public static readonly IReadOnlyList<DormCatalogSpec> PlaceableSpecs =
    [
        new("poster_band", "Indie Band Poster", PropKind.DormPoster, 1, 1, false, 1, "+1 Cozy, +5% Charm XP"),
        new("dorm_rug", "Plaid Reading Rug", PropKind.DormRug, 2, 2, false, 2, "+2 Cozy, +10 Morning Stamina"),
        new("dorm_lamp", "Brass Study Lamp", PropKind.DormLamp, 1, 1, true, 2, "+2 Cozy, +10 Morning Stamina"),
        new("study_desk_extra", "Compact Study Desk", PropKind.StudyDesk, 2, 1, true, 1, "Extra Study Desk (+Academics)"),
        new("punching_bag_extra", "Spare Training Bag", PropKind.PunchingBag, 1, 1, true, 1, "Extra Training Bag (+Combat)")
    ];

    public static DormCatalogSpec? GetSpec(PropKind kind) =>
        PlaceableSpecs.FirstOrDefault(s => s.Kind == kind);

    public static DormCatalogSpec? GetSpecById(string itemId) =>
        PlaceableSpecs.FirstOrDefault(s => s.ItemId == itemId);

    public static int ComputeCozyRating(GameState state)
    {
        var score = 0;
        foreach (var placement in state.DormDecor)
        {
            score += placement.Kind switch
            {
                PropKind.DormPoster => 1,
                PropKind.DormRug => 2,
                PropKind.DormLamp => 2,
                PropKind.Bed => 1,
                PropKind.StudyDesk => state.Dorm.StudyDeskTier,
                PropKind.PunchingBag => state.Dorm.PunchingBagTier,
                PropKind.ClueCorkboard or PropKind.SecretStash or PropKind.Wardrobe => 0,
                _ => 0
            };
        }
        return score;
    }

    public static float StudyXpMultiplier(GameState state) =>
        1f + (Math.Clamp(state.Dorm.StudyDeskTier, 1, 3) - 1) * 0.30f;

    public static int StudyKnowledgeBonus(GameState state) =>
        (Math.Clamp(state.Dorm.StudyDeskTier, 1, 3) - 1) * 8;

    public static float CombatXpMultiplier(GameState state) =>
        1f + (Math.Clamp(state.Dorm.PunchingBagTier, 1, 3) - 1) * 0.30f;

    public static float MorningStaminaBonus(GameState state) =>
        Math.Min(35f, ComputeCozyRating(state) * 5f);

    public static float CharmXpMultiplier(GameState state) =>
        1f + Math.Min(0.30f, ComputeCozyRating(state) * 0.04f);

    public static bool HasContraband(GameState state) =>
        state.Inventory.Any(i => i.IsContraband && i.Quantity > 0);

    public static bool HasUnhiddenContraband(GameState state) =>
        HasContraband(state) && !state.Dorm.SecretStashHidden;

    public static void MarkContrabandAcquired(GameState state)
    {
        // Newly bought contraband sits out in the open until stashed in the Secret Stash Trunk.
        state.Dorm.SecretStashHidden = false;
    }

    public static bool ToggleCorkboardDisguise(GameState state, int playerId, List<SimSoundEvent>? events = null)
    {
        state.Dorm.CorkboardDisguised = !state.Dorm.CorkboardDisguised;
        var p = state.GetPlayer(playerId);
        var label = state.Dorm.CorkboardDisguised
            ? "Corkboard disguised as band poster!"
            : "Case Corkboard revealed!";
        state.ToastMessage = label;
        state.ToastTimer = 3.2f;
        state.Callouts.Add(new FloatingCallout
        {
            Zone = ZoneId.DormRoom,
            WorldX = p.WorldX,
            WorldY = p.WorldY - 0.5f,
            Text = state.Dorm.CorkboardDisguised ? "Disguised!" : "Revealed!",
            ColorHex = state.Dorm.CorkboardDisguised ? "#7FD87E" : "#E8B854"
        });
        events?.Add(SimSoundEvent.Interact);
        return state.Dorm.CorkboardDisguised;
    }

    public static bool ToggleSecretStash(GameState state, int playerId, List<SimSoundEvent>? events = null)
    {
        state.Dorm.SecretStashHidden = !state.Dorm.SecretStashHidden;
        var p = state.GetPlayer(playerId);
        var count = state.Inventory.Where(i => i.IsContraband).Sum(i => i.Quantity);
        state.ToastMessage = state.Dorm.SecretStashHidden
            ? $"Tucked {count} contraband item(s) under the false trunk floor."
            : "Opened Secret Stash trunk (contraband exposed to inspections!).";
        state.ToastTimer = 3.4f;
        state.Callouts.Add(new FloatingCallout
        {
            Zone = ZoneId.DormRoom,
            WorldX = p.WorldX,
            WorldY = p.WorldY - 0.5f,
            Text = state.Dorm.SecretStashHidden ? "Stash Hidden" : "Stash Open",
            ColorHex = state.Dorm.SecretStashHidden ? "#7FD87E" : "#F28C52"
        });
        events?.Add(SimSoundEvent.Interact);
        return state.Dorm.SecretStashHidden;
    }

    public static bool CanPlaceAt(GameState state, PropKind kind, int tileX, int tileY, out string reason)
    {
        var spec = GetSpec(kind);
        var w = spec?.TileW ?? 1;
        var h = spec?.TileH ?? 1;
        var dorm = WillowCreekWorld.GetZone(ZoneId.DormRoom);

        if (tileX < 2 || tileY < 2 || tileX + w > dorm.Width - 2 || tileY + h > dorm.Height - 2)
        {
            reason = "Out of Dorm Room floor bounds.";
            return false;
        }

        // Keep doorway to hallway & default spawn clear.
        var rect = new WorldRect(tileX, tileY, w, h);
        var doorClearance = new WorldRect(12, 4, 3, 4);
        var spawnClearance = new WorldRect(4, 5, 2, 2);
        if (rect.Intersects(doorClearance))
        {
            reason = "Keep the hallway doorway clear.";
            return false;
        }
        if ((spec?.Solid ?? true) && rect.Intersects(spawnClearance))
        {
            reason = "Cannot block the dorm entry spot.";
            return false;
        }

        // Avoid overlapping fixed dorm props.
        foreach (var prop in dorm.Props)
        {
            var pr = new WorldRect(prop.TileX, prop.TileY, prop.TileW, prop.TileH);
            if (rect.Intersects(pr))
            {
                reason = $"Overlaps {prop.Label}.";
                return false;
            }
        }

        // Avoid overlapping existing custom dorm placements.
        foreach (var placed in state.DormDecor)
        {
            if (placed.Id.StartsWith("starter_", StringComparison.Ordinal)) continue;
            var ps = GetSpec(placed.Kind);
            var pr = new WorldRect(placed.TileX, placed.TileY, ps?.TileW ?? 1, ps?.TileH ?? 1);
            if (rect.Intersects(pr))
            {
                reason = "Space already occupied by dorm decor.";
                return false;
            }
        }

        reason = "";
        return true;
    }

    public static bool TryPlaceItem(
        GameState state,
        PropKind kind,
        int tileX,
        int tileY,
        out string message,
        List<SimSoundEvent>? events = null)
    {
        if (!CanPlaceAt(state, kind, tileX, tileY, out message))
        {
            events?.Add(SimSoundEvent.Error);
            return false;
        }

        var placement = new DormPlacement
        {
            Id = $"custom_{kind.ToString().ToLowerInvariant()}_{tileX}_{tileY}_{state.DormDecor.Count}",
            Kind = kind,
            TileX = tileX,
            TileY = tileY,
            Facing = Direction.S
        };
        state.DormDecor.Add(placement);
        message = $"Placed {GetSpec(kind)?.Label ?? kind.ToString()} at ({tileX},{tileY})! Cozy rating: {ComputeCozyRating(state)}.";
        state.ToastMessage = message;
        state.ToastTimer = 3f;
        events?.Add(SimSoundEvent.Interact);
        return true;
    }

    public static bool RemovePlacement(GameState state, string placementId)
    {
        if (placementId.StartsWith("starter_", StringComparison.Ordinal)) return false;
        return state.DormDecor.RemoveAll(d => d.Id == placementId) > 0;
    }

    public static bool UpgradeStudyDesk(GameState state, List<SimSoundEvent>? events = null)
    {
        if (state.Dorm.StudyDeskTier >= 3) return false;
        state.Dorm.StudyDeskTier++;
        state.ToastMessage = $"Dorm Study Desk upgraded to Tier {state.Dorm.StudyDeskTier}! (+{(int)((StudyXpMultiplier(state) - 1f) * 100)}% Academics XP)";
        state.ToastTimer = 3.5f;
        events?.Add(SimSoundEvent.SkillUp);
        return true;
    }

    public static bool UpgradePunchingBag(GameState state, List<SimSoundEvent>? events = null)
    {
        if (state.Dorm.PunchingBagTier >= 3) return false;
        state.Dorm.PunchingBagTier++;
        state.ToastMessage = $"Dorm Punching Bag upgraded to Tier {state.Dorm.PunchingBagTier}! (+{(int)((CombatXpMultiplier(state) - 1f) * 100)}% Combat XP)";
        state.ToastTimer = 3.5f;
        events?.Add(SimSoundEvent.SkillUp);
        return true;
    }

    public static void ApplyMorningBonuses(GameState state)
    {
        var bonus = MorningStaminaBonus(state);
        if (bonus <= 0f) return;
        foreach (var p in state.Players)
        {
            p.MaxStamina = SkillSystem.MaxStaminaFor(
                SkillSystem.GetLevel(state, SkillId.Combat),
                SkillSystem.GetLevel(state, SkillId.Academics)) + bonus;
            p.Stamina = p.MaxStamina;
        }
    }

    public static bool ShouldTriggerSurpriseInspection(GameState state)
    {
        if (state.Clock.DayNumber <= 1) return false;
        if (state.Dorm.LastInspectionDay == state.Clock.DayNumber) return false;
        var periodic = state.Clock.DayNumber % 3 == 0;
        var highSuspicion = state.Suspicion >= 40f;
        return periodic || highSuspicion;
    }

    public static DormInspectionResult RunSurpriseInspection(
        GameState state,
        int playerId,
        bool attemptCharmTalk,
        List<SimSoundEvent>? events = null)
    {
        state.Dorm.LastInspectionDay = state.Clock.DayNumber;
        var corkExposed = !state.Dorm.CorkboardDisguised;
        var contrabandExposed = HasUnhiddenContraband(state);
        var pembrook = state.Npcs.FirstOrDefault(n => n.Id == NpcId.MrPembrook);
        var leniency = pembrook != null && pembrook.FriendshipHearts >= 2;

        float rawPenalty = 0f;
        if (corkExposed) rawPenalty += 24f;
        if (contrabandExposed) rawPenalty += 20f;

        if (rawPenalty <= 0f)
        {
            state.Dorm.InspectionsPassed++;
            SkillSystem.AwardXp(state, SkillId.Charm, 15, events);
            SuspicionSystem.Reduce(state, 8f);
            var passed = new DormInspectionResult
            {
                DayNumber = state.Clock.DayNumber,
                Passed = true,
                CorkboardExposed = false,
                ContrabandExposed = false,
                CharmMitigated = false,
                PembrookLeniencyApplied = leniency,
                SuspicionAdded = 0f,
                Summary = "Mr. Pembrook checked Dorm 204 and found only tidy textbooks and a band poster! (+15 Charm, -8 Suspicion)"
            };
            state.Dorm.LastInspection = passed;
            state.ToastMessage = "Passed Mr. Pembrook's surprise dorm inspection! (-8 Suspicion)";
            state.ToastTimer = 4f;
            events?.Add(SimSoundEvent.Interact);
            return passed;
        }

        if (leniency) rawPenalty = Math.Max(6f, rawPenalty - 10f);

        var charmMitigated = false;
        if (attemptCharmTalk && (SkillSystem.PassesCheck(state, SkillId.Charm, 3) || (pembrook?.FriendshipHearts >= 4)))
        {
            charmMitigated = true;
            rawPenalty *= 0.5f;
            SkillSystem.AwardXp(state, SkillId.Charm, 12, events);
        }

        state.Dorm.InspectionsFailed++;
        var before = state.Suspicion;
        SuspicionSystem.Add(state, rawPenalty, "Failed Mr. Pembrook's surprise dorm inspection", events);
        var actualAdded = Math.Max(0f, state.Suspicion - before);

        var reasons = new List<string>();
        if (corkExposed) reasons.Add("undisguised Clue Corkboard");
        if (contrabandExposed) reasons.Add("unhidden contraband");
        var reasonStr = string.Join(" and ", reasons);
        var charmNote = charmMitigated ? " Your quick Charm excuse cut the heat in half!" : "";
        var leniencyNote = leniency ? " (Pembrook went easy thanks to your friendship.)" : "";

        var result = new DormInspectionResult
        {
            DayNumber = state.Clock.DayNumber,
            Passed = false,
            CorkboardExposed = corkExposed,
            ContrabandExposed = contrabandExposed,
            CharmMitigated = charmMitigated,
            PembrookLeniencyApplied = leniency,
            SuspicionAdded = actualAdded,
            Summary = $"Surprise Dorm Inspection! Mr. Pembrook spotted {reasonStr}.{charmNote}{leniencyNote}"
        };
        state.Dorm.LastInspection = result;
        state.ToastMessage = result.Summary;
        state.ToastTimer = 4.8f;
        return result;
    }

    public static List<WorldRect> GetCustomDormColliders(GameState state)
    {
        var list = new List<WorldRect>();
        foreach (var d in state.DormDecor)
        {
            if (d.Id.StartsWith("starter_", StringComparison.Ordinal)) continue;
            var spec = GetSpec(d.Kind);
            if (spec == null || !spec.Solid) continue;
            list.Add(WorldGeometry.PropCollider(d.TileX, d.TileY, spec.TileW, spec.TileH));
        }
        return list;
    }
}
