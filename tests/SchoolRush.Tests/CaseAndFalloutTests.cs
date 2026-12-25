using System.Text.Json;
using SchoolRush.Core;

namespace SchoolRush.Tests;

/// <summary>The three leads, the name on the corkboard, the shed, and the badge under the socks.</summary>
public sealed class CaseAndFalloutTests
{
    private const float Tick = ScenePlayer.TickSeconds;
    private static readonly RpgInputState Idle = new(HotbarSelect: -1);

    private static readonly SceneId[] NewScenes =
    [
        .. StoryPlan.Leads.Select(l => l.Scene), SceneId.PinTheSuspect, SceneId.MercerKnows, SceneId.InsideTheShed,
        SceneId.ViperGetsAway, SceneId.DannyFindsTheBadge, SceneId.EmptySeat, SceneId.FullBench
    ];

    [Fact]
    public void TheLeadsCanBeFollowedInAnyOrderAndThenTheBoardIsWaiting()
    {
        foreach (var first in StoryPlan.Leads)
        {
            var state = MorningAfterTheRoof();
            Assert.False(StoryPlan.PinIsDue(state));
            foreach (var (scene, friend, zone) in StoryPlan.Leads.OrderBy(l => l != first))
            {
                Assert.True(StoryPlan.IsWaitingToTalk(state, friend));
                TalkTo(state, friend, zone);
                PlayOut(state, scene);
                Assert.Equal(null, StoryPlan.LeadWith(state, friend));
            }
            Assert.True(StoryPlan.PinIsDue(state));
            Assert.True(new[] { "fair_key_book", "tuba_case_sale", "chalk_cuff" }.All(c => CaseBoard.HasClue(state.CaseBoard, c)));
            Use(state, ZoneId.DormRoom, "dorm_corkboard");
            Assert.Equal(SceneId.PinTheSuspect, state.Scene?.Id);
        }
    }

    [Fact]
    public void EveryoneWithALeadWaitsWhereTheGoalSaysAtAnyHour()
    {
        var state = MorningAfterTheRoof(MultiplayerMode.Host);
        for (var hour = 7; hour < 24; hour++)
        {
            state.Clock.MinuteOfDay = hour * 60;
            RpgSimulation.RefreshNpcSchedules(state);
            foreach (var (_, friend, zone) in StoryPlan.Leads) Assert.Equal(zone, state.Npcs.First(n => n.Id == friend).Zone);
        }
    }

    [Fact]
    public void DannyOnlyPointsAtTheRoofUntilHeIsThere()
    {
        var state = MorningAfterTheRoof();
        TalkTo(state, NpcId.Danny, ZoneId.ClassroomsHallway);
        Assert.True(state.Scene == null);
        Assert.Contains("up on the roof", RpgSimulation.GetDialogue(state, 0)!.CurrentText);
        state.ActiveDialogueByPlayer.Clear();
        Use(state, ZoneId.Rooftop, "roof_lookout");
        Assert.Equal(SceneId.ChalkCuffLead, state.Scene?.Id);
    }

    [Fact]
    public void PinningItOnTessaShutsTheShopForADayAndEndsWithVictorAllTheSame()
    {
        var state = At(SceneId.PinTheSuspect);
        SceneDirector.Start(state, SceneId.PinTheSuspect, 0);
        Assert.True(new ScenePlayer(state) { Pick = _ => 1 }.PlayScene(SceneId.PinTheSuspect));
        Assert.Contains(SceneLibrary.SuspectVictorFlag, state.WorldFlags);
        Assert.True(StoryPlan.TessaIsCross(state));
        TalkTo(state, NpcId.Tessa, ZoneId.Courtyard);
        Assert.False(SchoolLifeSystems.HasActiveSession(state, 0));
        Assert.Contains("VERY shut", RpgSimulation.GetDialogue(state, 0)!.CurrentText);

        RpgSimulation.Sleep(state, 0, []);
        TalkTo(state, NpcId.Tessa, ZoneId.Courtyard);
        Assert.True(SchoolLifeSystems.HasActiveSession(state, 0));
    }

    [Fact]
    public void AskingForMoreProofLeavesTheBoardOpen()
    {
        var state = At(SceneId.PinTheSuspect);
        SceneDirector.Start(state, SceneId.PinTheSuspect, 0);
        Assert.True(new ScenePlayer(state) { Pick = _ => 2 }.PlayUntil(s => s.Scene == null));
        Assert.False(StoryPlan.Played(state, SceneId.PinTheSuspect));
        Assert.True(StoryPlan.PinIsDue(state));
        Assert.False(CaseBoard.HasClue(state.CaseBoard, "suspect_pinned"));
    }

    [Fact]
    public void MercerRemembersTheQuizWhateverSheIsTold()
    {
        foreach (var (quiz, says) in new[] { ("quiz_honest", "with crossings-out"), ("quiz_peeked", "crib sheet about mops"), ("quiz_nudged", "the same duck") })
            for (var pick = 0; pick < 3; pick++)
            {
                var (state, answer) = (At(SceneId.MercerKnows), pick);
                state.WorldFlags.Add(quiz);
                var before = state.Suspicion;
                SceneDirector.Start(state, SceneId.MercerKnows, 0);
                var player = new ScenePlayer(state) { Pick = _ => answer };
                Assert.True(player.PlayScene(SceneId.MercerKnows));
                Assert.Equal(1, player.Lines.Count(l => l.CurrentText.Contains(says, StringComparison.Ordinal)));
                Assert.Equal(pick == 1, state.Suspicion > before);
                Assert.Equal(quiz == "quiz_honest", player.Lines.Any(l => l.CurrentText.Contains("I respect that", StringComparison.Ordinal)));
            }
    }

    [Fact]
    public void TheShedCanBePutOffAndTheWayInDecidesTheFight()
    {
        foreach (var (pick, enemies) in new[] { (0, 3), (1, 2), (2, 0) })
        {
            var state = At(SceneId.InsideTheShed);
            TalkTo(state, NpcId.Rocco, ZoneId.Courtyard);
            Assert.Equal(SceneId.InsideTheShed, state.Scene?.Id);
            Assert.False(SceneCast.IsViperUnmasked(state));
            Assert.True(new ScenePlayer(state) { Pick = line => line.Choices[0].StartsWith("Sneak", StringComparison.Ordinal) ? pick : 0 }.PlayUntil(s => s.Scene == null));
            if (pick == 2)
            {
                Assert.True(state.Combat is not { Active: true } && state.LocalPlayer.Zone == ZoneId.Courtyard);
                Assert.True(StoryPlan.ShedIsDue(state) && !StoryPlan.Played(state, SceneId.InsideTheShed));
                continue;
            }
            Assert.True(SceneCast.IsViperUnmasked(state));
            Assert.Equal(CombatEncounterId.GangHangoutRaid, state.Combat!.EncounterId);
            Assert.Equal(enemies, state.Combat.Enemies.Count);
            Assert.Equal(pick == 0, state.Combat.Enemies.All(e => e.AiState == EnemyAiState.Stunned));
        }
    }

    [Fact]
    public void EveryWayToTheShedStartsTheSceneAndAfterAKnockoutTheFight()
    {
        var state = At(SceneId.InsideTheShed);
        var gate = WillowCreekWorld.GetZone(ZoneId.Courtyard).Portals.First(p => p.TargetZone == ZoneId.GangHangout);
        Assert.False(RpgSimulation.TryTransferZone(state, state.LocalPlayer, gate, []));
        Assert.True(new ScenePlayer(state) { Pick = _ => 1 }.PlayUntil(s => s.Scene == null));
        state.Combat!.GetOrCreatePlayerCombat(0).Downed = true;
        Step(state, Idle);
        Assert.False(state.Combat.Active);
        Assert.Equal((ZoneId.Courtyard, ZoneId.Courtyard), (state.LocalPlayer.Zone, state.Sidekick.Zone));

        state.LocalPlayer.PortalCooldown = 0f;
        Assert.False(RpgSimulation.TryTransferZone(state, state.LocalPlayer, gate, []));
        Assert.True(state.Scene == null && state.Combat is { Active: true });
        Assert.Equal(ZoneId.GangHangout, StoryPlan.Next(state).Zone);
        state.Combat!.GetOrCreatePlayerCombat(0).Downed = true;
        Step(state, Idle);

        state = SaveSystem.Deserialize(SaveSystem.Serialize(state))!;
        Assert.Equal(ZoneId.Courtyard, state.Npcs.First(n => n.Id == NpcId.Rocco).Zone);
        TalkTo(state, NpcId.Rocco, ZoneId.Courtyard);
        Assert.True(state.Scene == null && state.Combat is { Active: true });
        Assert.Equal(2, state.Combat!.Enemies.Count);
        foreach (var enemy in state.Combat.Enemies) enemy.Hp = 0f;
        Step(state, Idle);
        Assert.Equal(SceneId.ViperGetsAway, state.Scene?.Id);
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.GangLeaderLead));
        Assert.False(StoryPlan.IsReady(state, MilestoneId.SchoolFairFinale));
    }

    [Fact]
    public void VictorIsAroundUntilHeIsFoundOutAndThenNobodyCanFindHim()
    {
        var state = At(SceneId.InsideTheShed);
        var victor = state.Npcs.First(n => n.Id == NpcId.ViperCrane);
        Assert.Equal(ZoneId.Courtyard, victor.Zone);
        TalkTo(state, NpcId.ViperCrane, ZoneId.Courtyard);
        Assert.Equal("Victor Crane", RpgSimulation.GetDialogue(state, 0)!.Speaker);
        state.SceneDays[SceneId.InsideTheShed] = state.Clock.DayNumber;
        RpgSimulation.RefreshNpcSchedules(state);
        Assert.Equal(WillowCreekWorld.OutOfSight.Zone, victor.Zone);
        Assert.Equal("Nobody has seen them", SceneCast.WhereIs(state, victor));
    }

    [Fact]
    public void DannyLeavesWhateverIsSaidAndStaysAwayUntilTheBench()
    {
        for (var pick = 0; pick < 3; pick++)
        {
            var (state, answer) = (At(SceneId.DannyFindsTheBadge), pick);
            var day = state.Clock.DayNumber;
            Use(state, ZoneId.DormRoom, "dorm_bed");
            PlayOut(state, SceneId.DannyFindsTheBadge, answer);
            Assert.Equal((day + 1, true), (state.Clock.DayNumber, StoryPlan.DannyIsAway(state)));
            Assert.False(state.Sidekick.Following);
            RpgSimulation.ToggleSidekickFollow(state);
            Assert.False(state.Sidekick.Following);
            Assert.Equal(WillowCreekWorld.OutOfSight.Zone, state.Npcs.First(n => n.Id == NpcId.Danny).Zone);

            TalkTo(state, NpcId.MsMercer, ZoneId.ClassroomsHallway);
            PlayOut(state, SceneId.EmptySeat, answer);
            TalkTo(state, NpcId.Danny, ZoneId.Courtyard);
            PlayOut(state, SceneId.FullBench, answer);
            Assert.True(state.Sidekick.Following && !StoryPlan.DannyIsAway(state));
            Assert.True(StoryPlan.WaitsForTomorrow(state, MilestoneId.SchoolFairFinale));
            RpgSimulation.Sleep(state, 0, []);
            Assert.True(StoryPlan.SettingUpIsDue(state) && StoryPlan.WaitsForTomorrow(state, MilestoneId.SchoolFairFinale), "sleeping does not hang the lanterns");
        }
    }

    [Fact]
    public void DannyQuotesWhatHappenedByTheLockersEvenInAnOldSave()
    {
        foreach (var (flag, says) in new[] { ("heat_owned_up", "doesn't lie"), ("heat_kept_quiet", "just shy"), ("heat_distracted", "smell smoke"), ("nothing", "one morning") })
        {
            var state = At(SceneId.DannyFindsTheBadge);
            state.WorldFlags.Add(flag);
            SceneDirector.Start(state, SceneId.DannyFindsTheBadge, 0);
            var player = new ScenePlayer(state);
            Assert.True(player.PlayScene(SceneId.DannyFindsTheBadge));
            Assert.Equal(1, player.Lines.Count(l => l.CurrentText.Contains(says, StringComparison.Ordinal)));
        }
    }

    [Fact]
    public void DannyIsGoneOnceHeWalksOut()
    {
        var state = At(SceneId.DannyFindsTheBadge);
        state.Sidekick.Following = true;
        SceneDirector.Start(state, SceneId.DannyFindsTheBadge, 0);
        Assert.True(new ScenePlayer(state).PlayUntil(s => RpgSimulation.GetDialogue(s, 0)?.CurrentText.Contains("folded them", StringComparison.Ordinal) == true));
        Assert.True(state.Scene!.Actors.All(a => a.Npc != NpcId.Danny) && state.Scene.Hides(NpcId.Danny));
    }

    [Fact]
    public void TheTrunkCanBeAnywhereInTheRoom()
    {
        var zone = WillowCreekWorld.GetZone(ZoneId.DormRoom);
        for (var x = 1; x < zone.Width - 2; x += 2)
            for (var y = 3; y < zone.Height - 2; y += 2)
            {
                var state = At(SceneId.DannyFindsTheBadge);
                if (!DormCustomization.TryMovePlacement(state, DormCustomization.PlacementIdOf(zone.Props.First(p => p.Kind == PropKind.SecretStash)), x, y, Direction.S, out _)) continue;
                SceneDirector.Start(state, SceneId.DannyFindsTheBadge, 0);
                Assert.True(new ScenePlayer(state).PlayScene(SceneId.DannyFindsTheBadge), $"trunk at {x},{y}: beat {state.Scene?.Beat}");
            }
    }

    [Fact]
    public void FailingTheTermExamNeverHoldsUpTheStory()
    {
        var state = At(SceneId.EmptySeat);
        SceneDirector.Start(state, SceneId.EmptySeat, 0);
        Assert.True(new ScenePlayer(state) { Pick = line => line.CurrentText.Contains("three", StringComparison.Ordinal) ? 0 : 2 }.PlayScene(SceneId.EmptySeat));
        Assert.Equal(1, state.SchoolLife.TermExamsFailed);
        Assert.True(StoryPlan.BenchIsDue(state));
    }

    [Fact]
    public void BoulderSendsCarelessPeopleBackAndThenGivesUp()
    {
        var state = At(SceneId.InsideTheShed);
        SceneDirector.Start(state, SceneId.InsideTheShed, 0);
        var player = new ScenePlayer(state) { Careless = true };
        Assert.True(player.PlayScene(SceneId.InsideTheShed), $"stuck at beat {state.Scene?.Beat}");
        Assert.True(state.Combat is { Active: true });
    }

    [Fact]
    public void SeriousTalksTurnTheMusicDownAndItComesBackAfterwards()
    {
        foreach (var id in Enum.GetValues<SceneId>())
            Assert.Equal(id is SceneId.MercerKnows or SceneId.DannyFindsTheBadge or SceneId.EmptySeat, SceneLibrary.Get(id).Hushed);
    }

    [Fact]
    public void SkippingLeavesTheSameWorldAsPlaying()
    {
        foreach (var id in NewScenes)
        {
            var (played, skipped) = (At(id), At(id));
            SceneDirector.Start(played, id, 0);
            SceneDirector.Start(skipped, id, 0);
            Assert.True(new ScenePlayer(played).PlayScene(id), $"{id}: stuck at beat {played.Scene?.Beat}");
            for (var i = 0; skipped.Scene?.Id == id && i < 8000; i++)
                Step(skipped, i % 60 == 59 && RpgSimulation.GetDialogue(skipped, 0)?.Choices.Count > 0 ? new RpgInputState(HotbarSelect: 0) : Idle with { SkipPressed = true });
            Assert.False(skipped.Scene?.Id == id, $"{id}");
            Assert.True(played.WorldFlags.SetEquals(skipped.WorldFlags), $"{id}");
            Assert.Equal((played.Clock.DayNumber, played.LocalPlayer.Zone), (skipped.Clock.DayNumber, skipped.LocalPlayer.Zone));
            Assert.Equal(played.Npcs.Select(n => n.FriendshipPoints), skipped.Npcs.Select(n => n.FriendshipPoints));
            Assert.Equal(played.CaseBoard.Clues.Select(c => c.Id), skipped.CaseBoard.Clues.Select(c => c.Id));
            Assert.Equal((played.Sidekick.Following, played.Combat?.Active), (skipped.Sidekick.Following, skipped.Combat?.Active));
        }
    }

    [Fact]
    public void NobodyStandsInTheFurnitureOrInEachOther()
    {
        foreach (var id in NewScenes)
            for (var pick = 0; pick < 2; pick++)
            {
                var (state, answer) = (At(id, MultiplayerMode.Host), pick);
                SceneDirector.Start(state, id, 0);
                Assert.True(new ScenePlayer(state) { Pick = _ => answer }.PlayUntil(s =>
                {
                    if (s.Scene?.Id != id) return true;
                    if (s.Scene.Backdrop != SceneBackdrop.World || s.Scene.PlayersSeated || s.Scene.Goal != null || s.Scene.Actors.Any(a => a.Path.Count > 0)) return false;
                    var zone = WillowCreekWorld.GetZone(s.LocalPlayer.Zone);
                    var props = PropLayout.For(zone, s).SelectMany(p => p.Colliders).ToList();
                    var people = s.Scene.Actors.Where(a => a.InTheWay && a.Look.Sheet is not CastSheet.SetPiece).Select(a => (Who: a.Key, a.X, a.Y))
                        .Concat(s.Players.Where(p => p.Zone == zone.Id).Select(p => (Who: p.Name, X: p.WorldX, Y: p.WorldY)))
                        .Concat(s.Npcs.Where(n => n.Zone == zone.Id && !s.Scene.Hides(n.Id)).Select(n => (Who: n.Name, X: n.WorldX, Y: n.WorldY))).ToList();
                    foreach (var who in people.Take(people.Count))
                    {
                        if (s.Npcs.All(n => n.Name != who.Who)) Assert.False(ZoneCollision.FeetBlocked(zone, who.X, who.Y, props), $"{id}, beat {s.Scene.Beat}: {who}");
                        foreach (var other in people.Where(o => o.Who != who.Who))
                            Assert.True(CombatSystem.Hypot(who.X - other.X, who.Y - other.Y) > 0.7f, $"{id}, beat {s.Scene.Beat}: {who} and {other}");
                    }
                    return false;
                }), $"{id}: stuck at beat {state.Scene?.Beat}");
            }
    }

    [Fact]
    public void TheGuestSeesTheSameScenes()
    {
        foreach (var id in NewScenes)
        {
            var host = At(id, MultiplayerMode.Host);
            var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");
            (host.Players[1].Zone, host.Players[1].WorldX, host.Players[1].WorldY) = (host.LocalPlayer.Zone, host.LocalPlayer.WorldX, host.LocalPlayer.WorldY);
            SceneDirector.Start(host, id, 1);
            var player = new ScenePlayer(host);
            while (host.Scene?.Id == id)
            {
                for (var i = 0; i < 30 && host.Scene?.Id == id; i++) player.Tick();
                Send(host, guest);
                Assert.Equal(JsonSerializer.Serialize(host.Scene), JsonSerializer.Serialize(guest.Scene));
            }
        }
    }

    [Fact]
    public void ASaveInTheMiddleOfASceneStartsItAgain()
    {
        foreach (var id in NewScenes)
        {
            var state = At(id);
            SceneDirector.Start(state, id, 0);
            var beats = SceneLibrary.Get(id).Beats.Count;
            Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene!.Beat > beats / 2));
            var loaded = SaveSystem.Deserialize(SaveSystem.Serialize(state))!;
            Assert.Equal((id, 0), (loaded.Scene!.Id, loaded.Scene.Beat));
            Assert.True(new ScenePlayer(loaded).PlayScene(id), $"{id}: stuck at beat {loaded.Scene?.Beat}");
        }
    }

    /// <summary>The morning a scene is due, with everything before it done.</summary>
    private static GameState At(SceneId id, MultiplayerMode mode = MultiplayerMode.Solo)
    {
        var state = MorningAfterTheRoof(mode);
        foreach (var before in NewScenes.TakeWhile(s => s != id && !(StoryPlan.Leads.Any(l => l.Scene == id) && StoryPlan.Leads.Any(l => l.Scene == s))))
        {
            state.SceneDays[before] = state.Clock.DayNumber;
            if (before is SceneId.PinTheSuspect or SceneId.MercerKnows or SceneId.DannyFindsTheBadge) state.Clock.DayNumber++;
            if (before is SceneId.InsideTheShed)
            {
                CaseBoard.AddClue(state, "fair_maze_map", "Clue", "For the board", ZoneId.GangHangout, 0);
                CaseBoard.CompleteMilestone(state, MilestoneId.GangLeaderLead, 0);
            }
        }
        foreach (var (scene, friend, zone) in StoryPlan.Leads)
            if (scene == id) StandBy(state, friend, zone);
        state.ActiveDialogueByPlayer.Clear();
        RpgSimulation.RefreshNpcSchedules(state);
        return state;
    }

    private static GameState MorningAfterTheRoof(MultiplayerMode mode = MultiplayerMode.Solo)
    {
        var state = RpgSimulation.CreateNewCampaign(mode, "Sam", "Jules");
        SkillSystem.AwardXp(state, SkillId.Combat, 200);
        SkillSystem.AwardXp(state, SkillId.Stealth, 60);
        SkillSystem.AwardXp(state, SkillId.Investigation, 60);
        foreach (var id in Enum.GetValues<MilestoneId>().TakeWhile(m => m != MilestoneId.GangLeaderLead))
        {
            foreach (var clue in CaseBoard.GetMilestone(state.CaseBoard, id)!.RequiredClues) CaseBoard.AddClue(state, clue, "Clue", "For the board", ZoneId.ClassroomsHallway, 0);
            CaseBoard.CompleteMilestone(state, id, 0);
        }
        CaseBoard.AddClue(state, "viper_shed", "Clue", "For the board", ZoneId.Rooftop, 0);
        state.WorldFlags.Add("shed_gate_unlocked");
        foreach (var id in new[] { SceneId.FirstNight, SceneId.BleachersLunch, SceneId.BandPractice, SceneId.IcePack, SceneId.OnTheRoof, SceneId.WhatRoccoOwes }) state.SceneDays[id] = 2;
        (state.Sidekick.Recruited, state.Sidekick.Following) = (true, mode == MultiplayerMode.Solo);
        RpgSimulation.Sleep(state, 0, []);
        state.Suspicion = 0f;
        state.ActiveDialogueByPlayer.Clear();
        Assert.True(StoryPlan.LeadsAreDue(state));
        return state;
    }

    private static void PlayOut(GameState state, SceneId id, int pick = 0)
    {
        Assert.Equal(id, state.Scene?.Id);
        Assert.True(new ScenePlayer(state) { Pick = _ => pick }.PlayScene(id), $"{id}: stuck at beat {state.Scene?.Beat}");
    }

    private static void StandBy(GameState state, NpcId id, ZoneId zone)
    {
        RpgSimulation.RefreshNpcSchedules(state);
        var (npc, sidekick, player) = (state.Npcs.First(n => n.Id == id), state.Sidekick, state.LocalPlayer);
        if (id == NpcId.Danny && sidekick.Following)
        {
            var spot = zone == ZoneId.Rooftop ? (X: 12f, Y: 5f) : (X: 16f, Y: 12.4f);
            (player.Zone, player.WorldX, player.WorldY) = (zone, spot.X, spot.Y);
            (sidekick.Zone, sidekick.WorldX, sidekick.WorldY) = (zone, spot.X, spot.Y - 0.6f);
            return;
        }
        Assert.Equal(zone, npc.Zone);
        (player.Zone, player.WorldX, player.WorldY, player.Facing) = (zone, npc.WorldX, npc.WorldY + 0.9f, Direction.N);
    }

    private static void TalkTo(GameState state, NpcId id, ZoneId zone)
    {
        state.ActiveDialogueByPlayer.Clear();
        StandBy(state, id, zone);
        RpgSimulation.Interact(state, 0, []);
    }

    private static void Use(GameState state, ZoneId zone, string id)
    {
        state.ActiveDialogueByPlayer.Clear();
        var prop = PropLayout.For(WillowCreekWorld.GetZone(zone), state).First(p => p.Id == id);
        var (x, y) = ZoneCollision.NearestFree(WillowCreekWorld.GetZone(zone), prop.CenterX, prop.CenterY, ZoneCollision.GetColliders(WillowCreekWorld.GetZone(zone), state));
        (state.LocalPlayer.Zone, state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (zone, x, y);
        RpgSimulation.Interact(state, 0, []);
    }

    private static void Send(GameState host, GameState guest) =>
        Protocol.Decode(Protocol.Encode(new NetMessage { Type = "state_snapshot", Snapshot = RpgSnapshot.Pack(host) }))!.Snapshot!.ApplyToGuest(guest);

    private static void Step(GameState state, RpgInputState input) =>
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = input }, Tick, []);
}
