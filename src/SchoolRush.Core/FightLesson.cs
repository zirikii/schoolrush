namespace SchoolRush.Core;

public enum LessonStep { Guard, Dodge, Strike }

public sealed class FightLessonState
{
    public LessonStep Step { get; set; }
    public int Done { get; set; }
    public float Seconds { get; set; }
    /// <summary>Whether someone has rolled, or been hit, since Rocco started his current move.</summary>
    public bool Rolled { get; set; }
    public bool Struck { get; set; }
}

/// <summary>
/// Rocco teaches guard, then dodge, then strike before the first fight begins. He is slow and hits softly, nobody can be
/// knocked out, and a step that is going nowhere moves on by itself. In co-op either player's success counts.
/// </summary>
public static class FightLesson
{
    public const float StepLimitSeconds = 20f;
    public const float DamageScale = 0.2f;
    private const float RestSeconds = 1f;
    private const float QuipSeconds = 3.2f;

    public static void Begin(CombatState combat)
    {
        combat.Lesson = new FightLessonState();
        Announce(combat, "ROCCO: \"Lesson one. Hands up, or lights out!\"");
        combat.Enemies[0].AttackCooldown = RestSeconds;
    }

    public static int Needed(LessonStep step) => step switch
    {
        LessonStep.Guard or LessonStep.Dodge => 2,
        LessonStep.Strike => 3,
        _ => throw new ArgumentOutOfRangeException(nameof(step), step, null)
    };

    public static (string Title, string Text) Prompt(LessonStep step) => step switch
    {
        LessonStep.Guard => ("Guard", "Hold [L] or [Q] when the ground lights up"),
        LessonStep.Dodge => ("Dodge", "Press [Space] while you move, just before he lands"),
        LessonStep.Strike => ("Strike", "His guard is down! Get close and press [J]"),
        _ => throw new ArgumentOutOfRangeException(nameof(step), step, null)
    };

    /// <summary>What Rocco does in a step, with a long enough warning to read.</summary>
    public static (EnemyMoveKind Move, float Windup) MoveFor(LessonStep step) => step switch
    {
        LessonStep.Guard => (EnemyMoveKind.ChargeTackle, 0.95f),
        LessonStep.Dodge => (EnemyMoveKind.WillowSuplex, 1.05f),
        LessonStep.Strike => throw new InvalidOperationException("Rocco stands still while the players practise hitting him."),
        _ => throw new ArgumentOutOfRangeException(nameof(step), step, null)
    };

    /// <summary>Whether this enemy holds back for now, because it is the players' turn to hit.</summary>
    public static bool HoldsBack(CombatState combat) => combat.Lesson is { Step: LessonStep.Strike };

    public static void NoteBlocked(CombatState combat)
    {
        if (combat.Lesson is not { } lesson) return;
        lesson.Struck = true;
        if (lesson.Step == LessonStep.Guard) lesson.Done++;
    }

    public static void NoteHurt(CombatState combat)
    {
        if (combat.Lesson is { } lesson) lesson.Struck = true;
    }

    public static void NoteStrike(CombatState combat)
    {
        if (combat.Lesson is { Step: LessonStep.Strike } lesson) lesson.Done++;
    }

    public static void Step(GameState state, CombatState combat, IReadOnlyList<PlayerState> players, float dt, List<SimSoundEvent> events)
    {
        if (combat.Lesson is not { } lesson) return;
        var rocco = combat.Enemies[0];
        lesson.Seconds += dt;

        if (rocco.AiState is EnemyAiState.Windup or EnemyAiState.Dash)
        {
            lesson.Rolled |= players.Any(p => combat.GetOrCreatePlayerCombat(p.PlayerId).DodgeTimer > 0f);
        }
        else
        {
            if (lesson is { Step: LessonStep.Dodge, Rolled: true, Struck: false }) lesson.Done++;
            if (rocco.AiState == EnemyAiState.Recover) rocco.AttackCooldown = Math.Max(rocco.AttackCooldown, RestSeconds);
            (lesson.Rolled, lesson.Struck) = (false, false);
        }

        if (HoldsBack(combat)) rocco.VulnerableTimer = 0.2f;
        var learned = lesson.Done >= Needed(lesson.Step);
        if (!learned && lesson.Seconds < StepLimitSeconds) return;

        if (learned)
        {
            var pupil = players.FirstOrDefault() ?? state.LocalPlayer;
            RpgSimulation.AddCallout(state, combat.Zone, pupil.WorldX, pupil.WorldY - 1.3f, "GOT IT!", "#7FD87E");
            events.Add(SimSoundEvent.QuizCorrect);
        }
        switch (lesson.Step)
        {
            case LessonStep.Guard:
                Next(combat, LessonStep.Dodge, learned ? "ROCCO: \"Ow. Good. Lesson two: don't be there.\"" : "ROCCO: \"We'll call that a guard. Lesson two: don't be there.\"");
                return;
            case LessonStep.Dodge:
                Next(combat, LessonStep.Strike, learned ? "ROCCO: \"Slippery! Lesson three. Go on, free shot.\"" : "ROCCO: \"Close enough. Lesson three. Go on, free shot.\"");
                return;
            case LessonStep.Strike:
                Finish(combat, players, learned ? "ROCCO: \"Okay, that one I felt. Class dismissed. NOW we fight!\"" : "ROCCO: \"Too polite to hit me? Class dismissed. NOW we fight!\"");
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(combat), lesson.Step, null);
        }
    }

    /// <summary>Ends the lesson at once and starts the real fight, for playtests that are not about the lesson.</summary>
    public static void Dismiss(GameState state, CombatState combat) =>
        Finish(combat, state.Players.Where(p => p.Zone == combat.Zone).ToList(), "ROCCO: \"Class dismissed. NOW we fight!\"");

    private static void Next(CombatState combat, LessonStep step, string quip)
    {
        combat.Lesson = new FightLessonState { Step = step };
        Rest(combat.Enemies[0]);
        Announce(combat, quip);
    }

    /// <summary>The real fight starts fresh, so nothing that went wrong in the lesson counts against anyone.</summary>
    private static void Finish(CombatState combat, IReadOnlyList<PlayerState> players, string quip)
    {
        combat.Lesson = null;
        var rocco = combat.Enemies[0];
        Rest(rocco);
        (rocco.Hp, rocco.VulnerableTimer) = (rocco.MaxHp, 0f);
        foreach (var player in players) (player.Hp, player.Stamina) = (player.MaxHp, player.MaxStamina);
        Announce(combat, quip);
    }

    private static void Rest(CombatEnemy rocco)
    {
        if (rocco.AiState != EnemyAiState.Stunned) rocco.AiState = EnemyAiState.Chase;
        rocco.AttackCooldown = RestSeconds;
    }

    private static void Announce(CombatState combat, string quip) => (combat.BossBannerText, combat.BossBannerTimer) = (quip, QuipSeconds);
}
