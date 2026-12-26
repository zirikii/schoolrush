using static SchoolRush.Core.SceneCast;

namespace SchoolRush.Core;

/// <summary>Every story scene, written as a list of beats.</summary>
public static partial class SceneLibrary
{
    private const string DancedFlag = "mascot_dance";
    private const string SalutedFlag = "mascot_salute";
    private const string WoofedFlag = "mascot_woof";
    private const string QuizHonestFlag = "quiz_honest";
    private const string QuizPeekedFlag = "quiz_peeked";
    private const string QuizNudgedFlag = "quiz_nudged";
    private const string QuizCaughtFlag = "quiz_peek_caught";
    private const string HeatOwnedFlag = "heat_owned_up";
    private const string HeatQuietFlag = "heat_kept_quiet";
    private const string HeatDistractedFlag = "heat_distracted";
    private const string TeaDrunkFlag = "tea_drunk";
    private const string TeaSniffedFlag = "tea_sniffed";
    private const string TeaRefusedFlag = "tea_refused";

    private static readonly IReadOnlyDictionary<SceneId, SceneScript> Scenes = new Dictionary<SceneId, SceneScript>
    {
        [SceneId.CivicDay] = CivicDay(),
        [SceneId.StudentId] = StudentId(),
        [SceneId.TheGate] = TheGate(),
        [SceneId.PelicanBriefing] = PelicanBriefing(),
        [SceneId.PopQuiz] = PopQuiz(),
        [SceneId.TakeTheHeat] = TakeTheHeat(),
        [SceneId.FirstNight] = FirstNight(),
        [SceneId.BleachersLunch] = BleachersLunch(),
        [SceneId.BandPractice] = BandPractice(),
        [SceneId.RoccoShakedown] = RoccoShakedown(),
        [SceneId.NineSeconds] = NineSeconds(),
        [SceneId.IcePack] = IcePack(),
        [SceneId.TrainWithLou] = TrainWithLou(),
        [SceneId.TrainWithNadia] = TrainWithNadia(),
        [SceneId.TrainWithTessa] = TrainWithTessa(),
        [SceneId.TrainWithDanny] = TrainWithDanny(),
        [SceneId.AfterCurfew] = AfterCurfew(),
        [SceneId.TheHaiku] = TheHaiku(),
        [SceneId.OnTheRoof] = OnTheRoof(),
        [SceneId.WhatRoccoOwes] = WhatRoccoOwes(),
        [SceneId.FairKeyLead] = FairKeyLead(),
        [SceneId.TubaCaseLead] = TubaCaseLead(),
        [SceneId.ChalkCuffLead] = ChalkCuffLead(),
        [SceneId.PinTheSuspect] = PinTheSuspect(),
        [SceneId.MercerKnows] = MercerKnows(),
        [SceneId.InsideTheShed] = InsideTheShed(),
        [SceneId.ViperGetsAway] = ViperGetsAway(),
        [SceneId.DannyFindsTheBadge] = DannyFindsTheBadge(),
        [SceneId.EmptySeat] = EmptySeat(),
        [SceneId.FullBench] = FullBench(),
        [SceneId.SettingUp] = SettingUp(),
        [SceneId.LanternNight] = LanternNight(),
        [SceneId.FairOpens] = FairOpens(),
        [SceneId.VipersShow] = VipersShow(),
        [SceneId.Goodbyes] = Goodbyes(),
        [SceneId.MercerRedInk] = MercerRedInk(),
        [SceneId.MercerBadge] = MercerBadge(),
        [SceneId.MercerConfession] = MercerConfession(),
        [SceneId.MercerFinale] = MercerFinale(),
        [SceneId.PembrookSteep] = PembrookSteep(),
        [SceneId.PembrookBadge] = PembrookBadge(),
        [SceneId.PembrookConfession] = PembrookConfession(),
        [SceneId.PembrookFinale] = PembrookFinale(),
        [SceneId.ClaraRadish] = ClaraRadish(),
        [SceneId.ClaraBadge] = ClaraBadge(),
        [SceneId.ClaraConfession] = ClaraConfession(),
        [SceneId.ClaraFinale] = ClaraFinale(),
        [SceneId.JulianTempo] = JulianTempo(),
        [SceneId.JulianBadge] = JulianBadge(),
        [SceneId.JulianConfession] = JulianConfession(),
        [SceneId.JulianFinale] = JulianFinale(),
        [SceneId.GardenStroll] = GardenStroll(),
        [SceneId.RooftopTea] = RooftopTea(),
        [SceneId.MusicDuet] = MusicDuet(),
        [SceneId.WillowPicnic] = WillowPicnic()
    };

    public static SceneScript Get(SceneId id) => Scenes[id];

    private static Func<GameState, bool> Chose(string flag) => state => state.WorldFlags.Contains(flag);

    private static bool InCoop(GameState state) => state.Players.Count(p => p.IsConnected) > 1;

    private static bool Alone(GameState state) => !InCoop(state);

    /// <summary>P.1: guard the badge in the police mascot suit, lose it, give chase and fall over a marching band.</summary>
    private static SceneScript CivicDay()
    {
        return new SceneScript(MusicTrack.ClassroomStudy, SceneId.StudentId,
        [
            new Act(s =>
            {
                s.CutTo(ZoneId.CivicDay, new(1.6f, 7.6f), new(1.6f, 8.8f), Direction.E);
                s.Scene.Costume = SceneCostume.Mascot;
                s.Place(Stand, 9.5f, 6.2f);
                s.Place(Thief, SceneCast.Get(TubaPlayer).Name, SceneCast.Get(Thief).Look, 13.6f, 5.2f);
                s.Place(Kid, 71.2f, 8.3f, Direction.W);
                foreach (var (who, x, waitsAt, _, _) in Band) s.Place(who, x, waitsAt);
                foreach (var (row, x, y, facing, _, _) in Visitors) PlaceVisitor(s, row, x, y, facing);
            }),
            .. CivicDayMorning(),
            new Say(LouRadio, "Big day, kid. You're guarding the Mayor's Star Badge. All you have to do is stand next to it and wag.") { When = Alone },
            new Say(LouRadio, "Big day, kids. You're guarding the Mayor's Star Badge. All you have to do is stand next to it and wag.") { When = InCoop },
            new Explore("Walk to your post beside the badge  [{walk}]", s => s.AnyoneNear(Stand, 2f)),
            .. PhotoWithTheDog(),

            new Walk(Kid) { Wait = true },
            new Walk(Kid) { To = s => [s.BesideLeader(Kid)], Wait = true, Speed = 4.2f },
            new Act(s => s.Meet(Kid)),
            new Say(Kid, "Mister Dog! Are you a REAL police dog?"),
            // Everybody is looking at the kid, so this is when the tuba player comes for a closer look.
            new Walk(Thief, new ScenePoint(11.6f, 5.4f)) { Speed = 1.6f },
            new Choose(Kid, "Do a trick! Do a trick! Do a trick!",
                new("Do a little dance.", DancedFlag),
                new("Give a crisp salute.", SalutedFlag),
                new("\"Woof.\"", WoofedFlag)),
            new Act(s => s.Effect(SceneEffectKind.Stars, s.Leader.WorldX, s.Leader.WorldY - 1.6f)) { When = Chose(DancedFlag) },
            new Say(Kid, "Your tail came off. That was the best one.") { When = Chose(DancedFlag) },
            new Say(Kid, "My dog can't do that. My dog can't do anything.") { When = Chose(SalutedFlag) },
            new Say(Kid, "That was a person SAYING woof.") { When = Chose(WoofedFlag) },

            new Walk(Thief, new ScenePoint(10.5f, 6.1f)) { Wait = true, Speed = 2.6f },
            new Act(s =>
            {
                s.Actor(Thief).Facing = Direction.W;
                s.Actor(Thief).Name = SceneCast.Get(Thief).Name;
                s.Place(Stand, "", LookOf(SetPiece.EmptyStand), 9.5f, 6.2f);
                for (var i = 0; i < 5; i++) s.Effect(SceneEffectKind.RedChalk, 8.7f + i * 0.45f, 5.4f + i % 2 * 0.6f, 0.9f + i * 0.15f);
                s.Events.Add(SimSoundEvent.GadgetThrow);
            }),
            new Pause(0.6f),
            new Walk(Thief, new(11.8f, 6.6f), new(14.8f, 7.2f)) { Speed = 2.4f },
            new Pause(0.7f),
            new Say(Kid, "Mister Dog? Is the star allowed to leave?"),
            new Walk(Thief) { Wait = true },
            new Act(s =>
            {
                s.Meet(Thief);
                s.Effect(SceneEffectKind.Alert, s.Leader.WorldX, s.Leader.WorldY - 1.8f);
                s.Events.Add(SimSoundEvent.SuspicionUp);
            }),
            new Say(You, "Hey! That's the Chief's badge!"),

            new Walk(Thief, new(20f, 7.4f), new(24.5f, 9.4f), new(37.5f, 9.4f), new(42f, 7.8f), new(54f, 7.8f), new(59f, 8.7f), OutOfTheGate) { Speed = 1f, Leaves = true },
            new Explore("Chase the thief!  Hold [{run}] to run", s => s.Players.Any(p => p.WorldX >= TripsAt))
            {
                Pace = 0.92f,
                EachTick = (s, dt) =>
                {
                    LeadTheChase(s, dt);
                    CheerOnTheDog(s);
                    if (s.Scene.Find(Thief) is not { X: <= TripsAt }) MarchAcross(s);
                }
            },
            new Act(s =>
            {
                if (s.Scene.Find(Thief) != null) s.Send(Thief, 6.6f, OutOfTheGate);
                CatchUpTheStraggler(s);
            }),
            new Carry(IntoTheBand, 6.2f),
            new Act(s =>
            {
                s.Scene.PlayersFallen = true;
                foreach (var (who, _, _, _, scatters) in Band) s.Send(who, 3.4f, scatters);
                for (var i = 0; i < 6; i++) s.Effect(SceneEffectKind.Confetti, s.Leader.WorldX - 0.8f + i * 0.6f, s.Leader.WorldY - 1.4f + i % 3 * 0.7f, 1.6f);
                s.Callout(s.Leader.WorldX, s.Leader.WorldY - 0.8f, "OOMPAH!", "#F6D476");
                s.Events.Add(SimSoundEvent.EnemyKo);
            }),
            new Pause(0.5f),
            new Act(s =>
            {
                foreach (var (who, _, _, _, _) in Band) s.Watch(s.Actor(who), s.Leader);
            }),
            new Walk(Thief) { Wait = true },
            new Pause(0.5f),
            new Say(LouRadio, "Suspect is heading... away from you, kid."),
            new Say(Partner, "I would like it noted that I tripped over YOU.") { When = InCoop },
            new Say(Drummer, "So that's not our tuba player. Our tuba player doesn't even own a case."),
            new Say(TubaPlayer, "It's just always on me."),
            new Say(You, "Tell the Chief I'm in pursuit. Tell her I'm in pursuit from a lying-down position."),
            new Fade(1f, 0.9f)
        ]);
    }

    /// <summary>Where the chase ends: the players lose their feet here, just short of the line the band crosses the path on.</summary>
    private const float TripsAt = 58f, FallsAt = 59.3f;

    /// <summary>Through the gap in the hedge and on down the lane, past the edge of what anyone can see.</summary>
    private static ScenePoint OutOfTheGate => new(73f, 8.3f);

    /// <summary>
    /// The marching band, front to back, waiting on the lawn for their turn to cross. They march in a zigzag line so each of
    /// them can be seen past the next, and jump clear when a dog runs into them.
    /// </summary>
    private static readonly (string Who, float X, float WaitsAt, float StopsAt, ScenePoint Scatters)[] Band =
    [
        (TubaPlayer, 60.9f, 4.9f, 8.6f, new(61.7f, 8.7f)),
        (Drummer, 62.3f, 3.6f, 7.3f, new(63.6f, 7.4f)),
        (Trumpeter, 60.9f, 2.2f, 5.9f, new(61.6f, 5.6f))
    ];

    /// <summary>People enjoying Civic Day, and what they shout as a small boy and then a police dog run past. The rest only look up.</summary>
    private static readonly (int Row, float X, float Y, Direction Facing, string Hello, string Cheer)[] Visitors =
    [
        (3, 6.4f, 4.6f, Direction.S, "", "Go on, boy!"),
        (8, 11.2f, 10.6f, Direction.N, "", "Is this part of the show?"),
        (10, 17.5f, 6.1f, Direction.N, "By the badge, love!", "Ooh, is it a parade?"),
        (5, 25.2f, 12.6f, Direction.N, "", "Run, doggy, run!"),
        (12, 32.6f, 12.7f, Direction.N, "Careful of the pie!", "He went THAT way!"),
        (6, 44.6f, 10.8f, Direction.N, "Morning! Slow down!", "Who's a good boy?"),
        (1, 35.4f, 8.5f, Direction.W, "", ""),
        (2, 36.6f, 8.5f, Direction.W, "", ""),
        (0, 38.6f, 4.9f, Direction.S, "", ""),
        (13, 39.9f, 4.9f, Direction.S, "", ""),
        (9, 53.8f, 5f, Direction.S, "", ""),
        (7, 55.1f, 5f, Direction.S, "", "")
    ];

    private static string VisitorKey(int row) => $"visitor_{row}";

    private static void PlaceVisitor(SceneStage stage, int row, float x, float y, Direction facing) =>
        stage.Place(VisitorKey(row), "", new CastLook(CastSheet.School, row), x, y, facing);

    /// <summary>
    /// Keeps the thief just out of reach but never out of sight, trailing red chalk. He eases off as his lead grows instead
    /// of stopping dead, so his pace settles a few tiles ahead of anyone who keeps moving. Only when nobody is close does he
    /// put the case down for a breather, and then somebody has to come well within reach before he bolts again.
    /// </summary>
    private static void LeadTheChase(SceneStage stage, float dt)
    {
        const float flatOut = 7.8f, jogging = 3.2f, close = 3f, far = 8.5f;
        const float restsAt = 9f, boltsAt = 6.5f, acceleration = 12f, puffEvery = 0.3f;
        if (stage.Scene.Find(Thief) is not { } thief) return;
        var lead = thief.X - stage.Players.Max(p => p.WorldX);
        var resting = thief.Speed == 0f;
        // Nobody stops for breath in front of an oncoming marching band.
        var mayRest = thief.X < TripsAt - 2f;
        var pace = mayRest && lead > (resting ? boltsAt : restsAt) ? 0f
            : flatOut + (jogging - flatOut) * Math.Clamp((lead - close) / (far - close), 0f, 1f);
        thief.Speed += Math.Clamp(pace - thief.Speed, -acceleration * dt, acceleration * dt);

        if (thief.Speed == 0f)
        {
            if (resting) return;
            thief.Facing = Direction.W;
            stage.Shout(thief, "*huff* ...tubas are HEAVY");
        }
        else if ((int)(stage.Scene.BeatTime / puffEvery) != (int)((stage.Scene.BeatTime - dt) / puffEvery))
            stage.Effect(SceneEffectKind.RedChalk, thief.X - 0.4f, thief.Y - 0.2f, 0.8f);
    }

    /// <summary>Heads turn to follow the dog, and everyone has something to shout as it draws level.</summary>
    private static void CheerOnTheDog(SceneStage stage)
    {
        const float earshot = 6f;
        var dog = stage.Players.MaxBy(p => p.WorldX)!;
        foreach (var (row, _, _, _, _, cheer) in Visitors)
        {
            var visitor = stage.Actor(VisitorKey(row));
            if (visitor.Path.Count > 0) continue;
            var was = visitor.Facing;
            stage.Watch(visitor, dog);
            if (cheer.Length > 0 && was == Direction.W && visitor.Facing != was && SceneStage.Distance(dog, visitor.X, visitor.Y) < earshot)
                stage.Shout(visitor, cheer);
        }
    }

    private static void MarchAcross(SceneStage stage)
    {
        const float marching = 3.2f;
        foreach (var (who, x, waitsAt, stopsAt, _) in Band)
            if (stage.Actor(who) is { Path.Count: 0 } player && player.Y == waitsAt) stage.Send(who, marching, new ScenePoint(x, stopsAt));
    }

    /// <summary>A partner who is still a long way back arrives with a cut, just behind, and runs the last bit like everyone else.</summary>
    private static void CatchUpTheStraggler(SceneStage stage)
    {
        const float behind = 3.5f;
        var front = stage.Players.MaxBy(p => p.WorldX)!;
        foreach (var player in stage.Players)
        {
            if (front.WorldX - player.WorldX <= behind) continue;
            (player.WorldX, player.WorldY) = (front.WorldX - behind, Math.Clamp(front.WorldY + 0.8f, 6.2f, 8.9f));
            stage.State.ZoneTransitionCounter++;
        }
    }

    /// <summary>Where a running dog ends up: straight on into whichever part of the band is in front, and the partner on top.</summary>
    private static ScenePoint IntoTheBand(SceneStage stage, PlayerState player)
    {
        var y = Math.Clamp(stage.Leader.WorldY, 6.2f, 8.2f);
        return player.PlayerId == stage.Scene.LeaderId ? new(FallsAt, y) : new(FallsAt - 0.7f, y + 0.9f);
    }

    /// <summary>
    /// P.2: the Chief's office, still in the dog suit. The student ID form is the character creator, and it opens as the head
    /// comes off, so whoever the player makes there is who was inside all along.
    /// </summary>
    private static SceneScript StudentId() => new(MusicTrack.ClassroomStudy, SceneId.TheGate,
    [
        new Act(s =>
        {
            s.CutTo(ZoneId.PoliceStation, new(16.6f, 6.5f), new(16.6f, 5.2f), Direction.W);
            (s.Scene.Costume, s.Scene.Shade) = (SceneCostume.Mascot, 1f);
            s.Place(Vance, PoliceStation.BehindTheDesk.X, PoliceStation.BehindTheDesk.Y);
            s.Place(Drummer, PoliceStation.InFrontOfTheDesk.X, PoliceStation.InFrontOfTheDesk.Y, Direction.N);
            s.Caption("Later that morning", "Willow Creek Police Station");
        }),
        new Fade(0f, 0.9f),
        new Pause(0.8f),
        new Say(Drummer, "...and then the dog ran straight INTO us. I would like that written down."),
        new Say(Vance, "It is written down. Thank you for coming in."),
        new Walk(Drummer, new(9f, 7.8f), new(14.6f, 8.1f)) { Wait = true, Speed = 3.2f },
        new Act(s => s.Meet(Drummer)),
        new Say(Drummer, "...Good boy."),
        new Walk(Drummer, new(16.8f, 8.1f), PoliceStation.Doorway) { Wait = true, Speed = 3.2f, Leaves = true },
        new Say(Vance, "Come in. Mind the tail."),
        new Carry((s, p) => p.PlayerId == s.Scene.LeaderId ? PoliceStation.OnTheRug : PoliceStation.OnTheRugToo, 2.8f),
        new Act(s => s.Meet(Vance)),
        new Say(Vance, "You lost my badge dressed as a dog.") { When = Alone },
        new Say(Vance, "You two lost my badge dressed as dogs.") { When = InCoop },
        new Say(You, "In my defence, Chief, I can only see out of the nose."),
        new Say(Vance, "There is a video of the dance. Somebody has added music.") { When = Chose(DancedFlag) },
        new Say(Vance, "Witnesses say you saluted. The badge was leaving at the time.") { When = Chose(SalutedFlag) },
        new Say(Vance, "One witness, aged seven, states that you said the word \"woof\".") { When = Chose(WoofedFlag) },
        new Say(Vance, "The thief left red chalk dust all the way to Willow Creek Boarding High. I need somebody inside that school. A student."),
        new Say(You, "Where are you going to find a student?"),
        new Walk(Vance, PoliceStation.RoundTheDesk) { Wait = true, Speed = 3f },
        new Act(s => s.Meet(Vance)),
        new Say(Vance, "That suit did one thing right: nobody has seen your face. Whoever comes out of there is whoever we say it is."),
        new Say(Vance, "So. Head off, please. Fill in the form, and pick a name you'll answer to."),
        new Act(s =>
        {
            foreach (var player in s.Players) player.Facing = Direction.S;
        }),
        new Pause(0.7f),
        new FillInStudentId(),
        new Act(TakeTheHeadOff),
        new Pause(1.8f),
        new Say(Vance, "There you are. You look sixteen. Congratulations.") { When = Alone },
        new Say(Vance, "There you both are. You look sixteen. Congratulations.") { When = InCoop },
        new Act(s => s.Meet(Vance)),
        new Say(You, "On the promotion?"),
        new Say(Vance, "On being sixteen. As of tonight, you're enrolled."),
        new Say(You, "In high school. Again."),
        new Say(Vance, "\"{name}.\" Hm. It's on the card now, so it's who you are."),
        new Say(Vance, "And \"{partner}.\" Fine. You've never met each other. Try to look like it.") { When = InCoop },
        new Say(Vance, "Lou is already inside, as the janitor. He tells me he's a natural. Find him on Monday."),
        new Say(You, "How long have I got?"),
        new Say(Vance, "As long as it takes. Go to class. Make friends. People who rush get caught. People who belong get told things."),
        new Say(Vance, "Oh, and {first}? No dogs."),
        new Fade(1f, 0.7f)
    ]);

    /// <summary>The suit ends up empty on the rug, and the player is standing there in their own face.</summary>
    private static void TakeTheHeadOff(SceneStage stage)
    {
        stage.Scene.Costume = SceneCostume.None;
        foreach (var player in stage.Players)
        {
            stage.MarkPicture($"suit_{player.PlayerId}", SetPiece.FallenMascot, player.WorldX + 0.2f, player.WorldY + 1.7f);
            for (var i = 0; i < 5; i++) stage.Effect(SceneEffectKind.Confetti, player.WorldX - 0.9f + i * 0.45f, player.WorldY - 1.3f + i % 2 * 0.5f, 1.5f);
            stage.Effect(SceneEffectKind.Stars, player.WorldX, player.WorldY - 1.8f, 1.6f);
        }
        stage.Events.Add(SimSoundEvent.ClueFound);
    }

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
                s.Scene.Shade = 1f;
                s.Place(Trunk, 1.3f, 13.9f);
                s.Place(Nadia, 13.7f, 12.6f);
                s.Caption("Willow Creek Boarding High", "Sunday, golden hour");
            }),
            new Fade(0f, 0.9f),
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

            new Walk(Mercer, new(10.9f, 4.1f), new(11.5f, 5.6f), new(14.0f, 6.0f)) { Speed = 4.4f, Wait = true },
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
            new Walk(Mercer, new(11.5f, 5.6f), new(10.9f, 4.1f), new(6.0f, 3.6f)) { Speed = 3.6f },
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

    /// <summary>1.2: sit Ms. Mercer's quiz beside Danny. Uncle Lou has slipped a crib sheet into the leader's pocket.</summary>
    private static SceneScript PopQuiz()
    {
        const string five = "quiz_x_five", ninety = "quiz_train_ninety", falseName = "quiz_alias_name";
        string[] right = [five, ninety, falseName];
        Func<GameState, bool> Scored(int from, int to) => state => right.Count(state.WorldFlags.Contains) is var score && score >= from && score <= to;
        Func<GameState, bool> Peeked(bool caught) => state => state.WorldFlags.Contains(QuizPeekedFlag) && state.WorldFlags.Contains(QuizCaughtFlag) == caught;

        return new SceneScript(MusicTrack.ClassroomStudy, SceneId.TakeTheHeat,
        [
            new Act(s =>
            {
                s.State.WorldFlags.Remove(QuizCaughtFlag);
                s.SkipTo(8, 30);
                s.TakeOver(Mercer);
                s.TakeOver(Danny);
                s.FetchPartner(new(7.4f, 4.6f));
                s.Meet(Mercer);
                s.Caption("Homeroom 2B", "Please clear your desks.");
            }),
            new Say(Mercer, "Our transfer student. Second row, beside Mr. Okafor. He talks.") { When = Alone },
            new Say(Mercer, "Our transfer students. Second row, beside Mr. Okafor. He talks.") { When = InCoop },
            new Say(Danny, "I narrate, Miss."),
            new Act(s =>
            {
                var (leader, partner) = WillowCreekWorld.PlayerSeats;
                s.CutTo(ZoneId.ClassroomsHallway, leader, partner, Direction.N);
                s.Scene.PlayersSeated = true;
                s.Actor(Mercer).Facing = Direction.S;
                s.Place(Lou, 13.4f, 5.9f, Direction.W);
            }),
            new Walk(Lou, new ScenePoint(11.2f, 5.9f)) { Wait = true, Speed = 3.6f },
            new Say(Lou, "Psst. Kid. I put a little something in your pocket this morning. For luck."),
            new Say(Mercer, "Janitor. This floor is clean."),
            new Say(Lou, "It is NOW, ma'am."),
            new Walk(Lou, new(13.6f, 5.9f), new(16.4f, 9.4f), new(16.4f, 13.6f)) { Speed = 4.4f, Leaves = true },
            new Say(You, "(It's a crib sheet. It's in Lou's handwriting. Half of it is about mops.)"),
            new Say(Mercer, "Pop quiz. Eyes on your own paper."),
            new Say(DannyWhisper, "It's always C. Except when it isn't."),
            new Choose(Mercer, "Three questions. You may begin.",
                new("Work it out. How hard can it be?", QuizHonestFlag),
                new("Peek at Lou's crib sheet.", QuizPeekedFlag),
                new("Nudge the boy beside you.", QuizNudgedFlag)),

            new Say(You, "(Okay. I once worked out who stole a police horse. I can do algebra.)") { When = Chose(QuizHonestFlag) },

            new Act(s => s.Scene.ShowsSuspicion = true) { When = Chose(QuizPeekedFlag) },
            new Peek("Hold [{down}] to read. Let go when she turns round!", Mercer, 5f, QuizCaughtFlag) { When = Chose(QuizPeekedFlag) },
            new Say(You, "(\"X is five. The train goes ninety. An alias is a fake name, kid, you HAVE one. If caught, eat this.\")") { When = Chose(QuizPeekedFlag) },

            new Say(DannyWhisper, "First one's five. The train's ninety. For the last one I drew a duck.") { When = Chose(QuizNudgedFlag) },
            new Say(Mercer, "Mr. Okafor. Is there something under the desk?") { When = Chose(QuizNudgedFlag) },
            new Say(Danny, "Only my confidence, Miss.") { When = Chose(QuizNudgedFlag) },

            new Choose(Mercer, "Question one. Three x plus seven is twenty-two. What is x?",
                new("A: Three", "quiz_x_three"),
                new("B: Five", five),
                new("C: Seven", "quiz_x_seven")),
            new Choose(Mercer, "Question two. A train leaves at 8:30, at 60 km an hour. How far has it gone by ten?",
                new("A: 60 km", "quiz_train_sixty"),
                new("B: 120 km", "quiz_train_onetwenty"),
                new("C: 90 km", ninety)),
            new Choose(Mercer, "Question three is vocabulary. What is an \"alias\"?",
                new("A: A false name", falseName),
                new("B: A kind of lizard", "quiz_alias_lizard"),
                new("C: Being somewhere else at the time", "quiz_alias_alibi")),
            new Say(You, "(I feel personally attacked by question three.)"),
            new Say(Mercer, "Pencils down."),

            new Act(s => MarkQuiz(s, right.Count(s.State.WorldFlags.Contains))),
            new Say(Mercer, "Three out of three. I shall be watching you with interest.") { When = Scored(3, 3) },
            new Say(Mercer, "Not three out of three. But the train and I have both seen worse.") { When = Scored(1, 2) },
            new Say(Mercer, "None out of three. Guessing usually gets one. That took effort.") { When = Scored(0, 0) },
            new Say(Mercer, "And all your own work. I can tell by the crossings-out. Thank you.") { When = Chose(QuizHonestFlag) },
            new Say(Mercer, "And you read your own lap very closely. Is it a good lap?") { When = Peeked(caught: true) },
            new Say(Mercer, "And so calm. Nobody is calm in my quizzes. I find it very interesting.") { When = Peeked(caught: false) },
            new Say(Mercer, "And how curious. You and Mr. Okafor both sat next to the same duck.") { When = Chose(QuizNudgedFlag) },
            new Say(Mercer, "Class dismissed. ...One moment. What is this on my floor?"),
            new Say(You, "(My pocket. My pocket is empty. Why is my pocket empty?)")
        ]);
    }

    /// <summary>Hands the paper back, and with it the milestone. Honest work teaches more.</summary>
    private static void MarkQuiz(SceneStage stage, int right)
    {
        var life = stage.State.SchoolLife;
        AcademicRecordSystem.RecordPaper(stage.State, ExamKind.WeeklyQuiz, SchoolLifeSystems.GradeFor(right));
        (life.LastGrade, life.ClassAttendedToday) = (SchoolLifeSystems.GradeFor(right), true);
        if (stage.State.WorldFlags.Contains(QuizHonestFlag)) life.Knowledge = Math.Min(100, life.Knowledge + 4 * right);
        else SkillSystem.AwardXp(stage.State, SkillId.Stealth, 10, stage.Events);
        SkillSystem.AwardXp(stage.State, SkillId.Academics, 9 + 3 * right, stage.Events);
        CaseBoard.AddClue(stage.State, "mercer_probation", "Front-Row Probation",
            "Ms. Mercer found a crib sheet on her floor after the pop quiz. She doesn't miss much, so she's worth watching. She thinks the same about you.",
            stage.Leader.Zone, stage.Leader.PlayerId, stage.Events);
        CaseBoard.CompleteMilestone(stage.State, MilestoneId.CaughtCheating, stage.Leader.PlayerId, stage.Events);
    }

    /// <summary>1.3: Danny says the crib sheet is his. What the leader does about it decides how the friendship starts.</summary>
    private static SceneScript TakeTheHeat() => new(MusicTrack.ClassroomStudy, null,
    [
        new Act(s =>
        {
            s.SkipTo(11, 30);
            s.CutTo(ZoneId.ClassroomsHallway, new(21.3f, 7.3f), new(20.4f, 8.5f), Direction.E);
            s.Place(Danny, 22.7f, 7.2f, Direction.W);
            s.Place(Mercer, 14.6f, 6.6f, Direction.E);
            s.Caption("After class", "By the lockers");
        }),
        new Say(Danny, "You hold a pencil like it owes you money. I respect that."),
        new Say(Danny, "Danny Okafor. Photo club. I take pictures of everything. Mostly my own thumb."),
        new Walk(Mercer, new ScenePoint(19.4f, 6.8f)) { Wait = true, Speed = 4.6f },
        new Act(s =>
        {
            s.Meet(Mercer);
            s.Actor(Danny).Facing = Direction.W;
            s.Effect(SceneEffectKind.Alert, s.Leader.WorldX, s.Leader.WorldY - 1.8f);
            s.Events.Add(SimSoundEvent.SuspicionUp);
        }),
        new Say(Mercer, "One of you dropped this in my classroom. \"Algebra made easy. Also, how to wring out a mop.\""),
        new Say(You, "(Lou. You SIGNED it.)"),
        new Say(Danny, "The crib sheet? That was me, Miss."),
        new Say(Mercer, "Mr. Okafor. Again?"),
        new Choose(Mercer, "That is a detention. Unless anyone has something to add?",
            new("\"It's mine, Miss. He's covering for me.\"", HeatOwnedFlag),
            new("Say nothing. Let him take it.", HeatQuietFlag),
            new("\"Does anyone else smell smoke?\"", HeatDistractedFlag)),

        new Say(Mercer, "...Honesty. In my hallway. I'm not sure I have a form for that.") { When = Chose(HeatOwnedFlag) },
        new Say(Mercer, "A warning, then. For both of you. It's cheaper when you share.") { When = Chose(HeatOwnedFlag) },
        new Say(Mercer, "Detention, Mr. Okafor. Thursday. You know which chair is yours.") { When = Chose(HeatQuietFlag) },
        new Say(Mercer, "That will be Mr. Pembrook's toast. It is always Mr. Pembrook's toast.") { When = Chose(HeatDistractedFlag) },
        new Say(Mercer, "...Stay exactly here.") { When = Chose(HeatDistractedFlag) },
        new Walk(Mercer, new(14.6f, 6.4f), new(12.4f, 6.0f), new(9.6f, 4.2f)) { Speed = 3.8f, When = s => !s.WorldFlags.Contains(HeatDistractedFlag) },
        new Walk(Mercer, new(14.6f, 10.2f), new(13.6f, 11.8f), new(10.6f, 12.4f), new(3.4f, 12.8f)) { Speed = 6.4f, When = Chose(HeatDistractedFlag) },
        new Pause(1.2f),
        new Act(s => s.Meet(Danny)),

        new Act(s => s.Effect(SceneEffectKind.Heart, s.Actor(Danny).X, s.Actor(Danny).Y - 1.7f, 1.6f)) { When = Chose(HeatOwnedFlag) },
        new Say(Danny, "You just... said it. Out loud. To her face. Nobody has ever done that for me.") { When = Chose(HeatOwnedFlag) },
        new Say(You, "You did it first.") { When = Chose(HeatOwnedFlag) },
        new Say(You, "You didn't have to do that.") { When = Chose(HeatQuietFlag) },
        new Say(Danny, "It's fine. I like Thursdays. It's quiet, and she lets me do the crossword.") { When = Chose(HeatQuietFlag) },
        new Act(s => s.Effect(SceneEffectKind.Stars, s.Actor(Danny).X, s.Actor(Danny).Y - 1.7f, 1.6f)) { When = Chose(HeatDistractedFlag) },
        new Say(Danny, "There WAS no smoke. You looked her in the eye and there was no smoke. Teach me everything.") { When = Chose(HeatDistractedFlag) },

        new Say(You, "Why did you cover for me? You don't even know me."),
        new Say(Danny, "You looked like someone who'd be in real trouble. I'm only ever in the normal amount."),
        new Act(s => CaseBoard.AddClue(s.State, "locker_whisper", "Locker Drop-Off Tip",
            "Danny saw varsity bully Rocco Kowalski guarding locker notes in the Courtyard after lunch.",
            s.Leader.Zone, s.Leader.PlayerId, s.Events)),
        new Say(Danny, "Here's a free tip for a new kid. Rocco Kowalski is guarding something down in the courtyard. Don't ask him what."),
        new Say(You, "Did you ask him what?"),
        new Say(Danny, "I asked him what. ...Anyway! I'm walking your way. I've decided."),
        new Say(You, "(He took the blame for a note written by a janitor. I should really try not to like him.)"),
        new Act(s =>
        {
            var danny = s.Actor(Danny);
            var warmth = s.State.WorldFlags.Contains(HeatOwnedFlag) ? 30 : s.State.WorldFlags.Contains(HeatDistractedFlag) ? 20 : 10;
            SchoolLifeSystems.AddFriendship(s.State, NpcId.Danny, warmth, s.Events);
            var sidekick = s.State.Sidekick;
            (sidekick.Recruited, sidekick.Following) = (true, s.State.Mode == MultiplayerMode.Solo);
            (sidekick.Zone, sidekick.WorldX, sidekick.WorldY, sidekick.Facing) = (s.Leader.Zone, danny.X, danny.Y, danny.Facing);
            CaseBoard.CompleteMilestone(s.State, MilestoneId.CoverForSidekick, s.Leader.PlayerId, s.Events);
        })
    ]);

    /// <summary>1.4: tea with Mr. Pembrook, the first clue on the corkboard, a look out of the window, and bed.</summary>
    private static SceneScript FirstNight()
    {
        const string board = "spot_board", window = "spot_window", bed = "spot_bed";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.SkipTo(21, 30);
                // Danny has a room of his own. He catches up again in the morning.
                s.State.Sidekick.Zone = ZoneId.ClassroomsHallway;
                s.CutTo(ZoneId.DormRoom, s.OpenFloor(ZoneId.DormRoom, 8.2f, 6.1f), s.OpenFloor(ZoneId.DormRoom, 7.0f, 7.0f), Direction.E);
                s.Place(Pembrook, 13.7f, 5.9f, Direction.W);
                s.Caption("First night", "Dorm Room 204. There is a knock. It sounds ironed.");
            }),
            new Walk(Pembrook, new ScenePoint(10.0f, 6.0f)) { Wait = true, Speed = 2.6f },
            new Act(s => s.Meet(Pembrook)),
            new Say(Pembrook, "Lights out at ten. Tea before that. House rules."),
            new Say(You, "What if I don't like tea?"),
            new Say(Pembrook, "Then we'll both be disappointed."),
            new Choose(Pembrook, "It's chamomile. I grow it on the roof. Nobody is to know about the roof.",
                new("Drink it. All of it.", TeaDrunkFlag),
                new("Sniff it like evidence.", TeaSniffedFlag),
                new("\"No, thank you, sir.\"", TeaRefusedFlag)),
            new Act(s =>
            {
                s.Effect(SceneEffectKind.Heart, s.Actor(Pembrook).X, s.Actor(Pembrook).Y - 1.7f, 1.6f);
                SchoolLifeSystems.AddFriendship(s.State, NpcId.MrPembrook, 25, s.Events);
            }) { When = Chose(TeaDrunkFlag) },
            new Say(Pembrook, "...You finished it. People generally give it to the plant.") { When = Chose(TeaDrunkFlag) },
            new Say(Pembrook, "It is tea. I am a warden, not a wizard.") { When = Chose(TeaSniffedFlag) },
            new Say(Pembrook, "I see. Then I shall leave it here, where it can look at you.") { When = Chose(TeaRefusedFlag) },
            new Say(Pembrook, "If you hear footsteps after ten, they are mine. If I hear footsteps after ten, they had better be mine. Good night."),
            new Walk(Pembrook, new ScenePoint(14.2f, 5.9f)) { Wait = true, Speed = 3f, Leaves = true },

            new Say(You, "(Right. One clue, one corkboard. Let's do this properly.)"),
            new Act(s => s.MarkProp(board, "dorm_corkboard")),
            new TalkTo("Pin your first clue to the corkboard  [{talk}]", board),
            new Act(s =>
            {
                var at = s.Actor(board);
                s.Leader.Facing = Direction.N;
                s.Effect(SceneEffectKind.Stars, at.X, at.Y - 0.6f, 1.4f);
                s.Callout(at.X, at.Y - 0.4f, "Pinned!", "#F6D476");
                s.Events.Add(SimSoundEvent.ClueFound);
                s.Remove(board);
            }),
            new Say(You, "(One stolen badge. One band uniform. A lot of red chalk. It looks very lonely up there.)"),
            new Say(You, "(And if anyone comes in, the whole board flips over into a band poster. Lou's idea. He mentions it often.)"),

            new Act(s =>
            {
                var sill = s.OpenFloor(ZoneId.DormRoom, 7f, 2f);
                s.MarkSpot(window, sill.X, sill.Y);
            }),
            new TalkTo("Look out of the window  [{talk}]", window),
            new Act(s =>
            {
                s.Leader.Facing = Direction.N;
                s.Remove(window);
            }),
            new Say(You, "(Someone's still down at the fairground, hammering. With a clipboard. Does she ever sleep?)"),
            new Say(You, "(And there's a light on in the old boiler shed. It's probably nothing. It's always probably nothing.)"),

            new Act(s => s.MarkProp(bed, "dorm_bed")),
            new TalkTo("Get into bed  [{talk}]", bed),
            new Say(LouRadio, "Kid? You awake? ...The pelican is going to bed."),
            new Say(You, "Good night, Lou."),
            new Say(You, "(Day one. I've got a desk, a room, and someone who'd lie to a teacher for me. The station never gave me a desk.)"),
            new Act(s =>
            {
                // Up and out of reach of the bed, or one press too many on the last line would sleep through Tuesday as well.
                s.CutTo(ZoneId.DormRoom, s.OpenFloor(ZoneId.DormRoom, 8.2f, 6.1f), s.OpenFloor(ZoneId.DormRoom, 7.0f, 7.0f), Direction.S);
                RpgSimulation.Sleep(s.State, s.Leader.PlayerId, s.Events);
            })
        ]);
    }
}
