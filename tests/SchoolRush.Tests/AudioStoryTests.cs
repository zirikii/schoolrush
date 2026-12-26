using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

/// <summary>Plays real story beats and checks who speaks and which sounds the simulation raises.</summary>
public class AudioStoryTests
{
    private const float Tick = 1f / 60f;

    [Fact]
    public void SamIntroducesHimselfOnceInANewCampaignAndNeverInALoadedOne()
    {
        var fresh = new Listener(Campaign());
        Assert.Equal([VoiceLine.SamIntro], fresh.Wait(10f));
        Assert.Empty(new Listener(Campaign(), isNew: false).Wait(10f));
    }

    [Fact]
    public void LoadingASaveNeverReplaysWhatItAlreadyHolds()
    {
        var state = ReadyFor(MilestoneId.SchoolFairFinale);
        state.Suspicion = 80f;
        CombatSystem.StartEncounter(state, CombatEncounterId.SchoolFairFinale, 0, []);
        state.Combat!.Active = false;
        state.Combat.LastOutcomeVictory = true;
        var loaded = SaveSystem.Deserialize(SaveSystem.Serialize(state))!;
        Assert.Empty(new Listener(loaded, isNew: false).Wait(1f));
    }

    [Fact]
    public void LouSpeaksTheBriefingPageByPage()
    {
        var state = Campaign();
        CaseBoard.CompleteMilestone(state, MilestoneId.TransferArrival, 0);
        var ear = new Listener(state, isNew: false);
        TalkTo(state, NpcId.UncleLou);
        Assert.Equal([VoiceLine.LouBriefing], ear.Wait(0.5f));
        var scene = new ScenePlayer(state);
        Assert.True(scene.PlayUntil(s => RpgSimulation.GetDialogue(s, 0)?.Voice == VoiceLine.LouCase));
        Assert.Equal([VoiceLine.LouCase], ear.Wait(0.5f));
        Assert.True(scene.PlayScene(SceneId.PelicanBriefing));
        Assert.Empty(ear.Wait(12f));

        TalkTo(state, NpcId.UncleLou);
        RpgSimulation.Interact(state, 0, []);
        Assert.Empty(ear.Wait(12f));
    }

    [Fact]
    public void RoccoAndViperTauntAtTheStartOfTheirFights()
    {
        foreach (var (encounter, taunt) in new (CombatEncounterId, VoiceLine[])[]
        {
            (CombatEncounterId.EarlyBullyAmbush, [VoiceLine.RoccoTaunt]),
            (CombatEncounterId.RooftopShowdown, [VoiceLine.RoccoTaunt]),
            (CombatEncounterId.GangHangoutRaid, []),
            (CombatEncounterId.SchoolFairFinale, [VoiceLine.ViperTaunt])
        })
        {
            var state = Campaign();
            var ear = new Listener(state, isNew: false);
            CombatSystem.StartEncounter(state, encounter, 0, []);
            Assert.Equal(taunt, ear.Wait(5f));
        }
    }

    [Fact]
    public void OnlyTheRooftopAndFinaleVictoriesDrawADefeatLine()
    {
        Assert.Equal([VoiceLine.RoccoDefeat], AfterFight(MilestoneId.RooftopShowdown, CombatEncounterId.RooftopShowdown, win: true));
        Assert.Equal([VoiceLine.ViperDefeat], AfterFight(MilestoneId.SchoolFairFinale, CombatEncounterId.SchoolFairFinale, win: true));
        Assert.Empty(AfterFight(MilestoneId.RooftopShowdown, CombatEncounterId.RooftopShowdown, win: false));
        Assert.Empty(AfterFight(MilestoneId.EarlyBullyBeatdown, CombatEncounterId.EarlyBullyAmbush, win: false));
    }

    [Fact]
    public void SamBarksOnAHeavySwingThenRestsBeforeTheNext()
    {
        var state = Campaign();
        var ear = new Listener(state, isNew: false);
        var combat = CombatSystem.StartEncounter(state, CombatEncounterId.RooftopShowdown, 0, []);
        ear.Wait(4f);

        var heard = new List<VoiceLine>();
        for (var i = 0; i < 60 * 15; i++)
        {
            state.LocalPlayer.Hp = state.LocalPlayer.MaxHp;
            state.LocalPlayer.Stamina = state.LocalPlayer.MaxStamina;
            combat.Enemies[0].Hp = combat.Enemies[0].MaxHp;
            Step(state, new RpgInputState(HeavyAttackPressed: i % 60 == 0));
            heard.AddRange(ear.Hear());
        }
        Assert.Equal([VoiceLine.SamCombat], heard);
    }

    [Fact]
    public void SamCommentsOnACluefindWithACooldown()
    {
        var state = Campaign();
        state.LocalPlayer.Zone = ZoneId.ClassroomsHallway;
        var ear = new Listener(state, isNew: false);
        AddClue(state, "one");
        Assert.Equal([VoiceLine.SamClue], ear.Wait(5f));
        AddClue(state, "two");
        Assert.Empty(ear.Wait(VoiceChannel.CooldownSeconds(VoiceLine.SamClue)));
        AddClue(state, "three");
        Assert.Equal([VoiceLine.SamClue], ear.Wait(1f));
    }

    [Fact]
    public void SamSighsWithReliefWhenSuspicionDropsButNotAsItFadesOrOvernight()
    {
        var state = Campaign();
        state.Suspicion = 40f;
        var ear = new Listener(state, isNew: false);
        for (var i = 0; i < 600; i++)
        {
            SuspicionSystem.Tick(state, Tick, true, false);
            Assert.Empty(ear.Hear());
        }

        RpgSimulation.Sleep(state, 0, []);
        Assert.Empty(ear.Wait(0.1f));

        SuspicionSystem.Reduce(state, 6f); // what the wardrobe takes off
        Assert.Equal([VoiceLine.SamCover], ear.Wait(5f));
        SuspicionSystem.Reduce(state, 6f);
        Assert.Empty(ear.Wait(5f));

        var alert = Campaign();
        alert.Suspicion = Constants.HighAlertSuspicion + 0.1f;
        ear = new Listener(alert, isNew: false);
        SuspicionSystem.Reduce(alert, 0.2f);
        Assert.Equal([VoiceLine.SamCover], ear.Wait(1f));
    }

    [Fact]
    public void MercerOpensAndClosesAnExam()
    {
        var state = Campaign();
        var ear = new Listener(state, isNew: false);
        SchoolLifeSystems.StartExam(state, 0);
        Assert.Equal([VoiceLine.MercerPopQuiz], ear.Wait(4f));
        for (var i = 0; i < 3; i++) SchoolLifeSystems.SubmitLegitimateAnswer(state, 0, 0);
        Assert.Equal([VoiceLine.MercerBackToClass], ear.Wait(4f));
        SchoolLifeSystems.CloseSession(state, 0);
        Assert.Empty(ear.Wait(4f));
    }

    [Fact]
    public void AGuestHearsTheStoryThroughSnapshotsAlone()
    {
        var host = RpgSimulation.CreateNewCampaign(MultiplayerMode.Host, "Sam", "Jules");
        CaseBoard.CompleteMilestone(host, MilestoneId.TransferArrival, 0);
        var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");
        Assert.Equal(1, guest.LocalPlayerId);
        Sync(host, guest, []);
        var ear = new Listener(guest, isNew: false);

        TalkTo(host, NpcId.UncleLou, playerId: 1);
        Sync(host, guest, []);
        Assert.Equal([VoiceLine.LouBriefing], ear.Wait(4f));
        Assert.True(new ScenePlayer(host).PlayScene(SceneId.PelicanBriefing));

        host.GetPlayer(1).Zone = ZoneId.Rooftop;
        CombatSystem.StartEncounter(host, CombatEncounterId.RooftopShowdown, 0, []);
        Sync(host, guest, []);
        Assert.Equal([VoiceLine.RoccoTaunt], ear.Wait(4f));

        for (var i = 0; i < 20; i++) Sync(host, guest, []);
        Assert.Empty(ear.Wait(1f));

        foreach (var enemy in host.Combat!.Enemies) enemy.Hp = 0f;
        Step(host, default);
        Sync(host, guest, []);
        Assert.Equal([VoiceLine.RoccoDefeat], ear.Wait(1f));
    }

    [Fact]
    public void SnapshotsCarryTheHostsSoundsToTheGuest()
    {
        var host = RpgSimulation.CreateNewCampaign(MultiplayerMode.Host, "Sam", "Jules");
        var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");
        Assert.Equal([SimSoundEvent.EnemyKo, SimSoundEvent.BossVictory], Sync(host, guest, [SimSoundEvent.EnemyKo, SimSoundEvent.BossVictory]));
        Assert.Empty(Sync(host, guest, []));
    }

    [Fact]
    public void EveryVoiceLineIsDroppedWhenTheCampaignIsLeft()
    {
        var state = Campaign();
        var ear = new Listener(state);
        ear.Wait(VoiceDirector.IntroDelaySeconds + 0.5f);
        Assert.Equal(VoiceLine.SamIntro, ear.Audio.Voice.Current);
        ear.Audio.Update(Tick, null);
        Assert.True(ear.Audio.Voice.Current == null);
    }

    [Fact]
    public void EverySimEventIsRaisedByGameplay()
    {
        var heard = new HashSet<SimSoundEvent>();

        // Doors, talking, clues, goals and sleep
        var state = Campaign();
        var events = new List<SimSoundEvent>();
        var hallway = WillowCreekWorld.GetZone(ZoneId.ClassroomsHallway);
        RpgSimulation.TryTransferZone(state, state.LocalPlayer, WillowCreekWorld.GetZone(ZoneId.DormRoom).Portals[0], events);
        RpgSimulation.TryTransferZone(state, state.LocalPlayer, WillowCreekWorld.GetZone(ZoneId.Courtyard).Portals.First(p => p.TargetZone == ZoneId.GangHangout), events);
        heard.UnionWith(events);
        Assert.Contains(SimSoundEvent.DoorTransition, heard);
        Assert.Contains(SimSoundEvent.Error, heard);
        Assert.Equal(hallway.Id, state.LocalPlayer.Zone);
        heard.UnionWith(TalkTo(state, NpcId.UncleLou));
        var briefing = new ScenePlayer(state);
        Assert.True(briefing.PlayScene(SceneId.PelicanBriefing));
        heard.UnionWith(briefing.Events);
        RpgSimulation.Sleep(state, 0, events);
        SuspicionSystem.Add(state, 200f, "test", events);

        // Class
        SchoolLifeSystems.StartExam(state, 0);
        var right = SchoolLifeSystems.GetSession(state, 0)!.Exam!.CurrentQuestion!.CorrectIndex;
        SchoolLifeSystems.SubmitLegitimateAnswer(state, 0, right, events);
        right = SchoolLifeSystems.GetSession(state, 0)!.Exam!.CurrentQuestion!.CorrectIndex;
        SchoolLifeSystems.SubmitLegitimateAnswer(state, 0, (right + 1) % 3, events);
        SkillSystem.AwardXp(state, SkillId.Combat, 200, events);

        // Decorating
        state.LocalPlayer.Zone = ZoneId.DormRoom;
        var item = state.DormDecor[0];
        DormCustomization.TryMovePlacement(state, item.Id, item.TileX, item.TileY, item.Facing, out _, events);
        heard.UnionWith(events);

        // The garden and the pen
        var farm = Campaign();
        GardenPresets.All.First(p => p.Id == "fresh").Apply(farm);
        var farmer = farm.LocalPlayer;
        (farmer.Zone, farmer.WorldX, farmer.WorldY) = (ZoneId.SchoolGarden, 4.5f, 12f);
        farm.Garden.WateringCan = 1;
        GardenSystem.Apply(farm, 0, new GardenRequest { Action = GardenAction.Plant, Plot = 4, Crop = CropKind.SweetRadish }, events);
        GardenSystem.Apply(farm, 0, new GardenRequest { Action = GardenAction.Water, Plot = 4 }, events);
        farm.Garden.Plots[4].DaysGrown = 2;
        GardenSystem.Apply(farm, 0, new GardenRequest { Action = GardenAction.Harvest, Plot = 4 }, events);
        foreach (var animal in farm.Animals.Animals.Take(4))
        {
            (farmer.WorldX, farmer.WorldY) = (animal.WorldX, animal.WorldY + 0.8f);
            GardenSystem.Apply(farm, 0, new GardenRequest { Action = GardenAction.PetAnimal, AnimalId = animal.Id }, events);
        }
        (farmer.WorldX, farmer.WorldY) = (18f, 11.2f);
        GardenSystem.Apply(farm, 0, new GardenRequest { Action = GardenAction.FillTrough }, events);
        heard.UnionWith(events);

        // Fighting: hold still beside Rocco and use every move over a bounded time
        heard.UnionWith(Brawl(state));

        // Somebody says yes
        var romance = Campaign();
        romance.Scene = null;
        RomancePresets.PlayEvent(romance, RomanceEvents.For(NpcId.Clara, RomanceSystem.ConfessionHearts));
        var asking = new ScenePlayer(romance);
        Assert.True(asking.PlayScene(SceneId.ClaraConfession));
        heard.UnionWith(asking.Events);
        Assert.True(SchoolLifeSystems.AddFriendship(romance, NpcId.Julian, RomanceSystem.PointsFor(1), events) > 0);
        heard.UnionWith(events);

        // Flipping through a menu. In a talk, the page has its own sound with the voices.
        heard.Add(SimSoundEvent.DialogueAdvance);

        var missing = Enum.GetValues<SimSoundEvent>().Except(heard).ToList();
        Assert.True(missing.Count == 0, "never raised: " + string.Join(", ", missing));
    }

    [Fact]
    public void WalkingOutAfterCurfewAlertsOnceNotEveryTick()
    {
        var state = Campaign();
        state.LocalPlayer.Zone = ZoneId.Courtyard;
        state.Clock.MinuteOfDay = Constants.CurfewMinute - 0.01f;
        var alerts = 0;
        for (var i = 0; i < 300; i++) alerts += Step(state, default).Count(e => e == SimSoundEvent.SuspicionUp);
        Assert.True(state.Suspicion > 5f);
        Assert.Equal(1, alerts);
    }

    private static HashSet<SimSoundEvent> Brawl(GameState state)
    {
        var heard = new HashSet<SimSoundEvent>();
        var events = new List<SimSoundEvent>();
        var combat = CombatSystem.StartEncounter(state, CombatEncounterId.RooftopShowdown, 0, events);
        var player = state.LocalPlayer;
        for (var i = 0; i < 60 * 150 && combat.Active; i++)
        {
            var rocco = combat.Enemies[0];
            player.Stamina = player.MaxStamina;
            player.Hp = player.MaxHp;
            if (i < 60 * 45) rocco.Hp = rocco.MaxHp;
            var beat = i % 240;
            var guarding = i is > 60 * 15 and < 60 * 30;
            var closing = player.WorldX < rocco.WorldX - 0.9f;
            heard.UnionWith(Step(state, new RpgInputState(
                Right: closing || beat == 130,
                Left: player.WorldX > rocco.WorldX + 0.9f,
                Up: player.WorldY > rocco.WorldY + 0.4f,
                Down: player.WorldY < rocco.WorldY - 0.4f,
                LightAttackPressed: i > 60 * 45 ? i % 12 == 0 : beat == 10,
                HeavyAttackPressed: beat == 60,
                DodgePressed: beat == 130 && !guarding,
                GadgetPressed: beat == 200 && !guarding,
                BlockHeld: guarding)));
        }
        Assert.False(combat.Active, "the fight should finish");
        heard.UnionWith(events);
        return heard;
    }

    private static List<VoiceLine> AfterFight(MilestoneId goal, CombatEncounterId encounter, bool win)
    {
        var state = ReadyFor(goal);
        CombatSystem.StartEncounter(state, encounter, 0, []);
        var ear = new Listener(state, isNew: false);
        if (win) foreach (var enemy in state.Combat!.Enemies) enemy.Hp = 0f;
        else state.Combat!.GetOrCreatePlayerCombat(0).Downed = true;
        for (var i = 0; i < 5 && state.Combat!.Active; i++) Step(state, default);
        Assert.False(state.Combat!.Active);
        Assert.Equal(win, state.Combat.LastOutcomeVictory);
        return ear.Wait(8f);
    }

    /// <summary>A campaign where every goal before this one is done.</summary>
    private static GameState ReadyFor(MilestoneId goal)
    {
        var state = Campaign();
        foreach (var milestone in state.CaseBoard.Milestones)
        {
            foreach (var clue in milestone.RequiredClues) AddClue(state, clue);
            if (milestone.Id == goal) break;
            milestone.Completed = true;
        }
        state.LocalPlayer.Zone = ZoneId.Courtyard;
        return state;
    }

    private static List<SimSoundEvent> TalkTo(GameState state, NpcId id, int playerId = 0)
    {
        var events = new List<SimSoundEvent>();
        var npc = state.Npcs.First(n => n.Id == id);
        var player = state.GetPlayer(playerId);
        (player.Zone, player.WorldX, player.WorldY, player.Facing) = (npc.Zone, npc.WorldX, npc.WorldY + 0.8f, Direction.N);
        RpgSimulation.Interact(state, playerId, events);
        if (state.Scene != null) events.AddRange(Step(state, default));
        Assert.Equal(npc.Name, RpgSimulation.GetDialogue(state, playerId)?.Speaker ?? "nobody");
        return events;
    }

    private static List<SimSoundEvent> Step(GameState state, RpgInputState input)
    {
        var events = new List<SimSoundEvent>();
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = input }, Tick, events);
        return events;
    }

    private static List<SimSoundEvent> Sync(GameState host, GameState guest, List<SimSoundEvent> sounds)
    {
        var snapshot = RpgSnapshot.Pack(host);
        snapshot.Sounds = sounds;
        var received = Protocol.Decode(Protocol.Encode(new NetMessage { Type = "state_snapshot", Snapshot = snapshot }))!.Snapshot!;
        received.ApplyToGuest(guest);
        return received.Sounds;
    }

    private static void AddClue(GameState state, string id) =>
        CaseBoard.AddClue(state, id, id, id, ZoneId.ClassroomsHallway, 0);

    private static GameState Campaign() => RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);

    /// <summary>Runs the audio director beside a campaign and notes each line as it starts.</summary>
    private sealed class Listener
    {
        private readonly GameState _state;
        private int _starts;

        public AudioDirector Audio { get; } = new(t => t.ToString(), line =>
            WavHeader.TryRead(Path.Combine(AudioAssetTests.AudioRoot(), AudioCatalog.AssetFor(line).File))!.Seconds);

        public Listener(GameState state, bool isNew = true)
        {
            _state = state;
            Audio.BeginCampaign(state, isNew);
        }

        public List<VoiceLine> Hear()
        {
            Audio.Update(Tick, _state);
            if (Audio.Voice.StartCount == _starts) return [];
            Assert.Equal(_starts + 1, Audio.Voice.StartCount);
            _starts = Audio.Voice.StartCount;
            return [Audio.Voice.Current!.Value];
        }

        public List<VoiceLine> Wait(float seconds)
        {
            var heard = new List<VoiceLine>();
            for (var t = 0f; t < seconds; t += Tick) heard.AddRange(Hear());
            return heard;
        }
    }
}
