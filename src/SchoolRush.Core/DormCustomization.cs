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

/// <param name="Earned">What it takes to have one, or null when anybody may.</param>
/// <param name="HowToEarn">The same in a few words, to finish the sentence "Not yours yet: ...".</param>
public sealed record DormCatalogSpec(
    string ItemId,
    string Label,
    PropKind Kind,
    int CozyPoints,
    string BonusText,
    Func<GameState, bool>? Earned = null,
    string HowToEarn = "");

/// <summary>
/// Dorm Room 204 customization: placeable/upgradeable furniture, disguised clue corkboard,
/// secret contraband stash, cozy morning bonuses, and Mr. Pembrook's surprise inspections.
/// </summary>
public static partial class DormCustomization
{
    public const int TopTier = 3;
    public const string FairyLightsId = "dorm_fairy_lights";
    private const int CozyEnoughForLights = 8;

    public static readonly IReadOnlyList<DormCatalogSpec> PlaceableSpecs =
    [
        new("poster_band", "Indie Band Poster", PropKind.DormPoster, 1, "+1 Cozy, +5% Charm XP"),
        new("dorm_rug", "Plaid Reading Rug", PropKind.DormRug, 2, "+2 Cozy, +10 Morning Stamina"),
        new("dorm_lamp", "Brass Study Lamp", PropKind.DormLamp, 2, "+2 Cozy, +10 Morning Stamina"),
        new("study_desk_extra", "Compact Study Desk", PropKind.StudyDesk, 1, "Extra Study Desk (+Academics)"),
        new("punching_bag_extra", "Spare Training Bag", PropKind.PunchingBag, 1, "Extra Training Bag (+Combat)"),
        new("dorm_chamomile", "Potted Willow Chamomile", PropKind.ChamomilePot, 2, "+2 Cozy, grown by you",
            s => s.Garden.Harvested.Values.Sum() >= 3, "harvest 3 crops"),
        new("dorm_recital_poster", "Framed Recital Poster", PropKind.RecitalPoster, 2, "+2 Cozy, your name spelled right",
            s => s.Music.Ribbons.Count > 0, "win a ribbon at a recital"),
        new("dorm_honor_shelf", "Honor Roll Ribbon Shelf", PropKind.HonorRibbonShelf, 2, "+2 Cozy, dusted daily",
            s => AcademicRecordSystem.TermsOnHonorRoll(s) > 0, "make the Honor Roll"),
        new("dorm_bunny_cushion", "Plush Lop Bunny Cushion", PropKind.BunnyCushion, 3, "+3 Cozy, very good listener",
            s => s.Animals.Animals.Any(a => AnimalSystem.Spec(a.Id).Kind == AnimalKind.Bunny && AnimalSystem.Hearts(a) >= 3), "3 hearts with a bunny"),
        new(FairyLightsId, "Warm Dorm Fairy Lights", PropKind.FairyLights, 3, "+3 Cozy, lit after dark",
            s => ComputeCozyRating(s) >= CozyEnoughForLights, $"buy them from Tessa, or reach Cozy {CozyEnoughForLights}"),
        .. DormKeepsakes.All.Select(k => new DormCatalogSpec(k.ItemId, k.Label, k.Kind, DormKeepsakes.CozyPoints, k.BonusText, _ => false, k.HowToEarn))
    ];

    public static string DeskName(int tier) => tier switch { <= 1 => "Pine Study Desk", 2 => "Walnut Study Desk", _ => "Oak Scholar's Desk" };

    public static string BagName(int tier) => tier switch { <= 1 => "Punching Bag", 2 => "Crimson Heavy Bag", _ => "Pro Sparring Rig" };

    public static bool IsUnlocked(GameState state, DormCatalogSpec spec) =>
        spec.Earned == null || state.Dorm.OwnedDecorIds.Contains(spec.ItemId) || spec.Earned(state);

    /// <summary>Keeps whatever has just been earned for good, and says so once nothing else is being said.</summary>
    public static void UnlockEarnedDecor(GameState state, List<SimSoundEvent> events)
    {
        if (state.ToastMessage != null && state.ToastTimer > 0f) return;
        if (PlaceableSpecs.FirstOrDefault(s => s.Earned?.Invoke(state) == true && !state.Dorm.OwnedDecorIds.Contains(s.ItemId)) is not { } earned) return;
        state.Dorm.OwnedDecorIds.Add(earned.ItemId);
        (state.ToastMessage, state.ToastTimer) = ($"New for Dorm 204: {earned.Label}! [B] at home.", 4.5f);
        events.Add(SimSoundEvent.SkillUp);
    }

    public static DormCatalogSpec? GetSpec(PropKind kind) =>
        PlaceableSpecs.FirstOrDefault(s => s.Kind == kind);

    public static DormCatalogSpec? GetSpecById(string itemId) =>
        PlaceableSpecs.FirstOrDefault(s => s.ItemId == itemId);

    public static int ComputeCozyRating(GameState state)
    {
        var score = 0;
        foreach (var placement in state.DormDecor)
        {
            // The furniture the room comes with only counts for the bed and desk.
            if (IsStarter(placement) && placement.Kind is (PropKind.DormPoster or PropKind.PunchingBag)) continue;
            score += placement.Kind switch
            {
                PropKind.DormPoster => 1,
                PropKind.DormRug => 2,
                PropKind.DormLamp => 2,
                PropKind.Bed => 1,
                PropKind.StudyDesk => state.Dorm.StudyDeskTier,
                PropKind.PunchingBag => state.Dorm.PunchingBagTier,
                PropKind.ClueCorkboard or PropKind.SecretStash or PropKind.Wardrobe => 0,
                _ => GetSpec(placement.Kind)?.CozyPoints ?? 0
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
        Math.Min(35f, ComputeCozyRating(state) * 5f) + DormKeepsakes.MorningStamina(state);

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

    public static bool UpgradeStudyDesk(GameState state, List<SimSoundEvent>? events = null)
    {
        if (state.Dorm.StudyDeskTier >= TopTier) return false;
        state.Dorm.StudyDeskTier++;
        state.ToastMessage = $"{DeskName(state.Dorm.StudyDeskTier)} delivered to Dorm 204! (+{(int)((StudyXpMultiplier(state) - 1f) * 100)}% Academics XP)";
        state.ToastTimer = 3.5f;
        events?.Add(SimSoundEvent.SkillUp);
        return true;
    }

    public static bool UpgradePunchingBag(GameState state, List<SimSoundEvent>? events = null)
    {
        if (state.Dorm.PunchingBagTier >= TopTier) return false;
        state.Dorm.PunchingBagTier++;
        state.ToastMessage = $"{BagName(state.Dorm.PunchingBagTier)} delivered to Dorm 204! (+{(int)((CombatXpMultiplier(state) - 1f) * 100)}% Combat XP)";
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
        var friends = pembrook != null && pembrook.FriendshipHearts >= 2;
        var leniency = friends || AcademicRecordSystem.IsOnHonorRoll(state);
        var byHeart = state.Players.Any(p => p.IsConnected && RomanceSystem.IsPartner(state, p.PlayerId, NpcId.MrPembrook));
        var wavedThrough = byHeart || AcademicRecordSystem.PassesEveryInspection(state) && (corkExposed || contrabandExposed);

        float rawPenalty = 0f;
        if (corkExposed) rawPenalty += 24f;
        if (contrabandExposed) rawPenalty += 20f;

        if (rawPenalty <= 0f || wavedThrough)
        {
            AcademicRecordSystem.Earn(state, SubjectId.Conduct, 6f);
            state.Dorm.InspectionsPassed++;
            SkillSystem.AwardXp(state, SkillId.Charm, 15, events);
            SuspicionSystem.Reduce(state, 8f);
            var passed = new DormInspectionResult
            {
                DayNumber = state.Clock.DayNumber,
                Passed = true,
                CorkboardExposed = corkExposed,
                ContrabandExposed = contrabandExposed,
                CharmMitigated = false,
                PembrookLeniencyApplied = leniency,
                SuspicionAdded = 0f,
                Summary = byHeart ? "Mr. Pembrook knocked, looked only at you, and signed the form on the door frame. (+15 Charm, -8 Suspicion)"
                    : wavedThrough
                    ? "Mr. Pembrook put his head round the door, saw a name from the Dean's List, and left whistling. (+15 Charm, -8 Suspicion)"
                    : "Mr. Pembrook checked Dorm 204 and found only tidy textbooks and a band poster! (+15 Charm, -8 Suspicion)"
            };
            state.Dorm.LastInspection = passed;
            state.ToastMessage = byHeart ? "Inspection passed, without looking. (+15 Charm, -8 Suspicion)"
                : wavedThrough
                ? "\"Dean's List? Carry on.\" Mr. Pembrook didn't even look."
                : "Passed Mr. Pembrook's surprise dorm inspection! (-8 Suspicion)";
            state.ToastTimer = 4f;
            events?.Add(SimSoundEvent.Interact);
            if (byHeart) RomanceTalk.SayPassed(state, playerId, pembrook!);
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
        AcademicRecordSystem.Earn(state, SubjectId.Conduct, -6f);
        var before = state.Suspicion;
        SuspicionSystem.Add(state, rawPenalty, "Failed Mr. Pembrook's surprise dorm inspection", events);
        var actualAdded = Math.Max(0f, state.Suspicion - before);

        var reasons = new List<string>();
        if (corkExposed) reasons.Add("undisguised Clue Corkboard");
        if (contrabandExposed) reasons.Add("unhidden contraband");
        var reasonStr = string.Join(" and ", reasons);
        var charmNote = charmMitigated ? " Your quick Charm excuse cut the heat in half!" : "";
        var leniencyNote = friends ? " (Pembrook went easy thanks to your friendship.)"
            : leniency ? " (Pembrook went easy on a name from the Honor Roll.)" : "";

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
}
