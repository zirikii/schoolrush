namespace SchoolRush.Core;

public enum TalkAnswer
{
    Chat,
    /// <summary>Opens the bag at a page of presents.</summary>
    LookForGift,
    Give,
    /// <summary>Asks where the two of them should go.</summary>
    PickPlace,
    GoOut,
    /// <summary>Settles who calls in the morning.</summary>
    Mornings,
    Leave
}

public sealed record TalkOption(string Label, TalkAnswer Answer, string? ItemId = null, int Page = 0, DateSpot? Spot = null);

/// <summary>What the answers of a talk outside the story scenes do, and to whom.</summary>
public sealed record TalkMenu(NpcId With, IReadOnlyList<TalkOption> Options);

/// <summary>Talking to one of the candidates: a hello with a few answers to pick from, the presents in the bag, and what they say back.</summary>
public static class RomanceTalk
{
    /// <summary>Few enough that the answers stay clear of the people talking.</summary>
    public const int GiftsPerPage = 4;

    public static void Open(GameState state, int playerId, NpcState npc)
    {
        if (RomanceDates.StartIfHere(state, playerId, npc)) return;
        Ask(state, playerId, npc, RomanceCatalog.Greeting(npc.Id, RomanceSystem.BondWith(state, playerId, npc.Id)),
        [
            new("Chat for a while", TalkAnswer.Chat),
            new($"Give a present ({PresentsLeft(state, playerId, npc.Id)})", TalkAnswer.LookForGift),
            .. AboutUs(state, playerId, npc.Id),
            new("Goodbye", TalkAnswer.Leave)
        ]);
    }

    private static IEnumerable<TalkOption> AboutUs(GameState state, int playerId, NpcId id)
    {
        if (RomanceDates.CanEverAsk(state, playerId, id))
        {
            var ask = RomanceSystem.BondWith(state, playerId, id) is Bond.Partner or Bond.Sweetheart ? "Go on a date" : "Spend some time together";
            yield return new(RomanceDates.WhyNotNow(state, playerId, id) is { } not ? $"{ask} ({not})" : ask, TalkAnswer.PickPlace);
        }
        // With only one partner there are no turns to take.
        var romance = state.Romance.Players[playerId];
        if (RomanceSystem.IsPartner(state, playerId, id) && romance.PartnerOrder.Count > 1)
            yield return new(romance.PinnedMorningHelper == id ? "Mornings: take turns again" : "Mornings: always you, please", TalkAnswer.Mornings);
    }

    /// <summary>Moves between the answers and picks one, the way a story scene does.</summary>
    public static void StepMenu(GameState state, int playerId, DialogueState talk, RpgInputState input, List<SimSoundEvent> events)
    {
        var count = talk.Choices.Count;
        var vertical = (input.Down ? 1 : 0) - (input.Up ? 1 : 0);
        // A key already down when the talk began is the walk up to it, not an answer.
        if (vertical != 0 && talk.HeldVertical is { } held && held != vertical) talk.ChoiceIndex = (talk.ChoiceIndex + vertical + count) % count;
        talk.HeldVertical = vertical;

        if (input.HotbarSelect >= 0 && input.HotbarSelect < count) talk.ChoiceIndex = input.HotbarSelect;
        else if (!input.InteractPressed) return;
        Pick(state, playerId, talk, events);
    }

    /// <summary>Does what the highlighted answer says.</summary>
    public static void Pick(GameState state, int playerId, DialogueState talk, List<SimSoundEvent> events)
    {
        var menu = talk.Menu ?? throw new ArgumentException("There is nothing to answer.", nameof(talk));
        var npc = state.Npcs.First(n => n.Id == menu.With);
        var picked = menu.Options[talk.ChoiceIndex];
        events.Add(SimSoundEvent.Interact);
        state.ActiveDialogueByPlayer[playerId] = null;
        switch (picked.Answer)
        {
            case TalkAnswer.Chat:
                RomanceSystem.Apply(state, playerId, new RomanceRequest { Action = RomanceAction.Chat, With = npc.Id }, events);
                break;
            case TalkAnswer.LookForGift:
                OpenBag(state, playerId, npc, picked.Page);
                break;
            case TalkAnswer.Give:
                // In co-op the other player may have used it up in the meantime.
                if (!RomanceSystem.Apply(state, playerId, new RomanceRequest { Action = RomanceAction.GiveGift, With = npc.Id, ItemId = picked.ItemId }, events))
                    OpenBag(state, playerId, npc, page: 0);
                break;
            case TalkAnswer.PickPlace:
                OpenPlaces(state, playerId, npc);
                break;
            case TalkAnswer.GoOut:
                // The hour may have gone by while they were deciding, and in co-op the other player may have been quicker.
                if (!RomanceSystem.Apply(state, playerId, new RomanceRequest { Action = RomanceAction.AskOut, With = npc.Id, Spot = picked.Spot }, events) && picked.Spot is { } spot)
                    Refuse(state, playerId, npc, RomanceDates.WhyNotThere(state, playerId, RomanceDates.Spec(spot)) ?? "Not today, then.");
                break;
            case TalkAnswer.Mornings:
                RomanceSystem.Apply(state, playerId, new RomanceRequest { Action = RomanceAction.PinHelper, With = npc.Id }, events);
                break;
            case TalkAnswer.Leave:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(talk), picked.Answer, null);
        }
    }

    /// <summary>The words of a chat. They change with the day, so there is something new every morning.</summary>
    internal static void SayChat(GameState state, int playerId, NpcState npc)
    {
        var lines = RomanceCatalog.Chats(npc.Id, RomanceSystem.BondWith(state, playerId, npc.Id));
        Say(state, playerId, npc, [lines[state.Clock.DayNumber % lines.Count]]);
    }

    internal static void SayThanks(GameState state, int playerId, NpcState npc, string itemId, GiftTaste taste)
    {
        var points = RomanceCatalog.PointsFor(taste);
        var (text, color) = taste switch
        {
            GiftTaste.Loved => ($"Loved it! +{points}", "#FFB0CC"),
            GiftTaste.Liked => ($"Liked it! +{points}", "#FFD9A0"),
            GiftTaste.Neutral => ($"Thank you! +{points}", "#FFF6E4"),
            GiftTaste.Disliked => ("Oh dear...", "#C9B8A0"),
            _ => throw new ArgumentOutOfRangeException(nameof(taste), taste, null)
        };
        RpgSimulation.AddCallout(state, npc.Zone, npc.WorldX, npc.WorldY - 0.6f, text, color);
        Say(state, playerId, npc, [RomanceCatalog.ThanksFor(npc.Id, itemId)]);
    }

    private static void OpenPlaces(GameState state, int playerId, NpcState npc)
    {
        if (RomanceDates.WhyNotNow(state, playerId, npc.Id) is { } not)
        {
            Refuse(state, playerId, npc, not switch
            {
                "again tomorrow" => "One outing a day. Somebody has to solve this case, and people have started to say you look well rested.",
                "again on Monday" => "Once a week is plenty between friends, or the staff room starts to hum. Monday is a new week.",
                _ => "They have somewhere to be today. Tomorrow, maybe."
            });
            return;
        }
        Ask(state, playerId, npc, DateTalk.AskWhere(npc.Id),
        [
            .. RomanceDates.Spots.Select(s => new TalkOption($"{s.Name} ({(RomanceDates.WhyNotThere(state, playerId, s) == null ? s.Hours : "not today")})", TalkAnswer.GoOut, Spot: s.Spot)),
            new("Never mind", TalkAnswer.Leave)
        ]);
    }

    private static void Refuse(GameState state, int playerId, NpcState npc, string why) =>
        RpgSimulation.Describe(state, playerId, "Going Out", SceneCast.KnownAs(state, npc).Name, [why]);

    private static void OpenBag(GameState state, int playerId, NpcState npc, int page)
    {
        var name = SceneCast.KnownAs(state, npc).Name;
        var gifts = state.Inventory.Where(i => i.Quantity > 0 && RomanceCatalog.IsGift(i.ItemId)).ToList();
        if (!RomanceSystem.CanGiveGift(state, playerId, npc.Id) || gifts.Count == 0)
        {
            RpgSimulation.Describe(state, playerId, "A Present", name,
            [
                RomanceSystem.GaveGiftToday(state, playerId, npc.Id) ? $"One present a day is plenty. {name} is still smiling about the last one."
                : gifts.Count > 0 ? $"That's {RomanceSystem.GiftsPerWeek} presents this week already. Any more and it would look like a bribe. Monday is a new week."
                : $"There is nothing in your bag that {name} might like. The School Garden and Tessa both have ideas."
            ]);
            return;
        }

        var pages = (gifts.Count + GiftsPerPage - 1) / GiftsPerPage;
        page %= pages;
        var options = gifts.Skip(page * GiftsPerPage).Take(GiftsPerPage)
            .Select(g => new TalkOption($"{g.Label} x{g.Quantity}{Known(state, playerId, npc.Id, g.ItemId)}", TalkAnswer.Give, g.ItemId)).ToList();
        if (pages > 1) options.Add(new("Something else...", TalkAnswer.LookForGift, Page: page + 1));
        options.Add(new("Never mind", TalkAnswer.Leave));
        Ask(state, playerId, npc, "For me? What is it?", options);
    }

    private static string Known(GameState state, int playerId, NpcId id, string itemId) =>
        !RomanceSystem.Of(state, playerId, id).TriedGifts.Contains(itemId) ? "" : RomanceCatalog.TasteOf(id, itemId) switch
        {
            GiftTaste.Loved => " (a favourite)",
            GiftTaste.Liked => " (likes it)",
            GiftTaste.Neutral => " (polite about it)",
            GiftTaste.Disliked => " (best not)",
            var taste => throw new ArgumentOutOfRangeException(nameof(itemId), taste, null)
        };

    private static string PresentsLeft(GameState state, int playerId, NpcId id) =>
        RomanceSystem.GiftsThisWeek(state, playerId, id) >= RomanceSystem.GiftsPerWeek ? "again on Monday"
        : RomanceSystem.GaveGiftToday(state, playerId, id) ? "again tomorrow"
        : $"{RomanceSystem.GiftsPerWeek - RomanceSystem.GiftsThisWeek(state, playerId, id)} left this week";

    internal static void Say(GameState state, int playerId, NpcState npc, IReadOnlyList<string> lines)
    {
        var (name, role, look) = SceneCast.KnownAs(state, npc);
        RpgSimulation.OpenDialogue(state, playerId, SceneCast.KeyOf(state, npc.Id), new(name, role, look), [.. lines]);
    }

    private static void Ask(GameState state, int playerId, NpcState npc, string line, IReadOnlyList<TalkOption> options)
    {
        Say(state, playerId, npc, [line]);
        var talk = RpgSimulation.GetDialogue(state, playerId)!;
        (talk.Menu, talk.Choices) = (new TalkMenu(npc.Id, options), [.. options.Select(o => o.Label)]);
    }
}
