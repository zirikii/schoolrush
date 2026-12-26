namespace SchoolRush.Core;

public static class SuspicionSystem
{
    public static bool IsHighAlert(GameState state) => state.Suspicion >= Constants.HighAlertSuspicion;

    public static bool IsCoverBlown(GameState state) => state.Suspicion >= Constants.MaxSuspicion;

    public static bool Add(GameState state, float rawAmount, string reason, List<SimSoundEvent>? events = null)
    {
        if (rawAmount <= 0f) return false;
        events?.Add(SimSoundEvent.SuspicionUp);
        return Raise(state, rawAmount, reason, events);
    }

    private static bool Raise(GameState state, float rawAmount, string reason, List<SimSoundEvent>? events)
    {
        var blazerMult = SchoolLifeSystems.HasItem(state, "disguise_blazer") ? 0.80f : 1.0f;
        var scaled = rawAmount * SkillSystem.SuspicionGainMultiplier(SkillSystem.GetLevel(state, SkillId.Stealth)) * blazerMult * AcademicRecordSystem.SuspicionGainMultiplier(state);
        state.Suspicion = Math.Clamp(state.Suspicion + scaled, 0f, Constants.MaxSuspicion);
        if (state.Suspicion >= Constants.MaxSuspicion)
        {
            HandleCoverBlown(state, reason, events);
            return true;
        }
        return false;
    }

    public static void Reduce(GameState state, float amount)
    {
        if (amount <= 0f) return;
        state.Suspicion = Math.Clamp(state.Suspicion - amount, 0f, Constants.MaxSuspicion);
    }

    public static bool Tick(
        GameState state,
        float dt,
        bool allPlayersInSafeZone,
        bool anyPlayerOutPastCurfew,
        List<SimSoundEvent>? events = null)
    {
        if (dt <= 0f) return false;
        if (anyPlayerOutPastCurfew)
        {
            // Runs every tick, so it stays quiet; the curfew warning has already sounded the alert.
            return Raise(state, Constants.CurfewSuspicionPerSec * dt, "Caught wandering past 22:00 curfew", events);
        }

        var decay = allPlayersInSafeZone ? Constants.SafeZoneSuspicionDecayPerSec : Constants.BaseSuspicionDecayPerSec;
        var charmBonus = (SkillSystem.GetLevel(state, SkillId.Charm) - 1) * 0.08f;
        Reduce(state, (decay + charmBonus) * dt);
        return false;
    }

    /// <summary>
    /// Cover-blow reset: advances to the next morning in DormRoom with a stipend fine
    /// and a fresh incident entry, while preserving all permanent clues, skill levels,
    /// and completed story milestones.
    /// </summary>
    public static void HandleCoverBlown(GameState state, string reason, List<SimSoundEvent>? events = null)
    {
        state.CoverBlownCount++;
        AcademicRecordSystem.Earn(state, SubjectId.Conduct, -8f);
        state.Clock.SleepToMorning();
        state.Money = Math.Max(0, state.Money - Constants.CoverBlownFine);
        state.Suspicion = Constants.CoverBlownResetSuspicion;
        state.JanitorAlibiUsedToday = false;
        state.CurfewWarnedToday = false;
        state.ActiveEncounterId = null;

        var dorm = WillowCreekWorld.GetZone(ZoneId.DormRoom);
        for (var i = 0; i < state.Players.Count; i++)
        {
            var p = state.Players[i];
            p.Zone = ZoneId.DormRoom;
            p.WorldX = dorm.DefaultSpawnX + i * 1.1f;
            p.WorldY = dorm.DefaultSpawnY;
            p.Facing = Direction.S;
            p.Hp = MathF.Round(p.MaxHp * 0.75f);
            p.Stamina = MathF.Round(p.MaxStamina * 0.75f);
            p.PortalCooldown = Constants.PortalCooldownSeconds;
        }
        if (state.Sidekick.Recruited && state.Sidekick.Following)
        {
            state.Sidekick.Zone = ZoneId.DormRoom;
            state.Sidekick.WorldX = dorm.DefaultSpawnX - 1.2f;
            state.Sidekick.WorldY = dorm.DefaultSpawnY;
        }
        foreach (var npc in state.Npcs) npc.TalkedToday = false;
        state.ActiveDialogueByPlayer.Clear();
        state.SchoolLife.ActiveByPlayer.Clear();
        CurfewStealth.ResetForNewDay(state);
        SchoolLifeSystems.ResetForNewDay(state);
        state.ZoneTransitionCounter++;
        state.CaseBoard.IncidentLog.Add(
            $"Day {state.Clock.DayNumber - 1}: Cover nearly blown ({reason}). Uncle Lou spun a detention cover story (-${Constants.CoverBlownFine}).");
        state.ToastMessage = $"Cover blown! Uncle Lou bailed you out (-${Constants.CoverBlownFine}). Day reset in Dorm.";
        state.ToastTimer = 5f;
        events?.Add(SimSoundEvent.CoverBlown);
    }
}
