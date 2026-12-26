namespace SchoolRush.Core;

/// <summary>
/// What each of the four says in each of the four places. Everybody here is a grown-up who knows the player is one too.
/// </summary>
public static class DateTalk
{
    /// <param name="Arrive">The first thing they say.</param>
    /// <param name="Tale">Something about themselves. The second one is for the next time here.</param>
    /// <param name="Friendly">How it ends between friends.</param>
    /// <param name="Fond">How it ends once there is more to it than that.</param>
    public sealed record Outing(string Arrive, string Tale, string NextTale, string Question, (string Answer, string Reply)[] Answers, string Friendly, string Fond);

    /// <summary>What they have to say at the three stops of a stroll round the garden.</summary>
    public sealed record StrollStops(string Rows, string Hutch, string Willow);

    public static Outing Of(DateSpot spot, NpcId id) => Outings[(spot, id)];

    public static StrollStops Stroll(NpcId id) => Strolls[id];

    public static string SeeYouThere(NpcId id) => id switch
    {
        NpcId.MsMercer => "I accept. I shall go on ahead, and look as though I am going there anyway.",
        NpcId.MrPembrook => "With you? I... yes. Splendid. I shall go first, and make quite sure that the stairs are safe.",
        NpcId.Clara => "YES. Yes! I mean, sure. Race you there. I'm not going to run. I might run.",
        NpcId.Julian => "Hey, I'd love that. I'll head over and warm the place up. See you in a couple of bars.",
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
    };

    public static string AskWhere(NpcId id) => id switch
    {
        NpcId.MsMercer => "An outing. I do not believe that I have had one all term. Where did you have in mind?",
        NpcId.MrPembrook => "Somewhere that is not this corridor? Good heavens. Where would one go?",
        NpcId.Clara => "Ooh, are we going somewhere? I've got ten minutes and no plans at ALL. Where?",
        NpcId.Julian => "Hanging out? I'm in. Name the venue.",
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
    };

    private static readonly IReadOnlyDictionary<NpcId, StrollStops> Strolls = new Dictionary<NpcId, StrollStops>
    {
        [NpcId.Clara] = new(
            "See how they all lean the same way? They spend the whole day following the sun. I do that too, only with whoever's got the biscuits.",
            "Shh. There's two bunnies in that hutch, asleep in one heap. I come and look at them when my research goes wrong. It goes wrong a LOT.",
            "This willow's older than the school. I asked it for some data once, and it dropped a twig on me. Fair enough."),
        [NpcId.MsMercer] = new(
            "Straight rows, evenly spaced, and not one of them is talking. If only Homeroom 2B grew in a bed.",
            "They sleep in there with their ears touching. I came to count them once, and I stayed for an hour. The count was two.",
            "I read the whole of my first novel aloud to this tree. It was very polite. It lost all its leaves, but that was October."),
        [NpcId.MrPembrook] = new(
            "Everyone in bed, and not a sound. Whoever runs this dormitory has my complete professional admiration.",
            "Two in the hutch and two in the coop. All present. Forgive me, I cannot pass a door without taking the register.",
            "A night warden ought to have a tree like this. It sees everything, and it rustles before it repeats it."),
        [NpcId.Julian] = new(
            "If you squint, it's sheet music. Radish, radish, berry, rest. Somebody's planted a waltz and not told anybody.",
            "Listen to that hutch. One of them snores in three-four time, I'm not even joking. I've stolen it for a second verse.",
            "Hear that? That's brushes on a snare. The best drummer in this school's a tree, and nobody's to tell the drummer.")
    };

    private static readonly IReadOnlyDictionary<(DateSpot, NpcId), Outing> Outings = new Dictionary<(DateSpot, NpcId), Outing>
    {
        [(DateSpot.GardenStroll, NpcId.Clara)] = new(
            "You came! Okay, rules. Don't step on the beds, don't feed Mochi, and don't let me talk about compost for more than ten minutes.",
            "My gran had a garden the size of a doormat. She grew nine kinds of mint in it, and gave every one a man's name. I never asked. I SHOULD have asked.",
            "I got my university place with a jar of mud. I put it on the table and said, \"Everything you need to know is in there.\" Then I knocked it over.",
            "If you had a bed of your own in here, what would you grow?",
            [
                ("\"Radishes. Quick, and no secrets.\"", "Two days and a straight answer! You really do want everything to be a witness, don't you?"),
                ("\"Lavender. I can wait five days.\"", "Somebody who'd wait for lavender. Oh, that's the nicest thing anybody's ever said to me about a plant."),
                ("\"Whatever Mochi won't eat.\"", "So, gravel. I'll put you down for a lovely row of gravel.")
            ],
            "This was lovely. We're doing it again. I'll bring a flask, and you bring the questions.",
            "Don't go just yet. The sun's still on the bench, and so are you."),
        [(DateSpot.GardenStroll, NpcId.MsMercer)] = new(
            "Officially we are inspecting the marigolds. Unofficially, I have brought good shoes and no red pen whatsoever.",
            "I planted those marigolds the year I stopped writing. I wanted something that would finish what it had started. They have never once missed a deadline.",
            "My mother taught Latin for forty years to people who did not want it. They all came to her party, and they all got the toast wrong. She was so happy.",
            "Tell me honestly. What did you want to be, before the badge?",
            [
                ("\"A baker. I like early mornings.\"", "A baker. Then the town is safer and breakfast is worse. I believe that I can live with that."),
                ("\"This. I always wanted this.\"", "Always? How marvellous, and how alarming. I have never met anyone who finished their own first chapter."),
                ("\"Taller.\"", "That is not a career. It is, however, the most honest answer I have had all term.")
            ],
            "Thank you for the company. I shall mark this afternoon as satisfactory. That is higher than it sounds.",
            "Stay until the light goes. I have nothing to add. I simply wanted the sentence to be longer."),
        [(DateSpot.GardenStroll, NpcId.MrPembrook)] = new(
            "Good heavens, what a great deal of outside. I am chiefly an indoor man. Lead on, and be patient if I stop to look at a hinge.",
            "I grew up above a clock shop. Forty clocks, and no two of them agreed. I think that is why I am fond of a curfew. One bell, and we all know where we are.",
            "I was in the school play once. I was the door. I had one creak, in the second act. People still speak of it. Chiefly I do.",
            "What does one do with an entire hour off? I ask because I am having one, and I should like to do it properly.",
            [
                ("\"Exactly this, only slower.\"", "Slower. Yes, I see. ...I believe I have just relaxed. It was very brief, but I felt it."),
                ("\"You lose your watch on purpose.\"", "On purpose? My word. You might as well ask the moon to take the bus."),
                ("\"Check the hinges. Together.\"", "Together. I did not know that was one of the options. That gate has been troubling me since the spring.")
            ],
            "A capital walk. I shall enter it in the log as \"perimeter secure, spirits high\".",
            "I have walked my rounds alone for a good many years. They are a great deal shorter with you in them."),
        [(DateSpot.GardenStroll, NpcId.Julian)] = new(
            "Hey! I brought nothing. No guitar, no fork, no tuba. Clara says the plants like silence. I give me about four minutes.",
            "I toured for two years once. One van, five of us and a double bass. The bass got the good seat. I still dream about that seat.",
            "My dad can't sing a note. He sang to us every night anyway, all wrong, dead confident. I think he's the reason I do this.",
            "Okay, stop everything. What can you hear? First thing.",
            [
                ("\"Bees. A lot of bees.\"", "B flat, every one of them. It's the only section I've got that never comes in late."),
                ("\"Footsteps. Two, by the coop.\"", "...And there's the detective. It's two hens, by the way. But I love that you looked."),
                ("\"You, not talking.\"", "Ha! Write down the time. Nobody's ever going to believe it.")
            ],
            "That was a good one. Quiet, slow, nice ending. I'd play it again.",
            "I counted, you know. Four whole minutes without a tune in my head. It was just you in there. I didn't mind at all."),

        [(DateSpot.RooftopTea, NpcId.MrPembrook)] = new(
            "You came. I have brought the good cups. The wind up here has opinions, so do hold on to your saucer.",
            "At four the whole town turns gold. From down there it is only a roof. I thought that somebody ought to be told otherwise, and I picked you.",
            "The first night they gave me the keys, I was so nervous that I locked myself out. I sat just here until morning. I have been fond of it ever since.",
            "How do you take it? I have been wondering for weeks, and one cannot simply ask.",
            [
                ("\"Strong. I'm used to stake-outs.\"", "Stake-out tea. Good heavens. That is not a drink, it is a punishment. Allow me."),
                ("\"However you do.\"", "However I... oh. Then we shall only ever need the one pot. Forgive me, there is steam in my eyes."),
                ("\"Four minutes. Not three.\"", "You remembered. Nobody ever remembers the four minutes. I shall need a moment. Possibly four.")
            ],
            "We must do this again, if the town can spare you. I shall bring the shortbread out of retirement.",
            "The bell goes in a moment. I never once resented it until now. Do stay, and resent it with me."),
        [(DateSpot.RooftopTea, NpcId.MsMercer)] = new(
            "Forty-one steps. I counted them, so as not to think about the edge. Is there tea? Please say that there is tea.",
            "I can see my classroom window from here. It is so small. Every dreadful thing that ever happened in it is the size of a stamp. How wonderful.",
            "I sent a manuscript to a publisher once, from the post box on that corner. They wrote back within the week. It said, \"Very correct.\" I have it framed.",
            "If you could correct one sentence that you have said, which would it be?",
            [
                ("\"'I'll only be a minute.'\"", "Ah. The commonest lie in the language, and it does not even have an adjective to hide behind."),
                ("\"My first report. All of it.\"", "Bring it to me. I shall be merciful. I shall use the green pen."),
                ("\"'I'm just the new kid.'\"", "That one I would leave in. It was false, it was badly delivered, and it is how I met you.")
            ],
            "Thank you. I have been above the school for an hour, and it did not fall down without me. I find that instructive.",
            "Look, the lamps are coming on. I had a remark prepared about that. It has gone. I believe you smiled at it."),
        [(DateSpot.RooftopTea, NpcId.Clara)] = new(
            "Look how FLAT it is! Do you know what you could grow up here? Don't answer, I've already drawn a map. Is that a teapot?",
            "That green smudge is my garden. And the little dot's the scarecrow. I wave at him. He's never waved back, but I think he's considering it.",
            "I was scared of heights till I was twelve. Then a hen got up on our roof and somebody had to go. Turns out I'm only scared of heights without a hen.",
            "Quick, what do you see? Not the detective answer. The other one.",
            [
                ("\"Somewhere worth looking after.\"", "That's IT. That's the whole reason I do soil. Nobody ever guesses it first go."),
                ("\"Three exits and a blind spot.\"", "I said NOT the detective answer! ...Where's the blind spot? No, show me. That's brilliant."),
                ("\"You've got a leaf in your hair.\"", "Have I? Leave it. It's probably holding something up.")
            ],
            "Best tea I've ever had off a crate. And I've had a LOT of tea off crates.",
            "I'm going to remember this one. The gold bit, and the steam, and you with crumbs on. Don't brush them off."),
        [(DateSpot.RooftopTea, NpcId.Julian)] = new(
            "Hey! You found the best room in the building. No walls, terrible acoustics, and nobody's ever asked me to tune it.",
            "I wrote my first proper song on a roof. It was raining and I'd lost my keys. The song did all right. I never did find the keys.",
            "I'm a coffee man. I've been a coffee man since college. So don't tell Mr. Pembrook, but this is better. This is SO much better.",
            "What would you play, if the whole town was listening?",
            [
                ("\"Something they could all sing.\"", "Right answer. That's the only answer. I've met whole orchestras who don't know that."),
                ("\"Nothing. I'd let you play.\"", "Careful. I'd do it, too. I'd carry the piano up all forty-one steps."),
                ("\"The dispatch radio jingle.\"", "Ha! In four parts, with the siren on the last chorus. I'd buy that record.")
            ],
            "Let's do this again. I'll bring cups that match. I won't, but I'll mean to.",
            "Hold on, don't get up. There's a bit of sky over there that hasn't finished yet. Hear it out with me."),

        [(DateSpot.MusicDuet, NpcId.Julian)] = new(
            "Okay, up here. No, closer to the mic, it doesn't bite. I'll take the low part, and you come in when it feels right.",
            "Here's a secret. Nobody in a duet's really counting. They're listening to the other one, and pretending to count.",
            "First time I ever played for people, I did the whole song in the wrong key. My mum cried. She said it was pride. I've never been sure.",
            "That was it! That was a REAL one! What were you thinking about, just then?",
            [
                ("\"Not dropping the beat.\"", "And you didn't. You held on to it like it was evidence."),
                ("\"Nothing. For once.\"", "That's the place. That's where I live. It's nice to have somebody round."),
                ("\"You were humming the tune.\"", "I was? ...I was. That isn't in the part, you know. That one just got out.")
            ],
            "Same again soon? I'll find us something with a bridge in it. I love a bridge.",
            "Don't let go of that last note yet. I know it's over. I just like being in the room with it. And you."),
        [(DateSpot.MusicDuet, NpcId.MsMercer)] = new(
            "I must warn you that I was asked to leave the school choir. I was seven. They said that I was singing AT people.",
            "A comma is a rest, you know. I have been teaching music all these years, and nobody has noticed. Least of all Julian.",
            "My first piano teacher rapped the lid whenever I hurried. I learned patience, and I learned to dislike lids. Only one of those has been useful.",
            "Well? You are trained to notice things. What did you notice?",
            [
                ("\"You smiled on the third beat.\"", "I did no such thing. ...Was it the third? I would have said the second."),
                ("\"You were early. Twice.\"", "I was eager. It is a different mistake, and a much nicer one. But do make a note of it."),
                ("\"That choir made a mistake.\"", "Yes. I rather think that it did. Oh dear. That is going to stay with me for days.")
            ],
            "I believe I shall hum in the corridor tomorrow. Everyone will be terrified. I am looking forward to it.",
            "Once more, from the top. I know that we had it right. I would like to have it right again, with you."),
        [(DateSpot.MusicDuet, NpcId.MrPembrook)] = new(
            "I have not stood on a stage since I played the door in the school play. Which end of the microphone is the front?",
            "I know this building by ear. Every stair, every latch. I had always thought of it as a list of repairs. Julian tells me that it is a score.",
            "I whistle on my rounds, once I am quite sure that everyone is asleep. If you have ever heard it, officer, you have heard nothing.",
            "Was that... did I do that? Was that music?",
            [
                ("\"That was music, Arthur.\"", "You used my name. Beside a microphone. Good heavens. I must sit down. I shall do it standing up."),
                ("\"It was very punctual.\"", "Punctual! I have had commendations that meant less to me than that."),
                ("\"The creak was the best part.\"", "That was my left knee. It has waited years for an audience.")
            ],
            "Thank you. I shall be insufferable about this in the staff room. I have already chosen the armchair.",
            "When I walk the corridor tonight I shall have that tune with me, and so I shall have you. It is a very good arrangement."),
        [(DateSpot.MusicDuet, NpcId.Clara)] = new(
            "I can't read music. I can't really sing, either. I'm EXTREMELY enthusiastic, though. Where do I stand?",
            "I sing to the seedlings. There was a study! It said it doesn't do anything. I read it out to them, and they went and grew anyway.",
            "We had one record when I was little, and it skipped. I was nineteen before I found out how the song ended. I still like our version better.",
            "We DID it! Did you hear us? Okay, be honest, how bad was I?",
            [
                ("\"You were wonderful.\"", "Oh, you're such a liar. Say it again."),
                ("\"You frightened the metronome.\"", "Good! It's been getting smug. Tick, tick, tick. Who asked it?"),
                ("\"I'll need to hear that again.\"", "An encore? For ME? The hens are never going to believe this.")
            ],
            "My face hurts from laughing. That's how you know it was proper music.",
            "Teach me the quiet bit? I want to know it by heart. I've got most of you by heart already."),

        [(DateSpot.WillowPicnic, NpcId.MsMercer)] = new(
            "Do sit. I have ironed the blanket. I am aware that one does not iron a picnic blanket. I was nervous.",
            "I ate lunch at my desk for nine years. I told myself that it was the marking. Then you asked me where I ate, and I did not care for the answer.",
            "I have packed cucumber sandwiches, two boiled eggs and a very short poem. The poem is about the eggs. It is better than it sounds.",
            "You caught every one of them. Do you never simply let a thing fall?",
            [
                ("\"Not if I can reach it.\"", "No. I thought not. It is your best quality, and it is going to give you a terrible back."),
                ("\"All the time. Those were the good ones.\"", "Then you are an editor. I ought to have known. It takes one to find one."),
                ("\"You dropped an egg.\"", "I did not drop it. I gave it to the lawn. Do not write that down.")
            ],
            "I have had lunch outdoors, with a friend, and no bell has rung. I may very well do it again.",
            "There is a leaf on your shoulder. I could remove it. I find that I would rather go on looking."),
        [(DateSpot.WillowPicnic, NpcId.Clara)] = new(
            "I brought sandwiches, berries, and a flask of something I grew. It's green. It's MEANT to be green. Sit, sit!",
            "You know why willows droop? They're not sad. They're just bendy, and full of water. People see a bendy tree and give it a whole tragic past.",
            "Look, an ant's picked up a crumb four times the size of itself, and now it doesn't know what to do. That's me with my thesis. Go on, little guy!",
            "You're SO good at that! Okay, you get one wish for every leaf. What's the first?",
            [
                ("\"A whole day with nobody to arrest.\"", "Then spend it here. I don't think we've got any criminals. Except Mochi."),
                ("\"Another sandwich.\"", "Granted! See, that's a good wish. Nobody ever went wrong with a small one."),
                ("\"I'm saving them up.\"", "Ooh, sensible. I'd have used mine by now. I'd have used mine on a wheelbarrow.")
            ],
            "There's one berry left, so we're splitting it. That's just manners. That's garden law.",
            "There's one berry left, and I want YOU to have it. That's how you know. I've bitten people over berries."),
        [(DateSpot.WillowPicnic, NpcId.MrPembrook)] = new(
            "A blanket. On the ground. With the food on it. I see. And nobody minds? Remarkable. I have brought napkins for nine.",
            "I have watched this courtyard through a window for eleven years. I had the smell of it down as \"leaves\". It is far better than that.",
            "My sister says I was born forty. I drew up a rota for my tenth birthday party. I am told it was the only one that year where nobody cried.",
            "Very neatly caught. Were you always so quick, or did the police do that?",
            [
                ("\"Years of dropped coffee.\"", "Ah. Experience. The finest of teachers, and by far the stickiest."),
                ("\"I just like saving things.\"", "Yes. I had noticed. I believe that I am one of them, in a small way."),
                ("\"You should see me with a frisbee.\"", "I confiscated a frisbee in the spring. I could... un-confiscate it. Good heavens, listen to me.")
            ],
            "Most refreshing. I shall recommend the ground to the rest of the staff.",
            "I used to think that a good day was one in which nothing happened. I have been reconsidering. You happened."),
        [(DateSpot.WillowPicnic, NpcId.Julian)] = new(
            "Hey! So, I made the sandwiches. I want to be upfront about that. The left one's cheese. The right one's more of a jazz sandwich.",
            "I tried to get the marching band up this tree once. Page one of the risk assessment was just the word \"tubas\". There was no page two.",
            "This is my favourite time signature. Somebody eating an apple, somebody laughing by the gate, no hurry. You can't write it down. I've tried.",
            "Three for three! Okay, that's going in a song. What do we call it?",
            [
                ("\"'Caught.'\"", "One word. Bit of a wink in it. You're wasted on crime, you know that?"),
                ("\"'Litter Duty.'\"", "Ha! That's the B-side. That's the one everybody secretly likes best."),
                ("\"You're the songwriter.\"", "So they tell me. Then it's got your name on it, and you can't stop me.")
            ],
            "Good lunch. Weird sandwich. Great company. Two out of three's a hit record.",
            "Can we stay for one more leaf? Just the one. I'll know it when I see it.")
    };
}
