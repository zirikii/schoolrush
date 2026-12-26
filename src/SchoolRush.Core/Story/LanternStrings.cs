namespace SchoolRush.Core;

/// <summary>One string of lanterns between two solid things, in tiles. It hangs above people and is never in anyone's way.</summary>
public readonly record struct LanternString(float FromX, float FromY, float ToX, float ToY, int Lanterns, float Sag, bool Lit)
{
    /// <summary>Where the string is, from 0 at one end to 1 at the other. It hangs lowest in the middle.</summary>
    public ScenePoint At(float t) => new(FromX + (ToX - FromX) * t, FromY + (ToY - FromY) * t + Sag * 4f * t * (1f - t));

    public IEnumerable<ScenePoint> Hanging()
    {
        for (var i = 1; i <= Lanterns; i++) yield return At(i / (Lanterns + 1f));
    }
}

/// <summary>The lanterns from the evening before the fair. They stay up for the rest of the term.</summary>
public static class LanternStrings
{
    public const string LitFlag = "fair_lights_on";

    /// <summary>The strings the players hang, in the order of <see cref="Hooks"/>.</summary>
    public static readonly string[] HungFlags = ["fair_string_west", "fair_string_middle", "fair_string_east"];

    /// <summary>Where the end of each string is waiting to be picked up.</summary>
    public static readonly ScenePoint[] Hooks = [new(4.4f, 5.6f), new(9.6f, 6.4f), new(21.6f, 5.6f)];

    private static readonly LanternString[][] Fair =
    [
        [new(3.5f, 1.7f, 5.2f, 5.4f, 2, 0.3f, false), new(5.2f, 5.4f, 1.2f, 9.6f, 4, 0.5f, false), new(7.5f, 10.4f, 1.4f, 10.2f, 5, 0.6f, false)],
        [new(8.8f, 5.4f, 17.2f, 5.4f, 7, 0.8f, false), new(7.5f, 10.4f, 18.5f, 10.4f, 9, 1.0f, false)],
        [new(23.5f, 1.7f, 20.8f, 5.4f, 2, 0.3f, false), new(20.8f, 5.4f, 24.8f, 9.6f, 4, 0.5f, false), new(18.5f, 10.4f, 24.6f, 10.2f, 5, 0.6f, false)]
    ];

    private static readonly LanternString[] Roof =
    [
        new(4.6f, 1.9f, 10.6f, 1.2f, 5, 0.7f, true), new(10.6f, 1.2f, 16.6f, 3.0f, 5, 0.7f, true), new(4.6f, 2.6f, 16.6f, 2.6f, 9, 0.7f, true)
    ];

    /// <summary>The ones Clara borrows for the garden. She never quite gives them back.</summary>
    private static readonly LanternString[] Garden =
    [
        new(4.2f, 1.6f, 9.6f, 1.6f, 4, 0.6f, true), new(9.6f, 1.6f, 16.4f, 1.6f, 6, 0.8f, true), new(16.4f, 1.6f, 20.9f, 3.4f, 4, 0.6f, true)
    ];

    public static IEnumerable<LanternString> For(ZoneId zone, GameState state)
    {
        switch (zone)
        {
            case ZoneId.SchoolFairMaze:
                // The fair went ahead with its lights on in saves from before anybody hung them.
                var up = StoryPlan.Played(state, SceneId.SettingUp) || state.Combat is { Fair: not null } || StoryPlan.Played(state, SceneId.FairOpens) || state.Scene?.Id == SceneId.FairOpens;
                for (var i = 0; i < Fair.Length; i++)
                {
                    if (!up && !state.WorldFlags.Contains(HungFlags[i])) continue;
                    foreach (var line in Fair[i]) yield return line with { Lit = up || state.WorldFlags.Contains(LitFlag) };
                }
                break;
            case ZoneId.Rooftop when state.Scene?.Id == SceneId.LanternNight || StoryPlan.Played(state, SceneId.LanternNight):
                foreach (var line in Roof) yield return line;
                break;
            case ZoneId.SchoolGarden when state.Scene?.Id == SceneId.ClaraFinale || state.Players.Any(p => RomanceSystem.Of(state, p.PlayerId, NpcId.Clara).SeenEvents.Contains(RomanceSystem.MaxHearts)):
                foreach (var line in Garden) yield return line;
                break;
        }
    }
}
