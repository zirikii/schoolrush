namespace SchoolRush.Core;

/// <summary>
/// Keeps a co-op guest's button presses from falling between network sends. Held keys follow the
/// newest frame; presses stay until someone has used them.
/// </summary>
public static class GuestInput
{
    public static RpgInputState Merge(RpgInputState earlier, RpgInputState later) => later with
    {
        InteractPressed = earlier.InteractPressed || later.InteractPressed,
        ActionPressed = earlier.ActionPressed || later.ActionPressed,
        DodgePressed = earlier.DodgePressed || later.DodgePressed,
        LightAttackPressed = earlier.LightAttackPressed || later.LightAttackPressed,
        HeavyAttackPressed = earlier.HeavyAttackPressed || later.HeavyAttackPressed,
        GadgetPressed = earlier.GadgetPressed || later.GadgetPressed,
        HotbarSelect = later.HotbarSelect >= 0 ? later.HotbarSelect : earlier.HotbarSelect,
        SkipPressed = earlier.SkipPressed || later.SkipPressed
    };

    public static RpgInputState WithoutPresses(RpgInputState input) => input with
    {
        InteractPressed = false,
        ActionPressed = false,
        DodgePressed = false,
        LightAttackPressed = false,
        HeavyAttackPressed = false,
        GadgetPressed = false,
        HotbarSelect = -1,
        SkipPressed = false
    };

    public static bool HasPress(RpgInputState input) =>
        input.InteractPressed || input.ActionPressed || input.DodgePressed || input.LightAttackPressed ||
        input.HeavyAttackPressed || input.GadgetPressed || input.HotbarSelect >= 0 || input.SkipPressed;
}

/// <summary>Decides when the guest sends input: every 0.05 seconds, or at once when a button is pressed.</summary>
public sealed class GuestInputSender
{
    public const float SendIntervalSeconds = 0.05f;

    private RpgInputState _pending = new(HotbarSelect: -1);
    private float _sinceSend;

    /// <summary>Takes one frame of input and returns what to send now, or null to wait.</summary>
    public RpgInputState? Next(RpgInputState input, float dt, bool connected)
    {
        _pending = GuestInput.Merge(_pending, input);
        _sinceSend += dt;
        if (!connected)
        {
            _pending = GuestInput.WithoutPresses(_pending);
            return null;
        }
        if (_sinceSend < SendIntervalSeconds && !GuestInput.HasPress(_pending)) return null;
        _sinceSend = 0f;
        var send = _pending;
        _pending = GuestInput.WithoutPresses(_pending);
        return send;
    }
}
