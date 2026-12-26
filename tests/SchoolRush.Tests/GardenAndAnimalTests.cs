using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

/// <summary>A working day in the School Garden: growing, selling and giving, the pen and its animals, and what each upgrade changes.</summary>
public class GardenAndAnimalTests
{
    private const float Dt = 1f / 60f;
    private static readonly ZoneDefinition Garden = WillowCreekWorld.GetZone(ZoneId.SchoolGarden);

    private static GameState InTheGarden(float x = 4.5f, float y = 12f, Direction facing = Direction.N, string preset = "fresh")
    {
        var state = RpgSimulation.CreateNewCampaign();
        state.Scene = null;
        GardenPresets.All.First(p => p.Id == preset).Apply(state);
        Stand(state, x, y, facing);
        return state;
    }

    private static void Stand(GameState state, float x, float y, Direction facing) =>
        (state.LocalPlayer.Zone, state.LocalPlayer.WorldX, state.LocalPlayer.WorldY, state.LocalPlayer.Facing) = (ZoneId.SchoolGarden, x, y, facing);

    private static List<SimSoundEvent> Hold(GameState state, RpgInputState keys, float seconds = Dt, Action? each = null)
    {
        var events = new List<SimSoundEvent>();
        for (var t = 0f; t < seconds; t += Dt)
        {
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = keys }, Dt, events);
            each?.Invoke();
        }
        return events;
    }

    private static List<SimSoundEvent> Press(GameState state) => Hold(state, new RpgInputState(InteractPressed: true, HotbarSelect: -1));

    private static bool Ask(GameState state, GardenRequest request) => GardenSystem.Apply(state, 0, request);

    private static void Put(GameState state, string itemId, int quantity) => SchoolLifeSystems.AddInventoryItem(state, itemId, GardenShop.Good(itemId)!.Label, "", quantity, isContraband: false);

    private static InteractablePrompt? InReach(GameState state) => RpgSimulation.FindNearbyInteractable(state, 0);

    /// <summary>Every place the player can stand, with every way to face.</summary>
    private static IEnumerable<(float X, float Y, Direction Facing)> Spots(GameState state)
    {
        var colliders = ZoneCollision.GetColliders(Garden, state);
        var reach = ZoneCollision.Distances(Garden, ZoneCollision.NavGrid(Garden, colliders), ZoneCollision.FootTile(Garden, Garden.DefaultSpawnX, Garden.DefaultSpawnY));
        for (var y = 1; y < Garden.Height; y++)
        {
            for (var x = 1; x < Garden.Width; x++)
            {
                if (reach[x, y] < 0) continue;
                foreach (var facing in Enum.GetValues<Direction>()) yield return (x + 0.5f, WorldGeometry.WorldYForFoot(y + 0.5f), facing);
            }
        }
    }

    [Fact]
    public void OneButtonPlantsWatersAndPicks()
    {
        var state = InTheGarden();
        state.Garden.WateringCan = 3;
        Assert.Equal((4, "[Space] Plant Sweet Radish"), (InReach(state)?.Plot, InReach(state)!.Label));
        Hold(state, new RpgInputState(HotbarSelect: 2));
        Assert.Contains(SimSoundEvent.SeedPlanted, Press(state));
        Assert.Equal(CropKind.WillowChamomile, state.Garden.Plots[4].Crop);
        Assert.Equal("[Space] Water Willow Chamomile", InReach(state)!.Label);
        Assert.Contains(SimSoundEvent.WaterPour, Press(state));
        Assert.Equal((true, 2), (state.Garden.Plots[4].Watered, state.Garden.WateringCan));

        for (var i = 0; i < 3; i++) (state.Garden.Plots[i].Crop, state.Garden.Plots[i].Watered) = (CropKind.SweetRadish, true);
        state.Garden.Plots[4].DaysGrown = 3;
        Assert.Equal("[Space] Pick Willow Chamomile", InReach(state)!.Label);
        Assert.Contains(SimSoundEvent.HarvestPop, Press(state));
        Assert.Equal((1, null), (GardenShop.CountOf(state, "willow_chamomile"), state.Garden.Plots[4].Crop));
    }

    [Fact]
    public void ADryPlantAndAnEmptyCanSayWhereTheWaterIs()
    {
        var state = InTheGarden();
        foreach (var plot in state.Garden.Plots.Take(6)) plot.Crop = CropKind.SunBerry;
        Press(state);
        Assert.Contains("can is empty", RpgSimulation.GetDialogue(state, 0)!.Pages[0]);
    }

    [Fact]
    public void EveryPlotCanBeTendedFromOpenGroundAtEveryTier()
    {
        for (var tier = 1; tier <= 3; tier++)
        {
            var state = InTheGarden();
            CampusUpgrades.SetTier(state, CampusUpgradeKind.GardenBeds, tier);
            var found = new HashSet<int>();
            foreach (var (x, y, facing) in Spots(state))
            {
                Stand(state, x, y, facing);
                if (InReach(state)?.Plot is { } plot) found.Add(plot);
            }
            Assert.Equal(Enumerable.Range(0, GardenSystem.PlotCount).Where(i => GardenSystem.IsOpen(state, i)), found.Order());
            Assert.Equal(tier == 1 ? 12 : 18, found.Count);
        }
    }

    [Fact]
    public void EveryCropIsSeenAtAllFourStages()
    {
        foreach (var crop in GardenSystem.Crops)
        {
            var state = InTheGarden();
            var plot = state.Garden.Plots[0];
            plot.Crop = crop.Kind;
            var seen = new List<CropStage>();
            for (var day = 0; day <= crop.Days; day++)
            {
                seen.Add(GardenSystem.StageOf(state, 0));
                plot.Watered = true;
                seen.Add(GardenSystem.StageOf(state, 0));
                CozyLife.StartNewDay(state);
            }
            Assert.Equal(Enum.GetValues<CropStage>(), seen.Distinct());
        }
    }

    [Fact]
    public void ABushIsPickedAgainWithoutGoingBackToSeed()
    {
        var state = InTheGarden();
        var plot = state.Garden.Plots[4];
        (plot.Crop, plot.DaysGrown) = (CropKind.SunBerry, 3);
        for (var pick = 1; pick <= 3; pick++)
        {
            Assert.True(Ask(state, new() { Action = GardenAction.Harvest, Plot = 4 }));
            Assert.Equal((pick, CropStage.Budding), (GardenShop.CountOf(state, "sun_berry"), GardenSystem.StageOf(state, 4)));
            for (var day = 0; day < 2; day++)
            {
                plot.Watered = true;
                CozyLife.StartNewDay(state);
            }
            Assert.Equal(CropStage.Ready, GardenSystem.StageOf(state, 4));
        }
    }

    [Fact]
    public void ThePumpWatersARowAndTheHosesWaterEverything()
    {
        var state = InTheGarden(preset: "pump");
        for (var i = 0; i < 6; i++) state.Garden.Plots[i].Crop = CropKind.MoonlightLavender;
        state.Garden.WateringCan = 2;
        Assert.True(Ask(state, new() { Action = GardenAction.Water, Plot = 4 }));
        Assert.Equal([false, false, false, true, true, true], state.Garden.Plots.Take(6).Select(p => p.Watered));
        Assert.Equal(1, state.Garden.WateringCan);

        CampusUpgrades.SetTier(state, CampusUpgradeKind.GardenBeds, 3);
        Assert.All(state.Garden.Plots, p => Assert.True(p.Watered));
        state.Garden.Plots[12].Crop = CropKind.MoonlightLavender;
        for (var day = 0; day < 4; day++) CozyLife.StartNewDay(state);
        Assert.Equal((CropStage.Budding, CropStage.Ready), (GardenSystem.StageOf(state, 0), GardenSystem.StageOf(state, 12)));
        Assert.True(state.Garden.Plots.All(p => p.Watered), "the hoses come on by themselves every morning");
    }

    [Fact]
    public void TheGreenhouseIsWalkedIntoByItsDoorAndNowhereElse()
    {
        var state = InTheGarden(SchoolGarden.GreenhouseDoorX, 8f, preset: "stages");
        var player = state.LocalPlayer;
        Hold(state, new RpgInputState(Up: true, HotbarSelect: -1), 1.5f);
        Assert.True(SchoolGarden.Greenhouse.Contains(player.WorldX, WorldGeometry.FootY(player.WorldY)), $"stopped at ({player.WorldX}, {player.WorldY})");
        foreach (var x in new[] { 2.2f, 6.4f })
        {
            Stand(state, x, 8f, Direction.N);
            Hold(state, new RpgInputState(Up: true, HotbarSelect: -1), 1.5f);
            Assert.True(WorldGeometry.FootY(player.WorldY) > SchoolGarden.Greenhouse.Bottom, "walked through the glass");
        }
    }

    [Fact]
    public void TheCrateSellsSeedsAndHayAndBuysTheHarvest()
    {
        var state = InTheGarden(9.5f, 3.4f);
        Assert.True(InReach(state) is { PropId: "garden_crate" });
        Press(state);
        Assert.Equal(ActivityKind.SeedCrate, SchoolLifeSystems.GetSession(state, 0)?.Kind);

        (state.Money, state.Animals.HayBales) = (100, 3);
        Assert.True(Ask(state, new() { Action = GardenAction.BuySeeds, Crop = CropKind.SunBerry, Quantity = 5 }));
        Assert.Equal((30, 9), (state.Money, GardenShop.CountOf(state, "seed_sun_berry")));
        Assert.False(Ask(state, new() { Action = GardenAction.BuySeeds, Crop = CropKind.SunBerry, Quantity = 5 }), "not enough money");
        foreach (var quantity in new[] { 0, -3, 5000, int.MaxValue })
        {
            Assert.False(Ask(state, new() { Action = GardenAction.BuySeeds, Crop = CropKind.SweetRadish, Quantity = quantity }));
            Assert.False(Ask(state, new() { Action = GardenAction.BuyHay, Quantity = quantity }));
        }
        Assert.True(Ask(state, new() { Action = GardenAction.BuyHay, Quantity = 5 }));
        Assert.Equal((5, 8), (state.Money, state.Animals.HayBales));

        Put(state, "moonlight_lavender", 2);
        Assert.True(Ask(state, new() { Action = GardenAction.Sell, ItemId = "moonlight_lavender", Quantity = 9 }));
        Assert.Equal((5 + 2 * 68, 0), (state.Money, GardenShop.CountOf(state, "moonlight_lavender")));
        Assert.False(Ask(state, new() { Action = GardenAction.Sell, ItemId = "study_guide" }));

        Assert.True(Ask(state, new() { Action = GardenAction.CloseWindow }));
        Stand(state, 18f, 11.2f, Direction.N);
        Assert.False(Ask(state, new() { Action = GardenAction.BuySeeds, Crop = CropKind.SweetRadish }), "the crate is across the garden");
    }

    [Fact]
    public void EveryCropPaysForItsSeedAndTheSlowerOnesPayMoreADay()
    {
        var perDay = GardenSystem.Crops.Where(c => c.RegrowDays == null).Select(c => (c.Days, Profit: GardenShop.Good(c.ItemId)!.Price - GardenShop.Packet(c.Kind).Price)).ToList();
        Assert.All(perDay, c => Assert.True(c.Profit > 0));
        Assert.True(perDay.MaxBy(c => c.Days).Profit / 5f > perDay.MinBy(c => c.Days).Profit / 2f);
    }

    [Fact]
    public void FoodDoesWhatItsCardSays()
    {
        var state = InTheGarden();
        var player = state.LocalPlayer;
        foreach (var good in GardenShop.Goods)
        {
            (player.Stamina, player.Hp, state.SchoolLife.Knowledge, state.Suspicion) = (10f, 10f, 0, 50f);
            Assert.False(Ask(state, new() { Action = GardenAction.Eat, ItemId = good.ItemId }), "there is none");
            Put(state, good.ItemId, 1);
            Assert.Equal(good.Use != null, Ask(state, new() { Action = GardenAction.Eat, ItemId = good.ItemId }));
            if (good.Use is not { } use) continue;
            Assert.Equal((10f + use.Stamina, 10f + use.Hp, use.Knowledge, 50f - use.Calm), (player.Stamina, player.Hp, state.SchoolLife.Knowledge, state.Suspicion));
            Assert.Equal(0, GardenShop.CountOf(state, good.ItemId));
        }
    }

    [Fact]
    public void EverybodyHasAFavouriteAndMrPembrooksIsChamomile()
    {
        Assert.Equal(GiftTaste.Loved, RomanceCatalog.TasteOf(NpcId.MrPembrook, "willow_chamomile"));

        foreach (var id in Enum.GetValues<NpcId>())
        {
            foreach (var good in GardenShop.Goods)
            {
                var state = InTheGarden();
                var npc = state.Npcs.Single(n => n.Id == id);
                (npc.Zone, npc.WorldX, npc.WorldY) = (ZoneId.SchoolGarden, 18f, 7.5f);
                Stand(state, 18f, 8.5f, Direction.N);
                Put(state, good.ItemId, 2);
                var give = new GardenRequest { Action = GardenAction.Give, ItemId = good.ItemId, To = id };
                var before = npc.FriendshipPoints + npc.FriendshipHearts * 1000;
                Assert.True(Ask(state, give), $"{id} didn't take {good.Label}");
                var isWelcome = !RomanceSystem.IsCandidate(id) || RomanceCatalog.TasteOf(id, good.ItemId) != GiftTaste.Disliked;
                Assert.Equal(isWelcome, npc.FriendshipPoints + npc.FriendshipHearts * 1000 > before);
                var thanks = RpgSimulation.GetDialogue(state, 0)!.CurrentText;
                Assert.True(RomanceSystem.IsCandidate(id) ? thanks == RomanceCatalog.ThanksFor(id, good.ItemId) : thanks.Length > 0);
                Assert.False(SchoolLifeSystems.CanGiveGift(state, 0, id));
                Assert.False(Ask(state, give), "one gift a day");
                Assert.Equal(1, GardenShop.CountOf(state, good.ItemId));
            }
        }
    }

    [Fact]
    public void AnsweringClaraDoesNotChangeTheSeedInHand()
    {
        var state = InTheGarden();
        RomancePresets.Visit(state, NpcId.Clara);
        state.LocalPlayer.SeedInHand = CropKind.WillowChamomile;
        Press(state);
        Assert.Equal(3, RpgSimulation.GetDialogue(state, 0)!.Choices.Count);
        Hold(state, new RpgInputState(HotbarSelect: 0));
        Assert.Equal(CropKind.WillowChamomile, state.LocalPlayer.SeedInHand);
        Assert.Contains(RpgSimulation.GetDialogue(state, 0)!.CurrentText, RomanceCatalog.Chats(NpcId.Clara, Bond.Stranger));
    }

    [Fact]
    public void HappyFedAnimalsLeaveSomethingInTheirBaskets()
    {
        var state = InTheGarden(18f, 11.2f);
        foreach (var animal in state.Animals.Animals) animal.Happiness = 40;
        CozyLife.StartNewDay(state);
        Assert.Equal((0, 0), (state.Animals.EggsWaiting, state.Animals.CloverWaiting));
        Assert.True(Ask(state, new() { Action = GardenAction.FillTrough }));
        Assert.Equal(AnimalSystem.StartingHay - 1, state.Animals.HayBales);
        CozyLife.StartNewDay(state);
        Assert.Equal((2, 2), (state.Animals.EggsWaiting, state.Animals.CloverWaiting));

        Stand(state, 19.5f, 11.3f, Direction.N);
        Assert.True(Ask(state, new() { Action = GardenAction.CollectEggs }));
        Assert.False(Ask(state, new() { Action = GardenAction.CollectEggs }));
        Stand(state, 20.4f, 14f, Direction.N);
        Assert.True(Ask(state, new() { Action = GardenAction.CollectClover }));
        Assert.Equal((2, 2), (GardenShop.CountOf(state, GardenShop.EggId), GardenShop.CountOf(state, GardenShop.CloverId)));

        CampusUpgrades.SetTier(state, CampusUpgradeKind.AnimalPen, 3);
        CozyLife.StartNewDay(state);
        Assert.Equal((true, AnimalSystem.StartingHay - 1), (state.Animals.TroughFilled, state.Animals.HayBales));
    }

    [Fact]
    public void TheAnimalsWanderAllDayWithoutLeavingThePenOrWalkingIntoAnything()
    {
        for (var tier = 1; tier <= 3; tier++)
        {
            var state = InTheGarden(3f, 9f);
            CampusUpgrades.SetTier(state, CampusUpgradeKind.AnimalPen, tier);
            state.Animals.TroughFilled = false;
            var colliders = ZoneCollision.GetColliders(Garden, state);
            var residents = AnimalSystem.Residents(state).ToList();
            var last = residents.ToDictionary(a => a, a => (a.WorldX, a.WorldY));
            var walked = residents.ToDictionary(a => a, _ => 0f);
            for (var i = 0; i < 60 * 120; i++)
            {
                AnimalSystem.Step(state, Dt);
                foreach (var animal in residents)
                {
                    var moved = CombatSystem.Hypot(animal.WorldX - last[animal].WorldX, animal.WorldY - last[animal].WorldY);
                    Assert.True(moved < 0.12f, $"{animal.Id} jumped {moved} tiles in one frame");
                    // A bunny only gets anywhere while it is in the air.
                    if (AnimalSystem.Spec(animal.Id).Kind == AnimalKind.Bunny && animal is { Pose: AnimalPose.Walking, WalkPhase: < 0.9f or > 3.1f }) Assert.True(moved < 0.03f, $"{animal.Id} slid along the ground");
                    walked[animal] += moved;
                    last[animal] = (animal.WorldX, animal.WorldY);
                    var feet = WorldGeometry.FootBox(animal.WorldX, animal.WorldY);
                    Assert.True(feet.X >= SchoolGarden.Pen.X && feet.Right <= SchoolGarden.Pen.Right && feet.Y >= SchoolGarden.Pen.Y && feet.Bottom <= SchoolGarden.Pen.Bottom, $"{animal.Id} got out");
                    Assert.False(ZoneCollision.FeetBlocked(Garden, animal.WorldX, animal.WorldY, colliders), $"tier {tier}: {animal.Id} is inside something at ({animal.WorldX}, {animal.WorldY})");
                }
            }
            Assert.All(walked, w => Assert.True(w.Value > 5f, $"tier {tier}: {w.Key.Id} only went {w.Value} tiles in two minutes"));
        }
    }

    [Fact]
    public void EverybodyComesToTheTroughAndEverybodyGoesToBed()
    {
        for (var tier = 1; tier <= 3; tier++)
        {
            var state = InTheGarden(3f, 9f);
            CampusUpgrades.SetTier(state, CampusUpgradeKind.AnimalPen, tier);
            state.Animals.TroughFilled = true;
            var ate = new HashSet<string>();
            for (var i = 0; i < 60 * 40; i++)
            {
                AnimalSystem.Step(state, Dt);
                foreach (var animal in AnimalSystem.Residents(state).Where(a => a is { Pose: AnimalPose.Nibbling, AteToday: false }))
                {
                    if (SchoolGarden.TroughPlaces.Any(p => CombatSystem.Hypot(p.X - animal.WorldX, p.Y - animal.WorldY) < 0.25f)) ate.Add(animal.Id);
                }
            }
            Assert.Equal(AnimalSystem.Residents(state).Select(a => a.Id).Order(), ate.Order());
            Assert.All(AnimalSystem.Residents(state), a => Assert.True(a.AteToday));

            state.Clock.MinuteOfDay = 21 * 60;
            for (var i = 0; i < 60 * 40; i++) AnimalSystem.Step(state, Dt);
            foreach (var animal in AnimalSystem.Residents(state))
                Assert.True(animal.Pose == AnimalPose.Sleeping, $"tier {tier}: {animal.Id} is still up at ({animal.WorldX}, {animal.WorldY})");
        }
    }

    /// <summary>The button and a co-op guest's request take different ways to the same job, so each job is done both ways.</summary>
    [Fact]
    public void EveryJobInTheGardenCountsOnceTowardsAgricultureHoweverItIsDone()
    {
        void Tend(GameState state, bool watered, int daysGrown) =>
            (state.Garden.WateringCan, state.Garden.Plots[4].Crop, state.Garden.Plots[4].Watered, state.Garden.Plots[4].DaysGrown) = (3, CropKind.SweetRadish, watered, daysGrown);
        void Leave(GameState state, float x, float y, int eggs, int clover)
        {
            Stand(state, x, y, Direction.N);
            (state.Animals.EggsWaiting, state.Animals.CloverWaiting) = (eggs, clover);
            foreach (var animal in state.Animals.Animals) (animal.PettedToday, animal.WorldX, animal.WorldY) = (true, 18f, 17f);
        }

        var ripe = GardenSystem.Spec(CropKind.SweetRadish).Days;
        (string Job, float Credit, GardenRequest Request, Action<GameState> Prepare)[] jobs =
        [
            ("planting", 0.75f, new() { Action = GardenAction.Plant, Plot = 4, Crop = CropKind.SweetRadish }, _ => { }),
            ("watering", 0.75f, new() { Action = GardenAction.Water, Plot = 4 }, s => Tend(s, false, 0)),
            ("a first harvest", 3f, new() { Action = GardenAction.Harvest, Plot = 4 }, s => Tend(s, true, ripe)),
            ("a harvest", 2f, new() { Action = GardenAction.Harvest, Plot = 4 }, s =>
            {
                Tend(s, true, ripe);
                s.Garden.Harvested[CropKind.SweetRadish] = 1;
            }),
            ("filling the trough", 0.75f, new() { Action = GardenAction.FillTrough }, s => Leave(s, 18f, 11.2f, 0, 0)),
            ("three eggs", 1.5f, new() { Action = GardenAction.CollectEggs }, s => Leave(s, 19.5f, 11.3f, 3, 0)),
            ("two bundles of clover", 1f, new() { Action = GardenAction.CollectClover }, s => Leave(s, 20.4f, 14f, 0, 2)),
            ("petting", 0.75f, new() { Action = GardenAction.PetAnimal, AnimalId = "bunny_mochi" }, s =>
            {
                var bunny = s.Animals.Animals.Single(a => a.Id == "bunny_mochi");
                Stand(s, bunny.WorldX + 1f, bunny.WorldY, Direction.W);
            })
        ];
        foreach (var (job, credit, request, prepare) in jobs)
        foreach (var byButton in new[] { true, false })
        {
            var state = InTheGarden();
            prepare(state);
            if (byButton) Press(state);
            else Assert.True(Ask(state, request), $"{job} can't be asked for");
            var earned = AcademicRecordSystem.ScoreOf(state, SubjectId.Agriculture) - AcademicRecordSystem.StartingScore;
            Assert.True(MathF.Abs(earned - credit) < 0.001f, $"{job} {(byButton ? "with the button" : "by request")} earned {earned}, not {credit}");
            Assert.Equal(earned, state.Grades.EarnedToday[SubjectId.Agriculture]);
        }
    }

    [Fact]
    public void ABusyGardenStopsCountingAtTheDailyLimitAndMachinesEarnNothing()
    {
        var state = InTheGarden(preset: "ripe");
        CampusUpgrades.SetTier(state, CampusUpgradeKind.GardenBeds, 3);
        CampusUpgrades.SetTier(state, CampusUpgradeKind.AnimalPen, 3);
        CozyLife.StartNewDay(state);
        Assert.True(state.Animals.TroughFilled && state.Garden.Plots[0].Watered);
        Assert.Equal(AcademicRecordSystem.StartingScore, AcademicRecordSystem.ScoreOf(state, SubjectId.Agriculture));

        var inReach = Enumerable.Range(0, GardenSystem.PlotCount).Where(i => GardenSystem.CanReach(state, state.LocalPlayer, i)).ToList();
        for (var round = 0; round < 3; round++)
        {
            foreach (var i in inReach)
            {
                (state.Garden.Plots[i].Crop, state.Garden.Plots[i].DaysGrown) = (CropKind.SweetRadish, GardenSystem.DaysNeeded(state, i, CropKind.SweetRadish));
                Assert.True(Ask(state, new() { Action = GardenAction.Harvest, Plot = i }));
            }
        }
        Assert.True(state.Garden.Harvested[CropKind.SweetRadish] * 2f > AcademicRecordSystem.MostCreditPerDay, "that was more than a day's worth");
        Assert.Equal(AcademicRecordSystem.StartingScore + AcademicRecordSystem.MostCreditPerDay, AcademicRecordSystem.ScoreOf(state, SubjectId.Agriculture));
    }

    [Fact]
    public void AnAnimalWaitsToBePettedAndMovesForSomeoneWalkingIntoIt()
    {
        var state = InTheGarden();
        var bunny = state.Animals.Animals.Single(a => a.Id == "bunny_mochi");
        Stand(state, bunny.WorldX + 1f, bunny.WorldY, Direction.W);
        Hold(state, new RpgInputState(HotbarSelect: -1), 1f);
        Assert.Equal((AnimalPose.Standing, Direction.E), (bunny.Pose, bunny.Facing));
        Assert.Equal((bunny.Id, "[Space] Pet Mochi"), (InReach(state)?.AnimalId, InReach(state)!.Label));
        Assert.Contains(SimSoundEvent.BunnySqueak, Press(state));
        Assert.Equal((true, AnimalSystem.HappinessPerPet), (bunny.PettedToday, bunny.Happiness));

        var from = state.LocalPlayer.WorldX;
        Hold(state, new RpgInputState(Left: true, HotbarSelect: -1), 1f);
        Assert.True(from - state.LocalPlayer.WorldX > 0.6f, "a bunny can't block the way");
    }

    [Fact]
    public void AnimalsAtBreakfastComeBeforeAFullTroughAndAnEmptyBasket()
    {
        foreach (var tier in new[] { 1, 3 })
        {
            var state = InTheGarden(19.2f, 11.8f);
            CampusUpgrades.SetTier(state, CampusUpgradeKind.AnimalPen, tier);
            (state.Animals.TroughFilled, state.Animals.EggsWaiting) = (true, 0);
            var bunny = state.Animals.Animals.Single(a => a.Id == "bunny_mochi");
            (bunny.WorldX, bunny.WorldY) = (SchoolGarden.TroughPlaces[3].X, SchoolGarden.TroughPlaces[3].Y);
            Assert.True(InReach(state)?.AnimalId == bunny.Id, $"tier {tier}: the prompt is {InReach(state)?.Label}");

            state.Animals.EggsWaiting = 2;
            Assert.True(InReach(state)?.PropId == "pen_eggs", $"tier {tier}: the prompt is {InReach(state)?.Label}");
        }
    }

    [Fact]
    public void AMorningAfterEveryPresetIsStillAWorkingGarden()
    {
        foreach (var preset in GardenPresets.All)
        {
            var state = InTheGarden();
            preset.Apply(state);
            Assert.Equal(ZoneId.SchoolGarden, state.LocalPlayer.Zone);
            state.Scene = null;
            Hold(state, new RpgInputState(HotbarSelect: -1), 2f);
            CozyLife.StartNewDay(state);
            Assert.Equal(GardenSystem.PlotCount, state.Garden.Plots.Count);
        }
        var stages = InTheGarden(preset: "stages");
        Assert.Equal(Enum.GetValues<CropStage>(), Enumerable.Range(0, 18).Select(i => GardenSystem.StageOf(stages, i)).Append(CropStage.Ready).Distinct().Order());
    }

    [Fact]
    public void TheGardenSurvivesASave()
    {
        var state = InTheGarden(preset: "stages");
        (state.LocalPlayer.SeedInHand, state.Animals.HayBales, state.Animals.EggsWaiting) = (CropKind.PeppermintLeaf, 9, 2);
        (state.Garden.Plots[1].Crop, state.Garden.Plots[1].Regrowing) = (CropKind.SunBerry, true);
        var loaded = SaveSystem.Deserialize(SaveSystem.Serialize(state))!;
        Assert.Equal((CropKind.PeppermintLeaf, 9, 2, true), (loaded.LocalPlayer.SeedInHand, loaded.Animals.HayBales, loaded.Animals.EggsWaiting, loaded.Garden.Plots[1].Regrowing));
        Assert.Equal(state.Garden.Plots.Select(p => (p.Crop, p.DaysGrown, p.Watered)), loaded.Garden.Plots.Select(p => (p.Crop, p.DaysGrown, p.Watered)));
        Assert.Equal((3, 3), (CampusUpgrades.TierOf(loaded, CampusUpgradeKind.GardenBeds), CampusUpgrades.TierOf(loaded, CampusUpgradeKind.AnimalPen)));
    }

    [Fact]
    public void AGuestShopsPetsAndSeesTheAnimalsMove()
    {
        var host = RpgSimulation.CreateNewCampaign(MultiplayerMode.Host, "Sam", "Jules");
        host.Scene = null;
        var jules = host.GetPlayer(1);
        (jules.IsConnected, jules.Zone, jules.WorldX, jules.WorldY, jules.Facing) = (true, ZoneId.SchoolGarden, 9.5f, 3.4f, Direction.N);
        var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");
        var idle = new RpgInputState(HotbarSelect: -1);
        void Tick(RpgInputState theirs) => RpgSimulation.Step(host, new Dictionary<int, RpgInputState> { [0] = idle, [1] = theirs }, Dt, []);
        void Sync() => Protocol.Decode(Protocol.Encode(new NetMessage { Type = "state_snapshot", Snapshot = RpgSnapshot.Pack(host) }))!.Snapshot!.ApplyToGuest(guest);
        void Send(GardenRequest request) => CozyLife.Apply(host, 1, Protocol.Decode(Protocol.Encode(new NetMessage { Type = NetMessage.GardenType, Garden = request }))!);

        Tick(idle with { InteractPressed = true });
        Sync();
        var window = SchoolLifeSystems.GetSession(guest, 1);
        Assert.Equal(ActivityKind.SeedCrate, window?.Kind);
        window!.CrateTab = CrateTab.Sell;
        Send(new() { Action = GardenAction.BuySeeds, Crop = CropKind.WillowChamomile, Quantity = 2 });
        Sync();
        Assert.Equal((CrateTab.Sell, 2), (SchoolLifeSystems.GetSession(guest, 1)?.CrateTab, GardenShop.CountOf(guest, "seed_willow_chamomile")));
        Send(new() { Action = GardenAction.CloseWindow });
        Sync();
        Assert.False(SchoolLifeSystems.HasActiveSession(guest, 1));

        var hen = host.Animals.Animals[0];
        (jules.WorldX, jules.WorldY) = (hen.WorldX - 0.8f, hen.WorldY);
        Send(new() { Action = GardenAction.PetAnimal, AnimalId = hen.Id });
        (jules.WorldX, jules.WorldY) = (15.5f, 14f);
        for (var i = 0; i < 60 * 8; i++) Tick(idle);
        Sync();
        var seen = guest.Animals.Animals[0];
        Assert.Equal((true, hen.WorldX, hen.WorldY, hen.Pose, hen.Facing), (seen.PettedToday, seen.WorldX, seen.WorldY, seen.Pose, seen.Facing));
        Assert.NotEqual(SchoolGarden.AnimalSpots[0].X, seen.WorldX);
    }

    [Fact]
    public void TheGardensControlsAndWindowsFitAndStayApart()
    {
        CheckApart("the bottom of the screen", HudLayout.FullView(), [GardenLayout.SeedBar, GardenLayout.CanPill, GardenLayout.BasketPill, HudLayout.InteractPill()]);
        CheckApart("the window", GardenLayout.Window.Inset(10), [.. Enum.GetValues<CrateTab>().Select(GardenLayout.Tab), GardenLayout.List, GardenLayout.Close]);
        var cards = Enumerable.Range(0, GardenLayout.CardsAcross * GardenLayout.CardsDown).Select(GardenLayout.Card).ToArray();
        CheckApart("the cards", GardenLayout.List, cards);
        CheckApart("the plans", GardenLayout.List, [GardenLayout.ImproveCard(0), GardenLayout.ImproveCard(1)]);
        foreach (var card in cards) CheckApart("a card", card, [GardenLayout.CardButton(card, false), GardenLayout.CardButton(card, true)]);
        Assert.True(cards.Length >= Math.Max(GardenShop.Packets.Count + 1, GardenShop.Goods.Count), "something in the crate has no card");
        Assert.All(GardenShop.Packets.Select(p => p.About).Concat(GardenShop.Goods.Select(g => g.About)), about => Assert.True(about.Length <= 72, $"\"{about}\" is longer than two lines"));
    }

    private static void CheckApart(string where, UiRect inside, UiRect[] areas)
    {
        for (var i = 0; i < areas.Length; i++)
        {
            Assert.True(areas[i].X >= inside.X && areas[i].Y >= inside.Y && areas[i].Right <= inside.Right && areas[i].Bottom <= inside.Bottom, $"{where}: {areas[i]} sticks out");
            foreach (var other in areas[(i + 1)..]) Assert.False(areas[i].Overlaps(other), $"{where}: {areas[i]} is on top of {other}");
        }
    }
}
