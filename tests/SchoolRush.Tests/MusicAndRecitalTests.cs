using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

/// <summary>Playing a song with real presses, and an evening on the stage from the first knock on the door to the ribbon.</summary>
public class MusicAndRecitalTests
{
    private const float Dt = 1f / 60f;

    private static GameState InTheRoom(int tier = 1, MultiplayerMode mode = MultiplayerMode.Solo)
    {
        var state = RpgSimulation.CreateNewCampaign(mode, "Sam", mode == MultiplayerMode.Solo ? null : "Jules");
        state.Scene = null;
        CampusUpgrades.SetTier(state, CampusUpgradeKind.MusicRoom, tier);
        foreach (var player in state.Players) (player.Zone, player.WorldX, player.WorldY, player.IsConnected) = (ZoneId.MusicRoom, 6.5f, 7.5f, true);
        return state;
    }

    private static bool Ask(GameState state, MusicAction action, SongId song = SongId.WillowMorning, InstrumentKind on = InstrumentKind.Guitar, bool medley = false, int player = 0, float accuracy = 0f) =>
        MusicSystem.Apply(state, player, new MusicRequest { Action = action, Song = song, Instrument = on, Medley = medley, Accuracy = accuracy });

    private static void Step(GameState state) => RpgSimulation.Step(state, state.Players.ToDictionary(p => p.PlayerId, _ => new RpgInputState(HotbarSelect: -1)), Dt, []);

    /// <summary>Runs the world and the song together, as the client does, until something is true.</summary>
    private static void Run(GameState state, RhythmPlay play, float skill, float seconds, Func<bool> until, Action? each = null)
    {
        for (var t = 0f; t < seconds; t += Dt)
        {
            if (until()) return;
            Step(state);
            var lane = play.Session == null ? -1 : RhythmBot.LaneToPress(play.Session, skill);
            play.Update(state, Dt, lane < 0 ? [] : [lane]);
            foreach (var request in play.Requests) Assert.True(MusicSystem.Apply(state, state.LocalPlayerId, request), $"{request.Action} was turned down");
            each?.Invoke();
        }
        Assert.Fail("it never happened");
    }

    private static GameState OnRecitalNight(int tier = 1)
    {
        var state = InTheRoom(tier);
        state.Clock.MinuteOfDay = 18 * 60;
        state.Music.Readiness = 80f;
        RpgSimulation.RefreshNpcSchedules(state);
        return state;
    }

    // -------------------------------------------------------------------------
    // Songs
    // -------------------------------------------------------------------------

    [Fact]
    public void EverySongIsWrittenOutProperly()
    {
        Assert.Equal(Enum.GetValues<SongId>(), SongCharts.All.Select(c => c.Song).ToArray());
        foreach (var chart in SongCharts.All)
        {
            var what = chart.Song.ToString();
            Assert.True(chart.Seconds is > 20f and < 45f, $"{what} takes {chart.Seconds:0} seconds");
            Assert.True(chart.Beats % chart.BeatsInBar == 0f, $"{what} stops in the middle of a bar");
            Assert.Equal([0, 1, 2], chart.Notes.Select(n => n.Lane).Distinct().Order().ToArray());
            for (var i = 1; i < chart.Notes.Count; i++)
            {
                var (before, note) = (chart.Notes[i - 1], chart.Notes[i]);
                Assert.True(note.Beat >= before.Beat + before.Beats, $"{what}: note {i} starts before the last one ends");
                Assert.True((note.Pitch >= before.Pitch) == (note.Lane >= before.Lane) || note.Lane == before.Lane, $"{what}: note {i} goes the wrong way across the keys");
            }
            Assert.True(chart.Notes[^1] is var last && last.Beat + last.Beats <= chart.Beats, $"{what} runs past its chords");
            Assert.True(chart.Notes.Count(n => !n.IsOffBeat) >= 20, $"{what} has too little to do in Cozy Easy");
        }
    }

    [Fact]
    public void EveryPartOfEverySongCanBePlayedPerfectlyInBothModes()
    {
        foreach (var spec in MusicSystem.Songs)
            foreach (var instrument in spec.Instruments)
                foreach (var easy in new[] { false, true })
                {
                    var session = Play(spec.Id, instrument, easy, 1f);
                    Assert.True(session is { Accuracy: 1f, Misses: 0 } && session.BestStreak == session.Perfects, $"{spec.Id} on {instrument}, easy {easy}: {session.Accuracy}");
                    Assert.Equal(0f, Play(spec.Id, instrument, easy, 0f, press: false).Accuracy);
                }

        static RhythmSession Play(SongId song, InstrumentKind instrument, bool easy, float skill, bool press = true)
        {
            var session = new RhythmSession(song, instrument, easy);
            while (!session.Finished)
            {
                session.Step(Dt);
                foreach (var sound in session.Sounds) Assert.True(InstrumentSounds.AllFiles.Contains(InstrumentSounds.Locate(sound).File) && MathF.Abs(InstrumentSounds.Locate(sound).Pitch) <= 1f);
                if (press && RhythmBot.LaneToPress(session, skill) is >= 0 and var lane) session.Press(lane);
            }
            return session;
        }
    }

    [Fact]
    public void APressIsJudgedByHowCloseItIsAndOnlyInItsOwnLane()
    {
        var first = SongCharts.For(SongId.WillowMorning).Notes[0];
        RhythmSession At(float offset, bool easy = false)
        {
            var session = new RhythmSession(SongId.WillowMorning, InstrumentKind.Guitar, easy);
            session.Step(-session.Seconds + session.TimeOf(0) + offset);
            return session;
        }

        Assert.Equal(NoteResult.Perfect, At(0.05f).Press(first.Lane));
        Assert.Equal(NoteResult.Perfect, At(-0.05f).Press(first.Lane));
        Assert.Equal(NoteResult.Good, At(0.12f).Press(first.Lane));
        Assert.True(At(-0.2f).Press(first.Lane) == null, "far too early");
        Assert.True(At(0f).Press((first.Lane + 1) % 3) == null, "the wrong string");
        Assert.True(At(0f).Press(7) == null, "there is no such string");
        Assert.Equal(NoteResult.Perfect, At(0.1f, easy: true).Press((first.Lane + 1) % 3));
        Assert.Equal(NoteResult.Good, At(0.24f, easy: true).Press(first.Lane));

        var late = At(0f);
        late.Step(0.2f);
        Assert.Equal((NoteResult.Missed, 1), (late.ResultOf(0), late.Misses));
    }

    [Fact]
    public void AnExtraPressBreaksAStreakButNotInCozyEasy()
    {
        foreach (var easy in new[] { false, true })
        {
            var session = new RhythmSession(SongId.WillowMorning, InstrumentKind.Guitar, easy);
            while (session.Streak < 2)
            {
                session.Step(Dt);
                if (RhythmBot.LaneToPress(session, 1f) is >= 0 and var lane) session.Press(lane);
            }
            for (var i = 0; i < 18; i++) session.Step(Dt);
            Assert.True(session.Press(0) == null && session.Sounds[^1].Voice == InstrumentVoice.Dull);
            Assert.Equal(easy ? 2 : 0, session.Streak);
            Assert.Equal(1f, session.Accuracy);
        }
    }

    [Fact]
    public void CozyEasyLeavesTheQuickNotesToTheBand()
    {
        var session = new RhythmSession(SongId.HallwayStroll, InstrumentKind.Guitar, easy: true);
        while (!session.Finished)
        {
            session.Step(Dt);
            if (RhythmBot.LaneToPress(session, 1f) is >= 0) session.Press(1);
        }
        for (var i = 0; i < session.Chart.Notes.Count; i++)
            Assert.Equal(session.Chart.Notes[i].IsOffBeat ? NoteResult.Carried : NoteResult.Perfect, session.ResultOf(i));
    }

    [Fact]
    public void TheBotPlaysAboutAsWellAsItIsTold()
    {
        var results = new[] { 0f, 0.4f, 0.8f, 1f }.Select(skill =>
        {
            var session = new RhythmSession(SongId.DetectivesEncore, InstrumentKind.Ensemble, easy: false);
            while (!session.Finished)
            {
                session.Step(Dt);
                if (RhythmBot.LaneToPress(session, skill) is >= 0 and var lane) session.Press(lane);
            }
            return session.Accuracy;
        }).ToArray();
        Assert.Equal(results.Order().ToArray(), results);
        Assert.True(results[0] < 0.6f && results[3] == 1f);
    }

    [Fact]
    public void EveryInstrumentHasItsRecordings()
    {
        var folder = Path.Combine(AudioAssetTests.AudioRoot(), InstrumentSounds.Folder);
        Assert.Equal(InstrumentSounds.AllFiles.Order().ToArray(), Directory.GetFiles(folder, "*.wav").Select(f => Path.GetFileName(f)!).Order().ToArray());
        foreach (var file in InstrumentSounds.AllFiles)
        {
            var samples = WavHeader.TryReadSamples(Path.Combine(folder, file)) ?? throw new InvalidDataException(file);
            var loudest = samples.Max(s => Math.Abs((int)s));
            Assert.True(loudest is > 6000 and < short.MaxValue, $"{file} peaks at {loudest}");
            Assert.True(Math.Abs((int)samples[^1]) < 400, $"{file} ends with a click");
        }
    }

    // -------------------------------------------------------------------------
    // Practice
    // -------------------------------------------------------------------------

    [Fact]
    public void APracticePieceIsPlayedOnTheRugAndGoesInTheBook()
    {
        var state = InTheRoom();
        var play = new RhythmPlay();
        Assert.True(Ask(state, MusicAction.StartPractice));
        Assert.Equal(ActivityKind.Rhythm, SchoolLifeSystems.GetSession(state, 0)?.Kind);
        Run(state, play, 1f, 10f, () => play.Session != null);
        Assert.Equal((3f, 9.6f, Direction.S), (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY, state.LocalPlayer.Facing));

        var hearts = state.Npcs.Single(n => n.Id == NpcId.Nadia).FriendshipPoints;
        Run(state, play, 1f, 60f, () => play.Result != null);
        Assert.True(play.Result is { Accuracy: 1f, IsBest: true, Counted: true, MasteryBefore: 0f });
        Assert.Equal((3, 25f, 30f), (MusicSystem.ProgressOf(state, SongId.WillowMorning).Stars, MusicSystem.ProgressOf(state, SongId.WillowMorning).Mastery, state.Music.Readiness));
        Assert.True(state.Npcs.Single(n => n.Id == NpcId.Nadia).FriendshipPoints > hearts);
        Assert.Equal((AcademicRecordSystem.StartingScore + 5f, 5f), (AcademicRecordSystem.ScoreOf(state, SubjectId.Music), state.Grades.EarnedToday[SubjectId.Music]));
        Assert.True(state.LocalPlayer.Performance == null);
        Assert.Equal(ActivityKind.SongPicker, SchoolLifeSystems.GetSession(state, 0)?.Kind);

        // The world stands still behind the song book, so the next piece starts without a step in between.
        play.DismissResult();
        Assert.True(Ask(state, MusicAction.StartPractice));
        Run(state, play, 1f, 10f, () => play.Session is { Finished: false });
        Assert.True(Ask(state, MusicAction.StopPlaying));
        Assert.True(Ask(state, MusicAction.StartPractice) && Ask(state, MusicAction.StopPlaying));
        Assert.Equal(1, MusicSystem.ProgressOf(state, SongId.WillowMorning).TimesPracticed);
        Assert.True(Ask(state, MusicAction.Leave) && !SchoolLifeSystems.HasActiveSession(state, 0));
    }

    [Fact]
    public void EveryInstrumentIsReachedOnFoot()
    {
        foreach (var (song, on, tier) in new[] { (SongId.WillowMorning, InstrumentKind.Guitar, 1), (SongId.HallwayStroll, InstrumentKind.Piano, 2), (SongId.LanternsOnTheRoof, InstrumentKind.Glockenspiel, 3), (SongId.DetectivesEncore, InstrumentKind.Ensemble, 3) })
        {
            foreach (var from in new[] { (2.4f, 6.8f), (12.5f, 9.9f), (13f, 11.3f) })
            {
                var state = InTheRoom(tier);
                state.Music.RankPoints = 999;
                (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = from;
                Assert.True(Ask(state, MusicAction.StartPractice, song, on), $"{song} on {on}");
                var (x, y, furthest) = (from.Item1, from.Item2, 0f);
                for (var t = 0f; t < 7.5f && !state.LocalPlayer.Performance!.InPlace; t += Dt)
                {
                    Step(state);
                    furthest = MathF.Max(furthest, CombatSystem.Hypot(state.LocalPlayer.WorldX - x, state.LocalPlayer.WorldY - y));
                    (x, y) = (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY);
                }
                Assert.True(state.LocalPlayer.Performance!.InPlace && furthest < 0.2f, $"{on} from {from}: stopped at ({x}, {y}), longest step {furthest}");
                var zone = WillowCreekWorld.GetZone(ZoneId.MusicRoom);
                Assert.False(ZoneCollision.FeetBlocked(zone, x, y, ZoneCollision.GetColliders(zone, state)), $"{on} is played inside something");
            }
        }
    }

    [Fact]
    public void PracticeSharesTheDaysMusicCreditWithEverythingElseAndARecitalDoesNot()
    {
        var state = OnRecitalNight();
        AcademicRecordSystem.Earn(state, SubjectId.Music, 6f);
        Assert.True(Ask(state, MusicAction.StartPractice) && Ask(state, MusicAction.FinishPractice, accuracy: 1f));
        Assert.Equal(AcademicRecordSystem.StartingScore + AcademicRecordSystem.MostCreditPerDay, AcademicRecordSystem.ScoreOf(state, SubjectId.Music));

        Assert.True(Ask(state, MusicAction.Leave) && Ask(state, MusicAction.BeginRecital) && Ask(state, MusicAction.Hurry));
        Run(state, new RhythmPlay(), 1f, 90f, () => state.Music.Recital is { Phase: RecitalPhase.Medal });
        Assert.Equal(AcademicRecordSystem.StartingScore + AcademicRecordSystem.MostCreditPerDay + 12f, AcademicRecordSystem.ScoreOf(state, SubjectId.Music));
        Assert.Equal(AcademicRecordSystem.MostCreditPerDay, state.Grades.EarnedToday[SubjectId.Music]);
    }

    /// <summary>Everybody's whole day, seen from inside the room, with the furniture of every tier in it.</summary>
    [Fact]
    public void NobodyIsBlockedByTheFurnitureOfAnyTier()
    {
        foreach (var tier in new[] { 1, 2, 3 })
        foreach (var day in new[] { DayOfWeekId.Tue, DayOfWeekId.Sat })
        {
            var state = InTheRoom(tier);
            var zone = WillowCreekWorld.GetZone(ZoneId.MusicRoom);
            var colliders = ZoneCollision.GetColliders(zone, state);
            // Out of the way of everyone, in the corner behind the last row.
            (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (2f, 11.5f);
            (state.Clock.DayOfWeek, state.Clock.MinuteOfDay) = (day, 7 * 60);
            RpgSimulation.RefreshNpcSchedules(state);
            var walked = new HashSet<NpcId>();
            for (var hour = 8; hour <= 21; hour++)
            {
                state.Clock.MinuteOfDay = hour * 60 - 1;
                while (state.Clock.Hour < hour || state.Npcs.Any(n => n.WalkSeconds != 0f))
                {
                    var before = state.Npcs.Where(n => n.Zone == ZoneId.MusicRoom).Select(n => (Npc: n, n.WorldX, n.WorldY)).ToList();
                    Step(state);
                    foreach (var (npc, x, y) in before.Where(b => b.Npc.Zone == ZoneId.MusicRoom))
                    {
                        var where = $"tier {tier}, {day} {hour}:00: {npc.Id} at ({npc.WorldX}, {npc.WorldY})";
                        var moved = CombatSystem.Hypot(npc.WorldX - x, npc.WorldY - y);
                        Assert.True(moved < 0.12f, $"{where} jumped from ({x}, {y})");
                        Assert.True(npc.WalkSeconds < 15f, $"{where} is stuck");
                        Assert.False(ZoneCollision.FeetBlocked(zone, npc.WorldX, npc.WorldY, colliders), $"{where} is inside something");
                        if (moved > 0f) walked.Add(npc.Id);
                    }
                }
            }
            Assert.True(walked.Contains(NpcId.Julian) && walked.Contains(NpcId.Nadia), $"tier {tier}: only {string.Join(", ", walked)} walked");
        }
    }

    [Fact]
    public void JulianIsNeverInFrontOfAnInstrumentOrWhoeverPlaysIt()
    {
        foreach (var tier in new[] { 1, 2, 3 })
        {
            var state = InTheRoom(tier);
            state.Clock.MinuteOfDay = 14 * 60;
            foreach (var spot in new[] { MusicRoom.PracticeCorner, MusicRoom.TuningOnStage, MusicRoom.InTheWings })
            {
                var him = WorldGeometry.ActorBodyRect(spot.X, spot.Y);
                foreach (var instrument in Enum.GetValues<InstrumentKind>().Where(i => MusicSystem.HasInstrument(state, i)))
                foreach (var forRecital in new[] { false, true })
                {
                    var player = MusicRoom.SpotFor(instrument, forRecital);
                    Assert.False(him.Overlaps(WorldGeometry.ActorBodyRect(player.X, player.Y)), $"tier {tier}: ({spot.X}, {spot.Y}) covers whoever plays the {instrument}");
                }
            }
            RpgSimulation.RefreshNpcSchedules(state);
            Assert.Equal((MusicRoom.TuningOnStage.X, MusicRoom.TuningOnStage.Y), state.Npcs.Where(n => n.Id == NpcId.Julian).Select(n => (n.WorldX, n.WorldY)).Single());
            foreach (var prop in PropLayout.For(WillowCreekWorld.GetZone(ZoneId.MusicRoom), state).Where(p => p.Interactive))
                Assert.True(CanUse(state, prop), $"tier {tier}: Julian is in the way of the {prop.Label}");
        }

        static bool CanUse(GameState state, ZoneProp prop)
        {
            var zone = WillowCreekWorld.GetZone(ZoneId.MusicRoom);
            var colliders = ZoneCollision.GetColliders(zone, state);
            for (var y = 2.5f; y < 12.5f; y += 0.25f)
                for (var x = 1f; x < 17f; x += 0.25f)
                {
                    if (ZoneCollision.FeetBlocked(zone, x, y, colliders)) continue;
                    foreach (var facing in Enum.GetValues<Direction>())
                    {
                        (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY, state.LocalPlayer.Facing) = (x, y, facing);
                        if (RpgSimulation.FindNearbyInteractable(state, 0)?.PropId == prop.Id) return true;
                    }
                }
            return false;
        }
    }

    [Fact]
    public void JulianWatchesEveryRecitalFromTheWingsAndGoesBackToHisDay()
    {
        foreach (var tier in new[] { 1, 2, 3 })
        foreach (var hour in new[] { 15, 18, 20 })
        {
            var state = OnRecitalNight(tier);
            state.Clock.MinuteOfDay = hour * 60;
            RpgSimulation.RefreshNpcSchedules(state);
            var julian = state.Npcs.Single(n => n.Id == NpcId.Julian);
            var home = WillowCreekWorld.ScheduledPlacement(NpcId.Julian, state);
            var where = $"tier {tier}, {hour}:00";
            Assert.True(Ask(state, MusicAction.BeginRecital));
            Walk(() => state.Music.Recital!.Phase != RecitalPhase.Gathering, 20f);
            Assert.Equal((ZoneId.MusicRoom, MusicRoom.InTheWings.X, MusicRoom.InTheWings.Y, Direction.E, false), (julian.Zone, julian.WorldX, julian.WorldY, julian.Facing, julian.Seated));
            Assert.False(MusicRoom.Stage.Contains(julian.WorldX, julian.WorldY), $"{where}: he is on the stage");
            Recitals.End(state);
            Walk(() => julian.WalkSeconds == 0f, 30f);
            Assert.Equal((home.Zone, home.X, home.Y), (julian.Zone, julian.WorldX, julian.WorldY));

            void Walk(Func<bool> until, float seconds)
            {
                var zone = WillowCreekWorld.GetZone(ZoneId.MusicRoom);
                var colliders = ZoneCollision.GetColliders(zone, state);
                for (var t = 0f; !until(); t += Dt)
                {
                    Assert.True(t < seconds, $"{where}: he is stuck at ({julian.WorldX}, {julian.WorldY})");
                    var (from, x, y) = (julian.Zone, julian.WorldX, julian.WorldY);
                    Step(state);
                    if (julian.Zone != ZoneId.MusicRoom) continue;
                    if (from == ZoneId.MusicRoom) Assert.True(CombatSystem.Hypot(julian.WorldX - x, julian.WorldY - y) < 0.12f, $"{where}: he jumped from ({x}, {y})");
                    Assert.False(ZoneCollision.FeetBlocked(zone, julian.WorldX, julian.WorldY, colliders), $"{where}: he is inside something at ({julian.WorldX}, {julian.WorldY})");
                }
            }
        }
    }

    [Fact]
    public void AScenePutsEveryInstrumentDown()
    {
        var state = InTheRoom();
        Ask(state, MusicAction.StartPractice);
        MusicSystem.StopEverything(state);
        Assert.True(MusicSystem.IsFree(state) && !SchoolLifeSystems.HasActiveSession(state, 0));
        Assert.False(MusicSystem.IsMusicMade(state));
    }

    // -------------------------------------------------------------------------
    // Recitals
    // -------------------------------------------------------------------------

    [Fact]
    public void ARecitalSaysWhatItIsWaitingFor()
    {
        var state = OnRecitalNight();
        Assert.True(Recitals.WhyNot(state) == null);
        state.Music.Readiness = 20f;
        Assert.True(Recitals.WhyNot(state)!.Contains("60"));
        state.Music.Readiness = 80f;
        state.Clock.MinuteOfDay = 9 * 60;
        Assert.True(Recitals.WhyNot(state)!.Contains("15:00") && !Ask(state, MusicAction.BeginRecital));
        state.Clock.MinuteOfDay = 22 * 60;
        Assert.True(Recitals.WhyNot(state) != null && !Ask(state, MusicAction.BeginRecital));
    }

    [Fact]
    public void FriendsWalkInThroughTheDoorAndSitInTheFrontRow()
    {
        var state = OnRecitalNight();
        Assert.True(Ask(state, MusicAction.BeginRecital));
        var recital = state.Music.Recital!;
        Assert.Equal(6, recital.Audience.Count);
        var seen = state.Npcs.Where(n => n.Zone == ZoneId.MusicRoom).ToDictionary(n => n.Id, n => (n.WorldX, n.WorldY));
        var door = WillowCreekWorld.GetZone(ZoneId.MusicRoom).Portals.Single();
        var (entered, took) = (0, 0f);
        while (recital.Phase == RecitalPhase.Gathering)
        {
            took += Dt;
            Step(state);
            foreach (var npc in state.Npcs.Where(n => n.Zone == ZoneId.MusicRoom && recital.Audience.Contains(n.Id)))
            {
                if (seen.TryGetValue(npc.Id, out var was)) Assert.True(CombatSystem.Hypot(npc.WorldX - was.WorldX, npc.WorldY - was.WorldY) < 0.12f, $"{npc.Id} jumped from {was} to ({npc.WorldX}, {npc.WorldY})");
                else
                {
                    entered++;
                    Assert.True(CombatSystem.Hypot(npc.WorldX - door.TileX - 0.5f, npc.WorldY - door.TileY - 0.5f) < 2.2f, $"{npc.Id} came in at ({npc.WorldX}, {npc.WorldY})");
                }
                seen[npc.Id] = (npc.WorldX, npc.WorldY);
            }
        }
        Assert.True(entered >= 4, $"{entered} came in by the door");
        Assert.True(took < 16f, $"it took {took} seconds to find six chairs");
        Assert.True(recital.Seconds < 1f && Recitals.LightsAreDown(state));
        var seats = state.Npcs.Where(n => recital.Audience.Contains(n.Id)).ToList();
        Assert.True(seats.All(n => n is { Zone: ZoneId.MusicRoom, Seated: true, Facing: Direction.N }), "somebody is still on their feet");
        Assert.Equal(6, seats.Select(n => (n.WorldX, n.WorldY)).Distinct().Count());
        Assert.True(seats.All(n => MusicRoom.Seats.Take(6).Any(s => (s.X, s.Y) == (n.WorldX, n.WorldY))), "somebody missed the front row");
        Assert.True(state.LocalPlayer.Performance is { InPlace: true } && MusicRoom.Stage.Contains(state.LocalPlayer.WorldX, state.LocalPlayer.WorldY));
    }

    [Fact]
    public void AnEveningGoesFromTheFirstKnockToTheRibbonAndCanBeHeldAgain()
    {
        var state = OnRecitalNight();
        var play = new RhythmPlay();
        var (money, minute) = (state.Money, state.Clock.MinuteOfDay);
        var danny = state.Npcs.Single(n => n.Id == NpcId.Danny);
        var hearts = danny.FriendshipPoints + danny.FriendshipHearts * 1000;
        var (lines, applause) = (new HashSet<string>(), 0);
        Assert.True(Ask(state, MusicAction.BeginRecital));
        Assert.False(Ask(state, MusicAction.StopPlaying), "nobody walks off in the middle of a recital");
        Assert.True(Ask(state, MusicAction.Hurry) && !Ask(state, MusicAction.Hurry));
        Run(state, play, 1f, 90f, () => state.Music.Recital is { Phase: RecitalPhase.Medal }, () =>
        {
            if (Conversation.LineFor(state) is { } line) lines.Add(line.CurrentText);
            applause += play.Sounds.Count(s => s.Voice == InstrumentVoice.WildApplause);
        });
        Assert.True(lines.Count >= 5, $"the room said {lines.Count} things");
        Assert.Equal(1, applause);

        var recital = state.Music.Recital!;
        Assert.Equal((RecitalMedal.StandingOvation, 95, 25), (recital.Medal, recital.Money, recital.Hearts));
        Assert.True(state.Npcs.Where(n => recital.Audience.Contains(n.Id)).All(n => !n.Seated), "they stay in their seats for an ovation");
        Assert.Equal((money + 95, minute, 0f), (state.Money, state.Clock.MinuteOfDay, state.Music.Readiness));
        Assert.True(danny.FriendshipPoints + danny.FriendshipHearts * 1000 > hearts);
        Assert.True(state.Music.Ribbons.Single() is { Medal: RecitalMedal.StandingOvation, Song: SongId.WillowMorning, Medley: false });

        Assert.True(Ask(state, MusicAction.TakeBow));
        Assert.True(MusicSystem.IsFree(state) && !SchoolLifeSystems.HasActiveSession(state, 0));
        for (var t = 0f; t < 20f; t += Dt)
        {
            var before = state.Npcs.Where(n => n.Zone == ZoneId.MusicRoom).Select(n => (Npc: n, n.WorldX, n.WorldY)).ToList();
            Step(state);
            foreach (var (npc, x, y) in before.Where(b => b.Npc.Zone == ZoneId.MusicRoom))
                Assert.True(CombatSystem.Hypot(npc.WorldX - x, npc.WorldY - y) < 0.12f, $"{npc.Id} jumped out of a chair");
        }
        Assert.True(state.Npcs.Where(n => n.Zone == ZoneId.MusicRoom).All(n => !n.Seated), "somebody never got up");

        Assert.False(Ask(state, MusicAction.BeginRecital), "the band is tired");
        state.Music.Readiness = 60f;
        state.Clock.MinuteOfDay = 18 * 60;
        Assert.True(Ask(state, MusicAction.BeginRecital) && Ask(state, MusicAction.Hurry));
        Run(state, new RhythmPlay(), 0.75f, 90f, () => state.Music.Recital is { Phase: RecitalPhase.Medal });
        Assert.Equal(2, state.Music.Ribbons.Count);
        Assert.Equal(2, SaveSystem.Deserialize(SaveSystem.Serialize(state))!.Music.Ribbons.Count);
    }

    [Fact]
    public void AMedleyIsTwoSongsForABetterHatAndARibbonWithAnExtraTail()
    {
        var state = OnRecitalNight(tier: 2);
        state.Music.RankPoints = MusicSystem.PointsFor(MusicRank.BandRegular);
        Assert.Equal(SongId.WillowMorning, MusicSystem.SecondSong(state, SongId.HallwayStroll));
        Assert.True(Ask(state, MusicAction.BeginRecital, SongId.HallwayStroll, InstrumentKind.Piano, medley: true) && Ask(state, MusicAction.Hurry));
        Run(state, new RhythmPlay(), 1f, 120f, () => state.Music.Recital is { Phase: RecitalPhase.Medal });
        Assert.Equal((2, 110), (state.Music.Recital!.Accuracies.Count, state.Music.Recital.Money));
        Assert.True(state.Music.Ribbons.Single().Medley && MusicSystem.ProgressOf(state, SongId.WillowMorning).BestMedal == RecitalMedal.StandingOvation);
        // The first tune is only for guitar, so the player crosses the stage between the two.
        Assert.Equal(InstrumentKind.Guitar, state.LocalPlayer.Performance!.Instrument);
    }

    [Fact]
    public void ABadNightCostsNothing()
    {
        var state = OnRecitalNight();
        var money = state.Money;
        Assert.True(Ask(state, MusicAction.BeginRecital) && Ask(state, MusicAction.Hurry));
        for (var t = 0f; t < 90f && state.Music.Recital!.Phase != RecitalPhase.Medal; t += Dt)
        {
            Step(state);
            if (state.Music.Recital!.Phase == RecitalPhase.Playing && state.LocalPlayer.Performance!.Seconds > 0f) Ask(state, MusicAction.FinishRecital, accuracy: 0.2f);
        }
        Assert.Equal((RecitalMedal.None, 80f, 0, money), (state.Music.Recital!.Medal, state.Music.Readiness, state.Music.Ribbons.Count, state.Money));
        Assert.Equal(AcademicRecordSystem.StartingScore, AcademicRecordSystem.ScoreOf(state, SubjectId.Music));
        Ask(state, MusicAction.TakeBow);
        Assert.True(Ask(state, MusicAction.BeginRecital), "the band is still ready");
    }

    [Fact]
    public void DannyLeavesThePlayersSideForHisSeatAndComesBack()
    {
        var state = OnRecitalNight();
        state.Sidekick.Recruited = true;
        if (!state.Sidekick.Following) RpgSimulation.ToggleSidekickFollow(state);
        Assert.True(state.Sidekick.Following);
        Ask(state, MusicAction.BeginRecital);
        Assert.True(!state.Sidekick.Following && state.Music.Recital!.Audience.Contains(NpcId.Danny));
        Ask(state, MusicAction.Hurry);
        Assert.True(state.Npcs.Single(n => n.Id == NpcId.Danny).Seated);
        Recitals.End(state);
        Assert.True(state.Sidekick.Following);
    }

    [Fact]
    public void ASaveFromTheMiddleOfARecitalKeepsTheBandReady()
    {
        var state = OnRecitalNight();
        Ask(state, MusicAction.BeginRecital);
        for (var i = 0; i < 300; i++) Step(state);
        var loaded = SaveSystem.Deserialize(SaveSystem.Serialize(state))!;
        Assert.True(MusicSystem.IsFree(loaded) && !SchoolLifeSystems.HasActiveSession(loaded, 0));
        Assert.Equal((80f, 0), (loaded.Music.Readiness, loaded.Music.Ribbons.Count));
        for (var i = 0; i < 60; i++) Step(loaded);
        Assert.True(Recitals.WhyNot(loaded) == null);
    }

    // -------------------------------------------------------------------------
    // Co-op
    // -------------------------------------------------------------------------

    [Fact]
    public void AGuestPlaysOnTheirOwnMachineAndTheHostHearsIt()
    {
        var host = InTheRoom(mode: MultiplayerMode.Host);
        host.Clock.MinuteOfDay = 18 * 60;
        host.Music.Readiness = 80f;
        RpgSimulation.RefreshNpcSchedules(host);
        var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");
        var (mine, theirs) = (new RhythmPlay(), new RhythmPlay());
        void Send(MusicRequest request) => Assert.True(CozyLife.Apply(host, 1, Protocol.Decode(Protocol.Encode(new NetMessage { Type = NetMessage.MusicType, Music = request }))!), $"{request.Action} was not understood");
        void Sync() => Protocol.Decode(Protocol.Encode(new NetMessage { Type = "state_snapshot", Snapshot = RpgSnapshot.Pack(host) }))!.Snapshot!.ApplyToGuest(guest);

        SchoolLifeSystems.OpenSongPicker(host, 1, SongId.WillowMorning, InstrumentKind.Guitar, "");
        Sync();
        Assert.Equal(ActivityKind.SongPicker, SchoolLifeSystems.GetSession(guest, 1)?.Kind);
        Send(new MusicRequest { Action = MusicAction.BeginRecital });
        Send(new MusicRequest { Action = MusicAction.Hurry });
        Assert.False(Ask(host, MusicAction.StartPractice), "there is one guitar");

        var (heard, spoken) = (0, 0);
        for (var t = 0f; t < 90f && host.Music.Recital?.Phase != RecitalPhase.Medal; t += Dt)
        {
            Step(host);
            mine.Update(host, Dt, []);
            heard += mine.Sounds.Count;
            if ((int)(t / Dt) % 3 == 0) Sync();
            var lane = theirs.Session == null ? -1 : RhythmBot.LaneToPress(theirs.Session, 1f);
            theirs.Update(guest, Dt, lane < 0 ? [] : [lane]);
            foreach (var request in theirs.Requests) Send(request);
            if (Conversation.LineFor(guest) != null) spoken++;
        }
        Sync();
        Assert.True(guest.Music.Recital is { Phase: RecitalPhase.Medal, Medal: RecitalMedal.StandingOvation, PerformerId: 1 });
        Assert.True(heard > 80 && spoken > 100, $"the host heard {heard} notes, and the guest read {spoken} frames of talk");
        Assert.Equal(ActivityKind.Rhythm, SchoolLifeSystems.GetSession(guest, 1)?.Kind);
        Send(new MusicRequest { Action = MusicAction.TakeBow });
        Sync();
        Assert.True(!SchoolLifeSystems.HasActiveSession(guest, 1) && guest.Music.Ribbons.Count == 1);
    }

    [Fact]
    public void APartnerWhoLeavesEndsTheirRecital()
    {
        var host = InTheRoom(mode: MultiplayerMode.Host);
        host.Clock.MinuteOfDay = 18 * 60;
        host.Music.Readiness = 80f;
        Assert.True(Ask(host, MusicAction.BeginRecital, player: 1));
        host.GetPlayer(1).IsConnected = false;
        Step(host);
        Assert.True(host.Music.Recital == null && host.Music.Readiness == 80f);
    }

    // -------------------------------------------------------------------------
    // The page, the screen and the playtest menu
    // -------------------------------------------------------------------------

    [Fact]
    public void TheNotesNeverCoverWhoeverIsTalkingOrPlaying()
    {
        var recital = MusicLayout.Bar(forRecital: true);
        Assert.True(recital.Bottom <= DialogueLayout.ClearAbove, "the notes run into the name of whoever is talking");
        foreach (var seat in MusicRoom.Seats.Take(6)) Assert.True((WorldGeometry.ActorBodyRect(seat.X, seat.Y, seated: true).Bottom + 4) * 2 <= recital.Y, "the notes cover the front row");
        foreach (var forRecital in new[] { false, true })
        {
            var state = InTheRoom();
            state.LocalPlayer.Performance = new Performance { ForRecital = forRecital };
            var spot = MusicRoom.SpotFor(InstrumentKind.Guitar, forRecital);
            (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (spot.X, spot.Y);
            var feet = (WorldGeometry.FootY(spot.Y) * WorldGeometry.Tile - WorldCamera.Target(state).Y) * 2f;
            Assert.True(feet > 100f && feet < MusicLayout.Bar(forRecital).Y - 8, $"the player's feet are at {feet}");
        }

        var bar = MusicLayout.Bar(forRecital: false);
        var tightest = SongCharts.All.Min(c => c.SecondsPerBeat) / 2f * MusicLayout.PixelsPerSecond;
        Assert.True(tightest > MusicLayout.NoteSize, $"quick notes are {tightest} apart");
        for (var lane = 0; lane < SongCharts.Lanes; lane++)
        {
            var row = MusicLayout.Row(bar, lane, easy: false);
            Assert.True(row.Y >= bar.Y + MusicLayout.HeaderH && row.Bottom <= bar.Bottom && row.H > MusicLayout.NoteSize, $"lane {lane}");
            Assert.True(MusicLayout.Key(row).Right < MusicLayout.HitX(bar) - MusicLayout.NoteSize / 2);
        }
        Assert.True(MusicLayout.Hint(bar).Bottom <= HudLayout.DesignHeight);
    }

    [Fact]
    public void NothingInTheSongBookOverlaps()
    {
        UiRect[] parts = [.. Enumerable.Range(0, 4).Select(MusicLayout.Song), MusicLayout.Details, MusicLayout.Practice, MusicLayout.Recital, MusicLayout.Upgrade, MusicLayout.Close];
        UiRect[] details = [MusicLayout.Instrument(0), MusicLayout.Instrument(1), MusicLayout.Easy, MusicLayout.Medley];
        foreach (var (inside, group) in new[] { (MusicLayout.Book, parts), (MusicLayout.Details, details) })
            for (var i = 0; i < group.Length; i++)
            {
                var a = group[i];
                Assert.True(a.X >= inside.X && a.Right <= inside.Right && a.Y >= inside.Y && a.Bottom <= inside.Bottom, $"part {i} sticks out");
                for (var j = i + 1; j < group.Length; j++)
                    Assert.True(a.Right <= group[j].X || group[j].Right <= a.X || a.Bottom <= group[j].Y || group[j].Bottom <= a.Y, $"parts {i} and {j} overlap");
            }
        var state = InTheRoom();
        Assert.True(MusicLayout.Medal.Right / 2 < MusicRoom.Stage.X * WorldGeometry.Tile - WorldCamera.Target(state).X, "the medal hangs over the stage");
    }

    [Fact]
    public void ThePlaytestMenuGoesStraightToAnySongARecitalOrATier()
    {
        foreach (var name in MusicSystem.Songs.Select(s => $"song:{s.Id}").Concat(["recital:song", "recital:medley", "room:1", "room:2", "room:3"]))
        {
            var state = RpgSimulation.CreateNewCampaign();
            state.Scene = null;
            var menu = new PlaytestMenu((_, _) => { }, _ => { }, _ => null) { Tab = PlaytestTab.Music };
            menu.Build(state).Named(name)!.Click!();
            Assert.Equal(ZoneId.MusicRoom, state.LocalPlayer.Zone);
            if (name.StartsWith("song:")) Assert.Equal(name[5..], state.LocalPlayer.Performance!.Song.ToString());
            else if (name.StartsWith("room:")) Assert.Equal(name[5..], $"{CampusUpgrades.TierOf(state, CampusUpgradeKind.MusicRoom)}");
            else Assert.Equal(name == "recital:medley" ? 2 : 1, state.Music.Recital?.Songs.Count ?? 0);
        }
    }

    [Fact]
    public void AScriptCanPerform()
    {
        Assert.Equal(new ScriptStep.Perform(0.9f), InputScript.Parse("perform 0.9").Single());
        Assert.Throws<FormatException>(() => InputScript.Parse("perform 3"));
    }
}
