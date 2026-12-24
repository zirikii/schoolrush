using static SchoolRush.Core.SceneCast;

namespace SchoolRush.Core;

/// <summary>Chapter 5: three leads, a name on the corkboard, a teacher who has worked it out, and the shed.</summary>
public static partial class SceneLibrary
{
    /// <summary>Set once the right face is on the board, however many goes it took.</summary>
    public const string SuspectVictorFlag = "suspect_victor";
    public const string SuspectTessaFlag = "pin_tessa";
    /// <summary>Walking in with Rocco takes one of the crew out of the fight, on every try.</summary>
    public const string ShedFrontDoorFlag = "shed_front_door";
    private const string MercerTruthFlag = "mercer_truth";
    private const string MercerLieFlag = "mercer_lie";
    private const string MercerWeekFlag = "mercer_week";
    private const string EmptyCaseKey = "empty_case";
    private const int LeadFriendship = 10;

    private static Act Asked(string who, NpcId friend, string clue, string title, string summary) => new(s =>
    {
        var actor = s.Actor(who);
        s.Effect(SceneEffectKind.Heart, actor.X, actor.Y - 1.7f, 1.6f);
        SchoolLifeSystems.AddFriendship(s.State, friend, LeadFriendship, s.Events);
        CaseBoard.AddClue(s.State, clue, title, summary, s.Leader.Zone, s.Leader.PlayerId, s.Events);
    });

    /// <summary>5.1 with Nadia: the key book says she signed for the fairground key, in much better writing than hers.</summary>
    private static SceneScript FairKeyLead()
    {
        const string spider = "key_spider", goodDay = "key_good_day", borrowed = "key_borrowed";
        const string book = "spot_key_book";

        return new SceneScript(MusicTrack.StealthInvestigation, null,
        [
            new Act(s =>
            {
                s.TakeOver(Nadia);
                s.Place(Lou, 13.4f, 4.4f, Direction.E);
                s.FetchPartner(new(18.6f, 5.4f));
                s.Meet(Nadia);
                s.Caption("Loose end: the fair key", "Nadia has a list of everything. This one got away.");
            }),
            new Say(Nadia, "Can I ask you something? You're good at noticing. Who signed out the fair key?"),
            new Say(You, "What fair key?"),
            new Say(Nadia, "The spare one. It opens every tent, every booth and the mirror maze. It's been gone since band practice."),
            new Say(You, "You don't have a list for that?"),
            new Say(Nadia, "I have a BOOK for that. It's on a chain by the janitor's closet. Come on. I can't look at it on my own again."),
            new Act(s => s.MarkProp(book, "hall_janitor")),
            new TalkTo("Look at the key book by the janitor's closet  [{talk}]", book) { EachTick = (s, _) => s.Follow(Nadia) },
            new Act(s =>
            {
                s.Remove(book);
                s.Leader.Facing = Direction.N;
                s.Actor(Nadia).Path.Clear();
                s.Events.Add(SimSoundEvent.Interact);
            }),
            new Say(Lou, "Lovely chain, that. I put it on myself. Nobody's ever stolen the book."),
            new Say(You, "(\"Fairground, spare.\" The hook's empty. And there's red chalk all over it.)"),
            new Act(s =>
            {
                s.Effect(SceneEffectKind.RedChalk, s.Leader.WorldX, s.Leader.WorldY - 1.4f, 1.2f);
                s.Meet(Nadia);
            }),
            new Say(Nadia, "And look who signed for it. \"N. Al-Mansoor.\" That's me! I didn't sign that!"),
            new Choose(Nadia, "It isn't even my writing. Look at it. It's LOVELY.",
                new("\"What does yours look like?\"", spider),
                new("\"Maybe you were having a good day?\"", goodDay),
                new("\"So somebody borrowed your name.\"", borrowed)),
            new Say(Nadia, "Like a spider fell in some ink and was late for something.") { When = Chose(spider) },
            new Say(Nadia, "I've never had a day THAT good. That's a fountain pen. Who owns a fountain pen?") { When = Chose(goodDay) },
            new Say(Nadia, "They could have asked. I'd have lent it to them! I'd have made a form!") { When = Chose(borrowed) },
            new Say(You, "It was signed out at four o'clock. That's when we were all in Homeroom, counting in the drums."),
            new Say(Nadia, "Everybody was. You, me, Danny, the whole band. Only Victor left early. He was late for a thing."),
            new Say(Nadia, "But it can't be HIM. He carried a piano."),
            new Say(You, "(Half a piano.)"),
            new Pause(0.8f),
            new Say(Nadia, "Is somebody going to spoil my fair?"),
            new Say(You, "Not if I can help it."),
            Asked(Nadia, NpcId.Nadia, "fair_key_book", "The Fair Key, Signed Out",
                "The spare fairground key was signed out in Nadia's name, in the middle of band practice. It isn't her writing. It's much too good."),
            new Say(Nadia, "...Okay. Good. I'm going to go and count all the other keys. Twice.")
        ]);
    }

    /// <summary>5.1 with Tessa: somebody paid full price for a tuba case, and asked her to forget it.</summary>
    private static SceneScript TubaCaseLead()
    {
        const string shopping = "tuba_shopping", friendly = "tuba_friendly", police = "tuba_police";
        string[] trail = ["trail_1", "trail_2", "trail_3"];

        SceneBeat[] FollowTo(int step) =>
        [
            new TalkTo($"Follow the chalk marks across the courtyard: {trail.Length - step} to go  [{{talk}}]", trail[step]) { EachTick = (s, _) => s.Follow(Tessa) },
            new Act(s =>
            {
                var mark = s.Actor(trail[step]);
                s.Effect(SceneEffectKind.RedChalk, mark.X, mark.Y - 0.3f, 1.2f);
                s.Events.Add(SimSoundEvent.ClueFound);
                s.Remove(mark.Key);
            })
        ];

        return new SceneScript(MusicTrack.StealthInvestigation, null,
        [
            new Act(s =>
            {
                s.TakeOver(Tessa);
                s.FetchPartner(new(6.8f, 5.8f));
                s.Meet(Tessa);
                s.Caption("Loose end: the tuba case", "No questions asked. Some questions answered.");
            }),
            new Say(You, "Tessa? Did you ever sell anybody a tuba case?"),
            new Choose(Tessa, "I sell a lot of things. What kind of question is this?",
                new("\"A shopping question.\"", shopping),
                new("\"A friend question.\"", friendly),
                new("\"What if it was a police question?\"", police)),
            new Say(Tessa, "Then you've missed it. It was the big black one. It went ages ago.") { When = Chose(shopping) },
            new Say(Tessa, "Ugh. Those are the expensive kind. Fine. It was the big black one.") { When = Chose(friendly) },
            new Say(Tessa, "Then I'd say: what's a tuba? ...But it isn't. So: it was the big black one.") { When = Chose(police) },
            new Say(Tessa, "I never saw who bought it. There was an envelope under my till. Full price, in cash."),
            new Say(You, "Full price?"),
            new Say(Tessa, "I KNOW! Nobody pays full price! I nearly told a teacher!"),
            new Say(Tessa, "There was a little red snake on it, and a note. \"Leave it by the hedge. And could I ask a small favour? Forget about this.\""),
            new Say(You, "(A small favour. There it is again.)"),
            new Say(Tessa, "I'm brilliant at forgetting. But I dragged that thing over there myself, and somebody has been drawing arrows ever since."),
            new Act(s =>
            {
                s.MarkPicture(trail[0], SetPiece.ChalkArrow, 12.4f, 8.5f);
                s.MarkPicture(trail[1], SetPiece.ChalkArrow, 16.4f, 8.2f);
                s.MarkPicture(trail[2], SetPiece.ChalkSnake, 19.8f, 8.7f);
            }),
            .. FollowTo(0), .. FollowTo(1),
            new Say(Tessa, "It smelled of hair oil, that envelope. The posh kind. I don't even stock the posh kind."),
            .. FollowTo(2),
            new Act(s =>
            {
                s.Actor(Tessa).Path.Clear();
                s.Meet(Tessa);
            }),
            new Say(You, "(The trail stops at the shed gate. The case went in there. And somebody has dropped a comb.)"),
            new Say(Tessa, "Let me see that. ...That's real tortoiseshell! That's worth more than my whole shop!"),
            new Say(You, "Do we know anybody who'd own one of those?"),
            new Say(Tessa, "Not in MY queue."),
            new Pause(0.8f),
            new Say(Tessa, "So I sold a thief his costume. Does that make me a crook?"),
            new Say(You, "It makes you a shop."),
            Asked(Tessa, NpcId.Tessa, "tuba_case_sale", "The Tuba Case, Paid in Full",
                "Tessa sold the thief's tuba case to somebody who paid full price, signed with a snake and asked her to forget it. The trail ends at the shed gate."),
            new Say(Tessa, "...That's the nicest thing anybody's ever called me.")
        ]);
    }

    /// <summary>5.1 with Danny: somebody has been watching the whole school from the roof, in a very smart blazer.</summary>
    private static SceneScript ChalkCuffLead()
    {
        const string warden = "cuff_pembrook", hope = "cuff_hope", tease = "cuff_danny";
        string[] shots = ["Blurry!", "Closer!", "SNAP!"];

        return new SceneScript(MusicTrack.StealthInvestigation, null,
        [
            new Act(s =>
            {
                s.CutTo(ZoneId.Rooftop, new(13.8f, 3.5f), new(15.2f, 3.6f), Direction.N);
                s.Place(Danny, 12.4f, 3.5f, Direction.N);
                s.Caption("Loose end: chalk on a cuff", "The lookout rail. You can see everything from up here.");
            }),
            new Say(Danny, "Look! There's the shed, and the fair, and the gate. I can see the bleachers! I can see my SANDWICH!"),
            new Say(You, "So if somebody wanted to watch the whole school..."),
            new Say(Danny, "They'd stand right where we're standing. ...I don't like that we're standing here."),
            new Act(s =>
            {
                s.Effect(SceneEffectKind.RedChalk, 14.2f, 2.4f, 1.4f);
                s.Effect(SceneEffectKind.RedChalk, 14.8f, 2.5f, 1.4f);
            }),
            new Say(You, "(Red chalk on the rail. A whole handprint. He leaned here, and he looked down at every one of us.)"),
            new Say(Danny, "And there's a button! A gold one! It's got a tiny anchor on it!"),
            new Say(You, "Get a picture, before the wind takes it."),
            new KeepTime("Hold the camera steady: tap [{talk}] in the middle", 3, 0.8f, (s, hit) =>
            {
                s.Callout(s.Actor(Danny).X, s.Actor(Danny).Y - 1.1f, shots[hit - 1], "#FFF6E4");
                s.Effect(SceneEffectKind.Stars, 13.6f, 2.3f, 0.5f);
                s.Events.Add(SimSoundEvent.Interact);
            }),
            new Say(Danny, "It's in focus! That's TWO in a row! I'm on a streak!"),
            new Act(s =>
            {
                s.Scene.Photo = ScenePhoto.Sleeve;
                s.Meet(Danny);
            }),
            new Say(Danny, "Now look at the sleeve one again. The thief's cuff. There's a thread there, just above the chalk."),
            new Say(You, "...And no button."),
            new Act(s => s.Scene.Photo = ScenePhoto.None),
            new Say(Danny, "Whoever it is dresses really well. That's not evidence. I'm just saying."),
            new Choose(Danny, "Who do we know with gold buttons?",
                new("\"Mr. Pembrook?\"", warden),
                new("\"Nobody I'd want it to be.\"", hope),
                new("\"You, maybe?\"", tease)),
            new Say(Danny, "He irons his SOCKS. But his buttons are brown. I've had a lot of time to look at them.") { When = Chose(warden) },
            new Say(Danny, "...Yeah. I had a thought too. I'm not going to say it. It's a horrible thought.") { When = Chose(hope) },
            new Say(Danny, "This is a hoodie! It's got a STRING! ...Oh. You're joking. I knew that.") { When = Chose(tease) },
            new Pause(0.8f),
            new Say(Danny, "You'd tell me, wouldn't you? If it was something bad?"),
            new Say(You, "...Yeah. I'd tell you."),
            Asked(Danny, NpcId.Danny, "chalk_cuff", "Chalk on a Cuff",
                "A red chalk handprint and a gold blazer button, on the roof rail that overlooks the whole school. The thief's cuff in Danny's photo has one missing."),
            new Say(You, "(I'm getting really good at lying to him. I wish I weren't.)"),
            new Act(LeaveDannyWithTheLeader)
        ]);
    }

    /// <summary>5.1, the corkboard: whose face goes with the snake? A wrong pin costs a friend's trust for a day.</summary>
    private static SceneScript PinTheSuspect()
    {
        const string victor = "pin_victor", unsure = "pin_unsure";

        return new SceneScript(MusicTrack.StealthInvestigation, null,
        [
            new Act(s =>
            {
                s.Scene.Backdrop = SceneBackdrop.CaseBoard;
                // Danny is developing the button. He catches up again afterwards.
                s.State.Sidekick.Zone = ZoneId.ClassroomsHallway;
                foreach (var flag in new[] { victor, SuspectTessaFlag, unsure }) s.State.WorldFlags.Remove(flag);
                s.Caption("Who is Viper?", "Three clues, four faces, and a lot of string.");
            }),
            new Say(LouRadio, "Pelican to smaller pelican. I can hear you thinking from down here. What have we got?"),
            new Say(You, "Red chalk on a cuff, with a button missing. A tuba case that somebody paid full price for. And the fair key, signed out in lovely writing."),
            new Say(LouRadio, "And four faces. One of them's our Viper."),
            new Say(You, "It isn't Rocco. He's scared of him. And Mr. Pembrook was in the hallway the whole time. He's ALWAYS in the hallway."),
            new Say(LouRadio, "That leaves two, kid."),
            new Choose(LouRadio, "So. Who is \"Viper\"?",
                new("Pin it on Victor.", victor),
                new("Pin it on Tessa.", SuspectTessaFlag),
                new("Need more proof.", unsure) { NotNow = true }),

            new Say(LouRadio, "Fair enough. Have another look whenever you like. A pin goes in easy. It's taking it out that leaves a mark.") { When = Chose(unsure) },
            new Act(s => s.CallOff()) { When = Chose(unsure) },

            new Say(You, "(Tessa sold him the case. Tessa knows everybody. And Tessa is brilliant at forgetting.)") { When = Chose(SuspectTessaFlag) },
            new Act(s =>
            {
                (s.Scene.Backdrop, s.Scene.JustTheCast) = (SceneBackdrop.World, true);
                s.CutTo(ZoneId.Courtyard, new(7.2f, 5.4f), new(8.2f, 6.2f), Direction.W);
                s.Place(Tessa, 5.6f, 5.2f, Direction.E);
                s.Caption("One awkward question later", "The shop. It has gone very quiet.");
            }) { When = Chose(SuspectTessaFlag) },
            new Say(Tessa, "...Me? You think it's ME?") { When = Chose(SuspectTessaFlag) },
            new Say(You, "You sold him the case.") { When = Chose(SuspectTessaFlag) },
            new Say(Tessa, "I sell things to PEOPLE! For MONEY! Has your Viper ever sent anybody a bill?") { When = Chose(SuspectTessaFlag) },
            new Say(You, "(No. He never has. He gives things away, and then he asks for a small favour.)") { When = Chose(SuspectTessaFlag) },
            new Say(You, "I got it wrong. I'm sorry, Tessa.") { When = Chose(SuspectTessaFlag) },
            new Say(Tessa, "The shop's shut till tomorrow. And you've lost your discount. You didn't HAVE a discount. You've lost it anyway.") { When = Chose(SuspectTessaFlag) },
            new Act(s =>
            {
                s.Remove(Tessa);
                (s.Scene.Backdrop, s.Scene.JustTheCast) = (SceneBackdrop.CaseBoard, false);
                s.CutTo(ZoneId.DormRoom, s.OpenFloor(ZoneId.DormRoom, 8.6f, 3.4f), s.OpenFloor(ZoneId.DormRoom, 7.4f, 4.2f), Direction.N);
            }) { When = Chose(SuspectTessaFlag) },
            new Say(LouRadio, "It happens to everybody, kid. I once arrested a coat.") { When = Chose(SuspectTessaFlag) },
            new Say(You, "Tessa charges for everything. So who do we know who NEVER does?") { When = Chose(SuspectTessaFlag) },

            new Act(s =>
            {
                s.State.WorldFlags.Add(SuspectVictorFlag);
                s.Events.Add(SimSoundEvent.ClueFound);
            }),
            new Say(You, "It's Victor. He left band practice early. He owns about nine blazers. And he has never once told anybody what anything cost."),
            new Say(LouRadio, "The boy who carries the bags?"),
            new Say(You, "He carried MY bag, Lou.") { When = Chose("victor_carried_bag") },
            new Say(You, "He walked next to my bag and looked helpful, Lou. For the whole stairs.") { When = Chose("victor_refused") },
            new Pause(1f),
            new Say(You, "\"If you ever need anything, ask for me.\" I thought that was just him being nice."),
            new Say(LouRadio, "That's the trouble with the charming ones. You don't want it to be them. I bought that fella in the Harbour job a coffee."),
            new Say(LouRadio, "But a button isn't a badge. We need the real thing in our hands, and I'd bet my mop it's in that shed."),
            new Say(You, "Then I'm going in tomorrow."),
            new Say(LouRadio, "Hold your horses. That teacher of yours stopped me by the closet. Mercer. She asked me how old you are. Twice."),
            new Say(You, "What did you SAY?"),
            new Say(LouRadio, "I said \"yes\"."),
            new Say(LouRadio, "See her first, after class tomorrow. And be careful with that one. She marks in pen."),
            new Act(s =>
            {
                s.Scene.Backdrop = SceneBackdrop.World;
                CaseBoard.AddClue(s.State, "suspect_pinned", "The Suspect: Victor Crane",
                    "He left band practice early, he dresses beautifully, and he never sends anybody a bill. He just asks for a small favour.",
                    s.Leader.Zone, s.Leader.PlayerId, s.Events);
            })
        ]);
    }

    /// <summary>5.2: Ms. Mercer has read the Macbeth essay. What the leader tells her decides what she is at the fair.</summary>
    private static SceneScript MercerKnows()
    {
        bool Copied(GameState state) => Chose(QuizPeekedFlag)(state) || Chose(QuizNudgedFlag)(state);

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.SkipTo(15, 0);
                s.Scene.JustTheCast = true;
                s.CutTo(ZoneId.ClassroomsHallway, new(7.9f, 4.3f), new(9.2f, 4.5f), Direction.W);
                s.Place(Mercer, 6.0f, 4.2f, Direction.E);
                s.Caption("After class", "Homeroom 2B. She has closed the door.");
            }),
            new Pause(1f),
            new Say(Mercer, "Thank you for staying, {first}. I have been marking your essay on Macbeth."),
            new Say(Mercer, "It is good. It is also very strange. \"Upon entry, the perp was found to be in possession of two daggers.\""),
            new Say(You, "(Oh no.)"),
            new Say(Mercer, "\"Lady M. declined to answer questions.\""),
            new Say(You, "...Well, she did."),
            new Say(Mercer, "You are never late. You call the lunch lady \"ma'am\". And you have never once asked me whether something will be on the test."),
            new Say(Mercer, "You did my quiz yourself, in pen, with crossings-out. I noticed that too.") { When = Chose(QuizHonestFlag) },
            new Say(Mercer, "And on your first day, somebody in this school wrote you a crib sheet about mops.") { When = Chose(QuizPeekedFlag) },
            new Say(Mercer, "And on your first day, you and Mr. Okafor handed in the same duck.") { When = Chose(QuizNudgedFlag) },
            new Pause(1.2f),
            new Choose(Mercer, "Teenagers do not say \"perp\". Who are you, really?",
                new("Tell her the truth.", MercerTruthFlag),
                new("Stick to the story.", MercerLieFlag),
                new("Ask her for one more week.", MercerWeekFlag)),

            new Say(You, "I'm a detective. The stolen badge is in this school. I'm trying to get it back before anybody gets hurt.") { When = Chose(MercerTruthFlag) },
            new Say(Partner, "Me too. Hello. I'm so sorry about the Macbeth.") { When = state => Chose(MercerTruthFlag)(state) && InCoop(state) },
            new Pause(1.4f) { When = Chose(MercerTruthFlag) },
            new Say(Mercer, "...Yes. That was the truth. I can always tell. It looks so uncomfortable.") { When = Chose(MercerTruthFlag) },
            new Say(Mercer, "Then I shall go on taking marks off you for commas, and I shall not say a word to anybody.") { When = Chose(MercerTruthFlag) },
            new Say(Mercer, "And if you should ever need a door opened, or a corridor emptied, you may ask me.") { When = Chose(MercerTruthFlag) },

            new Say(You, "I'm just a student, Miss. I watch a lot of crime shows.") { When = Chose(MercerLieFlag) },
            new Say(Mercer, "Oh? Which one?") { When = Chose(MercerLieFlag) },
            new Say(You, "...The one with the police.") { When = Chose(MercerLieFlag) },
            new Pause(1.4f) { When = Chose(MercerLieFlag) },
            new Say(Mercer, "I see. I had hoped for better. Not the essay. The essay was fine.") { When = Chose(MercerLieFlag) },
            new Act(s =>
            {
                s.Scene.ShowsSuspicion = true;
                s.RaiseSuspicion(12f);
            }) { When = Chose(MercerLieFlag) },
            new Say(Mercer, "I shall be keeping an eye on you, {first}. Both of them, in fact.") { When = Chose(MercerLieFlag) },

            new Say(You, "I can't tell you. Not yet. Could you give me one more week? Please?") { When = Chose(MercerWeekFlag) },
            new Say(Mercer, "That was not an answer.") { When = Chose(MercerWeekFlag) },
            new Say(You, "No, Miss. It was a please.") { When = Chose(MercerWeekFlag) },
            new Pause(1.4f) { When = Chose(MercerWeekFlag) },
            new Say(Mercer, "...In nineteen years, nobody has asked me for an extension so politely. One week. I am writing it down.") { When = Chose(MercerWeekFlag) },

            new Say(Mercer, "Whoever you are, you did your own work in my classroom. I respect that more than you know.") { When = Chose(QuizHonestFlag) },
            new Say(Mercer, "And whoever you are, the next paper you hand me had better be your own work.") { When = Copied },
            new Say(Mercer, "One more thing. Victor Crane's marks are perfect. Every one of them. And I have never once seen him open a book."),
            new Say(Mercer, "Do be careful who carries your bag."),
            new Act(s =>
            {
                var warmth = Chose(MercerTruthFlag)(s.State) ? 30 : Chose(MercerWeekFlag)(s.State) ? 15 : 0;
                if (warmth > 0)
                {
                    s.Effect(SceneEffectKind.Heart, s.Actor(Mercer).X, s.Actor(Mercer).Y - 1.7f, 1.6f);
                    SchoolLifeSystems.AddFriendship(s.State, NpcId.MsMercer, warmth, s.Events);
                }
                SkillSystem.AwardXp(s.State, SkillId.Charm, 15, s.Events);
            }),
            new Say(You, "(That's one person I don't have to lie to. I'd forgotten how that feels.)") { When = Chose(MercerTruthFlag) },
            new Say(You, "(I've lied to crooks, sergeants and a vicar. I don't know why that one felt the worst.)") { When = Chose(MercerLieFlag) },
            new Say(You, "(One week. And then I owe her the hardest essay I've ever written.)") { When = Chose(MercerWeekFlag) }
        ]) { Hushed = true };
    }

    /// <summary>5.3, before the fight: the badge case is empty, and the boy who carries everyone's bags steps out.</summary>
    private static SceneScript InsideTheShed()
    {
        const string sneak = "shed_sneak", later = "shed_later";
        const string badge = "shed_where_badge", nice = "shed_so_nice", straight = "shed_straight";
        const string caseSpot = "spot_badge_case";
        const float surpriseSeconds = 3f;
        ScenePoint door = new(3.0f, 6.8f), front = new(16.0f, 4.6f);

        return new SceneScript(MusicTrack.StealthInvestigation, null,
        [
            new Act(s =>
            {
                s.Scene.JustTheCast = true;
                s.CutTo(ZoneId.Courtyard, new(17.8f, 8.0f), new(16.8f, 9.0f), Direction.E);
                s.Place(Rocco, 19.4f, 8.0f, Direction.W);
                s.Place(Danny, 16.4f, 7.4f, Direction.E);
                s.Caption("The old boiler shed", "Behind the hedge. There's a light on.");
            }),
            new Say(Rocco, "You came. Good. I've been standing here for ages. I told a first-year I was a statue."),
            new Say(Rocco, "His crew's in there. I can hear them laughing. It isn't the good kind."),
            new Say(Danny, "I could be the lookout! I could look out from over there. With my eyes shut."),
            new Choose(Rocco, "So. How do we do this?",
                new("Sneak in. Quietly.", sneak),
                new("Walk in the front door with Rocco.", ShedFrontDoorFlag),
                new("\"Give me a minute first.\"", later) { NotNow = true }),
            new Say(Rocco, "No problem. I'll go back to being a statue.") { When = Chose(later) },
            new Act(s =>
            {
                LeaveDannyWithTheLeader(s);
                s.CallOff();
            }) { When = Chose(later) },

            new Say(Rocco, "I don't really do quiet. You go. I'll count to a hundred, and then I'm coming in loud.") { When = Chose(sneak) },
            new Say(Rocco, "Finally. I LOVE a door.") { When = Chose(ShedFrontDoorFlag) },
            new Act(s =>
            {
                s.CutTo(ZoneId.GangHangout, door, new(3.0f, 7.8f), Direction.E);
                foreach (var key in new[] { Rocco, Danny }) s.Remove(key);
                s.Place("tuba_case", "", LookOf(SetPiece.TubaCase), 18.1f, 5.0f);
                s.Place(Flash, 8.4f, 10.4f, Direction.E);
                s.Place(Ledger, 10.2f, 10.6f, Direction.W);
                s.Place(Boulder, 10.8f, 4.3f, Direction.N);
                s.MarkSpot(caseSpot, front.X, front.Y);
            }),

            new Say(Ledger, "Boulder. You're meant to be watching the door.") { When = Chose(sneak) },
            new Say(Boulder, "I AM watching it. I'm watching it with my back. It's called trust.") { When = Chose(sneak) },
            new Creep("Creep to the badge case. Let go of the keys when Boulder turns round", Boulder, caseSpot, door) { When = Chose(sneak) },

            new Act(s =>
            {
                s.Place(Rocco, 4.6f, 6.2f, Direction.E);
                s.Place(Boulder, 8.6f, 5.4f, Direction.W);
                s.Actor(Ledger).Facing = Direction.N;
                s.Actor(Flash).Facing = Direction.N;
                s.Callout(3.0f, 5.6f, "BANG!", "#F28C52");
                s.Events.Add(SimSoundEvent.EnemyKo);
            }) { When = Chose(ShedFrontDoorFlag) },
            new Say(Rocco, "EVENING! We're here about the badge.") { When = Chose(ShedFrontDoorFlag) },
            new Say(Boulder, "...Rocco? You can't just come in the FRONT.") { When = Chose(ShedFrontDoorFlag) },
            new Say(Rocco, "Boulder. Come outside a minute. I want to read you something.") { When = Chose(ShedFrontDoorFlag) },
            new Say(Boulder, "Is it going to hurt?") { When = Chose(ShedFrontDoorFlag) },
            new Say(Rocco, "It's about a cloud.") { When = Chose(ShedFrontDoorFlag) },
            new Walk(Rocco, new ScenePoint(2.4f, 6.4f)) { When = Chose(ShedFrontDoorFlag) },
            new Walk(Boulder, new(5.0f, 5.6f), new(2.4f, 6.8f)) { Wait = true, Speed = 4.2f, When = Chose(ShedFrontDoorFlag) },
            new Act(s =>
            {
                s.Remove(Rocco);
                s.Remove(Boulder);
            }) { When = Chose(ShedFrontDoorFlag) },
            new Say(Ledger, "Go on, then. Open it. He said you'd want to.") { When = Chose(ShedFrontDoorFlag) },
            new TalkTo("Open the badge case at the back of the shed  [{talk}]", caseSpot) { When = Chose(ShedFrontDoorFlag) },

            new Act(s =>
            {
                s.Remove(caseSpot);
                s.CutTo(ZoneId.GangHangout, front, new(17.2f, 5.4f), Direction.W);
                s.Place(EmptyCaseKey, "", LookOf(SetPiece.EmptyCase), 14.3f, 4.6f);
                s.Callout(14.3f, 3.6f, "Empty!", "#FF8276");
                s.Events.Add(SimSoundEvent.Error);
            }),
            new Say(You, "(Velvet. A dent in the shape of a star. And no star.)"),
            new Act(s =>
            {
                s.Place(Victor, 9.4f, 6.4f, Direction.E);
                for (var i = 0; i < 3; i++) s.Effect(SceneEffectKind.RedChalk, 9.0f + i * 0.4f, 5.6f + i % 2 * 0.5f, 1f + i * 0.2f);
            }),
            new Walk(Victor, new(11.6f, 6.4f), new(12.6f, 5.6f)) { Wait = true, Speed = 2.6f },
            new Say(Victor, "Let me get that for you."),
            new Act(s =>
            {
                s.Meet(Victor);
                foreach (var key in new[] { Boulder, Flash, Ledger })
                    if (s.Scene.Find(key) is { } watching) watching.Facing = Direction.E;
            }),
            new Say(You, "Victor."),
            new Say(Victor, "{first}! I knew you'd find it. You're so good at finding things. I did wonder if you'd bring a sandwich."),
            new Say(Victor, "I'd love to say it isn't what it looks like. But I've gone to such a lot of trouble over how it looks."),
            new Act(s =>
            {
                var at = s.Actor(Victor);
                for (var i = 0; i < 7; i++) s.Effect(SceneEffectKind.RedChalk, at.X - 0.9f + i * 0.3f, at.Y - 0.2f - i % 3 * 0.5f, 0.9f + i * 0.1f);
                s.Remove(Victor);
                s.Place(Viper, at.X, at.Y, Direction.E);
                s.Caption("Viper", "Victor Crane. Senior. Carries everybody's bags.");
                s.Events.Add(SimSoundEvent.GadgetThrow);
            }),
            new Say(Viper, "There. Much better. Blazers are so tight across the shoulders. Viper. How do you do?"),
            new Act(s =>
            {
                s.Place(Rocco, 3.0f, 6.8f, Direction.E);
                s.Callout(3.0f, 5.8f, "BANG!", "#F28C52");
                s.Events.Add(SimSoundEvent.EnemyKo);
            }),
            new Walk(Rocco, new ScenePoint(9.0f, 6.2f)) { Speed = 6f, Wait = true },
            new Say(Rocco, "NINETY-NINE, A HUNDRED! ...Victor? VICTOR'S Viper?") { When = Chose(sneak) },
            new Say(Rocco, "He's asleep. I read him two. ...Victor? VICTOR'S Viper?") { When = Chose(ShedFrontDoorFlag) },
            new Say(Viper, "You carried my posters, friend. You were so helpful."),
            new Say(You, "...The posters."),
            new Act(s => s.Scene.Photo = ScenePhoto.Posters),
            new Say(Viper, "Three posters. Three little red marks. In by the gate, through the mirrors, out by the lane. It's my way out of the fair."),
            new Say(Viper, "Everybody looks at a poster. Nobody looks at who's putting it up."),
            new Act(s => s.Scene.Photo = ScenePhoto.None),
            new Choose(Viper, "Oh, don't look at me like that. I did say \"anything you need\".",
                new("\"Where's the badge, Victor?\"", badge),
                new("\"You were nice to EVERYBODY!\"", nice),
                new("\"I put those up really STRAIGHT!\"", straight)),
            new Say(Viper, "Somewhere safe. You'd only fuss.") { When = Chose(badge) },
            new Say(Viper, "I was! I am! It's wonderful. People will do anything for nice.") { When = Chose(nice) },
            new Say(Viper, "And I was touched. The corners were beautiful.") { When = Chose(straight) },
            new Say(Viper, "It changes hands at the School Fair, right in the middle of everything. A hundred people, and not one of them will be looking."),
            new Say(Rocco, "I liked him better when he was mysterious."),
            new Say(Viper, "Rocco! You still owe me four hundred."),
            new Say(Rocco, "I'm not paying. I've got a brother now."),
            new Say(Viper, "How sweet. Ledger, would you keep my friends busy? I'm late for a thing."),
            new Act(s =>
            {
                var at = s.Actor(Viper);
                for (var i = 0; i < 12; i++) s.Effect(SceneEffectKind.RedChalk, at.X - 1.4f + i % 6 * 0.55f, at.Y - 1.2f + i / 6 * 0.7f, 1f + i % 4 * 0.2f);
                s.Remove(Viper);
                s.Events.Add(SimSoundEvent.GadgetThrow);
            }),
            new Pause(0.9f),
            new Say(Rocco, "He's GONE! There's a back door! There's always a back door! I'll hold this one, you do the hitting!"),
            new Say(Ledger, "It's nothing personal. It's all in the book."),
            new Say(Flash, "I was asleep. Who are we hitting?") { When = Chose(sneak) },
            new Say(Danny, "I opened my eyes! I'm coming! I'm HELPING!") { When = Alone },
            new Act(s =>
            {
                var combat = CombatSystem.StartEncounter(s.State, CombatEncounterId.GangHangoutRaid, s.Leader.PlayerId, s.Events);
                if (!Chose(sneak)(s.State)) return;
                foreach (var enemy in combat.Enemies) (enemy.AiState, enemy.StunTimer) = (EnemyAiState.Stunned, surpriseSeconds);
            })
        ]);
    }

    /// <summary>5.3, after the fight: a name for everybody who owes him, a note, and one grazed elbow.</summary>
    private static SceneScript ViperGetsAway()
    {
        const string note = "spot_note";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.Scene.JustTheCast = true;
                s.CutTo(ZoneId.GangHangout, new(10.6f, 6.6f), new(9.6f, 7.8f), Direction.E);
                s.Place(EmptyCaseKey, "", LookOf(SetPiece.EmptyCase), 14.3f, 4.6f);
                s.Place("tuba_case", "", LookOf(SetPiece.TubaCase), 18.1f, 5.0f);
                s.Place(Ledger, 12.4f, 6.6f, Direction.W);
                s.Place(Flash, 13.4f, 8.0f, Direction.W);
                s.Place(Rocco, 8.6f, 5.0f, Direction.E);
                s.Caption("Too late", "The back door is open. It's still swinging.");
            }),
            new Say(Ledger, "Ow. That's coming out of my wages. I don't even GET wages. I owe him for a bicycle."),
            new Say(You, "So stop working for him."),
            new Say(Ledger, "...You can DO that?"),
            new Say(Rocco, "I did it this week. You feel a bit sick, and then you feel really tall."),
            new Say(Flash, "I owe him for a school trip. We went to a cheese museum. I didn't even like it."),
            new Say(Ledger, "Here. That's his book. It's everybody who owes him. And his map of the fair is in the back."),
            new Say(You, "(A car. A bicycle. A cheese museum. He never scared any of them. He HELPED them.)"),
            new Act(s =>
            {
                for (var i = 0; i < 2; i++) s.Effect(SceneEffectKind.Stars, 12.4f + i, 5.0f + i, 1.2f);
                s.MarkSpot(note, 15.6f, 4.6f);
            }),
            new Walk(Ledger, new(9.0f, 8.4f), new(5.2f, 7.2f), new(2.4f, 6.8f)) { Speed = 3.6f },
            new Walk(Flash, new(9.4f, 8.8f), new(5.4f, 8.2f), new(3.4f, 8.2f)) { Speed = 3.6f },
            new TalkTo("There's a note in the empty case. Read it  [{talk}]", note),
            new Act(s =>
            {
                s.Remove(note);
                s.Remove(Ledger);
                s.Remove(Flash);
                s.Leader.Facing = Direction.W;
                s.Events.Add(SimSoundEvent.Interact);
            }),
            new Say(You, "(It's lovely writing. \"So sorry to rush off. Do come to the fair! Anything you need. V.\")"),
            new Act(s =>
            {
                s.FetchPartner(new(16.8f, 5.6f));
                s.Place(Danny, 3.0f, 7.0f, Direction.E);
                s.Actor(Rocco).Path.Clear();
            }),
            new Walk(Danny, new(8.6f, 5.4f), new(12.8f, 5.8f)) { Speed = 6f, Wait = true },
            new Act(s => s.Meet(Danny)),
            new Say(Danny, "I got one of them right in the eyes! With my flash! And then I fell over a crate! It was AMAZING!") { When = Alone },
            new Say(Danny, "I heard shouting! I came as fast as I could! I fell over the whole hedge!") { When = InCoop },
            new Say(You, "Danny, it was Victor. It was Victor all along."),
            new Pause(1f),
            new Say(Danny, "...He held a door for me once. For, like, a really long time. I was miles away."),
            new Say(Rocco, "And he's going to do it at NADIA'S fair. She's got a clipboard for that fair. She's got a clipboard with a pen on a string."),
            new Say(You, "He isn't. Because we'll be there first."),
            new Say(Danny, "Yeah! ...Ow. My elbow's bleeding. Only a bit. It's a really cool amount."),
            new Say(You, "I've got plasters in my room. Come by tonight, and we'll sort you out."),
            new Act(s =>
            {
                var danny = s.Actor(Danny);
                s.Effect(SceneEffectKind.Heart, danny.X, danny.Y - 1.7f, 1.6f);
                LeaveDannyWithTheLeader(s);
            }),
            new Say(Danny, "You're a really good friend, {first}. I just wanted to say it while I'm being brave.")
        ]);
    }
}
