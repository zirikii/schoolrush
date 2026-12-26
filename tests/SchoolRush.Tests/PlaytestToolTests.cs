using System.Diagnostics;
using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

/// <summary>The menu, the assists, scripted input, launch options and checkpoint files behind <c>--dev</c>.</summary>
public sealed class PlaytestToolTests
{
    private const float Dt = ScenePlayer.TickSeconds;

    private static GameState At(string code) => StoryRunner.JumpTo(Act1Sequences.Find(code)!.Value.Stop, new StoryChoices());

    private static Dictionary<int, RpgInputState> Idle(float _) => new() { [0] = new(HotbarSelect: -1) };

    private static PlaytestMenu NewMenu(Action<Act1Sequence, Act1Stop>? jump = null, Action<PlaytestCommand>? run = null) =>
        new(jump ?? ((_, _) => { }), run ?? (_ => { }), _ => "On");

    [Fact]
    public void EveryPageOfTheMenuFitsAndNothingOnItOverlaps()
    {
        foreach (var state in new[] { null, At("4.1.3"), At("6.2.2") })
        {
            var menu = NewMenu();
            foreach (var tab in Enum.GetValues<PlaytestTab>())
            {
                menu.Tab = tab;
                foreach (var chapter in Act1Sequences.Chapters.Select(c => c.Chapter).Append(StoryFlags.WorldChapter))
                {
                    (menu.Chapter, menu.StoryChapter) = (chapter, chapter);
                    CheckPage(menu.Build(state), $"{tab}, chapter {chapter}");
                }
            }
        }
    }

    private static void CheckPage(MenuPage page, string where)
    {
        var inside = PlaytestMenu.Window.Inset(10);
        var texts = page.Texts.Select(t => (t.Text, Area: new UiRect(t.X, t.Y, t.Text.Length * (t.Tone == MenuTextTone.Heading ? PlaytestMenu.HeadingChar : PlaytestMenu.BodyChar), t.Tone == MenuTextTone.Heading ? 20 : 15))).Where(t => t.Text.Length > 0);
        var things = page.Controls.Select(c => (Text: c.Name, c.Area)).Concat(texts).ToArray();
        foreach (var control in page.Controls)
            Assert.True(control.Label.Length * PlaytestMenu.BodyChar <= control.Area.W - 10, $"{where}: \"{control.Label}\" is too long for its button");
        for (var i = 0; i < things.Length; i++)
        {
            var (text, area) = things[i];
            Assert.True(area.X >= inside.X && area.Y >= inside.Y && area.Right <= inside.Right && area.Bottom <= inside.Bottom, $"{where}: \"{text}\" leaves the window");
            foreach (var other in things[(i + 1)..]) Assert.True(!area.Overlaps(other.Area), $"{where}: \"{text}\" is on top of \"{other.Text}\"");
        }
        Assert.Equal(page.Controls.Count, page.Controls.Select(c => c.Name).Distinct().Count());
    }

    [Fact]
    public void EveryStopHasAButtonThatJumpsThere()
    {
        var jumps = new List<string>();
        var menu = NewMenu(jump: (sequence, stop) => jumps.Add(sequence.CodeOf(stop)));
        foreach (var (chapter, _) in Act1Sequences.Chapters)
        {
            menu.Build(null).Named($"chapter:{chapter}")!.Click!();
            foreach (var control in menu.Build(null).Controls.Where(c => c.Name.StartsWith("jump:"))) control.Click!();
        }
        Assert.Equal(Act1Sequences.Stops.Select(s => s.Sequence.CodeOf(s.Stop)).ToArray(), jumps.ToArray());
    }

    [Fact]
    public void EveryToolHasAButtonAndNoTwoShareAKey()
    {
        var used = new List<PlaytestCommand>();
        var menu = NewMenu(run: used.Add);
        menu.Tab = PlaytestTab.Assists;
        foreach (var control in menu.Build(At("1.1.1")).Controls.Where(c => c.Name.StartsWith("tool:"))) control.Click!();
        Assert.Equal(Enum.GetValues<PlaytestCommand>().Where(c => c != PlaytestCommand.Menu).Order().ToArray(), used.Order().ToArray());

        var keys = PlaytestTools.All.Append(PlaytestTools.Menu).Where(t => t.Key != null).Select(t => t.Key!).ToArray();
        Assert.Equal(keys.Length, keys.Distinct().Count());
        Assert.True(!keys.Contains(GameSettings.ReservedKey) && !keys.Intersect(GameSettings.DefaultBindings().Values).Any());
    }

    [Fact]
    public void TheMenuOpensAtTheChapterBeingPlayed()
    {
        var menu = NewMenu();
        menu.OpenAt(At("5.2"));
        Assert.True(menu.Open);
        Assert.Equal("5", menu.Chapter);
    }

    [Fact]
    public void AQuestionRemembersOneAnswerAtATime()
    {
        var state = At("2.1");
        var group = StoryFlags.All.First(g => g.Flags.Any(f => f.Flag == "rocco_cookies"));
        group.Toggle(state, group.Flags[0]);
        group.Toggle(state, group.Flags[2]);
        Assert.Equal(1, group.Flags.Count(f => state.WorldFlags.Contains(f.Flag)));
        Assert.True(state.WorldFlags.Contains(group.Flags[2].Flag));
        group.Toggle(state, group.Flags[2]);
        Assert.Equal(0, group.Flags.Count(f => state.WorldFlags.Contains(f.Flag)));

        var clubs = StoryFlags.For(StoryFlags.WorldChapter).First(g => g.Flags.Any(f => f.Flag == "club_music_perk"));
        clubs.Toggle(state, clubs.Flags[0]);
        clubs.Toggle(state, clubs.Flags[1]);
        Assert.True(state.WorldFlags.Contains("club_music_perk") && state.WorldFlags.Contains("club_photo_perk"));
    }

    [Fact]
    public void EveryDialTurnsBothWaysAndTheGameStillRunsAndSaves()
    {
        foreach (var (_, dials) in StateDials.Groups.Concat(StateDials.CozyGroups).Concat(StateDials.RomanceGroups))
        {
            foreach (var dial in dials)
            {
                var state = At("3.2.1");
                state.LocalPlayer.Hp *= 0.5f;
                state.LocalPlayer.Stamina *= 0.5f;
                state.Suspicion = 40f;
                state.Garden.Plots[0].Crop = CropKind.SunBerry;
                foreach (var npc in state.Npcs) npc.FriendshipHearts = 2;
                foreach (var id in RomanceSystem.Candidates) RomanceSystem.SetHearts(state, 0, id, 2);
                dial.Turn(state, -1);
                var low = dial.Value(state);
                dial.Turn(state, 1);
                Assert.True(dial.Value(state) != low, $"{dial.Label} stays at {low}");
                for (var i = 0; i < 30; i++) dial.Turn(state, 1);
                for (var i = 0; i < 60; i++) dial.Turn(state, -1);
                RpgSimulation.Step(state, Idle(Dt), Dt, []);
                Assert.True(SaveSystem.Deserialize(SaveSystem.Serialize(state)) != null, dial.Label);
            }
        }
    }

    [Fact]
    public void TurningTheDayKeepsTheWeekdayAndWeekTrue()
    {
        var state = At("1.1.1");
        Assert.Equal((1, DayOfWeekId.Mon, 1), (state.Clock.DayNumber, state.Clock.DayOfWeek, state.Clock.Week));
        var day = StateDials.Groups[0].Dials.First(d => d.Label == "Day");
        var slept = At("1.1.1");
        for (var i = 0; i < 9; i++)
        {
            day.Turn(state, 1);
            slept.Clock.SleepToMorning();
            Assert.Equal((slept.Clock.DayNumber, slept.Clock.DayOfWeek, slept.Clock.Week), (state.Clock.DayNumber, state.Clock.DayOfWeek, state.Clock.Week));
        }
    }

    [Fact]
    public void GodModeKeepsYouStandingButTheFirstRoccoFightIsStillLost()
    {
        var assists = new PlaytestAssists { GodMode = true };
        var rooftop = At("4.1.3");
        for (var i = 0; i < 60 * 60; i++) assists.Step(rooftop, Idle, Dt, []);
        Assert.Equal(rooftop.LocalPlayer.MaxHp, rooftop.LocalPlayer.Hp);
        Assert.True(rooftop.Combat is { Active: true });

        var rocco = At("2.3.4");
        for (var i = 0; i < 60 * 90 && rocco.Combat is { Active: true }; i++) assists.Step(rocco, Idle, Dt, []);
        Assert.True(rocco.Combat is not { Active: true }, "the fight never ends");
        Assert.True(CaseBoard.IsCompleted(rocco.CaseBoard, MilestoneId.EarlyBullyBeatdown));
    }

    [Fact]
    public void SpeedChangesHowMuchTimePassesButNotHowItPasses()
    {
        var assists = new PlaytestAssists();
        var walked = new Dictionary<float, float>();
        for (var i = 0; i < 6; i++) assists.ChangeSpeed(-1);
        do
        {
            var state = At("1.1.1");
            var (x, y) = (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY);
            for (var frame = 0; frame < 12; frame++) assists.Step(state, _ => new() { [0] = new(Down: true, HotbarSelect: -1) }, Dt, []);
            walked[assists.Speed] = MathF.Abs(state.LocalPlayer.WorldX - x) + MathF.Abs(state.LocalPlayer.WorldY - y);
            assists.ChangeSpeed(1);
        } while (!walked.ContainsKey(assists.Speed));

        Assert.Equal(5, walked.Count);
        foreach (var (speed, distance) in walked)
            Assert.True(MathF.Abs(distance - walked[1f] * speed) < 0.05f * MathF.Max(1f, speed), $"x{speed} walks {distance:0.00}, normal speed walks {walked[1f]:0.00}");
        assists.ResetSpeed();
        Assert.Equal(1f, assists.Speed);
    }

    [Fact]
    public void TheClockCanBeHeld()
    {
        var state = At("1.1.1");
        var before = state.Clock.MinuteOfDay;
        var assists = new PlaytestAssists { FreezeClock = true };
        for (var i = 0; i < 300; i++) assists.Step(state, Idle, Dt, []);
        Assert.Equal(before, state.Clock.MinuteOfDay);
        assists.FreezeClock = false;
        for (var i = 0; i < 300; i++) assists.Step(state, Idle, Dt, []);
        Assert.True(state.Clock.MinuteOfDay > before);
    }

    [Fact]
    public void ThePhysicsViewShowsWhatTheSimulationGoesBy()
    {
        foreach (var (sequence, stop) in Act1Sequences.Stops)
        {
            var state = StoryRunner.JumpTo(stop, new StoryChoices());
            var zone = WillowCreekWorld.GetZone(state.LocalPlayer.Zone);
            var marks = PhysicsView.Marks(state);
            var boxes = marks.OfType<PhysicsMark.Box>().ToArray();
            var where = sequence.CodeOf(stop);
            foreach (var solid in ZoneCollision.GetColliders(zone, state)) Assert.True(boxes.Any(b => b.Layer == PhysicsLayer.Solid && b.Area == solid), where);
            foreach (var door in zone.Portals) Assert.True(boxes.Any(b => b.Layer == PhysicsLayer.Door && b.Area == door.TriggerRect), where);
            Assert.True(boxes.Any(b => b.Layer == PhysicsLayer.Feet && b.Area == WorldGeometry.FootBox(state.LocalPlayer.WorldX, state.LocalPlayer.WorldY)), where);
            for (var y = 0; y < zone.Height; y++)
                for (var x = 0; x < zone.Width; x++)
                    if (!ZoneCollision.IsWalkableTile(zone, x, y)) Assert.True(boxes.Any(b => b.Layer == PhysicsLayer.Solid && b.Area.Contains(x + 0.5f, y + 0.5f)), $"{where}: the wall at {x}, {y} is missing");
        }

        var fight = At("4.1.3");
        var warned = false;
        for (var i = 0; i < 60 * 20 && !warned; i++)
        {
            RpgSimulation.Step(fight, Idle(Dt), Dt, []);
            warned = PhysicsView.Marks(fight).OfType<PhysicsMark.Strike>().Any();
        }
        Assert.True(warned, "no attack was ever shown");
    }

    [Fact]
    public void ThePhysicsViewShowsWhoIsAtAPostAndWhatTheFairCanDo()
    {
        var state = At("8.2.4");
        var (fair, maze) = (state.Combat!.Fair!, state.Combat.FairMaze!);
        var marks = PhysicsView.Marks(state);
        foreach (var person in FairRounds.People(state, fair))
            Assert.True(marks.OfType<PhysicsMark.Box>().Any(b => b.Layer == PhysicsLayer.Feet && b.Area == WorldGeometry.FootBox(person.X, person.Y)), person.Key);
        var hazards = marks.OfType<PhysicsMark.Circle>().Where(c => c.Layer == PhysicsLayer.Strike).ToArray();
        Assert.Equal(maze.MarchingBands.Count + 2, hazards.Length);

        var viper = state.Combat.Enemies.First(e => e.IsBoss);
        var burst = hazards.MaxBy(c => c.Radius)!;
        for (var y = 3f; y < 15f; y += 0.7f)
        {
            (viper.WorldX, viper.WorldY) = (11f, y);
            Assert.Equal(SchoolFairMaze.CannonReaches(maze, viper), CombatSystem.Hypot(viper.WorldX - burst.X, WorldGeometry.FootY(y) - burst.Y) <= burst.Radius);
        }
    }

    [Fact]
    public void AScriptReadsBackAsItsSteps()
    {
        var steps = InputScript.Parse("# hello\n\nwait 1.5\r\npress F9\nhold D+LeftShift 2\nclick 800 400\npoint 10 20\nclick jump:2.3.2\nplay 20\nsay Rocco, at last\n");
        Assert.Equal(8, steps.Count);
        Assert.Equal(new ScriptStep.Wait(1.5f), steps[0]);
        Assert.Equal("F9", ((ScriptStep.Hold)steps[1]).Keys[0]);
        Assert.Equal(new[] { "D", "LeftShift" }, ((ScriptStep.Hold)steps[2]).Keys);
        Assert.Equal(new ScriptStep.PointAt(800, 400, true), steps[3]);
        Assert.Equal(new ScriptStep.PointAt(10, 20, false), steps[4]);
        Assert.Equal(new ScriptStep.ClickOn("jump:2.3.2"), steps[5]);
        Assert.Equal(new ScriptStep.AutoPlay(20f), steps[6]);
        Assert.Equal(new ScriptStep.Say("Rocco, at last"), steps[7]);
        Assert.Equal(new ScriptStep.ClickOn("more:Combat / Fitness"), InputScript.Parse("click more:Combat / Fitness")[0]);
        Assert.Equal(new ScriptStep.WalkTo(18f, 11.5f), InputScript.Parse("walk 18 11.5")[0]);
        foreach (var bad in new[] { "jump", "walk 4", "walk -2 5", "wait", "wait soon", "click 4000 20", "hold D" })
        {
            var message = "";
            try { InputScript.Parse("wait 1\n" + bad); }
            catch (FormatException e) { message = e.Message; }
            Assert.True(message.Contains("Line 2"), $"\"{bad}\" was let through");
        }
    }

    [Fact]
    public void LaunchOptionsKeepPlaytestsApartFromNormalPlay()
    {
        var normal = LaunchOptions.Parse(["--mute"]);
        Assert.True(!normal.Dev && !normal.IsPlaytest && normal.Problem == null);
        Assert.True(LaunchOptions.Parse(["--dev"]) is { Dev: true, IsPlaytest: true });
        Assert.True(LaunchOptions.Parse(["--save", "a.json"]) is { Dev: false, IsPlaytest: true, SavePath: "a.json" });
        Assert.True(LaunchOptions.Parse(["C:\\saves\\a.json"]) is { IsPlaytest: true, SavePath: "C:\\saves\\a.json" });
        Assert.True(LaunchOptions.Parse(["--jump", "2.3", "--answers", "3"]) is { Dev: true, Jump: "2.3", Answer: 2, Problem: null });
        Assert.True(LaunchOptions.Parse(["--self-check", "report"]) is { SelfCheckDir: "report", IsPlaytest: false, Problem: null });
        Assert.True(LaunchOptions.Parse(["--jump", "9.9"]) is { Jump: null, Problem: not null });
        Assert.True(LaunchOptions.Parse(["--save"]) is { Problem: not null });
        Assert.True(LaunchOptions.Parse(["--answers", "4"]) is { Problem: not null });
    }

    [Fact]
    public void CheckpointFilesCoverEveryStopOnEverySystem()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"checkpoints {Guid.NewGuid():N}");
        try
        {
            var saves = CheckpointSaves.Write(folder, new StoryChoices(1));
            Assert.Equal(Act1Sequences.Stops.Count(), saves.Count);
            var index = File.ReadAllText(Path.Combine(folder, "README.md"));
            foreach (var ((sequence, stop), path) in Act1Sequences.Stops.Zip(saves))
            {
                var name = Path.GetFileNameWithoutExtension(path);
                Assert.True(stop.IsHere(SaveSystem.Load(path)!), name);
                Assert.True(index.Contains(name), name);
                foreach (var launcher in new[] { $"windows/{name}.bat", $"ubuntu/{name}.sh", $"mac/{name}.command" })
                    Assert.True(File.ReadAllText(Path.Combine(folder, launcher)).Contains($"{name}.json"), launcher);
            }
            Assert.True(File.ReadAllText(Path.Combine(folder, "windows", "_open.bat")).Contains("\r\n"));
            Assert.True(!File.ReadAllText(Path.Combine(folder, "mac", "_open.sh")).Contains('\r'));
            if (OperatingSystem.IsWindows()) CheckWindowsLauncherFindsTheSource(folder, saves[0]);
            else CheckLauncherFindsTheGame(folder, saves[0]);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static void CheckWindowsLauncherFindsTheSource(string folder, string save)
    {
        var fakes = Directory.CreateDirectory(Path.Combine(folder, "fakes")).FullName;
        File.WriteAllText(Path.Combine(fakes, "dotnet.cmd"), "@echo %*\r\n");
        File.WriteAllText(Path.Combine(folder, "SchoolRush.sln"), "");
        var launcher = Path.Combine(folder, "windows", Path.GetFileNameWithoutExtension(save) + ".bat");
        var start = new ProcessStartInfo("cmd.exe", $"/d /c \"\"{launcher}\"\"") { RedirectStandardOutput = true, RedirectStandardInput = true };
        start.Environment.Remove("SCHOOLRUSH");
        start.Environment["PATH"] = fakes + ";" + Environment.GetEnvironmentVariable("PATH");
        using var run = Process.Start(start)!;
        run.StandardInput.Close();
        var said = run.StandardOutput.ReadToEnd();
        run.WaitForExit();
        Assert.True(said.Contains("-- --dev --save") && said.Contains(Path.GetFileName(save)), $"The Windows launcher said: {said}");
    }

    private static void CheckLauncherFindsTheGame(string folder, string save)
    {
        var game = Path.Combine(folder, "SchoolRush");
        File.WriteAllText(game, "#!/bin/sh\necho \"$1|$2|$3\"\n");
        File.SetUnixFileMode(game, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        foreach (var (system, extension) in new[] { ("ubuntu", ".sh"), ("mac", ".command") })
        {
            var start = new ProcessStartInfo(Path.Combine(folder, system, Path.GetFileNameWithoutExtension(save) + extension)) { RedirectStandardOutput = true };
            start.Environment.Remove("SCHOOLRUSH");
            using var run = Process.Start(start)!;
            var said = run.StandardOutput.ReadToEnd().Trim().Split('|');
            run.WaitForExit();
            Assert.Equal("--dev --save", $"{said[0]} {said[1]}");
            Assert.Equal(Path.GetFullPath(save), Path.GetFullPath(said[2]));
        }
    }
}
