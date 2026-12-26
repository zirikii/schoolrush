using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

/// <summary>The rules the garden, the pen, the band, the grades and the campus are built on, and how a guest asks for them.</summary>
public class CozyLifeTests
{
    private static GameState In(ZoneId zone, float x, float y, MultiplayerMode mode = MultiplayerMode.Solo)
    {
        var state = RpgSimulation.CreateNewCampaign(mode, "Sam", mode == MultiplayerMode.Solo ? null : "Jules");
        state.Scene = null;
        var player = state.Players[^1];
        (player.Zone, player.WorldX, player.WorldY, player.IsConnected) = (zone, x, y, true);
        return state;
    }

    /// <summary>In front of the first bed with a full can and one packet of everything.</summary>
    private static GameState AtTheFirstBed()
    {
        var state = In(ZoneId.SchoolGarden, 4.5f, 12f);
        state.Garden.WateringCan = GardenSystem.FullCan;
        foreach (var crop in GardenSystem.Crops) SchoolLifeSystems.AddInventoryItem(state, crop.SeedItemId, crop.Label, "Seeds.", 1, false);
        return state;
    }

    private static bool Do(GameState state, GardenAction action, int plot = 4, CropKind? crop = null, string? animal = null) =>
        GardenSystem.Apply(state, state.Players[^1].PlayerId, new GardenRequest { Action = action, Plot = plot, Crop = crop, AnimalId = animal });

    [Fact]
    public void EveryCropGrowsOnWateredDaysOnlyAndGoesInTheBag()
    {
        foreach (var crop in GardenSystem.Crops)
        {
            var state = AtTheFirstBed();
            var plot = state.Garden.Plots[4];
            Assert.True(Do(state, GardenAction.Plant, crop: crop.Kind), $"{crop.Label} was not planted");
            Assert.False(SchoolLifeSystems.HasItem(state, crop.SeedItemId));
            CozyLife.StartNewDay(state);
            Assert.Equal((0, CropStage.Seed), (plot.DaysGrown, GardenSystem.StageOf(state, 4)));

            var stages = new List<CropStage>();
            for (var day = 0; day < crop.Days; day++)
            {
                Assert.False(Do(state, GardenAction.Harvest), $"{crop.Label} was picked too early");
                Assert.True(Do(state, GardenAction.Water));
                Assert.False(Do(state, GardenAction.Water), "it is wet already");
                CozyLife.StartNewDay(state);
                stages.Add(GardenSystem.StageOf(state, 4));
            }
            Assert.Equal(stages.Order(), stages);
            Assert.Equal(CropStage.Ready, stages[^1]);
            Assert.True(Do(state, GardenAction.Harvest));
            Assert.True(SchoolLifeSystems.HasItem(state, crop.ItemId));
            Assert.Equal((1, GardenSystem.FullCan - crop.Days), (state.Garden.Harvested[crop.Kind], state.Garden.WateringCan));
            Assert.Equal(crop.RegrowDays is { } again ? (crop.Kind, crop.Days - again) : ((CropKind?)null, 0), (plot.Crop, plot.DaysGrown));
        }
    }

    [Fact]
    public void NobodyGardensWithoutBeingThereOrHavingWhatItTakes()
    {
        var state = AtTheFirstBed();
        Assert.False(Do(state, GardenAction.Plant, plot: 6, crop: CropKind.SunBerry), "the other bed is out of reach");
        Assert.False(Do(state, GardenAction.Plant, plot: -1, crop: CropKind.SunBerry));
        Assert.False(Do(state, GardenAction.Plant, plot: 999, crop: CropKind.SunBerry));
        Assert.False(Do(state, GardenAction.Plant, crop: null));
        Assert.False(Do(state, GardenAction.Plant, crop: (CropKind)99));
        Assert.False(Do(state, GardenAction.Water), "nothing grows here");
        Assert.True(Do(state, GardenAction.Plant, crop: CropKind.SunBerry));
        Assert.False(Do(state, GardenAction.Plant, crop: CropKind.SweetRadish), "the plot is taken");
        Assert.False(Do(state, GardenAction.Plant, plot: 3, crop: CropKind.SunBerry), "that was the only packet");
        state.Garden.WateringCan = 0;
        Assert.False(Do(state, GardenAction.Water), "the can is empty");
        state.LocalPlayer.Zone = ZoneId.Courtyard;
        state.Garden.WateringCan = 1;
        Assert.False(Do(state, GardenAction.Water), "the garden is next door");
    }

    [Fact]
    public void TheThirdBedOpensWithItsUpgrade()
    {
        var state = AtTheFirstBed();
        var plot = 2 * GardenSystem.PlotsPerBed + 4;
        (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (SchoolGarden.Beds[2].TileX + 1.5f, SchoolGarden.Beds[2].TileY + 2f);
        Assert.False(Do(state, GardenAction.Plant, plot, CropKind.SunBerry));
        CampusUpgrades.SetTier(state, CampusUpgradeKind.GardenBeds, 2);
        Assert.True(Do(state, GardenAction.Plant, plot, CropKind.SunBerry));
    }

    [Fact]
    public void AnimalsAreHappyOnceADayAndTwoOfThemWaitForABiggerPen()
    {
        var state = In(ZoneId.SchoolGarden, 0f, 0f);
        Assert.Equal(4, AnimalSystem.Residents(state).Count());
        var hen = state.Animals.Animals[0];
        (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (hen.WorldX - 0.8f, hen.WorldY);
        Assert.True(Do(state, GardenAction.PetAnimal, animal: hen.Id));
        Assert.False(Do(state, GardenAction.PetAnimal, animal: hen.Id), "once a day");
        Assert.False(Do(state, GardenAction.PetAnimal, animal: "goat_nobody"));
        Assert.Equal(AnimalSystem.HappinessPerPet, hen.Happiness);
        CozyLife.StartNewDay(state);
        Assert.True(Do(state, GardenAction.PetAnimal, animal: hen.Id));

        var button = state.Animals.Animals.Single(a => a.Id == "hen_button");
        (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (button.WorldX, button.WorldY);
        Assert.False(Do(state, GardenAction.PetAnimal, animal: button.Id), "she hasn't moved in yet");
        CampusUpgrades.SetTier(state, CampusUpgradeKind.AnimalPen, 2);
        Assert.True(Do(state, GardenAction.PetAnimal, animal: button.Id));
        Assert.Equal(6, AnimalSystem.Residents(state).Count());

        (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (18f, 11.2f);
        Assert.True(Do(state, GardenAction.FillTrough));
        Assert.False(Do(state, GardenAction.FillTrough), "it is full");
        CozyLife.StartNewDay(state);
        Assert.False(state.Animals.TroughFilled);
    }

    [Fact]
    public void PracticeCountsOnceADayAndOpensSongsAndRecitals()
    {
        var state = In(ZoneId.MusicRoom, 7f, 8f);
        bool Play(MusicAction action, SongId song, InstrumentKind on, float accuracy) => MusicSystem.Apply(state, 0, new MusicRequest { Action = action, Song = song, Instrument = on, Accuracy = accuracy });
        bool Practise(float accuracy) => Play(MusicAction.StartPractice, SongId.WillowMorning, InstrumentKind.Guitar, 0f) && Play(MusicAction.FinishPractice, SongId.WillowMorning, InstrumentKind.Guitar, accuracy);

        Assert.False(Play(MusicAction.StartPractice, SongId.HallwayStroll, InstrumentKind.Guitar, 0f), "too hard for a beginner");
        Assert.False(Play(MusicAction.StartPractice, SongId.WillowMorning, InstrumentKind.Piano, 0f), "there is no piano");
        Assert.False(Play(MusicAction.StartPractice, (SongId)99, InstrumentKind.Guitar, 0f));
        Assert.False(Play(MusicAction.FinishPractice, SongId.WillowMorning, InstrumentKind.Guitar, 1f), "nothing was played");
        Assert.False(Play(MusicAction.FinishRecital, SongId.WillowMorning, InstrumentKind.Guitar, 1f), "nobody is ready");

        Assert.True(Practise(float.NaN));
        var worst = state.Music.Readiness;
        Assert.True(worst > 0f && Practise(1f));
        Assert.Equal((worst, 2), (state.Music.Readiness, MusicSystem.ProgressOf(state, SongId.WillowMorning).TimesPracticed));
        for (var day = 0; day < 3; day++)
        {
            CozyLife.StartNewDay(state);
            Practise(50f);
        }
        Assert.Equal(MusicRank.BandRegular, MusicSystem.RankOf(state));
        Assert.True(state.Music.Readiness >= MusicSystem.ReadyForRecital);
        Assert.False(Play(MusicAction.FinishRecital, SongId.HallwayStroll, InstrumentKind.Guitar, 0.9f), "nobody is there to hear it");
        state.LocalPlayer.Zone = ZoneId.DormRoom;
        Assert.False(MusicSystem.Apply(state, 0, new MusicRequest { Action = MusicAction.ToggleEasyMode }));
    }

    [Fact]
    public void ScoresBecomeLettersAnAverageAndAnHonor()
    {
        Assert.Equal(["A+", "A", "A-", "B+", "C", "D", "F", "F"], new[] { 100f, 93f, 90f, 87f, 73f, 60f, 59.9f, -5f }.Select(AcademicRecordSystem.LetterFor));
        Assert.Equal([HonorTier.None, HonorTier.GoodStanding, HonorTier.HonorRoll, HonorTier.DeansList], new[] { 2.4f, 2.5f, 3.3f, 3.8f }.Select(AcademicRecordSystem.HonorFor));

        var state = RpgSimulation.CreateNewCampaign();
        Assert.Equal((2.0f, HonorTier.None), (AcademicRecordSystem.Gpa(state), AcademicRecordSystem.Preview(state).Honor));
        foreach (var subject in Enum.GetValues<SubjectId>()) AcademicRecordSystem.AddCredit(state, subject, 500f);
        var card = AcademicRecordSystem.Preview(state);
        Assert.Equal((4.0f, HonorTier.DeansList, 100, 100f), (card.Gpa, card.Honor, card.Scholarship, card.Scores[SubjectId.Conduct]));
        Assert.Equal((0, HonorTier.None), (state.Grades.ReportCards.Count, state.Grades.Honor));
    }

    [Fact]
    public void UpgradesArePaidForOnceOrEarned()
    {
        var state = RpgSimulation.CreateNewCampaign();
        state.Money = 139;
        Assert.False(CampusUpgrades.Upgrade(state, CampusUpgradeKind.GardenBeds));
        state.Money = 420;
        Assert.True(CampusUpgrades.Upgrade(state, CampusUpgradeKind.GardenBeds) && CampusUpgrades.Upgrade(state, CampusUpgradeKind.GardenBeds));
        Assert.Equal((20, 3), (state.Money, CampusUpgrades.TierOf(state, CampusUpgradeKind.GardenBeds)));
        Assert.True(CampusUpgrades.Next(state, CampusUpgradeKind.GardenBeds) == null && !CampusUpgrades.Upgrade(state, CampusUpgradeKind.GardenBeds));

        Assert.False(CampusUpgrades.Upgrade(state, CampusUpgradeKind.MusicRoom));
        state.Music.Ribbons.Add(new RecitalRibbon { Medal = RecitalMedal.Silver });
        Assert.True(CampusUpgrades.Upgrade(state, CampusUpgradeKind.MusicRoom));
        Assert.Equal(20, state.Money);

        state.Money = 9999;
        Assert.False(CampusUpgrades.Upgrade(state, CampusUpgradeKind.HallwayPlanters), "money can't buy those");
        state.Campus.HarvestsDonated = CampusUpgrades.HarvestsForPlanters;
        Assert.True(CampusUpgrades.Upgrade(state, CampusUpgradeKind.HallwayPlanters));
        Assert.Equal(9999, state.Money);
    }

    [Fact]
    public void AGuestAsksTheHostAndSeesWhatCameOfIt()
    {
        var host = In(ZoneId.SchoolGarden, 4.5f, 12f, MultiplayerMode.Host);
        SchoolLifeSystems.AddInventoryItem(host, "seed_sun_berry", "Sun Berry", "Seeds.", 1, false);
        host.Money = 500;
        var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");
        void Ask(NetMessage message) => Assert.True(CozyLife.Apply(host, 1, Protocol.Decode(Protocol.Encode(message))!), $"{message.Type} was not understood");

        Ask(new NetMessage { Type = NetMessage.GardenType, Garden = new GardenRequest { Action = GardenAction.Plant, Plot = 4, Crop = CropKind.SunBerry } });
        Ask(new NetMessage { Type = NetMessage.CampusType, Campus = new CampusRequest { Upgrade = CampusUpgradeKind.AnimalPen } });
        Ask(new NetMessage { Type = NetMessage.CampusType, Campus = new CampusRequest { Upgrade = (CampusUpgradeKind)99 } });
        Ask(new NetMessage { Type = NetMessage.MusicType, Music = new MusicRequest { Action = MusicAction.ToggleEasyMode } });
        Assert.False(host.Music.EasyMode, "the guest is in the garden, not the music room");
        host.GetPlayer(1).Zone = ZoneId.MusicRoom;
        Ask(new NetMessage { Type = NetMessage.MusicType, Music = new MusicRequest { Action = MusicAction.ToggleEasyMode } });
        foreach (var stray in new[] { new NetMessage { Type = "input" }, new NetMessage { Type = NetMessage.GardenType }, new NetMessage { Type = NetMessage.MusicType, Garden = new GardenRequest() } })
            Assert.False(CozyLife.Apply(host, 1, stray));

        Protocol.Decode(Protocol.Encode(new NetMessage { Type = "state_snapshot", Snapshot = RpgSnapshot.Pack(host) }))!.Snapshot!.ApplyToGuest(guest);
        Assert.Equal((CropKind.SunBerry, 350, 2, true), (guest.Garden.Plots[4].Crop, guest.Money, CampusUpgrades.TierOf(guest, CampusUpgradeKind.AnimalPen), guest.Music.EasyMode));
        Assert.Equal(6, AnimalSystem.Residents(guest).Count());
    }

    [Fact]
    public void TheHostStillReadsAMessageFromBeforeTheGarden() =>
        Assert.True(Protocol.Decode("""{"type":"state_snapshot","snapshot":{}}""") is { Snapshot: { Garden.Plots.Count: 18, Grades.Term: 1 } });

    [Fact]
    public void ANightsSleepTurnsTheDayInEveryPartOfIt()
    {
        var state = In(ZoneId.DormRoom, 4.5f, 5.8f);
        (state.Garden.Plots[0].Crop, state.Garden.Plots[0].Watered) = (CropKind.SunBerry, true);
        (state.Animals.TroughFilled, state.Animals.Animals[0].PettedToday, state.Music.PracticedToday) = (true, true, true);
        SchoolLifeSystems.ResetForNewDay(state);
        Assert.Equal((1, false, false, false, false), (state.Garden.Plots[0].DaysGrown, state.Garden.Plots[0].Watered, state.Animals.TroughFilled, state.Animals.Animals[0].PettedToday, state.Music.PracticedToday));
    }
}
