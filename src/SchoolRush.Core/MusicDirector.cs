namespace SchoolRush.Core;

/// <summary>Picks the track for what the local player is doing: fighting, then a story scene, then sneaking, then everyday school life.</summary>
public static class MusicSelector
{
    public static MusicTrack Select(GameState? state)
    {
        if (state == null) return MusicTrack.ClassroomStudy;
        if (CombatSystem.IsInActiveCombat(state, state.LocalPlayerId)) return MusicTrack.CombatBrawl;
        if (state.Scene is { } scene) return SceneDirector.MusicFor(scene);
        return IsSneaking(state) ? MusicTrack.StealthInvestigation : MusicTrack.ClassroomStudy;
    }

    /// <summary>In the gang's hangout, or out of bounds after curfew. Sitting down to an exam or a club is neither.</summary>
    private static bool IsSneaking(GameState state)
    {
        if (IsInClass(SchoolLifeSystems.GetSession(state, state.LocalPlayerId)?.Kind ?? ActivityKind.None)) return false;
        var zone = state.LocalPlayer.Zone;
        return zone == ZoneId.GangHangout || (state.Clock.IsCurfew && !WillowCreekWorld.GetZone(zone).IsSafeZone);
    }

    private static bool IsInClass(ActivityKind kind) => kind switch
    {
        ActivityKind.Exam or ActivityKind.ClubHub or ActivityKind.ClubDrill or ActivityKind.DormEditor or ActivityKind.ReportCard => true,
        ActivityKind.None or ActivityKind.BlackMarket or ActivityKind.Customizer or ActivityKind.SeedCrate or ActivityKind.Basket or ActivityKind.SongPicker or ActivityKind.Rhythm => false,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };
}

/// <summary>
/// Fades between looping tracks. Tracks are keyed by file, so two moods that fall back to the same file
/// carry on without a restart.
/// </summary>
public sealed class MusicCrossfader
{
    public const float FadeSeconds = 1.5f;
    public const float CombatFadeSeconds = 0.5f;

    private readonly Dictionary<string, float> _positions = [];

    public string? Target { get; private set; }

    /// <summary>Every file that should be sounding now, including the ones fading out.</summary>
    public IReadOnlyCollection<string> Audible => _positions.Keys;

    public void Update(float dt, string? target, float fadeSeconds)
    {
        Target = target;
        if (target != null) _positions.TryAdd(target, 0f);

        var step = dt / fadeSeconds;
        foreach (var file in _positions.Keys.ToList())
        {
            var position = _positions[file] + (file == target ? step : -step);
            if (position <= 0f && file != target) _positions.Remove(file);
            else _positions[file] = Math.Clamp(position, 0f, 1f);
        }
    }

    /// <summary>Equal-power curve, so the loudness holds steady in the middle of a crossfade.</summary>
    public float Gain(string file) =>
        _positions.TryGetValue(file, out var position) ? MathF.Sin(position * MathF.PI / 2f) : 0f;
}
