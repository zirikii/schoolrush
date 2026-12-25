using SchoolRush.Core;

namespace SchoolRush.Tests;

public sealed class DialogueTests
{
    private const float Tick = 1f / 60f;
    private const string LongestAlias = "Bartholomew-Jane";
    private static readonly RpgInputState Press = new(InteractPressed: true, HotbarSelect: -1);
    private static readonly RpgInputState Idle = new(HotbarSelect: -1);

    [Fact]
    public void WordsAppearOneAfterAnotherAndRestAtTheEndOfASentence()
    {
        var state = Talking("Dog day, kid. Stand next to it and wag.");
        var talk = new Conversation();
        var shown = new List<int>();
        for (var i = 0; i < 60 * 5 && !talk.IsDone || i == 0; i++)
        {
            talk.Update(state, Tick);
            shown.Add(talk.Shown);
        }
        Assert.True(talk.IsDone);
        for (var i = 1; i < shown.Count; i++) Assert.InRange(shown[i] - shown[i - 1], 0, 2);
        Assert.InRange(shown.Count * Tick, 0.8f, 1.8f);
        var sentence = "Dog day, kid.".Length;
        Assert.True(shown.Count(s => s == sentence) > shown.Count(s => s == 3) * 3, "a breath between sentences");
    }

    [Fact]
    public void TheFirstPressShowsTheRestAndTheSecondTurnsThePage()
    {
        var state = Talking("One long page about floor wax.", "And another.");
        var talk = new Conversation();
        talk.Update(state, Tick);

        Assert.False(talk.Gate(state, Press).InteractPressed);
        Assert.True(talk.IsDone);
        talk.Update(state, Tick);
        Assert.True(talk.Gate(state, Press).InteractPressed);

        RpgSimulation.GetDialogue(state, 0)!.PageIndex = 1;
        Assert.False(new Conversation().Gate(state, Idle).InteractPressed);
        talk.Update(state, Tick);
        Assert.False(talk.IsDone, "a new page starts from its first letter");
        Assert.Equal(TalkVoice.PageFile, talk.Sounds[0].File);
    }

    [Fact]
    public void AnswersWaitForTheQuestion()
    {
        var state = Talking("Do a trick?");
        RpgSimulation.GetDialogue(state, 0)!.Choices = ["Dance.", "Salute."];
        var talk = new Conversation();
        talk.Update(state, Tick);
        var early = talk.Gate(state, new RpgInputState(Down: true, HotbarSelect: 1));
        Assert.True(early is { Down: false, HotbarSelect: -1 });
        Assert.True(talk.IsDone, "the press still hurries the question along");
        Assert.Equal(-1, talk.Gate(state, new RpgInputState(HotbarSelect: 1)).HotbarSelect);

        for (var t = 0f; t <= Conversation.ChoiceRestSeconds + Tick; t += Tick) talk.Update(state, Tick);
        Assert.Equal(1, talk.Gate(state, new RpgInputState(HotbarSelect: 1)).HotbarSelect);
    }

    [Fact]
    public void ALineIsHeardAgainWhenASnapshotReplacesItButNotStartedAgain()
    {
        var state = Talking("Is it Monday already?");
        var talk = new Conversation();
        for (var i = 0; i < 20; i++) talk.Update(state, Tick);
        var before = talk.Shown;
        Say(state, SceneCast.Lou, "Is it Monday already?");
        talk.Update(state, Tick);
        Assert.InRange(talk.Shown, before, before + 1);
    }

    [Fact]
    public void ShoutsInAFightNeverHoldUpTheFight()
    {
        var state = RpgSimulation.CreateNewCampaign();
        var combat = CombatSystem.StartEncounter(state, CombatEncounterId.EarlyBullyAmbush, 0, []);
        CombatRemarks.Say(combat, SceneCast.Rocco, "First.", 0.5f);
        CombatRemarks.Then(combat, SceneCast.Lou, "Second.", 0.5f);
        var talk = new Conversation();
        talk.Update(state, Tick);
        Assert.Equal("First.", talk.Line!.CurrentText);
        Assert.Equal(new RpgInputState(InteractPressed: true, HotbarSelect: 2), talk.Gate(state, new RpgInputState(InteractPressed: true, HotbarSelect: 2)));

        CombatRemarks.Step(combat, 0.6f);
        talk.Update(state, Tick);
        Assert.Equal("Uncle Lou", talk.Line!.Speaker);
        CombatRemarks.Step(combat, 0.6f);
        talk.Update(state, Tick);
        Assert.True(talk.Line == null);
        Assert.Empty(talk.Sounds);
    }

    [Fact]
    public void EachRunOfWordsIsOnePhraseThatEndsWithTheWords()
    {
        const string text = "Good morning, class. Today we read about the lighthouse and forty umbrellas!";
        foreach (var who in Everyone())
        {
            var state = Talking(text);
            Say(state, who, text);
            var talk = new Conversation();
            var phrases = new List<(float At, TalkPhrase Phrase)>();
            var steps = 0;
            for (; !talk.IsDone || steps == 0; steps++)
            {
                talk.Update(state, Tick);
                if (talk.Phrase is { } phrase) phrases.Add((steps * Tick, phrase));
            }
            Assert.Equal(3, phrases.Count);
            Assert.Equal([true, false, false], phrases.Select(p => p.Phrase.StartsLine));
            foreach (var ((at, phrase), next) in phrases.Zip(phrases.Skip(1).Select(p => p.At).Append(steps * Tick)))
            {
                var lastNote = at + (phrase.Beats - 1) * TalkPhrase.BeatSeconds;
                Assert.True(lastNote < next, $"{who} still sounds after the words");
                Assert.True(next - lastNote < 0.4f, $"{who} falls silent too soon");
                Assert.InRange(phrase.Volume, 0.3f, 1f);
            }
        }
    }

    [Fact]
    public void NotesKeepAnEvenBeatAndStayInTune()
    {
        const int rate = TalkVoice.SampleRate;
        // A single sample instead of a note shows exactly where each beat starts.
        short[] click = [short.MaxValue / 2, 0];
        var beats = new TalkPhrase(new TalkVoice(TalkTone.Soft, 0), 12, 1f).Render(click, rate, new Random(3));
        var starts = Enumerable.Range(0, beats.Length).Where(i => beats[i] != 0 && (i == 0 || beats[i - 1] == 0)).ToList();
        Assert.Equal(12, starts.Count);
        Assert.Equal(12 * (int)(TalkPhrase.BeatSeconds * rate), beats.Length);
        Assert.All(starts.Zip(starts.Skip(1)), p => Assert.Equal((int)(TalkPhrase.BeatSeconds * rate), p.Second - p.First));
        Assert.True(starts.Select(i => beats[i]).Distinct().Count() > 6, "never exactly the same note over and over");
        Assert.True(TalkPhrase.DriftSemitones <= 0.25f, "more than this sounds out of tune");

        foreach (var who in Everyone())
        {
            var voice = TalkVoice.For(new DialogueState { Who = who }, 0);
            var note = WavHeader.TryReadSamples(Path.Combine(AudioAssetTests.AudioRoot(), TalkVoice.Folder, voice.File))!;
            var sound = new TalkPhrase(voice, 6, 1f).Render(note, rate, new Random(3));
            var peak = sound.Max(s => Math.Abs((int)s));
            Assert.True(peak < short.MaxValue * 0.6f, $"{who} is too loud");
            // Each note has all but died away when the next one starts, so they never blur into a hum.
            for (var i = 1; i < 6; i++)
            {
                var start = (int)(i * TalkPhrase.BeatSeconds * rate);
                Assert.True(sound[(start - 220)..start].Max(s => Math.Abs((int)s)) < peak * 0.12f, $"{who} hums");
            }
        }
    }

    [Fact]
    public void SilenceIsSilent()
    {
        var state = Talking("...");
        var talk = new Conversation();
        for (var i = 0; !talk.IsDone || i == 0; i++)
        {
            talk.Update(state, Tick);
            Assert.Null(talk.Phrase);
            Assert.Empty(talk.Sounds);
        }
    }

    [Fact]
    public void AllVoicesShareOneScale()
    {
        // Steps of a major pentatonic, counted from the note in the files (G in the key of C).
        int[] scale = [0, 2, 5, 7, 9];
        foreach (var who in Everyone())
        {
            var voice = TalkVoice.For(new DialogueState { Who = who }, 0);
            Assert.InRange(voice.Pitch, TalkVoice.LowestPitch, TalkVoice.HighestPitch);
            Assert.Contains((voice.Pitch + 12) % 12, scale);
        }
    }

    [Fact]
    public void EveryoneWhoTalksHasAVoiceOfTheirOwn()
    {
        var voices = Everyone().Where(w => w is not (SceneCast.You or SceneCast.Partner))
            .Select(w => (Who: w, Voice: TalkVoice.For(new DialogueState { Who = w, Look = SceneCast.Get(w).Look }, 0))).ToList();
        foreach (var a in voices)
            foreach (var b in voices.Where(b => b.Who != a.Who))
                Assert.NotEqual((a.Voice.Tone, a.Voice.Pitch), (b.Voice.Tone, b.Voice.Pitch));
        Assert.Equal(TalkTone.Muffled, TalkVoice.For(new DialogueState { Who = SceneCast.You, Look = SceneCast.Mascot }, 0).Tone);
        Assert.True(TalkVoice.For(new DialogueState(), 0).Level < 1f, "things are read out quietly");
        foreach (var id in Enum.GetValues<NpcId>())
            Assert.Contains(SceneCast.KeyOf(RpgSimulation.CreateNewCampaign(), id), voices.Select(v => v.Who));
    }

    [Fact]
    public void EveryTalkingNoteIsShortRoundAndSoft()
    {
        foreach (var file in TalkVoice.AllFiles)
        {
            var path = Path.Combine(AudioAssetTests.AudioRoot(), TalkVoice.Folder, file);
            var header = WavHeader.TryRead(path);
            Assert.True(header is { Channels: 1, SampleRate: 44100 }, file);
            Assert.InRange(header!.Seconds, 0.04f, 0.1f);

            var samples = Array.ConvertAll(WavHeader.TryReadSamples(path)!, s => s / 32768f);
            var peak = samples.Max(MathF.Abs);
            Assert.InRange(peak, 0.15f, 0.55f);
            // A key click starts at full strength. A soft mallet swells.
            Assert.True(samples.Take(44).Max(MathF.Abs) < peak * 0.1f, $"{file} starts with a click");
            Assert.True(samples.TakeLast(44).Max(MathF.Abs) < peak * 0.02f, $"{file} ends with a click");
            // A buzz crosses zero far more often than the note under it.
            var crossings = samples.Zip(samples.Skip(1), (a, b) => a < 0f != b < 0f).Count(c => c);
            Assert.True(crossings / 2f / header.Seconds < 900f, $"{file} buzzes");
        }
        var shipped = Directory.GetFiles(Path.Combine(AudioAssetTests.AudioRoot(), TalkVoice.Folder), "*.wav").Select(Path.GetFileName);
        Assert.Equal(TalkVoice.AllFiles.Order(), shipped.Order());
    }

    [Fact]
    public void ARealVoiceSilencesTheTalkingSoundAndTalkOnlyLowersTheMusicALittle()
    {
        var state = RpgSimulation.CreateNewCampaign();
        var audio = new AudioDirector(t => t.ToString(), _ => 2f);
        for (var i = 0; i < 120; i++) audio.Update(Tick, state, isTalking: true);
        Assert.Equal(AudioMix.MusicUnderTalk, audio.MusicDuck);
        Assert.Equal(AudioMix.TalkLevel, audio.TalkGain);
        audio.Voice.Request(VoiceLine.LouBriefing);
        for (var i = 0; i < 60; i++) audio.Update(Tick, state, isTalking: true);
        Assert.Equal(MusicDucker.DuckedLevel, audio.MusicDuck);
        Assert.Equal(0f, audio.TalkGain);
    }

    [Fact]
    public void TheWordsAreAlwaysAtTheBottomInTheSamePlace()
    {
        var canvas = HudLayout.FullView().Inset(HudLayout.SafeInset);
        foreach (var (panel, scale, chars, lines) in new[]
        {
            (DialogueLayout.Panel, DialogueLayout.PortraitScale, DialogueLayout.TextChars, DialogueLayout.TextLines),
            (DialogueLayout.RemarkPanel, DialogueLayout.RemarkPortraitScale, DialogueLayout.RemarkChars, DialogueLayout.RemarkLines)
        })
        {
            Assert.Equal(canvas.Bottom, panel.Bottom);
            Assert.True(panel.Y > HudLayout.DesignHeight * 0.7f);
            Assert.Equal(DialogueLayout.Panel.X, panel.X);
            var frame = DialogueLayout.Frame(panel, scale);
            var textX = DialogueLayout.TextX(panel, scale, hasPortrait: true);
            Assert.True(frame.X > panel.X && frame.Y > panel.Y && frame.Bottom < panel.Bottom && frame.Right < textX);
            Assert.Equal(WorldGeometry.ActorWidth * scale, DialogueLayout.Face(frame).W);
            Assert.True(textX + chars * DialogueLayout.TextAdvance <= panel.Right - 20);
            Assert.True(DialogueLayout.TextY(panel) + lines * DialogueLayout.LineStep <= panel.Bottom - 12);
            Assert.True(DialogueLayout.TextY(panel) >= DialogueLayout.Plate(panel, textX, 100).Bottom);
        }
        Assert.False(DialogueLayout.RemarkPanel.Overlaps(DialogueLayout.CombatHotbar));
        Assert.False(DialogueLayout.ControlsPill.Overlaps(DialogueLayout.CombatHotbar));
        Assert.True(DialogueLayout.CombatHotbar.Right <= canvas.Right);
    }

    [Fact]
    public void EveryoneInASceneStandsAboveTheirWordsAndInThePicture()
    {
        foreach (var id in Enum.GetValues<SceneId>())
        {
            var state = RpgSimulation.CreateNewCampaign();
            if (StoryPlan.Leads.FirstOrDefault(l => l.Scene == id) is { Scene: var lead } place && lead == id)
            {
                var friend = state.Npcs.First(n => n.Id == place.Friend);
                (state.LocalPlayer.Zone, state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (friend.Zone, friend.WorldX, friend.WorldY + 0.8f);
            }
            SceneDirector.Start(state, id, 0);
            var player = new ScenePlayer(state);
            Assert.True(player.PlayUntil(s =>
            {
                if (s.Scene?.Id != id) return true;
                if (s.Scene.Backdrop != SceneBackdrop.World || RpgSimulation.GetDialogue(s, 0) is not { Who: { } who } line) return false;
                var (x, y) = who == SceneCast.You ? (s.LocalPlayer.WorldX, s.LocalPlayer.WorldY)
                    : s.Scene.Find(who) is { } actor && actor.Look.Sheet != CastSheet.Unseen ? (actor.X, actor.Y) : (-1f, -1f);
                if (x < 0f || CombatSystem.Hypot(x - s.LocalPlayer.WorldX, y - s.LocalPlayer.WorldY) > 6.9f) return false;
                var (_, top) = WorldCamera.Target(s);
                var feet = (y * WorldGeometry.Tile - top) * Constants.DefaultZoom;
                Assert.True(feet < DialogueLayout.ClearAbove, $"{id}, {who}: \"{line.CurrentText}\" covers them, feet at {feet}");
                Assert.True(feet - 40 * Constants.DefaultZoom > 0f, $"{id}, {who} is off the top at \"{line.CurrentText}\"");
                return false;
            }), $"{id} got stuck");
        }
    }

    [Fact]
    public void APhotoEndsTheCaptionForGood()
    {
        var state = RpgSimulation.CreateNewCampaign();
        SceneDirector.Start(state, SceneId.BleachersLunch, 0);
        var player = new ScenePlayer(state);
        var photos = 0;
        player.PlayUntil(s =>
        {
            if (s.Scene?.Id != SceneId.BleachersLunch) return true;
            if (photos > 1) Assert.Equal(0f, s.Scene.CaptionTime);
            if (s.Scene.Photo != ScenePhoto.None) photos++;
            return false;
        });
        Assert.True(photos > 1);
    }

    [Fact]
    public void EverythingPeopleAndThingsSayOutsideScenesFits()
    {
        var heard = 0;
        for (var day = 0; day < 3; day++)
        {
            foreach (var npc in Enum.GetValues<NpcId>())
            {
                var state = Later(day);
                var body = state.Npcs.First(n => n.Id == npc);
                (state.LocalPlayer.Zone, state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (body.Zone, body.WorldX, body.WorldY + 0.8f);
                Hear(state);
            }
            foreach (var zone in Enum.GetValues<ZoneId>())
                foreach (var prop in WillowCreekWorld.GetZone(zone).Props.Where(p => p.Interactive))
                {
                    var state = Later(day);
                    (state.LocalPlayer.Zone, state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = (zone, prop.CenterX, prop.CenterY + 0.8f);
                    Hear(state);
                }
        }
        Assert.True(heard > 20, $"{heard} pages");

        void Hear(GameState state)
        {
            RpgSimulation.Interact(state, 0, []);
            if (state.Scene != null || RpgSimulation.GetDialogue(state, 0) is not { } line) return;
            foreach (var page in line.Pages)
            {
                heard++;
                Assert.True(DialogueLayout.Wrap(page, DialogueLayout.TextChars).Count <= DialogueLayout.TextLines, page);
            }
            Assert.Equal(line.Who == null, line.Look == null);
        }

        static GameState Later(int day)
        {
            var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo, LongestAlias);
            if (day > 0) CaseBoard.CompleteMilestone(state, MilestoneId.TransferArrival, 0);
            if (day > 1) foreach (var id in Enum.GetValues<MilestoneId>()) CaseBoard.CompleteMilestone(state, id, 0);
            return state;
        }
    }

    [Fact]
    public void EverythingShoutedInAFightFits()
    {
        var heard = new HashSet<string>();
        foreach (var id in Enum.GetValues<CombatEncounterId>())
        {
            var state = RpgSimulation.CreateNewCampaign();
            var combat = CombatSystem.StartEncounter(state, id, 0, []);
            if (id == CombatEncounterId.EarlyBullyAmbush) FightLesson.Begin(combat);
            if (id == CombatEncounterId.RooftopShowdown) RooftopRounds.Begin(state, combat, before: null);
            for (var i = 0; i < 60 * 90 && combat.Active; i++)
            {
                state.LocalPlayer.Hp = state.LocalPlayer.MaxHp;
                if (combat.Rounds != null && i % 600 == 599) combat.Enemies[0].Hp = RooftopRounds.MinimumHealth(combat, combat.Enemies[0]);
                RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = new(LightAttackPressed: i % 14 == 0, HotbarSelect: -1) }, Tick, []);
                foreach (var remark in combat.Remarks)
                    if (heard.Add(remark.Text)) AssertFits(remark);
            }
        }
        Assert.True(heard.Count >= 10, string.Join(" / ", heard));
    }

    internal static void AssertFits(CombatRemark remark)
    {
        Assert.True(DialogueLayout.Wrap(remark.Text, DialogueLayout.RemarkChars).Count <= DialogueLayout.RemarkLines, remark.Text);
        Assert.DoesNotContain("\"", remark.Text, StringComparison.Ordinal);
        SceneCast.Get(remark.Who);
    }

    [Fact]
    public void WrappingKeepsEveryWordWhole()
    {
        const string text = "Remember: no rush on the case. Take as many days as you need.";
        var lines = DialogueLayout.Wrap(text, 20).Select(l => text.Substring(l.Start, l.Length)).ToList();
        Assert.Equal(text, string.Join(' ', lines));
        Assert.True(lines.All(l => l.Length <= 20));
        Assert.Equal([(0, 5), (5, 5), (10, 2)], DialogueLayout.Wrap("abcdefghijkl", 5));
        Assert.Equal([(0, 0)], DialogueLayout.Wrap("", 5));
    }

    private static IEnumerable<string> Everyone() =>
        typeof(SceneCast).GetFields().Where(f => f is { IsLiteral: true } && f.FieldType == typeof(string)).Select(f => (string)f.GetRawConstantValue()!)
            .Where(k => k is not ("stand" or "trunk"));

    private static GameState Talking(params string[] pages)
    {
        var state = RpgSimulation.CreateNewCampaign();
        Say(state, SceneCast.Lou, pages);
        return state;
    }

    private static void Say(GameState state, string who, params string[] pages) =>
        RpgSimulation.OpenDialogue(state, 0, who, who is SceneCast.You or SceneCast.Partner ? new("Sam", "New student", new CastLook(CastSheet.Act1, 0)) : SceneCast.Get(who), [.. pages]);
}
