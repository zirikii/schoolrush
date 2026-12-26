using System.Text.Json;
using System.Text.Json.Nodes;
using SchoolRush.Core;

namespace SchoolRush.Tests;

public sealed class StorySceneTests
{
    private const string LongestAlias = "Bartholomew-Jane";
    /// <summary>How much of the Chief's picture is see-through on each side.</summary>
    private const int ClearMargin = 4 * SceneLayout.ChiefScale;
    private static readonly RpgInputState Idle = new(HotbarSelect: -1);

    [Fact]
    public void TheOpeningPlaysFromCivicDayToMondayMorning()
    {
        var state = Opening();
        var player = new ScenePlayer(state);
        Assert.True(player.PlayUntil(s => s.Scene == null), $"stuck in {state.Scene?.Id} at beat {state.Scene?.Beat}");

        Assert.Equal(ZoneId.DormRoom, state.LocalPlayer.Zone);
        Assert.Equal(1, state.Clock.DayNumber);
        Assert.Equal("07:00", state.Clock.FormatTime());
        Assert.Contains(SceneDirector.OpeningDoneFlag, state.WorldFlags);
        Assert.Empty(state.ActiveDialogueByPlayer);
        Assert.Equal(0f, state.Suspicion);
        var dorm = WillowCreekWorld.GetZone(ZoneId.DormRoom);
        Assert.False(ZoneCollision.FeetBlocked(dorm, state.LocalPlayer.WorldX, state.LocalPlayer.WorldY, ZoneCollision.GetColliders(dorm, state)));
    }

    [Fact]
    public void CivicDayOpensWithAFilmThatTakesItsTime()
    {
        const float secondsPerWord = 1f / 3.3f;
        var state = Opening();
        var told = new List<string>();
        var (east, west) = (0f, 100f);
        var player = new ScenePlayer(state);
        Assert.True(player.PlayUntil(s =>
        {
            Assert.True(s.Scene!.Find(SceneCast.Stand) != null || s.Scene.Beat == 0, "The badge should still be on its stand");
            if (s.Scene.Narration is { } text && !told.Contains(text)) told.Add(text);
            if (s.Scene.Camera is { } at)
            {
                (east, west) = (Math.Max(east, at.X), Math.Min(west, at.X));
                Assert.Equal(Math.Max(at.X * WorldGeometry.Tile, Constants.LogicalWidth * 0.5f), WorldCamera.Target(s).X + Constants.LogicalWidth * 0.5f, 0.01f);
            }
            return player.Lines.Count > 0;
        }));

        Assert.True(player.Seconds is > 25f and < 45f, $"The film lasts {player.Seconds:0.0} seconds");
        Assert.True(east - west > 40f, $"It shows {east - west:0} tiles of the fair");
        foreach (var part in new[] { "Willow Creek", "Mayor's Star Badge", "phoned the station", "Undercover" })
            Assert.Contains(told, t => t.Contains(part, StringComparison.Ordinal));
        Assert.True(state.Scene!.Camera == null, "The players should have the picture back before anyone talks to them");
        Assert.True(player.PlayUntil(s => s.Scene!.Goal != null));
        var reading = player.Lines.Sum(l => l.CurrentText.Split(' ').Length) * secondsPerWord;
        Assert.True(player.Seconds + reading < 60f, $"The controls come after {player.Seconds + reading:0.0} seconds");
    }

    [Fact]
    public void TheNarrationCanBeReadInTheTimeItIsUp()
    {
        const float wordsPerSecond = 4f;
        foreach (var line in Enum.GetValues<SceneId>().SelectMany(id => SceneLibrary.Get(id).Beats).OfType<Narrate>())
        {
            Assert.True(line.Text.Split(' ').Length / wordsPerSecond < line.Seconds, line.Text);
            Assert.True(SceneLayout.NarrationLines(line.Text) is { Count: <= 2 } lines && lines.All(l => l.Length <= SceneLayout.NarrationChars), line.Text);
        }
        Assert.True(SceneLayout.NarrationChars * DialogueLayout.TextAdvance <= HudLayout.DesignWidth - 2 * HudLayout.SafeInset);
        Assert.True(2 * SceneLayout.NarrationStep <= SceneLayout.FilmBar(top: false).H - 32);
    }

    [Fact]
    public void SomeoneInAHurryCanPressThroughTheFilm()
    {
        var state = Opening();
        var seconds = 0f;
        while (RpgSimulation.GetDialogue(state, 0) == null && seconds < 60f)
        {
            Step(state, Idle with { InteractPressed = (int)(seconds * 60f) % 12 == 0 });
            seconds += ScenePlayer.TickSeconds;
        }
        Assert.True(seconds < 12f, $"{seconds:0.0} seconds");
        Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null));
    }

    [Fact]
    public void NobodyKnowsWhoIsInTheDogUntilTheHeadComesOffAtTheStation()
    {
        foreach (var mode in new[] { MultiplayerMode.Solo, MultiplayerMode.Host })
        {
            var state = Opening(mode);
            var player = new ScenePlayer(state);
            Assert.True(player.PlayUntil(s =>
            {
                if (s.Scene is { Beat: > 0 } scene)
                {
                    Assert.Equal(SceneCostume.Mascot, scene.Costume);
                    Assert.Equal("Dog Mascot", SceneCast.NameOf(s, s.GetPlayer(0)));
                    if (mode == MultiplayerMode.Host) Assert.Equal("Dog Mascot 2", SceneCast.NameOf(s, s.GetPlayer(1)));
                }
                return SchoolLifeSystems.HasActiveSession(s, 0);
            }), $"stuck in {state.Scene?.Id} at beat {state.Scene?.Beat}");

            Assert.Equal((SceneId.StudentId, ZoneId.PoliceStation, SceneBackdrop.World), (state.Scene!.Id, state.LocalPlayer.Zone, state.Scene.Backdrop));
            Assert.Contains(player.Lines, l => l.Speaker == "Dog Mascot" && l.Look == SceneCast.Mascot && l.CurrentText.Contains("out of the nose", StringComparison.Ordinal));
            Assert.DoesNotContain(player.Lines, l => l.Speaker is "Sam" or "Jules" || l.CurrentText.Contains("Sam", StringComparison.Ordinal) || l.CurrentText.Contains("Jules", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void TheCustomizerIsWhatIsUnderTheMask()
    {
        var state = Opening(MultiplayerMode.Host);
        var player = new ScenePlayer(state);
        Assert.True(player.PlayUntil(s => SchoolLifeSystems.HasActiveSession(s, 0)));

        var look = PlayerAppearance.DefaultFor(1);
        CharacterCustomization.Apply(state, 0, new AppearanceRequest { Action = AppearanceAction.Confirm, Look = look, Alias = "Robin Vale" });
        Step(state, Idle);
        Assert.Equal(SceneCostume.Mascot, state.Scene!.Costume);
        Assert.True(SceneDirector.WaitsForAnotherForm(state));
        Assert.Equal("Dog Mascot", SceneCast.NameOf(state, state.LocalPlayer));

        FillInTheForm(state, 1);
        Step(state, Idle);
        Assert.Equal(SceneCostume.None, state.Scene!.Costume);
        Assert.Equal(("Robin Vale", look), (SceneCast.NameOf(state, state.LocalPlayer), state.LocalPlayer.Appearance));
        Assert.Equal("Jules", SceneCast.NameOf(state, state.GetPlayer(1)));

        var before = player.Lines.Count;
        Assert.True(player.PlayUntil(s => s.Scene!.Id != SceneId.StudentId));
        var said = player.Lines.Skip(before).ToList();
        Assert.Contains(said, l => l.Speaker == "Robin Vale" && l.Look == new CastLook(CastSheet.Act1, 0));
        Assert.DoesNotContain(said, l => l.Speaker.StartsWith("Dog Mascot", StringComparison.Ordinal));
    }

    [Fact]
    public void ScenesThatFollowEachOtherNeverFlashTheLastPlaceInBetween()
    {
        var state = Opening();
        var player = new ScenePlayer(state);
        Assert.True(player.PlayUntil(s =>
        {
            if (s.Scene is { Beat: 0, Id: SceneId.CivicDay or SceneId.StudentId or SceneId.TheGate } scene) Assert.Equal(1f, scene.Shade);
            return s.Scene is not { Id: SceneId.CivicDay or SceneId.StudentId or SceneId.TheGate };
        }));
        Assert.True((state.Scene?.Shade ?? 0f) == 0f);
    }

    [Fact]
    public void EveryAnswerIsRememberedAndChangesWhatIsSaidNext()
    {
        foreach (var (id, mode) in Enum.GetValues<SceneId>().SelectMany(id => new[] { (id, MultiplayerMode.Solo), (id, MultiplayerMode.Host) }))
        {
            var heard = Enumerable.Range(0, 3).Select(pick =>
            {
                var state = ReadyFor(id, mode);
                var player = new ScenePlayer(state) { Pick = _ => pick };
                Assert.True(player.PlayUntil(s =>
                {
                    if (s.Scene?.Id != id) return true;
                    Assert.True((s.ToastMessage?.Length ?? 0) <= SceneLayout.ToastChars, $"{s.ToastMessage}");
                    return false;
                }), $"{id}, answer {pick}: stuck at beat {state.Scene?.Beat}");
                foreach (var question in SceneLibrary.Get(id).Beats.OfType<Choose>().Where(q => player.Lines.Any(l => l.Choices.Count > 0 && l.Choices[0] == q.Options[0].Text)))
                    Assert.Equal([question.Options[Math.Min(pick, question.Options.Length - 1)].Flag], question.Options.Select(o => o.Flag).Where(state.WorldFlags.Contains));
                return string.Join("\n", player.Lines.Select(l => l.CurrentText));
            }).Distinct().Count();
            Assert.Equal(SceneLibrary.Get(id).Beats.Any(b => b is Choose) ? 3 : 1, heard);
        }
    }

    [Fact]
    public void TheChiefHasHeardWhatTheMascotDid()
    {
        foreach (var (pick, remark) in new[] { (0, "video of the dance"), (1, "you saluted"), (2, "the word \"woof\"") })
        {
            var state = Opening();
            var player = new ScenePlayer(state) { Pick = _ => pick };
            Assert.True(player.PlayUntil(s => s.Scene!.Id == SceneId.TheGate));
            var said = player.Lines.Where(l => l.Speaker == "Chief Vance").Select(l => l.CurrentText).ToList();
            Assert.Equal(1, said.Count(t => t.Contains(remark, StringComparison.Ordinal)));
            Assert.Equal(1, said.Count(t => t.Contains("dance", StringComparison.Ordinal) || t.Contains("saluted", StringComparison.Ordinal) || t.Contains("woof", StringComparison.Ordinal)));
        }
    }

    [Fact]
    public void EachChoiceHasItsOwnFlag()
    {
        var flags = Enum.GetValues<SceneId>().SelectMany(id => SceneLibrary.Get(id).Beats).OfType<Choose>().SelectMany(c => c.Options).Select(o => o.Flag).ToList();
        Assert.Equal(flags.Count, flags.Distinct().Count());
    }

    [Fact]
    public void HoldingTheTalkKeyDownNeitherSkipsLinesNorPicksAnAnswerAtOnce()
    {
        var state = Opening();
        new ScenePlayer(state).PlayUntil(s => RpgSimulation.GetDialogue(s, 0)?.Choices.Count > 0);
        var beat = state.Scene!.Beat;
        for (var t = 0f; t < SceneDirector.MinimumChoiceSeconds - 0.05f; t += ScenePlayer.TickSeconds) Step(state, new RpgInputState(InteractPressed: true));
        Assert.Equal(beat, state.Scene.Beat);
    }

    [Fact]
    public void TheChoiceCursorMovesOneAnswerPerPressAndWrapsAround()
    {
        var state = Opening();
        new ScenePlayer(state).PlayUntil(s => RpgSimulation.GetDialogue(s, 0)?.Choices.Count > 0);
        var line = RpgSimulation.GetDialogue(state, 0)!;
        var visited = new List<int>();
        for (var i = 0; i < 3; i++)
        {
            for (var held = 0; held < 10; held++) Step(state, Idle with { Down = true });
            visited.Add(line.ChoiceIndex);
            Step(state, Idle);
        }
        Step(state, Idle with { Up = true });
        visited.Add(line.ChoiceIndex);
        Assert.Equal([1, 2, 0, 2], visited);
    }

    [Fact]
    public void SkippingStopsForEveryQuestionAndTheIdFormAndLeavesTheSameWorldBehind()
    {
        var played = Opening();
        Assert.True(new ScenePlayer(played).PlayUntil(s => s.Scene == null));

        var skipped = Opening();
        var stops = 0;
        while (skipped.Scene != null)
        {
            Step(skipped, Idle with { SkipPressed = true });
            if (skipped.Scene is not { Beat: > 0 }) continue;
            stops++;
            if (SchoolLifeSystems.HasActiveSession(skipped, 0))
            {
                FillInTheForm(skipped, 0);
                Step(skipped, Idle);
            }
            else
            {
                Assert.True(RpgSimulation.GetDialogue(skipped, 0)!.Choices.Count > 0);
                for (var t = 0f; t < SceneDirector.MinimumChoiceSeconds; t += ScenePlayer.TickSeconds) Step(skipped, Idle);
                Step(skipped, new RpgInputState(HotbarSelect: 0));
            }
        }
        Assert.Equal(5, stops);
        Assert.True(played.WorldFlags.SetEquals(skipped.WorldFlags));
        Assert.Equal((played.LocalPlayer.Zone, played.LocalPlayer.WorldX, played.LocalPlayer.WorldY), (skipped.LocalPlayer.Zone, skipped.LocalPlayer.WorldX, skipped.LocalPlayer.WorldY));
    }

    [Fact]
    public void TheNameOnTheIdFormIsTheNameEveryoneUses()
    {
        var state = Opening();
        var player = new ScenePlayer(state);
        Assert.True(player.PlayUntil(s => SchoolLifeSystems.HasActiveSession(s, 0)));
        CharacterCustomization.Apply(state, 0, new AppearanceRequest { Action = AppearanceAction.Confirm, Look = state.LocalPlayer.Appearance, Alias = "Robin Vale" });
        Assert.True(player.PlayUntil(s => s.Scene == null));

        var after = player.Lines.Select(l => $"{l.Speaker}: {l.CurrentText} {string.Join(" / ", l.Choices)}").ToList();
        Assert.Contains(after, l => l.StartsWith("Chief Vance: \"Robin Vale.\"", StringComparison.Ordinal));
        Assert.Contains(after, l => l.Contains("And you are", StringComparison.Ordinal) && l.Contains("Robin, reporting for", StringComparison.Ordinal));
        Assert.DoesNotContain(after, l => l.Contains('{') || l.Contains('}'));
    }

    [Fact]
    public void LousBriefingScaresOnceAndCalmsDownAgain()
    {
        var state = ReadyFor(SceneId.PelicanBriefing);
        var player = new ScenePlayer(state);
        var highest = 0f;
        Assert.True(player.PlayUntil(s =>
        {
            highest = Math.Max(highest, s.Suspicion);
            return s.Scene == null;
        }));
        Assert.True(highest is >= 15f and < SceneStage.SafeSuspicion, $"{highest}");
        Assert.Equal(0f, state.Suspicion);
        Assert.Equal(1, player.Events.Count(e => e == SimSoundEvent.QuizCorrect));
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.HandlerBriefing));
        Assert.True(CaseBoard.HasClue(state.CaseBoard, "badge_stolen"));
    }

    [Fact]
    public void FidgetingInFrontOfATeacherCanNeverBlowTheCover()
    {
        var state = ReadyFor(SceneId.PelicanBriefing);
        Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene!.GoalProgress != null));
        for (var i = 0; i < 60 * 60; i++) Step(state, new RpgInputState(Left: i % 90 < 10));
        Assert.True(state.Suspicion is > 25f and <= SceneStage.SafeSuspicion, $"{state.Suspicion}");
        Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null));
    }

    [Fact]
    public void TheClockAndThePatrolsWaitForAScene()
    {
        var state = ReadyFor(SceneId.PelicanBriefing);
        var before = (state.Clock.DayNumber, state.Clock.MinuteOfDay);
        Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null));
        Assert.Equal(before, (state.Clock.DayNumber, state.Clock.MinuteOfDay));
    }

    [Fact]
    public void OnlyTheSneakyScenesPlayTheSneakingTrack()
    {
        foreach (var id in Enum.GetValues<SceneId>())
        {
            var state = ReadyFor(id);
            Step(state, Idle);
            Assert.Equal(id, state.Scene!.Id);
            Assert.Equal(id is SceneId.PelicanBriefing or SceneId.AfterCurfew or SceneId.PinTheSuspect or SceneId.InsideTheShed || StoryPlan.Leads.Any(l => l.Scene == id) ? MusicTrack.StealthInvestigation : MusicTrack.ClassroomStudy, MusicSelector.Select(state));
        }
    }

    [Fact]
    public void TheSchoolTrackComesBackAfterTheBriefing()
    {
        var state = ReadyFor(SceneId.PelicanBriefing);
        Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null));
        Assert.Equal(MusicTrack.ClassroomStudy, MusicSelector.Select(state));
    }

    [Fact]
    public void InCoopBothPlayersSeeTheSceneAndOnlyTheLeaderTurnsThePages()
    {
        var state = Opening(MultiplayerMode.Host);
        Assert.True(new ScenePlayer(state).PlayUntil(s => RpgSimulation.GetDialogue(s, 0) != null));
        var line = RpgSimulation.GetDialogue(state, 0)!;
        Assert.True(ReferenceEquals(line, RpgSimulation.GetDialogue(state, 1)));
        for (var i = 0; i < 60; i++) Step(state, Idle, new RpgInputState(InteractPressed: true, SkipPressed: true));
        Assert.True(ReferenceEquals(line, RpgSimulation.GetDialogue(state, 1)));

        var player = new ScenePlayer(state) { Follower = new RpgInputState(Right: true, Sprint: true) };
        Assert.True(player.PlayUntil(s => s.Scene == null), $"stuck in {state.Scene?.Id} at beat {state.Scene?.Beat}");
        Assert.Contains(player.Lines, l => l.Speaker == "Dog Mascot 2" && l.CurrentText.Contains("tripped over YOU", StringComparison.Ordinal));
        Assert.True(state.Players.All(p => p.Zone == ZoneId.DormRoom));
    }

    [Fact]
    public void WhoeverTalksToLouLeadsTheBriefingAndTheOtherIsBroughtAlong()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Host, "Sam", "Jules");
        CaseBoard.CompleteMilestone(state, MilestoneId.TransferArrival, 0);
        StandBy(state, NpcId.UncleLou, playerId: 1);
        RpgSimulation.Interact(state, 1, []);
        Assert.Equal(1, state.Scene!.LeaderId);
        Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene == null));
        Assert.Equal(ZoneId.ClassroomsHallway, state.GetPlayer(0).Zone);
    }

    [Fact]
    public void TheIdFormWaitsForBothPlayers()
    {
        var state = Opening(MultiplayerMode.Host);
        Assert.True(new ScenePlayer(state).PlayUntil(s => SchoolLifeSystems.HasActiveSession(s, 0)));
        Assert.True(SchoolLifeSystems.HasActiveSession(state, 1));
        var beat = state.Scene!.Beat;
        FillInTheForm(state, 0);
        for (var i = 0; i < 60; i++) Step(state, Idle);
        Assert.Equal(beat, state.Scene.Beat);
        FillInTheForm(state, 1);
        Step(state, Idle);
        Assert.True(state.Scene.Beat > beat);
    }

    [Fact]
    public void ASceneGoesOnWhenThePartnerDropsOut()
    {
        var state = Opening(MultiplayerMode.Host);
        Assert.True(new ScenePlayer(state).PlayUntil(s => SchoolLifeSystems.HasActiveSession(s, 1)));
        FillInTheForm(state, 0);
        state.Scene!.LeaderId = 1;
        var beat = state.Scene.Beat;
        SceneDirector.PartnerLeft(state);
        Step(state, Idle);
        Assert.Equal(0, state.Scene.LeaderId);
        Assert.True(state.Scene.Beat > beat);
    }

    [Fact]
    public void AGuestSeesTheSameStageThroughSnapshots()
    {
        var host = Opening(MultiplayerMode.Host);
        var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");
        var player = new ScenePlayer(host);
        while (host.Scene != null)
        {
            for (var i = 0; i < 30 && host.Scene != null; i++) player.Tick();
            var json = Protocol.Encode(new NetMessage { Type = "state_snapshot", Snapshot = RpgSnapshot.Pack(host) });
            Protocol.Decode(json)!.Snapshot!.ApplyToGuest(guest);
            Assert.Equal(JsonSerializer.Serialize(host.Scene), JsonSerializer.Serialize(guest.Scene));
            Assert.Equal(RpgSimulation.GetDialogue(host, 1)?.CurrentText ?? "", RpgSimulation.GetDialogue(guest, 1)?.CurrentText ?? "");
            Assert.Equal(RpgSimulation.GetDialogue(host, 1)?.Look, RpgSimulation.GetDialogue(guest, 1)?.Look);
        }
    }

    [Fact]
    public void ASaveMadeMidSceneStartsThatSceneAgain()
    {
        var state = Opening();
        Assert.True(new ScenePlayer(state).PlayUntil(s => s.Scene is { Id: SceneId.TheGate, Beat: > 6 }));
        var loaded = SaveSystem.Deserialize(SaveSystem.Serialize(state))!;
        Assert.Equal((SceneId.TheGate, 0), (loaded.Scene!.Id, loaded.Scene.Beat));
        Assert.True(new ScenePlayer(loaded).PlayUntil(s => s.Scene == null));
        Assert.Equal(ZoneId.DormRoom, loaded.LocalPlayer.Zone);
    }

    [Fact]
    public void OlderSavesAndSettingsLoadWithoutAnOpening()
    {
        var json = JsonNode.Parse(SaveSystem.Serialize(RpgSimulation.CreateNewCampaign()))!.AsObject();
        Assert.True(json.Remove("scene"));
        var loaded = SaveSystem.Deserialize(json.ToJsonString())!;
        Assert.True(loaded.Scene == null);
        Assert.Equal(ZoneId.DormRoom, loaded.LocalPlayer.Zone);

        var settings = JsonNode.Parse(new GameSettings { SeenScenes = [SceneId.TheGate] }.ToJson())!.AsObject();
        Assert.Contains(SceneId.TheGate, GameSettings.FromJson(settings.ToJsonString()).SeenScenes);
        Assert.True(settings.Remove(settings.First(p => p.Key.Equals("SeenScenes", StringComparison.OrdinalIgnoreCase)).Key));
        Assert.Empty(GameSettings.FromJson(settings.ToJsonString()).SeenScenes);
    }

    [Fact]
    public void ViperIsVictorUntilHeIsFoundInTheShed()
    {
        var state = RpgSimulation.CreateNewCampaign();
        var viper = state.Npcs.First(n => n.Id == NpcId.ViperCrane);
        Assert.Equal("Victor Crane", SceneCast.KnownAs(state, viper).Name);
        Assert.DoesNotContain("Boss", SchoolLifeSystems.GetPerkLabel(state, NpcId.ViperCrane), StringComparison.Ordinal);

        SceneDirector.Start(state, SceneId.InsideTheShed, 0);
        Assert.True(new ScenePlayer(state).PlayScene(SceneId.InsideTheShed));
        Assert.Equal(viper.Name, SceneCast.KnownAs(state, viper).Name);
    }

    [Fact]
    public void EveryLineAndAnswerFitsItsBoxWithTheLongestAliases()
    {
        foreach (var beat in Enum.GetValues<SceneId>().SelectMany(id => SceneLibrary.Get(id).Beats))
        {
            if (beat is Say say) AssertFits(say.Text);
            if (beat is not Choose choose) continue;
            AssertFits(choose.Text);
            foreach (var option in choose.Options) Assert.True(Named(option.Text).Length <= DialogueLayout.ChoiceChars, option.Text);
        }
        foreach (var goal in Enum.GetValues<SceneId>().SelectMany(id => SceneLibrary.Get(id).Beats).Select(b => b switch { Explore e => e.Goal, TalkTo t => t.Goal, HoldStill h => h.Goal, Peek p => p.Goal, KeepTime k => k.Goal, Dodge d => d.Goal, Creep c => c.Goal, SlipPast s => s.Goal, _ => "" }))
            Assert.True(goal.Length * 8 <= SceneLayout.Goal(low: false).W - 40, goal);

        static void AssertFits(string text) => Assert.True(DialogueLayout.Wrap(Named(text), DialogueLayout.TextChars).Count <= DialogueLayout.TextLines, text);
        static string Named(string text) => text.Replace("{name}", LongestAlias).Replace("{partner}", LongestAlias).Replace("{first}", LongestAlias);
    }

    [Fact]
    public void NothingOnTheSceneHudCoversAnythingElse()
    {
        var canvas = new UiRect(0, 0, HudLayout.DesignWidth, HudLayout.DesignHeight).Inset(HudLayout.SafeInset);
        var talk = new UiRect(DialogueLayout.Panel.X, DialogueLayout.ClearAbove, DialogueLayout.Panel.W, DialogueLayout.Panel.Bottom - DialogueLayout.ClearAbove);
        var choices = Enumerable.Range(0, 3).Select(i => DialogueLayout.Choice(i, 3)).ToList();
        var toast = SceneLayout.Toast(SceneBackdrop.World);
        AssertApart(canvas, [talk, toast, .. choices]);
        AssertApart(canvas, [talk, SceneLayout.Suspicion, SceneLayout.SkipHint]);
        AssertApart(canvas, [talk, SceneLayout.Photo, toast, SceneLayout.SkipHint, .. choices]);
        AssertApart(canvas, [talk, SceneLayout.PhotoOnTheLeft, toast, SceneLayout.SkipHint, .. choices]);
        AssertApart(canvas, [talk, SceneLayout.GroupPhoto, SceneLayout.SkipHint]);
        AssertApart(canvas, [talk, SceneLayout.Caption(SceneBackdrop.World), toast, .. choices]);
        AssertApart(canvas, [SceneLayout.Goal(low: false), SceneLayout.Goal(low: true), SceneLayout.Rhythm, SceneLayout.Suspicion, SceneLayout.SkipHint, SceneLayout.Caption(SceneBackdrop.World), toast]);
        AssertApart(canvas, [SceneLayout.CallScreen, talk, SceneLayout.SkipHint]);
        AssertApart(canvas, [talk, SceneLayout.Caption(SceneBackdrop.CaseBoard), SceneLayout.BoardStar, SceneLayout.SkipHint, .. Enumerable.Range(0, 4).Select(SceneLayout.Suspect), .. choices]);
        AssertApart(SceneLayout.CallScreen, [SceneLayout.CallChief.Inset(ClearMargin), SceneLayout.CallSelf(0), SceneLayout.CallSelf(1), SceneLayout.Caption(SceneBackdrop.VideoCall)]);
        AssertApart(SceneLayout.CallScreen, [SceneLayout.CallChief.Inset(ClearMargin), SceneLayout.CallSelf(0), SceneLayout.CallSelf(1), SceneLayout.Toast(SceneBackdrop.VideoCall)]);
        AssertApart(canvas, [SceneLayout.CallChief.Inset(ClearMargin), SceneLayout.CallSelf(1), SceneLayout.Toast(SceneBackdrop.VideoCall), .. choices]);
    }

    private static void AssertApart(UiRect within, List<UiRect> cards)
    {
        for (var i = 0; i < cards.Count; i++)
        {
            var card = cards[i];
            Assert.True(card.X >= within.X && card.Y >= within.Y && card.Right <= within.Right && card.Bottom <= within.Bottom, $"{card} leaves {within}");
            for (var j = i + 1; j < cards.Count; j++) Assert.False(card.Overlaps(cards[j]), $"{card} covers {cards[j]}");
        }
    }

    private static void FillInTheForm(GameState state, int playerId) =>
        CharacterCustomization.Apply(state, playerId, new AppearanceRequest { Action = AppearanceAction.Confirm, Look = state.GetPlayer(playerId).Appearance, Alias = state.GetPlayer(playerId).Name });

    private static void Step(GameState state, RpgInputState input, RpgInputState partner = default) =>
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = input, [1] = partner }, ScenePlayer.TickSeconds, []);

    private static void StandBy(GameState state, NpcId id, int playerId = 0)
    {
        var npc = state.Npcs.First(n => n.Id == id);
        var player = state.GetPlayer(playerId);
        (player.Zone, player.WorldX, player.WorldY) = (npc.Zone, npc.WorldX, npc.WorldY + 0.8f);
    }

    /// <summary>A campaign with this scene about to start, reached the way a player would reach it.</summary>
    private static GameState ReadyFor(SceneId id, MultiplayerMode mode = MultiplayerMode.Solo)
    {
        var state = Opening(mode);
        if (id == SceneId.PelicanBriefing)
        {
            state.Scene = null;
            CaseBoard.CompleteMilestone(state, MilestoneId.TransferArrival, 0);
            StandBy(state, NpcId.UncleLou);
            RpgSimulation.Interact(state, 0, []);
        }
        else
        {
            if (StoryPlan.Leads.Any(l => l.Scene == id)) StandBy(state, StoryPlan.Leads.First(l => l.Scene == id).Friend);
            SceneDirector.Start(state, id, 0);
        }
        return state;
    }

    private static GameState Opening(MultiplayerMode mode = MultiplayerMode.Solo)
    {
        var state = RpgSimulation.CreateNewCampaign(mode, "Sam", "Jules");
        SceneDirector.StartOpening(state);
        return state;
    }
}
