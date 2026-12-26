namespace SchoolRush.Core;

public enum TalkAnswer
{
    Chat,
    /// <summary>Opens the bag at a page of presents.</summary>
    LookForGift,
    Give,
    /// <summary>Goes along with whatever they have been waiting to show the player.</summary>
    HeartEvent,
    /// <summary>The same, but the light has gone for today.</summary>
    AnotherDay,
    /// <summary>The same, or the question, but somebody is on stage right now.</summary>
    AfterTheShow,
    /// <summary>Hands over the pin.</summary>
    Confess,
    /// <summary>Would like to, but has no pin.</summary>
    AskAboutPins,
    AboutUs,
    SayHappy,
    StayFriends,
    /// <summary>Makes a pin at the garden crate.</summary>
    PressPin,
    OpenCrate,
    /// <summary>Asks where the two of them should go.</summary>
    PickPlace,
    GoOut,
    /// <summary>Settles who calls in the morning.</summary>
    Mornings,
    /// <summary>Goes round with Mr. Pembrook after curfew.</summary>
    WalkTheRound,
    Leave
}

public sealed record TalkOption(string Label, TalkAnswer Answer, string? ItemId = null, int Page = 0, DateSpot? Spot = null);

/// <summary>What the answers of a talk outside the story scenes do, and to whom. Nobody is there to talk to at the flower press.</summary>
public sealed record TalkMenu(NpcId? With, IReadOnlyList<TalkOption> Options);

/// <summary>Talking to one of the candidates: a hello with a few answers to pick from, the presents in the bag, and what they say back.</summary>
public static class RomanceTalk
{
    /// <summary>Few enough that the answers stay clear of the people talking.</summary>
    public const int GiftsPerPage = 4;

    /// <summary>
    /// The first answers of a talk. What they have been waiting to show the player comes on top, and the question comes after
    /// the everyday things. There are never more than five, one for each number key.
    /// </summary>
    public static void Open(GameState state, int playerId, NpcState npc)
    {
        if (RomanceDates.StartIfHere(state, playerId, npc)) return;
        var isOnHisRound = npc.Id == NpcId.MrPembrook && CurfewWalk.HasPass(state, playerId);
        var options = new List<TalkOption>();
        var next = RomanceEvents.Next(state, playerId, npc.Id);
        var isReadyToConfess = next == null && RomanceSystem.IsReadyToConfess(state, playerId, npc.Id);
        var waitsForTheShow = RomanceEvents.WaitsForTheShow(state) && (next != null || isReadyToConfess);
        // Everything else can wait for tomorrow, and his round can't.
        if (isOnHisRound && CurfewWalk.CanAsk(state, playerId)) options.Add(new("\"Room for two on your round?\"", TalkAnswer.WalkTheRound));
        if (waitsForTheShow) options.Add(new("\"After the recital, then?\"", TalkAnswer.AfterTheShow));
        else if (next != null) options.Add(RomanceEvents.IsTooLate(state, next) ? new($"\"Another day, then?\" (before {next.Before}:00)", TalkAnswer.AnotherDay) : new(next.Invitation, TalkAnswer.HeartEvent));
        var isWaiting = options.Count > 0;
        options.Add(new("Chat for a while", TalkAnswer.Chat));
        options.Add(new($"Give a present ({PresentsLeft(state, playerId, npc.Id)})", TalkAnswer.LookForGift));
        // Nothing on campus is open after curfew.
        if (!isOnHisRound && RomanceDates.CanEverAsk(state, playerId, npc.Id))
        {
            var ask = RomanceSystem.BondWith(state, playerId, npc.Id) is Bond.Partner or Bond.Sweetheart ? "Go on a date" : "Spend some time together";
            options.Add(new(RomanceDates.WhyNotNow(state, playerId, npc.Id) is { } not ? $"{ask} ({not})" : ask, TalkAnswer.PickPlace));
        }
        if (isReadyToConfess && !waitsForTheShow)
            options.Add(BlossomPins.InTheBag(state) > 0 ? new($"Give the {RomanceSystem.ConfessionItemLabel}", TalkAnswer.Confess) : new("Tell them how you feel (takes a blossom pin)", TalkAnswer.AskAboutPins));
        if (!isWaiting && RomanceSystem.IsPartner(state, playerId, npc.Id)) options.Add(new("Talk about the two of you", TalkAnswer.AboutUs));
        options.Add(new("Goodbye", TalkAnswer.Leave));
        Ask(state, playerId, npc, RomanceCatalog.Greeting(npc.Id, RomanceSystem.BondWith(state, playerId, npc.Id)), options);
    }

    /// <summary>The flower press beside the seed crate. It is only offered when a pin can be made, so the crate's own window is never a question away without a reason.</summary>
    public static void OpenFlowerPress(GameState state, int playerId)
    {
        RpgSimulation.Describe(state, playerId, "Seed & Produce Crate", "School Garden",
            ["Seed packets along the back, yesterday's picking in front. Beside them is a flower press, just big enough for a pin."]);
        Offer(state, playerId, null,
        [
            new("Open the crate", TalkAnswer.OpenCrate),
            new($"Press a blossom pin (${BlossomPins.PressCost}, chamomile, lavender)", TalkAnswer.PressPin),
            new("Leave it", TalkAnswer.Leave)
        ]);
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
        var picked = menu.Options[talk.ChoiceIndex];
        events.Add(SimSoundEvent.Interact);
        state.ActiveDialogueByPlayer[playerId] = null;
        if (menu.With is not { } with)
        {
            PickAtTheCrate(state, playerId, picked.Answer, events);
            return;
        }
        var npc = state.Npcs.First(n => n.Id == with);
        switch (picked.Answer)
        {
            // In co-op the other player may have gone on stage since the answers came up.
            case TalkAnswer.AfterTheShow:
            case TalkAnswer.HeartEvent or TalkAnswer.Confess when RomanceEvents.WaitsForTheShow(state):
                RpgSimulation.Describe(state, playerId, "After the Recital", npc.Name, [$"Somebody is on stage, and this deserves the quiet. {npc.Name} will be here when the last song is over."]);
                break;
            case TalkAnswer.HeartEvent:
                RomanceEvents.Begin(state, playerId, npc.Id);
                break;
            case TalkAnswer.AnotherDay:
                RpgSimulation.Describe(state, playerId, "Another Day", npc.Name, [$"It has got too late for that today. {npc.Name} will be just as ready tomorrow, and there is no hurry at all."]);
                break;
            case TalkAnswer.Confess:
                // In co-op the other player may have given the last pin away in the meantime.
                if (!RomanceSystem.Apply(state, playerId, new RomanceRequest { Action = RomanceAction.Confess, With = npc.Id }, events)) SayWherePinsAre(state, playerId, npc);
                break;
            case TalkAnswer.AskAboutPins:
                SayWherePinsAre(state, playerId, npc);
                break;
            case TalkAnswer.AboutUs:
                Ask(state, playerId, npc, RomanceCatalog.AboutUs(npc.Id),
                [
                    new("\"I'm happy. I just wanted to say so.\"", TalkAnswer.SayHappy),
                    .. Mornings(state, playerId, npc.Id),
                    new("\"Let's stay close friends.\"", TalkAnswer.StayFriends),
                    new("Never mind", TalkAnswer.Leave)
                ]);
                break;
            case TalkAnswer.SayHappy:
                Say(state, playerId, npc, [RomanceCatalog.GladToHearIt(npc.Id)]);
                break;
            case TalkAnswer.StayFriends:
                RomanceSystem.Apply(state, playerId, new RomanceRequest { Action = RomanceAction.StepBackToFriends, With = npc.Id }, events);
                break;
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
            case TalkAnswer.WalkTheRound:
                RomanceSystem.Apply(state, playerId, new RomanceRequest { Action = RomanceAction.WalkTheRound, With = npc.Id }, events);
                break;
            case TalkAnswer.Leave:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(talk), picked.Answer, null);
        }
    }

    /// <summary>With only one partner there are no turns to take.</summary>
    private static IEnumerable<TalkOption> Mornings(GameState state, int playerId, NpcId id)
    {
        var romance = state.Romance.Players[playerId];
        if (romance.PartnerOrder.Count > 1) yield return new(romance.PinnedMorningHelper == id ? "\"Take turns with the mornings again.\"" : "\"Would you always have the mornings?\"", TalkAnswer.Mornings);
    }

    private static void PickAtTheCrate(GameState state, int playerId, TalkAnswer answer, List<SimSoundEvent> events)
    {
        if (answer == TalkAnswer.OpenCrate || answer == TalkAnswer.PressPin && !BlossomPins.Press(state, events))
        {
            GardenSystem.OpenWindow(state, playerId, ActivityKind.SeedCrate);
            return;
        }
        if (answer != TalkAnswer.PressPin) return;
        RpgSimulation.Describe(state, playerId, RomanceSystem.ConfessionItemLabel, "School Garden",
            ["You turn the little brass screw and count to a hundred. When you open the press there is a flower on a pin, flat as a stamp and twice as pretty."]);
    }

    private static void SayWherePinsAre(GameState state, int playerId, NpcState npc)
    {
        var price = SchoolLifeSystems.GetEffectivePrice(state, SchoolLifeSystems.BlackMarketCatalog.First(i => i.ItemId == RomanceSystem.ConfessionItemId));
        RpgSimulation.Describe(state, playerId, "The Right Words", npc.Name,
        [
            $"In Willow Creek you say it with a pressed blossom on a pin. Tessa can get you one for ${price}. Or bring the School Garden crate one chamomile, one lavender and ${BlossomPins.PressCost}, and press your own."
        ]);
    }

    /// <summary>What Mr. Pembrook says from the doorway of a room he has no intention of inspecting.</summary>
    internal static void SayPassed(GameState state, int playerId, NpcState npc) => Say(state, playerId, npc,
    [
        (state.Clock.DayNumber / 3 % 3) switch
        {
            0 => "Inspection. ...No, no, don't get up. I know exactly what I should find in here, and I would much rather have found you.",
            1 => "Dormitory inspection! I see one bed, one desk and one reason to come up the stairs. That is a pass.",
            _ => "I am here to inspect the room. The room is splendid. I have not looked at it. Carry on, my dear."
        }
    ]);

    internal static void SayStillFriends(GameState state, int playerId, NpcState npc) => Say(state, playerId, npc, [RomanceCatalog.StillFriends(npc.Id)]);

    /// <summary>The words of a chat. They change with the day, so there is something new every morning.</summary>
    internal static void SayChat(GameState state, int playerId, NpcState npc)
    {
        var lines = RomanceCatalog.Chats(npc.Id, RomanceSystem.BondWith(state, playerId, npc.Id));
        Say(state, playerId, npc, [CampusChatter.LineFor(state, playerId, npc.Id) ?? lines[state.Clock.DayNumber % lines.Count]]);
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
                "after the recital" => "Somebody is on stage. Ask again when the last song is over.",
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
        Offer(state, playerId, npc.Id, options);
    }

    /// <summary>Hangs answers on the line that is up.</summary>
    private static void Offer(GameState state, int playerId, NpcId? with, IReadOnlyList<TalkOption> options)
    {
        var talk = RpgSimulation.GetDialogue(state, playerId)!;
        (talk.Menu, talk.Choices) = (new TalkMenu(with, options), [.. options.Select(o => o.Label)]);
    }
}
