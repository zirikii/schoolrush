namespace SchoolRush.Core;

/// <summary>One place a playtest can start from. The story is played forward until <paramref name="IsHere"/> holds.</summary>
public sealed record Act1Stop(string Name, Func<GameState, bool> IsHere)
{
    /// <summary>Everyday play on the way to the big moment, with the players free to walk.</summary>
    public bool IsFreeRoam { get; init; }

    /// <summary>The friend this stop is about. The jump makes sure they are not the one left out of training.</summary>
    public NpcId? Friend { get; init; }

    /// <summary>The scene that starts here, or null for free play and fights.</summary>
    public SceneId? Scene { get; init; }
}

/// <summary>A numbered part of the storyboard, with the places in it to start from.</summary>
public sealed record Act1Sequence(string Code, string Title, params Act1Stop[] Stops)
{
    public string Chapter => Code[..Code.IndexOf('.')];

    /// <summary>The stop to use when nobody asks for a particular one: the main event, not the walk to it.</summary>
    public Act1Stop Main => Stops.FirstOrDefault(s => !s.IsFreeRoam) ?? Stops[0];

    /// <summary>How to ask for a stop on the command line, such as 2.3.4.</summary>
    public string CodeOf(Act1Stop stop) => $"{Code}.{Array.IndexOf(Stops, stop) + 1}";
}

/// <summary>
/// Every sequence of the Act 1 storyboard, in order. The jump menu, the checkpoint saves and their tests all read this
/// list, so a new sequence only needs its stops filled in here.
/// </summary>
public static class Act1Sequences
{
    public static readonly IReadOnlyList<(string Chapter, string Title)> Chapters =
    [
        ("P", "The New Kid"),
        ("1", "First Day"),
        ("2", "Finding Your People"),
        ("3", "Getting Good"),
        ("4", "The Roof"),
        ("5", "Red Chalk"),
        ("6", "Cover Blown"),
        ("7", "Fair Eve"),
        ("8", "The Fair")
    ];

    public static readonly IReadOnlyList<Act1Sequence> All =
    [
        new("P.1", "Civic Day", Scene("The theft", SceneId.CivicDay)),
        new("P.2", "You look sixteen", Scene("The Chief's call", SceneId.StudentId)),
        new("P.3", "The gate", Scene("Arriving", SceneId.TheGate)),

        new("1.1", "Code phrase: pelican",
            Roam("Monday morning", s => !Done(s, MilestoneId.HandlerBriefing)),
            Scene("Meet Uncle Lou", SceneId.PelicanBriefing)),
        new("1.2", "Pop quiz",
            Roam("On the way to class", s => Done(s, MilestoneId.HandlerBriefing) && !Done(s, MilestoneId.CaughtCheating)),
            Scene("The quiz", SceneId.PopQuiz)),
        new("1.3", "Danny takes the heat", Scene("At the lockers", SceneId.TakeTheHeat)),
        new("1.4", "First night",
            Roam("Monday, after class", StoryPlan.FirstNightIsDue),
            Scene("Mr. Pembrook's tea", SceneId.FirstNight)),

        new("2.1", "Lunch on the bleachers",
            Roam("Tuesday morning", StoryPlan.LunchIsDue),
            Scene("Lunch with Danny", SceneId.BleachersLunch)),
        new("2.2", "Band practice",
            Roam("Tuesday, after lunch", StoryPlan.BandPracticeIsDue),
            Scene("Nadia's band", SceneId.BandPractice)),
        new("2.3", "Rocco",
            Roam("Wednesday morning", s => StoryPlan.IsReady(s, MilestoneId.EarlyBullyBeatdown)),
            Scene("The shakedown", SceneId.RoccoShakedown),
            Fight("Guard, dodge, strike", CombatEncounterId.EarlyBullyAmbush, c => c.Lesson != null),
            Fight("The fight you lose", CombatEncounterId.EarlyBullyAmbush, c => c.Lesson == null && c.Finisher == null)),

        new("3.1", "Ice pack",
            Scene("Nine seconds", SceneId.NineSeconds),
            Scene("Lou on the roof", SceneId.IcePack)),
        new("3.2", "Training days",
            Roam("First free afternoon", s => StoryPlan.SessionsDone(s) == 0 && StoryPlan.Training.Any(t => StoryPlan.TrainingWith(s, t.Friend) != null)),
            Training("Lou", SceneId.TrainWithLou, NpcId.UncleLou),
            Training("Nadia", SceneId.TrainWithNadia, NpcId.Nadia),
            Training("Tessa", SceneId.TrainWithTessa, NpcId.Tessa),
            Training("Danny", SceneId.TrainWithDanny, NpcId.Danny)),
        new("3.3", "After curfew",
            Roam("Before lights out", StoryPlan.LateNightIsDue),
            Scene("Past Mr. Pembrook", SceneId.AfterCurfew)),
        new("3.4", "The haiku", Scene("Rocco's poem", SceneId.TheHaiku)),

        new("4.1", "Showdown on the roof",
            Roam("Morning of the fight", s => StoryPlan.IsReady(s, MilestoneId.RooftopShowdown)),
            Scene("The crowd", SceneId.OnTheRoof),
            Round("Round one", 0),
            Round("Round two", 1),
            Round("Round three", 2)),
        new("4.2", "What Rocco owes", Scene("After the fight", SceneId.WhatRoccoOwes)),

        new("5.1", "Follow the chalk",
            Roam("Three loose ends", s => StoryPlan.LeadsAreDue(s) && StoryPlan.Leads.All(l => !StoryPlan.Played(s, l.Scene))),
            Scene("Nadia's key", SceneId.FairKeyLead),
            Scene("Tessa's tuba case", SceneId.TubaCaseLead),
            Scene("Danny's chalky cuff", SceneId.ChalkCuffLead),
            Scene("Pin the suspect", SceneId.PinTheSuspect)),
        new("5.2", "Ms. Mercer knows",
            Roam("The next day", StoryPlan.MercerIsDue),
            Scene("A word after class", SceneId.MercerKnows)),
        new("5.3", "Inside the shed",
            Roam("Morning of the raid", s => StoryPlan.ShedIsDue(s) && !StoryPlan.Played(s, SceneId.InsideTheShed)),
            Scene("Rocco at the gate", SceneId.InsideTheShed),
            Fight("Viper's crew", CombatEncounterId.GangHangoutRaid, _ => true),
            Scene("Viper gets away", SceneId.ViperGetsAway)),

        new("6.1", "Danny finds the badge",
            Roam("After the raid", StoryPlan.BadgeNightIsDue),
            Scene("The trunk", SceneId.DannyFindsTheBadge)),
        new("6.2", "An empty seat, then a full bench",
            Roam("Exam morning", StoryPlan.TermExamIsDue),
            Scene("The empty seat", SceneId.EmptySeat),
            Scene("The full bench", SceneId.FullBench)),

        new("7.1", "Setting up the fair",
            Roam("The evening before", StoryPlan.SettingUpIsDue),
            Scene("Hanging the lanterns", SceneId.SettingUp)),
        new("7.2", "Lantern night", Scene("Up on the roof", SceneId.LanternNight)),

        new("8.1", "The fair opens",
            Roam("Morning of the fair", s => StoryPlan.FairScene(s) == SceneId.FairOpens),
            Scene("Opening the stalls", SceneId.FairOpens)),
        new("8.2", "Viper's big show",
            Scene("Viper on stage", SceneId.VipersShow),
            FairRound("Round one: chalk", FairPost.Lights),
            FairRound("Round two: mirrors", FairPost.Mirrors),
            FairRound("Round three: confetti", FairPost.Cannon)),
        new("8.3", "Goodbyes",
            Scene("The badge goes back", SceneId.Goodbyes),
            new Act1Stop("Case closed screen", s => s.Act1Victory is { Showing: true }),
            Roam("Free roam afterwards", s => Done(s, MilestoneId.SchoolFairFinale)))
    ];

    public static IEnumerable<(Act1Sequence Sequence, Act1Stop Stop)> Stops =>
        All.SelectMany(sequence => sequence.Stops.Select(stop => (sequence, stop)));

    /// <summary>Finds what a code asks for: 2.3 is the main event of that sequence, and 2.3.1 its first stop. Null when there is no such stop.</summary>
    public static (Act1Sequence Sequence, Act1Stop Stop)? Find(string code)
    {
        foreach (var sequence in All)
        {
            if (sequence.Code.Equals(code, StringComparison.OrdinalIgnoreCase)) return (sequence, sequence.Main);
            foreach (var stop in sequence.Stops)
                if (sequence.CodeOf(stop).Equals(code, StringComparison.OrdinalIgnoreCase)) return (sequence, stop);
        }
        return null;
    }

    /// <summary>The sequence being played right now, or null when it cannot be told.</summary>
    public static Act1Sequence? Current(GameState state) =>
        state.Scene is { } scene ? OwnerOf(scene.Id)
        : state.Combat is { Active: true } fight ? All.FirstOrDefault(s => s.Stops.Any(stop => stop.IsHere(state))) ?? OwnerOf(fight.EncounterId)
        : All.LastOrDefault(s => s.Stops.Any(stop => stop.IsHere(state)));

    public static Act1Sequence? OwnerOf(SceneId scene) => All.FirstOrDefault(s => s.Stops.Any(stop => stop.Scene == scene));

    private static Act1Sequence? OwnerOf(CombatEncounterId fight) => fight switch
    {
        CombatEncounterId.EarlyBullyAmbush => Find("2.3")?.Sequence,
        CombatEncounterId.RooftopShowdown => Find("4.1")?.Sequence,
        CombatEncounterId.GangHangoutRaid => Find("5.3")?.Sequence,
        CombatEncounterId.SchoolFairFinale => Find("8.2")?.Sequence,
        _ => throw new ArgumentOutOfRangeException(nameof(fight), fight, null)
    };

    private static bool Done(GameState state, MilestoneId id) => CaseBoard.IsCompleted(state.CaseBoard, id);

    private static Act1Stop Scene(string name, SceneId id) =>
        new(name, s => s.Scene is { Beat: 0, BeatEntered: false } scene && scene.Id == id) { Scene = id };

    private static Act1Stop Training(string name, SceneId id, NpcId friend) => Scene($"Training with {name}", id) with { Friend = friend };

    private static Act1Stop Fight(string name, CombatEncounterId id, Func<CombatState, bool> isHere) =>
        new(name, s => s.Scene == null && s.Combat is { Active: true } combat && combat.EncounterId == id && isHere(combat));

    private static Act1Stop Round(string name, int index) =>
        Fight(name, CombatEncounterId.RooftopShowdown, c => c.Rounds is { BreakTimer: <= 0f } rounds && rounds.Round == index);

    private static Act1Stop FairRound(string name, FairPost post) =>
        Fight(name, CombatEncounterId.SchoolFairFinale, c => c.Fair is { BreakTimer: <= 0f } fair && fair.Post == post);

    private static Act1Stop Roam(string name, Func<GameState, bool> isHere) =>
        new(name, s => s.Scene == null && s.Combat is not { Active: true } && s.Act1Victory is not { Showing: true } && isHere(s)) { IsFreeRoam = true };
}
