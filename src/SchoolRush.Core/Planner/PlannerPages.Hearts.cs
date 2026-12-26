namespace SchoolRush.Core;

public static partial class PlannerPages
{
    private const int FaceScale = 2;
    private const int BigHearts = 2;

    /// <summary>The five who were friends first and stay friends. Four of them are students, so none of this page is about them but this line.</summary>
    private static readonly NpcId[] Crew = [NpcId.Danny, NpcId.Nadia, NpcId.Rocco, NpcId.Tessa, NpcId.UncleLou];

    /// <summary>The left page: the four who can be courted, one card each, and the crew along the bottom.</summary>
    private static void HeartsList(GameState state, int playerId, int focus, PageWriter page)
    {
        var partners = state.Romance.Players[playerId].PartnerOrder;
        var y = page.Title(MenuIcon.Hearts, "Hearts", $"{partners.Count} of {RomanceSystem.Candidates.Count} together");
        page.Text(partners.Count switch
        {
            0 => "Four good people, and no hurry at all.",
            1 => $"With {Names(state, partners)}. It shows. You hum now.",
            _ => $"With {Names(state, partners)}. No secrets."
        }, page.Inside.X, y, PlannerType.Note, partners.Count > 0 ? PlannerInk.Good : PlannerInk.Soft);

        for (var i = 0; i < RomanceSystem.Candidates.Count; i++) HeartsCard(state, playerId, RomanceSystem.Candidates[i], PlannerLayout.Person(i), i == focus, page);

        y = page.Heading(MenuIcon.People, "The crew", PlannerLayout.Person(RomanceSystem.Candidates.Count - 1).Bottom + 12, "Friends, and that's plenty");
        const int friendW = 116;
        for (var i = 0; i < Crew.Length; i++)
        {
            var friend = state.Npcs.First(n => n.Id == Crew[i]);
            var card = new UiRect(page.Inside.X + i * friendW, y, friendW, 54);
            page.TextCentered(SceneCast.ShortName(friend), card.CenterX, card.Y + 6, PlannerType.Small);
            var hearts = SchoolLifeSystems.MaxFriendshipHearts * HeartsMark.Step;
            page.Add(new HeartsMark(new(card.CenterX - hearts / 2, card.Y + 28, hearts, 12), friend.FriendshipHearts, SchoolLifeSystems.MaxFriendshipHearts, IsFriendship: true));
        }
    }

    private static void HeartsCard(GameState state, int playerId, NpcId id, UiRect card, bool lit, PageWriter page)
    {
        var npc = state.Npcs.First(n => n.Id == id);
        var hearts = RomanceSystem.Hearts(state, playerId, id);
        var (x, right) = (card.X + 92, card.Right - 14);
        var bond = RomanceSystem.BondWith(state, playerId, id);
        page.Panel(card, lit);
        page.Face(SceneCast.KnownAs(state, npc).Look, card.X + 14, card.CenterY - HudLayout.FaceRows * FaceScale / 2, FaceScale);

        page.Text(npc.Name, x, card.Y + 10, PlannerType.Head);
        page.TextRight(Label(bond), right, card.Y + 12, PlannerType.Note, bond == Bond.Partner ? PlannerInk.Good : PlannerInk.Soft);

        page.Text(SceneCast.WhereIs(state, npc), x, card.Y + 36, PlannerType.Small, PlannerInk.Soft);
        var end = right;
        foreach (var (what, isDone) in new[] { ("Gift", RomanceSystem.GaveGiftToday(state, playerId, id)), ("Talk", StudentPlanner.HasGreeted(state, playerId, npc)) })
        {
            page.TextRight(what, end, card.Y + 36, PlannerType.Small, isDone ? PlannerInk.Good : PlannerInk.Soft);
            end -= PageWriter.WidthOf(what, PlannerType.Small) + 22;
            page.Tick(end, card.Y + 34, isDone);
            end -= 14;
        }

        // The two gates stand between the hearts, where they hold things up until they are open.
        var from = 0;
        var at = x;
        foreach (var (to, gate) in new[] { (RomanceSystem.BadgeHearts, MenuIcon.PoliceBadge), (RomanceSystem.ConfessionHearts, MenuIcon.BlossomPin), (RomanceSystem.MaxHearts, (MenuIcon?)null) })
        {
            var width = (to - from) * HeartsMark.Step * BigHearts;
            page.Add(new HeartsMark(new(at, card.Y + 57, width, 20), Math.Clamp(hearts - from, 0, to - from), to - from, BigHearts));
            at += width + 4;
            if (gate is { } sign)
            {
                page.Icon(sign, at, card.Y + 55, 24, faded: sign == MenuIcon.PoliceBadge ? !RomanceSystem.KnowsTheBadge(state, playerId, id) : bond != Bond.Partner);
                at += 32;
            }
            from = to;
        }
        page.TextRight($"{hearts} of {RomanceSystem.MaxHearts}", right, card.Y + 60, PlannerType.Note, hearts == RomanceSystem.MaxHearts ? PlannerInk.Good : PlannerInk.Ink);

        var isWaiting = !(bond == Bond.Partner && RomanceEvents.Next(state, playerId, id) == null) && RomanceSystem.Standing(state, playerId, id) != null;
        page.Text(RomanceSystem.Standing(state, playerId, id) ?? InAWord(bond), x, card.Y + 85, PlannerType.Note, isWaiting ? PlannerInk.Waiting : PlannerInk.Soft);
        page.TextRight($"Gifts {RomanceSystem.GiftsThisWeek(state, playerId, id)}/{RomanceSystem.GiftsPerWeek} this week", right, card.Y + 87, PlannerType.Small, PlannerInk.Soft);
    }

    /// <summary>The right page: everything about the one that the arrow keys are on.</summary>
    private static void HeartsOf(GameState state, int playerId, NpcId id, PageWriter page)
    {
        var npc = state.Npcs.First(n => n.Id == id);
        var (left, right) = (page.Inside.X, page.Inside.Right);
        var knows = RomanceSystem.KnowsTheBadge(state, playerId, id);
        var isPartner = RomanceSystem.IsPartner(state, playerId, id);
        page.Face(SceneCast.KnownAs(state, npc).Look, left + 4, page.Inside.Y - 2, FaceScale);
        page.Text(npc.Name, left + 84, page.Inside.Y + 4, PlannerType.Title);
        page.Icon(MenuIcon.PoliceBadge, right - 72, page.Inside.Y - 2, 32, faded: !knows);
        page.Icon(MenuIcon.BlossomPin, right - 34, page.Inside.Y - 2, 32, faded: !isPartner);
        page.Text(npc.Role, left + 84, page.Inside.Y + 32, PlannerType.Note, PlannerInk.Soft);
        page.Text(isPartner ? "Wears your blossom pin, and knows about the badge." : knows ? "Has seen the badge, and hasn't told a soul." : "Thinks you're a student, like everybody does.",
            left + 84, page.Inside.Y + 53, PlannerType.Note, isPartner ? PlannerInk.Good : PlannerInk.Soft);

        Milestones(state, playerId, npc, page.Inside.Y + 82, page);
        Tastes(state, playerId, id, page.Inside.Y + 248, page);
        var y = page.Inside.Y + 386;
        if (knows)
        {
            Dates(state, playerId, id, y, page);
            Perks(state, playerId, id, page.Heading(MenuIcon.Skills, "What it brings", y + 76, isPartner ? "" : "Once you're together"), page);
        }
        else
        {
            y = page.Heading(MenuIcon.Talk, "Friends first", y);
            y = page.Wrapped($"{SceneCast.ShortName(npc)} is kind to a student who asks good questions, and that is all this is. Anything else waits until "
                + $"the badge is on the table, at {RomanceSystem.BadgeHearts} hearts.", left, y, page.Inside.W, PlannerType.Note, PlannerInk.Soft) + 10;
            foreach (var (perk, isOn) in FriendPerk(state, id)) Perk(perk, isOn, y, page);
        }
        Mornings(state, playerId, id, page);
    }

    private static void Milestones(GameState state, int playerId, NpcState npc, int y, PageWriter page)
    {
        var (left, right) = (page.Inside.X, page.Inside.Right);
        var knows = RomanceSystem.KnowsTheBadge(state, playerId, npc.Id);
        var events = RomanceEvents.Hearts.Select(h => RomanceEvents.For(npc.Id, h)).ToList();
        y = page.Heading(MenuIcon.Milestones, "Moments", y, $"{events.Count(e => RomanceEvents.HasSeen(state, playerId, e))} of {events.Count} so far");
        var next = RomanceEvents.Next(state, playerId, npc.Id);
        foreach (var heart in events)
        {
            var isSeen = RomanceEvents.HasSeen(state, playerId, heart);
            var isReady = heart == next || heart.Hearts == RomanceSystem.ConfessionHearts && RomanceSystem.IsReadyToConfess(state, playerId, npc.Id);
            page.Tick(left + 4, y - 1, isSeen);
            page.TextRight($"{heart.Hearts}", left + 48, y, PlannerType.Note, PlannerInk.Soft);
            page.Add(new HeartsMark(new(left + 53, y + 2, HeartsMark.Step, 12), isSeen || isReady ? 1 : 0, 1));
            page.Text(isSeen ? heart.Title : heart.Hearts switch
            {
                2 => "Something small, and rather funny",
                RomanceSystem.BadgeHearts => "The truth, and a badge",
                _ when !knows => "Not a thing for students",
                RomanceSystem.ConfessionHearts => "A question, and a blossom pin",
                _ => "An evening for the two of you"
            }, left + 78, y, PlannerType.Note, isSeen ? PlannerInk.Ink : PlannerInk.Soft);
            page.TextRight(isSeen ? "Seen" : isReady ? "Ready" : "", right, y, PlannerType.Note, isSeen ? PlannerInk.Good : PlannerInk.Waiting);
            y += 20;
        }
        page.Wrapped(WhatsNext(state, playerId, npc, next), left, y + 4, page.Inside.W, PlannerType.Note, next != null ? PlannerInk.Waiting : PlannerInk.Soft);
    }

    /// <summary>The one thing that would bring these two further.</summary>
    private static string WhatsNext(GameState state, int playerId, NpcState npc, HeartEvent? next)
    {
        var name = SceneCast.ShortName(npc);
        if (next != null)
        {
            var by = next.Before < CurfewWalk.From ? $" It has to start before {next.Before}:00." : "";
            return RomanceEvents.IsTooLate(state, next) ? $"It's too late for this one today. Find {name} before {next.Before}:00 tomorrow."
                : next.Hearts == RomanceSystem.BadgeHearts ? $"{name} has worked something out. Go and talk, and bring the badge.{by}"
                : $"{name} has something to show you. Go and talk.{by}";
        }
        if (RomanceSystem.IsReadyToConfess(state, playerId, npc.Id))
            return BlossomPins.InTheBag(state) > 0 ? "There's a blossom pin in the bag. All it needs now is you, saying it out loud."
                : $"Asking takes a blossom pin. Tessa has one for ${BlossomPins.ShopPrice}, or press your own by the garden crate for ${BlossomPins.PressCost}.";
        var hearts = RomanceSystem.Hearts(state, playerId, npc.Id);
        if (hearts == RomanceSystem.MaxHearts) return "Every heart there is. Nothing left to do about it but be happy.";
        var points = RomanceSystem.PointsFor(hearts + 1) - RomanceSystem.Of(state, playerId, npc.Id).Points;
        return $"{(points == 1 ? "1 point" : $"{points} points")} to the next heart. The first talk of the day is {RomanceSystem.ChatPoints}, "
            + $"and a present they love is {RomanceCatalog.PointsFor(GiftTaste.Loved)}.";
    }

    /// <summary>What they turned out to think of everything they have been given. The rest is question marks.</summary>
    private static void Tastes(GameState state, int playerId, NpcId id, int y, PageWriter page)
    {
        var tried = RomanceSystem.Of(state, playerId, id).TriedGifts;
        y = page.Heading(MenuIcon.Gift, "Presents", y, RomanceSystem.GaveGiftToday(state, playerId, id) ? "One given today"
            : RomanceSystem.CanGiveGift(state, playerId, id) ? $"{RomanceSystem.GiftsPerWeek - RomanceSystem.GiftsThisWeek(state, playerId, id)} left this week" : "That's all until Monday");
        const int columnW = 194;
        (GiftTaste Taste, string Title, PlannerInk Ink)[] columns = [(GiftTaste.Loved, "Loves", PlannerInk.Good), (GiftTaste.Liked, "Likes", PlannerInk.Ink), (GiftTaste.Disliked, "Oh dear", PlannerInk.Bad)];
        for (var column = 0; column < columns.Length; column++)
        {
            var (taste, title, ink) = columns[column];
            var x = page.Inside.X + column * columnW;
            page.Text(title, x, y, PlannerType.Note, ink);
            var items = RomanceCatalog.WithTaste(id, taste);
            for (var i = 0; i < items.Count; i++)
            {
                var isKnown = tried.Contains(items[i]);
                page.Text(isKnown ? RomanceCatalog.Describe(items[i]).Label : "???", x, y + 21 + i * 16, PlannerType.Small, isKnown ? PlannerInk.Ink : PlannerInk.Soft);
            }
        }
        var plain = RomanceCatalog.WithTaste(id, GiftTaste.Neutral).Where(tried.Contains).Select(i => RomanceCatalog.Describe(i).Label).ToList();
        const int named = 2;
        if (plain.Count > 0)
            page.Text($"Polite about: {string.Join(", ", plain.Take(named))}{(plain.Count > named ? $" and {plain.Count - named} more" : "")}", page.Inside.X, y + 88, PlannerType.Small, PlannerInk.Soft);
    }

    private static void Dates(GameState state, int playerId, NpcId id, int y, PageWriter page)
    {
        var plan = RomanceDates.PlanOf(state, playerId);
        y = page.Heading(MenuIcon.Today, "Going out", y,
            !RomanceDates.CanEverAsk(state, playerId, id) ? $"At {RomanceDates.HeartsNeeded} hearts"
            : plan?.With == id ? "It's a date, today!"
            : plan != null ? $"You're seeing {SceneCast.ShortName(state.Npcs.First(n => n.Id == plan.With))} today"
            : RomanceDates.WhyNotNow(state, playerId, id) is { } why ? $"{char.ToUpperInvariant(why[0])}{why[1..]}"
            : "Free today");
        const int columnW = 294;
        for (var i = 0; i < RomanceDates.Spots.Count; i++)
        {
            var spec = RomanceDates.Spots[i];
            var (x, top) = (page.Inside.X + i % 2 * columnW, y + i / 2 * 20);
            var times = RomanceSystem.Of(state, playerId, id).Dates.GetValueOrDefault(spec.Spot);
            var isOn = plan?.With == id && plan.Spot == spec.Spot;
            page.Icon(MenuIcons.For(spec.Meet.Zone), x, top - 1, 16);
            page.Text(spec.Name, x + 22, top, PlannerType.Small, isOn ? PlannerInk.Good : PlannerInk.Ink);
            page.TextRight(spec.Hours, x + 238, top, PlannerType.Small, isOn ? PlannerInk.Good : PlannerInk.Soft);
            if (times > 0) page.TextRight($"x{times}", x + columnW - 14, top, PlannerType.Small, PlannerInk.Good);
        }
    }

    private static void Perks(GameState state, int playerId, NpcId id, int y, PageWriter page)
    {
        foreach (var (text, isOn) in FriendPerk(state, id).Concat(PartnerPerks(state, playerId, id)))
        {
            Perk(text, isOn, y, page);
            y += 17;
        }
    }

    private static void Perk(string text, bool isOn, int y, PageWriter page)
    {
        page.Tick(page.Inside.X + 2, y - 1, isOn);
        page.Text(text, page.Inside.X + 26, y, PlannerType.Small, isOn ? PlannerInk.Ink : PlannerInk.Soft);
    }

    /// <summary>What they do for anybody who has 2 hearts with them.</summary>
    private static IEnumerable<(string Text, bool IsOn)> FriendPerk(GameState state, NpcId id) => id switch
    {
        NpcId.MsMercer => [("+20% Study XP, and -30% Suspicion in class", SchoolLifeSystems.HasFriendshipPerk(state, id))],
        NpcId.MrPembrook => [("Kinder at inspections, and slower to raise the alarm", SchoolLifeSystems.HasFriendshipPerk(state, id))],
        _ => []
    };

    private static IEnumerable<(string Text, bool IsOn)> PartnerPerks(GameState state, int playerId, NpcId id)
    {
        var isPartner = RomanceSystem.IsPartner(state, playerId, id);
        if (id is NpcId.MsMercer or NpcId.Julian)
            yield return ($"Vouches for you: -{MorningHelp.AlibiCalm} Suspicion a day{(isPartner && state.Romance.AlibiDay == state.Clock.DayNumber ? ". Done for today" : "")}", isPartner);
        if (id == NpcId.MrPembrook)
        {
            yield return ("Dorm inspections always pass. He only looks at you", isPartner);
            yield return ($"{CurfewWalk.From}:00-{CurfewWalk.Until}:00 out on his round, with no trouble{CurfewNote()}", isPartner);
        }
        var cheering = Math.Max(1, state.Romance.Players[playerId].PartnerOrder.Count);
        yield return ($"Front row at recitals: timing {RecitalCheering.Forgiveness(cheering) * 100f:0}% kinder{(isPartner && cheering > 1 ? $" with all {cheering} there" : "")}", isPartner);
        yield return ($"Some mornings: {id switch
        {
            NpcId.MsMercer => $"a study sheet, +{MorningHelp.StudySheetKnowledge} Knowledge",
            NpcId.MrPembrook => $"a flask of tea, +{MorningHelp.TeaStamina:0} Stamina",
            NpcId.Clara => $"{MorningHelp.PlotsWatered} plots watered, and something for breakfast",
            NpcId.Julian => "instruments tuned, +20% Song Mastery",
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
        }}", isPartner);
        var keepsake = DormKeepsakes.From(id);
        yield return DormKeepsakes.IsOwned(state, keepsake)
            ? ($"{keepsake.Label} ({(DormKeepsakes.IsPlaced(state, keepsake.Kind) ? "in 204" : "boxed")})", true)
            : ($"At {RomanceSystem.MaxHearts} hearts: a present to keep in 204", false);

        string CurfewNote() => !isPartner ? ""
            : state.CurfewPatrol.WalkedPlayerIdsTonight.Contains(playerId) ? ". Walked"
            : CurfewWalk.IsHisHour(state) ? ". Now!" : "";
    }

    /// <summary>Who calls before breakfast. With two partners or more, this is also where the player chooses.</summary>
    private static void Mornings(GameState state, int playerId, NpcId id, PageWriter page)
    {
        var romance = state.Romance.Players[playerId];
        var area = PlannerLayout.Mornings;
        page.Panel(area);
        page.Icon(MenuIcon.Dorm, area.X + 12, area.CenterY - 12, 24);
        var chance = MorningHelp.ChanceFor(romance.PartnerOrder.Count);
        if (MorningHelp.NextHelper(state, playerId) is not { } next)
        {
            page.Text("Mornings", area.X + 48, area.Y + 7);
            page.Text("Nobody calls yet. People who are together do.", area.X + 48, area.Y + 27, PlannerType.Small, PlannerInk.Soft);
            return;
        }
        var name = SceneCast.ShortName(state.Npcs.First(n => n.Id == next));
        var isPinned = romance.PinnedMorningHelper == next;
        page.Text(romance.PartnerOrder.Count == 1 ? $"Mornings: {name}" : isPinned ? $"Mornings: always {name}" : $"Mornings: in turns, {name} next", area.X + 48, area.Y + 7);
        page.TextRight($"{chance}% a day", area.Right - 14, area.Y + 7, PlannerType.Note, PlannerInk.Good);
        page.Text(!MorningHelp.CanChoose(state, playerId, id) ? romance.PartnerOrder.Count == 1 ? "With two or more, you can choose who calls." : "Pick one of your partners to change who calls."
                : romance.PinnedMorningHelper == id ? "Press to have them take turns again." : $"Press to have it always be {SceneCast.ShortName(state.Npcs.First(n => n.Id == id))}.",
            area.X + 48, area.Y + 27, PlannerType.Small, PlannerInk.Soft);
    }

    private static string Names(GameState state, IReadOnlyList<NpcId> who)
    {
        var names = who.Select(id => SceneCast.ShortName(state.Npcs.First(n => n.Id == id))).ToList();
        return names.Count == 1 ? names[0] : $"{string.Join(", ", names.SkipLast(1))} and {names[^1]}";
    }

    private static string Label(Bond bond) => bond switch
    {
        Bond.Stranger => "New face",
        Bond.Friend => "Friend",
        Bond.Confidant => "Knows the badge",
        Bond.Sweetheart => "Sweetheart",
        Bond.Partner => "Partner",
        _ => throw new ArgumentOutOfRangeException(nameof(bond), bond, null)
    };

    private static string InAWord(Bond bond) => bond switch
    {
        Bond.Stranger => "Hardly said hello yet",
        Bond.Friend => "Always glad to see you",
        Bond.Confidant => "Keeps your secret",
        Bond.Sweetheart => "Lights up when you come in",
        Bond.Partner => "The two of you are together",
        _ => throw new ArgumentOutOfRangeException(nameof(bond), bond, null)
    };
}
