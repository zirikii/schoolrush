using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class AudioMixTests
{
    private const float Tick = 1f / 60f;

    [Fact]
    public void MusicFollowsTheZoneInFreeRoam()
    {
        var expected = new Dictionary<ZoneId, MusicTrack>
        {
            [ZoneId.DormRoom] = MusicTrack.CampusDay,
            [ZoneId.ClassroomsHallway] = MusicTrack.CampusDay,
            [ZoneId.Courtyard] = MusicTrack.CampusDay,
            [ZoneId.SchoolFairMaze] = MusicTrack.CampusDay,
            [ZoneId.Rooftop] = MusicTrack.StealthInvestigation,
            [ZoneId.GangHangout] = MusicTrack.StealthInvestigation,
            [ZoneId.CivicDay] = MusicTrack.ClassroomStudy,
            [ZoneId.SchoolGate] = MusicTrack.ClassroomStudy
        };
        var state = Campaign();
        foreach (var zone in Enum.GetValues<ZoneId>())
        {
            state.LocalPlayer.Zone = zone;
            Assert.Equal(expected[zone], MusicSelector.Select(state));
        }
        Assert.Equal(MusicTrack.CampusDay, MusicSelector.Select(null));
    }

    [Fact]
    public void CurfewClassAndCombatOverrideTheZoneInThatOrder()
    {
        var state = Campaign();
        state.Clock.MinuteOfDay = Constants.CurfewMinute;
        Assert.Equal(MusicTrack.CampusDay, MusicSelector.Select(state)); // safe in the dorm

        state.LocalPlayer.Zone = ZoneId.ClassroomsHallway;
        Assert.Equal(MusicTrack.StealthInvestigation, MusicSelector.Select(state));

        SchoolLifeSystems.StartExam(state, 0);
        Assert.Equal(MusicTrack.ClassroomStudy, MusicSelector.Select(state));

        foreach (var encounter in Enum.GetValues<CombatEncounterId>())
        {
            var combat = CombatSystem.StartEncounter(state, encounter, 0, []);
            Assert.Equal(MusicTrack.CombatBrawl, MusicSelector.Select(state));
            combat.Active = false;
        }
    }

    [Fact]
    public void StudyMusicPlaysForClubsAndDecoratingButNotTheBlackMarket()
    {
        var state = Campaign();
        SchoolLifeSystems.OpenClubHub(state, 0);
        Assert.Equal(MusicTrack.ClassroomStudy, MusicSelector.Select(state));
        SchoolLifeSystems.OpenDormEditor(state, 0);
        Assert.Equal(MusicTrack.ClassroomStudy, MusicSelector.Select(state));
        SchoolLifeSystems.OpenBlackMarket(state, 0);
        Assert.Equal(MusicTrack.CampusDay, MusicSelector.Select(state));
    }

    [Fact]
    public void EveryActivityHasMusicAndTheWardrobeKeepsTheRooms()
    {
        var state = Campaign();
        foreach (var kind in Enum.GetValues<ActivityKind>())
        {
            state.SchoolLife.ActiveByPlayer[0] = new PlayerActivitySession { Kind = kind };
            MusicSelector.Select(state);
        }

        CharacterCustomization.Open(state, 0);
        Assert.Equal(MusicTrack.CampusDay, MusicSelector.Select(state));
    }

    [Fact]
    public void APartnersFightInAnotherZoneLeavesTheMusicAlone()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");
        state.LocalPlayerId = 1;
        CombatSystem.StartEncounter(state, CombatEncounterId.EarlyBullyAmbush, 0, []);
        state.GetPlayer(1).Zone = ZoneId.DormRoom;
        Assert.Equal(MusicTrack.CampusDay, MusicSelector.Select(state));
        state.GetPlayer(1).Zone = ZoneId.Courtyard;
        Assert.Equal(MusicTrack.CombatBrawl, MusicSelector.Select(state));
    }

    [Fact]
    public void CrossfadeSwapsTracksSmoothlyAtSteadyPower()
    {
        var music = new MusicCrossfader();
        Fade(music, "day", MusicCrossfader.FadeSeconds + 0.1f);
        Assert.Equal(1f, music.Gain("day"));

        var last = (Day: 1f, Fight: 0f);
        for (var i = 0; i < 35; i++)
        {
            music.Update(Tick, "fight", 1f);
            var (day, fight) = (music.Gain("day"), music.Gain("fight"));
            Assert.True(day < last.Day && fight > last.Fight, $"tick {i}");
            Assert.True(last.Day - day < 0.05f && fight - last.Fight < 0.05f, $"tick {i} jumps");
            Assert.True(Math.Abs(day * day + fight * fight - 1f) < 0.01f, $"tick {i} dips in loudness");
            last = (day, fight);
        }
        Fade(music, "fight", 1f);
        Assert.Equal(["fight"], music.Audible);
    }

    [Fact]
    public void AskingForThePlayingTrackNeverRestartsItAndTurningBackPicksItUp()
    {
        var music = new MusicCrossfader();
        Fade(music, "day", 2f);
        for (var i = 0; i < 600; i++)
        {
            music.Update(Tick, "day", MusicCrossfader.FadeSeconds);
            Assert.Equal(1f, music.Gain("day"));
            Assert.Equal(["day"], music.Audible);
        }

        Fade(music, "fight", 0.5f);
        var halfway = music.Gain("day");
        Assert.True(halfway is > 0f and < 1f);
        music.Update(Tick, "day", MusicCrossfader.FadeSeconds);
        Assert.True(music.Gain("day") > halfway, "the outgoing track fades back up from where it was");
    }

    [Fact]
    public void MoodsSharingAFallbackFileKeepOneLoopRunning()
    {
        var state = Campaign();
        var audio = new AudioDirector(_ => "music.wav", _ => 0f);
        for (var i = 0; i < 120; i++) audio.Update(Tick, state);
        state.LocalPlayer.Zone = ZoneId.GangHangout;
        audio.Update(Tick, state);
        Assert.Equal(1f, audio.Music.Gain("music.wav"));
        Assert.Equal(["music.wav"], audio.Music.Audible);
    }

    [Fact]
    public void AStoryLineCutsInOnlyAfterTheOldLineHasFadedOut()
    {
        var voice = new VoiceChannel(_ => 3f);
        Assert.True(voice.Request(VoiceLine.LouBriefing));
        voice.Update(1f);
        Assert.True(voice.Request(VoiceLine.LouCase));
        Assert.Equal(VoiceLine.LouBriefing, voice.Current);

        voice.Update(VoiceChannel.CutSeconds / 2f);
        Assert.Equal(VoiceLine.LouBriefing, voice.Current);
        Assert.True(voice.Gain is > 0f and < 1f, "fading, not cut dead");
        Assert.Equal(1, voice.StartCount);

        voice.Update(VoiceChannel.CutSeconds);
        Assert.Equal(VoiceLine.LouCase, voice.Current);
        Assert.Equal(1f, voice.Gain);
        Assert.Equal(2, voice.StartCount);
    }

    [Fact]
    public void BarksWaitForSilenceAndRespectTheirCooldown()
    {
        var voice = new VoiceChannel(_ => 2f);
        Assert.True(voice.Request(VoiceLine.RoccoTaunt));
        Assert.False(voice.Request(VoiceLine.SamCombat), "never talks over Rocco");
        voice.Update(2.1f);
        Assert.True(voice.Current == null);

        Assert.True(voice.Request(VoiceLine.SamCombat), "a dropped bark does not use up its cooldown");
        Assert.False(voice.Request(VoiceLine.SamClue), "barks do not cut each other off");
        voice.Update(2.1f);
        Assert.False(voice.Request(VoiceLine.SamCombat));
        voice.Update(VoiceChannel.CooldownSeconds(VoiceLine.SamCombat));
        Assert.True(voice.Request(VoiceLine.SamCombat));

        Assert.False(new VoiceChannel(_ => 0f).Request(VoiceLine.SamIntro), "a missing recording is skipped");
    }

    [Fact]
    public void MusicDucksGentlyUnderAVoiceAndComesAllTheWayBack()
    {
        var state = Campaign();
        var audio = new AudioDirector(t => t.ToString(), _ => 2f);
        for (var i = 0; i < 120; i++) audio.Update(Tick, state);
        var full = audio.MusicGain("CampusDay");
        Assert.Equal(AudioMix.MusicLevel, full);

        audio.Voice.Request(VoiceLine.LouBriefing);
        var last = 1f;
        for (var i = 0; i < 60; i++)
        {
            audio.Update(Tick, state);
            Assert.True(audio.MusicDuck <= last && last - audio.MusicDuck < 0.05f, $"tick {i} drops too fast");
            last = audio.MusicDuck;
        }
        Assert.Equal(MusicDucker.DuckedLevel, audio.MusicDuck);
        Assert.True(Math.Abs(audio.MusicGain("CampusDay") - full * MusicDucker.DuckedLevel) < 0.001f);
        Assert.Equal(0.90f, audio.VoiceGain);

        for (var i = 0; i < 120; i++)
        {
            audio.Update(Tick, state);
            Assert.True(audio.MusicDuck - last < 0.05f, $"tick {i} rises too fast");
            last = audio.MusicDuck;
        }
        Assert.Equal(0f, audio.VoiceGain);
        Assert.Equal(full, audio.MusicGain("CampusDay"));
    }

    [Fact]
    public void LevelsSitInTheAgreedBandsAndTheSliderMutesToSilence()
    {
        Assert.InRange(AudioMix.MusicLevel, 0.25f, 0.30f);
        Assert.InRange(AudioMix.SfxLevel, 0.55f, 0.70f);
        foreach (var line in Enum.GetValues<VoiceLine>())
            Assert.True(AudioMix.VoiceLevel(line) is >= 0.85f and <= 0.95f, line.ToString());
        foreach (var clip in Enum.GetValues<SfxClip>())
            Assert.True(AudioMix.PitchSpread(clip) is >= 0f and <= 0.1f, clip.ToString());

        Assert.Equal(0f, AudioMix.MasterGain(0.8f, muted: true));
        Assert.Equal(0f, AudioMix.MasterGain(0f, muted: false));
        Assert.Equal(1f, AudioMix.MasterGain(1f, muted: false));
        Assert.Equal(0.25f, AudioMix.MasterGain(0.5f, muted: false));
        Assert.Equal(1f, AudioMix.MasterGain(7f, muted: false));
        Assert.Equal(0f, AudioMix.MasterGain(-1f, muted: false));
    }

    [Fact]
    public void EffectsMergeInAFrameRestBrieflyAndDropUnderAVoice()
    {
        var sfx = new SfxQueue();
        sfx.Add([SimSoundEvent.AttackLight, SimSoundEvent.EnemyHit]);
        Assert.Equal([new SfxCue(SfxClip.PunchHit, 0.70f)], sfx.Take(Tick));
        sfx.Add([SimSoundEvent.EnemyHit]);
        Assert.Empty(sfx.Take(Tick));
        sfx.Add([SimSoundEvent.EnemyHit]);
        Assert.Single(sfx.Take(0.1f));

        sfx.Add([SimSoundEvent.ClueFound, SimSoundEvent.SkillUp, SimSoundEvent.MilestoneComplete]);
        Assert.Equal(SfxClip.QuestFanfare, sfx.Take(1f).Single().Clip);

        var alerts = 0;
        for (var i = 0; i < 180; i++)
        {
            sfx.Add([SimSoundEvent.SuspicionUp]);
            alerts += sfx.Take(Tick).Count;
        }
        Assert.True(alerts <= 3, $"{alerts} alerts in three seconds");

        var audio = new AudioDirector(_ => null, _ => 2f);
        var state = Campaign();
        audio.Update(Tick, state);
        audio.Voice.Request(VoiceLine.LouBriefing);
        audio.Sfx.Add([SimSoundEvent.MilestoneComplete]);
        Assert.Equal(0.60f * AudioMix.SfxUnderVoice, audio.Update(Tick, state).Single().Volume);
    }

    private static GameState Campaign() => RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);

    private static void Fade(MusicCrossfader music, string target, float seconds)
    {
        for (var t = 0f; t < seconds; t += Tick) music.Update(Tick, target, MusicCrossfader.FadeSeconds);
    }
}
