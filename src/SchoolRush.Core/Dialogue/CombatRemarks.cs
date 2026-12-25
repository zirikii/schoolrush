namespace SchoolRush.Core;

/// <summary>Something said out loud in a fight, where nobody has a hand free to turn the page.</summary>
public sealed class CombatRemark
{
    public string Who { get; set; } = "";
    public string Text { get; set; } = "";
    public float SecondsLeft { get; set; }
}

/// <summary>What people shout while they fight. One remark is up at a time, and the rest wait for their turn.</summary>
public static class CombatRemarks
{
    /// <summary>Says this now, over anything that was being said.</summary>
    public static void Say(CombatState combat, string who, string text, float seconds)
    {
        combat.Remarks.Clear();
        Then(combat, who, text, seconds);
    }

    /// <summary>Says this once everything before it has been said.</summary>
    public static void Then(CombatState combat, string who, string text, float seconds)
    {
        if (combat.Remarks.Count == 0) combat.RemarksMade++;
        combat.Remarks.Add(new CombatRemark { Who = who, Text = text, SecondsLeft = seconds });
    }

    public static void Step(CombatState combat, float dt)
    {
        if (combat.Remarks.Count == 0) return;
        combat.Remarks[0].SecondsLeft -= dt;
        if (combat.Remarks[0].SecondsLeft > 0f) return;
        combat.Remarks.RemoveAt(0);
        if (combat.Remarks.Count > 0) combat.RemarksMade++;
    }

    public static DialogueState? LineFor(GameState state)
    {
        if (!CombatSystem.IsInActiveCombat(state, state.LocalPlayerId) || state.Combat!.Remarks.FirstOrDefault() is not { } remark) return null;
        var member = SceneCast.Get(remark.Who);
        return new DialogueState { Who = remark.Who, Speaker = member.Name, Role = member.Role, Look = member.Look, Pages = [remark.Text] };
    }
}
