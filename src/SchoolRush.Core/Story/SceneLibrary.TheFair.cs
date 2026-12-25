using static SchoolRush.Core.SceneCast;

namespace SchoolRush.Core;

public static partial class SceneLibrary
{
    private const string BoatsSickFlag = "boats_seasick";
    private const string BoatsHatFlag = "boats_hat";
    private const string BoatsMascotFlag = "boats_mascot";

    private static readonly (int Row, ScenePoint At, Direction Facing)[] FairCrowd =
    [
        (3, new(2.6f, 5.7f), Direction.N), (9, new(5.3f, 7.4f), Direction.S), (5, new(1.7f, 7.8f), Direction.E),
        (6, new(24.2f, 7.6f), Direction.W), (10, new(23.6f, 5.7f), Direction.N), (12, new(17.4f, 4.6f), Direction.W),
        (1, new(4.4f, 14.6f), Direction.E), (0, new(21.4f, 15.2f), Direction.W)
    ];

    /// <summary>
    /// How the audience clears off before the fight: down between the booths and out of the gate past Rocco, one line from
    /// each side. They set off together, and the ways are different lengths, so nobody runs into anybody.
    /// </summary>
    private static readonly (int Row, ScenePoint[] Way)[] WaysOut =
    [
        (1, [new(9.7f, 14.4f), .. WestLine]), (9, [new(5.3f, 14.4f), .. WestLine]), (5, [new(1.7f, 14.4f), .. WestLine]), (3, [new(2.5f, 14.4f), .. WestLine]),
        (0, [new(16.5f, 14.4f), .. EastLine]), (6, [new(24.1f, 14.4f), .. EastLine]), (10, [new(23.2f, 7.6f), new(23.2f, 14.4f), .. EastLine]),
        (12, [new(21.9f, 5.4f), new(23.2f, 7.6f), new(23.2f, 14.4f), .. EastLine])
    ];

    private static ScenePoint[] WestLine => [new(12.6f, 14.4f), new(12.6f, 16.5f)];
    private static ScenePoint[] EastLine => [new(13.4f, 14.4f), new(13.4f, 16.5f)];

    private static Func<GameState, bool> NightWith(NpcId friend) => Chose(FairRounds.CompanionFlag(friend));

    private static Func<GameState, bool> NoneOf(params string[] flags) => state => !flags.Any(state.WorldFlags.Contains);

    /// <summary>7.1: hang three strings of lanterns, make sure the cannon works, and give everyone somewhere to be.</summary>
    private static SceneScript SettingUp()
    {
        const string west = "hook_west", middle = "hook_middle", east = "hook_east";
        string[] hooks = [west, middle, east];

        void Gather(SceneStage s)
        {
            s.CutTo(ZoneId.SchoolFairMaze, new(12.4f, 9.6f), new(11.5f, 10.2f), Direction.N);
            s.Place(Nadia, 13.6f, 8.6f, Direction.S);
            s.Place(Danny, 10.6f, 8.6f, Direction.E);
            s.Place(Tessa, 15.2f, 9.5f, Direction.W);
            s.Place(Rocco, 9.6f, 9.9f, Direction.E);
            s.Place(Lou, 15.0f, 7.7f, Direction.W);
        }

        void SendToPost(SceneStage s, NpcId friend)
        {
            var who = FairRounds.KeyOf(friend);
            s.Send(who, 4.6f, s.WayTo(who, FairRounds.SpotOf(s.State, friend)));
        }

        Choose AskWhere(string who, NpcId friend, string line) => new(who, line,
            new("The lights.", FairRounds.FlagFor(friend, FairPost.Lights)),
            new("The mirrors.", FairRounds.FlagFor(friend, FairPost.Mirrors)),
            new("The cannon.", FairRounds.FlagFor(friend, FairPost.Cannon)));

        IEnumerable<SceneBeat> Answer(string who, NpcId friend, string lights, string mirrors, string cannon) =>
        [
            new Say(who, lights) { When = Chose(FairRounds.FlagFor(friend, FairPost.Lights)) },
            new Say(who, mirrors) { When = Chose(FairRounds.FlagFor(friend, FairPost.Mirrors)) },
            new Say(who, cannon) { When = Chose(FairRounds.FlagFor(friend, FairPost.Cannon)) },
            new Act(s => SendToPost(s, friend)),
            new Walk(who) { Wait = true },
            new Act(s =>
            {
                var (actor, post) = (s.Actor(who), FairRounds.PostOf(s.State, friend));
                actor.Facing = FairRounds.FacingAt(post);
                s.Callout(actor.X, actor.Y - 1.1f, $"{actor.Name.Split(' ')[0].ToUpperInvariant()}: THE {post.ToString().ToUpperInvariant()}", "#F6D476");
                if (FairRounds.Suits(friend, post)) s.Effect(SceneEffectKind.Stars, actor.X, actor.Y - 1.2f, 1.2f);
                SchoolLifeSystems.AddFriendship(s.State, friend, 10, s.Events);
            })
        ];

        IEnumerable<SceneBeat> HangOne(int number, params Say[] after) =>
        [
            new TalkTo(number == 0 ? "Pick up the end of a string and hang it  [{walk}], then [{talk}]" : $"Hang the other strings  [{{talk}}]  ({number} of 3 up)", hooks),
            new Act(s =>
            {
                var which = Array.IndexOf(hooks, s.Scene.Found);
                s.State.WorldFlags.Add(LanternStrings.HungFlags[which]);
                s.Remove(hooks[which]);
                s.Callout(LanternStrings.Hooks[which].X, LanternStrings.Hooks[which].Y - 1f, "UP!", "#7FD87E");
                s.Events.Add(SimSoundEvent.FurniturePlaced);
            }),
            new Pause(0.5f),
            .. after
        ];

        return new SceneScript(MusicTrack.ClassroomStudy, SceneId.LanternNight,
        [
            new Act(s =>
            {
                s.Scene.JustTheCast = true;
                s.SkipTo(18, 0);
                s.State.Sidekick.Zone = WillowCreekWorld.OutOfSight.Zone;
                Gather(s);
                s.Caption("The night before the fair", "Nine booths. One cannon. Four hundred lanterns.");
            }),
            new Pause(0.8f),
            new Say(Nadia, "You came! Everybody came! I made a chart in case nobody came, and now I've got to make a different chart!"),
            new Say(Nadia, "He'll be here tomorrow, with the badge in his pocket. But first it has to be a FAIR. It has to be the best one there's ever been."),
            new Say(Rocco, "I carried the fence."),
            new Say(Tessa, "The lanterns are a loan. I've counted them. I'll be counting them again."),
            new Act(s =>
            {
                for (var i = 0; i < hooks.Length; i++)
                    s.MarkPicture(hooks[i], SetPiece.LanternDark, LanternStrings.Hooks[i].X, LanternStrings.Hooks[i].Y);
            }),
            .. HangOne(0,
                new Say(Nadia, "Left a bit. Left a bit more. ...No, it was perfect before. Sorry. Go back.")),
            .. HangOne(1,
                new Say(Danny, "I've plugged this one in! I've plugged it into the other end of itself!"),
                new Say(Lou, "That's how I wired the station Christmas tree, son. We had to evacuate.")),
            .. HangOne(2),
            new Act(s =>
            {
                s.SkipTo(20, 5);
                Gather(s);
                s.Caption("Dusk", "All of them are up. None of them are on.");
            }),
            new Pause(1f),
            new Say(Danny, "Everybody ready? I'm going to press it. I'm nearly pressing it."),
            new Act(s => s.Actor(Danny).Facing = Direction.N),
            new Pause(0.9f),
            new Act(s =>
            {
                s.State.WorldFlags.Add(LanternStrings.LitFlag);
                foreach (var actor in s.Scene.Actors) actor.Facing = Direction.N;
                foreach (var player in s.Players) player.Facing = Direction.N;
                s.Events.Add(SimSoundEvent.MilestoneComplete);
            }),
            new Pause(2.4f),
            new Say(Nadia, "...Oh."),
            new Say(Rocco, "It's like the inside of a cake."),
            new Pause(0.8f),
            new Act(s =>
            {
                foreach (var key in new[] { Nadia, Danny, Tessa, Rocco, Lou }) s.Actor(key).Facing = ActorMotion.FacingFor(s.Leader.WorldX - s.Actor(key).X, s.Leader.WorldY - s.Actor(key).Y);
            }),

            new Say(Lou, "Right. Cannon. Somebody ought to check it works. I'll stand very near it, and somebody else can be sensible."),
            new Walk(Lou) { To = s => s.WayTo(Lou, new(15.0f, 11.9f)), Wait = true },
            new Act(s => s.Actor(Lou).Facing = Direction.W),
            new KeepTime("Pump up the cannon: tap [{talk}] in the middle", 3, 0.8f, (s, hit) =>
            {
                s.Callout(13f, 12.9f, hit switch { 1 => "Fsst.", 2 => "FSSST.", _ => "...uh oh." }, "#FFF6E4");
                s.Events.Add(SimSoundEvent.Interact);
            }),
            new Act(s =>
            {
                for (var i = 0; i < 14; i++) s.Effect(SceneEffectKind.Confetti, 9.4f + i * 0.55f, 7.4f + i % 4 * 0.6f, 2.6f);
                s.Callout(13f, 9.6f, "BOOM!", "#F5C95B");
                s.Events.Add(SimSoundEvent.BossVictory);
            }),
            new Pause(1.8f),
            new Say(Tessa, "That was forty dollars. You are all wearing forty dollars."),
            new Say(Lou, "It works!"),
            new Walk(Lou) { To = s => s.WayTo(Lou, new(15.8f, 7.6f)) },

            new Say(Nadia, "Now, posts. He only wins if everybody's on their own. So nobody's on their own. {first}, you know us best. Put people where they shine."),
            new Say(Lou, "I shine near the cannon."),
            new Say(Nadia, "No."),
            new Say(Tessa, "No."),
            new Say(Rocco, "...No. Sorry, sir."),
            AskWhere(Danny, NpcId.Danny, "Me first! I'm good anywhere. I'm not, but I'm KEEN anywhere. Where do you want me?"),
            .. Answer(Danny, NpcId.Danny,
                "Lights! I know loads about light! Mostly what happens when there isn't any!",
                "The mirrors? So there'd be, like, nine of me? ...I'll wear the good jumper.",
                "The CANNON? Me? With the actual BUTTON? ...I won't let you down. I might let it OFF."),
            AskWhere(Nadia, NpcId.Nadia, "Me next. I've already written myself down for everything, so you'll have to cross some out."),
            .. Answer(Nadia, NpcId.Nadia,
                "The lights. There are nine switches. I've labelled eleven. It'll be fine.",
                "Good. I signed for those mirrors. I know every single one of them by its wobble.",
                "The cannon is at two o'clock. It's on the schedule. He'd better not be early."),
            AskWhere(Tessa, NpcId.Tessa, "I've got spare keys to everything here. Don't ask. Where am I most valuable?"),
            .. Answer(Tessa, NpcId.Tessa,
                "Fine. But if he breaks one of my bulbs, it's going on his bill.",
                "Telling the real one from the fakes? That's not a post. That's my whole job.",
                "Then nobody's wasting a handful. I'll know the price of every bit that lands on him."),
            new Say(Rocco, "What about me? Is there a gate? I'd be a good gate."),
            new Say(You, "There's a gate."),
            new Say(Rocco, "YES."),
            new Say(Rocco, "Ms. Mercer said she'd do it with me. She said it's a supervised gate. I'm more scared of her than I am of them.") { When = Chose(MercerTruthFlag) },
            new Walk(Rocco, new(9.9f, 13.2f), new(10.6f, 15.0f), FairRounds.RoccoSpot) { Speed = 4.6f, Wait = true },
            new Act(s =>
            {
                s.Actor(Rocco).Facing = Direction.N;
                s.Callout(FairRounds.RoccoSpot.X, FairRounds.RoccoSpot.Y - 1.1f, "ROCCO: THE GATE", "#F6D476");
                SchoolLifeSystems.AddFriendship(s.State, NpcId.Rocco, 10, s.Events);
            }),
            new Say(Lou, "And me? I've got thirty-one years of experience."),
            new Say(Nadia, "You're in the dunk tank."),
            new Say(Lou, "...Is it heated?"),
            new Say(Nadia, "No."),
            new Pause(0.8f),
            new Say(Nadia, "That's it. That's the last thing on the list. ...There's nothing on the list."),
            new Say(You, "Come up on the roof. You can see the whole thing from there.")
        ]);
    }

    /// <summary>7.2: everybody on the roof, one proper talk with whoever the player goes to, and a haiku that got away.</summary>
    private static SceneScript LanternNight()
    {
        (NpcId Id, string Key, ScenePoint At)[] friends =
        [
            (NpcId.Danny, Danny, new(8.4f, 5.4f)), (NpcId.Nadia, Nadia, new(12.4f, 5.6f)), (NpcId.Rocco, Rocco, new(6.0f, 6.8f)), (NpcId.Tessa, Tessa, new(14.4f, 6.8f))
        ];

        void With(NpcId friend, SceneStage s)
        {
            var (_, key, at) = friends.First(f => f.Id == friend);
            var side = at.X > 10f ? -0.95f : 0.95f;
            s.CutTo(ZoneId.Rooftop, new(at.X + side, at.Y + 0.1f), new(10.2f, 7.4f), side > 0f ? Direction.W : Direction.E);
            s.Meet(key);
        }

        SceneBeat[] Talk(NpcId friend, params SceneBeat[] beats) => [.. beats.Select(b => b with { When = NightWith(friend) })];

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.Scene.JustTheCast = true;
                s.SkipTo(21, 0);
                s.State.WorldFlags.Add(LanternStrings.LitFlag);
                s.State.Sidekick.Zone = WillowCreekWorld.OutOfSight.Zone;
                s.CutTo(ZoneId.Rooftop, new(10.2f, 7.0f), new(11.2f, 7.4f), Direction.N);
                foreach (var (_, key, at) in friends) s.Place(key, at.X, at.Y);
                s.Caption("Lantern night", "The roof. Tessa charged nobody for the lanterns. Nobody mentioned it.");
            }),
            new Pause(2.2f),
            new Say(Danny, "I've never had a team before. I was in the photo club, but that was just me and a cupboard."),
            new Say(Tessa, "Nobody has to go in yet. I've paid the landing light to be broken."),
            new Choose(You, "(There's time for one proper talk before bed. Who do I want to go and stand with?)",
                new("Danny, who's counting lanterns.", FairRounds.CompanionFlag(NpcId.Danny)),
                new("Nadia, who's got no list.", FairRounds.CompanionFlag(NpcId.Nadia)),
                new("Rocco, who's hiding a bit of paper.", FairRounds.CompanionFlag(NpcId.Rocco)),
                new("Tessa, who's pretending not to look.", FairRounds.CompanionFlag(NpcId.Tessa))),
            new Act(s => With(FairRounds.CompanionOf(s.State) ?? NpcId.Danny, s)),
            new Pause(0.7f),

            .. Talk(NpcId.Danny,
                new Say(Danny, "Ninety-one. There's one that flickers. I like that one best. It's trying."),
                new Say(Danny, "When this is over, do you just... go? Is that how it works? Somebody rings you up and you're somebody else?"),
                new Say(You, "That's how it's always worked. Nobody's ever minded before."),
                new Say(Danny, "Well, I'd mind. I'd mind LOADS. You should put that in the report."),
                new Say(You, "I used to think I was good at it. Being nobody. Then you saved me a seat, and I had to be somebody by lunchtime."),
                new Say(Danny, "Can I take one of you? Not the dog. Not the new kid. Just... hold still. This is what you look like when you're not working."),
                new Pause(0.8f),
                new Act(s =>
                {
                    s.Effect(SceneEffectKind.Stars, s.Actor(Danny).X, s.Actor(Danny).Y - 1f, 0.8f);
                    s.Callout(s.Actor(Danny).X, s.Actor(Danny).Y - 1.1f, "CLICK", "#FFF6E4");
                }),
                new Say(Danny, "...It's in focus. I didn't even hold my breath.")),

            .. Talk(NpcId.Nadia,
                new Say(Nadia, "I finished the list. I've never finished the list. I keep reaching for my clipboard and it's just an arm."),
                new Say(You, "You told me it goes quiet when you stop."),
                new Say(Nadia, "It does. I hate it. I always think that if I stop holding everything up, I'll find out nobody asked me to."),
                new Say(You, "Listen, though."),
                new Pause(1.8f),
                new Say(Nadia, "...They hum. The lanterns HUM. Have they been doing that the whole time?"),
                new Say(You, "The whole time. And you've not touched one of them for ten minutes, and they're all still up."),
                new Say(Nadia, "Eleven minutes. ...Not that I'm counting. Stay for twelve?")),

            .. Talk(NpcId.Rocco,
                new Say(Rocco, "My mum rang. The car's fixed. She paid for it herself, a bit every week. She said I should've just told her."),
                new Say(Rocco, "I did all that stuff for him so she wouldn't be worried. And she was worried about ME. The whole time. What a waste of a clutch."),
                new Say(You, "You could have said you were scared."),
                new Say(Rocco, "Nobody asks. When you're big, people just think you're the thing that's scary."),
                new Say(You, "I flattened my whole life into a badge so nobody would ask, either. It fits in a pocket. It's very handy. It's a bit lonely."),
                new Say(Rocco, "We should've both just written poems."),
                new Say(You, "...Is that one on the bit of paper?"),
                new Say(Rocco, "It's for everybody. But you can see the crossings-out. I don't show people the crossings-out.")),

            .. Talk(NpcId.Tessa,
                new Say(Tessa, "Cocoa. Take it. It's free."),
                new Say(You, "Free?"),
                new Say(Tessa, "It's a PROMOTION. Don't make a face. Drink it before I find out what it cost me."),
                new Say(Tessa, "Mum's shop had a bell on the door. Every time it rang she'd look up like it was somebody she loved. Even when it was the gas man."),
                new Say(Tessa, "I thought that was bad for business. We'd have customers in there for an HOUR. They bought one lemon."),
                new Say(You, "Did they come back?"),
                new Say(Tessa, "Every day until it closed. ...I charged you for chalk, on your first morning. I keep thinking about it."),
                new Say(You, "It was good chalk."),
                new Say(Tessa, "It was TERRIBLE chalk. That's what I keep thinking about.")),

            new Act(s =>
            {
                var friend = FairRounds.CompanionOf(s.State) ?? NpcId.Danny;
                var actor = s.Actor(FairRounds.KeyOf(friend));
                s.Effect(SceneEffectKind.Heart, actor.X, actor.Y - 1.7f, 2f);
                SchoolLifeSystems.AddFriendship(s.State, friend, 40, s.Events);
                s.Events.Add(SimSoundEvent.QuizCorrect);
            }),
            new Pause(1.2f),

            new Act(s =>
            {
                s.CutTo(ZoneId.Rooftop, new(9.8f, 7.6f), new(8.8f, 7.8f), Direction.N);
                s.Place(Rocco, 10.4f, 5.4f);
                s.Place(Danny, 8.2f, 6.4f, Direction.E);
                s.Place(Nadia, 12.6f, 6.4f, Direction.W);
                s.Place(Tessa, 13.4f, 7.6f, Direction.W);
                s.Caption("Later", "Rocco has unfolded the bit of paper.");
            }),
            new Pause(0.8f),
            new Say(Rocco, "I wrote a new one. It's about all of you. It's meant to be seventeen syllables. It's nineteen. I panicked."),
            new Pause(0.8f),
            new Say(Rocco, "\"I was one big cloud. / Now there are so many of us. / And it isn't raining.\""),
            new Pause(2.4f),
            new Say(Nadia, "...Rocco."),
            new Say(Tessa, "Something's in my eye. It's a lantern. I'm billing the lantern."),
            new Say(Rocco, "You can clap. You clapped last time. I still think about it.") { When = Chose(HaikuClapFlag) },
            new Say(Rocco, "I nearly lost this one as well. But you'd find it. You found the last one, and you never said a word.") { When = Chose(HaikuSlipFlag) },
            new Say(Rocco, "Danny can take a photo of this one. I ASKED him to, this time.") { When = Chose(HaikuPhotoFlag) },
            new Say(You, "Don't cut the two syllables. They're the best ones."),
            new Act(s =>
            {
                foreach (var (_, key, _) in friends) s.Effect(SceneEffectKind.Heart, s.Actor(key).X, s.Actor(key).Y - 1.7f, 2f);
                SchoolLifeSystems.AddFriendship(s.State, NpcId.Rocco, 10, s.Events);
            }),
            new Pause(1f),

            new Act(s =>
            {
                s.SkipTo(22, 5);
                s.Place(Pembrook, 2.4f, 9.6f, Direction.E);
            }),
            new Walk(Pembrook, new(4.6f, 9.0f), new(7.0f, 8.8f)) { Speed = 2.4f, Wait = true },
            new Say(Danny, "It's Mr. Pembrook! It's five past ten! Nobody MOVE! He might be a T. rex!"),
            new Act(s => s.Actor(Pembrook).Facing = Direction.N),
            new Pause(1.2f),
            new Say(Pembrook, "I do not see anybody. It is the lanterns. They are very bright."),
            new Say(Pembrook, "If there WERE somebody, I should tell them there are six cups of tea on the stairs, and that I grew it up here myself."),
            new Say(Pembrook, "And I should tell the one who drank the last cup that this is a better batch.") { When = Chose(TeaDrunkFlag) },
            new Say(Pembrook, "And I should tell the one who only sniffed the last cup that it is quite safe to swallow.") { When = Chose(TeaSniffedFlag) },
            new Say(Pembrook, "And I should tell the one who said no to the last cup that the offer stands.") { When = Chose(TeaRefusedFlag) },
            new Say(Pembrook, "Bed by half past. ...If there were anybody."),
            new Walk(Pembrook, new(4.6f, 9.0f), new(2.4f, 9.8f)) { Speed = 2.6f, Wait = true, Leaves = true },
            new Pause(0.8f),
            new Say(You, "(I've done forty stake-outs. I've never wanted one to go on a bit longer.)"),
            new Act(s =>
            {
                s.CutTo(ZoneId.DormRoom, s.OpenFloor(ZoneId.DormRoom, 8.2f, 6.1f), s.OpenFloor(ZoneId.DormRoom, 7.0f, 7.0f), Direction.S);
                foreach (var (_, key, _) in friends) s.Remove(key);
                RpgSimulation.Sleep(s.State, s.Leader.PlayerId, s.Events);
            })
        ]);
    }

    /// <summary>8.1: a look around in any order, three throws at the janitor, and a tip from the smallest witness in the school.</summary>
    private static SceneScript FairOpens()
    {
        string[] stalls = [Rocco, Nadia, Tessa];

        IEnumerable<SceneBeat> Visit(int number)
        {
            var beats = new List<SceneBeat>
            {
                new TalkTo(number == 0 ? "The fair's open! Have a look around  [{walk}], then [{talk}]" : $"Have a look around  [{{talk}}]  ({number} of 3)", stalls),
                new Act(s => s.Meet(s.Scene.Found!))
            };
            void Add(string key, params SceneBeat[] at) => beats.AddRange(at.Select(b => b with { When = FoundIt(key) }));

            Add(Rocco,
                new Say(Rocco, "You can EAT it. It's a cloud, and you can EAT it."),
                new Say(You, "Shouldn't you be at the gate?"),
                new Say(Rocco, "I'm going. I'm going. I'm getting one for the gate."));
            Add(Nadia,
                new Say(Nadia, "Listen! That's the tuba! It's playing the SAME SONG as everybody else!"),
                new Say(Nadia, "Four hundred people. There's a queue for the queue. I've had to laminate a sign that says \"Sorry\"."),
                new Act(s =>
                {
                    foreach (var key in new[] { Drummer, Trumpeter, TubaPlayer }) s.Effect(SceneEffectKind.Note, s.Actor(key).X, s.Actor(key).Y - 1.3f, 1.4f);
                    s.Events.Add(SimSoundEvent.Interact);
                }),
                new Pause(0.6f));
            Add(Tessa,
                new Say(Tessa, "Three throws! Dunk the janitor! All for charity! ...An actual charity. I checked."),
                new Say(Lou, "Take your time, kid. Nobody has hit that target all morning. I've got a good feeling about--"),
                new KeepTime("Hit the target: tap [{talk}] in the middle", 3, 0.95f, (s, hit) =>
                {
                    s.Callout(13f, 3.4f, hit switch { 1 => "Tink.", 2 => "TONK.", _ => "CLUNK!" }, "#FFF6E4");
                    s.Effect(SceneEffectKind.Stars, 13f, 3.8f, 0.5f);
                    s.Events.Add(SimSoundEvent.EnemyHit);
                }),
                new Say(Lou, "Wait. Wait! You can't! I'm UNDERCOVER--"),
                new Act(s =>
                {
                    for (var i = 0; i < 7; i++) s.Effect(SceneEffectKind.Splash, 11.8f + i * 0.4f, 4.2f + i % 3 * 0.4f, 1.3f);
                    s.Callout(13f, 3.3f, "SPLASH!", "#7EC8E3");
                    s.Actor(Lou).Y += 0.35f;
                    s.Events.Add(SimSoundEvent.GadgetThrow);
                }),
                new Pause(1.4f),
                new Act(s => s.Actor(Lou).Y -= 0.35f),
                new Say(Lou, "...underwater."),
                new Say(Tessa, "Best four dollars I ever took. Here, have your money back. I'd have paid YOU."));
            beats.Add(new Act(s => s.Scene.Met.Add(s.Scene.Found!)));
            return beats;
        }

        return new SceneScript(MusicTrack.ClassroomStudy, SceneId.VipersShow,
        [
            new Act(s =>
            {
                s.Scene.JustTheCast = true;
                s.SkipTo(10, 0);
                s.State.Sidekick.Zone = WillowCreekWorld.OutOfSight.Zone;
                s.CutTo(ZoneId.SchoolFairMaze, new(12.8f, 14.8f), new(13.8f, 15.2f), Direction.N);
                foreach (var (row, at, facing) in FairCrowd) PlaceVisitor(s, row, at.X, at.Y, facing);
                s.Place(Drummer, 19.6f, 8.2f);
                s.Place(Trumpeter, 20.8f, 8.2f);
                s.Place(TubaPlayer, 22.0f, 8.4f);
                s.Place(Nadia, 20.6f, 9.8f, Direction.N);
                s.Place(Rocco, 4.0f, 6.2f, Direction.N);
                s.Place(Tessa, 14.9f, 5.8f, Direction.S);
                s.Place(Lou, 12.9f, 4.2f).InTheWay = false;
                s.Place(Danny, 7.6f, 8.6f, Direction.E);
                for (var i = 0; i < 9; i++) s.Effect(SceneEffectKind.Confetti, 9.2f + i * 0.9f, 9.5f + i % 3 * 0.8f, 3f);
                s.Caption("The Autumn School Fair", "Sunny. Slightly sticky.");
            }),
            new Pause(1.4f),
            new Say(Danny, "It's OPEN! There are people! Real ones! I've taken ninety photos, and one of them's not even my thumb!"),
            new Say(You, "Has anybody seen Viper?"),
            new Say(Danny, "Not yet. Nadia says look normal. I'm looking SO normal."),
            .. Visit(0),
            .. Visit(1),
            .. Visit(2),

            new Act(s =>
            {
                var at = s.OpenFloor(ZoneId.SchoolFairMaze, s.Leader.WorldX + (s.Leader.WorldX > 13f ? -3.4f : 3.4f), s.Leader.WorldY + 0.4f);
                s.Place(FirstYear, at.X, at.Y);
                s.Callout(at.X, at.Y - 0.9f, "Excuse me!", "#FFF6E4");
            }),
            new Act(s =>
            {
                var pip = s.Actor(FirstYear);
                var side = pip.X > s.Leader.WorldX ? 1.1f : -1.1f;
                var to = s.OpenFloor(ZoneId.SchoolFairMaze, s.Leader.WorldX + side, s.Leader.WorldY + 0.1f);
                (pip.Path, pip.Speed) = ([to], 4.4f);
            }),
            new Walk(FirstYear) { Wait = true },
            new Act(s => s.Meet(FirstYear)),
            new Say(FirstYear, "It's me. You got my cookies back."),
            new Say(You, "Pip! Are you having a nice time?"),
            new Say(FirstYear, "Yes, thank you. There's a man in the mirrors with a gold star in his pocket. Is that a thing you'd want to know?"),
            new Pause(0.9f),
            new Say(You, "...Yes, Pip. That is very much a thing I'd want to know."),
            new Say(FirstYear, "He said, was there anything I needed? He had a balloon. I said no thank you. If somebody gives you a balloon, you should know what it's for."),
            new Say(FirstYear, "He didn't mind me looking. People mostly don't see me. So I see everything."),
            new Say(You, "I see you, Pip. That was a very brave no thank you."),
            new Act(s =>
            {
                s.Effect(SceneEffectKind.Heart, s.Actor(FirstYear).X, s.Actor(FirstYear).Y - 1.4f, 2f);
                s.Events.Add(SimSoundEvent.ClueFound);
            }),
            new Say(FirstYear, "...Can I have a go on the janitor now?")
        ]);
    }

    /// <summary>8.2: Viper has an audience, and then he has everybody he was ever nice to.</summary>
    private static SceneScript VipersShow() => new(MusicTrack.ClassroomStudy, null,
    [
        new Act(s =>
        {
            s.Scene.JustTheCast = true;
            s.State.Sidekick.Zone = WillowCreekWorld.OutOfSight.Zone;
            s.CutTo(ZoneId.SchoolFairMaze, new(13.0f, 10.0f), new(14.0f, 10.4f), Direction.N);
            s.Place(Viper, 12.8f, 7.4f);
            s.Place(Lou, 12.9f, 4.2f).InTheWay = false;
            foreach (var (row, at, facing) in FairCrowd.Take(6)) PlaceVisitor(s, row, at.X, at.Y, facing);
            PlaceVisitor(s, 1, 9.8f, 9.2f, Direction.E);
            PlaceVisitor(s, 0, 16.4f, 9.4f, Direction.W);
            foreach (var friend in new[] { NpcId.Danny, NpcId.Nadia, NpcId.Tessa })
            {
                var spot = FairRounds.SpotOf(s.State, friend);
                s.Place(FairRounds.KeyOf(friend), spot.X, spot.Y, FairRounds.FacingAt(FairRounds.PostOf(s.State, friend)));
            }
            s.Place(Rocco, FairRounds.RoccoSpot.X, FairRounds.RoccoSpot.Y, Direction.N);
            if (Chose(MercerTruthFlag)(s.State)) s.Place(Mercer, FairRounds.MercerSpot.X, FairRounds.MercerSpot.Y, Direction.N);
            s.Effect(SceneEffectKind.RedChalk, 12.8f, 7.2f, 1.4f);
            s.Caption("The Amazing Victor", "He isn't on the schedule.");
        }),
        new Pause(1f),
        new Say(Viper, "Thank you! Thank you all for coming! Is everybody comfortable? Can everybody see? Would anybody like my chair?"),
        new Say(Viper, "For my next trick, a small gold star is going to disappear. And then, in a very real sense, so am I."),
        new Say(You, "Police! Nobody move! ...Sorry. I've not got to say that for ages."),
        new Say(Partner, "I'm police as well! There are two of us! We should have practised this!") { When = InCoop },
        new Act(s =>
        {
            foreach (var actor in s.Scene.Actors.Where(a => a.Look.Sheet == CastSheet.School)) s.Effect(SceneEffectKind.Alert, actor.X, actor.Y - 1.4f, 1f);
            s.Events.Add(SimSoundEvent.SuspicionUp);
        }),
        new Say(Viper, "Detective! I did wonder. You were a very good dog, by the way. I meant to say so at the time."),
        new Say(Viper, "But who's going to stop me? Everybody here owes me a favour. I've got it all written down."),
        new Say(Danny, "You haven't got the book any more! We've GOT the book! And you held a door for me! I'd have held one for YOU! For NOTHING!"),
        new Say(Tessa, "I've added up what you owe. I've done it in red. You like red."),
        new Say(Nadia, "And you are in somebody else's TWO O'CLOCK SLOT!"),
        new Say(Viper, "I was NICE to every one of you!"),
        new Say(Rocco, "You were nice AT us."),
        new Say(Mercer, "Victor Crane. You owe me eleven essays and one stolen badge. You may start with the badge.") { When = Chose(MercerTruthFlag) },
        new Pause(1f),
        new Say(Viper, "...I see. My old crew have all gone off to find themselves, too. So I've had to hire some new people. They started this week."),
        new Act(s =>
        {
            s.Place(LookOut, 8.6f, 9.2f, Direction.E);
            s.Place(Runner, 17.4f, 9.2f, Direction.W);
            s.Effect(SceneEffectKind.RedChalk, 8.6f, 9.0f, 1.2f);
            s.Effect(SceneEffectKind.RedChalk, 17.4f, 9.0f, 1.2f);
        }),
        new Say(LookOut, "Is this the job? Nobody told me what the job was."),
        new Say(Nadia, "Everybody else, to the tombola, please! In an ORDERLY LINE!"),
        new Act(s =>
        {
            foreach (var (row, way) in WaysOut)
            {
                s.Send(VisitorKey(row), 7f, way);
                s.Actor(VisitorKey(row)).Leaving = true;
            }
        }),
        new Pause(2.6f),
        new Say(Viper, "Such a shame. I'd have given you the star, you know. If you'd only asked me for something."),
        new Act(s => CombatSystem.StartEncounter(s.State, CombatEncounterId.SchoolFairFinale, s.Leader.PlayerId, s.Events))
    ]);

    /// <summary>8.3: the badge goes back, everyone says goodbye in their own way, and nobody actually leaves.</summary>
    private static SceneScript Goodbyes()
    {
        string[] friends = [Danny, Nadia, Rocco, Tessa];

        IEnumerable<SceneBeat> SayGoodbye(int number)
        {
            var beats = new List<SceneBeat>
            {
                new TalkTo(number == 0 ? "Say goodbye to everyone, in any order  [{walk}], then [{talk}]" : $"Say goodbye  [{{talk}}]  ({number} of 4)", friends),
                new Act(s => s.Meet(s.Scene.Found!))
            };
            void Add(string key, params SceneBeat[] at) => beats.AddRange(at.Select(b =>
            {
                var also = b.When;
                return b with { When = state => FoundIt(key)(state) && (also == null || also(state)) };
            }));

            Add(Danny,
                new Say(Danny, "I'm not crying. I've got a very weepy lens."),
                new Say(Danny, "I got the one from the roof developed. It's still in focus. I keep checking.") { When = NightWith(NpcId.Danny) },
                new Say(Danny, "Remember the sandwich? Half each? I'm going to keep doing them in halves. In case.") { When = state => !NightWith(NpcId.Danny)(state) },
                new Say(Danny, "Write to us. In your own handwriting this time."),
                new Say(You, "You were never my sidekick, you know. That was just what it said on the form."),
                new Say(Danny, "...What was I?"),
                new Say(You, "My partner."),
                new Say(Danny, "Right. NOW I'm crying."));
            Add(Nadia,
                new Say(Nadia, "I made you a list. \"Things To Remember.\" It's got one thing on it."),
                new Say(You, "\"Sit down sometimes.\""),
                new Say(Nadia, "I did it last night. For twelve minutes. Nothing fell down.") { When = NightWith(NpcId.Nadia) },
                new Say(Nadia, "I'm told it works. I haven't tested it. It's on MY list for Tuesday.") { When = state => !NightWith(NpcId.Nadia)(state) },
                new Say(Nadia, "And here's your welcome form. You can fill it in properly now. I brought the nice pen."));
            Add(Rocco,
                new Say(Rocco, "I wrote you one. It's only short. I've been editing."),
                new Say(Rocco, "\"Bye.\""),
                new Pause(0.9f),
                new Say(You, "Rocco. That's one syllable."),
                new Say(Rocco, "I know. I had seventeen, and that was the one that was true."),
                new Say(Rocco, "Thanks for clapping. Nobody'd ever clapped. I didn't know where to put my hands.") { When = Chose(HaikuClapFlag) },
                new Say(Rocco, "Thanks for giving me the paper back, and not telling anyone. I'd have told everyone, if it was me.") { When = Chose(HaikuSlipFlag) },
                new Say(Rocco, "I'm glad you've got the photo of the first one. I want you to have the bad spelling.") { When = Chose(HaikuPhotoFlag) },
                new Say(Rocco, "And if anybody's ever horrible to you, tell them you've got a brother. Legally.") { When = NightWith(NpcId.Rocco) });
            Add(Tessa,
                new Say(Tessa, "Here. A lantern. One of the good ones."),
                new Say(You, "How much?"),
                new Say(Tessa, "Nothing."),
                new Pause(0.8f),
                new Say(You, "What's the catch?"),
                new Say(Tessa, "There isn't one. It's horrible. I feel like I'm falling."),
                new Say(Tessa, "And we're square about the other thing. You thought it was me. I'd have thought it was me.") { When = Chose(SuspectTessaFlag) },
                new Say(Tessa, "If I ever get a shop, it's having a bell. You'd better make it ring.") { When = NightWith(NpcId.Tessa) },
                new Act(s => AddKeepsake(s.State, "paper_lantern", "Paper Lantern", "From Tessa. It was free. She would like that never to be mentioned.")));
            beats.Add(new Act(s =>
            {
                var actor = s.Actor(s.Scene.Found!);
                s.Effect(SceneEffectKind.Heart, actor.X, actor.Y - 1.7f, 2f);
                s.Scene.Met.Add(actor.Key);
                SchoolLifeSystems.AddFriendship(s.State, actor.Npc!.Value, 15, s.Events);
            }));
            return beats;
        }

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.Scene.JustTheCast = true;
                s.State.Callouts.Clear();
                s.State.Sidekick.Zone = WillowCreekWorld.OutOfSight.Zone;
                s.CutTo(ZoneId.SchoolFairMaze, new(12.6f, 9.2f), new(13.8f, 9.4f), Direction.N);
                s.Place(Viper, 12.8f, 7.6f);
                s.Place(Danny, 10.8f, 8.4f, Direction.E);
                s.Place(Nadia, 15.0f, 8.2f, Direction.W);
                s.Place(Tessa, 15.8f, 9.6f, Direction.W);
                s.Place(Rocco, 10.4f, 9.8f, Direction.E);
                s.Place(Lou, 14.6f, 6.4f, Direction.W);
                for (var i = 0; i < 10; i++) s.Effect(SceneEffectKind.Confetti, 9f + i * 0.9f, 7f + i % 4 * 0.8f, 3f);
            }),
            new Pause(1.2f),
            new Say(Viper, "But I was so NICE. I did everybody a favour."),
            new Say(You, "You did, Victor. And they've all just done me one, and I never even had to write it down."),
            new Say(Viper, "...How do you get them to do that?"),
            new Say(Rocco, "You just ask. It's really embarrassing. It takes about a second."),
            new Say(Nadia, "Here's an orange. It's free. That's what free means."),
            new Act(s =>
            {
                s.MarkPicture(PoliceBadgeKey, SetPiece.PoliceBadge, 12.7f, 8.5f);
                s.Effect(SceneEffectKind.Stars, 12.7f, 8.4f, 1.4f);
                s.Events.Add(SimSoundEvent.ClueFound);
            }),
            new Pause(1f),
            new Say(Lou, "Thirty-one years, and I've never seen it without glass in front of it. It's smaller than I thought. ...Don't tell the Chief I said that."),

            new Act(s =>
            {
                s.SkipTo(18, 30);
                s.Remove(Viper);
                s.Remove(PoliceBadgeKey);
                s.CutTo(ZoneId.SchoolGate, new(12.4f, 13.9f), new(13.4f, 14.0f), Direction.N);
                s.Place(Danny, 9.7f, 12.9f);
                s.Place(Nadia, 11.1f, 12.7f);
                s.Place(Rocco, 13.8f, 12.7f);
                s.Place(Tessa, 15.2f, 12.9f);
                s.Place(Lou, 12.5f, 12f);
                s.Place(Mercer, 10.8f, 11.9f);
                s.Place(Pembrook, 14.2f, 11.9f);
                s.Place(Trunk, 8.4f, 13.7f);
                s.MarkPicture("badge_case", SetPiece.FullCase, 16.7f, 13.6f);
                s.Caption("That evening", "The front gate. One badge, slightly chalky.");
            }),
            new Pause(1.2f),
            new Say(Lou, "There. Back in its case, with the lid shut. And that's my job done. And yours, kid."),
            new Act(s => s.State.Inventory.RemoveAll(i => i.ItemId == "mayors_star_badge")),
            new Say(You, "I packed. It didn't take long. I came with one trunk and somebody else's name."),
            .. SayGoodbye(0),
            .. SayGoodbye(1),
            .. SayGoodbye(2),
            .. SayGoodbye(3),

            new Act(s => s.Meet(Mercer)),
            new Say(Mercer, "You told me the truth when it would have been easier not to. I have given you an A. It is in pen.") { When = Chose(MercerTruthFlag) },
            new Say(Mercer, "I never did find out what you were. I do have a theory. I marked it myself. It got a B plus.") { When = state => !Chose(MercerTruthFlag)(state) },
            new Say(Mercer, "Either way, I am very proud of you. Mind your commas."),
            new Act(s => s.Meet(Pembrook)),
            new Say(Pembrook, "Lights out is at ten. I shall be leaving the one on your landing on. I am always forgetting that one."),
            new Act(s => s.Meet(Lou)),
            new Say(Lou, "I've trained forty rookies. They all learned how to go under. You're the first one who came up again with more people than you went in with."),
            new Say(Lou, "Dot would've liked this lot. She'd have thrown every one of them across a room."),
            new Pause(0.8f),

            new Say(Danny, "WAIT! Photo! Everybody in! I've set the timer! I've got ten seconds! I think I've got ten seconds!"),
            new Act(s => s.Place(FirstYear, 16.0f, 13.9f, Direction.W)),
            new Say(FirstYear, "Can I be in it? I'm quite small. I'd go at the front."),
            new Walk(Danny, new ScenePoint(11.2f, 13.9f)) { Speed = 6f, Wait = true },
            new Act(s =>
            {
                s.Actor(Danny).Facing = Direction.S;
                foreach (var player in s.Players) player.Facing = Direction.S;
                foreach (var actor in s.Scene.Actors) actor.Facing = Direction.S;
                s.Callout(12.4f, 11.4f, "CLICK!", "#FFF6E4");
                s.Effect(SceneEffectKind.Stars, 12.4f, 12f, 0.8f);
                s.Events.Add(SimSoundEvent.Interact);
            }),
            new Pause(0.7f),
            new Act(s =>
            {
                s.Scene.Photo = ScenePhoto.Group;
                AddKeepsake(s.State, "group_photo", "The Group Photo", "Everybody at the front gate. Everybody in focus. Danny has signed the back.");
                s.Events.Add(SimSoundEvent.MilestoneComplete);
            }),
            new Pause(2.4f),
            new Say(Danny, "...It's in focus. Everybody's in it, and EVERYBODY'S IN FOCUS."),
            new Say(You, "(I've been in a lot of files. This is the first photo I've ever been in on purpose.)"),
            new Act(s => s.Scene.Photo = ScenePhoto.None),
            new Pause(0.6f),

            new Act(s =>
            {
                s.Scene.Backdrop = SceneBackdrop.VideoCall;
                s.Caption("One more thing", "Incoming call: Chief Vance");
                s.Events.Add(SimSoundEvent.Interact);
            }),
            new Say(Vance, "Is that my badge? Why is there confetti on my badge?"),
            new Say(You, "It's evidence, Chief."),
            new Say(Vance, "You lost it dressed as a dog. You got it back dressed as yourself. I am putting that in the file. In pen."),
            new Say(Vance, "Now. Your fees at that school are paid until the end of term, and I do not waste public money. So you will be finishing the term."),
            new Say(You, "...I'm staying?"),
            new Say(Vance, "That is an order. Join a club. Eat a vegetable. And {first}? One more thing, for afterwards."),
            new Pause(0.8f),
            new Choose(Vance, "How do you feel about boats?",
                new("\"I get seasick, Chief.\"", BoatsSickFlag),
                new("\"Would there be a hat?\"", BoatsHatFlag),
                new("\"Would I be the mascot again?\"", BoatsMascotFlag)),
            new Say(Vance, "Good. So does the suspect.") { When = Chose(BoatsSickFlag) },
            new Say(Vance, "There is a hat. Lou has already bought one. I have asked him to stop sending me pictures of it.") { When = Chose(BoatsHatFlag) },
            new Say(Vance, "...There is a lobster. I was hoping you would not ask.") { When = Chose(BoatsMascotFlag) },
            new Act(s => s.Scene.Backdrop = SceneBackdrop.World),
            new Pause(0.8f),
            new Act(s =>
            {
                foreach (var key in friends) s.Actor(key).Facing = ActorMotion.FacingFor(s.Leader.WorldX - s.Actor(key).X, s.Leader.WorldY - s.Actor(key).Y);
                s.Leader.Facing = Direction.N;
            }),
            new Say(You, "So. Um. I'll... see you all at breakfast?"),
            new Pause(1.2f),
            new Say(Rocco, "I said GOODBYE to you. I said it in ONE SYLLABLE."),
            new Act(s =>
            {
                foreach (var key in friends) s.Effect(SceneEffectKind.Heart, s.Actor(key).X, s.Actor(key).Y - 1.7f, 2.4f);
                s.Events.Add(SimSoundEvent.BossVictory);
            }),
            new Say(Danny, "I'll save you a seat."),
            new Act(s =>
            {
                var (x, y) = WillowCreekWorld.FairArchFront;
                s.CutTo(ZoneId.Courtyard, new(x, y), new(x + 1f, y), Direction.S);
                s.State.Act1Victory = SchoolFairMaze.BuildVictorySummary(s.State, s.State.Combat);
                if (s.State.Mode != MultiplayerMode.Solo) return;
                s.State.Sidekick.Following = s.State.Sidekick.Recruited;
                (s.State.Sidekick.Zone, s.State.Sidekick.WorldX, s.State.Sidekick.WorldY) = (ZoneId.Courtyard, x - 1.1f, y);
            })
        ]);
    }

    private const string PoliceBadgeKey = "star_badge";

    private static void AddKeepsake(GameState state, string id, string label, string description)
    {
        if (state.Inventory.All(i => i.ItemId != id)) state.Inventory.Add(new InventoryStack { ItemId = id, Label = label, Description = description });
    }
}
