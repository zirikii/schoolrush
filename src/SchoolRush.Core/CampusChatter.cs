namespace SchoolRush.Core;

/// <summary>What a player has been up to lately that people bring up. The biggest news comes first.</summary>
public enum CampusNews
{
    Recital,
    HonorRoll,
    RipeBeds,
    HappyHens,
    WentToClass,
    BandPractice
}

/// <summary>
/// What people say about the rest of a player's day: the hens, the harvest, the grades and the guitar, all done by a
/// police officer who is supposed to be blending in. It only picks words. The bottom dialogue box shows them and the
/// speaker's own voice blips say them, as with any other line.
/// </summary>
public static class CampusChatter
{
    /// <summary>For how many days after a recital or a report card it is still the first thing anyone mentions.</summary>
    public const int StaysFresh = 1;

    /// <param name="Line">What they say to somebody they take for a student.</param>
    /// <param name="Knowing">What they say once they know about the badge, where that changes things.</param>
    private readonly record struct Remark(string Line, string? Knowing = null);

    private static readonly IReadOnlyDictionary<(NpcId Who, CampusNews News), Remark> Remarks = new Dictionary<(NpcId, CampusNews), Remark>
    {
        // Uncle Lou is the handler, so he has only ever had the one version.
        [(NpcId.UncleLou, CampusNews.Recital)] = new("I mopped one tile for your whole recital, kid. That was floor wax in my eye. If you tell the Chief any different, I'll deny it in writing."),
        [(NpcId.UncleLou, CampusNews.HonorRoll)] = new("The Chief's put your report card on her fridge. Under the GOOD magnet. You've never once filed your paperwork on time, and now you're on the Honor Roll."),
        [(NpcId.UncleLou, CampusNews.RipeBeds)] = new("I walked past that garden just now. Ripe vegetables, no tape, no officer posted. That's an unsecured scene, kid. Pick it before I have to call it in."),
        [(NpcId.UncleLou, CampusNews.HappyHens)] = new("You fed the hens before roll call? Good. I passed Cluckers on her rounds, and I saluted. She didn't salute back. I think she outranks me."),
        [(NpcId.UncleLou, CampusNews.WentToClass)] = new("You went to class. On PURPOSE. I once spent a year inside a smuggling ring, and you've infiltrated algebra. I honestly don't know which of us is braver."),
        [(NpcId.UncleLou, CampusNews.BandPractice)] = new("I heard a guitar through the floor. I've had a lot worse for cover noise on a stakeout. I nearly tapped my mop."),

        [(NpcId.Danny, CampusNews.Recital)] = new("I got the whole recital! Forty photos! Thirty-eight of them are of my thumb, but the other two are front page material."),
        [(NpcId.Danny, CampusNews.HonorRoll)] = new(
            "I've got a photo of your name on the plaque, and one of me pointing at your name, and one of Mr. Pembrook asking me to stop leaning on it.",
            "Your ALIAS is on the Honor Roll! Do you know how hard that is? I've only got the one name, and it's never been up there once."),
        [(NpcId.Danny, CampusNews.RipeBeds)] = new("Big story! The garden's RIPE! I've got a photo of every plot, and one of a hen who definitely knows something."),
        [(NpcId.Danny, CampusNews.HappyHens)] = new("The hens let you PET them? Cluckers only lets me take her left side. It's her good side. She was very clear about it."),
        [(NpcId.Danny, CampusNews.WentToClass)] = new(
            "I saw Ms. Mercer smile at the register when you turned up. I've been trying to get a photo of that since September!",
            "You sat a whole paper! A real police officer, asking the front row for a spare pencil! It's the best cover I've ever SEEN."),
        [(NpcId.Danny, CampusNews.BandPractice)] = new("There was mysterious music coming out of the Music Room. I investigated. It was you! Very good, though. Case closed."),

        [(NpcId.Rocco, CampusNews.Recital)] = new("Six strings and one kid / The whole hallway stopped to hear / Nobody threw things. ...That last bit's the nicest thing I've ever written."),
        [(NpcId.Rocco, CampusNews.HonorRoll)] = new("Your name on a wall / Mine has been on a wall too / Mine was spray paint, though. ...I cleaned it off. Ms. Mercer watched."),
        [(NpcId.Rocco, CampusNews.RipeBeds)] = new("Dirt under your nails / You punch like a thunderstorm / You also grow plants. ...They're ready, by the way. I checked. I wasn't worried."),
        [(NpcId.Rocco, CampusNews.HappyHens)] = new("Small ears in the dawn / Breakfast came before I did / Fine. I'll bring dessert. ...It's about the bunny. Don't tell the bunny."),
        [(NpcId.Rocco, CampusNews.WentToClass)] = new("You went to class. I went to class. We both just SAT there, and nobody hit anybody. My mum wants to meet you."),
        [(NpcId.Rocco, CampusNews.BandPractice)] = new("I heard you practising. You've got sore knuckles AND sore fingertips now. That's what I call range."),

        [(NpcId.Nadia, CampusNews.Recital)] = new("They CLAPPED! Two minutes and eleven seconds! I've put it on the chart. The chart needed a second page."),
        [(NpcId.Nadia, CampusNews.HonorRoll)] = new("I've made two posters about you and the Honor Roll. One's for the hallway. The other one's for anybody who walked past the first one."),
        [(NpcId.Nadia, CampusNews.RipeBeds)] = new("The garden's ripe, and the kitchen's short of everything for soup day. I'm not ASKING. I'm just standing here, near you, with a clipboard."),
        [(NpcId.Nadia, CampusNews.HappyHens)] = new("You smell of hay, and a little bit of chicken. Don't change a thing! That's VERY folk album."),
        [(NpcId.Nadia, CampusNews.WentToClass)] = new("Class, AND everything else you do? I've put you on my list of people who finish things. It's you, me and one of the hens."),
        [(NpcId.Nadia, CampusNews.BandPractice)] = new("You practised today! I've put a sticker on the readiness chart. A gold one. I've been saving the gold ones since I was nine."),

        // Ms. Mercer stamps the report cards herself, so she has already had her say about those.
        [(NpcId.MsMercer, CampusNews.Recital)] = new(
            "I have kept the recital programme. It is in the drawer with the confiscated things, because that is the drawer that locks.",
            "I have sat through nineteen recitals with my marking on my knee. At yours I forgot to turn the page. Do put that in your report, detective."),
        [(NpcId.MsMercer, CampusNews.RipeBeds)] = new(
            "Something in the garden is ripe. I could smell it from the register. I very nearly marked it present.",
            "Detectives in novels never have a vegetable bed to see to. It is a great weakness of the form. Yours is ready, by the way."),
        [(NpcId.MsMercer, CampusNews.HappyHens)] = new(
            "One of the hens followed you as far as the gate this morning. I have had students with worse attendance.",
            "A hen followed you to the gate this morning. If that is what you call a tail, detective, it is the least subtle I have seen. And I have seen yours."),
        [(NpcId.MsMercer, CampusNews.WentToClass)] = new(
            "You came to class, and you looked out of the window only twice. I have made a note of it. It is a nice note.",
            "You do know that you need not actually sit the papers? No? Quite right. Shoulders back. It suits you."),
        [(NpcId.MsMercer, CampusNews.BandPractice)] = new("Somebody was practising while I was marking. Everybody got half a mark more. Do not let it get about."),

        [(NpcId.MrPembrook, CampusNews.Recital)] = new(
            "I opened my window during the recital. For the air. I should like that noted.",
            "Eleven years I have written up every noise after five o'clock. For your recital I wrote \"none\". So now we are both keeping something quiet, officer."),
        [(NpcId.MrPembrook, CampusNews.HonorRoll)] = new(
            "I polish the Honor Roll on Mondays. I have begun doing it on Thursdays as well. Your strip gets dusty. It does not, in fact, get dusty.",
            "The dormitory form has a line for \"Occupation\". I have put \"Honor Roll\". It is perfectly true, and nobody will ask a second question."),
        [(NpcId.MrPembrook, CampusNews.RipeBeds)] = new("Your beds are ready to pick, I see. My father grew beans. I am told that I bring it up a great deal. I have brought it up once."),
        [(NpcId.MrPembrook, CampusNews.HappyHens)] = new(
            "There was straw on the stairs this morning. I followed it to 204, and then I swept it up. I did not log it.",
            "Straw on the stairs again. For somebody trained not to leave a trail, you leave a remarkable one. I have swept it up."),
        [(NpcId.MrPembrook, CampusNews.WentToClass)] = new("In class today, and wiped your feet on the way. There is an empty page in my book with your name at the top. I am rather proud of that page."),
        [(NpcId.MrPembrook, CampusNews.BandPractice)] = new("I heard a guitar today, before curfew. BEFORE. You cannot know what that word means to a warden."),

        [(NpcId.Clara, CampusNews.Recital)] = new("I left the shed door open for your recital so the hens could hear. Pippin fell asleep. From Pippin that's five stars."),
        [(NpcId.Clara, CampusNews.HonorRoll)] = new("The Honor Roll! And some of that's my subject! I told the radishes. They went red. They were red already, but still."),
        [(NpcId.Clara, CampusNews.RipeBeds)] = new(
            "You've got plants ready to pick! Go on, they're showing off. They've been leaning at the path all morning.",
            "I used to think you walked round and round the beds because you worried about foxes. You were on patrol! Well, officer, your suspects are ripe."),
        [(NpcId.Clara, CampusNews.HappyHens)] = new(
            "Everyone in the pen's had breakfast and a cuddle, and it wasn't me. You'll make a farmer yet. Don't tell your careers teacher.",
            "You told the hens they had the right to remain silent. I was behind the hutch. I've never been so happy in my life."),
        [(NpcId.Clara, CampusNews.WentToClass)] = new("You've been in class! I can tell, you've got ink on your nose. It's a nice change from soil. Give it an hour."),
        [(NpcId.Clara, CampusNews.BandPractice)] = new("The hens lay better on the days you play. I've got a graph and everything. The university thinks I've gone funny."),

        [(NpcId.Julian, CampusNews.Recital)] = new(
            "That recital! There was a bit in the middle where the whole room forgot to cough. You can't teach that. I've tried.",
            "Best undercover gig I ever saw. Everybody in that room was looking right at you, and nobody saw a thing but the music."),
        [(NpcId.Julian, CampusNews.HonorRoll)] = new("Honor Roll, huh? I put your music mark in with a pen. I never use a pen. I'm usually about sixty percent eraser."),
        [(NpcId.Julian, CampusNews.RipeBeds)] = new("Clara says your garden's ready to pick. She said it in three keys. Go on, the piano will still be sulking when you get back."),
        [(NpcId.Julian, CampusNews.HappyHens)] = new("There's a feather in your guitar case. I'm not asking. If the hen wants an audition, she knows where the door is."),
        [(NpcId.Julian, CampusNews.WentToClass)] = new("You did a whole class AND you've come to talk to me? Sit down. Have some quiet. It's the good kind, I tuned it myself."),
        [(NpcId.Julian, CampusNews.BandPractice)] = new(
            "You played today. I can tell, the room's still smiling. Keep that wrist loose, and don't look at your feet. They know the way.",
            "You always count the exits before you count the beat. It's fine! I do it too, but only at weddings.")
    };

    /// <summary>These two hear a recital from outside the building, unless they were in the front row for it.</summary>
    private static readonly IReadOnlyDictionary<NpcId, string> FrontRowRemarks = new Dictionary<NpcId, string>
    {
        [NpcId.MrPembrook] = "I sat in the front row. I do not, as a rule, sit. The log for that hour says \"Attended to a noise\". I attended to all of it.",
        [NpcId.Clara] = "I was in the FRONT ROW! I clapped so much I scared a moth! I've told the hens everything, and I did all the voices."
    };

    /// <summary>Until the fight on the roof Rocco is a rival, and is being very careful not to be nice.</summary>
    private static readonly IReadOnlyDictionary<CampusNews, string> RivalRemarks = new Dictionary<CampusNews, string>
    {
        [CampusNews.Recital] = "I was at your recital. By accident. I stayed till the end, also by accident. It doesn't change the rematch.",
        [CampusNews.HonorRoll] = "The Honor Roll? I got a B in Woodwork once. It was a spice rack. I'm not telling you so you'll go easy on me.",
        [CampusNews.RipeBeds] = "I'm supposed to have a rematch with somebody who grows VEGETABLES. Pick them first. I'm not a monster.",
        [CampusNews.HappyHens] = "I saw you with the white bunny. Behind the ears. That's MY spot. We can still fight. Just not near her."
    };

    /// <summary>The news about a player's days that is true right now, biggest first.</summary>
    public static IReadOnlyList<CampusNews> NewsOf(GameState state) => [.. Enum.GetValues<CampusNews>().Where(n => IsNews(state, n))];

    /// <summary>
    /// What somebody has to say about the rest of the day, or null when it is time for their usual line. A new ribbon
    /// or a new place on the Honor Roll comes before anything else. After that the news takes turns with the usual
    /// line, day by day, so nobody goes on about the hens all week.
    /// </summary>
    public static string? LineFor(GameState state, int playerId, NpcId id)
    {
        var news = NewsOf(state).Where(n => RemarkOf(state, playerId, id, n) != null).ToList();
        if (news.Count == 0) return null;
        if (IsFresh(state, news[0])) return RemarkOf(state, playerId, id, news[0]);
        var turn = state.Clock.DayNumber % (news.Count + 1);
        return turn == news.Count ? null : RemarkOf(state, playerId, id, news[turn]);
    }

    /// <summary>What one person makes of one piece of news, or null when they have nothing to say about it.</summary>
    public static string? RemarkOf(GameState state, int playerId, NpcId id, CampusNews news)
    {
        if (id == NpcId.Rocco && !CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.RooftopShowdown)) return RivalRemarks.GetValueOrDefault(news);
        if (news == CampusNews.Recital && state.Music.Ribbons.LastOrDefault()?.Cheering.Contains(id) == true && FrontRowRemarks.TryGetValue(id, out var fromTheFront)) return fromTheFront;
        if (!Remarks.TryGetValue((id, news), out var remark)) return null;
        return Knows(state, playerId, id) ? remark.Knowing ?? remark.Line : remark.Line;
    }

    private static bool Knows(GameState state, int playerId, NpcId id) =>
        RomanceSystem.IsCandidate(id) ? RomanceSystem.KnowsTheBadge(state, playerId, id)
        : id == NpcId.Danny && StoryPlan.Played(state, SceneId.FullBench);

    private static bool IsNews(GameState state, CampusNews news) => news switch
    {
        CampusNews.Recital => IsFresh(state, news),
        CampusNews.HonorRoll => state.Grades.Honor >= HonorTier.HonorRoll,
        CampusNews.RipeBeds => StudentPlanner.Beds(state).Ripe > 0,
        CampusNews.HappyHens => state.Animals.TroughFilled && AnimalSystem.Residents(state).Any(a => a.PettedToday),
        CampusNews.WentToClass => state.SchoolLife.ClassAttendedToday,
        CampusNews.BandPractice => state.Music.PracticedToday,
        _ => throw new ArgumentOutOfRangeException(nameof(news), news, null)
    };

    private static bool IsFresh(GameState state, CampusNews news)
    {
        return news switch
        {
            CampusNews.Recital => state.Music.Ribbons.LastOrDefault() is { Medal: not RecitalMedal.None } ribbon && IsLately(ribbon.DayNumber),
            CampusNews.HonorRoll => state.Grades.ReportCards.LastOrDefault() is { Honor: >= HonorTier.HonorRoll } card && IsLately(card.DayNumber),
            _ => false
        };

        bool IsLately(int day) => state.Clock.DayNumber - day <= StaysFresh;
    }
}
