using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

/// <summary>Going out with somebody on campus: who can, when and where, how they get there, and what it does for two people.</summary>
public class CampusDateTests
{
    private const float Dt = 1f / 30f;
    private static readonly RpgInputState Nothing = new(HotbarSelect: -1);
    private static readonly RpgInputState Interact = new(InteractPressed: true, HotbarSelect: -1);

    internal static GameState OnATuesday(int hour, int hearts, MultiplayerMode mode = MultiplayerMode.Solo, params NpcId[] with)
    {
        var state = RpgSimulation.CreateNewCampaign(mode, "Sam", "Jules");
        state.Scene = null;
        // Past the first day at school, so Ms. Mercer has time to talk.
        foreach (var done in Enum.GetValues<MilestoneId>().Take(4)) CaseBoard.GetMilestone(state.CaseBoard, done)!.Completed = true;
        (state.Clock.DayNumber, state.Clock.DayOfWeek, state.Clock.Week, state.Clock.MinuteOfDay) = (9, DayOfWeekId.Tue, 2, hour * 60);
        foreach (var id in with.Length > 0 ? with : [.. RomanceSystem.Candidates]) RomanceSystem.SetHearts(state, 0, id, hearts);
        RpgSimulation.RefreshNpcSchedules(state);
        return state;
    }

    internal static NpcState Find(GameState state, NpcId id) => state.Npcs.Single(n => n.Id == id);

    internal static List<SimSoundEvent> Step(GameState state, RpgInputState keys, int playerId = 0)
    {
        var events = new List<SimSoundEvent>();
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [playerId] = keys }, Dt, events);
        return events;
    }

    private static bool Ask(GameState state, NpcId id, DateSpot spot, int playerId = 0) =>
        RomanceSystem.Apply(state, playerId, new RomanceRequest { Action = RomanceAction.AskOut, With = id, Spot = spot });

    private static void ANewDay(GameState state)
    {
        state.Clock.SleepToMorning();
        SchoolLifeSystems.ResetForNewDay(state);
        state.Clock.MinuteOfDay = 16 * 60;
        RpgSimulation.RefreshNpcSchedules(state);
    }

    [Fact]
    public void EveryDatePlaysThroughAndDoesTwoPeopleGood()
    {
        foreach (var spot in Enum.GetValues<DateSpot>())
            foreach (var id in RomanceSystem.Candidates) PlayThrough(spot, id);
    }

    private static void PlayThrough(DateSpot spot, NpcId id)
    {
        var state = OnATuesday(16, 6);
        var (spec, player, before) = (RomanceDates.Spec(spot), state.LocalPlayer, RomanceSystem.Of(state, 0, id).Points);
        (player.Stamina, state.Suspicion, state.Music.Readiness) = (10f, 50f, 0f);
        var charm = state.Skills[SkillId.Charm].Xp;
        CampusPlaces.Go(state, spec.Meet.Zone);
        RomanceDates.Start(state, 0, id, spot);
        var sat = false;
        var play = new ScenePlayer(state);
        Assert.True(play.PlayUntil(s =>
        {
            sat |= s.Scene is { LeaderSits: true } scene && scene.Find(SceneCast.KeyOf(s, id)) is { Seated: true };
            return s.Scene == null;
        }), "it never ended");

        Assert.Equal(spot != DateSpot.MusicDuet, sat);
        Assert.Equal(before + RomanceDates.Points, RomanceSystem.Of(state, 0, id).Points);
        Assert.True(player.Stamina >= 10f + spec.Stamina, $"{player.Stamina}");
        Assert.True(state.Suspicion <= 50f - spec.Calm, $"{state.Suspicion}");
        Assert.True(state.Music.Readiness >= spec.Readiness);
        Assert.True(state.Skills[SkillId.Charm].Xp >= charm + spec.CharmXp);
        Assert.Equal(16, state.Clock.Hour);
        Assert.True(state.Clock.MinuteOfDay >= 16 * 60 + 45);
        Assert.True(RomanceDates.DatedToday(state, 0));
        Assert.Equal(spec.Meet.Zone, player.Zone);
        Assert.Contains(play.Lines, l => l.CurrentText == DateTalk.Of(spot, id).Fond);
        Assert.Empty(RomanceDates.SetOutIn(player.Zone, state));
    }

    [Fact]
    public void TheSecondTimeTheyHaveSomethingElseToSayAndHearTheNewAnswer()
    {
        var state = OnATuesday(16, 10);
        var says = DateTalk.Of(DateSpot.WillowPicnic, NpcId.Clara);
        List<string> Go(int answer)
        {
            CampusPlaces.Go(state, ZoneId.Courtyard);
            RomanceDates.Start(state, 0, NpcId.Clara, DateSpot.WillowPicnic);
            var play = new ScenePlayer(state) { Pick = _ => answer };
            Assert.True(play.PlayUntil(s => s.Scene == null));
            return [.. play.Lines.Select(l => l.CurrentText)];
        }

        var first = Go(0);
        ANewDay(state);
        var second = Go(2);
        Assert.Contains(says.Tale, first);
        Assert.Contains(says.Answers[0].Reply, first);
        Assert.Contains(says.NextTale, second);
        Assert.Contains(says.Answers[2].Reply, second);
        Assert.DoesNotContain(says.Tale, second);
        Assert.DoesNotContain(says.Answers[0].Reply, second);
    }

    [Fact]
    public void NobodyIsAskedOutBeforeTheBadgeAndFourHearts()
    {
        foreach (var id in RomanceSystem.Candidates)
        {
            var state = OnATuesday(10, 3);
            RomancePresets.Visit(state, id);
            Assert.False(RomanceDates.CanEverAsk(state, 0, id), $"{id} at 3 hearts");
            RomanceSystem.SetHearts(state, 0, id, 4);
            RomanceSystem.Of(state, 0, id).BadgeRevealed = false;
            Assert.False(RomanceDates.CanEverAsk(state, 0, id), $"{id} still thinks this is a student");
            Assert.False(Ask(state, id, DateSpot.WillowPicnic));
            Step(state, Interact);
            Assert.DoesNotContain(RpgSimulation.GetDialogue(state, 0)?.Choices ?? [], c => c.Contains("together", StringComparison.Ordinal));

            RomanceSystem.Of(state, 0, id).BadgeRevealed = true;
            Assert.True(Ask(state, id, DateSpot.WillowPicnic), $"{id} would love to");
        }
    }

    [Fact]
    public void OneDateADayAndOneAWeekUntilTheyAreTogether()
    {
        var state = OnATuesday(12, 6);
        RomancePresets.GoOnADate(state, NpcId.Clara, DateSpot.GardenStroll);
        Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null));
        Assert.Equal("again tomorrow", RomanceDates.WhyNotNow(state, 0, NpcId.Julian)!);
        RomancePresets.Visit(state, NpcId.Julian);
        Assert.False(Ask(state, NpcId.Julian, DateSpot.MusicDuet));

        ANewDay(state);
        Assert.True(RomanceDates.WhyNotNow(state, 0, NpcId.Julian) == null);
        Assert.Equal("again on Monday", RomanceDates.WhyNotNow(state, 0, NpcId.Clara)!);
        RomanceSystem.SetHearts(state, 0, NpcId.Clara, 9);
        Assert.True(RomanceSystem.IsPartner(state, 0, NpcId.Clara));
        Assert.True(RomanceDates.WhyNotNow(state, 0, NpcId.Clara) == null);
    }

    [Fact]
    public void ThePlayerPicksThePlaceInTheTalkMenu()
    {
        var state = OnATuesday(10, 10);
        RomancePresets.Visit(state, NpcId.Clara);
        Step(state, Interact);
        var menu = RpgSimulation.GetDialogue(state, 0)!;
        Step(state, Nothing with { HotbarSelect = menu.Choices.ToList().FindIndex(c => c.StartsWith("Go on a date", StringComparison.Ordinal)) });
        var places = RpgSimulation.GetDialogue(state, 0)!;
        Assert.Equal(5, places.Choices.Count);
        Assert.Equal(DateTalk.AskWhere(NpcId.Clara), places.CurrentText);
        // She is standing in the garden already, so they just go.
        Step(state, Nothing with { HotbarSelect = 0 });
        Assert.Equal((SceneId.GardenStroll, NpcId.Clara), (state.Scene!.Id, state.Scene.With!.Value));
    }

    [Fact]
    public void SomebodyElsewhereWalksThereThroughTheDoorsAndTheDateStartsWithHello()
    {
        var state = OnATuesday(10, 10);
        CampusPlaces.Go(state, ZoneId.SchoolGarden);
        RomancePresets.Visit(state, NpcId.Clara);
        Assert.True(Ask(state, NpcId.Clara, DateSpot.WillowPicnic));
        Assert.True(state.Scene == null);
        Assert.Equal(DateTalk.SeeYouThere(NpcId.Clara), RpgSimulation.GetDialogue(state, 0)!.CurrentText);
        Assert.Contains("under the Courtyard willow", state.ToastMessage!, StringComparison.Ordinal);
        state.ActiveDialogueByPlayer.Clear();

        var clara = Find(state, NpcId.Clara);
        var (x, y, steps) = (clara.WorldX, clara.WorldY, 0);
        while (clara.Zone == ZoneId.SchoolGarden && steps++ < 1200)
        {
            Step(state, Nothing);
            if (clara.Zone != ZoneId.SchoolGarden) break;
            Assert.True(CombatSystem.Hypot(clara.WorldX - x, clara.WorldY - y) < 0.25f, "she jumped");
            (x, y) = (clara.WorldX, clara.WorldY);
        }
        Assert.InRange(steps, 30, 1100);
        Assert.Equal(ZoneId.Courtyard, clara.Zone);
        var meet = RomanceDates.Spec(DateSpot.WillowPicnic).Meet;
        for (var i = 0; i < 60; i++) Step(state, Nothing);
        Assert.Equal((meet.Zone, meet.X, meet.Y), (clara.Zone, clara.WorldX, clara.WorldY));

        CampusPlaces.Go(state, ZoneId.Courtyard);
        RomancePresets.Visit(state, NpcId.Clara);
        Step(state, Interact);
        Assert.Equal(SceneId.WillowPicnic, state.Scene?.Id);
    }

    [Fact]
    public void APlanForLaterWaitsForItsHourAndIsGoneTheNextDay()
    {
        var state = OnATuesday(10, 10);
        RomancePresets.Visit(state, NpcId.Julian);
        Assert.True(Ask(state, NpcId.Julian, DateSpot.RooftopTea));
        Assert.Contains("from 16:00", state.ToastMessage!, StringComparison.Ordinal);
        RpgSimulation.RefreshNpcSchedules(state);
        Assert.Equal(ZoneId.MusicRoom, Find(state, NpcId.Julian).Zone);
        state.Clock.MinuteOfDay = 16 * 60;
        RpgSimulation.RefreshNpcSchedules(state);
        Assert.Equal((ZoneId.Rooftop, 14.0f), (Find(state, NpcId.Julian).Zone, Find(state, NpcId.Julian).WorldX));
        state.Clock.MinuteOfDay = 19 * 60;
        Assert.True(RomanceDates.PlanOf(state, 0) == null);

        state.Clock.MinuteOfDay = 16 * 60;
        ANewDay(state);
        Assert.True(RomanceDates.PlanOf(state, 0) == null);
        Assert.True(RomanceDates.WaitsAt(state, NpcId.Julian) == null);
    }

    [Fact]
    public void ANewPlanSendsTheFirstOneHome()
    {
        var state = OnATuesday(10, 10);
        RomancePresets.Visit(state, NpcId.Clara);
        Assert.True(Ask(state, NpcId.Clara, DateSpot.WillowPicnic));
        RomancePresets.Visit(state, NpcId.Julian);
        Assert.True(Ask(state, NpcId.Julian, DateSpot.GardenStroll));
        Assert.Equal(NpcId.Julian, RomanceDates.PlanOf(state, 0)!.With);
        RpgSimulation.RefreshNpcSchedules(state);
        Assert.True(RomanceDates.WaitsAt(state, NpcId.Clara) == null);
        Assert.NotEqual(RomanceDates.Spec(DateSpot.WillowPicnic).Meet.Zone, Find(state, NpcId.Clara).Zone);
    }

    [Fact]
    public void PlacesThatAreShutOrSpokenForSaySo()
    {
        var state = OnATuesday(20, 10);
        Assert.True(RomanceDates.WhyNotThere(state, 0, RomanceDates.Spec(DateSpot.GardenStroll)) != null);
        Assert.True(RomanceDates.WhyNotThere(state, 0, RomanceDates.Spec(DateSpot.RooftopTea)) != null);
        Assert.True(RomanceDates.WhyNotThere(state, 0, RomanceDates.Spec(DateSpot.MusicDuet)) == null);

        state = OnATuesday(16, 10);
        foreach (var id in Enum.GetValues<MilestoneId>().TakeWhile(m => m != MilestoneId.RooftopShowdown)) CaseBoard.GetMilestone(state.CaseBoard, id)!.Completed = true;
        Assert.True(WillowCreekWorld.IsRoofTaken(state));
        Assert.True(RomanceDates.WhyNotThere(state, 0, RomanceDates.Spec(DateSpot.RooftopTea)) != null);
        RpgSimulation.RefreshNpcSchedules(state);
        Assert.NotEqual(ZoneId.Rooftop, Find(state, NpcId.MrPembrook).Zone);

        // Every refusal fits where it is shown.
        foreach (var spec in RomanceDates.Spots)
        {
            state.Clock.MinuteOfDay = 23 * 60;
            var why = RomanceDates.WhyNotThere(state, 0, spec)!;
            Assert.True(DialogueLayout.Wrap(why, DialogueLayout.TextChars).Count <= DialogueLayout.TextLines, why);
        }
    }

    [Fact]
    public void EveryLineAboutGoingOutFitsItsBox()
    {
        foreach (var id in RomanceSystem.Candidates)
        {
            foreach (var line in new[] { DateTalk.AskWhere(id), DateTalk.SeeYouThere(id), RomanceCatalog.AboutMornings(id, true), RomanceCatalog.AboutMornings(id, false) })
                Assert.True(DialogueLayout.Wrap(line, DialogueLayout.TextChars).Count <= DialogueLayout.TextLines, line);
            foreach (var hour in new[] { 7, 10, 16, 20 })
            {
                var state = OnATuesday(hour, 10);
                if (!RomancePresets.CanVisit(state, id)) continue;
                RomancePresets.Visit(state, id);
                Step(state, Interact);
                var menu = RpgSimulation.GetDialogue(state, 0)!;
                Assert.All(menu.Choices, c => Assert.True(c.Length <= 50, c));
                Step(state, Nothing with { HotbarSelect = 2 });
                Assert.All(RpgSimulation.GetDialogue(state, 0)!.Choices, c => Assert.True(c.Length <= 50, c));
            }
        }
    }

    [Fact]
    public void MrPembrookSpendsHisBreakOnTheRoofAndTakesTheStairs()
    {
        for (var hour = 7; hour < 22; hour++)
            Assert.Equal(hour is >= 16 and < 19, Find(OnATuesday(hour, 0), NpcId.MrPembrook) is { Zone: ZoneId.Rooftop });

        foreach (var watched in new[] { ZoneId.ClassroomsHallway, ZoneId.Rooftop })
        {
            var state = OnATuesday(15, 0);
            CampusPlaces.Go(state, watched);
            var warden = Find(state, NpcId.MrPembrook);
            var colliders = ZoneCollision.GetColliders(WillowCreekWorld.GetZone(watched), state);
            var seen = 0;
            foreach (var hour in new[] { 16, 19 })
            {
                state.Clock.MinuteOfDay = hour * 60 - 0.01f;
                var (zone, x, y) = (warden.Zone, warden.WorldX, warden.WorldY);
                for (var i = 0; i < 1000 && (state.Clock.Hour < hour || warden.WalkSeconds != 0f); i++)
                {
                    Step(state, Nothing);
                    if (warden.Zone == watched && zone == watched)
                    {
                        Assert.True(CombatSystem.Hypot(warden.WorldX - x, warden.WorldY - y) < 0.25f, $"he jumped in the {watched}");
                        Assert.False(ZoneCollision.FeetBlocked(WillowCreekWorld.GetZone(watched), warden.WorldX, warden.WorldY, colliders));
                        if (warden.WorldX != x || warden.WorldY != y) seen++;
                    }
                    (zone, x, y) = (warden.Zone, warden.WorldX, warden.WorldY);
                }
                Assert.Equal(hour == 16, warden.Zone == ZoneId.Rooftop);
            }
            Assert.True(seen > 30, $"nobody saw him walk in the {watched}");
        }
    }

    [Fact]
    public void WhereTheyWaitIsOpenGroundAwayFromTheDoors()
    {
        var state = OnATuesday(16, 10);
        foreach (var tier in new[] { 1, 2, 3 })
        {
            foreach (var kind in Enum.GetValues<CampusUpgradeKind>()) CampusUpgrades.SetTier(state, kind, Math.Min(tier, CampusUpgrades.TopTier(kind)));
            foreach (var (where, meet) in RomanceDates.Spots.Select(s => (s.Name, s.Meet)).Append(("his break", WillowCreekWorld.ByTheChamomile)))
            {
                var zone = WillowCreekWorld.GetZone(meet.Zone);
                Assert.False(ZoneCollision.FeetBlocked(zone, meet.X, meet.Y, ZoneCollision.GetColliders(zone, state)), $"{where} at tier {tier}");
                Assert.False(zone.Portals.Any(p => CombatSystem.Hypot(p.TriggerRect.X + p.TriggerRect.W / 2f - meet.X, p.TriggerRect.Y + p.TriggerRect.H / 2f - meet.Y) < 1.5f), $"{where} is in a doorway");
            }
        }
    }

    [Fact]
    public void ADateInASaveStartsAgainWithTheSamePerson()
    {
        var state = OnATuesday(16, 10);
        RomancePresets.GoOnADate(state, NpcId.Julian, DateSpot.RooftopTea);
        var play = new ScenePlayer(state);
        Assert.True(play.PlayUntil(s => s.Scene is { LeaderSits: true }));
        var loaded = SaveSystem.Deserialize(SaveSystem.Serialize(state))!;
        Assert.Equal((SceneId.RooftopTea, NpcId.Julian, false), (loaded.Scene!.Id, loaded.Scene.With!.Value, loaded.Scene.LeaderSits));
        Assert.True(new ScenePlayer(loaded).PlayUntil(s => s.Scene == null));
        Assert.Equal(1, RomanceSystem.Of(loaded, 0, NpcId.Julian).Dates[DateSpot.RooftopTea]);
        Assert.Equal(1, SaveSystem.Deserialize(SaveSystem.Serialize(loaded))!.Romance.Players[0].Candidates[NpcId.Julian].Dates[DateSpot.RooftopTea]);
    }

    [Fact]
    public void AGuestGoesOutWhileTheHostKeepsWatch()
    {
        var host = OnATuesday(16, 0, MultiplayerMode.Host);
        RomanceSystem.SetHearts(host, 1, NpcId.Clara, 10);
        CampusPlaces.Go(host, ZoneId.SchoolGarden);
        RomancePresets.Visit(host, NpcId.Clara);
        var (hostPlayer, guestPlayer) = (host.GetPlayer(0), host.GetPlayer(1));
        (guestPlayer.IsConnected, guestPlayer.Zone, guestPlayer.WorldX, guestPlayer.WorldY) = (true, hostPlayer.Zone, hostPlayer.WorldX, hostPlayer.WorldY);
        var request = new NetMessage { Type = NetMessage.RomanceType, Romance = new RomanceRequest { Action = RomanceAction.AskOut, With = NpcId.Clara, Spot = DateSpot.GardenStroll } };
        Assert.True(CozyLife.Apply(host, 1, Protocol.Decode(Protocol.Encode(request))!));
        Assert.Equal((1, NpcId.Clara), (host.Scene!.LeaderId, host.Scene.With!.Value));

        var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");
        void Sync() => Protocol.Decode(Protocol.Encode(new NetMessage { Type = "state_snapshot", Snapshot = RpgSnapshot.Pack(host) }))!.Snapshot!.ApplyToGuest(guest);
        var play = new ScenePlayer(host);
        Assert.True(play.PlayUntil(s => s.Scene is { LeaderSits: true }));
        Sync();
        Assert.Equal((true, true, NpcId.Clara), (guest.Scene!.LeaderSits, guest.Scene.TableIsSet, guest.Scene.With!.Value));
        Assert.True(play.PlayUntil(s => s.Scene == null));
        Sync();
        Assert.Contains(play.Lines, l => l.Speaker == "Sam");
        Assert.Equal((false, true), (RomanceDates.DatedToday(guest, 0), RomanceDates.DatedToday(guest, 1)));
        Assert.Equal(1, RomanceSystem.Of(guest, 1, NpcId.Clara).Dates[DateSpot.GardenStroll]);
    }

    [Fact]
    public void TwoPlayersDoNotMeetTheSamePersonOrTheSameTeapot()
    {
        var state = OnATuesday(10, 10, MultiplayerMode.Host);
        foreach (var id in RomanceSystem.Candidates) RomanceSystem.SetHearts(state, 1, id, 10);
        state.GetPlayer(1).IsConnected = true;
        RomancePresets.Visit(state, NpcId.Clara);
        Assert.True(Ask(state, NpcId.Clara, DateSpot.RooftopTea));
        Assert.Equal("has plans today", RomanceDates.WhyNotNow(state, 1, NpcId.Clara)!);
        Assert.True(RomanceDates.WhyNotNow(state, 1, NpcId.Julian) == null);
        Assert.True(RomanceDates.WhyNotThere(state, 1, RomanceDates.Spec(DateSpot.RooftopTea)) != null);
        Assert.True(RomanceDates.WhyNotThere(state, 1, RomanceDates.Spec(DateSpot.WillowPicnic)) == null);
    }

    [Fact]
    public void ADateEndsWhenTheOneWhoWasOnItLeaves()
    {
        var state = OnATuesday(16, 10, MultiplayerMode.Host);
        RomanceSystem.SetHearts(state, 1, NpcId.Clara, 10);
        state.GetPlayer(1).IsConnected = true;
        RomanceDates.Start(state, 1, NpcId.Clara, DateSpot.GardenStroll);
        state.GetPlayer(1).IsConnected = false;
        SceneDirector.PartnerLeft(state);
        Assert.True(state.Scene == null);
        Assert.False(RomanceDates.DatedToday(state, 1));
        Step(state, Nothing);
    }

    [Fact]
    public void OneClickOfTheMenuStartsEachDateAndEveryoneGetsATurn()
    {
        var state = OnATuesday(21, 0);
        RomancePresets.All.Single(p => p.Name == "all-partners").Run(state);
        foreach (var spec in RomanceDates.Spots)
        {
            var met = new List<NpcId>();
            for (var i = 0; i < 4; i++)
            {
                RomancePresets.Outings(state).Single(o => o.Name == $"date-{spec.Spot}").Run!();
                Assert.Equal(spec.Scene, state.Scene!.Id);
                Assert.All(RomancePresets.Outings(state), o => Assert.True(o.Run == null));
                met.Add(state.Scene.With!.Value);
                Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null));
            }
            Assert.Equal(spec.Host, met[0]);
            Assert.Equal(4, met.Distinct().Count());
        }
    }
}
