namespace SchoolRush.Core;

/// <summary>
/// Remembers fight button presses for a moment, so a press during hit-stop, a roll or a swing's
/// cooldown happens as soon as it can instead of being lost. The timers live on
/// <see cref="PlayerCombatState"/> and only run down while the fight is moving.
/// </summary>
public static class CombatInputBuffer
{
    public const float HoldSeconds = 0.15f;

    public static void Record(PlayerCombatState pc, PlayerState player, RpgInputState input)
    {
        if (pc.Downed)
        {
            Clear(pc);
            return;
        }
        if (input.HotbarSelect is >= 0 and < 5) player.HotbarIndex = input.HotbarSelect;
        if (input.LightAttackPressed || input.ActionPressed) pc.BufferedLight = HoldSeconds;
        if (input.HeavyAttackPressed) pc.BufferedHeavy = HoldSeconds;
        if (input.GadgetPressed) pc.BufferedGadget = HoldSeconds;
        if (input.InteractPressed) pc.BufferedInteract = HoldSeconds;
        if (!input.DodgePressed) return;
        pc.BufferedDodge = HoldSeconds;
        pc.BufferedDodgeX = (input.Right ? 1f : 0f) - (input.Left ? 1f : 0f);
        pc.BufferedDodgeY = (input.Down ? 1f : 0f) - (input.Up ? 1f : 0f);
    }

    public static void Decay(PlayerCombatState pc, float dt)
    {
        pc.BufferedLight = Math.Max(0f, pc.BufferedLight - dt);
        pc.BufferedHeavy = Math.Max(0f, pc.BufferedHeavy - dt);
        pc.BufferedDodge = Math.Max(0f, pc.BufferedDodge - dt);
        pc.BufferedGadget = Math.Max(0f, pc.BufferedGadget - dt);
        pc.BufferedInteract = Math.Max(0f, pc.BufferedInteract - dt);
    }

    private static void Clear(PlayerCombatState pc)
    {
        pc.BufferedLight = 0f;
        pc.BufferedHeavy = 0f;
        pc.BufferedDodge = 0f;
        pc.BufferedGadget = 0f;
        pc.BufferedInteract = 0f;
    }
}
