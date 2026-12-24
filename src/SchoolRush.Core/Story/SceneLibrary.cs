using static SchoolRush.Core.SceneCast;

namespace SchoolRush.Core;

/// <summary>Every story scene, written as a list of beats.</summary>
public static class SceneLibrary
{
    private const string DancedFlag = "mascot_dance";
    private const string SalutedFlag = "mascot_salute";
    private const string WoofedFlag = "mascot_woof";

    private static readonly IReadOnlyDictionary<SceneId, SceneScript> Scenes = new Dictionary<SceneId, SceneScript>
    {
        [SceneId.CivicDay] = CivicDay(),
        [SceneId.StudentId] = StudentId(),
        [SceneId.TheGate] = TheGate(),
        [SceneId.PelicanBriefing] = PelicanBriefing()
    };

    public static SceneScript Get(SceneId id) => Scenes[id];

    private static Func<GameState, bool> Chose(string flag) => state => state.WorldFlags.Contains(flag);

    private static bool InCoop(GameState state) => state.Players.Count(p => p.IsConnected) > 1;

    private static bool Alone(GameState state) => !InCoop(state);

    /// <summary>P.1: guard the badge in the police mascot suit, lose it, give chase and fall over a marching band.</summary>
    private static SceneScript CivicDay()
    {
        const float bandAt = 38f;
        ScenePoint[] escape = [new(13.5f, 8.3f), new(19f, 8.3f), new(20.5f, 6.7f), new(24.5f, 6.7f), new(26.5f, 8.3f), new(31f, 8.3f), new(32.5f, 6.7f), new(36f, 6.7f), new(39f, 7.7f), new(46.4f, 7.7f)];

        return new SceneScript(MusicTrack.ClassroomStudy, SceneId.StudentId,
        [
            new Act(s =>
            {
                s.CutTo(ZoneId.CivicDay, new(3.5f, 7.6f), new(2.4f, 8.6f), Direction.E);
                s.Scene.Costume = SceneCostume.Mascot;
                s.Place(Stand, 9.5f, 6.2f);
                s.Place(Thief, SceneCast.Get(TubaPlayer).Name, SceneCast.Get(Thief).Look, 13.2f, 5.0f);
                s.Place(Kid, 14.5f, 10.4f, Direction.W);
                s.Place(Drummer, 39.6f, 6.0f);
                s.Place(Trumpeter, 41.2f, 6.2f, Direction.W);
                PlaceVisitor(s, 3, 6.4f, 4.6f, Direction.E);
                PlaceVisitor(s, 8, 11.2f, 10.6f, Direction.N);
                PlaceVisitor(s, 10, 17.0f, 10.8f, Direction.N);
                PlaceVisitor(s, 5, 25.2f, 10.7f, Direction.N);
                PlaceVisitor(s, 12, 29.0f, 10.9f, Direction.N);
                PlaceVisitor(s, 6, 36.5f, 10.6f, Direction.N);
                s.Caption("Civic Day", "Sunday morning. One badge, one dog suit.");
            }),
            new Say(LouRadio, "Big day, kid. You're guarding the Mayor's Star Badge. All you have to do is stand next to it and wag.") { When = Alone },
            new Say(LouRadio, "Big day, kids. You're guarding the Mayor's Star Badge. All you have to do is stand next to it and wag.") { When = InCoop },
            new Explore("Walk to your post beside the badge  [{walk}]", s => s.AnyoneNear(Stand, 2f)),

            new Walk(Kid, new(12.2f, 9.2f), new(10.8f, 7.4f)) { Wait = true, Speed = 4.2f },
            new Act(s => s.Meet(Kid)),
            new Say(Kid, "Mister Dog! Are you a REAL police dog?"),
            new Choose(Kid, "Do a trick! Do a trick! Do a trick!",
                new("Do a little dance.", DancedFlag),
                new("Give a crisp salute.", SalutedFlag),
                new("\"Woof.\"", WoofedFlag)),
            new Act(s => s.Effect(SceneEffectKind.Stars, s.Leader.WorldX, s.Leader.WorldY - 1.6f)) { When = Chose(DancedFlag) },
            new Say(Kid, "Your tail came off. That was the best one.") { When = Chose(DancedFlag) },
            new Say(Kid, "My dog can't do that. My dog can't do anything.") { When = Chose(SalutedFlag) },
            new Say(Kid, "That was a person SAYING woof.") { When = Chose(WoofedFlag) },

            new Act(s =>
            {
                s.Place(Thief, 12.4f, 6.7f, Direction.W);
                s.Place(Stand, "", LookOf(SetPiece.EmptyStand), 9.5f, 6.2f);
                for (var i = 0; i < 5; i++) s.Effect(SceneEffectKind.RedChalk, 8.7f + i * 0.45f, 5.4f + i % 2 * 0.6f, 0.9f + i * 0.15f);
                s.Events.Add(SimSoundEvent.GadgetThrow);
            }),
            new Pause(0.9f),
            new Say(Kid, "Mister Dog? Is the star allowed to leave?"),
            new Act(s =>
            {
                s.Meet(Thief);
                s.Effect(SceneEffectKind.Alert, s.Leader.WorldX, s.Leader.WorldY - 1.8f);
                s.Events.Add(SimSoundEvent.SuspicionUp);
            }),
            new Say(You, "Hey! That's the Chief's badge!"),

            new Walk(Thief, escape),
            new Explore("Chase the thief!  Hold [{run}] to run", s => s.Players.Any(p => p.WorldX >= bandAt)) { Pace = 0.92f, EachTick = LeadTheChase },
            new Act(s =>
            {
                TripInto(s, bandAt + 1.4f, 7.4f);
                s.Scene.PlayersFallen = true;
                s.Place(Drummer, 38.6f, 5.6f);
                s.Place(Trumpeter, 41.6f, 6.0f, Direction.W);
                s.Place(TubaPlayer, 42.0f, 8.6f, Direction.W);
                for (var i = 0; i < 6; i++) s.Effect(SceneEffectKind.Confetti, bandAt - 0.4f + i * 0.8f, 5.8f + i % 3 * 0.8f, 1.6f);
                s.Callout(bandAt + 1.4f, 9.9f, "OOMPAH!", "#F6D476");
                s.Events.Add(SimSoundEvent.EnemyKo);
            }),
            new Walk(Thief, new ScenePoint(46.4f, 7.7f)) { Speed = 7f },
            new Pause(1.4f),
            new Act(s => s.Remove(Thief)),
            new Say(LouRadio, "Suspect is heading... away from you, kid."),
            new Say(Partner, "I would like it noted that I tripped over YOU.") { When = InCoop },
            new Say(Drummer, "So that's not our tuba player. Our tuba player doesn't even own a case."),
            new Say(TubaPlayer, "It's just always on me."),
            new Say(You, "Tell the Chief I'm in pursuit. Tell her I'm in pursuit from a lying-down position.")
        ]);
    }

    private static void PlaceVisitor(SceneStage stage, int row, float x, float y, Direction facing) =>
        stage.Place($"visitor_{row}", "", new CastLook(CastSheet.School, row), x, y, facing);

    /// <summary>Keeps the thief just out of reach but never out of sight, trailing red chalk.</summary>
    private static void LeadTheChase(SceneStage stage, float dt)
    {
        const float puffEvery = 0.3f;
        var thief = stage.Actor(Thief);
        var lead = thief.X - stage.Players.Max(p => p.WorldX);
        thief.Speed = lead > 8f ? 0f : lead < 4f ? 8.5f : 5.6f;
        if (thief.Speed == 0f) thief.Facing = Direction.W;
        else if ((int)(stage.Scene.BeatTime / puffEvery) != (int)((stage.Scene.BeatTime - dt) / puffEvery))
            stage.Effect(SceneEffectKind.RedChalk, thief.X - 0.4f, thief.Y - 0.2f, 0.8f);
    }

    /// <summary>Drops everyone in a heap. Whoever was still far behind arrives in it as well.</summary>
    private static void TripInto(SceneStage stage, float x, float y)
    {
        foreach (var player in stage.Players)
            (player.WorldX, player.WorldY) = player.PlayerId == stage.Scene.LeaderId ? (x, y) : (x - 0.6f, y + 1.1f);
    }

    /// <summary>P.2: the Chief's video call. The student ID form is the character creator.</summary>
    private static SceneScript StudentId() => new(MusicTrack.ClassroomStudy, SceneId.TheGate,
    [
        new Act(s =>
        {
            (s.Scene.Backdrop, s.Scene.Costume) = (SceneBackdrop.VideoCall, SceneCostume.None);
            s.Caption("Later that morning", "Incoming call: Chief Vance");
        }),
        new Say(Vance, "You lost my badge dressed as a dog. You look sixteen. Congratulations.") { When = Alone },
        new Say(Vance, "You two lost my badge dressed as dogs. You look sixteen. Congratulations.") { When = InCoop },
        new Say(You, "On the promotion?"),
        new Say(Vance, "On being sixteen."),
        new Say(Vance, "There is a video of the dance. Somebody has added music.") { When = Chose(DancedFlag) },
        new Say(Vance, "Witnesses say you saluted. The badge was leaving at the time.") { When = Chose(SalutedFlag) },
        new Say(Vance, "One witness, aged seven, states that you said the word \"woof\".") { When = Chose(WoofedFlag) },
        new Say(Vance, "The thief left red chalk dust all the way to Willow Creek Boarding High. As of tonight, you're enrolled."),
        new Say(You, "In high school. Again."),
        new Say(Vance, "That suit did one thing right: nobody has seen your face. So this is who you are now. Fill in the form. Pick a name you'll answer to."),
        new FillInStudentId(),
        new Say(Vance, "\"{name}.\" Hm. It's on the card now, so it's who you are."),
        new Say(Vance, "And \"{partner}.\" Fine. You've never met each other. Try to look like it.") { When = InCoop },
        new Say(Vance, "Lou is already inside, as the janitor. He tells me he's a natural. Find him on Monday."),
        new Say(You, "How long have I got?"),
        new Say(Vance, "As long as it takes. Go to class. Make friends. People who rush get caught. People who belong get told things."),
        new Say(Vance, "Oh, and {first}? No dogs.")
    ]);

    /// <summary>P.3: drag the trunk to the gate, meet Nadia, and let a charming senior carry the bag.</summary>
    private static SceneScript TheGate()
    {
        const string stiff = "gate_stiff", charming = "gate_charming", lost = "gate_lost";
        const string shared = "victor_carried_bag", refused = "victor_refused";
        const string moving = "cover_moving", trouble = "cover_trouble", food = "cover_food";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.CutTo(ZoneId.SchoolGate, new(2.4f, 13.9f), new(3.6f, 13.9f), Direction.E);
                s.Scene.Backdrop = SceneBackdrop.World;
                s.Place(Trunk, 1.3f, 13.9f);
                s.Place(Nadia, 13.7f, 12.6f);
                s.Caption("Willow Creek Boarding High", "Sunday, golden hour");
            }),
            new TalkTo("Drag your trunk to the gate and talk to the girl with the clipboard  [{talk}]", Nadia)
            {
                Pace = 0.62f,
                EachTick = (s, dt) => s.Drag(Trunk, s.Leader.WorldX, s.Leader.WorldY, dt)
            },
            new Act(s =>
            {
                s.FetchPartner(new(11.6f, 13.6f));
                s.Meet(Nadia);
            }),
            new Say(Nadia, "Welcome to Willow Creek! You're four minutes late, which is basically on time."),
            new Say(Nadia, "I'm Nadia. Welcome committee, fair committee, music club. On Sundays, all of those are me."),
            new Choose(Nadia, "And you are...? I have a list. I have several lists.",
                new("\"{first}, reporting for... school.\"", stiff),
                new("\"{first}. That's a great clipboard.\"", charming),
                new("\"Is there a list for lost people?\"", lost)),
            new Say(Nadia, "We mostly just say hi here. But I love the posture. Very organised spine.") { When = Chose(stiff) },
            new Act(s => s.Effect(SceneEffectKind.Heart, s.Actor(Nadia).X, s.Actor(Nadia).Y - 1.7f)) { When = Chose(charming) },
            new Say(Nadia, "It has its own pen! On a string! Finally, somebody noticed.") { When = Chose(charming) },
            new Say(Nadia, "There is! Congratulations, {first}, you're at the top of it.") { When = Chose(lost) },

            new Act(s => s.Place(Victor, 11.2f, 12.1f)),
            new Walk(Victor, new ScenePoint(11.2f, 12.9f)) { Wait = true, Speed = 2.6f },
            new Act(s => s.Meet(Victor)),
            new Say(Victor, "Let me get that bag."),
            new Choose(Victor, "That trunk looks like it's winning.",
                new("\"Thanks. It's mostly socks.\"", shared),
                new("\"I can manage. Probably.\"", refused)),
            new Say(Victor, "Then these are the best-protected socks in the whole school.") { When = Chose(shared) },
            new Say(Victor, "I believe you. I'll just walk next to it and look helpful.") { When = Chose(refused) },
            new Say(Nadia, "That's Victor. He's a senior. He carries everyone's bags. Last year he carried a piano. Well, half."),
            new Choose(Victor, "So what brings you here halfway through term?",
                new("\"My family moves around a lot.\"", moving),
                new("\"Trouble at my old school.\"", trouble),
                new("\"I heard the food was good.\"", food)),
            new Say(Victor, "That's hard. Well, you're here now. If you ever need anything, ask for me.") { When = Chose(moving) },
            new Say(Victor, "I won't ask. Everybody deserves a clean start. If you ever need anything, ask for me.") { When = Chose(trouble) },
            new Say(Victor, "Somebody lied to you, and I'm sorry. If you ever need anything, ask for me. Especially a sandwich.") { When = Chose(food) },
            new Say(Nadia, "Dorm 204, up the stairs. Homeroom is at half past eight, curfew is ten, and Mr. Pembrook means it. See you Monday!"),
            new Say(You, "(One day in, and I've got a room, a schedule and someone to carry my socks. Undercover is easy.)"),
            new Act(s =>
            {
                s.CutTo(ZoneId.DormRoom, new(4.5f, 5.8f), new(5.7f, 5.8f), Direction.S);
                s.State.WorldFlags.Add(SceneDirector.OpeningDoneFlag);
                (s.State.ToastMessage, s.State.ToastTimer) = ("Monday, 07:00. Day 1 at Willow Creek! Check your corkboard or explore.", 5f);
            })
        ]);
    }

    /// <summary>1.1: Lou briefs the players from behind a mop. Two teachers walk past, and Suspicion goes up and comes down once.</summary>
    private static SceneScript PelicanBriefing()
    {
        const string janitor = "greeted_janitor", moppy = "greeted_mop", silent = "greeted_silent";
        const string wax = "alibi_wax", uncle = "alibi_uncle", tea = "alibi_tea";
        const float scare = 22f;

        return new SceneScript(MusicTrack.StealthInvestigation, null,
        [
            new Act(s =>
            {
                s.TakeOver(Lou);
                s.TakeOver(Mercer);
                s.TakeOver(Pembrook);
                s.FetchPartner(new(16.2f, 5.2f));
                s.Meet(Lou);
                s.Caption("Code phrase: pelican", "Monday, by the janitor's closet");
            }),
            new Say(Lou, "Psst! Over here, kid. Don't look directly at the mop.") { Voice = VoiceLine.LouBriefing },
            new Act(s => CaseBoard.AddClue(s.State, "badge_stolen", "Stolen Mayor's Star Badge",
                "Chief Vance's badge was snatched on Civic Day by someone in a band uniform. Red chalk dust was left behind, and the trail leads to Willow Creek.",
                s.Leader.Zone, s.Leader.PlayerId, s.Events)),
            new Say(Lou, "Chief Vance's badge is gone. Follow the red chalk, and keep your cover.") { Voice = VoiceLine.LouCase },
            new Say(You, "I know it's gone, Lou. I was the dog."),
            new Say(Lou, "Now, we need a code phrase. If anyone's listening, I say: \"The pelican sweeps at noon.\" And then you say..."),

            new Walk(Mercer, new(10.9f, 4.1f), new(12.4f, 5.1f), new(14.0f, 6.0f)) { Speed = 4.4f, Wait = true },
            new Act(s =>
            {
                s.Meet(Mercer);
                s.Effect(SceneEffectKind.Alert, s.Actor(Lou).X, s.Actor(Lou).Y - 1.8f);
                s.Events.Add(SimSoundEvent.Interact);
            }),
            new Say(Lou, "Teacher! Don't look at the mop. Act normal!"),
            new Choose(Mercer, "Is everything all right over here?",
                new("\"Greetings, fellow janitor.\"", janitor),
                new("\"Nice mop. Very... moppy.\"", moppy),
                new("Say nothing. Sweat a little.", silent)),
            new Act(s =>
            {
                s.Scene.ShowsSuspicion = true;
                s.RaiseSuspicion(scare);
            }),
            new Say(Lou, "...We'll work on it."),
            new Say(Lou, "See that bar? That's Suspicion. If it ever fills up, your cover's blown. She's still looking. Hands still, face boring."),
            new HoldStill("Act normal: let go of the keys until she loses interest", 2.6f),
            new Act(s => s.LowerSuspicion(scare)),
            new Say(Mercer, "...Homeroom 2B, half past eight. Do bring a pencil."),
            new Walk(Mercer, new(12.4f, 5.1f), new(10.9f, 4.1f), new(6.0f, 3.6f)) { Speed = 3.6f },
            new Say(Lou, "See? Boring is beautiful. Class, a tidy uniform, a good excuse from yours truly: that's how the bar comes down."),

            new Walk(Pembrook, new(13.6f, 11.6f), new(14.6f, 6.2f)) { Speed = 5f, Wait = true },
            new Act(s =>
            {
                s.Meet(Pembrook);
                s.Effect(SceneEffectKind.Alert, s.Actor(Lou).X, s.Actor(Lou).Y - 1.8f);
            }),
            new Say(Pembrook, "Janitor. That mop is upside down."),
            new Say(Lou, "It's... drying, sir."),
            new Choose(Pembrook, "And you. What business does a student have with a janitor?",
                new("\"Floor wax. For chemistry.\"", wax),
                new("\"He's like an uncle to me.\"", uncle),
                new("\"Is that a new teacup, sir?\"", tea)),
            new Say(Pembrook, "Hm. Initiative. How unusual.") { When = Chose(wax) },
            new Say(Pembrook, "How touching. Mine only sends postcards.") { When = Chose(uncle) },
            new Say(Pembrook, "...It is, in fact. You have a good eye. Carry on.") { When = Chose(tea) },
            new Walk(Pembrook, new ScenePoint(13.8f, 9f)) { Speed = 3f, Wait = true },
            new Say(Lou, "Phew. Okay. So, the badge..."),
            new Act(s =>
            {
                s.Meet(Pembrook);
                s.Effect(SceneEffectKind.Alert, s.Actor(Pembrook).X, s.Actor(Pembrook).Y - 1.8f);
                s.Events.Add(SimSoundEvent.SuspicionUp);
            }),
            new Say(Pembrook, "One more thing."),
            new Say(Pembrook, "Curfew. Ten o'clock. Good morning."),
            new Walk(Pembrook, new(13.6f, 11.6f), new(7.2f, 12.2f)) { Speed = 3.6f },
            new Say(Lou, "I aged four years. Listen: go to Ms. Mercer's Homeroom 2B and be a student. Pin whatever you find to the corkboard in your room."),
            new Say(Lou, "And take your time. The badge isn't going anywhere, and neither is this floor."),
            new Say(You, "The pelican sweeps at noon."),
            new Say(Lou, "That's MY line."),
            new Act(s => CaseBoard.CompleteMilestone(s.State, MilestoneId.HandlerBriefing, s.Leader.PlayerId, s.Events))
        ]);
    }
}
