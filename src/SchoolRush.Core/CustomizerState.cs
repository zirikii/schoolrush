namespace SchoolRush.Core;

/// <summary>
/// The character customizer behind the screen: a draft look and name, plus where the player is in the window.
/// Nothing reaches the game until the draft is confirmed.
/// </summary>
public sealed class CustomizerState
{
    private static readonly AppearanceOption[][] OptionsByTab =
        Enum.GetValues<AppearanceTab>().Select(tab => AppearanceCatalog.Options.Where(o => o.Tab == tab).ToArray()).ToArray();

    private static readonly Direction[] Turns = [Direction.S, Direction.W, Direction.N, Direction.E];

    private readonly int _playerId;
    private readonly Stack<(PlayerAppearance Look, string Alias)> _undo = [];
    private string _aliasBeforeEdit = "";

    public PlayerAppearance Look { get; private set; }
    public string Alias { get; private set; }
    public AppearanceTab Tab { get; private set; } = AppearanceTab.Face;
    /// <summary>The highlighted row. The rows are this tab's options, then the presets.</summary>
    public int Row { get; private set; }
    public Direction Facing { get; private set; } = Direction.S;
    public bool Walking { get; private set; }
    public bool EditingAlias { get; private set; }

    public CustomizerState(PlayerAppearance look, string alias, int playerId = 0)
    {
        _playerId = playerId;
        Look = look;
        Alias = alias;
    }

    public IReadOnlyList<AppearanceOption> TabOptions => OptionsIn(Tab);
    public bool OnPresets => Row == TabOptions.Count;
    public bool CanUndo => _undo.Count > 0;
    /// <summary>The preset the draft matches, or -1 once it has been tweaked.</summary>
    public int PresetIndex => AppearanceCatalog.Presets.TakeWhile(p => p.Look != Look).Count() is var i && i < AppearanceCatalog.Presets.Count ? i : -1;

    public static IReadOnlyList<AppearanceOption> OptionsIn(AppearanceTab tab) => OptionsByTab[(int)tab];

    public void StepTab(int delta)
    {
        var count = Enum.GetValues<AppearanceTab>().Length;
        SelectTab((AppearanceTab)(((int)Tab + delta % count + count) % count));
    }

    public void SelectTab(AppearanceTab tab)
    {
        Tab = tab;
        Row = 0;
    }

    public void MoveRow(int delta)
    {
        var count = TabOptions.Count + 1;
        Row = ((Row + delta) % count + count) % count;
    }

    /// <summary>Steps the highlighted row to its next or previous choice.</summary>
    public void StepChoice(int delta)
    {
        if (!OnPresets)
        {
            Change(TabOptions[Row].Step(Look, delta));
            return;
        }
        var count = AppearanceCatalog.Presets.Count;
        var from = PresetIndex >= 0 ? PresetIndex : delta > 0 ? -1 : 0;
        ApplyPreset(((from + delta) % count + count) % count);
    }

    public void Choose(int row, int index)
    {
        Row = row;
        Change(TabOptions[row].With(Look, index));
    }

    public void ApplyPreset(int index)
    {
        Row = TabOptions.Count;
        Change(AppearanceCatalog.Presets[index].Look);
    }

    public void Randomize(Random rng) => Change(PlayerAppearance.Random(rng));

    /// <summary>Back to the character's own look and name.</summary>
    public void Reset()
    {
        Change(PlayerAppearance.DefaultFor(_playerId), PlayerAlias.DefaultFor(_playerId));
    }

    public void Undo()
    {
        if (_undo.TryPop(out var last)) (Look, Alias) = last;
    }

    public void Turn(int delta) =>
        Facing = Turns[((Array.IndexOf(Turns, Facing) + delta) % Turns.Length + Turns.Length) % Turns.Length];

    public void ToggleWalk() => Walking = !Walking;

    public void BeginAlias()
    {
        if (EditingAlias) return;
        EditingAlias = true;
        _aliasBeforeEdit = Alias;
    }

    public void TypeAlias(char c)
    {
        if (EditingAlias) Alias = PlayerAlias.Append(Alias, c);
    }

    public void EraseAlias()
    {
        if (EditingAlias && Alias.Length > 0) Alias = Alias[..^1];
    }

    public void EndAlias(bool keep)
    {
        if (!EditingAlias) return;
        EditingAlias = false;
        Alias = PlayerAlias.Clean(keep ? Alias : _aliasBeforeEdit, _playerId);
    }

    private void Change(PlayerAppearance look) => Change(look, Alias);

    private void Change(PlayerAppearance look, string alias)
    {
        if (look == Look && alias == Alias) return;
        _undo.Push((Look, Alias));
        (Look, Alias) = (look, alias);
    }
}

public enum AppearanceAction { Open, Confirm, Cancel }

/// <summary>One customizer step, sent by a co-op guest for the host to run.</summary>
public sealed class AppearanceRequest
{
    public AppearanceAction Action { get; set; }
    public PlayerAppearance? Look { get; set; }
    public string? Alias { get; set; }
}

public static class CharacterCustomization
{
    /// <summary>Whether a player can change clothes now. Not in the middle of a story scene, a fight, a talk or an exam.</summary>
    public static bool CanOpen(GameState state, int playerId) =>
        state.Scene == null
        && !CombatSystem.IsInActiveCombat(state, playerId)
        && !RpgSimulation.HasActiveDialogue(state, playerId)
        && !SchoolLifeSystems.HasActiveSession(state, playerId);

    public static void Open(GameState state, int playerId)
    {
        var player = state.GetPlayer(playerId);
        state.SchoolLife.ActiveByPlayer[playerId] = new PlayerActivitySession
        {
            Kind = ActivityKind.Customizer,
            Customizer = new CustomizerState(player.Appearance, player.Name, playerId)
        };
    }

    /// <summary>Runs one customizer step for a player. The host calls this for guest requests too.</summary>
    public static void Apply(GameState state, int playerId, AppearanceRequest request, List<SimSoundEvent>? events = null)
    {
        switch (request.Action)
        {
            case AppearanceAction.Open:
                if (CanOpen(state, playerId)) Open(state, playerId);
                return;
            case AppearanceAction.Cancel:
                Close(state, playerId);
                return;
            case AppearanceAction.Confirm:
                if (!Close(state, playerId)) return;
                var player = state.GetPlayer(playerId);
                player.Appearance = request.Look ?? player.Appearance;
                player.Name = PlayerAlias.Clean(request.Alias, playerId);
                state.ToastMessage = $"Looking sharp, {player.Name}!";
                state.ToastTimer = 3f;
                events?.Add(SimSoundEvent.Interact);
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(request), request.Action, null);
        }
    }

    private static bool Close(GameState state, int playerId)
    {
        if (SchoolLifeSystems.GetSession(state, playerId) is not { Kind: ActivityKind.Customizer }) return false;
        SchoolLifeSystems.CloseSession(state, playerId);
        return true;
    }
}
