using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class CaseBoardAndCoopTests
{
    [Fact]
    public void MilestoneGatingBlocksSkippingPrerequisitesOrMissingSkills()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        Assert.False(CaseBoard.CanComplete(state, MilestoneId.HandlerBriefing));
        Assert.False(CaseBoard.CanComplete(state, MilestoneId.RooftopShowdown));
        Assert.False(CaseBoard.CanComplete(state, MilestoneId.SchoolFairFinale));

        // Completing TransferArrival unlocks HandlerBriefing, still blocks CaughtCheating.
        Assert.True(CaseBoard.CompleteMilestone(state, MilestoneId.TransferArrival, 0));
        Assert.True(CaseBoard.CanComplete(state, MilestoneId.HandlerBriefing));
        Assert.False(CaseBoard.CanComplete(state, MilestoneId.CaughtCheating));
    }

    [Fact]
    public void FullAct1NineMilestoneQuestGraphCanBeCompletedAtPlayerPace()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        var p = state.GetPlayer(0);
        var events = new List<SimSoundEvent>();

        // 1. TransferArrival: inspect Dorm Clue Corkboard
        p.WorldX = 9.0f;
        p.WorldY = 3.2f;
        RpgSimulation.Interact(state, 0, events);
        ClearDialogue(state, 0);
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.TransferArrival));

        // 2. HandlerBriefing: talk to Uncle Lou in Hallway
        p.Zone = ZoneId.ClassroomsHallway;
        var lou = state.Npcs.First(n => n.Id == NpcId.UncleLou);
        p.WorldX = lou.WorldX;
        p.WorldY = lou.WorldY + 0.8f;
        RpgSimulation.Interact(state, 0, events);
        Assert.True(new ScenePlayer(state).PlayScene(SceneId.PelicanBriefing));
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.HandlerBriefing));
        Assert.True(CaseBoard.HasClue(state.CaseBoard, "badge_stolen"));

        // 3. CaughtCheating: talk to Ms. Mercer in Homeroom 2B
        var mercer = state.Npcs.First(n => n.Id == NpcId.MsMercer);
        p.WorldX = mercer.WorldX;
        p.WorldY = mercer.WorldY + 0.8f;
        RpgSimulation.Interact(state, 0, events);
        Assert.True(new ScenePlayer(state).PlayScene(SceneId.PopQuiz));
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.CaughtCheating));

        // 4. CoverForSidekick: Danny takes the blame straight after class -> he joins as Solo Sidekick!
        Assert.True(new ScenePlayer(state).PlayScene(SceneId.TakeTheHeat));
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.CoverForSidekick));
        Assert.True(state.Sidekick.Recruited);
        Assert.True(state.Sidekick.Following);
        SceneDirector.Start(state, SceneId.FirstNight, 0);
        Assert.True(new ScenePlayer(state).PlayScene(SceneId.FirstNight));

        foreach (var id in new[] { SceneId.BleachersLunch, SceneId.BandPractice })
        {
            SceneDirector.Start(state, id, 0);
            Assert.True(new ScenePlayer(state).PlayScene(id));
        }
        RpgSimulation.Sleep(state, 0, events);

        // 5. EarlyBullyBeatdown: confront Rocco in Courtyard (launches real-time Courtyard Ambush!)
        p.Zone = ZoneId.Courtyard;
        var rocco = state.Npcs.First(n => n.Id == NpcId.Rocco);
        p.WorldX = rocco.WorldX;
        p.WorldY = rocco.WorldY + 0.8f;
        RpgSimulation.Interact(state, 0, events);
        Assert.True(new ScenePlayer(state).PlayScene(SceneId.RoccoShakedown));
        ResolveActiveCombat(state, win: false, events);
        Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null));
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.EarlyBullyBeatdown));

        // 6. TrainAndLevelUp: three afternoons with friends, then the night Rocco sneaks out, which ends in bed
        foreach (var id in new[] { SceneId.TrainWithLou, SceneId.TrainWithNadia, SceneId.TrainWithDanny, SceneId.AfterCurfew })
        {
            SceneDirector.Start(state, id, 0);
            Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null));
        }
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.TrainAndLevelUp));

        // 7. RooftopShowdown: rematch Rocco on Rooftop (launches real-time boss duel!)
        p.Zone = ZoneId.Rooftop;
        p.WorldX = 11.0f;
        p.WorldY = 6.2f;
        RpgSimulation.Interact(state, 0, events);
        Assert.True(new ScenePlayer(state).PlayScene(SceneId.OnTheRoof));
        ResolveActiveCombat(state, win: true, events);
        Assert.True(new ScenePlayer(state).PlayScene(SceneId.WhatRoccoOwes));
        ClearDialogue(state, 0);
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.RooftopShowdown));
        Assert.Contains("shed_gate_unlocked", state.WorldFlags);

        RpgSimulation.Sleep(state, 0, events);

        // 8. GangLeaderLead: follow three leads, name Viper, face Ms. Mercer, then go into the shed
        foreach (var id in new[] { SceneId.FairKeyLead, SceneId.TubaCaseLead, SceneId.ChalkCuffLead, SceneId.PinTheSuspect, SceneId.MercerKnows })
        {
            if (StoryPlan.Leads.FirstOrDefault(l => l.Scene == id) is { Scene: var lead } found && lead == id)
                (p.Zone, p.WorldX, p.WorldY) = found.Zone == ZoneId.ClassroomsHallway ? (found.Zone, 20f, 5.4f) : (found.Zone, 6.8f, 5.4f);
            SceneDirector.Start(state, id, 0);
            Assert.True(new ScenePlayer(state).PlayScene(id), $"{id}");
            if (id is SceneId.PinTheSuspect or SceneId.MercerKnows) RpgSimulation.Sleep(state, 0, events);
        }
        p.Zone = ZoneId.GangHangout;
        p.WorldX = 15.8f;
        p.WorldY = 3.2f;
        RpgSimulation.Interact(state, 0, events);
        Assert.True(new ScenePlayer(state).PlayScene(SceneId.InsideTheShed));
        ResolveActiveCombat(state, win: true, events);
        Assert.True(new ScenePlayer(state).PlayScene(SceneId.ViperGetsAway));
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.GangLeaderLead));
        Assert.True(CaseBoard.HasClue(state.CaseBoard, "fair_maze_map"));

        foreach (var id in new[] { SceneId.DannyFindsTheBadge, SceneId.EmptySeat, SceneId.FullBench, SceneId.SettingUp })
        {
            SceneDirector.Start(state, id, 0);
            Assert.True(new ScenePlayer(state).PlayScene(id), $"{id}");
        }
        Assert.True(new ScenePlayer(state).PlayScene(SceneId.LanternNight));

        // 9. SchoolFairFinale: enter School Fair Maze at Courtyard Fairground Arch & defeat Viper!
        p.Zone = ZoneId.Courtyard;
        (p.WorldX, p.WorldY) = WillowCreekWorld.FairArchFront;
        RpgSimulation.Interact(state, 0, events);
        Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null));
        Assert.Equal(ZoneId.SchoolFairMaze, p.Zone);
        ResolveActiveCombat(state, win: true, events);
        Assert.True(new ScenePlayer(state).PlayScene(SceneId.Goodbyes));
        RpgSimulation.DismissAct1Victory(state);
        ClearDialogue(state, 0);
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.SchoolFairFinale));
        Assert.Contains("act1_complete", state.WorldFlags);
        Assert.Equal(9, CaseBoard.CompletedCount(state.CaseBoard));
    }

    [Fact]
    public void SoloSidekickDannyRecruitsAndFollowsAcrossZones()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        state.Sidekick.Recruited = true;
        state.Sidekick.Following = true;
        var p = state.GetPlayer(0);
        var portal = WillowCreekWorld.GetZone(ZoneId.DormRoom).Portals[0];
        var events = new List<SimSoundEvent>();

        Assert.True(RpgSimulation.TryTransferZone(state, p, portal, events));
        Assert.Equal(ZoneId.ClassroomsHallway, state.Sidekick.Zone);

        // Move P1 further east and step so Danny walks toward P1.
        p.WorldX += 4f;
        var startDist = MathF.Abs(state.Sidekick.WorldX - p.WorldX);
        for (var i = 0; i < 25; i++)
        {
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState>(), 0.05f, events, minutesPerSecond: 0f);
        }
        var endDist = MathF.Abs(state.Sidekick.WorldX - p.WorldX);
        Assert.True(endDist < startDist, "Recruited sidekick should follow P1 inside the zone");
    }

    [Fact]
    public void TwoPlayerCoopSupportsSplitZoneObjectiveCredit()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Host, "Sam", "Jules");
        var p1 = state.GetPlayer(0);
        var p2 = state.GetPlayer(1);
        var events = new List<SimSoundEvent>();

        // P1 investigates Hallway Trophy Case while P2 snoops Rooftop Air Vent simultaneously!
        p1.Zone = ZoneId.ClassroomsHallway;
        p1.WorldX = 18.0f;
        p1.WorldY = 3.2f;
        p2.Zone = ZoneId.Rooftop;
        p2.WorldX = 8.0f;
        p2.WorldY = 3.2f;

        RpgSimulation.Step(state, new Dictionary<int, RpgInputState>
        {
            [0] = new(InteractPressed: true),
            [1] = new(InteractPressed: true)
        }, 0.05f, events);

        Assert.Equal(ZoneId.ClassroomsHallway, p1.Zone);
        Assert.Equal(ZoneId.Rooftop, p2.Zone);
        Assert.True(CaseBoard.HasClue(state.CaseBoard, "chalk_dust_case"));
        Assert.True(CaseBoard.HasClue(state.CaseBoard, "vent_overheard"));
        Assert.Equal(0, state.CaseBoard.Clues.First(c => c.Id == "chalk_dust_case").DiscoveredByPlayerId);
        Assert.Equal(1, state.CaseBoard.Clues.First(c => c.Id == "vent_overheard").DiscoveredByPlayerId);
    }

    [Fact]
    public void TwoPlayerCoopTagTeamInSameZoneAwardsTagTeamBonus()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Host, "Sam", "Jules");
        var moneyBefore = state.Money;
        var events = new List<SimSoundEvent>();

        // Both P1 and P2 are together in DormRoom when P1 completes TransferArrival.
        Assert.Equal(ZoneId.DormRoom, state.GetPlayer(0).Zone);
        Assert.Equal(ZoneId.DormRoom, state.GetPlayer(1).Zone);

        Assert.True(CaseBoard.CompleteMilestone(state, MilestoneId.TransferArrival, 0, events));
        var node = CaseBoard.GetMilestone(state.CaseBoard, MilestoneId.TransferArrival)!;
        Assert.True(node.TagTeamBonus);
        Assert.Contains(0, node.CompletedByPlayers);
        Assert.Contains(1, node.CompletedByPlayers);
        Assert.Equal(moneyBefore + 45, state.Money); // $25 milestone + $20 tag-team bonus
    }

    [Fact]
    public void RoomBeaconReachesEveryoneOnTheNetwork()
    {
        Assert.Equal("192.168.1.255", Broadcast("192.168.1.23", "255.255.255.0"));
        Assert.Equal("10.4.255.255", Broadcast("10.4.7.9", "255.255.0.0"));
        Assert.Equal("172.20.10.15", Broadcast("172.20.10.2", "255.255.255.240"));

        static string Broadcast(string address, string mask) =>
            Protocol.BroadcastAddress(System.Net.IPAddress.Parse(address), System.Net.IPAddress.Parse(mask)).ToString();
    }

    [Fact]
    public void LanProtocolEncodesDecodesInputsAndMultiZoneSnapshots()
    {
        var code = Protocol.GenerateRoomCode(() => 0.25);
        Assert.True(Protocol.IsValidRoomCode(code));

        var inputMsg = NetMessage.FromInput(1, new RpgInputState(Up: true, Sprint: true, InteractPressed: true));
        var decodedInput = Protocol.Decode(Protocol.Encode(inputMsg));
        Assert.True(decodedInput != null);
        Assert.True(decodedInput!.ToInput().Up);
        Assert.True(decodedInput.ToInput().Sprint);
        Assert.True(decodedInput.ToInput().InteractPressed);

        var host = RpgSimulation.CreateNewCampaign(MultiplayerMode.Host, "Sam", "Jules");
        host.GetPlayer(0).Zone = ZoneId.ClassroomsHallway;
        host.GetPlayer(1).Zone = ZoneId.Courtyard;
        CaseBoard.AddClue(host, "badge_stolen", "Stolen Badge", "Red chalk", ZoneId.ClassroomsHallway, 0);

        var snapMsg = new NetMessage { Type = "state_snapshot", Snapshot = RpgSnapshot.Pack(host) };
        var decodedSnap = Protocol.Decode(Protocol.Encode(snapMsg));
        Assert.True(decodedSnap != null && decodedSnap.Snapshot != null);

        var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");
        decodedSnap!.Snapshot!.ApplyToGuest(guest);
        Assert.Equal(ZoneId.ClassroomsHallway, guest.GetPlayer(0).Zone);
        Assert.Equal(ZoneId.Courtyard, guest.GetPlayer(1).Zone);
        Assert.True(CaseBoard.HasClue(guest.CaseBoard, "badge_stolen"));
    }

    private static void ResolveActiveCombat(GameState state, bool win, List<SimSoundEvent> events)
    {
        Assert.True(state.Combat != null && state.Combat.Active);
        if (win)
        {
            foreach (var e in state.Combat!.Enemies) e.Hp = 0f;
        }
        else
        {
            foreach (var p in state.Players)
            {
                p.Hp = 0f;
                state.Combat!.GetOrCreatePlayerCombat(p.PlayerId).Downed = true;
            }
        }
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState>(), 0.05f, events, minutesPerSecond: 0f);
    }

    private static void ClearDialogue(GameState state, int playerId)
    {
        state.ActiveDialogueByPlayer[playerId] = null;
    }
}
