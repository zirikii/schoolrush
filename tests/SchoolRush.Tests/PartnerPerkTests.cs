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

    private static bool Ask(GameState state, MusicAction action, int player = 0, float accuracy = 0f, SongId song = SongId.WillowMorning) =>
        MusicSystem.Apply(state, player, new MusicRequest { Action = action, Song = song, Instrument = InstrumentKind.Guitar, Accuracy = accuracy }, []);

    private static GameState OnStage(params NpcId[] partners)
    {
        var state = With(partners);
        CampusPlaces.Go(state, ZoneId.MusicRoom);
        state.Music.Readiness = 100f;
        Assert.True(Ask(state, MusicAction.BeginRecital));
        return state;
    }

    private static void StepUntil(GameState state, Func<bool> until, float seconds, string what)
    {
        for (var t = 0f; !until(); t += 1f / 30f)
        {
            Assert.True(t < seconds, what);
            Step(state, Nothing);
        }
    }

    // Recitals

    [Fact]
    public void EveryPartnerMakesTheTimingALittleKinderUpToALimit()
    {
        Assert.Equal([0f, 0.08f, 0.10f, 0.12f, 0.14f, 0.14f], Enumerable.Range(0, 6).Select(n => MathF.Round(RecitalCheering.Forgiveness(n), 3)));
        foreach (var easy in new[] { false, true })
        {
            var alone = new RhythmSession(SongId.WillowMorning, InstrumentKind.Guitar, easy);
            var cheered = new RhythmSession(SongId.WillowMorning, InstrumentKind.Guitar, easy, forRecital: true, forgiveness: RecitalCheering.Forgiveness(4));
            Assert.Equal((alone.PerfectWindow * 1.14f, alone.GoodWindow * 1.14f), (cheered.PerfectWindow, cheered.GoodWindow));
            Assert.Equal(0f, alone.Forgiveness);
        }
    }

    /// <summary>The same press, a hair too late for an empty room, lands in front of people who love you.</summary>
    [Fact]
    public void AFrontRowTurnsAMissIntoAGoodNoteAndAGoodNoteIntoAPerfectOne()
    {
        NoteResult? PressLate(float seconds, float forgiveness)
        {
            var session = new RhythmSession(SongId.WillowMorning, InstrumentKind.Guitar, easy: false, forRecital: true, forgiveness: forgiveness);
            var note = session.NextNote();
            while (session.Seconds < session.TimeOf(note) + seconds - 0.0005f) session.Step(0.001f);
            session.Press(session.Chart.Notes[note].Lane);
            return session.ResultOf(note);
        }
        var four = RecitalCheering.Forgiveness(4);
        Assert.Equal((NoteResult.Good, NoteResult.Perfect), (PressLate(0.070f, 0f), PressLate(0.070f, four)));
        Assert.Equal((NoteResult.Missed, NoteResult.Good), (PressLate(0.160f, 0f), PressLate(0.160f, four)));
        Assert.Equal((NoteResult.Missed, NoteResult.Missed), (PressLate(0.180f, 0f), PressLate(0.180f, four)));
    }

    [Fact]
    public void ALiveRecitalIsJudgedKindlyAndAPracticeIsNot()
    {
        RhythmSession Playing(GameState state)
        {
            var play = new RhythmPlay();
            for (var i = 0; i < 30 * 60 && play.Session == null; i++)
            {
                Step(state, Nothing);
                play.Update(state, 1f / 30f, []);
            }
            return play.Session!;
        }
        foreach (var partners in new NpcId[][] { [], [NpcId.Clara], [NpcId.Clara, NpcId.Julian], [.. RomanceSystem.Candidates] })
        {
            var session = Playing(OnStage(partners));
            Assert.True(session.ForRecital);
            Assert.Equal(RecitalCheering.Forgiveness(partners.Length), session.Forgiveness);
        }
        var practising = With([.. RomanceSystem.Candidates]);
        CampusPlaces.Go(practising, ZoneId.MusicRoom);
        Assert.True(Ask(practising, MusicAction.StartPractice));
        Assert.Equal(0f, Playing(practising).Forgiveness);
    }

    /// <summary>Every set of partners in every order they could have got together: 65 ways to fill the room.</summary>
    [Fact]
    public void NobodyEverSitsOnAnybodyElse()
    {
        static IEnumerable<NpcId[]> Orders(NpcId[] so) =>
            RomanceSystem.Candidates.Where(id => !so.Contains(id)).SelectMany(id => Orders([.. so, id])).Prepend(so);
        var ways = Orders([]).ToList();
        Assert.Equal(65, ways.Count);
        foreach (var partners in ways)
        {
            var state = OnStage(partners);
            var recital = state.Music.Recital!;
            var how = string.Join(", ", partners);
            Assert.Equal(recital.Audience.Count, recital.Seats.Values.Distinct().Count());
            Assert.Equal(recital.Audience.Order(), recital.Seats.Keys.Order());
            Assert.Equal(Enumerable.Range(0, partners.Length), partners.Select(id => recital.Seats[id]));
            Assert.All(new[] { NpcId.Rocco, NpcId.MsMercer, NpcId.UncleLou, NpcId.Tessa, NpcId.Danny, NpcId.Nadia }, id => Assert.True(recital.Seats.ContainsKey(id), $"{how}: no chair for {id}"));
            Assert.Equal(6, recital.Seats.Values.Count(s => s < MusicRoom.SeatsInARow));
            Assert.False(recital.Seats.ContainsValue(2 * MusicRoom.SeatsInARow - 1), $"{how}: somebody took the chair with Julian's coat on it");
            var julian = Recitals.PlaceFor(state, NpcId.Julian)!.Value;
            Assert.Equal(partners.Contains(NpcId.Julian) ? MusicRoom.Seats[recital.Seats[NpcId.Julian]] : MusicRoom.InTheWings, julian);
        }
    }

    [Fact]
    public void AllFourComeInThroughTheDoorAndFillTheFrontRow()
    {
        var state = OnStage([.. RomanceSystem.Candidates]);
        var recital = state.Music.Recital!;
        Assert.Equal("4 partners are in the front row. Timing is 14% kinder.", RecitalCheering.WhatItDoes(recital)!);
        var before = recital.Audience.ToDictionary(id => id, id => (Find(state, id).Zone, Find(state, id).WorldX, Find(state, id).WorldY));
        StepUntil(state, () =>
        {
            foreach (var id in recital.Audience)
            {
                var npc = Find(state, id);
                var (zone, x, y) = before[id];
                before[id] = (npc.Zone, npc.WorldX, npc.WorldY);
                if (zone == ZoneId.MusicRoom && npc.Zone == zone) Assert.True(CombatSystem.Hypot(npc.WorldX - x, npc.WorldY - y) < 0.25f, $"{id} jumped");
            }
            return recital.Phase != RecitalPhase.Gathering;
        }, 30f, "they never sat down");
        foreach (var id in recital.Audience)
        {
            var (npc, seat) = (Find(state, id), MusicRoom.Seats[recital.Seats[id]]);
            Assert.Equal((seat.Zone, seat.X, seat.Y, Direction.N, true), (npc.Zone, npc.WorldX, npc.WorldY, npc.Facing, npc.Seated));
        }

        // Nine hearts is so close to the most there is that the medal alone would fill it.
        foreach (var id in RomanceSystem.Candidates) RomanceSystem.Of(state, 0, id).Points = RomanceSystem.PointsFor(8);
        var points = RomanceSystem.Candidates.ToDictionary(id => id, id => RomanceSystem.Of(state, 0, id).Points);
        StepUntil(state, () => recital.Phase == RecitalPhase.Playing, 10f, "the song never began");
        state.Callouts.Clear();
        Assert.True(Ask(state, MusicAction.FinishRecital, accuracy: 0.9f));
        Assert.Equal(4, state.Callouts.Count);
        StepUntil(state, () => recital.Phase == RecitalPhase.Medal, 10f, "no medal");
        Assert.All(RomanceSystem.Candidates, id => Assert.Equal(points[id] + recital.Hearts + RecitalCheering.Points, RomanceSystem.Of(state, 0, id).Points));

        Assert.True(Ask(state, MusicAction.TakeBow));
        for (var i = 0; i < 30 * 60; i++) Step(state, Nothing);
        Assert.All(RomanceSystem.Candidates, id => Assert.False(Find(state, id).Seated, $"{id} never went home"));
        Assert.All(RomanceSystem.Candidates, id => Assert.Equal(WillowCreekWorld.ScheduledPlacement(id, state).Zone, Find(state, id).Zone));
    }

    /// <summary>Without a partner's seat Mr. Pembrook hears it through his window, and Clara from the shed.</summary>
    [Fact]
    public void TheNextDayTheyTalkAboutTheRecitalFromWhereTheySat()
    {
        foreach (var id in new[] { NpcId.MrPembrook, NpcId.Clara })
        {
            string? AfterARecital(GameState state)
            {
                Assert.True(Ask(state, MusicAction.Hurry));
                var recital = state.Music.Recital!;
                StepUntil(state, () => recital.Phase == RecitalPhase.Playing, 10f, "the song never began");
                Assert.True(Ask(state, MusicAction.FinishRecital, accuracy: 0.9f));
                StepUntil(state, () => recital.Phase == RecitalPhase.Medal, 10f, "no medal");
                state.Clock.DayNumber++;
                RomanceSystem.SetHearts(state, 0, id, 9);
                return CampusChatter.LineFor(SaveSystem.Deserialize(SaveSystem.Serialize(state))!, 0, id);
            }
            var line = AfterARecital(OnStage(id))!;
            Assert.Contains("front row", line, StringComparison.OrdinalIgnoreCase);
            Assert.True(DialogueLayout.Wrap(line, DialogueLayout.TextChars).Count <= DialogueLayout.TextLines, line);
            // Getting together the day after does not put them in a chair they never had.
            Assert.DoesNotContain("front row", AfterARecital(OnStage())!, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void TheyCheerJustTheSameWithoutAMedal()
    {
        var state = OnStage(NpcId.Clara, NpcId.MrPembrook);
        Assert.True(Ask(state, MusicAction.Hurry));
        var recital = state.Music.Recital!;
        StepUntil(state, () => recital.Phase == RecitalPhase.Playing, 10f, "the song never began");
        var (clara, mercer) = (RomanceSystem.Of(state, 0, NpcId.Clara).Points, RomanceSystem.Of(state, 0, NpcId.MsMercer).Points);
        Assert.True(Ask(state, MusicAction.FinishRecital, accuracy: 0.1f));
        StepUntil(state, () => recital.Phase == RecitalPhase.Medal, 10f, "it never ended");
        Assert.Equal((RecitalMedal.None, clara + RecitalCheering.Points, mercer), (recital.Medal, RomanceSystem.Of(state, 0, NpcId.Clara).Points, RomanceSystem.Of(state, 0, NpcId.MsMercer).Points));
    }

    [Fact]
    public void InCoopEverybodysPartnersComeAndTheGuestIsJudgedKindlyToo()
    {
        var host = OnATuesday(16, 0, MultiplayerMode.Host);
        host.GetPlayer(1).IsConnected = true;
        RomanceSystem.SetHearts(host, 0, NpcId.Clara, 9);
        RomanceSystem.SetHearts(host, 1, NpcId.Julian, 9);
        RomanceSystem.SetHearts(host, 1, NpcId.Clara, 9);
        CampusPlaces.Go(host, ZoneId.MusicRoom);
        (host.GetPlayer(1).Zone, host.Music.Readiness) = (ZoneId.MusicRoom, 100f);
        Assert.True(Ask(host, MusicAction.BeginRecital, player: 1) && Ask(host, MusicAction.Hurry, player: 1));
        var recital = host.Music.Recital!;
        Assert.Equal([NpcId.Clara, NpcId.Julian], recital.Cheering);
        StepUntil(host, () => recital.Phase == RecitalPhase.Playing, 10f, "the song never began");
        for (var i = 0; i < 30 * 8 && host.GetPlayer(1).Performance is not { InPlace: true, Playing: true }; i++) Step(host, Nothing);

        var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");
        Protocol.Decode(Protocol.Encode(new NetMessage { Type = "state_snapshot", Snapshot = RpgSnapshot.Pack(host) }))!.Snapshot!.ApplyToGuest(guest);
        guest.LocalPlayerId = 1;
        var play = new RhythmPlay();
        play.Update(guest, 1f / 30f, []);
        Assert.Equal(RecitalCheering.Forgiveness(2), play.Session!.Forgiveness);
        Assert.Equal(Recitals.SeatFor(host, NpcId.Julian), Recitals.SeatFor(guest, NpcId.Julian));

        var points = new[] { 0, 1 }.Select(p => RomanceSystem.Of(host, p, NpcId.Julian).Points).ToArray();
        Assert.True(Ask(host, MusicAction.FinishRecital, player: 1, accuracy: 0.1f));
        StepUntil(host, () => recital.Phase == RecitalPhase.Medal, 10f, "it never ended");
        Assert.Equal([points[0], points[1] + RecitalCheering.Points], new[] { 0, 1 }.Select(p => RomanceSystem.Of(host, p, NpcId.Julian).Points));
    }

    [Fact]
    public void ADateWaitsForTheLastSong()
    {
        var state = OnStage(NpcId.Clara);
        Assert.Equal("after the recital", RomanceDates.WhyNotNow(state, 0, NpcId.Clara)!);
        state.Romance.Players[0].Plan = new DatePlan { With = NpcId.Clara, Spot = DateSpot.MusicDuet, Day = state.Clock.DayNumber };
        Assert.False(RomanceDates.StartIfHere(state, 0, Find(state, NpcId.Clara)));
        Assert.True(state.Scene == null && state.Music.Recital != null);
    }

    // Mr. Pembrook's own perks

    [Fact]
    public void MrPembrookPassesHisPartnersRoomWithoutLooking()
    {
        foreach (var partner in new[] { false, true })
        {
            var state = With();
            RomanceSystem.SetHearts(state, 0, NpcId.MrPembrook, partner ? 9 : 8);
            CampusPlaces.Go(state, ZoneId.DormRoom);
            (state.Suspicion, state.Dorm.CorkboardDisguised) = (30f, false);
            var charm = state.Skills[SkillId.Charm].Xp;
            var result = DormCustomization.RunSurpriseInspection(state, 0, attemptCharmTalk: false);
            Assert.True(result.CorkboardExposed);
            Assert.Equal(partner, result.Passed);
            Assert.Equal(partner ? 22f : 30f + result.SuspicionAdded, state.Suspicion, 2);
            Assert.Equal((partner ? 15 : 0, partner ? 1 : 0), (state.Skills[SkillId.Charm].Xp - charm, state.Dorm.InspectionsPassed));
            Assert.True(partner ? RpgSimulation.GetDialogue(state, 0)?.Who == SceneCast.Pembrook : !RpgSimulation.HasActiveDialogue(state, 0));
        }
    }

    [Fact]
    public void TheInspectionPassWorksAtTheDoorAndForWhoeverSharesTheRoom()
    {
        var state = OnATuesday(16, 0, MultiplayerMode.Host);
        state.GetPlayer(1).IsConnected = true;
        RomanceSystem.SetHearts(state, 1, NpcId.MrPembrook, 9);
        CampusPlaces.Go(state, ZoneId.ClassroomsHallway);
        (state.Clock.DayNumber, state.Suspicion) = (9, 45f);
        var door = WillowCreekWorld.GetZone(ZoneId.ClassroomsHallway).Portals.Single(p => p.TargetZone == ZoneId.DormRoom);
        Assert.True(RpgSimulation.TryTransferZone(state, state.LocalPlayer, door, []));
        Assert.Equal((1, 0, 37f), (state.Dorm.InspectionsPassed, state.Dorm.InspectionsFailed, state.Suspicion));
        state.GetPlayer(1).IsConnected = false;
        Assert.False(DormCustomization.RunSurpriseInspection(state, 0, attemptCharmTalk: false).Passed);
    }

    private static GameState AfterCurfew(bool partner, int minute = 5)
    {
        var state = OnATuesday(CurfewWalk.From, 0);
        state.Clock.MinuteOfDay += minute;
        (state.CurfewWarnedToday, state.Suspicion) = (true, 20f);
        RomanceSystem.SetHearts(state, 0, NpcId.MrPembrook, partner ? 9 : 8);
        CampusPlaces.Go(state, ZoneId.ClassroomsHallway);
        Step(state, Nothing);
        StandInTheBeam(state);
        return state;
    }

    private static void StandInTheBeam(GameState state)
    {
        var patrol = state.CurfewPatrol;
        (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (patrol.WorldX + MathF.Cos(patrol.FacingAngleRad) * 1.5f, patrol.WorldY + MathF.Sin(patrol.FacingAngleRad) * 1.5f);
    }

    [Fact]
    public void UntilElevenNobodyIsLookingForHisPartner()
    {
        foreach (var partner in new[] { false, true })
        {
            var state = AfterCurfew(partner);
            for (var i = 0; i < 30 * 3 && state.LocalPlayer.Zone == ZoneId.ClassroomsHallway; i++)
            {
                StandInTheBeam(state);
                Step(state, Nothing);
            }
            Assert.Equal((partner ? 0 : 1, partner ? ZoneId.ClassroomsHallway : ZoneId.DormRoom), (state.CurfewPatrol.CaughtCount, state.LocalPlayer.Zone));
            Assert.Equal(partner, state.Suspicion < 20f);
            Assert.Equal((0, partner), (state.CurfewPatrol.SlipsPastCount, CurfewWalk.HasPass(state, 0)));
        }
    }

    [Fact]
    public void AtElevenThereIsAMomentToGetHomeAndThenHeLooksAgain()
    {
        var state = AfterCurfew(partner: true, minute: 59);
        StepUntil(state, () => state.Clock.Hour == CurfewWalk.Until, 5f, "it never got to eleven");
        Step(state, Nothing);
        Assert.True(state.CurfewPatrol.IsExcused(0));
        Assert.StartsWith("23:00", state.ToastMessage!, StringComparison.Ordinal);
        for (var t = 0f; t < CurfewWalk.GraceSeconds - 1f; t += 1f / 30f)
        {
            StandInTheBeam(state);
            Step(state, Nothing);
        }
        Assert.Equal(0, state.CurfewPatrol.CaughtCount);
        for (var i = 0; i < 30 * 4 && state.CurfewPatrol.CaughtCount == 0; i++)
        {
            StandInTheBeam(state);
            Step(state, Nothing);
        }
        Assert.Equal((1, false), (state.CurfewPatrol.CaughtCount, CurfewWalk.CanAsk(state, 0)));
    }

    /// <summary>The whole round on foot, from every corner he could be asked at.</summary>
    [Fact]
    public void TheyWalkTheRoundTogetherAndHeSeesThePlayerToTheirDoor()
    {
        for (var corner = 0; corner < CurfewStealth.PatrolWaypoints.Length; corner++)
        {
            var state = AfterCurfew(partner: true, minute: 40);
            var patrol = state.CurfewPatrol;
            var from = CurfewStealth.PatrolWaypoints[(corner + 5) % 6];
            (patrol.WorldX, patrol.WorldY, patrol.WaypointIndex, patrol.PauseTimer) = (from.X, from.Y, corner, 0f);
            (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (from.X, from.Y - 1f);
            Step(state, Nothing);
            (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY, state.LocalPlayer.Facing) = (patrol.WorldX, patrol.WorldY - 1f, Direction.S);
            Step(state, new(InteractPressed: true, HotbarSelect: -1));
            Assert.Equal("\"Room for two on your round?\"", RpgSimulation.GetDialogue(state, 0)!.Choices[0]);
            var points = RomanceSystem.Of(state, 0, NpcId.MrPembrook).Points;
            Step(state, new(HotbarSelect: 0));
            Assert.True(patrol.Walk != null && !CurfewWalk.CanAsk(state, 0));

            var said = new HashSet<string>();
            var (x, y) = (patrol.WorldX, patrol.WorldY);
            StepUntil(state, () =>
            {
                var step = CombatSystem.Hypot(patrol.WorldX - x, patrol.WorldY - y);
                Assert.True(step <= CurfewWalk.StrollSpeed / 30f + 0.001f, $"he hurried at ({x}, {y})");
                (x, y) = (patrol.WorldX, patrol.WorldY);
                (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (x, y - 0.9f);
                if (Conversation.LineFor(state) is { } line)
                {
                    Assert.Equal(SceneCast.Pembrook, line.Who!);
                    Assert.True(DialogueLayout.Wrap(line.CurrentText, DialogueLayout.TextChars).Count <= DialogueLayout.TextLines, line.CurrentText);
                    said.Add(line.CurrentText);
                    var feet = WorldCamera.OnScreen(state, new UiRect(0, (int)(MathF.Max(y, state.LocalPlayer.WorldY) * WorldGeometry.Tile), 1, 1));
                    Assert.True(feet.Y < DialogueLayout.ClearAbove, $"the words cover the two of them at ({x}, {y})");
                }
                return patrol.Walk == null;
            }, 75f, $"from corner {corner} the round never ended");
            Assert.True(said.Count >= 4, $"he only said {said.Count} things");
            var (doorX, doorY) = CurfewStealth.PatrolWaypoints[0];
            Assert.True(CombatSystem.Hypot(patrol.WorldX - doorX, patrol.WorldY - doorY) < 0.2f, $"he stopped at ({patrol.WorldX}, {patrol.WorldY})");
            Assert.Equal((points + CurfewWalk.Points, 0, CurfewWalk.From), (RomanceSystem.Of(state, 0, NpcId.MrPembrook).Points, patrol.CaughtCount, state.Clock.Hour));
            Assert.False(CurfewWalk.CanAsk(state, 0));
            CurfewStealth.ResetForNewDay(state);
            Assert.Empty(patrol.WalkedPlayerIdsTonight);
        }
    }

    /// <summary>His last heart event is waiting too, and it will still be there tomorrow.</summary>
    [Fact]
    public void TheRoundIsTheFirstThingToAskHimAfterCurfew()
    {
        var state = AfterCurfew(partner: true);
        RomanceSystem.SetHearts(state, 0, NpcId.MrPembrook, RomanceSystem.MaxHearts);
        RomanceTalk.Open(state, 0, Find(state, NpcId.MrPembrook));
        Assert.Equal("\"Room for two on your round?\"", RpgSimulation.GetDialogue(state, 0)!.Choices[0]);
        Assert.InRange(RpgSimulation.GetDialogue(state, 0)!.Choices.Count, 5, 5);
    }

    [Fact]
    public void HeWaitsForSomebodyWhoFallsBehindButNotAllNight()
    {
        var state = AfterCurfew(partner: true);
        var patrol = state.CurfewPatrol;
        Assert.True(CurfewWalk.Begin(state, 0) && !CurfewWalk.Begin(state, 0));
        (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (19.5f, 5.2f);
        var at = (patrol.WorldX, patrol.WorldY);
        for (var i = 0; i < 30 * 6; i++) Step(state, Nothing);
        Assert.Equal(at, (patrol.WorldX, patrol.WorldY));
        StepUntil(state, () => patrol.Walk == null, 5f, "he is still waiting");
        for (var i = 0; i < 30 * 2; i++) Step(state, Nothing);
        Assert.NotEqual(at, (patrol.WorldX, patrol.WorldY));
        Assert.True(CurfewWalk.HasPass(state, 0) && patrol.WalkedPlayerIdsTonight.Contains(0));
    }

    [Fact]
    public void AGuestCanAskForTheRoundAndHearsHimOnTheirOwnMachine()
    {
        var host = OnATuesday(CurfewWalk.From, 0, MultiplayerMode.Host);
        host.GetPlayer(1).IsConnected = true;
        RomanceSystem.SetHearts(host, 1, NpcId.MrPembrook, 9);
        (host.LocalPlayer.Zone, host.GetPlayer(1).Zone) = (ZoneId.MusicRoom, ZoneId.ClassroomsHallway);
        Step(host, Nothing);
        (host.GetPlayer(1).WorldX, host.GetPlayer(1).WorldY) = (host.CurfewPatrol.WorldX, host.CurfewPatrol.WorldY - 1f);
        var ask = new RomanceRequest { Action = RomanceAction.WalkTheRound, With = NpcId.MrPembrook };
        Assert.False(RomanceSystem.Apply(host, 0, ask));
        Assert.True(RomanceSystem.Apply(host, 1, ask));
        Step(host, Nothing);

        var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");
        Protocol.Decode(Protocol.Encode(new NetMessage { Type = "state_snapshot", Snapshot = RpgSnapshot.Pack(host) }))!.Snapshot!.ApplyToGuest(guest);
        guest.LocalPlayerId = 1;
        Assert.StartsWith("Then I shall put you in the log", Conversation.LineFor(guest)!.CurrentText, StringComparison.Ordinal);
        Assert.True(Conversation.LineFor(host) == null, "it is said to one person");
        var talk = new Conversation();
        talk.Update(guest, 1f / 30f);
        Assert.False(CurfewStealth.IsLookingFor(guest, 1));
        Assert.True(CurfewStealth.IsLookingFor(guest, 0));
    }

    [Fact]
    public void ATalkNeverHasMoreAnswersThanNumberKeys()
    {
        foreach (var id in RomanceSystem.Candidates)
            for (var hearts = 0; hearts <= RomanceSystem.MaxHearts; hearts++)
                foreach (var hour in new[] { 9, 17, 21, 22, 23 })
                    foreach (var recital in new[] { false, true })
                    {
                        var state = OnATuesday(hour, 0);
                        foreach (var other in RomanceSystem.Candidates) RomanceSystem.SetHearts(state, 0, other, hearts);
                        state.CurfewPatrol.Active = hour >= CurfewWalk.From;
                        if (recital) state.Music.Recital = new RecitalState();
                        RomanceTalk.Open(state, 0, Find(state, id));
                        var choices = RpgSimulation.GetDialogue(state, 0)!.Choices;
                        Assert.InRange(choices.Count, 3, 5);
                        Assert.Equal("Goodbye", choices[^1]);
                    }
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
        Assert.Single(garden.Inventory, i => i.ItemId is "sun_berry" or GardenShop.EggId);
        Assert.True(After(NpcId.Clara).Animals.TroughFilled, "with nothing to water she feeds the animals");

        var tuned = After(NpcId.Julian);
        Assert.True(MorningHelp.IsTuned(tuned));
        var plain = With();
        foreach (var state in new[] { tuned, plain })
        {
            state.ActiveDialogueByPlayer.Clear();
            CampusPlaces.Go(state, ZoneId.MusicRoom);
            Assert.True(Ask(state, MusicAction.StartPractice) && Ask(state, MusicAction.FinishPractice, accuracy: 1f));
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
    public void NobodyHasOneBeforeTenHearts()
    {
        var state = With(NpcId.Clara);
        CampusPlaces.Go(state, ZoneId.DormRoom);
        Assert.False(DormCustomization.TryPlaceItem(state, PropKind.HerbariumEasel, 9, 9, out var message));
        Assert.Equal("Not yours yet: 10 hearts with Clara.", message);
        RomanceSystem.SetHearts(state, 0, NpcId.Clara, 10);
        Assert.True(DormCustomization.TryPlaceItem(state, PropKind.HerbariumEasel, 9, 9, out message), message);
        Assert.False(DormCustomization.TryPlaceItem(state, PropKind.InkwellTable, 11, 9, out _));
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
        Assert.Equal(1.1f, DormKeepsakes.MusicPoints(state));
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
    public void TheMenuShowsEverythingPartnersDo()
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
        Shortcut("front-row")!();
        Assert.Equal(4, state.Music.Recital!.Cheering.Count);
        Shortcut("inspection")!();
        Assert.True(state.Dorm.LastInspection is { Passed: true, CorkboardExposed: true } && state.Music.Recital == null);
        Shortcut("curfew-walk")!();
        Step(state, new(InteractPressed: true, HotbarSelect: -1));
        Assert.Equal(SceneCast.Pembrook, RpgSimulation.GetDialogue(state, 0)!.Who!);
        Assert.True(CurfewWalk.CanAsk(state, 0));
    }
}
