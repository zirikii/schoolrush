namespace SchoolRush.Core;

/// <summary>What school life has put up in the hallway: the Honor Roll plaque by Dorm 204, and the planters by the doors.</summary>
public static class HallwayFittings
{
    /// <summary>The names in brass, one for each player who made the Honor Roll. Nobody is up there until they do.</summary>
    public static IReadOnlyList<string> NamesInBrass(GameState state) =>
        AcademicRecordSystem.IsOnHonorRoll(state) ? [.. state.Players.Take(2).Select(p => p.Name)] : [];

    /// <summary>A name as it is cut into a strip with room for so many letters: all of it, or as much as still reads as a name.</summary>
    public static string Engraved(string name, int room)
    {
        var words = name.ToUpperInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return "";
        string[] ways = [string.Join(' ', words), $"{words[0][0]}. {words[^1]}", words[0]];
        return ways.FirstOrDefault(w => w.Length <= room) ?? words[0][..room];
    }

    /// <summary>Where a gold star goes across the plaque, in its own pixels.</summary>
    public const int StarX = 49;

    /// <summary>
    /// What the two strips of the plaque say and where they are on it: a name on each, or one name and what it is there
    /// for. The Dean's List has a gold star beside it.
    /// </summary>
    public static IEnumerable<(string Text, int X, int Y, bool HasStar)> StripsOf(GameState state)
    {
        const int roomWithStar = 10, room = 12;
        var names = NamesInBrass(state);
        if (names.Count == 0) yield break;
        var second = names.Count > 1 ? names[1] : AcademicRecordSystem.Label(state.Grades.Honor);
        for (var i = 0; i < 2; i++)
        {
            var hasStar = state.Grades.Honor == HonorTier.DeansList && i < names.Count;
            yield return (Engraved(i == 0 ? names[0] : second, hasStar ? roomWithStar : room), 8, 20 + i * 12, hasStar);
        }
    }

    /// <summary>Uses the plaque or a planter, and returns whether it was one.</summary>
    internal static bool Interact(GameState state, PlayerState player, ZoneProp prop, List<SimSoundEvent> events)
    {
        switch (prop.Kind)
        {
            case PropKind.HonorPlaque:
                RpgSimulation.Describe(state, player.PlayerId, "Willow Creek Honor Roll", "Outside Dorm 204", ReadPlaque(state));
                break;
            case PropKind.BarePlanter:
                RpgSimulation.Describe(state, player.PlayerId, "Hallway Planter", "Classrooms & Hallway", FillPlanter(state, events));
                break;
            case PropKind.MarigoldPlanter:
                RpgSimulation.Describe(state, player.PlayerId, "Autumn Marigolds", "Hallway planter",
                    ["Grown twenty meters from here, by you. They smell of pepper and new pencils. Somebody has been watering them before you're up."]);
                break;
            case PropKind.LavenderPlanter:
                RpgSimulation.Describe(state, player.PlayerId, "Moonlight Lavender", "Hallway planter",
                    ["The whole corridor slows down when it walks past. Even Mr. Pembrook. You've cleared rooms with worse, and never one this nicely."]);
                break;
            default:
                return false;
        }
        events.Add(SimSoundEvent.Interact);
        return true;
    }

    private static List<string> ReadPlaque(GameState state)
    {
        var names = string.Join(" and ", state.Players.Select(p => p.Name));
        var (gpa, honor) = (AcademicRecordSystem.Gpa(state), state.Grades.Honor);
        var ahead = AcademicRecordSystem.NextTier(gpa) is { } next
            ? $"{AcademicRecordSystem.Label(next.Tier)} takes {next.Gpa:0.0}."
            : "It doesn't get any higher than that.";
        var terms = AcademicRecordSystem.TermsOnHonorRoll(state);
        List<string> pages = [$"{names}. Standing: {AcademicRecordSystem.Label(honor)}. Grade average so far this week: {gpa:0.0}. {ahead}"];
        pages.Add(honor switch
        {
            HonorTier.DeansList => $"There's a gold star beside it. {Terms(terms)} in brass. Every undercover course says never to leave your name on anything. You polish it with your sleeve.",
            HonorTier.HonorRoll => $"{Terms(terms)} in brass. It isn't your real name, and they aren't your real school days. You stand a little straighter all the same.",
            _ when terms > 0 => $"The strip has been unscrewed for now, but it hasn't been thrown away. {Terms(terms)} on the back of it, in pencil. Ms. Mercer keeps things.",
            _ => "Two empty strips, polished every Sunday. You've had your name on a warrant card and a locker. Never on a wall."
        });
        return pages;
    }

    private static string Terms(int count) => count == 1 ? "One term" : $"{count} terms";

    /// <summary>Puts in one harvest, of whatever there is most of. The last one brings Uncle Lou with the trays.</summary>
    private static List<string> FillPlanter(GameState state, List<SimSoundEvent> events)
    {
        var campus = state.Campus;
        var crop = state.Inventory
            .Where(i => i.Quantity > 0 && GardenSystem.Crops.Any(c => c.ItemId == i.ItemId))
            .MaxBy(i => i.Quantity);
        if (campus.HarvestsDonated < CampusUpgrades.HarvestsForPlanters)
        {
            var wanted = CampusUpgrades.HarvestsForPlanters - campus.HarvestsDonated;
            if (crop == null)
                return [$"Raked soil, and a card on a stick: \"THESE WANT CHEERING UP. {wanted} more from the School Garden, anything at all. - Lou\""];
            var label = crop.Label;
            SchoolLifeSystems.TakeInventoryItem(state, crop.ItemId);
            campus.HarvestsDonated++;
            AcademicRecordSystem.Earn(state, SubjectId.Agriculture, 3f);
            if (campus.HarvestsDonated < CampusUpgrades.HarvestsForPlanters)
                return [$"You leave one {label} for the planters. {campus.HarvestsDonated} of {CampusUpgrades.HarvestsForPlanters}. Somebody has drawn a small smile on the card."];
        }
        CampusUpgrades.Upgrade(state, CampusUpgradeKind.HallwayPlanters, events);
        return
        [
            "That's the last of it. A trolley squeaks. Uncle Lou comes round the corner behind so many flowers that you only see the mop.",
            "Marigolds by homeroom, lavender by the courtyard doors. \"Don't look at me, kid,\" says the lavender. \"You grew 'em.\""
        ];
    }
}
