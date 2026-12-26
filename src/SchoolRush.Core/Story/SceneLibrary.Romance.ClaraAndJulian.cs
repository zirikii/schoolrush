using static SchoolRush.Core.SceneCast;

namespace SchoolRush.Core;

public static partial class SceneLibrary
{
    /// <summary>Clara Osei, 2 hearts: a radish is down.</summary>
    private static SceneScript ClaraRadish()
    {
        const string scene = "clara2_scene", trips = "clara2_trips", art = "clara2_art";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                ForTwo(s, ZoneId.SchoolGarden, new(12.4f, 8.0f), new(17.4f, 7.8f), Direction.W, Direction.E);
                s.Place(Clara, 8.4f, 8.0f, Direction.E);
                s.Effect(SceneEffectKind.ChalkRing, 11.2f, 8.4f, 200f);
                s.Caption("The Radish Suspect", "The School Garden. You got there first, with chalk.");
            }),
            new Pause(0.9f),
            new Walk(Clara, new ScenePoint(10.0f, 8.0f)) { Wait = true, Speed = 2.4f },
            new Act(s => s.Meet(Clara)),
            new Say(You, "Stay back, please. A radish is down."),
            new Say(Clara, "..."),
            new Say(You, "One bite, left side. Time of death, about breakfast."),
            new Choose(Clara, "Did you just... draw a chalk line around a RADISH?",
                new("\"I'm preserving the scene.\"", scene),
                new("\"It's so nobody trips on it.\"", trips),
                new("\"...Art.\"", art)),
            new Say(Clara, "Preserving it! It's a radish! You could pickle it!") { When = Chose(scene) },
            new Say(Clara, "It's the size of my thumb! Who's going to trip on it? A beetle?") { When = Chose(trips) },
            new Say(Clara, "I love it. It's bleak. It's about lunch.") { When = Chose(art) },
            new Say(You, "Any enemies?"),
            new Say(Clara, "It was a radish. Everyone liked it. That was the whole problem."),
            new Say(You, "Tooth marks. Two at the front, very close together. And a trail of clover, going... to the pen."),
            new Pause(0.8f),
            new Say(Clara, "Mochi."),
            new Say(You, "I'd like to speak to the rabbit."),
            new Say(Partner, "(The rabbit has been staring at me for ten minutes. The rabbit knows something.)") { When = InCoop },
            new Say(Clara, "Oh, I haven't laughed like that since the scarecrow won Employee of the Month."),
            new Say(Clara, "Come back tomorrow, will you? Somebody's been at the beans as well. And bring the chalk."),
            Closer(Clara, 2, 10),
            new Say(You, "(Case closed. The suspect was let off with a carrot.)")
        ]);
    }

    /// <summary>Clara Osei, 5 hearts: a stuck valve, and a wallet that falls open.</summary>
    private static SceneScript ClaraBadge()
    {
        const string show = "clara5_show", guess = "clara5_guess", secret = "clara5_secret";
        string[] turns = ["Creak!", "CREAK!", "Pop!"];

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                ForTwo(s, ZoneId.SchoolGarden, new(12.7f, 4.3f), new(17.4f, 7.8f), Direction.W, Direction.E);
                s.Place(Clara, 11.1f, 4.4f, Direction.E);
                s.Caption("Brass Valves & Badges", "The water barrel. The pump has stopped again.");
            }),
            new Pause(0.8f),
            new Say(Clara, "It's the valve. It's older than the school and it hates me. You hold the wrench, I'll say encouraging things."),
            new KeepTime("Turn the valve when the marker is in the middle  [{talk}]", 3, 0.75f, (s, hit) =>
            {
                s.Leader.Facing = Direction.N;
                s.Effect(SceneEffectKind.Splash, 12.5f, 2.6f, 0.6f);
                s.Callout(12.5f, 1.8f, turns[Math.Clamp(hit - 1, 0, turns.Length - 1)], "#7EC8E3");
                s.Events.Add(SimSoundEvent.FurniturePlaced);
            }),
            new Act(s =>
            {
                s.Meet(Clara);
                for (var i = 0; i < 3; i++) s.Effect(SceneEffectKind.Splash, 12.1f + i * 0.4f, 2.8f + i % 2 * 0.3f, 0.8f);
            }),
            new Say(Clara, "You FIXED it! I've had two plumbers out! One of them cried!"),
            new Say(You, "You just have to listen for the click. It's the same as a-"),
            new Say(You, "(Safe. I was about to say safe.)"),
            new Say(Clara, "Righty tighty with your left hand. You said \"copy that\" to a cabbage. And you've got a grown-up's knees, I heard them."),
            new Choose(Clara, "Okay, seriously. What university sent you?",
                new("Show her the badge.", show),
                new("\"Not a university. Guess again.\"", guess),
                new("\"Can you keep a secret?\"", secret)),
            new Say(You, "It's not a university. Dry your hands. You'll want to hold this.") { When = Chose(show) },
            new Say(Clara, "The council? The circus? ...Is it the circus?") { When = Chose(guess) },
            new Say(Clara, "I've known what the headmaster puts in his tea since March. I'm a VAULT.") { When = Chose(secret) },
            ShowTheBadge(Clara),
            new Say(Clara, "A detective?! A real one? With a card? That explains why you interrogated a BUNNY!"),
            new Say(You, "He was a person of interest."),
            PutAway(),
            new Say(Clara, "So you're not eighteen. You're not even a student! You're just a grown-up with a nice tie and a terrible bedtime!"),
            new Say(You, "Nobody else can know. Not while the badge is missing. If anyone finds out, people could get hurt."),
            new Say(Clara, "Then nobody will. I swear on the good trowel. I'll be so normal. You've never seen anybody so normal."),
            new Say(Partner, "(She just winked at me. She's winked at me four times.)") { When = InCoop },
            Closer(Clara, 5, 15),
            new Say(You, "(She waved at me across the courtyard later. With both arms. We'll work on normal.)")
        ]);
    }

    /// <summary>Clara Osei, 8 hearts: she checks what the flower is first.</summary>
    private static SceneScript ClaraConfession()
    {
        const string mad = "clara8_mad", wherever = "clara8_wherever", mochi = "clara8_mochi";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                ForTwo(s, ZoneId.SchoolGarden, new(12.4f, 8.0f), new(17.4f, 7.8f), Direction.W, Direction.E);
                s.Place(Clara, 10.8f, 8.0f, Direction.E);
                s.Caption("Sprig", "Five minutes later, in the School Garden.");
            }),
            new Pause(0.9f),
            ShowThePin(),
            new Say(Clara, "Wait. Wait wait wait. Is that Willow Creek chamomile? With the double petals? That only grows HERE!"),
            new Say(You, "Clara."),
            new Say(Clara, "And somebody pressed it flat without losing a single one, do you know how hard that-"),
            PutAway(),
            new Say(You, "Clara. It's a pin."),
            new Pause(0.9f),
            new Say(Clara, "...Oh. It's a PIN pin."),
            new Choose(Clara, "Okay. I'm calm. I'm a calm person. What did you want to ask me?",
                new("\"I'm mad about you, Clara.\"", mad),
                new("\"I'd like to be wherever you're planting.\"", wherever),
                new("\"Mochi made me promise to ask.\"", mochi)),
            new Say(Clara, "You ARE? I've been mad about you since the radish! I told the leeks! The leeks have known for weeks!") { When = Chose(mad) },
            new Say(Clara, "It's mostly mud. You know that, right? It's you, and me, and a great deal of mud. ...Good.") { When = Chose(wherever) },
            new Say(Clara, "He gave me the same talk! He sat on my foot until I agreed to be brave!") { When = Chose(mochi) },
            new Say(You, "So is that..."),
            TheySayYes(Clara),
            new Say(Clara, "Yes! It's yes! I said it in my head ages ago, and I forgot you couldn't hear it!"),
            new Say(Clara, "And bring the others round on Sunday. I mean it. You don't get a garden with one flower in it.") { When = HasOthers },
            new Say(Partner, "(Is it my turn to clap? I'm going to clap very quietly.)") { When = InCoop },
            new Say(Clara, "Here. Half each. I'll have the blossom, and you have the sprig. Hold still, it goes in your lapel."),
            new Say(You, "(I had chamomile on me all day. Three people asked if I'd changed my shampoo.)")
        ]);
    }

    /// <summary>Clara Osei, 10 hearts: borrowed lanterns, and a very important radish.</summary>
    private static SceneScript ClaraFinale()
    {
        const string season = "clara10_season", already = "clara10_already", slugs = "clara10_slugs";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.SkipTo(20, 0);
                ForTwo(s, ZoneId.SchoolGarden, new(13.6f, 7.4f), new(18.6f, 7.8f), Direction.W, Direction.E);
                s.Place(Clara, 12.0f, 7.4f, Direction.E);
                s.Caption("Lantern Night", "The School Garden, after dark.");
            }),
            new Pause(1.2f),
            new Say(Clara, "Ta-da! I borrowed them from the fair box. I asked the box, and it didn't say no."),
            new Say(You, "How long did this take you?"),
            new Say(Clara, "All afternoon. I fell off the ladder twice. The second time was on purpose, the leeks are really soft."),
            new Say(Clara, "Come on. My gran's rule. First night the lanterns are up, everyone under them gets a wish."),
            new Choose(Clara, "Quick, before a moth lands on you! What do you wish for?",
                new("\"One more season here.\"", season),
                new("\"I think I've already got it.\"", already),
                new("\"Fewer slugs.\"", slugs)),
            new Say(Clara, "Just one? I'm putting you down for the potatoes, then. And the apples. Apples take seven years.") { When = Chose(season) },
            new Say(Clara, "You can't just SAY that! I've got compost on my FACE!") { When = Chose(already) },
            new Say(Clara, "...That's the most sensible thing anyone's ever said to me by lantern light. I'm keeping you.") { When = Chose(slugs) },
            new Act(s =>
            {
                HeartOver(s, Clara, 1.8f);
                s.Events.Add(SimSoundEvent.RomanceHeart);
            }),
            new Say(Clara, "I made you something. It's a pressed garden. One leaf from every single day you came by."),
            new Say(You, "What's this one in the middle?"),
            new Say(Clara, "Exhibit A."),
            new Say(You, "You framed the radish."),
            new Say(Clara, "You drew a line round it, and I thought, that's somebody who'd notice if a small thing went missing."),
            new Pause(0.8f),
            new Say(Clara, "Everything's come up so well this year. Everyone keeps asking me what's in the soil. It's not the soil."),
            new Say(Partner, "(There's a moth on me. I got a wish. I wished for a chair.)") { When = InCoop },
            Closer(Clara, 10, 0),
            new Say(You, "(We stayed until the lanterns burned down. It wasn't a stakeout. I kept forgetting that.)")
        ]);
    }

    /// <summary>A hummed note goes up from whoever is humming.</summary>
    private static void Hum(SceneStage s, float x, float y, int note) =>
        s.Effect(SceneEffectKind.Note, x + (note % 2 == 0 ? 0.35f : -0.35f), y - 1.5f - note % 3 * 0.2f, 1.2f);

    /// <summary>Julian Brooks, 2 hearts: a tune nobody outside the police should know.</summary>
    private static SceneScript JulianTempo()
    {
        const string advert = "julian2_advert", radio = "julian2_radio", rather = "julian2_rather";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                ForTwo(s, ZoneId.MusicRoom, new(7.6f, 7.9f), new(8.0f, 11.8f), Direction.W, Direction.S);
                s.Place(Julian, 5.4f, 7.9f, Direction.S);
                s.Caption("Wrong Tempo, Good Instincts", "The Music Room. You were humming, and you didn't notice.");
            }),
            new Pause(0.8f),
            new Act(s => Hum(s, s.Leader.WorldX, s.Leader.WorldY, 0)),
            new Pause(0.8f),
            new Walk(Julian, new ScenePoint(6.0f, 7.9f)) { Wait = true, Speed = 1.8f },
            new Act(s => s.Meet(Julian)),
            new Say(Julian, "Don't stop! What IS that? It goes up when it should go down. It's got no business being that catchy."),
            new Say(You, "(It's the hold music at Metro dispatch. I've been humming it since the academy.)"),
            new Say(Julian, "Do it again. I'll find the beat. You just stay with me."),
            new KeepTime("Hum along: tap [{talk}] in the middle", 4, 0.8f, (s, hit) =>
            {
                Hum(s, s.Leader.WorldX, s.Leader.WorldY, hit);
                Hum(s, s.Actor(Julian).X, s.Actor(Julian).Y, hit + 1);
                s.Events.Add(SimSoundEvent.QuizCorrect);
            }),
            new Say(Julian, "Ha! You come in early every time. Every single time! Like you're expecting trouble on the one."),
            new Choose(Julian, "It's good, though. It's great. Where's it from?",
                new("\"An old advert, I think.\"", advert),
                new("\"The radio, when I was small.\"", radio),
                new("\"I'd rather not say.\"", rather)),
            new Say(Julian, "For what? Biscuits? I'd have bought the biscuits. I'd have bought the van.") { When = Chose(advert) },
            new Say(Julian, "Same here. My mum's kitchen, a radio with a coat hanger in it. That's the whole reason I do this.") { When = Chose(radio) },
            new Say(Julian, "Ooh. Fair enough. Every good song's got an alibi.") { When = Chose(rather) },
            new Say(Julian, "Listen. You've got the wrong tempo, and you've got really good instincts. I can teach the first one."),
            new Say(Julian, "Door's open after lunch. Bring the tune. Leave the shoulders outside, they're up round your ears."),
            new Say(Partner, "(I've got that song in my head now too. Forty minutes, I was once on hold.)") { When = InCoop },
            Closer(Julian, 2, 10),
            new Say(You, "(He put chords under it. It's nearly beautiful. I can never tell dispatch.)")
        ]);
    }

    /// <summary>Julian Brooks, 5 hearts: it was the shoes.</summary>
    private static SceneScript JulianBadge()
    {
        const string show = "julian5_show", sale = "julian5_sale", both = "julian5_both";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                ForTwo(s, ZoneId.MusicRoom, new(12.9f, 5.4f), new(7.8f, 6.4f), Direction.W, Direction.W);
                s.Place(Julian, 11.2f, 5.4f, Direction.E);
                s.Caption("The Detective's Chord", "The Music Room stage. The last run-through of the day.");
            }),
            new Pause(0.8f),
            new Say(Julian, "That was the one. Did you hear it? You didn't come in early. You waited for me."),
            new Say(You, "I'm learning."),
            new Say(Julian, "Can I ask you something? It's about your shoes."),
            new Say(You, "(Oh, not the shoes.)"),
            new Say(Julian, "They're shined UNDERNEATH. My cousin does that. She's on patrol in the city. She says you never know who's going to look."),
            new Choose(Julian, "So what are you? Really old-fashioned, or really something else?",
                new("Show him the badge.", show),
                new("\"They were on sale.\"", sale),
                new("\"It's a bit of both.\"", both)),
            new Say(You, "Something else. Here. Mind the microphone.") { When = Chose(show) },
            new Say(Julian, "They were on sale. With the sergeant still in them?") { When = Chose(sale) },
            new Say(Julian, "Both. Okay. I'm putting the guitar down for this. I never put the guitar down.") { When = Chose(both) },
            ShowTheBadge(Julian),
            new Act(s =>
            {
                for (var i = 0; i < 3; i++) Hum(s, 13.4f, 4.6f, i);
                s.Events.Add(SimSoundEvent.BlockParry);
            }),
            new Say(Julian, "I dropped my tuning fork. That's what that was. It hit the mic stand. That's an A."),
            new Say(Julian, "A DETECTIVE. You're a grown-up! With a grown-up job! And I literally wrote a ballad about a mysterious transfer student with cop shoes!"),
            PutAway(),
            new Say(You, "You wrote a ballad?"),
            new Say(Julian, "It was about MYSTERY! It was about footwear! It's a whole different song now!"),
            new Say(You, "I need you to keep it quiet, Julian. Until I've found the badge."),
            new Say(Julian, "Hey. Look at me. I run a room where everybody's scared of getting it wrong. Nothing that gets said in here goes out that door."),
            new Say(Partner, "(He's looking at my shoes now. I'm standing on the rug.)") { When = InCoop },
            Closer(Julian, 5, 15),
            new Say(You, "(I bought new laces on the way home. He noticed those too.)")
        ]);
    }

    /// <summary>Julian Brooks, 8 hearts: say it, and he will find the key.</summary>
    private static SceneScript JulianConfession()
    {
        const string encore = "julian8_encore", song = "julian8_song", seat = "julian8_seat";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                ForTwo(s, ZoneId.MusicRoom, new(12.9f, 5.4f), new(7.8f, 6.4f), Direction.W, Direction.W);
                s.Place(Julian, 11.2f, 5.4f, Direction.E);
                s.Caption("Front Row", "Five minutes later. He has locked the Music Room door.");
            }),
            new Pause(0.9f),
            ShowThePin(),
            new Say(Julian, "I know what this is. I've written four songs about this exact pin. I've never actually held one."),
            new Say(You, "How do they end?"),
            PutAway(),
            new Say(Julian, "I never finished them. I didn't know the ending."),
            new Choose(Julian, "Okay. You say it, and I'll find the key. Whenever you're ready.",
                new("\"I want to be your encore.\"", encore),
                new("\"I like you. A lot. That's the song.\"", song),
                new("\"Save me a seat? For good?\"", seat)),
            new Say(Julian, "Oh, that's TERRIBLE. That's so bad. Say it again. I'm going to have it on a mug.") { When = Chose(encore) },
            new Say(Julian, "Three chords and the truth. That's all any of them are. That's all you ever need.") { When = Chose(song) },
            new Say(Julian, "For good. Right. Yeah. Give me a second, I've got something in my... whole face.") { When = Chose(seat) },
            new Act(s => { Hum(s, s.Actor(Julian).X, s.Actor(Julian).Y, 0); s.Events.Add(SimSoundEvent.Interact); }),
            new Pause(0.5f),
            new Act(s => { Hum(s, s.Actor(Julian).X, s.Actor(Julian).Y, 1); s.Events.Add(SimSoundEvent.Interact); }),
            new Pause(0.5f),
            TheySayYes(Julian),
            new Say(Julian, "Hear that? That's a yes. That's the only chord there is for it. Yes!"),
            new Say(Julian, "See that chair? Front row, on the end. I've kept a coat on it at every recital since you turned up. It's yours."),
            new Say(You, "I thought that was just where you kept your coat."),
            new Say(Julian, "Some detective."),
            new Say(Julian, "And tell the others there's room in that row. I like a duet. But I LOVE a band.") { When = HasOthers },
            new Say(Partner, "(I'd like to request a slow one. No? I'll be by the drums.)") { When = InCoop },
            new Say(You, "(He finished all four songs that week. They all end the same way.)")
        ]);
    }

    /// <summary>Julian Brooks, 10 hearts: the song about the shoes, finished.</summary>
    private static SceneScript JulianFinale()
    {
        const string again = "julian10_again", eye = "julian10_eye", verse = "julian10_verse";

        return new SceneScript(MusicTrack.ClassroomStudy, null,
        [
            new Act(s =>
            {
                s.SkipTo(18, 0);
                ForTwo(s, ZoneId.Rooftop, new(9.4f, 5.4f), new(15.0f, 6.4f), Direction.W, Direction.E);
                s.Place(Julian, 7.6f, 5.4f, Direction.E);
                s.Caption("Golden Hour", "The roof at six, when everything goes the colour of toast.");
            }),
            new Pause(1f),
            new Say(Julian, "Best room in the school, this. No walls. Terrible for the bass. You came!"),
            new Say(You, "You said the song was finished."),
            new Say(Julian, "It is. I changed the title. It was called \"Cop Shoes\". Now it's called \"{first}\"."),
            new Act(s => { for (var i = 0; i < 2; i++) Hum(s, s.Actor(Julian).X, s.Actor(Julian).Y, i); }),
            new Pause(0.8f),
            new Say(Julian, "\"Shoes too shiny, tie too tight. Checked the windows, left and right...\""),
            new Act(s => { for (var i = 1; i < 4; i++) Hum(s, s.Actor(Julian).X, s.Actor(Julian).Y, i); }),
            new Pause(0.8f),
            new Say(Julian, "\"...Came in early, stayed for tea. Looked for trouble, and found me.\""),
            new Act(s =>
            {
                HeartOver(s, Julian, 1.8f);
                Hum(s, s.Actor(Julian).X, s.Actor(Julian).Y, 2);
                s.Events.Add(SimSoundEvent.RomanceHeart);
            }),
            new Pause(0.8f),
            new Choose(Julian, "So? You can be honest. Not TOO honest. What do you think?",
                new("\"Play it again.\"", again),
                new("\"I've got something in my eye.\"", eye),
                new("\"The shoes only got one line?\"", verse)),
            new Say(Julian, "Again? I'll play it till the sun's down. I'll play it till Mr. Pembrook comes up here with a torch.") { When = Chose(again) },
            new Say(Julian, "Yeah. It's windy up here. It's really windy. Me too.") { When = Chose(eye) },
            new Say(Julian, "There's an eleven-minute version. The shoes get a solo. I was going to work you up to it.") { When = Chose(verse) },
            new Say(Julian, "This is the first copy. I signed it. It's for your room, so when it's quiet you've got something to hum that isn't hold music."),
            new Say(You, "You KNEW?"),
            new Say(Julian, "My cousin's been on hold with dispatch, love. The whole CITY knows that tune."),
            new Say(Partner, "(I've got the harmony. Nobody's asked. But I've got it.)") { When = InCoop },
            Closer(Julian, 10, 0),
            new Say(You, "(I came in right on the beat that time. He didn't say anything. He just grinned.)")
        ]);
    }
}
