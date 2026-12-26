namespace SchoolRush.Core;

/// <summary>
/// The four grown-ups on the staff who can be courted: what they like to be given, and what they say. Until they have
/// seen the badge they are talking to a student, and every word of theirs is a teacher's or a neighbour's.
/// </summary>
public static class RomanceCatalog
{
    /// <param name="Remarks">What they say about one thing in particular. Anything else gets the usual thanks.</param>
    private sealed record Heart(
        IReadOnlyList<string> Loved,
        IReadOnlyList<string> Liked,
        IReadOnlyList<string> Disliked,
        IReadOnlyDictionary<Bond, string> Greetings,
        IReadOnlyDictionary<Bond, string[]> Chats,
        IReadOnlyDictionary<GiftTaste, string> Thanks,
        IReadOnlyDictionary<string, string> Remarks);

    /// <summary>Presents nobody has an opinion about. They are still nice to get.</summary>
    private static readonly string[] PlainGifts = ["precinct_snack"];

    private static readonly IReadOnlyDictionary<NpcId, Heart> Hearts = new Dictionary<NpcId, Heart>
    {
        [NpcId.MsMercer] = new(
            Loved: ["golden_marigold", "willow_chamomile", "moonlight_lavender", "mint_gift_box"],
            Liked: ["peppermint_leaf", "cafeteria_bento", GardenShop.EggId],
            Disliked: ["stink_pellet", "chalk_smoke_bomb", "espresso_soda"],
            Greetings: new Dictionary<Bond, string>
            {
                [Bond.Stranger] = "Yes? If this is about the essay, the answer is still Friday.",
                [Bond.Friend] = "Ah, there you are. Sit up, tuck that tie in, and tell me something interesting.",
                [Bond.Confidant] = "Good day, detective. I said that very quietly. I have been practising.",
                [Bond.Sweetheart] = "I was marking. Now I appear to be looking at the door. How very unlike me.",
                [Bond.Partner] = "There you are, darling. I have saved you the good chair and the worst essay."
            },
            Chats: new Dictionary<Bond, string[]>
            {
                [Bond.Stranger] =
                [
                    "Keep studying at your desk and your cover will stay spotless. Your book covers, I mean. They are a disgrace.",
                    "Do you know what a comma is for? It is for breathing. I have read your homework. I nearly passed out.",
                    "The trophy case is empty and the whole school whispers. I do wish they would whisper in full sentences."
                ],
                [Bond.Friend] =
                [
                    "I grow marigolds behind the old wall. They ask for water, sunlight and no extensions. I admire that in a flower.",
                    "You listen when other people talk. It is the rarest thing in a classroom, and I include the staff room in that.",
                    "I wanted to be a novelist once. Then I corrected my first chapter. It was a very short career."
                ],
                [Bond.Confidant] =
                [
                    "All those excellent questions about the timetable. I thought you were keen. You were casing the building.",
                    "It is a relief, you know. I had begun to worry about a pupil who takes notes on everybody's shoes.",
                    "A grown detective, and you still cannot spell \"rhythm\". I shall take that to my grave. I promised."
                ],
                [Bond.Sweetheart] =
                [
                    "I read a detective story last night. The detective was far too tall and nobody offered him tea. I kept correcting it to you.",
                    "I have marked the same paper three times. It is a B. It has been a B each time. I blame your umbrella."
                ],
                [Bond.Partner] =
                [
                    "When this is over we shall go somewhere with no bells at all. I will bring the books. You may bring the biscuits.",
                    "I wrote you a note and then I marked it. You got an A. There is one comma I am still thinking about."
                ]
            },
            Thanks: new Dictionary<GiftTaste, string>
            {
                [GiftTaste.Loved] = "Oh. Oh, that is exactly right. Give me a moment. I am going to look out of this window in a dignified manner.",
                [GiftTaste.Liked] = "How thoughtful. Full marks, and I do not say that lightly. Ask anyone. Ask their parents.",
                [GiftTaste.Neutral] = "Thank you. It is the thought that counts, and I can see that you had one.",
                [GiftTaste.Disliked] = "How... original. I shall put it in the drawer with the confiscated kazoos."
            },
            Remarks: new Dictionary<string, string>
            {
                ["golden_marigold"] = "A marigold! And you shook the soil off first. I am going to press it in the dictionary, under M.",
                ["espresso_soda"] = "I have graded essays fuelled by that drink. Never again."
            }),

        [NpcId.MrPembrook] = new(
            Loved: ["willow_chamomile", "peppermint_leaf", GardenShop.CloverId, "mint_gift_box"],
            Liked: ["moonlight_lavender", "sweet_radish", "cafeteria_bento"],
            Disliked: ["espresso_soda", "stink_pellet", "fake_hall_pass"],
            Greetings: new Dictionary<Bond, string>
            {
                [Bond.Stranger] = "Room 204, isn't it? Walk, don't run. The floor has only just forgiven the last one.",
                [Bond.Friend] = "Ah, Room 204. The kettle and I were just discussing you. All of it was complimentary.",
                [Bond.Confidant] = "Good day, officer. Student. Officer-student. I shall get the hang of this.",
                [Bond.Sweetheart] = "I happened to be passing. I have happened to be passing for twenty minutes.",
                [Bond.Partner] = "There you are, my dear. I left the landing light on. I always leave the landing light on."
            },
            Chats: new Dictionary<Bond, string[]>
            {
                [Bond.Stranger] =
                [
                    "Lights out at 22:00 sharp. And keep your dorm desk tidy - I conduct surprise inspections whenever my tea runs cold.",
                    "Eleven doors on this corridor and I know every squeak. Yours is a B flat. Do have it seen to.",
                    "I found a sock on the stairs. I have named it Exhibit A. If it is yours, you need only confess."
                ],
                [Bond.Friend] =
                [
                    "Chamomile wants four minutes. Not three. Three is hot water with a rumour in it.",
                    "I have a pot growing up on the roof. Officially it is a drainage experiment. I would thank you not to drink the experiment.",
                    "You wipe your feet. I notice these things. In eleven years I have had two who wiped their feet."
                ],
                [Bond.Confidant] =
                [
                    "I thought you were merely an extraordinarily tired sixteen-year-old. You cannot imagine how relieved I am.",
                    "You check the hinges when you come in. So do I. I had supposed I was the only one who found it soothing.",
                    "If you must be out after ten, wear softer shoes. I say this as a friend. As the warden I say nothing at all."
                ],
                [Bond.Sweetheart] =
                [
                    "I bought a second teacup. It was a very sensible purchase. I have thought about it all week.",
                    "I straightened my tie before you came round the corner. Then I straightened it again. It was perfectly straight."
                ],
                [Bond.Partner] =
                [
                    "I have done my rounds in half the time tonight. The other half I had been saving for you.",
                    "When you have caught your villain I should like to hear all of it, slowly, with toast."
                ]
            },
            Thanks: new Dictionary<GiftTaste, string>
            {
                [GiftTaste.Loved] = "For me? I... good heavens. Excuse me. There is something in the air. It is mostly joy.",
                [GiftTaste.Liked] = "Most kind. I shall enter it in the log as \"a pleasant surprise\". There has not been one since March.",
                [GiftTaste.Neutral] = "Thank you. I have a shelf for things like this. It has been waiting patiently.",
                [GiftTaste.Disliked] = "Ah. Yes. I shall put this somewhere very safe, and very far from the kettle."
            },
            Remarks: new Dictionary<string, string>
            {
                ["willow_chamomile"] = "Chamomile. Picked today, by the smell of it. Four minutes, two cups, and nobody is to say a word until it is done.",
                ["espresso_soda"] = "It fizzes at an indecent volume.",
                ["fake_hall_pass"] = "This is a forged hall pass. You have given the warden a forged hall pass. I am almost moved."
            }),

        [NpcId.Clara] = new(
            Loved: ["sun_berry", "moonlight_lavender", GardenShop.CloverId, GardenShop.EggId],
            Liked: ["sweet_radish", "golden_marigold", "willow_chamomile", "cafeteria_bento"],
            Disliked: ["stink_pellet", "chalk_smoke_bomb", "lockpick_set"],
            Greetings: new Dictionary<Bond, string>
            {
                [Bond.Stranger] = "Hi there! Mind the hose. And the other hose. Welcome to the garden!",
                [Bond.Friend] = "Hey, green thumb! You're just in time. Mochi has eaten a glove.",
                [Bond.Confidant] = "Well, if it isn't the detective. Relax, the only one listening is a rabbit.",
                [Bond.Sweetheart] = "Oh! Hi. I've got soil on my face, haven't I? I always have when it's you.",
                [Bond.Partner] = "There's my favourite person! Come here. Careful, I'm about sixty percent mud."
            },
            Chats: new Dictionary<Bond, string[]>
            {
                [Bond.Stranger] =
                [
                    "I'm Clara. The university lent me to the school to study the soil. So far the soil is winning.",
                    "Radishes are the best place to start. Two days, and they never hold a grudge if you forget their birthday.",
                    "Water the bed and not the leaves. The leaves are only there to look pretty. A bit like the student council."
                ],
                [Bond.Friend] =
                [
                    "I named Mochi after a cake and Pippin after an apple. It was that or Latin, and nobody ever cuddled a Latin.",
                    "I've counted nine kinds of bee out here. One of them follows Ms. Mercer about. I think it wants to be graded.",
                    "Lavender takes five whole days. People give up on day four. You wouldn't believe what they miss."
                ],
                [Bond.Confidant] =
                [
                    "A detective! That explains why you interrogated a bunny. For the record, Mochi has an alibi. It's cabbage.",
                    "So you're a grown-up? And you've been sitting there doing FRACTIONS? Oh, that's the bravest thing I ever heard.",
                    "If you need a lookout, I'm outside all day with a big hat and a good reason. Just saying."
                ],
                [Bond.Sweetheart] =
                [
                    "I planted a row of sun berries where you usually stand. For science. The science is that I like it when you stand there.",
                    "I had a whole speech about compost ready, and then you smiled at me, and now it's just the word compost."
                ],
                [Bond.Partner] =
                [
                    "I put your name on one of the little bed signs. It isn't a plant. I just like seeing it when I come in.",
                    "When my year here is up I'm asking for another one. I've got tomatoes to see to. And you. Mostly you."
                ]
            },
            Thanks: new Dictionary<GiftTaste, string>
            {
                [GiftTaste.Loved] = "You're joking. For ME? Oh, I could plant you a whole field. Hold on, I'm doing a little dance.",
                [GiftTaste.Liked] = "Aw, thank you! That's going straight in the apron pocket. The good one, without the slug.",
                [GiftTaste.Neutral] = "That's kind of you, thanks! I'll find it a home. Everything gets a home here.",
                [GiftTaste.Disliked] = "Oh! It's... wow. I'll keep it well away from the rabbits. And the soil. And me."
            },
            Remarks: new Dictionary<string, string>
            {
                ["sun_berry"] = "Sun berries! Still warm! Quick, half each, before Mochi hears the word \"berries\". Oh no. She heard.",
                ["lockpick_set"] = "Are these for the shed? The shed doesn't have a lock. It barely has a door."
            }),

        [NpcId.Julian] = new(
            Loved: ["espresso_soda", "peppermint_leaf", "willow_chamomile", "mint_gift_box"],
            Liked: ["sun_berry", "cafeteria_bento", "golden_marigold"],
            Disliked: ["stink_pellet", "sweet_radish", "chalk_smoke_bomb"],
            Greetings: new Dictionary<Bond, string>
            {
                [Bond.Stranger] = "Hey, come on in. Don't mind the piano. It's sulking, but it's friendly.",
                [Bond.Friend] = "There's my best pair of ears! Quick, does this sound flat to you, or is it just Tuesday?",
                [Bond.Confidant] = "Hey, officer. I mean, hey, new kid. I mean... I'm never going to be good at this.",
                [Bond.Sweetheart] = "Oh, hey. I was just playing something. It's not about anyone. It's in your key, that's all.",
                [Bond.Partner] = "Hey, you. The room just went up half a tone. It does that every time."
            },
            Chats: new Dictionary<Bond, string[]>
            {
                [Bond.Stranger] =
                [
                    "I'm Julian. I tune things, I mend things, and I'm meant to be directing. The tuba and I are still negotiating.",
                    "Twenty minutes a day beats two hours on a Sunday. Your fingers forget. They're a lot like my landlord.",
                    "See this fork? One tap and you've got a perfect A. It's the only thing in my life that's always right."
                ],
                [Bond.Friend] =
                [
                    "I built that guitar from an old church pew. It still goes a bit quiet on Sundays.",
                    "You tap your foot on the two and the four. Whoever taught you that listened to good records.",
                    "I spilled coffee on the fair music and the trumpets played the stain. Honestly? Better."
                ],
                [Bond.Confidant] =
                [
                    "I wrote a whole ballad about a mysterious new student with police boots. I thought I was being poetic!",
                    "So that tune you hum is off the dispatch radio? It's got lovely changes. Somebody at headquarters is wasted there.",
                    "Your secret's safe. I'm a musician. Nobody believes a word I say about where I was last night."
                ],
                [Bond.Sweetheart] =
                [
                    "I keep a chair free at the front. People ask who it's for. I say it's for the acoustics.",
                    "I've been stuck on one line for a week. Then you walked in and it rhymed. That's all. That's the story."
                ],
                [Bond.Partner] =
                [
                    "The song's finished. It's got your name in it twice. Three times if I hold the last note.",
                    "Stay for one more? I'll play quietly. You can be the audience and the reason."
                ]
            },
            Thanks: new Dictionary<GiftTaste, string>
            {
                [GiftTaste.Loved] = "No way. NO way. You remembered! Okay, sit down, you've earned at least two verses.",
                [GiftTaste.Liked] = "Hey, thank you! That's a major chord of a present. Bright, warm, nothing missing.",
                [GiftTaste.Neutral] = "Thanks! I'll put it on the piano. That's where all my favourite clutter lives.",
                [GiftTaste.Disliked] = "Oh. That's certainly a... it has a real... I'm going to open a window."
            },
            Remarks: new Dictionary<string, string>
            {
                ["espresso_soda"] = "Fizzy Study Cola! You're a lifesaver. I've been up since the metronome.",
                ["sweet_radish"] = "Too crunchy before a vocal warm-up!"
            })
    };

    public static IReadOnlySet<string> Gifts { get; } = Hearts.Values.SelectMany(h => h.Loved.Concat(h.Liked).Concat(h.Disliked)).Concat(PlainGifts).ToHashSet();

    public static bool IsGift(string itemId) => Gifts.Contains(itemId);

    public static IReadOnlyList<string> LovedBy(NpcId id) => Hearts[id].Loved;

    public static IReadOnlyList<string> WithTaste(NpcId id, GiftTaste taste) => taste switch
    {
        GiftTaste.Loved => Hearts[id].Loved,
        GiftTaste.Liked => Hearts[id].Liked,
        GiftTaste.Disliked => Hearts[id].Disliked,
        GiftTaste.Neutral => [.. Gifts.Where(g => TasteOf(id, g) == GiftTaste.Neutral)],
        _ => throw new ArgumentOutOfRangeException(nameof(taste), taste, null)
    };

    public static GiftTaste TasteOf(NpcId id, string itemId) =>
        Hearts[id] is var heart && heart.Loved.Contains(itemId) ? GiftTaste.Loved
        : heart.Liked.Contains(itemId) ? GiftTaste.Liked
        : heart.Disliked.Contains(itemId) ? GiftTaste.Disliked
        : GiftTaste.Neutral;

    public static int PointsFor(GiftTaste taste) => taste switch
    {
        GiftTaste.Loved => 30,
        GiftTaste.Liked => 18,
        GiftTaste.Neutral => 8,
        GiftTaste.Disliked => 0,
        _ => throw new ArgumentOutOfRangeException(nameof(taste), taste, null)
    };

    public static string Greeting(NpcId id, Bond bond) => Hearts[id].Greetings[bond];

    public static IReadOnlyList<string> Chats(NpcId id, Bond bond) => Hearts[id].Chats[bond];

    /// <summary>What a partner says when a player brings up the two of them.</summary>
    public static string AboutUs(NpcId id) => id switch
    {
        NpcId.MsMercer => "About us? Go on. I have put my pen down, and I do not do that for everyone.",
        NpcId.MrPembrook => "About us? Of course. Let me just put the torch down. There. You have my whole attention.",
        NpcId.Clara => "Us? Ooh. Hang on, let me take my gloves off. Okay. I'm listening. So is Mochi.",
        NpcId.Julian => "Us? Sure. Let me stop playing. I always play when I'm nervous. There. Go on.",
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
    };

    public static string GladToHearIt(NpcId id) => id switch
    {
        NpcId.MsMercer => "Is that all? You came the whole way over to say that? ...Say it again on your way out, would you?",
        NpcId.MrPembrook => "Happy. Well. So am I. I shall write it in the log. \"All well.\" I have never meant it so much.",
        NpcId.Clara => "You big softie! I'm happy too! I'm so happy I've been singing to the leeks!",
        NpcId.Julian => "Oh. Oh, that's good. I thought it was going to be a bridge, and it was a chorus. Me too. So much.",
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
    };

    /// <summary>What they say to staying close friends. Nobody is hurt, and nothing is over.</summary>
    public static string StillFriends(NpcId id) => id switch
    {
        NpcId.MsMercer => "Thank you for saying it plainly. Close friends it is. I am keeping the pin, mind. It is an excellent pin.",
        NpcId.MrPembrook => "I see. No, it is quite all right. The kettle holds two cups either way, and the landing light stays on.",
        NpcId.Clara => "Oh, you. Come here. Friends is lovely. Friends is what we were first. You still have to help with the beans.",
        NpcId.Julian => "Hey, it's okay. Really. Some songs are better as friends. You've still got that chair whenever you want it.",
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
    };

    /// <summary>What a partner says to being the one who always calls in the morning, or to everyone taking turns again.</summary>
    public static string AboutMornings(NpcId id, bool always) => (id, always) switch
    {
        (NpcId.MsMercer, true) => "Every morning? Then I shall need a second red pen. And a third.",
        (NpcId.MsMercer, false) => "We shall take it in turns. I will draw up a timetable. I had already drawn up a timetable.",
        (NpcId.MrPembrook, true) => "I pass your door at six in any case, my dear. Now I shall have a reason, and a flask.",
        (NpcId.MrPembrook, false) => "Turn and turn about. Very proper. I shall sleep until half past five like a lord.",
        (NpcId.Clara, true) => "Every day? I'm up with the hens anyway! I'll try and leave most of the mud outside.",
        (NpcId.Clara, false) => "Sharing's good! That's crop rotation, that is. It keeps the soil happy.",
        (NpcId.Julian, true) => "Mornings. Right. I'm told there are two of them, one at each end. For you, I'll learn the early one.",
        (NpcId.Julian, false) => "Everybody takes a verse. I like that. That's a better song anyway.",
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
    };

    public static string ThanksFor(NpcId id, string itemId) =>
        Hearts[id].Remarks.TryGetValue(itemId, out var remark) ? remark : Hearts[id].Thanks[TasteOf(id, itemId)];

    /// <summary>What a present is called, wherever it comes from.</summary>
    public static (string Label, string Description) Describe(string itemId) => itemId switch
    {
        "precinct_snack" => ("Precinct Granola Bar", "Restores stamina during long training stretches."),
        RomanceSystem.ConfessionItemId => (RomanceSystem.ConfessionItemLabel, "A pressed blossom on a pin. It asks one person one question."),
        _ when GardenShop.Good(itemId) is { } good => (good.Label, good.About),
        _ when SchoolLifeSystems.BlackMarketCatalog.FirstOrDefault(i => i.ItemId == itemId) is { } item => (item.Label, item.Description),
        _ => throw new ArgumentOutOfRangeException(nameof(itemId), itemId, null)
    };
}
