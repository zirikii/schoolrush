using SchoolRush.Core;
using Xunit;
using static SchoolRush.Tests.CampusDateTests;

namespace SchoolRush.Tests;

/// <summary>What being together does for a player: a full front row, a hand in the morning, and something to keep in the dorm.</summary>
public class PartnerPerkTests
{
    private static readonly RpgInputState Nothing = new(HotbarSelect: -1);

    private static GameState With(params NpcId[] partners)
    {
        var state = OnATuesday(16, 0);
        foreach (var id in partners) RomanceSystem.SetHearts(state, 0, id, 9);
        return state;
    }

    private static bool PlayARecital(GameState state, float accuracy) =>
        MusicSystem.Apply(state, 0, new MusicRequest { Action = MusicAction.FinishRecital, Accuracy = accuracy }, []);

    // Recitals

    [Fact]
    public void EveryPartnerMakesTheNotesALittleKinderUpToALimit()
    {
        Assert.Equal([0f, 0.08f, 0.10f, 0.12f, 0.14f, 0.14f], Enumerable.Range(0, 6).Select(n => MathF.Round(RecitalCheering.Forgiveness(n), 3)));
        Assert.Equal(0.8f, RecitalCheering.Forgive(With(), 0.8f));
        Assert.Equal(0.8f + 0.2f * 0.14f, RecitalCheering.Forgive(With([.. RomanceSystem.Candidates]), 0.8f), 4);
        Assert.Equal(1f, RecitalCheering.Forgive(With([.. RomanceSystem.Candidates]), 1f), 4);
    }

    [Fact]
    public void AllFourComeInThroughTheDoorAndFillTheFrontRow()
    {
        var state = With([.. RomanceSystem.Candidates]);
        CampusPlaces.Go(state, ZoneId.MusicRoom);
        state.Music.Readiness = 100f;
        var before = RomanceSystem.Candidates.ToDictionary(id => id, id => (Find(state, id).Zone, Find(state, id).WorldX, Find(state, id).WorldY));
        for (var i = 0; i < 30 * 45 && !RomanceSystem.Candidates.All(id => Find(state, id).Seated); i++)
        {
            Step(state, Nothing);
            foreach (var id in RomanceSystem.Candidates)
            {
                var npc = Find(state, id);
                var (zone, x, y) = before[id];
                before[id] = (npc.Zone, npc.WorldX, npc.WorldY);
                if (zone != ZoneId.MusicRoom || npc.Zone != zone || npc.Seated) continue;
                Assert.True(CombatSystem.Hypot(npc.WorldX - x, npc.WorldY - y) < 0.25f, $"{id} jumped");
                Assert.All(RomanceSystem.Candidates.Where(o => o != id && Find(state, o) is { Zone: ZoneId.MusicRoom, Seated: false }),
                    o => Assert.True(CombatSystem.Hypot(npc.WorldX - Find(state, o).WorldX, npc.WorldY - Find(state, o).WorldY) > 0.3f, $"{id} walked through {o}"));
            }
        }
        for (var i = 0; i < 4; i++)
        {
            var (npc, seat) = (Find(state, state.Romance.Players[0].PartnerOrder[i]), MusicRoom.Seats[i]);
            Assert.Equal((seat.Zone, seat.X, seat.Y, Direction.N, true), (npc.Zone, npc.WorldX, npc.WorldY, npc.Facing, npc.Seated));
        }

        var points = RomanceSystem.Candidates.ToDictionary(id => id, id => RomanceSystem.Of(state, 0, id).Points);
        // 84 of 100 is Silver for somebody playing to empty chairs.
        Assert.Equal(RecitalMedal.Silver, MusicSystem.MedalFor(0.84f));
        Assert.True(PlayARecital(state, 0.84f));
        Assert.Equal(RecitalMedal.Gold, state.Music.Ribbons[^1].Medal);
        Assert.All(RomanceSystem.Candidates, id => Assert.Equal(points[id] + RecitalCheering.Points, RomanceSystem.Of(state, 0, id).Points));
        Assert.True(state.Callouts.Count >= 4);

        for (var i = 0; i < 30 * 60; i++) Step(state, Nothing);
        Assert.All(RomanceSystem.Candidates, id => Assert.False(Find(state, id).Seated, $"{id} never went home"));
        Assert.All(RomanceSystem.Candidates, id => Assert.Equal(WillowCreekWorld.ScheduledPlacement(id, state).Zone, Find(state, id).Zone));
    }

    [Fact]
    public void NobodyComesToAPracticeOrToSomebodyElsesDate()
    {
        var state = With(NpcId.Clara, NpcId.Julian);
        CampusPlaces.Go(state, ZoneId.MusicRoom);
        state.Music.Readiness = MusicSystem.ReadyForRecital - 1f;
        Assert.True(RecitalCheering.SeatFor(state, NpcId.Clara) == null);
        state.Music.Readiness = 100f;
        Assert.True(RecitalCheering.SeatFor(state, NpcId.Clara) != null);
        Assert.True(RecitalCheering.SeatFor(state, NpcId.MsMercer) == null);
        Assert.True(RecitalCheering.SeatFor(state, NpcId.Danny) == null);
        RomanceDates.Start(state, 0, NpcId.Julian, DateSpot.MusicDuet);
        Assert.True(RecitalCheering.SeatFor(state, NpcId.Clara) == null);
        state.Scene = null;
        CampusPlaces.Go(state, ZoneId.Courtyard);
        Assert.True(RecitalCheering.SeatFor(state, NpcId.Clara) == null);
    }

    [Fact]
    public void ARecitalWithNoPartnersIsStillARecital()
    {
        var state = With();
        CampusPlaces.Go(state, ZoneId.MusicRoom);
        state.Music.Readiness = 100f;
        Assert.True(PlayARecital(state, 0.84f));
        Assert.Equal((RecitalMedal.Silver, 0f), (state.Music.Ribbons[^1].Medal, state.Romance.Applause));
    }

    // Mornings

    [Fact]
    public void MorePartnersMakeAVisitLikelierAndThereIsNeverMoreThanOne()
    {
        Assert.Equal([0, 35, 50, 65, 80], Enumerable.Range(0, 5).Select(MorningHelp.ChanceFor));
        const int days = 4000;
        for (var partners = 0; partners <= 4; partners++)
        {
            var share = Enumerable.Range(1, days).Count(day => MorningHelp.Roll(day, 0) < MorningHelp.ChanceFor(partners)) * 100f / days;
            Assert.InRange(share, MorningHelp.ChanceFor(partners) - 3f, MorningHelp.ChanceFor(partners) + 3f);
        }

        var state = OnATuesday(7, 10, MultiplayerMode.Host);
        foreach (var id in RomanceSystem.Candidates) RomanceSystem.SetHearts(state, 1, id, 10);
        state.GetPlayer(1).IsConnected = true;
        var visited = new int[2];
        for (var day = 10; day < 210; day++)
        {
            state.Clock.DayNumber = day;
            MorningHelp.StartNewDay(state);
            Assert.True(state.Romance.Players.Values.Count(p => p.Visit != null) <= 1);
            foreach (var player in new[] { 0, 1 }) if (state.Romance.Players[player].Visit != null) visited[player]++;
        }
        Assert.True(visited.Min() > 60, $"{visited[0]} and {visited[1]} are not fair turns");
    }

    [Fact]
    public void TheyTakeTurnsUnlessOneIsAskedForInParticular()
    {
        var state = With([.. RomanceSystem.Candidates]);
        CampusPlaces.Go(state, ZoneId.DormRoom);
        NpcId Morning()
        {
            var helper = MorningHelp.NextHelper(state, 0)!.Value;
            MorningHelp.Send(state, 0);
            Step(state, Nothing);
            Assert.True(state.Romance.Players[0].Visit == null);
            Assert.Equal(SceneCast.KeyOf(state, helper), RpgSimulation.GetDialogue(state, 0)!.Who!);
            state.ActiveDialogueByPlayer.Clear();
            state.Clock.DayNumber++;
            return helper;
        }

        var order = state.Romance.Players[0].PartnerOrder;
        Assert.Equal([.. order, .. order], Enumerable.Range(0, 8).Select(_ => Morning()).ToList());
        Morning();
        Assert.True(MorningHelp.TogglePin(state, 0, NpcId.Clara));
        Assert.Equal([NpcId.Clara, NpcId.Clara], new[] { Morning(), Morning() });
        Assert.False(MorningHelp.TogglePin(state, 0, NpcId.Clara));
        Assert.Equal(order[1], Morning());

        MorningHelp.TogglePin(state, 0, NpcId.Clara);
        RomanceSystem.StepBackToFriends(state, 0, NpcId.Clara);
        Assert.True(state.Romance.Players[0].PinnedMorningHelper == null);
    }

    [Fact]
    public void EachOfThemHelpsInTheirOwnWay()
    {
        GameState After(NpcId id, Action<GameState>? prepare = null)
        {
            var state = With(id);
            CampusPlaces.Go(state, ZoneId.DormRoom);
            prepare?.Invoke(state);
            MorningHelp.Send(state, 0);
            Step(state, Nothing);
            var note = RpgSimulation.GetDialogue(state, 0)!.CurrentText;
            Assert.True(DialogueLayout.Wrap(note, DialogueLayout.TextChars).Count <= DialogueLayout.TextLines, note);
            return state;
        }

        Assert.Equal(20 + MorningHelp.StudySheetKnowledge, After(NpcId.MsMercer, s => s.SchoolLife.Knowledge = 20).SchoolLife.Knowledge);

        var tea = After(NpcId.MrPembrook, s => (s.LocalPlayer.Stamina, s.LocalPlayer.MaxStamina) = (100f, 100f));
        Assert.Equal((125f, 125f), (tea.LocalPlayer.Stamina, tea.LocalPlayer.MaxStamina));

        void Plant(GameState s)
        {
            CampusUpgrades.SetTier(s, CampusUpgradeKind.GardenBeds, 3);
            foreach (var plot in s.Garden.Plots) (plot.Crop, plot.Watered) = (CropKind.SunBerry, false);
        }
        var garden = After(NpcId.Clara, Plant);
        Assert.Equal(MorningHelp.PlotsWatered, garden.Garden.Plots.Count(p => p.Watered));
        Assert.False(garden.Animals.TroughFilled);
        Assert.Single(garden.Inventory, i => i.ItemId is "sun_berry" or RomanceCatalog.FreshEggId);
        Assert.True(After(NpcId.Clara).Animals.TroughFilled, "with nothing to water she feeds the animals");

        var tuned = After(NpcId.Julian);
        Assert.True(MorningHelp.IsTuned(tuned));
        var plain = With();
        foreach (var state in new[] { tuned, plain })
        {
            state.ActiveDialogueByPlayer.Clear();
            CampusPlaces.Go(state, ZoneId.MusicRoom);
            Assert.True(MusicSystem.Apply(state, 0, new MusicRequest { Action = MusicAction.FinishPractice, Accuracy = 1f }, []));
        }
        Assert.Equal(plain.Music.Songs[default].Mastery * MorningHelp.TunedMastery, tuned.Music.Songs[default].Mastery, 2);
        tuned.Clock.DayNumber++;
        Assert.False(MorningHelp.IsTuned(tuned));
    }

    [Fact]
    public void TheOfficeBelievesOneAlibiADayFromEitherOfThem()
    {
        var state = With(NpcId.MsMercer, NpcId.Julian);
        CampusPlaces.Go(state, ZoneId.DormRoom);
        state.Suspicion = 60f;
        MorningHelp.Send(state, 0);
        Step(state, Nothing);
        var after = state.Suspicion;
        Assert.InRange(after, 49f, 50f);
        Assert.False(MorningHelp.VouchFor(state, 0));
        state.ActiveDialogueByPlayer.Clear();
        MorningHelp.Send(state, 0);
        Step(state, Nothing);
        Assert.InRange(state.Suspicion, after - 0.5f, after);

        state.Clock.DayNumber++;
        RomancePresets.Visit(state, NpcId.Julian);
        state.ActiveDialogueByPlayer.Clear();
        var before = state.Suspicion;
        Step(state, new(InteractPressed: true, HotbarSelect: -1));
        Assert.InRange(before - state.Suspicion, MorningHelp.AlibiCalm - 0.5f, MorningHelp.AlibiCalm + 0.5f);
    }

    [Fact]
    public void TheNoteWaitsUntilThePlayerIsHomeAndFreeAndIsStaleTheNextDay()
    {
        var state = With(NpcId.Clara);
        CampusPlaces.Go(state, ZoneId.Courtyard);
        MorningHelp.Send(state, 0);
        Step(state, Nothing);
        Assert.True(state.Romance.Players[0].Visit != null);
        state.Clock.DayNumber++;
        CampusPlaces.Go(state, ZoneId.DormRoom);
        Step(state, Nothing);
        Assert.True(state.Romance.Players[0].Visit == null);
        Assert.False(RpgSimulation.HasActiveDialogue(state, 0));
    }

    [Fact]
    public void ANightInBedCanEndWithANoteByTheDoor()
    {
        var notes = 0;
        for (var day = 9; day < 29; day++)
        {
            var state = With([.. RomanceSystem.Candidates]);
            CampusPlaces.Go(state, ZoneId.DormRoom);
            (state.Clock.DayNumber, state.Clock.MinuteOfDay) = (day, 21 * 60);
            RpgSimulation.Sleep(state, 0, []);
            for (var i = 0; i < 120 && state.Scene == null && !RpgSimulation.HasActiveDialogue(state, 0); i++) Step(state, Nothing);
            if (RpgSimulation.GetDialogue(state, 0)?.Role == "A note by the door") notes++;
        }
        Assert.InRange(notes, 10, 20);
    }

    // Keepsakes

    [Fact]
    public void TenHeartsWithAPartnerComeWithSomethingToKeep()
    {
        foreach (var keepsake in DormKeepsakes.All)
        {
            var state = With(keepsake.From);
            CampusPlaces.Go(state, ZoneId.DormRoom);
            Assert.False(DormKeepsakes.IsOwned(state, keepsake));
            Assert.False(DormCustomization.TryPlaceItem(state, keepsake.Kind, 9, 9, out var why));
            Assert.Contains("10 hearts", why, StringComparison.Ordinal);

            RomanceSystem.AddPoints(state, 0, keepsake.From, RomanceSystem.MaxPoints, null);
            Assert.True(DormKeepsakes.IsOwned(state, keepsake));
            Assert.Contains("+Keepsake", state.ToastMessage!, StringComparison.Ordinal);
            RomanceSystem.StepBackToFriends(state, 0, keepsake.From);
            Assert.True(DormKeepsakes.IsOwned(SaveSystem.Deserialize(SaveSystem.Serialize(state))!, keepsake), "a present is a present");
        }
    }

    [Fact]
    public void AllFourStandInTheRoomTogetherOnce()
    {
        var state = OnATuesday(16, 10);
        CampusPlaces.Go(state, ZoneId.DormRoom);
        var cozy = DormCustomization.ComputeCozyRating(state);
        var x = 6;
        foreach (var keepsake in DormKeepsakes.All)
        {
            Assert.True(DormCustomization.TryPlaceItem(state, keepsake.Kind, x, 8, out var message), message);
            Assert.False(DormCustomization.TryPlaceItem(state, keepsake.Kind, x, 9, out _), "there is only one");
            x += 2;
        }
        Assert.Equal(cozy + 12, DormCustomization.ComputeCozyRating(state));

        var zone = WillowCreekWorld.GetZone(ZoneId.DormRoom);
        var props = PropLayout.For(zone, state);
        foreach (var keepsake in DormKeepsakes.All)
        {
            var prop = props.Single(p => p.Kind == keepsake.Kind);
            Assert.Single(prop.Colliders);
            Assert.True(ZoneCollision.FeetBlocked(zone, prop.CenterX, prop.TileY + 0.3f, ZoneCollision.GetColliders(zone, state)), $"{keepsake.Label} can be walked through");
            (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY, state.LocalPlayer.Facing) = (prop.CenterX, prop.TileY + 1.0f, Direction.N);
            state.ActiveDialogueByPlayer.Clear();
            RpgSimulation.Interact(state, 0, []);
            Assert.Equal(keepsake.Label, RpgSimulation.GetDialogue(state, 0)!.Speaker);
        }

        var loaded = SaveSystem.Deserialize(SaveSystem.Serialize(state))!;
        Assert.All(DormKeepsakes.All, k => Assert.True(DormKeepsakes.IsPlaced(loaded, k.Kind)));
    }

    [Fact]
    public void TheEditorOnlyOffersWhatThereIsToPutDown()
    {
        static List<PropKind> Offered(GameState state)
        {
            var kinds = new List<PropKind>();
            for (var (i, n) = (0, 0); n < 20; n++) kinds.Add(DormCustomization.PlaceableSpecs[i = DormCustomization.NextItem(state, i)].Kind);
            return [.. kinds.Distinct().Where(k => DormKeepsakes.Of(k) != null)];
        }

        var state = With(NpcId.Clara);
        CampusPlaces.Go(state, ZoneId.DormRoom);
        Assert.Empty(Offered(state));
        RomanceSystem.SetHearts(state, 0, NpcId.Clara, 10);
        Assert.Equal([PropKind.HerbariumEasel], Offered(state));
        Assert.True(DormCustomization.TryPlaceItem(state, PropKind.HerbariumEasel, 9, 9, out _));
        Assert.Empty(Offered(state));
    }

    [Fact]
    public void EachOneHelpsForAsLongAsItStandsThere()
    {
        var state = OnATuesday(16, 10);
        CampusPlaces.Go(state, ZoneId.DormRoom);
        var stamina = DormCustomization.MorningStaminaBonus(state);
        Assert.Equal((100, 100, 1, 1f), (DormKeepsakes.Boosted(state, SkillId.Academics, 100), DormKeepsakes.Boosted(state, SkillId.Charm, 100), DormKeepsakes.Yield(state, 10), DormKeepsakes.MusicPoints(state)));
        var x = 6;
        foreach (var keepsake in DormKeepsakes.All)
        {
            Assert.True(DormCustomization.TryPlaceItem(state, keepsake.Kind, x, 8, out var message), message);
            x += 2;
        }
        Assert.Equal((110, 110, 100), (DormKeepsakes.Boosted(state, SkillId.Academics, 100), DormKeepsakes.Boosted(state, SkillId.Charm, 100), DormKeepsakes.Boosted(state, SkillId.Combat, 100)));
        Assert.Equal((1.1f, 1.1f), (DormKeepsakes.MusicPoints(state), DormKeepsakes.HarvestValue(state)));
        Assert.Equal(22, Enumerable.Range(1, 20).Sum(n => DormKeepsakes.Yield(state, n)));
        Assert.True(DormCustomization.MorningStaminaBonus(state) >= stamina + DormKeepsakes.TeasetStamina);
        Assert.True(DormCustomization.MorningStaminaBonus(state) <= 35f + DormKeepsakes.TeasetStamina);

        state.DormDecor.RemoveAll(d => d.Kind == PropKind.InkwellTable);
        Assert.Equal(100, DormKeepsakes.Boosted(state, SkillId.Academics, 100));
    }

    [Fact]
    public void AGuestSeesTheRoomAndCanFurnishIt()
    {
        var host = OnATuesday(16, 10, MultiplayerMode.Host);
        CampusPlaces.Go(host, ZoneId.DormRoom);
        var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");
        Assert.True(DormCustomization.TryPlaceItem(host, PropKind.TeasetTable, 9, 9, out _));
        MorningHelp.TogglePin(host, 0, NpcId.Julian);
        Protocol.Decode(Protocol.Encode(new NetMessage { Type = "state_snapshot", Snapshot = RpgSnapshot.Pack(host) }))!.Snapshot!.ApplyToGuest(guest);
        Assert.True(DormKeepsakes.IsPlaced(guest, PropKind.TeasetTable));
        Assert.All(DormKeepsakes.All, k => Assert.True(DormKeepsakes.IsOwned(guest, k), k.Label));
        Assert.Equal(NpcId.Julian, guest.Romance.Players[0].PinnedMorningHelper);
    }

    // Saves and the playtest menu

    [Fact]
    public void ADamagedPlanOrVisitIsForgotten()
    {
        var state = With(NpcId.Clara);
        var mine = state.Romance.Players[0];
        mine.Plan = new DatePlan { With = NpcId.Danny, Spot = DateSpot.RooftopTea, Day = state.Clock.DayNumber };
        mine.Visit = new MorningVisit { Helper = NpcId.Julian, Day = state.Clock.DayNumber };
        (mine.PinnedMorningHelper, mine.NextHelper) = (NpcId.MsMercer, -7);
        mine.Candidates[NpcId.Clara].Dates = null!;
        mine.Candidates[NpcId.Julian].Dates = new() { [(DateSpot)77] = 3, [DateSpot.MusicDuet] = 2 };
        RomanceSystem.Repair(state);
        Assert.Equal((null, null, null, 0), (mine.Plan, mine.Visit, mine.PinnedMorningHelper, mine.NextHelper));
        Assert.Empty(mine.Candidates[NpcId.Clara].Dates);
        Assert.Equal([DateSpot.MusicDuet], mine.Candidates[NpcId.Julian].Dates.Keys);
    }

    [Fact]
    public void TheMenuBringsHelpAndFillsTheFrontRow()
    {
        var state = With();
        Action? Shortcut(string name) => RomancePresets.Outings(state).Single(o => o.Name == name).Run;
        Assert.True(Shortcut("morning-help") == null);
        Assert.True(Shortcut("front-row") == null);
        Assert.All(RomancePresets.Outings(null), o => Assert.True(o.Run == null));

        RomancePresets.All.Single(p => p.Name == "all-partners").Run(state);
        Assert.All(DormKeepsakes.All, k => Assert.True(DormKeepsakes.IsOwned(state, k)));
        Shortcut("morning-help")!();
        Step(state, Nothing);
        Assert.Equal("A note by the door", RpgSimulation.GetDialogue(state, 0)!.Role);
        Assert.True(Shortcut("recital") == null);
        Shortcut("front-row")!();
        for (var i = 0; i < 30 * 45; i++) Step(state, Nothing);
        Assert.All(RomanceSystem.Candidates, id => Assert.True(Find(state, id).Seated, $"{id} has no seat, but is at {Find(state, id).Zone} ({Find(state, id).WorldX}, {Find(state, id).WorldY}) after {Find(state, id).WalkSeconds}s, {state.Clock.Hour}:00"));
        Shortcut("recital")!();
        Assert.Equal(RecitalMedal.Silver, state.Music.Ribbons[^1].Medal);
    }
}
