namespace SchoolRush.Core;

public sealed class SkillProgress
{
    public int Level { get; set; } = 1;
    public int Xp { get; set; }

    public int XpToNext => Constants.XpForLevel(Level);
    public float ProgressRatio => Level >= Constants.MaxSkillLevel ? 1f : Math.Clamp(Xp / (float)Math.Max(1, XpToNext), 0f, 1f);
}

public static class SkillSystem
{
    public static readonly SkillId[] AllSkills =
    [
        SkillId.Academics,
        SkillId.Combat,
        SkillId.Stealth,
        SkillId.Investigation,
        SkillId.Charm
    ];

    public static Dictionary<SkillId, SkillProgress> CreateDefault() =>
        AllSkills.ToDictionary(s => s, _ => new SkillProgress());

    public static int GetLevel(GameState state, SkillId skill) =>
        state.Skills.TryGetValue(skill, out var progress) ? progress.Level : 1;

    public static bool PassesCheck(GameState state, SkillId skill, int requiredLevel) =>
        GetLevel(state, skill) >= requiredLevel;

    public static int AwardXp(GameState state, SkillId skill, int amount, List<SimSoundEvent>? events = null)
    {
        if (amount <= 0) return 0;
        amount = DormKeepsakes.Boosted(state, skill, amount);
        if (!state.Skills.TryGetValue(skill, out var progress))
        {
            progress = new SkillProgress();
            state.Skills[skill] = progress;
        }
        if (progress.Level >= Constants.MaxSkillLevel) return 0;

        progress.Xp += amount;
        var levelsGained = 0;
        while (progress.Level < Constants.MaxSkillLevel && progress.Xp >= progress.XpToNext)
        {
            progress.Xp -= progress.XpToNext;
            progress.Level++;
            levelsGained++;
        }
        if (progress.Level >= Constants.MaxSkillLevel) progress.Xp = 0;

        if (levelsGained > 0)
        {
            SyncDerivedPlayerStats(state, refillDelta: true);
            events?.Add(SimSoundEvent.SkillUp);
        }
        return levelsGained;
    }

    public static void SyncDerivedPlayerStats(GameState state, bool refillDelta = false)
    {
        var maxHp = MaxHpFor(GetLevel(state, SkillId.Combat));
        var maxStamina = MaxStaminaFor(GetLevel(state, SkillId.Combat), GetLevel(state, SkillId.Academics));
        foreach (var player in state.Players)
        {
            var hpDelta = Math.Max(0f, maxHp - player.MaxHp);
            var stamDelta = Math.Max(0f, maxStamina - player.MaxStamina);
            player.MaxHp = maxHp;
            player.MaxStamina = maxStamina;
            if (refillDelta)
            {
                player.Hp = Math.Min(player.MaxHp, player.Hp + hpDelta);
                player.Stamina = Math.Min(player.MaxStamina, player.Stamina + stamDelta);
            }
            else
            {
                player.Hp = Math.Min(player.MaxHp, player.Hp);
                player.Stamina = Math.Min(player.MaxStamina, player.Stamina);
            }
        }
    }

    public static float MaxHpFor(int combatLevel) => 100f + Math.Max(0, combatLevel - 1) * 15f;

    public static float MaxStaminaFor(int combatLevel, int academicsLevel) =>
        100f + Math.Max(0, combatLevel - 1) * 10f + Math.Max(0, academicsLevel - 1) * 5f;

    public static int AttackPowerFor(int combatLevel) => 12 + Math.Max(0, combatLevel - 1) * 4;

    public static float SuspicionGainMultiplier(int stealthLevel) =>
        Math.Max(0.5f, 1f - Math.Max(0, stealthLevel - 1) * 0.06f);

    public static int ShopDiscountPercent(int charmLevel) =>
        Math.Min(35, Math.Max(0, charmLevel - 1) * 4);

    public static string Label(SkillId skill) => skill switch
    {
        SkillId.Academics => "Academics",
        SkillId.Combat => "Combat / Fitness",
        SkillId.Stealth => "Stealth",
        SkillId.Investigation => "Investigation",
        SkillId.Charm => "Charm",
        _ => throw new ArgumentOutOfRangeException(nameof(skill), skill, null)
    };

    public static string Description(SkillId skill) => skill switch
    {
        SkillId.Academics => "Boosts max stamina, quiz grades, and class cover with Ms. Mercer.",
        SkillId.Combat => "Raises max HP, stamina, and slapstick brawling power for showdowns.",
        SkillId.Stealth => "Reduces Suspicion gained during snooping, cheating, and curfew runs.",
        SkillId.Investigation => "Unlocks deeper clue checks on lockers, vents, and gang evidence.",
        SkillId.Charm => "Wins allies, eases dialogue checks, and unlocks black-market discounts.",
        _ => throw new ArgumentOutOfRangeException(nameof(skill), skill, null)
    };
}
