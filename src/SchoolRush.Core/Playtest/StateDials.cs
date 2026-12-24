namespace SchoolRush.Core;

/// <summary>One number or fact about a campaign that a playtest can turn up and down.</summary>
public sealed record StateDial(string Label, Func<GameState, string> Value, Action<GameState, int> Turn);

/// <summary>The day, the player's stats, skills, friendships and training, each as something to turn up or down.</summary>
public static class StateDials
{
    private const int EarliestMinute = Constants.DayStartMinute;
    private const int LatestMinute = 23 * 60;

    public static readonly IReadOnlyList<(string Title, IReadOnlyList<StateDial> Dials)> Groups =
    [
        ("Day and stats",
        [
            new("Day", s => $"Day {s.Clock.DayNumber}, {s.Clock.FormatDayStamp()}", TurnDay),
            new("Time", s => $"{s.Clock.FormatTime()} {s.Clock.TimePhase()}", (s, by) => SetTime(s, s.Clock.MinuteOfDay + by * 60f)),
            new("Health", s => $"{s.LocalPlayer.Hp:0} / {s.LocalPlayer.MaxHp:0}", (s, by) => s.LocalPlayer.Hp = Math.Clamp(s.LocalPlayer.Hp + by * s.LocalPlayer.MaxHp / 10f, 1f, s.LocalPlayer.MaxHp)),
            new("Stamina", s => $"{s.LocalPlayer.Stamina:0} / {s.LocalPlayer.MaxStamina:0}", (s, by) => s.LocalPlayer.Stamina = Math.Clamp(s.LocalPlayer.Stamina + by * s.LocalPlayer.MaxStamina / 10f, 0f, s.LocalPlayer.MaxStamina)),
            new("Suspicion", s => $"{s.Suspicion:0} / {Constants.MaxSuspicion:0}", (s, by) => s.Suspicion = Math.Clamp(s.Suspicion + by * 10f, 0f, Constants.MaxSuspicion - 1f)),
            new("Money", s => $"${s.Money}", (s, by) => s.Money = Math.Max(0, s.Money + by * 25))
        ]),
        ("Skills and training",
        [
            .. SkillSystem.AllSkills.Select(skill => new StateDial(SkillSystem.Label(skill), s => $"Level {SkillSystem.GetLevel(s, skill)}", (s, by) => TurnSkill(s, skill, by))),
            .. StoryPlan.Training.Select(t => new StateDial($"Training: {Name(t.Friend)}", s => StoryPlan.Played(s, t.Scene) ? "Done" : "Not yet", (s, by) => TurnTraining(s, t.Scene, by)))
        ]),
        ("Friends (a perk at 2 hearts)",
        [
            .. Enum.GetValues<NpcId>().Select(id => new StateDial(Name(id), s => $"{Hearts(s, id)} hearts{(SchoolLifeSystems.HasFriendshipPerk(s, id) ? " + perk" : "")}", (s, by) => TurnFriendship(s, id, by)))
        ])
    ];

    public static void SetTime(GameState state, float minute)
    {
        state.Clock.MinuteOfDay = Math.Clamp(minute, EarliestMinute, LatestMinute);
        RpgSimulation.RefreshNpcSchedules(state);
    }

    public static string Name(NpcId id) => id switch
    {
        NpcId.UncleLou => "Uncle Lou",
        NpcId.MsMercer => "Ms. Mercer",
        NpcId.Danny => "Danny",
        NpcId.Rocco => "Rocco",
        NpcId.MrPembrook => "Mr. Pembrook",
        NpcId.Tessa => "Tessa",
        NpcId.Nadia => "Nadia",
        NpcId.ViperCrane => "Victor",
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
    };

    private static int Hearts(GameState state, NpcId id) => state.Npcs.First(n => n.Id == id).FriendshipHearts;

    private static void TurnDay(GameState state, int by)
    {
        var day = Math.Max(1, state.Clock.DayNumber + by);
        // Day 1 is the Monday of week 1.
        (state.Clock.DayNumber, state.Clock.DayOfWeek, state.Clock.Week) = (day, (DayOfWeekId)((day - 1) % 7), (day - 1) / 7 + 1);
        RpgSimulation.RefreshNpcSchedules(state);
    }

    private static void TurnSkill(GameState state, SkillId skill, int by)
    {
        if (!state.Skills.TryGetValue(skill, out var progress)) state.Skills[skill] = progress = new SkillProgress();
        (progress.Level, progress.Xp) = (Math.Clamp(progress.Level + by, 1, Constants.MaxSkillLevel), 0);
        SkillSystem.SyncDerivedPlayerStats(state, refillDelta: true);
    }

    private static void TurnTraining(GameState state, SceneId scene, int by)
    {
        // Dated yesterday, so it does not count as today's one session.
        if (by > 0) state.SceneDays.TryAdd(scene, state.Clock.DayNumber - 1);
        else state.SceneDays.Remove(scene);
    }

    private static void TurnFriendship(GameState state, NpcId id, int by)
    {
        var npc = state.Npcs.First(n => n.Id == id);
        npc.FriendshipHearts = Math.Clamp(npc.FriendshipHearts + by, 0, SchoolLifeSystems.MaxFriendshipHearts);
        npc.FriendshipPoints = npc.FriendshipHearts * SchoolLifeSystems.PointsPerHeart;
    }
}
