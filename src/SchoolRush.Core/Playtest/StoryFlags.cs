namespace SchoolRush.Core;

public sealed record StoryFlag(string Flag, string Label);

/// <summary>Flags that belong together. With <paramref name="OneAnswer"/> they are the answers to one question, so at most one is on.</summary>
public sealed record StoryFlagGroup(string Chapter, string Title, bool OneAnswer, params StoryFlag[] Flags)
{
    public void Toggle(GameState state, StoryFlag flag)
    {
        if (state.WorldFlags.Remove(flag.Flag)) return;
        if (OneAnswer) foreach (var other in Flags) state.WorldFlags.Remove(other.Flag);
        state.WorldFlags.Add(flag.Flag);
    }
}

/// <summary>Everything the story remembers, for looking at and changing in a playtest. The questions are read from the scenes themselves.</summary>
public static class StoryFlags
{
    /// <summary>The chapter name for flags that no single question sets.</summary>
    public const string WorldChapter = "World";

    public static readonly IReadOnlyList<StoryFlagGroup> All = [.. FromScenes(), .. World()];

    public static IEnumerable<StoryFlagGroup> For(string chapter) => All.Where(g => g.Chapter == chapter);

    private static IEnumerable<StoryFlagGroup> FromScenes()
    {
        var seen = new HashSet<string>();
        foreach (var (sequence, stop) in Act1Sequences.Stops)
        {
            if (stop.Scene is not { } id) continue;
            foreach (var beat in SceneLibrary.Get(id).Beats)
            {
                StoryFlagGroup? group = beat switch
                {
                    Choose choose => new(sequence.Chapter, $"{sequence.Code}  {SpokenBy(choose.Who)}: {Plain(choose.Text)}", true, [.. choose.Options.Select(o => new StoryFlag(o.Flag, Plain(o.Text)))]),
                    Peek peek => new(sequence.Chapter, $"{sequence.Code}  Reading the crib sheet", false, new StoryFlag(peek.CaughtFlag, "Was seen reading it")),
                    Dodge dodge => new(sequence.Chapter, $"{sequence.Code}  Dodging sponges", false, new(dodge.WetFlag, "Got wet"), new(dodge.EmptyFlag, "Outlasted the bucket")),
                    _ => null
                };
                if (group != null && seen.Add(group.Flags[0].Flag)) yield return group;
            }
        }
    }

    private static IEnumerable<StoryFlagGroup> World() =>
    [
        new(WorldChapter, "Progress", false,
            new(SceneDirector.OpeningDoneFlag, "Opening played"),
            new("rocco_ally", "Rocco is a friend"),
            new("shed_gate_unlocked", "Shed gate is open")),
        new(WorldChapter, "The case", false,
            new("gang_shed_cleared", "Shed raid won"),
            new(SceneLibrary.SuspectVictorFlag, "Victor is on the corkboard"),
            new("act1_complete", "Act 1 is over")),
        new(WorldChapter, "Clubs and people", false,
            new("club_music_perk", "Music Club perk"),
            new("club_photo_perk", "Photo Club perk"),
            new("pembrook_warned", "Mr. Pembrook has been warned")),
        new(WorldChapter, "Victor's fair posters", false,
            [.. WillowCreekWorld.FairPosters.Zip(["By Homeroom", "By the courtyard door", "By the stairs"], (poster, where) => new StoryFlag(poster.Flag, where))]),
        new(WorldChapter, "Lanterns at the fair", false,
            [.. LanternStrings.HungFlags.Zip(["West string is up", "Middle string is up", "East string is up"], (flag, label) => new StoryFlag(flag, label))]),
        new(WorldChapter, "The lights", false, new StoryFlag(LanternStrings.LitFlag, "Lanterns are lit"))
    ];

    private static string SpokenBy(string who) => who == SceneCast.You ? "You" : SceneCast.Get(who).Name;

    private static string Plain(string text) => text.Replace("{first}", "Sam").Replace("{name}", "Sam Reyes").Replace("{partner}", "Jules");
}
