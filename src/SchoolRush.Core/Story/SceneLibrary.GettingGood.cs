using static SchoolRush.Core.SceneCast;

namespace SchoolRush.Core;

/// <summary>Chapter 3 and the rematch: afternoons with friends, a night walk, a haiku, and what Rocco owes.</summary>
public static partial class SceneLibrary
{
    private const string HaikuClapFlag = "haiku_clap";
    private const string HaikuSlipFlag = "haiku_slip";
    private const string HaikuPhotoFlag = "haiku_photo";
    private const string PembrookWarnedFlag = "pembrook_warned";
    private const int TrainingFriendship = 20;

    /// <summary>
    /// Every training scene starts with an offer. The last answer calls the scene off without using up the afternoon.
    /// </summary>
    private static SceneBeat[] Offer(string who, string text, SceneChoice yes, string toYes, SceneChoice joke, string toJoke, SceneChoice later, string toLater, Action<SceneStage>? afterwards = null) =>
    [
        new Choose(who, text, yes, joke, later),
        new Say(who, toYes) { When = Chose(yes.Flag) },
        new Say(who, toJoke) { When = Chose(joke.Flag) },
        new Say(who, toLater) { When = Chose(later.Flag) },
        new Act(s =>
        {
            s.CallOff();
            afterwards?.Invoke(s);
        }) { When = Chose(later.Flag) }
    ];

    /// <summary>What an afternoon is worth. Any three of the four reach the level the rematch needs, and none reaches the next.</summary>
    private static Act Learned(string who, NpcId friend, params (SkillId Skill, int Xp)[] skills) => new(s =>
    {
        var actor = s.Actor(who);
        s.Meet(who);
        s.Effect(SceneEffectKind.Heart, actor.X, actor.Y - 1.7f, 1.6f);
        SchoolLifeSystems.AddFriendship(s.State, friend, TrainingFriendship, s.Events);
        foreach (var (skill, xp) in skills) SkillSystem.AwardXp(s.State, skill, xp, s.Events);
        s.Events.Add(SimSoundEvent.MilestoneComplete);
    });

    /// <summary>3.2 with Lou: get out of the way first, then hit back.</summary>
    private static SceneScript TrainWithLou()
    {
        const string wet = "lou_soaked", empty = "lou_bucket_empty";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            .. Offer(Lou, "Got an hour, kid? I'll teach you the one thing I'm good at. It isn't mopping.",
                new("\"Teach me, Lou.\"", "lou_teach"), "That's the spirit. Bring a towel.",
                new("\"Is it going to hurt?\"", "lou_hurt"), "Only if you're allergic to sponges.",
                new("\"Not today, Lou.\"", "lou_later"), "No rush. The bucket'll keep. It's kept since 1998."),
            new Act(s =>
            {
                s.SkipTo(15, 0);
                // Rocco spends his afternoons on this very mat.
                s.Scene.JustTheCast = true;
                s.CutTo(ZoneId.Rooftop, new(10.6f, 6.4f), new(9.2f, 7.6f), Direction.E);
                s.Place(Lou, 14.8f, 5.6f, Direction.W);
                s.Place(Danny, 5.4f, 7.6f, Direction.E);
                s.Caption("Training with Lou", "The roof. There is a bucket. The bucket is full.");
            }),
            new Say(Lou, "Lesson one. When something's coming at you, be somewhere else. It worked on burglars. It worked on my in-laws."),
            new Say(You, "What's in the bucket, Lou?"),
            new Say(Lou, "Education."),
            new Dodge("Watch the ring on the ground, and be out of it before the sponge lands", 5, wet, empty),
            new Say(Lou, "Look at that. Dry as a biscuit. I'm almost disappointed.") { When = state => !Chose(wet)(state) && !Chose(empty)(state) },
            new Say(Lou, "You're mostly water now. But the last few missed, and the last few are the ones that count.") { When = state => Chose(wet)(state) && !Chose(empty)(state) },
            new Say(Lou, "Well, the bucket's empty, and you're not. We'll call it a draw.") { When = Chose(empty) },
            new Say(Danny, "I got one in the lens! From over HERE!"),
            new Say(Lou, "Lesson two. A big guy swings and misses, he's wobbling. That's your turn. One good one while he wobbles, then get out."),
            new Act(s => s.CutTo(ZoneId.Rooftop, new(15.2f, 5.2f), new(14.0f, 6.4f), Direction.E)),
            new Act(s => s.Place(Lou, 17.6f, 5.4f, Direction.W)),
            new KeepTime("The bag swings back: hit it in the middle  [{talk}]", 4, 0.85f, (s, hit) =>
            {
                s.Effect(SceneEffectKind.Stars, 16.5f, 4.2f, 0.5f);
                s.Callout(16.5f, 3.8f, hit == 4 ? "THERE it is!" : "Whump!", "#F28C52");
                s.Events.Add(SimSoundEvent.EnemyHit);
            }),
            new Say(You, "Where did you learn all this? The academy?"),
            new Say(Lou, "My wife. Dot taught judo at the community hall. Thirty-one years married, and I never once saw it coming."),
            new Say(You, "I didn't know you were married."),
            new Pause(1.2f),
            new Say(Lou, "Four years since she passed. She'd have liked you. She'd have thrown you across a room. But she'd have liked you."),
            Learned(Lou, NpcId.UncleLou, (SkillId.Combat, 40)),
            new Say(You, "Thanks, Lou. For the sponges. And for the other bit."),
            new Say(Lou, "Go on. Off with you, before I get something in my eye. There's a lot of wind up here."),
            new Say(You, "(There isn't any wind up here.)"),
            new Act(LeaveDannyWithTheLeader)
        ]);
    }

    /// <summary>3.2 with Nadia: three hits in time, and the third is the point.</summary>
    private static SceneScript TrainWithNadia()
    {
        string[] count = ["One!", "Two!", "THREE!"];
        void Count(SceneStage stage, int hit)
        {
            var beat = (hit - 1) % 3;
            var player = stage.Leader;
            for (var i = 0; i <= beat; i++) stage.Effect(SceneEffectKind.Note, player.WorldX - 0.5f + i * 0.5f, player.WorldY - 1.6f - i % 2 * 0.3f, 1f);
            if (beat == 2) stage.Effect(SceneEffectKind.Stars, player.WorldX - 1f, player.WorldY - 0.8f, 0.6f);
            stage.Callout(player.WorldX, player.WorldY - 1f, count[beat], beat == 2 ? "#F28C52" : "#F6D476");
        }

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            .. Offer(Nadia, "I've worked out what's wrong with how you fight. You've got no rhythm section. Have you got an hour?",
                new("\"Show me.\"", "nadia_show"), "Good! I've made a chart. It's laminated.",
                new("\"You were WATCHING that?\"", "nadia_watched"), "Everybody was. It was nine seconds. I've sat through longer adverts.",
                new("\"Can we do it another day?\"", "nadia_later"), "Of course! I'll pencil you in. I've got a pencil just for you."),
            new Act(s =>
            {
                s.SkipTo(15, 0);
                s.TakeOver(Mercer);
                s.CutTo(ZoneId.ClassroomsHallway, new(6.4f, 4.4f), new(7.8f, 4.8f), Direction.W);
                s.Actor(Mercer).X = 10.6f;
                s.Actor(Mercer).Facing = Direction.W;
                s.Place(Nadia, 4.4f, 4.4f, Direction.E);
                s.Place(Danny, 9.2f, 4.2f, Direction.W);
                s.Caption("Training with Nadia", "Homeroom 2B. The chart is on the board. It has a legend.");
            }),
            new Say(Mercer, "I was told this was a dance class."),
            new Say(Nadia, "It IS, Ms. Mercer. It's just a very pointy one."),
            new Say(Nadia, "One, two, THREE. Everybody waits for the one and the two. Nobody's ready for the three. The three is the whole song."),
            new KeepTime("Punch on the beat: tap [{talk}] in the middle", 3, 0.75f, Count),
            new Say(Nadia, "Yes! Now again, twice through, and don't stop to admire it."),
            new KeepTime("Twice through, a bit quicker  [{talk}]", 6, 1f, Count),
            new Say(Nadia, "And now like it's the last song and your mum's in the car park!"),
            new KeepTime("Full speed! Keep the beat  [{talk}]", 6, 1.25f, Count),
            new Act(s =>
            {
                for (var i = 0; i < 5; i++) s.Effect(SceneEffectKind.Confetti, 3f + i * 1.2f, 2.8f + i % 3 * 0.5f, 1.6f);
            }),
            new Say(Mercer, "...That was a very good three."),
            new Say(You, "How many clubs do you actually run?"),
            new Say(Nadia, "Nine. Ten, if you count the one for people who are in too many clubs."),
            new Say(You, "Don't you ever just... stop?"),
            new Pause(1.2f),
            new Say(Nadia, "If I stop, it goes quiet. And then I think about whether anyone would come if I didn't make a poster."),
            new Say(You, "I came. There wasn't a poster."),
            Learned(Nadia, NpcId.Nadia, (SkillId.Combat, 15), (SkillId.Charm, 25)),
            new Say(Nadia, "...There wasn't, was there? Huh. I'm going to go and not make a poster about that."),
            new Act(LeaveDannyWithTheLeader)
        ]);
    }

    /// <summary>3.2 with Tessa: throw something, and keep one for later. The first one is free.</summary>
    private static SceneScript TrainWithTessa()
    {
        void Give(SceneStage stage, string itemId)
        {
            var item = SchoolLifeSystems.BlackMarketCatalog.First(i => i.ItemId == itemId);
            SchoolLifeSystems.AddInventoryItem(stage.State, itemId, item.Label, item.Description, 2, item.IsContraband);
            stage.Callout(stage.Leader.WorldX, stage.Leader.WorldY - 1f, $"+2 {item.Label}", "#7FD87E");
            stage.Events.Add(SimSoundEvent.ClueFound);
        }

        const string chalk = "tessa_chalk", stink = "tessa_stink", cola = "tessa_cola";
        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            .. Offer(Tessa, "New kid! You fight like somebody who's never owned a smoke bomb. Want me to fix that?",
                new("\"How much is this going to cost me?\"", "tessa_cost"), "First one's free. That's how I get you.",
                new("\"What have you got?\"", "tessa_stock"), "Everything. And if a teacher asks, nothing. First one's free. That's how I get you.",
                new("\"Just show me the shop today.\"", "tessa_later"), "The customer is always right. The customer is also missing out.",
                s =>
                {
                    SchoolLifeSystems.OpenBlackMarket(s.State, s.Leader.PlayerId);
                    s.Events.Add(SimSoundEvent.Interact);
                }),
            new Act(s =>
            {
                s.SkipTo(15, 0);
                s.CutTo(ZoneId.Courtyard, new(6.8f, 5.6f), new(6.4f, 6.8f), Direction.E);
                s.Place(Tessa, 5.4f, 5.4f, Direction.E);
                s.Place(FirstYear, 12.6f, 5.6f, Direction.W);
                s.Place(Danny, 7.4f, 7.6f, Direction.E);
                s.Caption("Training with Tessa", "Behind the bleachers. All sales are final. All sales are also secret.");
            }),
            new Say(Tessa, "This is Pip. Pip is the target. Pip gets a biscuit."),
            new Say(FirstYear, "I get TWO biscuits."),
            new Say(Tessa, "Rule one. You don't throw it at where he is. You throw it at where he's about to be annoyed."),
            new KeepTime("Throw when the marker is in the middle  [{talk}]", 4, 0.9f, (s, hit) =>
            {
                var pip = s.Actor(FirstYear);
                for (var i = 0; i < 3; i++) s.Effect(SceneEffectKind.Stars, pip.X - 0.6f + i * 0.6f, pip.Y - 1f - i % 2 * 0.4f, 0.8f);
                s.Callout(pip.X, pip.Y - 1.2f, hit == 4 ? "FWOOMP!" : "Poof!", "#FFF6E4");
                s.Events.Add(SimSoundEvent.GadgetThrow);
            }),
            new Say(FirstYear, "I can't see ANYTHING! This is the best day I've ever had!"),
            new Say(Tessa, "And that's when you hit him. Not Pip. The other one. While he's coughing, he isn't blocking."),
            new Say(You, "Why do you do this? The shop, I mean."),
            new Say(Tessa, "My mum had a shop. A proper one, with a bell on the door. Somebody bought the whole street last year, and that was that."),
            new Say(Tessa, "So I'm saving up to get it back. I've already got the bell."),
            new Act(s => s.Callout(s.Actor(Tessa).X, s.Actor(Tessa).Y - 1f, "ding", "#F6D476")),
            new Pause(1f),
            new Say(You, "...That's a really good bell."),
            new Choose(Tessa, "Right. Pick one, on the house. Don't tell anybody, I've got a reputation.",
                new("Chalk clouds. (He can't hit what he can't see.)", chalk),
                new("Stink pellets. (He won't want to stand there.)", stink),
                new("Fizzy cola. (I'm mostly just thirsty.)", cola)),
            new Act(s => Give(s, "chalk_smoke_bomb")) { When = Chose(chalk) },
            new Say(Tessa, "Classic. You can't go wrong with a cloud.") { When = Chose(chalk) },
            new Act(s => Give(s, "stink_pellet")) { When = Chose(stink) },
            new Say(Tessa, "It's cafeteria cheese. I don't do anything to it. I just put it in the ball.") { When = Chose(stink) },
            new Act(s => Give(s, "espresso_soda")) { When = Chose(cola) },
            new Say(Tessa, "Nobody ever picks the cola. I like you. I'm still charging you next time.") { When = Chose(cola) },
            Learned(Tessa, NpcId.Tessa, (SkillId.Combat, 15), (SkillId.Investigation, 25)),
            new Say(FirstYear, "Is it still daytime? I've got chalk in my ears."),
            new Act(LeaveDannyWithTheLeader)
        ]);
    }

    /// <summary>3.2 with Danny: how to be somewhere without anybody noticing.</summary>
    private static SceneScript TrainWithDanny()
    {
        const string caseSpot = "spot_trophies", doorSpot = "spot_homeroom";
        ScenePoint start = new(14.0f, 12.2f), trophies = new(17.8f, 4.0f), homeroom = new(13.6f, 6.4f);

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            .. Offer(Danny, "A teacher has followed me around every day since Year 7. Do you want to know how I've survived?",
                new("\"Tell me everything.\"", "danny_tell"), "Okay! Step one, be boring. Step two, be somewhere else. Step three, I'm still working on.",
                new("\"HAVE you survived?\"", "danny_survived"), "Mostly! There was one time. We don't talk about the fish tank.",
                new("\"Maybe tomorrow, Danny.\"", "danny_later"), "No problem! I'll be right here. Behind you. Quietly."),
            new Act(s =>
            {
                s.SkipTo(15, 0);
                s.TakeOver(Lou);
                s.CutTo(ZoneId.ClassroomsHallway, start, new(14.0f, 13.0f), Direction.N);
                s.Place(Lou, 21.6f, 9.6f, Direction.W);
                s.Place(Danny, 15.2f, 12.4f, Direction.N);
                s.Place(Pembrook, 20.6f, 4.0f, Direction.N);
                s.MarkSpot(caseSpot, trophies.X, trophies.Y);
                s.Caption("Training with Danny", "The hallway. Mr. Pembrook is counting the trophies. Again.");
            }),
            new Say(Danny, "Mr. Pembrook looks round every few seconds. You can feel it coming. The back of his neck goes all suspicious."),
            new Say(Danny, "While he counts, you walk. When he turns, be a plant. I'm a fern. You can be any plant you like."),
            new Creep("Get to the trophy case. Let go of the keys when he turns round", Pembrook, caseSpot, start),
            new Act(s =>
            {
                s.Actor(Pembrook).Facing = Direction.N;
                s.Remove(caseSpot);
                s.MarkSpot(doorSpot, homeroom.X, homeroom.Y);
                s.Callout(s.Leader.WorldX, s.Leader.WorldY - 1f, "Fern!", "#7FD87E");
                s.Events.Add(SimSoundEvent.QuizCorrect);
            }),
            new Say(Pembrook, "...Fourteen. There were fourteen yesterday. Good."),
            new Say(Danny, "(You were SO boring! Now come back without him knowing you were ever there!)"),
            new Creep("Now creep to the Homeroom door. Freeze when he turns round", Pembrook, doorSpot, trophies) { Pace = 0.34f },
            new Act(s =>
            {
                s.Actor(Pembrook).Facing = Direction.N;
                s.Remove(doorSpot);
                s.Actor(Danny).Path.Clear();
                (s.Actor(Danny).X, s.Actor(Danny).Y) = (14.6f, 7.4f);
                s.Meet(Danny);
            }),
            new Say(Danny, "That was perfect. If I hadn't been looking right at you, I wouldn't have seen you at all."),
            new Say(You, "You're really good at this."),
            new Say(Danny, "You know why I got a camera? Nobody looks at the person holding it. It's like being invisible, but with a strap."),
            new Pause(1f),
            new Say(Danny, "And then you sat down next to me on your first day, and you looked. It was weird. I liked it."),
            Learned(Danny, NpcId.Danny, (SkillId.Combat, 15), (SkillId.Stealth, 30)),
            new Say(You, "(He thinks I'm his friend. I AM his friend. I'm also lying to him, every single day.)"),
            new Say(Danny, "You've got a face on. Is it the fern thing? You can be a cactus."),
            new Say(You, "...A cactus is good."),
            new Act(LeaveDannyWithTheLeader)
        ]);
    }

    /// <summary>3.3: follow Rocco through the hallway after lights out, around the real curfew patrol.</summary>
    private static SceneScript AfterCurfew()
    {
        const string trophySpot = "spot_behind_case", exitSpot = "spot_courtyard_doors";
        ScenePoint dormDoor = new(2.8f, 12.6f), trophies = new(18.0f, 4.0f), exit = new(16.4f, 12.8f);
        const string howTo = "Hold [Ctrl] to sneak, and stay out of the light.";

        // Anyone who had tea with him on the first night gets one warning before it counts.
        bool LetsOff(SceneStage stage)
        {
            if (Chose(TeaDrunkFlag)(stage.State) && stage.State.WorldFlags.Add(PembrookWarnedFlag))
            {
                stage.Caption("\"I am going to blink. Slowly.\"", "You finished his tea. He lets you off, once.");
                return true;
            }
            stage.Caption("\"Bed. This instant.\"", "Back to the start. His torch looks a bit dimmer now.");
            return false;
        }

        return new SceneScript(MusicTrack.StealthInvestigation, SceneId.TheHaiku,
        [
            new Act(s =>
            {
                s.SkipTo(22, 40);
                s.Scene.JustTheCast = true;
                s.State.WorldFlags.Remove(PembrookWarnedFlag);
                s.CutTo(ZoneId.ClassroomsHallway, dormDoor, new(2.4f, 13.2f), Direction.E);
                s.Place(Danny, 4.0f, 12.4f, Direction.W);
                s.Place(Lou, 14.4f, 8.6f, Direction.S);
                s.Place(Rocco, 11.4f, 12.0f, Direction.E);
                s.Caption("After curfew", $"{s.State.Clock.FormatTime()}. Lights out was a while ago. So was bravery.");
            }),
            new Say(DannyWhisper, "Psst! Look! Rocco! He sneaks out every week. He walks on his TIPTOES. It's like watching a wardrobe do ballet."),
            new Say(You, "Every week? Where does he go?"),
            new Walk(Rocco, new(14.2f, 11.6f), new(16.6f, 7.0f), new(20.6f, 5.2f), new(22.6f, 5.4f)) { Speed = 5.4f },
            new Say(DannyWhisper, "I think it's a gang. Or a girlfriend. Or a gang of girlfriends."),
            new Act(s =>
            {
                s.Place(Pembrook, 8.6f, 12.8f, Direction.E);
                CurfewStealth.StartRound(s.State.CurfewPatrol, new PatrolStart(8.6f, 12.8f, 1));
            }),
            new Say(DannyWhisper, "Pembrook! With the big torch! Okay. We're ferns. We're ferns that walk."),
            new Act(s => s.MarkSpot(trophySpot, trophies.X, trophies.Y)),
            new SlipPast($"Follow Rocco to the trophy case. {howTo}", trophySpot, dormDoor, new PatrolStart(8.6f, 12.8f, 1), LetsOff)
            {
                EachTick = (s, _) => s.Follow(Danny)
            },

            new Act(s =>
            {
                s.Remove(trophySpot);
                s.State.CurfewPatrol.Active = false;
                s.CutTo(ZoneId.ClassroomsHallway, new(17.2f, 4.0f), new(16.2f, 4.2f), Direction.E);
                s.Place(Danny, 18.4f, 4.2f, Direction.E);
                s.Place(Rocco, 22.8f, 5.8f, Direction.E);
                s.Place(Pembrook, 14.4f, 12.8f, Direction.N);
            }),
            new Say(DannyWhisper, "He's at the lockers. He's taking something out. It's an envelope. Who has an ENVELOPE?"),
            new Walk(Rocco, new(21.6f, 8.0f), new(21.6f, 12.2f), new(16.6f, 13.0f)) { Wait = true, Speed = 5.4f },
            new Act(s =>
            {
                s.Remove(Rocco);
                s.Actor(Pembrook).Y = 11.2f;
                s.State.CurfewPatrol.Active = true;
            }),
            new Walk(Pembrook, new(16.8f, 8.6f), new(17.8f, 7.0f)) { Wait = true, Speed = 2.4f },
            new Say(DannyWhisper, "Don't. Breathe."),
            new HoldStill("Don't move a muscle. Let go of all the keys", 3f),
            new Say(Pembrook, "Who's there?"),
            new Say(Lou, "Only me. Mopping."),
            new Say(Pembrook, "It is the middle of the night, Louis."),
            new Say(Lou, "The floor doesn't know that."),
            new Pause(1.2f),
            new Say(Pembrook, "...Is that my tea going cold?"),
            new Walk(Pembrook, new(14.6f, 9.0f), new(12.6f, 12.4f), new(9.0f, 12.8f)) { Wait = true, Speed = 5f },
            new Say(Lou, "Funny thing about ferns. They don't usually have shoes. Off you go."),
            new Act(s => s.MarkSpot(exitSpot, exit.X, exit.Y)),
            new SlipPast($"Get to the courtyard doors. {howTo}", exitSpot, trophies, new PatrolStart(9.0f, 12.8f, 1), LetsOff)
            {
                EachTick = (s, _) => s.Follow(Danny)
            },
            new Act(s =>
            {
                s.State.CurfewPatrol.Active = false;
                foreach (var player in s.State.Players) (player.IsSneaking, player.IsHidden) = (false, false);
                SkillSystem.AwardXp(s.State, SkillId.Stealth, 40, s.Events);
            })
        ]);
    }

    /// <summary>3.4: the secret meeting is Rocco, a cloud and a poem.</summary>
    private static SceneScript TheHaiku()
    {
        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.SkipTo(22, 50);
                s.Scene.JustTheCast = true;
                s.CutTo(ZoneId.Courtyard, new(12.4f, 7.6f), new(12.2f, 8.8f), Direction.E);
                s.Place(Danny, 11.2f, 7.4f, Direction.E);
                s.Place(Rocco, 16.8f, 6.6f, Direction.N);
                s.Caption("The secret meeting", "Under the willow. Nobody else has turned up yet.");
            }),
            new Say(DannyWhisper, "Who's he meeting? I can't see anybody."),
            new Say(Rocco, "All right. That's this week's lot. Every last cent of it."),
            new Act(s =>
            {
                s.MarkPicture("haiku_snake", SetPiece.ChalkSnake, 18.0f, 6.9f);
                s.Effect(SceneEffectKind.RedChalk, 18.0f, 6.6f, 1.2f);
            }),
            new Say(You, "(He's putting the envelope under the willow. There's a red snake on it. He isn't robbing people for himself. He's paying somebody.)"),
            new Act(s => CaseBoard.AddClue(s.State, "snake_envelope", "The Snake Envelope",
                "Rocco leaves an envelope of money under the willow every week. It is marked with a red chalk snake. He is paying somebody.",
                s.Leader.Zone, s.Leader.PlayerId, s.Events)),
            new Say(Rocco, "...Okay. Now the good bit."),
            new Act(s => s.Actor(Rocco).Facing = Direction.N),
            new Pause(1.4f),
            new Say(Rocco, "Evening, cloud."),
            new Say(DannyWhisper, "Did he just say good evening to a cloud?"),
            new Say(Rocco, "I've been working on this one. Be honest."),
            new Pause(1.2f),
            new Say(Rocco, "\"Cloud above the gym / you have also skipped leg day / we are both ashamed.\""),
            new Pause(1.6f),
            new Say(You, "(...That's five, seven, five. It's a haiku. It's actually quite a good haiku.)"),
            new Choose(DannyWhisper, "What do we do? I don't know what to do! I've got feelings about the cloud!",
                new("Clap. He's earned it.", HaikuClapFlag),
                new("Slip away. This one's private.", HaikuSlipFlag),
                new("Take a photo. Nobody will believe it.", HaikuPhotoFlag)),

            new Act(s =>
            {
                s.Callout(s.Leader.WorldX, s.Leader.WorldY - 1f, "clap clap clap", "#F6D476");
                s.Meet(Rocco);
                s.Effect(SceneEffectKind.Alert, s.Actor(Rocco).X, s.Actor(Rocco).Y - 1.8f);
                SchoolLifeSystems.AddFriendship(s.State, NpcId.Rocco, 20, s.Events);
            }) { When = Chose(HaikuClapFlag) },
            new Say(Rocco, "WHO'S THERE? ...Oh no. How much of that did you hear?") { When = Chose(HaikuClapFlag) },
            new Say(You, "All of it. The middle line's really good.") { When = Chose(HaikuClapFlag) },
            new Say(Rocco, "...The middle line was the hard one. If you tell anybody, I'll say it was the wind.") { When = Chose(HaikuClapFlag) },

            new Say(You, "(Everybody should get one cloud to themselves.)") { When = Chose(HaikuSlipFlag) },
            new Act(s =>
            {
                s.Callout(s.Actor(Danny).X, s.Actor(Danny).Y - 0.6f, "SNAP!", "#F6D476");
                s.Effect(SceneEffectKind.Alert, s.Actor(Rocco).X, s.Actor(Rocco).Y - 1.8f);
                s.Actor(Rocco).Facing = Direction.W;
            }) { When = Chose(HaikuSlipFlag) },
            new Say(Rocco, "...Cloud?") { When = Chose(HaikuSlipFlag) },
            new Say(DannyWhisper, "It was a twig! I stood on a twig! Go go go!") { When = Chose(HaikuSlipFlag) },

            new Act(s =>
            {
                s.Callout(s.Actor(Danny).X, s.Actor(Danny).Y - 1f, "FLASH!", "#FFF6E4");
                s.Effect(SceneEffectKind.Stars, s.Actor(Danny).X + 0.6f, s.Actor(Danny).Y - 1f, 0.8f);
                s.Effect(SceneEffectKind.Alert, s.Actor(Rocco).X, s.Actor(Rocco).Y - 1.8f);
                s.Actor(Rocco).Facing = Direction.W;
            }) { When = Chose(HaikuPhotoFlag) },
            new Say(Rocco, "Was that LIGHTNING? ...From ONE cloud?") { When = Chose(HaikuPhotoFlag) },
            new Say(DannyWhisper, "It's in focus. My first one ever, and I feel awful about it.") { When = Chose(HaikuPhotoFlag) },

            new Act(s =>
            {
                // The afternoons are what counts. Nobody who has had them stays stuck here for being a few punches short.
                foreach (var (skill, level) in CaseBoard.GetMilestone(s.State.CaseBoard, MilestoneId.TrainAndLevelUp)!.RequiredSkills)
                    while (!SkillSystem.PassesCheck(s.State, skill, level))
                        SkillSystem.AwardXp(s.State, skill, s.State.Skills[skill].XpToNext - s.State.Skills[skill].Xp, s.Events);
                CaseBoard.CompleteMilestone(s.State, MilestoneId.TrainAndLevelUp, s.Leader.PlayerId, s.Events);
                // Danny has a room of his own. He catches up again in the morning.
                s.State.Sidekick.Zone = ZoneId.ClassroomsHallway;
                foreach (var actor in s.Scene.Actors.ToList()) s.Remove(actor.Key);
                s.CutTo(ZoneId.DormRoom, s.OpenFloor(ZoneId.DormRoom, 8.2f, 6.1f), s.OpenFloor(ZoneId.DormRoom, 7.0f, 7.0f), Direction.S);
            }),
            new Say(You, "(An envelope, a snake and a poem. I came here to catch a crook. I think I've found somebody who needs one caught.)"),
            new Say(You, "(Tomorrow. The roof. I'm ready.)"),
            new Act(s => RpgSimulation.Sleep(s.State, s.Leader.PlayerId, s.Events))
        ]);
    }

    private static readonly string[] Crowd = [Nadia, Tessa, Danny, Lou];

    private static void PlaceTheCrowd(SceneStage s)
    {
        foreach (var key in Crowd)
        {
            var at = RooftopRounds.WatchesFrom(SceneCast.Get(key).Npc!.Value)!.Value;
            s.Place(key, at.X, at.Y, at.Facing);
        }
    }

    /// <summary>4.1, before the bell: everybody has come to watch.</summary>
    private static SceneScript OnTheRoof()
    {
        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.SkipTo(12, 0);
                s.CutTo(ZoneId.Rooftop, new(8.6f, 6.9f), new(8.2f, 8.2f), Direction.E);
                s.Place(Rocco, 11.4f, 6.8f, Direction.W);
                PlaceTheCrowd(s);
                s.Caption("Showdown on the roof", "Noon. Somebody has brought orange slices.");
            }),
            new Say(Rocco, "No warm-up this time."),
            new Say(Nadia, "Three rounds! I've made a schedule! There are orange slices in between!"),
            new Say(Danny, "I'm getting this one in focus!"),
            new Say(Tessa, "Two to one on the new kid. Come on, somebody take it, I've got overheads."),
            new Say(Lou, "Don't mind me. I'm up here for the gutters."),
            new Say(Rocco, "...You brought people."),
            new Say(You, "They sort of brought themselves."),
            new Say(Rocco, "You clapped. In the dark. For a poem. I've thought about it a lot, and I'm still going to hit you. But respectfully.") { When = Chose(HaikuClapFlag) },
            new Say(Rocco, "Somebody stood on a twig the other night. I don't know who. I'm just saying, I'm in a very bad mood about a twig.") { When = Chose(HaikuSlipFlag) },
            new Say(Rocco, "Somebody took a PHOTO the other night. Of me and a friend. I'm not saying it was you. I'm saying hands up.") { When = Chose(HaikuPhotoFlag) },
            new Say(Rocco, "Three rounds, transfer. Proper ones. Show me what you've got."),
            new Act(s =>
            {
                LeaveDannyWithTheLeader(s);
                CombatSystem.StartEncounter(s.State, CombatEncounterId.RooftopShowdown, s.Leader.PlayerId, s.Events);
            })
        ]);
    }

    /// <summary>4.2: two people watching a sunset, and one of them owes money. The fight has already handed over its rewards.</summary>
    private static SceneScript WhatRoccoOwes()
    {
        const string kind = "owe_not_laughing", sum = "owe_how_much", together = "owe_together";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.CutTo(ZoneId.Rooftop, new(9.4f, 7.0f), new(8.4f, 8.2f), Direction.E);
                s.Place(Rocco, 11.2f, 7.0f, Direction.W);
                PlaceTheCrowd(s);
                for (var i = 0; i < 6; i++) s.Effect(SceneEffectKind.Confetti, 6f + i * 1.1f, 4.6f + i % 3 * 0.6f, 2f);
            }),
            new Say(Rocco, "Ugh... fine. You've earned my respect, transfer."),
            new Say(Danny, "IT'S IN FOCUS! I got the last punch, and it's IN FOCUS! ...I'm crying a bit!"),
            new Say(Nadia, "And NOBODY needed the first aid poster!"),
            new Act(s =>
            {
                s.SkipTo(18, 0);
                foreach (var key in Crowd) s.Remove(key);
                // Danny has gone down to dinner with the others. He catches up again afterwards.
                s.State.Sidekick.Zone = ZoneId.ClassroomsHallway;
                s.CutTo(ZoneId.Rooftop, new(11.0f, 3.4f), new(9.6f, 3.4f), Direction.N);
                s.Scene.PlayersSeated = true;
                s.Place(Rocco, 12.9f, 3.4f, Direction.N).Seated = true;
                s.Caption("What Rocco owes", "The roof, at sunset. Everybody else has gone down for dinner.");
            }),
            new Pause(1.6f),
            new Say(Rocco, "You're not going to ask? About the money?"),
            new Say(You, "I figured you'd say when you wanted to."),
            new Pause(1f),
            new Say(Rocco, "It isn't mine. The cookies are mine. The money goes to Viper. I collect for him because I owe him. Half the school owes him."),
            new Say(You, "Who's Viper?"),
            new Say(Rocco, "Never seen him. There's just the snake. My mum's car broke down in spring, and somebody PAID for it. No name. I thought it was a miracle."),
            new Say(Rocco, "Then I got a note. \"Glad to help. Could I ask a small favour?\" And it's never the last favour."),
            new Say(You, "(A small favour. Somebody else said that to me, just the other day. ...Who was it?)"),
            new Choose(Rocco, "So that's it. Biggest guy in school, and I'm scared of a drawing. Go on. Laugh.",
                new("\"I'm not laughing.\"", kind),
                new("\"How much do you still owe?\"", sum),
                new("\"Then let's go and get him. Together.\"", together)),
            new Say(Rocco, "...Huh. You're really bad at this. People usually laugh.") { When = Chose(kind) },
            new Say(Rocco, "Four hundred. It was two hundred in September, and I've paid back three. I'm not good at maths, but I'm not THAT bad.") { When = Chose(sum) },
            new Say(Rocco, "\"Together.\" ...Nobody's picked me FIRST for something since Year 4. And that was tug of war.") { When = Chose(together) },
            new Say(Rocco, "And you heard my haiku, and you clapped. That makes us brothers, legally.") { When = Chose(HaikuClapFlag) },
            new Say(You, "Rocco? It was us, with the twig. We heard your haiku. We left because it was private.") { When = Chose(HaikuSlipFlag) },
            new Say(Rocco, "You heard my haiku? And you didn't tell ANYBODY? ...That makes us brothers, legally.") { When = Chose(HaikuSlipFlag) },
            new Say(You, "Rocco? The photo was us. Here, it's the only print. I'm sorry.") { When = Chose(HaikuPhotoFlag) },
            new Say(Rocco, "...Did the cloud look good? Don't tell me. You heard my haiku. That makes us brothers, legally. Brothers are the WORST.") { When = Chose(HaikuPhotoFlag) },
            new Act(s =>
            {
                s.Scene.PlayersSeated = false;
                s.Actor(Rocco).Seated = false;
                s.Meet(Rocco);
                s.Callout(s.Leader.WorldX, s.Leader.WorldY - 1f, "Got: Shed Key", "#F6D476");
                s.Events.Add(SimSoundEvent.ClueFound);
                SchoolLifeSystems.AddFriendship(s.State, NpcId.Rocco, 20, s.Events);
            }),
            new Say(Rocco, "Here. It's for the old boiler shed, behind the hedge. That's where the envelopes end up. I've never dared go past the door."),
            new Say(Rocco, "Go tomorrow, though. You look like you've been in a fight."),
            new Say(You, "I wonder how that happened."),
            new Act(s => s.Effect(SceneEffectKind.Heart, s.Actor(Rocco).X, s.Actor(Rocco).Y - 1.7f, 1.6f)),
            new Say(Rocco, "It was a good one, though.")
        ]);
    }
}
