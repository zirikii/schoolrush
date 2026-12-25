using static SchoolRush.Core.SceneCast;

namespace SchoolRush.Core;

/// <summary>Chapter 2 and the evening after it: lunch with Danny, band practice, Rocco, and an ice pack on the roof.</summary>
public static partial class SceneLibrary
{
    private static Func<GameState, bool> FoundIt(string key) => state => state.Scene?.Found == key;

    /// <summary>2.1: Danny's photos have red chalk in them, and so does the courtyard.</summary>
    private static SceneScript BleachersLunch()
    {
        const string right = "care_right", puzzle = "care_puzzle", blamed = "care_blamed";
        const string arrow = "chalk_arrow", snake = "chalk_snake", tally = "chalk_tally";
        string[] marks = [arrow, snake, tally];

        SceneBeat[] LookFor(int left) =>
        [
            new TalkTo($"Search the courtyard for red chalk: {left} to find  [{{talk}}]", marks) { EachTick = (s, dt) => s.Follow(Danny, dt) },
            new Act(s =>
            {
                var mark = s.Actor(s.Scene.Found!);
                s.Effect(SceneEffectKind.RedChalk, mark.X, mark.Y - 0.3f, 1.2f);
                s.Callout(mark.X, mark.Y - 0.6f, "Red chalk!", "#FF8276");
                s.Events.Add(SimSoundEvent.ClueFound);
                s.Remove(mark.Key);
            }),
            new Say(Danny, "An arrow. It's pointing at that plant. I always said there was something about that plant.") { When = FoundIt(arrow) },
            new Say(You, "(It isn't pointing at the plant. It's pointing east, right across the courtyard.)") { When = FoundIt(arrow) },
            new Say(Danny, "Somebody drew a little snake! It's really good, actually. Look, it's got shading.") { When = FoundIt(snake) },
            new Say(You, "(A snake, right by the fair arch. Who signs their work with a snake?)") { When = FoundIt(snake) },
            new Say(You, "(Tally marks, by the hedge gate. Somebody is counting something. Or somebody is very bored.)") { When = FoundIt(tally) },
            new Say(Danny, "That gate goes to the old boiler shed. Nobody's used it for years. ...So why is the padlock new?") { When = FoundIt(tally) }
        ];

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.SkipTo(12, 30);
                s.CutTo(ZoneId.Courtyard, new(7.0f, 12.7f), new(5.7f, 12.7f), Direction.S);
                s.Place(Danny, 8.3f, 12.7f);
                s.Caption("Lunch on the bleachers", "Today's special is half of Danny's sandwich.");
            }),
            new Say(Danny, "I cut it diagonally. That makes it a restaurant.") { When = Alone },
            new Say(Danny, "I cut it three ways. One of these is all crust. We don't talk about who gets that one.") { When = InCoop },
            new Say(You, "You don't have to share your lunch with me."),
            new Say(Danny, "I know! That's what makes it nice."),
            new Say(Danny, "Right. I was at Civic Day with my camera. Do you want to see some truly terrible photos?"),
            new Say(You, "(Civic Day. Please let there be no photo of the dog.)"),
            new Say(Danny, "I've got four hundred photos. Three are in focus."),
            new Act(s => s.Scene.Photo = ScenePhoto.Thumb),
            new Say(Danny, "That's my thumb. It was a big day for the thumb."),
            new Act(s => s.Scene.Photo = ScenePhoto.Blur),
            new Say(Danny, "That's the thief! Or a bus."),
            new Act(s => s.Scene.Photo = ScenePhoto.Dog),
            new Say(Danny, "And this one's perfect. It's the police dog, asleep on a drum."),
            new Say(You, "(There is a photo of the dog.)"),
            new Say(You, "He looks... very brave."),
            new Say(Danny, "He's my wallpaper."),
            new Act(s =>
            {
                s.Scene.Photo = ScenePhoto.Sleeve;
                s.Meet(Danny);
            }),
            new Say(Danny, "But this is the one I wanted to show you. The guy with the tuba case. Look at his sleeve. Red chalk."),
            new Say(You, "...Danny, this is really good. Who else has seen it?"),
            new Say(Danny, "Nobody. People stop at the thumb."),
            new Act(s => s.Scene.Photo = ScenePhoto.None),
            new Choose(Danny, "You've gone all serious. Why do you care so much about a stolen badge?",
                new("\"Somebody ought to put it right.\"", right),
                new("\"I can't leave a puzzle alone.\"", puzzle),
                new("\"The wrong people are getting blamed.\"", blamed)),
            new Say(Danny, "That's the most heroic thing anyone's ever said with cheese on their chin.") { When = Chose(right) },
            new Say(Danny, "Me neither! I've been stuck on the same crossword since Thursday. It's a children's one.") { When = Chose(puzzle) },
            new Say(Danny, "...Yeah. The tuba player had to sell his tuba. I mean, he bought it back. But still.") { When = Chose(blamed) },

            new Say(Danny, "You know there's red chalk out here as well? I thought somebody was really into hopscotch."),
            new Say(You, "Show me."),
            new Act(s =>
            {
                s.MarkPicture(arrow, SetPiece.ChalkArrow, 8.4f, 3.5f);
                s.MarkPicture(snake, SetPiece.ChalkSnake, 15.6f, 13.0f);
                s.MarkPicture(tally, SetPiece.ChalkTally, 19.6f, 8.6f);
            }),
            .. LookFor(3), .. LookFor(2), .. LookFor(1),

            new Act(s =>
            {
                s.Meet(Danny);
                CaseBoard.AddClue(s.State, "chalk_trail", "Red Chalk in the Courtyard",
                    "Danny's photo shows red chalk on the thief's sleeve. The same chalk marks the Courtyard: an arrow, a snake and a tally by the shed gate.",
                    s.Leader.Zone, s.Leader.PlayerId, s.Events);
            }),
            new Say(Danny, "A sleeve, an arrow, a snake and a gate. That's a case. We've got a CASE! Do we get hats?"),
            new Say(You, "No hats."),
            new Say(Danny, "I'm helping, by the way. You didn't ask. I noticed you not asking."),
            new Act(s =>
            {
                s.Effect(SceneEffectKind.Heart, s.Actor(Danny).X, s.Actor(Danny).Y - 1.7f, 1.6f);
                SchoolLifeSystems.AddFriendship(s.State, NpcId.Danny, 20, s.Events);
            }),
            new Say(You, "(The plan was to do this alone. It wasn't much of a plan. It didn't have any sandwiches in it.)"),
            new Say(Danny, "Oh! Nadia wants you at band practice. She said please. She underlined it. She's waiting outside Homeroom."),
            new Act(s => LeaveDannyWithTheLeader(s))
        ]);
    }

    /// <summary>In solo play Danny carries on from where the scene left him. In co-op he goes back to his own day.</summary>
    private static void LeaveDannyWithTheLeader(SceneStage stage)
    {
        var (danny, sidekick) = (stage.Actor(Danny), stage.State.Sidekick);
        (sidekick.Zone, sidekick.WorldX, sidekick.WorldY, sidekick.Facing) = (stage.Leader.Zone, danny.X, danny.Y, danny.Facing);
    }

    /// <summary>2.2: count the band in for Nadia, then put up Victor's posters.</summary>
    private static SceneScript BandPractice()
    {
        const string triangle = "band_triangle", clap = "band_clap", under = "band_under";
        const string tape = "posters_tape", curious = "posters_curious", grumble = "posters_grumble";
        string[] band = [Drummer, Trumpeter, TubaPlayer];
        string[] sounds = ["RAT-A-TAT!", "TOOT!", "OOMPAH!"];

        void Play(SceneStage stage, int who)
        {
            var player = stage.Actor(band[who]);
            for (var i = 0; i < 3; i++) stage.Effect(SceneEffectKind.Note, player.X - 0.6f + i * 0.6f, player.Y - 1.7f - i % 2 * 0.3f, 1.1f + i * 0.2f);
            stage.Callout(player.X, player.Y - 1.1f, sounds[who], "#F6D476");
        }

        void PutUp(SceneStage stage)
        {
            var spot = stage.Actor(stage.Scene.Found!);
            stage.State.WorldFlags.Add(spot.Key);
            stage.Leader.Facing = Direction.N;
            stage.Callout(spot.X, spot.Y - 0.8f, "Poster up!", "#F6D476");
            stage.Events.Add(SimSoundEvent.Interact);
            stage.Remove(spot.Key);
        }

        string[] posters = [.. WillowCreekWorld.FairPosters.Select(p => p.Flag)];
        TalkTo HangOne(int left) => new($"Put up Victor's posters: {left} to go  [{{talk}}]", posters) { EachTick = (s, dt) => s.Follow(Danny, dt) };

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.SkipTo(15, 0);
                s.TakeOver(Mercer);
                s.CutTo(ZoneId.ClassroomsHallway, new(7.9f, 4.4f), new(9.0f, 4.4f), Direction.W);
                s.Place(Nadia, 6.7f, 4.4f, Direction.E);
                s.Place(Drummer, 1.9f, 4.0f);
                s.Place(Trumpeter, 3.2f, 4.4f);
                s.Place(TubaPlayer, 4.6f, 4.2f);
                s.Place(Danny, 8.7f, 3.1f, Direction.W);
                s.Actor(Mercer).X = 10.2f;
                s.Caption("Band practice", "Homeroom 2B. The desks have been warned.");
            }),
            new Say(Mercer, "You have the room for one hour. There is to be no marching. I have just had this floor waxed."),
            new Walk(Mercer, new(11.4f, 3.6f), new(11.6f, 6.0f), new(14.2f, 6.2f), new(15.4f, 10.6f)) { Speed = 3.6f },
            new Say(Nadia, "You came! Good. This fair has to be perfect. The last one had a robbery."),
            new Say(You, "(I know. I was standing right next to it.)"),
            new Say(Drummer, "Have we met? You've got a very familiar way of standing."),
            new Say(You, "I get that a lot. I've got one of those... stands."),
            new Say(TubaPlayer, "A police dog fell on us on Sunday. I think about him all the time. I hope he's okay."),
            new Say(You, "I'm sure he's doing his best."),
            new Say(Nadia, "They've been jumpy ever since. They need somebody steady to count them in."),
            new Choose(Nadia, "Have you ever been in a band?",
                new("\"I play the triangle. Seriously.\"", triangle),
                new("\"I can clap. Mostly on time.\"", clap),
                new("\"I've been UNDER a band.\"", under)),
            new Say(Nadia, "Nobody plays the triangle seriously. I'm so happy you're here.") { When = Chose(triangle) },
            new Say(Nadia, "Mostly on time is the best offer I've had all week.") { When = Chose(clap) },
            new Say(Trumpeter, "...Under one? Like, downstairs?") { When = Chose(under) },
            new Say(Nadia, "Bring them in one at a time. Drums, then trumpet, then tuba. Nice and steady."),
            new KeepTime("Tap [{talk}] while the marker is in the middle", 3, 0.75f, (s, hit) => Play(s, hit - 1)),
            new Say(Nadia, "That's it! Again, all together, a bit quicker. And whatever happens, nobody look at the tuba."),
            new KeepTime("Keep the beat: tap [{talk}] in the middle", 5, 0.95f, (s, _) =>
            {
                for (var who = 0; who < band.Length; who++) Play(s, who);
            }),
            new Act(s =>
            {
                for (var i = 0; i < 6; i++) s.Effect(SceneEffectKind.Confetti, 1.8f + i * 1.1f, 2.8f + i % 3 * 0.5f, 1.8f);
                s.Events.Add(SimSoundEvent.MilestoneComplete);
                SchoolLifeSystems.AddFriendship(s.State, NpcId.Nadia, 20, s.Events);
                SkillSystem.AwardXp(s.State, SkillId.Charm, 12, s.Events);
            }),
            new Say(Nadia, "That was music! I could tell what it was! Did you hear that? It had an END!"),
            new Say(Danny, "I filmed the whole thing. The lens cap was on, but the sound's lovely."),
            new Say(Nadia, "If you liked that, come to Music Club. All the clubs are on the board in the hallway. Join one. Join all of them. I did."),

            new Act(s => s.Place(Victor, 13.6f, 6.0f, Direction.W)),
            new Walk(Victor, new(11.4f, 5.7f), new(10.1f, 4.3f)) { Wait = true, Speed = 3.4f },
            new Act(s => s.Meet(Victor)),
            new Say(Victor, "I heard music. I thought I'd come to the wrong school."),
            new Say(Nadia, "Victor's family is paying for the whole fair. The tents, the lights, the mirror maze. I cried on him a bit."),
            new Say(Victor, "It's nothing. Anything you need."),
            new Say(Victor, "{first}, could I ask a small favour? Three posters, for the hallway. I'd do it, but I'm late for a thing."),
            new Choose(Victor, "It would really help.",
                new("\"Sure. Got any tape?\"", tape),
                new("\"What's on them?\"", curious),
                new("\"Can't you carry them? You carry everything.\"", grumble)),
            new Say(Victor, "I've got a LOT of tape.") { When = Chose(tape) },
            new Say(Victor, "When to come, and where to stand. People like being told where to stand.") { When = Chose(curious) },
            new Say(Victor, "It was the piano. My doctor says no more posters.") { When = Chose(grumble) },
            new Walk(Victor, new(11.4f, 5.7f), new(14.0f, 6.2f), new(17.6f, 10.0f), new(16.6f, 13.6f)) { Speed = 4.2f, Leaves = true },
            new Act(s =>
            {
                foreach (var poster in WillowCreekWorld.FairPosters) s.MarkSpot(poster.Flag, poster.StandX, poster.StandY);
            }),
            HangOne(3),
            new Act(PutUp),
            new Say(You, "(Corner, corner, corner, corner. The academy never covered this.)"),
            HangOne(2),
            new Act(PutUp),
            new Say(Danny, "Left a bit. No, my left. No, your left. No, that was it."),
            HangOne(1),
            new Act(PutUp),
            new Say(You, "(Nice paper. Nice printing. There's a little red mark in the corner of each one. Must be the printer.)"),
            new Say(Danny, "They look great! Rocco will hate them. He says the courtyard is his."),
            new Say(You, "Then tomorrow, I think we should have a word with Rocco."),
            new Say(Danny, "Love that. When you say \"we\"..."),
            new Say(You, "You can bring the camera."),
            new Act(s => LeaveDannyWithTheLeader(s))
        ]);
    }

    /// <summary>2.3, before the fight: Rocco is taking a first-year's cookies, and the leader steps in.</summary>
    private static SceneScript RoccoShakedown()
    {
        const string cookies = "rocco_cookies", size = "rocco_own_size", queue = "rocco_queue";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.CutTo(ZoneId.Courtyard, new(8.6f, 8.2f), new(7.6f, 9.2f), Direction.E);
                s.Place(Rocco, 12.2f, 8.2f, Direction.E);
                s.Place(FirstYear, 13.6f, 8.2f, Direction.W);
                s.Place(Danny, 6.6f, 8.0f, Direction.E);
                s.Caption("The toll", "The courtyard. Somebody small is having a bad morning.");
            }),
            new Say(Rocco, "Courtyard toll. One cookie to cross."),
            new Say(FirstYear, "It was free yesterday."),
            new Say(Rocco, "That's inflation. Look it up."),
            new Say(FirstYear, "I'm a first-year. We haven't done inflation."),
            new Say(You, "(Stay undercover. Don't get involved. It's one cookie. It's not even your cookie.)"),
            new Walk(Danny, new ScenePoint(5.6f, 9.4f)) { Speed = 2.4f },
            new Say(Danny, "You're going over there, aren't you? I can tell by your knees."),
            new Carry((s, player) => player == s.Leader ? new(9.8f, 8.2f) : new(player.WorldX, player.WorldY), 3.4f),
            new Act(s => s.Meet(Rocco)),
            new Say(You, "Hey!"),
            new Choose(Rocco, "You got a problem, new kid?",
                new("\"Give the kid the cookies back.\"", cookies),
                new("\"Pick on somebody your own size.\"", size),
                new("\"Is this the queue for cookies?\"", queue)),
            new Say(Rocco, "Too late. This one's got my bite in it.") { When = Chose(cookies) },
            new Say(Rocco, "I looked. There isn't anybody my size.") { When = Chose(size) },
            new Say(Rocco, "It is now. And you're next.") { When = Chose(queue) },
            new Walk(FirstYear, new(14.6f, 7.4f), new(15.6f, 7.0f)) { Speed = 3f },
            new Say(Rocco, "Okay, hero. But I don't hit people who don't know how to stand. That's just littering."),
            new Say(Rocco, "So first I teach you. THEN I flatten you. Hands up!"),
            new Act(s =>
            {
                var combat = CombatSystem.StartEncounter(s.State, CombatEncounterId.EarlyBullyAmbush, s.Leader.PlayerId, s.Events);
                FightLesson.Begin(combat);
                LeaveDannyWithTheLeader(s);
            })
        ]);
    }

    /// <summary>2.3, after the fight: flat on the grass, with a first-year for company.</summary>
    private static SceneScript NineSeconds()
    {
        const string exist = "nine_hurts", strategy = "nine_strategy", ten = "nine_ten";

        return new SceneScript(MusicTrack.ClassroomStudy, SceneId.IcePack,
        [
            new Act(s =>
            {
                s.CutTo(ZoneId.Courtyard, new(9.8f, 8.6f), new(8.2f, 9.4f), Direction.E);
                s.Scene.PlayersFallen = true;
                s.Place(Rocco, 12.0f, 8.2f, Direction.W);
                s.Place(FirstYear, 15.6f, 7.0f, Direction.W);
                s.Place(Danny, 6.6f, 8.2f, Direction.E);
                for (var i = 0; i < 3; i++) s.Effect(SceneEffectKind.Stars, 9.2f + i * 0.6f, 7.7f - i % 2 * 0.3f, 2.4f);
            }),
            new Say(You, "(The sky's very blue today. Why am I looking at the sky?)"),
            new Say(Rocco, "You got a few good ones in, transfer. But I was still warming up."),
            new Say(Rocco, "...You kept your hands up, though. Nobody keeps their hands up. Hey, small kid!"),
            new Walk(FirstYear, new(14.4f, 7.6f), new(13.3f, 8.2f)) { Wait = true, Speed = 3f },
            new Say(Rocco, "Here. Cookies. It's only the one bite."),
            new Say(FirstYear, "...Thank you?"),
            new Say(Rocco, "I've got a mat on the roof. When you're actually good, come and find me. We'll do it properly."),
            new Walk(Rocco, new(12.0f, 6.0f), new(12.0f, 2.2f)) { Speed = 3.6f, Leaves = true },
            new Walk(FirstYear, new ScenePoint(11.0f, 8.6f)) { Wait = true, Speed = 3f },
            new Say(FirstYear, "You were very brave. For, like, nine seconds."),
            new Choose(FirstYear, "Does it hurt?",
                new("\"Only the parts I can feel.\"", exist),
                new("\"I was letting him win.\"", strategy),
                new("\"Nine? It felt like ten.\"", ten)),
            new Say(FirstYear, "I'll sit on your other side, then.") { When = Chose(exist) },
            new Say(FirstYear, "Wow. You let him win SO much.") { When = Chose(strategy) },
            new Say(FirstYear, "I counted. I had time to count twice.") { When = Chose(ten) },
            new Say(Partner, "For the record, I also got flattened. Nobody counted mine.") { When = InCoop },
            new Say(FirstYear, "I'm Pip. Nobody's ever stood in front of me before. People mostly don't see me. It's a height thing."),
            new Say(FirstYear, "You can have the bitten one."),
            new Act(s => s.Effect(SceneEffectKind.Heart, s.Actor(FirstYear).X, s.Actor(FirstYear).Y - 1.5f, 1.6f)),
            new Say(Danny, "I got it all on camera! It's nine seconds of grass, and then you arrive in it.")
        ]);
    }

    /// <summary>3.1: the same evening on the roof. Lou has an ice pack, and stops joking for a minute.</summary>
    private static SceneScript IcePack()
    {
        const string fine = "ice_fine", hair = "ice_hair", quiet = "ice_quiet";
        const string rematch = "rocco_rematch", avoid = "rocco_avoid", kind = "rocco_kind";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.SkipTo(18, 0);
                s.Scene.PlayersFallen = false;
                // Danny has gone to see what is on the camera. He catches up again afterwards.
                s.State.Sidekick.Zone = ZoneId.ClassroomsHallway;
                s.CutTo(ZoneId.Rooftop, new(13.4f, 3.6f), new(12.0f, 3.6f), Direction.N);
                s.Place(Lou, 5.2f, 9.4f, Direction.E);
                s.Caption("Ice pack", "The rooftop, at sunset");
            }),
            new Pause(1.2f),
            new Walk(Lou, new(6.4f, 5.4f), new(9.8f, 4.4f), new(13.6f, 4.4f), new(14.8f, 3.6f)) { Wait = true, Speed = 4.6f },
            new Act(s => s.Meet(Lou)),
            new Say(Lou, "Here. It's frozen peas. I told the cafeteria they were for a floor."),
            new Say(You, "They let you have peas for a floor?"),
            new Say(Lou, "Nobody asks a janitor a second question."),
            new Choose(Lou, "How's the face?",
                new("\"Fine. It's mostly for show.\"", fine),
                new("\"Everything hurts. Even my hair.\"", hair),
                new("\"...Not my best day, Lou.\"", quiet)),
            new Say(Lou, "That's what I say about the mustache.") { When = Chose(fine) },
            new Say(Lou, "Hair's the last to go. That's how you know you're alive.") { When = Chose(hair) },
            new Say(Lou, "No. I know, kid. Budge over.") { When = Chose(quiet) },
            new Act(s =>
            {
                s.Leader.Facing = Direction.N;
                s.Actor(Lou).Facing = Direction.N;
            }),
            new Pause(1.6f),
            new Say(Lou, "You know I've lost cases? Real ones. The Harbour job, I had the guy. He asked me the time, and I looked at my watch."),
            new Say(You, "And he got away?"),
            new Say(Lou, "With the watch."),
            new Say(Lou, "I sat in my car for two hours. I had a whole speech ready about quitting. It was a good speech, too."),
            new Say(You, "What did you do?"),
            new Say(Lou, "Went back in. That's all this job is, kid. It's just going back in."),
            new Pause(1.2f),
            new Say(You, "Did you ever lose to a sixteen-year-old?"),
            new Pause(1.8f),
            new Say(Lou, "...He was fifteen."),
            new Act(s =>
            {
                s.Meet(Lou);
                s.Effect(SceneEffectKind.Heart, s.Actor(Lou).X, s.Actor(Lou).Y - 1.7f, 1.6f);
            }),
            new Say(Lou, "First you learn to get out of the way. Pride comes later."),
            new Choose(Lou, "So. What do you want to do about Rocco?",
                new("\"Train. Then I want that rematch.\"", rematch),
                new("\"Never stand near him again.\"", avoid),
                new("\"He gave the cookies back, you know.\"", kind)),
            new Say(Lou, "There it is. Eat your peas.") { When = Chose(rematch) },
            new Say(Lou, "Also a plan! But he's guarding something, and we need to know what. So you'll want to be ready.") { When = Chose(avoid) },
            new Say(Lou, "Did he, now. Bad guys don't give cookies back. Hang on to that one.") { When = Chose(kind) },
            new Say(Lou, "Here's the plan. Your friends all know something you don't. Nadia's got rhythm. Tessa's got gadgets. Danny's got a way of not being looked at. And I've got a bucket."),
            new Say(Lou, "Three afternoons, one friend each. Pick who you like. Nobody ever got good on their own."),
            new Say(You, "Thanks, Lou."),
            new Say(Lou, "The pelican is proud of you, kid. But if anybody asks, I was up here for the gutters."),
            new Act(s =>
            {
                SchoolLifeSystems.AddFriendship(s.State, NpcId.UncleLou, 30, s.Events);
                foreach (var player in s.Players) player.Hp = player.MaxHp;
            })
        ]);
    }
}
