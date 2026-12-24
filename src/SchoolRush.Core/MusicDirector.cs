namespace SchoolRush.Core;

/// <summary>Picks the track for what the local player is doing: fighting, then a story scene, then studying, then sneaking, then the zone they are in.</summary>
public static class MusicSelector
{
    public static MusicTrack Select(GameState? state)
    {
        if (state == null) return MusicTrack.CampusDay;
        if (CombatSystem.IsInActiveCombat(state, state.LocalPlayerId)) return MusicTrack.CombatBrawl;
        if (state.Scene is { } scene) return SceneDirector.MusicFor(scene);

        var activity = SchoolLifeSystems.GetSession(state, state.LocalPlayerId)?.Kind ?? ActivityKind.None;
        return IsStudying(activity) ? MusicTrack.ClassroomStudy : ForZone(state);
    }

    private static bool IsStudying(ActivityKind kind) => kind switch
    {
        ActivityKind.Exam or ActivityKind.ClubHub or ActivityKind.ClubDrill or ActivityKind.DormEditor => true,
        ActivityKind.None or ActivityKind.BlackMarket or ActivityKind.Customizer => false,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    private static MusicTrack ForZone(GameState state)
    {
        var zone = state.LocalPlayer.Zone;
        if (state.Clock.IsCurfew && !WillowCreekWorld.GetZone(zone).IsSafeZone) return MusicTrack.StealthInvestigation;
        return zone switch
        {
            ZoneId.DormRoom or ZoneId.ClassroomsHallway or ZoneId.Courtyard or ZoneId.SchoolFairMaze => MusicTrack.CampusDay,
            ZoneId.Rooftop or ZoneId.GangHangout => MusicTrack.StealthInvestigation,
            ZoneId.CivicDay or ZoneId.SchoolGate => MusicTrack.ClassroomStudy,
            _ => throw new ArgumentOutOfRangeException(nameof(state), zone, null)
        };
    }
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
