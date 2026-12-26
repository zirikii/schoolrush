using static SchoolRush.Core.SceneCast;

namespace SchoolRush.Core;

/// <summary>Chapter 6: Danny finds the badge, a term exam beside an empty chair, and a full bench.</summary>
public static partial class SceneLibrary
{
    private const string RealJobFlag = "real_job";
    private const string RealProtectFlag = "real_protect";
    private const string RealFriendFlag = "real_friend";

    /// <summary>6.1: Danny is looking for a plaster in the trunk. He leaves whatever the leader says.</summary>
    private static SceneScript DannyFindsTheBadge()
    {
        const string wallet = "wallet";
        bool NothingToQuote(GameState state) => !Chose(HeatOwnedFlag)(state) && !Chose(HeatQuietFlag)(state) && !Chose(HeatDistractedFlag)(state);

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.SkipTo(21, 0);
                s.Scene.JustTheCast = true;
                s.CutTo(ZoneId.DormRoom, s.OpenFloor(ZoneId.DormRoom, 7.6f, 6.0f), s.OpenFloor(ZoneId.DormRoom, 8.4f, 6.9f), Direction.W);
                var trunk = PropLayout.For(WillowCreekWorld.GetZone(ZoneId.DormRoom), s.State).First(p => p.Kind == PropKind.SecretStash);
                var beside = s.OpenFloor(ZoneId.DormRoom, trunk.CenterX + 1.6f, trunk.CenterY + 0.6f);
                s.Place(Danny, beside.X, beside.Y, Direction.E);
                s.Caption("That evening", "Dorm Room 204. One elbow, no plasters yet.");
            }),
            new Say(You, "How's the elbow?"),
            new Say(Danny, "Heroic. Where do you keep your plasters?"),
            new Say(You, "In the trunk. Under the socks."),
            new Act(s =>
            {
                s.Actor(Danny).Facing = Direction.W;
                s.Callout(s.Actor(Danny).X, s.Actor(Danny).Y - 1f, "rummage rummage", "#F6D476");
            }),
            new Pause(1f),
            new Say(Danny, "Socks. Socks. A walkie-talkie. More socks. You've got a MAGNIFYING glass? That's so cool."),
            new Say(You, "(The trunk. The socks. What did I put UNDER the socks?)"),
            new Say(You, "Danny, wait. Don't..."),
            new Act(s =>
            {
                var danny = s.Actor(Danny);
                s.Place(wallet, "", LookOf(SetPiece.PoliceBadge), (danny.X + s.Leader.WorldX) / 2f, danny.Y + 0.5f).InTheWay = false;
                s.Callout(danny.X + 0.6f, danny.Y - 0.6f, "clink", "#FFF6E4");
                s.Events.Add(SimSoundEvent.Interact);
            }),
            new Pause(1.8f),
            new Say(Danny, "\"Metro Police. Detective.\" ...It's got your photo in it.") { When = Alone },
            new Say(Danny, "\"Metro Police. Detective.\" ...There are two of them. There's one each.") { When = InCoop },
            new Act(s => s.Meet(Danny)),
            new Say(Danny, "It's for Drama Club. Right? Tell me it's for Drama Club."),
            new Pause(1.2f),
            new Say(You, "...It isn't for Drama Club."),
            new Pause(1.6f),
            new Say(Danny, "You stood up in that hallway and told Ms. Mercer the truth. I thought, wow. Here's somebody who doesn't lie.") { When = Chose(HeatOwnedFlag) },
            new Say(Danny, "I did a detention for you. You didn't say a word. I told everybody you were just shy.") { When = Chose(HeatQuietFlag) },
            new Say(Danny, "\"Does anyone else smell smoke?\" I thought that was the best thing anybody had ever done for me. I didn't know you did it for a living.") { When = Chose(HeatDistractedFlag) },
            new Say(Danny, "I told a teacher that note was mine. I'd known you for one morning.") { When = NothingToQuote },
            new Say(Danny, "I showed you all my photos. I showed you the THUMB."),
            new Choose(Danny, "I took the heat for you. Was any of it real?",
                new("\"I was doing my job.\"", RealJobFlag),
                new("\"I was protecting you.\"", RealProtectFlag),
                new("\"You are my friend. Always.\"", RealFriendFlag)),
            new Say(Danny, "Your job. Right. ...You're really good at it.") { When = Chose(RealJobFlag) },
            new Say(Danny, "From what? From knowing you? You could have let me pick.") { When = Chose(RealProtectFlag) },
            new Say(Danny, "You don't get to say that one. Not while I'm holding this.") { When = Chose(RealFriendFlag) },
            new Say(Partner, "We talked about telling you, Danny. Every single night. We just never did it.") { When = InCoop },
            new Pause(1f),
            new Say(Danny, "Is {first} even your name?"),
            new Say(You, "It's what my friends call me."),
            new Pause(1.4f),
            new Say(Danny, "...I've got to go. I've got a thing."),
            new Walk(Danny, new(8.6f, 7.4f), new(11.6f, 6.4f), new(14.2f, 5.9f)) { Speed = 2.4f, Wait = true, Leaves = true },
            new Pause(1.6f),
            new Say(You, "(He put the socks back. He folded them.)"),
            new Say(LouRadio, "Kid? The pelican is... Kid? You there?"),
            new Say(You, "Not tonight, Lou."),
            new Pause(0.8f),
            new Say(LouRadio, "...Okay, kid. I'll keep the radio on."),
            new Act(s =>
            {
                s.Remove(wallet);
                s.State.Sidekick.Following = false;
                s.CutTo(ZoneId.DormRoom, s.OpenFloor(ZoneId.DormRoom, 8.2f, 6.1f), s.OpenFloor(ZoneId.DormRoom, 7.0f, 7.0f), Direction.S);
                RpgSimulation.Sleep(s.State, s.Leader.PlayerId, s.Events);
            })
        ]) { Hushed = true };
    }

    /// <summary>6.2, the exam: three questions beside an empty chair, and Ms. Mercer knows where he is.</summary>
    private static SceneScript EmptySeat()
    {
        const string forty = "term_bus_forty", sixty = "term_bus_sixty", ninety = "term_bus_ninety";
        const string photo = "term_source_photo", horatio = "term_horatio";
        string[] right = [sixty, photo, horatio];
        Func<GameState, bool> Scored(int from, int to) => state => right.Count(state.WorldFlags.Contains) is var score && score >= from && score <= to;

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.SkipTo(8, 30);
                var (leader, partner) = WillowCreekWorld.PlayerSeats;
                s.CutTo(ZoneId.ClassroomsHallway, leader, partner, Direction.N);
                s.Scene.PlayersSeated = true;
                s.Place(Mercer, 6.0f, 3.6f, Direction.S);
                s.Caption("The term exam", "Homeroom 2B. One of the chairs is empty.");
            }),
            new Say(Mercer, "Term exam. Three questions. You have longer than you think, and less than you would like."),
            new Say(Mercer, "Mr. Okafor? ...Mr. Okafor?"),
            new Pause(1.4f),
            new Say(You, "(He never misses anything. He says he'd worry too much about what he'd missed.)"),
            new Say(Mercer, "...You may begin."),
            new Choose(Mercer, "Question one. A bus leaves at nine, at 40 km an hour. How far has it gone by half past ten?",
                new("A: 40 km", forty),
                new("B: 60 km", sixty),
                new("C: 90 km", ninety)),
            new Say(You, "(That's only an hour's worth. What did it do after that? Wait for somebody?)") { When = Chose(forty) },
            new Say(You, "(Sixty. Nobody whispered it to me this time.)") { When = Chose(sixty) },
            new Say(You, "(Ninety was the train. He whispered me the train. This is a bus.)") { When = Chose(ninety) },
            new Choose(Mercer, "Question two. Which of these is the best evidence of what really happened on a day?",
                new("A: A photograph taken on the day", photo),
                new("B: A book written years later", "term_source_book"),
                new("C: What everybody says happened", "term_source_rumour")),
            new Say(You, "(A photograph. Four hundred of them. Three in focus.)"),
            new Choose(Mercer, "Question three. Nearly everybody lies to Hamlet. Who never does?",
                new("A: The King", "term_king"),
                new("B: Polonius, behind the curtain", "term_polonius"),
                new("C: His friend Horatio", horatio)),
            new Say(You, "(Horatio. He never does anything clever. He just tells the truth, and he stays.)"),
            new Say(Mercer, "Pencils down."),
            new Act(s => MarkTermExam(s, right.Count(s.State.WorldFlags.Contains))),
            new Say(Mercer, "Three out of three. And all your own work. There was nobody to copy from.") { When = Scored(3, 3) },
            new Say(Mercer, "Not your best. I believe your mind was one seat to the right.") { When = Scored(1, 2) },
            new Say(Mercer, "None out of three. I shall mark it again when you have had some sleep.") { When = Scored(0, 0) },
            new Pause(1f),
            new Say(Mercer, "He found out, then. ...Go after him. That was not a suggestion, Detective.") { When = Chose(MercerTruthFlag) },
            new Say(Mercer, "I don't know what you told him. But I would not tell him about the crime shows. He deserves better.") { When = Chose(MercerLieFlag) },
            new Say(Mercer, "You asked me for a week. I think Mr. Okafor would settle for five minutes.") { When = Chose(MercerWeekFlag) },
            new Say(Mercer, "He is on the bleachers. He is pretending to photograph a tree."),
            new Act(s =>
            {
                s.Scene.PlayersSeated = false;
                s.CutTo(ZoneId.ClassroomsHallway, new(7.0f, 9.6f), new(6.2f, 9.6f), Direction.S);
            })
        ]) { Hushed = true };
    }

    /// <summary>The term exam goes on the record like any other, and like any other it never ends the case.</summary>
    private static void MarkTermExam(SceneStage stage, int right)
    {
        var (state, life) = (stage.State, stage.State.SchoolLife);
        AcademicRecordSystem.RecordPaper(state, ExamKind.TermExam, SchoolLifeSystems.GradeFor(right));
        (life.LastGrade, life.ClassAttendedToday) = (SchoolLifeSystems.GradeFor(right), true);
        if (right >= 2)
        {
            life.TermExamsPassed++;
            state.ExamsPassed++;
        }
        else life.TermExamsFailed++;
        SkillSystem.AwardXp(state, SkillId.Academics, 12 + 6 * right, stage.Events);
    }

    /// <summary>6.2, the bleachers: the truth, all of it, to everybody. They stay.</summary>
    private static SceneScript FullBench()
    {
        const string ground = "bench_ground", wait = "bench_wait", sandwich = "bench_sandwich";
        (string Key, NpcId Id, ScenePoint From, ScenePoint To)[] friends =
        [
            (Nadia, NpcId.Nadia, new(12.6f, 9.6f), new(9.5f, 11.5f)),
            (Tessa, NpcId.Tessa, new(5.4f, 9.6f), new(5.4f, 12.6f)),
            (Rocco, NpcId.Rocco, new(14.0f, 10.4f), new(11.8f, 12.4f))
        ];

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.Scene.JustTheCast = true;
                s.CutTo(ZoneId.Courtyard, new(8.7f, 13.0f), new(8.0f, 14.0f), Direction.W);
                s.Place(Danny, 7.1f, 12.9f);
                s.Caption("An empty seat", "The bleachers. The lens cap is still on.");
            }),
            new Pause(0.8f),
            new Say(Danny, "That seat's taken."),
            new Choose(Danny, "...By my bag. It's sitting there.",
                new("Sit on the ground instead.", ground),
                new("\"I can wait.\"", wait),
                new("\"I brought half a sandwich.\"", sandwich)),
            new Say(Danny, "...The ground's wet. You know the ground's wet.") { When = Chose(ground) },
            new Say(Danny, "It's a bag. It hasn't got anywhere to be.") { When = Chose(wait) },
            new Say(Danny, "Is it cut diagonally? ...It IS. That's not fair.") { When = Chose(sandwich) },
            new Say(You, "I'm sorry, Danny. I should have told you. I kept saying I'd do it tomorrow."),
            new Say(Danny, "You said it was your job.") { When = Chose(RealJobFlag) },
            new Say(You, "It was. For about a day. Then somebody cut a sandwich in half for me.") { When = Chose(RealJobFlag) },
            new Say(Danny, "You said you were protecting me.") { When = Chose(RealProtectFlag) },
            new Say(You, "I was protecting me. I didn't want you to look at me the way you did last night.") { When = Chose(RealProtectFlag) },
            new Say(Danny, "You said I was your friend. And I was so cross, because I believed you.") { When = Chose(RealFriendFlag) },
            new Say(You, "Good. It's the truest thing I've said since I got here.") { When = Chose(RealFriendFlag) },
            new Say(Danny, "So which bits were real? I want a list. Nadia says lists help."),
            new Say(You, "The band. The roof. The photo of the dog. ...You. I've got a whole wall of closed cases at home, and nobody to eat lunch with."),
            new Pause(1.4f),
            new Say(Danny, "...Okay."),
            new Say(Danny, "I'm still a bit angry. I'm going to be angry until about teatime. But I can be angry and help."),
            new Act(s =>
            {
                s.Meet(Danny);
                s.Effect(SceneEffectKind.Heart, s.Actor(Danny).X, s.Actor(Danny).Y - 1.7f, 1.8f);
            }),
            new Pause(0.8f),

            new Act(s =>
            {
                foreach (var (key, _, from, _) in friends) s.Place(key, from.X, from.Y);
                s.Callout(12.6f, 8.8f, "ACHOO!", "#F6D476");
                s.Events.Add(SimSoundEvent.Interact);
            }),
            new Say(Nadia, "...Hay fever! Sorry! We weren't listening!"),
            new Say(Rocco, "I was listening. I'm crying. It's fine."),
            .. friends.Select(f => new Walk(f.Key, f.To) { Speed = 3.6f, Wait = f.Key == Rocco }),
            new Act(s =>
            {
                s.Actor(Nadia).Facing = Direction.S;
                s.Actor(Tessa).Facing = Direction.E;
                s.Actor(Rocco).Facing = Direction.W;
                s.Leader.Facing = Direction.N;
            }),
            new Say(You, "Then you should all hear it. I'm a police officer. I came here to find the badge. I'm the one who lost it. I was the dog."),
            new Say(Partner, "I was the other dog.") { When = InCoop },
            new Pause(1.2f),
            new Say(Danny, "...You're MY WALLPAPER?"),
            new Say(Tessa, "I knew on day one. Nobody pays full price."),
            new Say(Tessa, "You knew I was innocent, too. You just took a while about it.") { When = Chose(SuspectTessaFlag) },
            new Say(Nadia, "So you lied on the welcome form. ...I'm going to need you to fill it in again. I'll get you a nice pen."),
            new Say(Rocco, "I didn't know. I just thought you were really weird. Are you going to arrest me? About the cookies?"),
            new Say(You, "I'm letting you off with a haiku."),
            new Act(s => s.Place(Lou, 12.6f, 6.4f)),
            new Walk(Lou, new ScenePoint(11.4f, 9.9f)) { Speed = 5f, Wait = true },
            new Say(Lou, "The pelican has been compromised! I repeat, the... oh. Hello, everybody."),
            new Say(Nadia, "The JANITOR?"),
            new Say(Lou, "Thirty-one years on the force, miss. But I'm very proud of that floor."),
            new Pause(0.8f),
            new Say(You, "Viper's going to sell the badge at the fair. You can all walk away. I mean it. It isn't your job."),
            new Say(Nadia, "It's my FAIR."),
            new Say(Tessa, "He used my shop."),
            new Say(Rocco, "He used my mum's car."),
            new Say(Danny, "He held a door for me. I'm never getting over it."),
            new Act(s => s.Meet(Danny)),
            new Say(Danny, "So. What's the plan, Detective?"),
            new Act(s =>
            {
                s.Effect(SceneEffectKind.Heart, s.Actor(Danny).X, s.Actor(Danny).Y - 1.7f, 2f);
                SchoolLifeSystems.AddFriendship(s.State, NpcId.Danny, 30, s.Events);
                foreach (var (key, id, _, _) in friends)
                {
                    s.Effect(SceneEffectKind.Heart, s.Actor(key).X, s.Actor(key).Y - 1.7f, 2f);
                    SchoolLifeSystems.AddFriendship(s.State, id, 15, s.Events);
                }
                s.Events.Add(SimSoundEvent.MilestoneComplete);
                s.State.Sidekick.Following = s.State.Mode == MultiplayerMode.Solo;
                LeaveDannyWithTheLeader(s);
            }),
            new Say(You, "First? We go to a fair."),
            new Say(You, "(I came here to be nobody. Now there isn't any room left on the bench. ...Good.)")
        ]);
    }
}
