using static SchoolRush.Core.SceneCast;

namespace SchoolRush.Core;

public static partial class SceneLibrary
{
    /// <summary>Whether the player this scene belongs to is with somebody else as well. Everyone knows, and everyone is glad.</summary>
    private static bool HasOthers(GameState state) => state.Scene is { } scene && state.Romance.Players[scene.LeaderId].PartnerOrder.Count > 1;

    /// <summary>Sets up a scene for two. In co-op the other player keeps a lookout with their back turned.</summary>
    private static void ForTwo(SceneStage s, ZoneId zone, ScenePoint leader, ScenePoint lookout, Direction leaderFaces, Direction lookoutFaces)
    {
        s.Scene.JustTheCast = true;
        s.CutTo(zone, leader, lookout, leaderFaces);
        foreach (var player in s.State.Players.Where(p => p.PlayerId != s.Scene.LeaderId)) player.Facing = lookoutFaces;
    }

    private static void HeartOver(SceneStage s, string who, float seconds = 1.6f) =>
        s.Effect(SceneEffectKind.Heart, s.Actor(who).X, s.Actor(who).Y - 1.7f, seconds);

    /// <summary>The leader opens their wallet. From here on this person knows there is a grown-up under the school tie.</summary>
    private static Act ShowTheBadge(string who) => new(s =>
    {
        s.Scene.Photo = ScenePhoto.Badge;
        var progress = RomanceSystem.Of(s.State, s.Scene.LeaderId, SceneCast.Get(who).Npc!.Value);
        progress.BadgeRevealed = true;
        RomanceEvents.MarkSeenUpTo(progress, RomanceSystem.BadgeHearts);
        s.Events.Add(SimSoundEvent.ClueFound);
    });

    private static Act PutAway() => new(s => s.Scene.Photo = ScenePhoto.None);

    private static Act ShowThePin() => new(s => s.Scene.Photo = ScenePhoto.Pin);

    /// <summary>They have had this moment, and it brings them a little closer.</summary>
    private static Act Closer(string who, int hearts, int points) => new(s =>
    {
        var id = SceneCast.Get(who).Npc!.Value;
        RomanceEvents.MarkSeenUpTo(RomanceSystem.Of(s.State, s.Scene.LeaderId, id), hearts);
        HeartOver(s, who);
        RomanceSystem.AddPoints(s.State, s.Scene.LeaderId, id, points, s.Events);
        s.Events.Add(SimSoundEvent.RomanceHeart);
    });

    /// <summary>The moment somebody says yes.</summary>
    private static Act TheySayYes(string who) => new(s =>
    {
        HeartOver(s, who, 2.4f);
        s.Effect(SceneEffectKind.Heart, s.Leader.WorldX, s.Leader.WorldY - 1.7f, 2.4f);
        s.Effect(SceneEffectKind.Heart, (s.Actor(who).X + s.Leader.WorldX) / 2f, s.Leader.WorldY - 2.1f, 2.8f);
        s.Events.Add(SimSoundEvent.RomanceConfess);
    });

    /// <summary>Ms. Mercer, 2 hearts: she marks notes that read like a police report.</summary>
    private static SceneScript MercerRedInk()
    {
        const string dad = "mercer2_dad", facts = "mercer2_facts", adjectives = "mercer2_adjectives";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                ForTwo(s, ZoneId.ClassroomsHallway, new(7.9f, 4.4f), new(10.6f, 4.6f), Direction.W, Direction.E);
                s.Place(Mercer, 6.0f, 3.6f, Direction.S);
                s.Caption("Red Ink & Commas", "Homeroom 2B. She has your notebook, and a red pen.");
            }),
            new Pause(0.8f),
            new Walk(Mercer, new ScenePoint(6.5f, 4.3f)) { Wait = true, Speed = 1.8f },
            new Act(s => s.Meet(Mercer)),
            new Say(Mercer, "Your notes on this morning's assembly, {first}. I should like to read you some."),
            new Say(Mercer, "\"0855 hours. Subject one enters hall. Subject one appears to be the headmaster.\""),
            new Say(You, "(Oh no. I wrote it up.)"),
            new Say(Mercer, "\"Subject one speaks for nineteen minutes. No injuries. Several witnesses asleep.\""),
            new Say(Partner, "(I was one of the witnesses.)") { When = InCoop },
            new Choose(Mercer, "It is the most accurate thing anyone has ever handed me. Where did you learn to write like this?",
                new("\"My dad writes reports. It rubs off.\"", dad),
                new("\"I just write down what happened.\"", facts),
                new("\"I'll put in more adjectives.\"", adjectives)),
            new Say(Mercer, "Then your father is a man who knows the value of a full stop. Do tell him so.") { When = Chose(dad) },
            new Say(Mercer, "You would be surprised how few people do. Most of them write down how they felt about it.") { When = Chose(facts) },
            new Say(Mercer, "Please do not. I have a whole cupboard of adjectives. All confiscated.") { When = Chose(adjectives) },
            new Say(Mercer, "One correction. \"Lunch\" is not a suspect."),
            new Say(You, "You haven't tried the Thursday stew, Miss."),
            new Pause(0.7f),
            new Say(Mercer, "...That was very nearly a joke. I shall not mark it. I might frame it."),
            new Say(Mercer, "Take this. My spare fountain pen. It has done nineteen years of commas, and it leaks only on Thursdays."),
            new Say(You, "I've got a pencil."),
            new Say(Mercer, "Pencil can be rubbed out. Somebody who writes this carefully ought to use ink."),
            Closer(Mercer, 2, 10),
            new Say(You, "(She gave me her pen. I've had medals that felt lighter.)")
        ]);
    }

    /// <summary>Ms. Mercer, 5 hearts: the badge, over a flask of tea. She may have been told already, but she has never been shown.</summary>
    private static SceneScript MercerBadge()
    {
        const string plain = "mercer5_plain", check = "mercer5_check", promise = "mercer5_promise";
        var told = Chose(MercerTruthFlag);
        bool Guessed(GameState state) => !told(state);

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.SkipTo(17, 0);
                ForTwo(s, ZoneId.SchoolGarden, new(12.6f, 7.9f), new(16.6f, 7.9f), Direction.W, Direction.E);
                s.Place(Mercer, 9.5f, 9.0f, Direction.N);
                s.Caption("After-Hours Greenhouse", "The School Garden. Everybody else has gone home.");
            }),
            new Pause(0.8f),
            new Walk(Mercer, new(9.5f, 8.0f), new(11.2f, 7.9f)) { Wait = true, Speed = 2f },
            new Act(s => s.Meet(Mercer)),
            new Say(Mercer, "That is the last of the watering. There is tea in the flask."),
            new Say(Mercer, "The gate is shut and the bell has gone. You are off the clock now, Detective. You may slouch if you like.") { When = told },
            new Say(You, "I don't think I remember how.") { When = told },
            new Say(Mercer, "You told me what you were. It occurs to me that you never showed me.") { When = told },
            new Say(Mercer, "While you were digging I tidied your pencil case. It did not need it. Compass. Eraser. Pencil. Ruler.") { When = Guessed },
            new Say(You, "(It's in alphabetical order. Forty stakeouts without a slip, and I'm undone by a ruler.)") { When = Guessed },
            new Say(Partner, "(I'm looking at the leeks. I'm only looking at the leeks.)") { When = InCoop },
            new Choose(Mercer, "So. Is there something you would like to hand in?",
                new("Show her the badge.", plain),
                new("Check nobody's watching, then show her.", check),
                new("\"Promise you won't correct it.\"", promise)),
            new Say(You, "Bed three, clear. Scarecrow, clear. Rabbit... he won't talk.") { When = Chose(check) },
            new Say(Mercer, "I promise nothing where spelling is concerned.") { When = Chose(promise) },
            new Say(You, "Here. That's me. That's all of me, on one card.") { When = Chose(plain) },
            ShowTheBadge(Mercer),
            new Say(Mercer, "\"Detective.\" A photograph. A signature I can actually read. And a date of birth. Thank goodness."),
            new Say(You, "Same date as on my payslip. I was solving burglaries while the rest of my class was learning to drive."),
            PutAway(),
            new Say(Mercer, "I have suspected since your first day. Teenagers do not alphabetise their pencil cases.") { When = Guessed },
            new Say(You, "You never said.") { When = Guessed },
            new Say(Mercer, "I was waiting for you to show your working.") { When = Guessed },
            new Say(Mercer, "It is one thing to be told. It is quite another to see it stamped.") { When = told },
            new Say(Mercer, "So here we are. Two tired adults with one flask. I cannot tell you how restful that is."),
            new Say(Mercer, "In the corridor, however, you are my student, and you still owe me an essay."),
            new Say(You, "In the corridor I'll be completely boring. Until the case is over."),
            new Say(Mercer, "See that you are. Out here... you might tell me how your day was. Properly. With adjectives."),
            Closer(Mercer, 5, 15),
            new Say(You, "(I told her about my day. It took an hour. She only corrected me twice.)")
        ]);
    }

    /// <summary>Ms. Mercer, 8 hearts: the pin. She wants it said aloud.</summary>
    private static SceneScript MercerConfession()
    {
        const string fullStop = "mercer8_full_stop", favourite = "mercer8_favourite", forgot = "mercer8_forgot";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                ForTwo(s, ZoneId.Courtyard, new(8.6f, 8.3f), new(13.4f, 8.3f), Direction.W, Direction.E);
                s.Place(Mercer, 7.0f, 8.3f, Direction.E);
                s.Caption("A Question, Underlined", "Five minutes later, by the willows. She wanted some air.");
            }),
            new Pause(0.9f),
            ShowThePin(),
            new Say(Mercer, "A blossom, pressed. No creases. Even the stem is straight. You took your time over this."),
            new Say(You, "Whoever made it did. I took my time over the walk here."),
            PutAway(),
            new Say(Mercer, "I know what it means in this town, {first}. But I shall need it said aloud. I do not mark what I cannot read."),
            new Choose(Mercer, "So. In your own words, please. Take as long as you need.",
                new("\"I'd like to be with you. Full stop.\"", fullStop),
                new("\"You're my favourite part of every day here.\"", favourite),
                new("\"I practised this, and I've forgotten all of it.\"", forgot)),
            new Say(Mercer, "No commas. No footnotes. Oh, that is good. That is very good indeed.") { When = Chose(fullStop) },
            new Say(Mercer, "Every day? Even the ones with the fire drill? ...Then I believe you.") { When = Chose(favourite) },
            new Say(Mercer, "Good. Practised is for recitals. I would much rather have the first draft.") { When = Chose(forgot) },
            new Pause(0.8f),
            new Say(Mercer, "I suppose I shall have to stop giving you detention. A pity. You were my quietest detainee."),
            new Say(You, "Is that a yes?"),
            TheySayYes(Mercer),
            new Say(Mercer, "It is an A, {first}. With a tick. Yes."),
            new Say(Mercer, "And I know about the others. It is a small school and I can count. There is room in a garden for more than one thing in bloom.") { When = HasOthers },
            new Say(Mercer, "Would you pin it on for me? The burgundy is wool. Mind your thumb."),
            new Say(Partner, "(I heard nothing. I heard all of it. I'm so happy for them.)") { When = InCoop },
            new Say(You, "(She walked back to class with a flower on. She told anyone who asked that it was a citation.)")
        ]);
    }

    /// <summary>Ms. Mercer, 10 hearts: the good cups, and her first name.</summary>
    private static SceneScript MercerFinale()
    {
        const string dinner = "mercer10_dinner", books = "mercer10_books", nothing = "mercer10_nothing";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.SkipTo(18, 0);
                ForTwo(s, ZoneId.SchoolGarden, new(17.0f, 6.2f), new(20.6f, 7.8f), Direction.W, Direction.E);
                s.Place(Mercer, 15.3f, 6.2f, Direction.E);
                s.Caption("The Good Cups", "The garden bench, with the sun going down behind the beans.");
            }),
            new Pause(1f),
            new Say(Mercer, "These were my grandmother's. The good cups. They have been in a cupboard for nineteen years, waiting for an occasion."),
            new Say(You, "What's the occasion?"),
            new Say(Mercer, "It is Tuesday, or it is not. I decided I was tired of waiting for a better one."),
            new Pause(0.8f),
            new Say(Mercer, "Evelyn. That is my name. You may use it whenever there are no children in range."),
            new Say(You, "Evelyn."),
            new Act(s =>
            {
                HeartOver(s, Mercer, 1.8f);
                s.Events.Add(SimSoundEvent.RomanceHeart);
            }),
            new Say(You, "(So I tell her mine. The real one, off the payslip. She says it twice, to be sure of the spelling.)"),
            new Choose(Mercer, "When your case is over, and you are allowed to be your own age again. What will we do first?",
                new("\"A proper dinner. Somewhere with tablecloths.\"", dinner),
                new("\"That bookshop you keep talking about.\"", books),
                new("\"Nothing. Loudly. With no bells.\"", nothing)),
            new Say(Mercer, "Tablecloths. I shall wear the green dress. It has not been out since the inspection of 2009.") { When = Chose(dinner) },
            new Say(Mercer, "You will have to carry me out of there. And a box. Possibly two boxes.") { When = Chose(books) },
            new Say(Mercer, "No bells. Oh, {first}. That is the most romantic thing anyone has ever said to me.") { When = Chose(nothing) },
            new Say(Mercer, "It is going in the diary. In ink."),
            new Say(You, "You gave me a pen once. You said I ought to use ink too."),
            new Say(Mercer, "I did. I was right. I am very often right. Drink your tea, love, it is getting cold."),
            new Say(Partner, "(They have biscuits over there. Nobody has offered the lookout a biscuit.)") { When = InCoop },
            Closer(Mercer, 10, 0),
            new Say(You, "(I've been undercover for eleven years, all told. This is the first time I didn't want to go home after.)")
        ]);
    }

    /// <summary>Mr. Pembrook, 2 hearts: chamomile behind the marigolds, and a proper cup of tea.</summary>
    private static SceneScript PembrookSteep()
    {
        const string squeak = "pembrook2_squeak", gran = "pembrook2_gran", care = "pembrook2_care";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                ForTwo(s, ZoneId.Rooftop, new(11.8f, 3.4f), new(15.0f, 3.2f), Direction.W, Direction.E);
                s.Place(Pembrook, 9.4f, 3.9f, Direction.N);
                s.Caption("A Proper Steep", "The roof. Nobody is supposed to know about the flowerpot.");
            }),
            new Pause(0.8f),
            new Walk(Pembrook, new ScenePoint(10.2f, 3.4f)) { Wait = true, Speed = 1.6f },
            new Act(s => s.Meet(Pembrook)),
            new Say(Pembrook, "Officially, these are marigolds. If anybody asks, they are marigolds. Now look behind them."),
            new Say(You, "Is that chamomile?"),
            new Say(Pembrook, "The board of governors does not allow herbs on the roof. So you will understand that I am placing a good deal of trust in you."),
            new Say(Pembrook, "I noticed you on the stairs, you know. You check the hinges. Top one first, and then the bottom."),
            new Say(Partner, "(I've been told to watch the door. It's a very nice door.)") { When = InCoop },
            new Choose(Pembrook, "May I ask why the hinges?",
                new("\"A squeak tells you who's coming.\"", squeak),
                new("\"Habit. My gran had a noisy house.\"", gran),
                new("\"I like a door that's been looked after.\"", care)),
            new Say(Pembrook, "It does. The third-floor door is Ms. Mercer. The boiler room is Lou, apologising to it.") { When = Chose(squeak) },
            new Say(Pembrook, "A noisy house is a house with people in it. I would not oil a single hinge of hers.") { When = Chose(gran) },
            new Say(Pembrook, "...Thank you. I do them on Sundays. Nobody has ever mentioned it before.") { When = Chose(care) },
            new Act(s =>
            {
                s.Actor(Pembrook).Facing = Direction.N;
                s.Effect(SceneEffectKind.Splash, 10.5f, 2.2f, 0.7f);
                s.Events.Add(SimSoundEvent.Interact);
            }),
            new Say(Pembrook, "A little water for them. And a flask of it for us. Now, we wait four minutes. Not three."),
            new Pause(1.6f),
            new Say(You, "Is it-"),
            new Say(Pembrook, "No."),
            new Pause(1.6f),
            new Act(s => s.Meet(Pembrook)),
            new Say(Pembrook, "There. Four minutes. Most people never find out what it tastes like, because they cannot stand quietly next to somebody for that long."),
            new Say(You, "It tastes like a day off."),
            new Say(Pembrook, "You may come up on Tuesdays. If you wipe your feet."),
            Closer(Pembrook, 2, 10),
            new Say(You, "(The strictest man in the building grows flowers in secret. I'm not writing that one down.)")
        ]);
    }

    /// <summary>Mr. Pembrook, 5 hearts: two people who both look for the exits.</summary>
    private static SceneScript PembrookBadge()
    {
        const string show = "pembrook5_show", nod = "pembrook5_nod", how = "pembrook5_how";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.SkipTo(20, 0);
                ForTwo(s, ZoneId.Rooftop, new(13.2f, 3.5f), new(6.0f, 9.0f), Direction.E, Direction.W);
                s.Place(Pembrook, 15.0f, 3.5f, Direction.W);
                s.Caption("Sightlines & Teacups", "The roof at eight, with all of Willow Creek lit up below.");
            }),
            new Pause(1f),
            new Say(Pembrook, "Do you know why I take my tea just here?"),
            new Say(You, "You can see the gate, both doors and the fire stairs. And nobody can come up behind you."),
            new Pause(0.8f),
            new Say(Pembrook, "It took me two years to find this spot. You walked out here, and you stood on it. It took you four seconds."),
            new Say(Pembrook, "I did eleven years on the night watch before I came to the school. One gets to know the look of it."),
            new Choose(Pembrook, "You have walked a beat before, haven't you?",
                new("Show him the badge.", show),
                new("Nod first. Then show him.", nod),
                new("\"What gave it away?\"", how)),
            new Say(You, "I think you'd better see this. And I think I'd better sit down.") { When = Chose(show) },
            new Say(Pembrook, "Take your time. I have found that most true things can be nodded.") { When = Chose(nod) },
            new Say(Pembrook, "You say good evening to the fire extinguisher. I thought it was manners. You were checking its date.") { When = Chose(how) },
            ShowTheBadge(Pembrook),
            new Say(Pembrook, "\"Detective.\" And a grown-up, with a date of birth and everything."),
            new Say(Pembrook, "Thank heavens. I thought you were merely an extraordinarily stressed sixteen-year-old."),
            PutAway(),
            new Say(You, "I've had a lot of tea made for me on duty. Yours is the only one I didn't sniff first."),
            new Say(Pembrook, "I dusted the biscuits for fingerprints. When the tin went missing in March."),
            new Say(You, "And?"),
            new Say(Pembrook, "Shortbread."),
            new Say(Pembrook, "I shall still have to catch you after curfew. It would look odd if I didn't. But the third step creaks, and I do tend to cough before I turn a corner."),
            new Say(You, "You've been doing that all term."),
            new Say(Pembrook, "Yes. Well. One likes to see people get home."),
            Closer(Pembrook, 5, 15),
            new Say(You, "(Two people who always sit facing the door. It turns out there's room for both of us.)")
        ]);
    }

    /// <summary>Mr. Pembrook, 8 hearts: the light he leaves on.</summary>
    private static SceneScript PembrookConfession()
    {
        const string with = "pembrook8_with", rounds = "pembrook8_rounds", home = "pembrook8_home";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                ForTwo(s, ZoneId.ClassroomsHallway, new(20.4f, 6.4f), new(17.0f, 6.4f), Direction.E, Direction.W);
                s.Place(Pembrook, 22.0f, 6.4f, Direction.W);
                s.Caption("The Landing Light", "Five minutes later, at the foot of the stairs.");
            }),
            new Pause(0.9f),
            ShowThePin(),
            new Say(Pembrook, "Is this... for me? You are quite sure? It is not for lost property?"),
            new Say(You, "It's for you."),
            PutAway(),
            new Say(Pembrook, "One moment. I should like to have my tie straight for this."),
            new Pause(1.1f),
            new Say(Pembrook, "No. That was straighter before. Go on. I am listening."),
            new Choose(Pembrook, "Would you say it plainly? I have a habit of talking myself out of hints.",
                new("\"I'd like to be with you.\"", with),
                new("\"Walk your rounds with me. All of them.\"", rounds),
                new("\"You're the best part of coming home.\"", home)),
            new Say(Pembrook, "...That was very plain. Thank you. I could not find a single way around it.") { When = Chose(with) },
            new Say(Pembrook, "All of them? There are eleven on a Friday. And the bins. ...You would come to the bins?") { When = Chose(rounds) },
            new Say(Pembrook, "Home. I have been the warden of this one for twelve years. I had not thought of it as anybody's before.") { When = Chose(home) },
            new Say(Pembrook, "Since we are being plain. The light on the landing outside Room 204. I have told you I forget to turn it off."),
            new Say(Pembrook, "I have never forgotten a light in my life. I leave it on for you."),
            new Say(You, "I know. I'm a detective."),
            new Pause(0.7f),
            TheySayYes(Pembrook),
            new Say(Pembrook, "Yes. Of course you are. ...Yes. That is also my answer. Yes."),
            new Say(Pembrook, "I do know I am not the only one. I am glad of it. A corridor is happier with more than one light on.") { When = HasOthers },
            new Say(Partner, "(No running in the hallway. Crying in the hallway is probably allowed.)") { When = InCoop },
            new Say(You, "Shall I pin it on, Mr. Pembrook?"),
            new Say(Pembrook, "Arthur. Please. ...And yes. Next to the keys, where I can find it."),
            new Say(You, "(He walked his whole round that night with his chin up, so that nobody would miss the flower.)")
        ]);
    }

    /// <summary>Mr. Pembrook, 10 hearts: a walk home that is, officially, a security stroll.</summary>
    private static SceneScript PembrookFinale()
    {
        const string moon = "pembrook10_moon", willows = "pembrook10_willows", him = "pembrook10_him";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.SkipTo(22, 30);
                ForTwo(s, ZoneId.Courtyard, new(10.6f, 7.9f), new(8.4f, 8.5f), Direction.E, Direction.W);
                s.Place(Pembrook, 12.2f, 7.9f, Direction.W);
                s.Caption("Official Campus Security Stroll", "The courtyard, half an hour after curfew.");
            }),
            new Pause(1f),
            new Say(Pembrook, "I have filled in a form, so this is all quite proper. \"Security stroll. Two officers.\""),
            new Say(You, "What did you put under \"reason\"?"),
            new Say(Pembrook, "\"Moonlight.\""),
            new Walk(Pembrook, new ScenePoint(17.2f, 7.9f)) { Speed = 1.7f },
            new Carry((s, player) => player.PlayerId == s.Scene.LeaderId ? new ScenePoint(15.7f, 7.9f) : new ScenePoint(12.4f, 8.5f), 1.7f),
            new Walk(Pembrook) { Wait = true },
            new Act(s => s.Meet(Pembrook)),
            new Say(Pembrook, "For twelve years I have walked this path at this hour, and looked up at the windows. Everyone in. Everyone safe. And then I went in by myself."),
            new Say(Pembrook, "I used to think how nice it would be if somebody were walking home with me."),
            new Choose(Pembrook, "Well, officer. What would you like to inspect first?",
                new("\"The moon. It looks suspicious.\"", moon),
                new("\"Those willows. They're whispering.\"", willows),
                new("\"You.\"", him)),
            new Say(Pembrook, "It has been hanging about since nine. No fixed address. I shall make a note.") { When = Chose(moon) },
            new Say(Pembrook, "They always do when it is warm. It is mostly gossip. I believe tonight it is about us.") { When = Chose(willows) },
            new Say(Pembrook, "Oh. Well. All present. All correct. ...A little warm about the ears.") { When = Chose(him) },
            new Say(Pembrook, "I brought a second cup. I have carried a spare on my rounds since you first came up to the roof. Just in case."),
            new Act(s =>
            {
                HeartOver(s, Pembrook, 1.8f);
                s.Events.Add(SimSoundEvent.RomanceHeart);
            }),
            new Say(You, "Arthur. That was ages ago."),
            new Say(Pembrook, "I am a patient man. Four minutes, remember. Not three. Shall I see you to your door?"),
            new Say(Partner, "(I'm walking ten paces behind. I'm the ribbon on the evening.)") { When = InCoop },
            Closer(Pembrook, 10, 0),
            new Fade(1f, 0.8f),
            new Act(s =>
            {
                s.Remove(Pembrook);
                s.SkipTo(23, 0);
                var (bed, floor) = (s.OpenFloor(ZoneId.DormRoom, 12.6f, 5.8f), s.OpenFloor(ZoneId.DormRoom, 10.6f, 6.4f));
                s.CutTo(ZoneId.DormRoom, bed, floor, Direction.S);
            }),
            new Fade(0f, 0.8f),
            new Say(You, "(Eleven o'clock. The landing light is on. There's a gap under the door, and I can see it from here.)"),
            new Say(You, "(It's on for me.)")
        ]);
    }
}
