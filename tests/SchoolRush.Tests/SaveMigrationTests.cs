using System.Text.Json.Nodes;
using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

/// <summary>Campaigns from before the garden, the music room and report cards go on as if nothing happened.</summary>
public class SaveMigrationTests
{
    private static readonly string[] CozyFields = ["garden", "animals", "music", "grades", "campus"];
    private static readonly string[] NewerFields = [.. CozyFields, "romance"];

    /// <summary>Written by the last build with version 3 saves, with both players standing where the new doors are.</summary>
    private static string Version3 => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "save-v3.json"));

    /// <summary>Written by the last build with version 4 saves, with a garden going.</summary>
    private static string Version4 => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "save-v4.json"));

    private static GameState Load(string json) => SaveSystem.Deserialize(json) ?? throw new InvalidDataException("The save did not load.");

    [Fact]
    public void ARealVersion3SaveKeepsWhatItHadAndStartsTheRestFresh()
    {
        var old = JsonNode.Parse(Version3)!;
        Assert.Equal(3, (int)old["saveVersion"]!);
        foreach (var field in CozyFields) Assert.True(old[field] == null, $"{field} was already in version 3");

        var loaded = Load(Version3);
        Assert.Equal(5, loaded.SaveVersion);
        Assert.Equal(("Ace", "Bee"), (loaded.GetPlayer(0).Name, loaded.GetPlayer(1).Name));
        Assert.Equal((275, 31.5f, 9, 15), (loaded.Money, loaded.Suspicion, loaded.Clock.DayNumber, loaded.Clock.Hour));
        Assert.Equal(6, Enum.GetValues<MilestoneId>().Count(m => CaseBoard.IsCompleted(loaded.CaseBoard, m)));
        Assert.Equal(4, loaded.Npcs.Single(n => n.Id == NpcId.Nadia).FriendshipHearts);
        Assert.Equal(2, loaded.Inventory.Single(i => i.ItemId == "willow_tea").Quantity);

        Assert.All(loaded.Garden.Plots, p => Assert.True(p is { Crop: null, DaysGrown: 0, Watered: false }));
        Assert.Equal(GardenSystem.PlotCount, loaded.Garden.Plots.Count);
        Assert.Equal(AnimalSystem.Roster.Select(a => a.Id), loaded.Animals.Animals.Select(a => a.Id));
        Assert.Equal((MusicRank.RookieStrummer, 0), (MusicSystem.RankOf(loaded), loaded.Music.Ribbons.Count));
        Assert.All(Enum.GetValues<CampusUpgradeKind>(), kind => Assert.Equal(1, CampusUpgrades.TierOf(loaded, kind)));
        Assert.Equal(1, loaded.Grades.Term);
        Assert.Equal("A", AcademicRecordSystem.LetterFor(AcademicRecordSystem.ScoreOf(loaded, SubjectId.Homeroom)));
        Assert.Equal(AcademicRecordSystem.StartingScore, AcademicRecordSystem.ScoreOf(loaded, SubjectId.Music));
    }

    [Fact]
    public void ARealVersion4SaveKeepsItsGardenBandAndFriends()
    {
        var old = JsonNode.Parse(Version4)!;
        Assert.Equal((4, true), ((int)old["saveVersion"]!, old["romance"] == null));

        var loaded = Load(Version4);
        Assert.Equal(5, loaded.SaveVersion);
        Assert.Equal(("Ace", "Bee", 412), (loaded.GetPlayer(0).Name, loaded.GetPlayer(1).Name, loaded.Money));
        Assert.Equal((13, DayOfWeekId.Sat, 2, 10), (loaded.Clock.DayNumber, loaded.Clock.DayOfWeek, loaded.Clock.Week, loaded.Clock.Hour));
        Assert.Equal((CropKind.GoldenMarigold, 2, 6), (loaded.Garden.Plots[0].Crop, loaded.Garden.Plots[0].DaysGrown, loaded.Garden.Harvested[CropKind.SunBerry]));
        Assert.Equal((70, 2, 170, 1), (loaded.Animals.Animals[0].Happiness, loaded.Animals.EggsWaiting, loaded.Music.RankPoints, loaded.Music.Ribbons.Count));
        Assert.Equal((2, 3), (CampusUpgrades.TierOf(loaded, CampusUpgradeKind.GardenBeds), loaded.Inventory.Single(i => i.ItemId == "golden_marigold").Quantity));
        foreach (var (id, hearts, points) in new[] { (NpcId.UncleLou, 3, 70), (NpcId.Danny, 3, 60), (NpcId.Rocco, 3, 60), (NpcId.Tessa, 2, 50), (NpcId.Nadia, 4, 80), (NpcId.MsMercer, 2, 50), (NpcId.MrPembrook, 2, 45) })
            Assert.Equal((hearts, points), loaded.Npcs.Single(n => n.Id == id) is var npc ? (npc.FriendshipHearts, npc.FriendshipPoints) : default);

        foreach (var player in RomanceSystem.PlayerIds)
        {
            Assert.Equal((50, 45), (RomanceSystem.Of(loaded, player, NpcId.MsMercer).Points, RomanceSystem.Of(loaded, player, NpcId.MrPembrook).Points));
            Assert.Equal((0, 0, 0), (RomanceSystem.Of(loaded, player, NpcId.Clara).Points, RomanceSystem.Of(loaded, player, NpcId.Julian).Points, loaded.Romance.Players[player].PartnerOrder.Count));
            Assert.Equal((true, false), (RomanceSystem.KnowsTheBadge(loaded, player, NpcId.MsMercer), RomanceSystem.KnowsTheBadge(loaded, player, NpcId.MrPembrook)));
        }
        var json = SaveSystem.Serialize(loaded);
        Assert.Equal(json, SaveSystem.Serialize(Load(json)));
    }

    [Fact]
    public void TheNewStaffTurnUpAtWorkInEveryOldSaveWithoutStandingOnAnyone()
    {
        var inTheirWay = JsonNode.Parse(Version4)!;
        foreach (var (player, spot) in new[] { (0, SchoolGarden.BesideTheBeds), (1, MusicRoom.PracticeCorner) })
            (inTheirWay["players"]![player]!["worldX"], inTheirWay["players"]![player]!["worldY"]) = (spot.X, spot.Y);
        foreach (var save in new[] { Version3, Version4, inTheirWay.ToJsonString() })
        {
            var loaded = Load(save);
            foreach (var id in new[] { NpcId.Clara, NpcId.Julian })
            {
                var npc = loaded.Npcs.Single(n => n.Id == id);
                var slot = WillowCreekWorld.ScheduledPlacement(id, loaded);
                Assert.Equal((slot.Zone, slot.X, slot.Y), (npc.Zone, npc.WorldX, npc.WorldY));
                foreach (var player in loaded.Players.Where(p => p.Zone == npc.Zone))
                    Assert.True(CombatSystem.Hypot(player.WorldX - npc.WorldX, player.WorldY - npc.WorldY) > 0.6f, $"{player.Name} is standing in {id}");
            }
            foreach (var player in loaded.Players)
            {
                var zone = WillowCreekWorld.GetZone(player.Zone);
                Assert.False(ZoneCollision.FeetBlocked(zone, player.WorldX, player.WorldY, ZoneCollision.GetColliders(zone, loaded)), $"{player.Name} is stuck");
            }
        }
    }

    [Fact]
    public void WhoeverStoppedWhereANewDoorIsDoesNotFallThroughIt()
    {
        var loaded = Load(Version3);
        var idle = new Dictionary<int, RpgInputState> { [0] = new(HotbarSelect: -1), [1] = new(HotbarSelect: -1) };
        for (var i = 0; i < 90; i++) RpgSimulation.Step(loaded, idle, 1f / 30f, []);
        Assert.Equal((ZoneId.ClassroomsHallway, ZoneId.Courtyard), (loaded.GetPlayer(0).Zone, loaded.GetPlayer(1).Zone));
        foreach (var player in loaded.Players)
        {
            var zone = WillowCreekWorld.GetZone(player.Zone);
            var feet = WorldGeometry.FootBox(player.WorldX, player.WorldY);
            Assert.False(zone.Portals.Any(p => feet.Intersects(p.TriggerRect)), $"{player.Name} is still in a doorway");
            Assert.False(ZoneCollision.FeetBlocked(zone, player.WorldX, player.WorldY, ZoneCollision.GetColliders(zone, loaded)), $"{player.Name} is stuck");
        }
    }

    [Fact]
    public void EveryVersionBeforeTheGardenLoadsAndSavesAgainAsThisOne()
    {
        for (var version = 1; version <= 3; version++)
        {
            var json = JsonNode.Parse(Version3)!.AsObject();
            json["saveVersion"] = version;
            var loaded = Load(json.ToJsonString());
            Assert.Equal(Constants.SaveSchemaVersion, loaded.SaveVersion);
            var again = Load(SaveSystem.Serialize(loaded));
            Assert.Equal((275, GardenSystem.PlotCount, 93f), (again.Money, again.Garden.Plots.Count, again.Grades.Scores[SubjectId.Homeroom]));
        }
    }

    [Fact]
    public void TheLastPaperBecomesTheHomeroomScoreOnce()
    {
        foreach (var letter in new[] { "A", "B", "C", "D", "F", null })
        {
            var json = JsonNode.Parse(Version3)!;
            json["schoolLife"]!["lastGrade"] = letter;
            var loaded = Load(json.ToJsonString());
            Assert.Equal(letter ?? "C", AcademicRecordSystem.LetterFor(loaded.Grades.Scores[SubjectId.Homeroom]));

            AcademicRecordSystem.AddCredit(loaded, SubjectId.Homeroom, -20f);
            var score = loaded.Grades.Scores[SubjectId.Homeroom];
            Assert.Equal(score, Load(SaveSystem.Serialize(loaded)).Grades.Scores[SubjectId.Homeroom]);
        }
    }

    [Fact]
    public void EverythingNewSurvivesARoundTrip()
    {
        var state = RpgSimulation.CreateNewCampaign();
        (state.Garden.Plots[4].Crop, state.Garden.Plots[4].DaysGrown, state.Garden.Plots[4].Watered) = (CropKind.MoonlightLavender, 3, true);
        (state.Garden.WateringCan, state.Garden.Harvested[CropKind.SunBerry]) = (7, 12);
        (state.Animals.Animals[2].Happiness, state.Animals.Animals[2].PettedToday, state.Animals.TroughFilled) = (65, true, true);
        (state.Animals.EggsWaiting, state.Animals.CloverWaiting) = (2, 1);
        (state.Music.RankPoints, state.Music.Readiness, state.Music.PracticedToday, state.Music.EasyMode) = (170, 62.5f, true, true);
        state.Music.Songs[SongId.HallwayStroll] = new SongProgress { Mastery = 40f, TimesPracticed = 3, BestMedal = RecitalMedal.Silver };
        state.Music.Ribbons.Add(new RecitalRibbon { DayNumber = 6, Song = SongId.HallwayStroll, Medal = RecitalMedal.Silver });
        AcademicRecordSystem.AddCredit(state, SubjectId.Agriculture, 12f);
        state.Grades.ReportCards.Add(AcademicRecordSystem.Preview(state));
        (state.Grades.Term, state.Grades.Honor) = (2, HonorTier.HonorRoll);
        CampusUpgrades.SetTier(state, CampusUpgradeKind.GardenBeds, 2);
        foreach (var id in RomanceSystem.Candidates) RomanceSystem.SetHearts(state, 0, id, 10);
        RomanceSystem.SetHearts(state, 1, NpcId.Julian, 4);
        RomanceSystem.Of(state, 1, NpcId.Julian).TriedGifts.Add("espresso_soda");
        state.Campus.HarvestsDonated = 2;

        var json = SaveSystem.Serialize(state);
        Assert.Equal(json, SaveSystem.Serialize(Load(json)));
    }

    [Fact]
    public void MissingAndEmptyPartsAreMadeWholeAgain()
    {
        foreach (var field in NewerFields)
        {
            foreach (var damage in new Action<JsonObject>[] { j => j.Remove(field), j => j[field] = null, j => j[field] = new JsonObject() })
            {
                var json = JsonNode.Parse(SaveSystem.Serialize(RpgSimulation.CreateNewCampaign()))!.AsObject();
                damage(json);
                AssertWhole(Load(json.ToJsonString()));
            }
            var inside = JsonNode.Parse(SaveSystem.Serialize(RpgSimulation.CreateNewCampaign()))![field]!.AsObject().Where(p => p.Value is JsonArray or JsonObject).Select(p => p.Key).ToList();
            foreach (var part in inside)
            {
                var json = JsonNode.Parse(SaveSystem.Serialize(RpgSimulation.CreateNewCampaign()))!;
                json[field]![part] = null;
                AssertWhole(Load(json.ToJsonString()));
            }
        }
    }

    [Fact]
    public void ValuesThatCannotBeAreBroughtBackIntoRange()
    {
        var state = RpgSimulation.CreateNewCampaign();
        state.Garden.Plots.RemoveRange(3, 12);
        (state.Garden.Plots[0].Crop, state.Garden.Plots[0].DaysGrown, state.Garden.Plots[1].DaysGrown) = (CropKind.SweetRadish, 99, 5);
        state.Garden.WateringCan = -4;
        state.Animals.Animals.RemoveAt(0);
        state.Animals.Animals[0].Happiness = 900;
        state.Animals.Animals.Add(new SchoolAnimal { Id = "goat_nobody" });
        state.Animals.EggsWaiting = -1;
        (state.Music.RankPoints, state.Music.Readiness) = (-5, 400f);
        state.Grades.Scores[SubjectId.Music] = 250f;
        state.Grades.Scores.Remove(SubjectId.Conduct);
        state.Grades.Term = 0;
        state.Campus.Tiers[CampusUpgradeKind.AnimalPen] = 40;

        var loaded = Load(SaveSystem.Serialize(state));
        Assert.Equal((100f, AcademicRecordSystem.StartingScore), (loaded.Grades.Scores[SubjectId.Music], loaded.Grades.Scores[SubjectId.Conduct]));
        AssertWhole(loaded);
        Assert.Equal((CropStage.Ready, 0), (GardenSystem.StageOf(loaded, 0), loaded.Garden.Plots[1].DaysGrown));
        Assert.Equal(AnimalSystem.MaxHappiness, loaded.Animals.Animals.Single(a => a.Id == "hen_pippin").Happiness);
        Assert.Equal(CampusUpgrades.TopTier(CampusUpgradeKind.AnimalPen), CampusUpgrades.TierOf(loaded, CampusUpgradeKind.AnimalPen));
    }

    private static void AssertWhole(GameState state)
    {
        Assert.Equal(GardenSystem.PlotCount, state.Garden.Plots.Count);
        Assert.Equal(AnimalSystem.Roster.Select(a => a.Id), state.Animals.Animals.Select(a => a.Id));
        Assert.Equal(Enum.GetValues<SubjectId>(), state.Grades.Scores.Keys.Order());
        foreach (var player in RomanceSystem.PlayerIds) Assert.Equal(RomanceSystem.Candidates.Order(), state.Romance.Players[player].Candidates.Keys.Order());
        Assert.True(state.Garden.WateringCan >= 0 && state.Animals.EggsWaiting >= 0 && state.Grades.Term >= 1 && state.Music.RankPoints >= 0 && state.Music.Readiness is >= 0f and <= 100f);
        CozyLife.StartNewDay(state);
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = new(HotbarSelect: -1) }, 1f / 30f, []);
        Assert.True(SaveSystem.Deserialize(SaveSystem.Serialize(state)) != null, "it should save again");
    }
}
