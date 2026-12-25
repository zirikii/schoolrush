using System.Text.Json;
using SchoolRush.Core;

namespace SchoolRush.Tests;

/// <summary>Lanterns, a night on the roof, the fair, three rounds with Viper, and the goodbyes.</summary>
public sealed class TheFairTests
{
    private const float Tick = ScenePlayer.TickSeconds;
    private static readonly RpgInputState Idle = new();
    private static readonly NpcId[] Posted = [NpcId.Danny, NpcId.Nadia, NpcId.Tessa];
    private static readonly NpcId[] OnTheRoof = [NpcId.Danny, NpcId.Nadia, NpcId.Rocco, NpcId.Tessa];
    private static readonly SceneId[] FairScenes = [SceneId.SettingUp, SceneId.LanternNight, SceneId.FairOpens, SceneId.VipersShow, SceneId.Goodbyes];

    [Fact]
    public void TheArchLeadsToWhateverIsNext()
    {
        var state = At(SceneId.SettingUp);
        Assert.Equal((SceneId.SettingUp, NpcId.Nadia), (StoryPlan.FairScene(state), StoryPlan.Next(state).Who!.Value));
        UseTheArch(state);
        Play(state, SceneId.SettingUp);
        Play(state, SceneId.LanternNight);
        Assert.Equal((ZoneId.DormRoom, SceneId.FairOpens), (state.LocalPlayer.Zone, StoryPlan.FairScene(state)));
        Assert.True(StoryPlan.IsReady(state, MilestoneId.SchoolFairFinale), "going to bed on the roof night is the night's sleep");

        UseTheArch(state);
        Play(state, SceneId.FairOpens);
        Play(state, SceneId.VipersShow);
        Assert.True(state.Combat is { Active: true, EncounterId: CombatEncounterId.SchoolFairFinale, Fair.Round: 0 });

        Lose(state);
        Assert.True(state.Scene == null && StoryPlan.FairScene(state) == null);
        UseTheArch(state);
        Assert.True(state.Scene == null && state.Combat is { Active: true }, "nobody has to sit through the show twice");
        Win(state);
        Play(state, SceneId.Goodbyes);
        Assert.True(state.Act1Victory is { Showing: true });
        Assert.Contains("act1_complete", state.WorldFlags);
    }

    [Fact]
    public void NadiaWaitsAtTheArchUntilTheLanternsAreUp()
    {
        var state = At(SceneId.SettingUp);
        for (var hour = 7; hour < 24; hour++)
        {
            state.Clock.MinuteOfDay = hour * 60;
            RpgSimulation.RefreshNpcSchedules(state);
            Assert.Equal(ZoneId.Courtyard, state.Npcs.First(n => n.Id == NpcId.Nadia).Zone);
        }
        for (var day = 0; day < 5; day++) RpgSimulation.Sleep(state, 0, []);
        Assert.True(StoryPlan.SettingUpIsDue(state) && !StoryPlan.IsReady(state, MilestoneId.SchoolFairFinale));
    }

    [Fact]
    public void EveryoneCanBeSentAnywhereAndHasRoomToStand()
    {
        var zone = WillowCreekWorld.GetZone(ZoneId.SchoolFairMaze);
        foreach (var danny in Enum.GetValues<FairPost>())
            foreach (var nadia in Enum.GetValues<FairPost>())
                foreach (var tessa in Enum.GetValues<FairPost>())
                {
                    var state = At(SceneId.VipersShow);
                    Send(state, danny, nadia, tessa);
                    CombatSystem.StartEncounter(state, CombatEncounterId.SchoolFairFinale, 0);
                    var fair = state.Combat!.Fair!;
                    Assert.Equal(new[] { danny, nadia, tessa }, fair.Helpers.Select(h => h.Post).ToArray());
                    Assert.True(fair.Helpers.All(h => h.Strength is >= 1 and <= 4));
                    var people = FairRounds.People(state, fair).ToList();
                    var colliders = ZoneCollision.GetColliders(zone, state);
                    foreach (var person in people)
                    {
                        Assert.False(ZoneCollision.FeetBlocked(zone, person.X, person.Y, colliders), $"{person}");
                        Assert.True(people.All(o => o == person || CombatSystem.Hypot(o.X - person.X, o.Y - person.Y) > 0.9f), $"{person}");
                    }
                }
    }

    [Fact]
    public void ThePostsAreAskedForByNameAndEveryoneWalksToTheirs()
    {
        for (var pick = 0; pick < 3; pick++)
        {
            var (state, answer) = (At(SceneId.SettingUp), pick);
            SceneDirector.Start(state, SceneId.SettingUp, 0);
            var last = new Dictionary<string, (float X, float Y)>();
            Assert.True(new ScenePlayer(state) { Pick = _ => answer }.PlayUntil(s =>
            {
                if (s.Scene?.Id != SceneId.SettingUp) return true;
                foreach (var actor in s.Scene.Actors) last[actor.Key] = (actor.X, actor.Y);
                return false;
            }));
            foreach (var friend in Posted)
            {
                Assert.Equal((FairPost)pick, FairRounds.PostOf(state, friend));
                var (at, spot) = (last[FairRounds.KeyOf(friend)], FairRounds.SpotOf(state, friend));
                Assert.True(CombatSystem.Hypot(at.X - spot.X, at.Y - spot.Y) < 0.2f, $"{friend} stopped at {at} on the way to {spot}");
            }
            Assert.True(LanternStrings.HungFlags.Append(LanternStrings.LitFlag).All(state.WorldFlags.Contains));
        }
    }

    [Fact]
    public void TheLanternsGoUpOneStringAtATimeAndStayUp()
    {
        var state = At(SceneId.SettingUp);
        Assert.Equal(0, LanternStrings.For(ZoneId.SchoolFairMaze, state).Count());
        var counts = new List<int>();
        SceneDirector.Start(state, SceneId.SettingUp, 0);
        Assert.True(new ScenePlayer(state).PlayUntil(s =>
        {
            if (s.Scene?.Id != SceneId.SettingUp) return true;
            var up = LanternStrings.For(ZoneId.SchoolFairMaze, s).ToList();
            if (counts.Count == 0 || counts[^1] != up.Count) counts.Add(up.Count);
            Assert.True(up.All(l => l.Lit == s.WorldFlags.Contains(LanternStrings.LitFlag)));
            return false;
        }));
        Assert.Equal(4, counts.Count);
        Assert.True(counts.SequenceEqual(counts.Order()) && counts[0] == 0);
        Play(state, SceneId.LanternNight);
        foreach (var zone in new[] { ZoneId.SchoolFairMaze, ZoneId.Rooftop })
            foreach (var line in LanternStrings.For(zone, state))
            {
                Assert.True(line.Lit);
                Assert.Equal(line.Lanterns, line.Hanging().Count());
                var (width, height) = (WillowCreekWorld.GetZone(zone).Width, WillowCreekWorld.GetZone(zone).Height);
                Assert.True(line.Hanging().All(p => p.X > 0f && p.X < width && p.Y > 0f && p.Y < height), $"{line}");
            }
    }

    [Fact]
    public void WhoeverIsPickedOnTheRoofIsCloserAndRemembersIt()
    {
        var talks = new HashSet<string>();
        for (var pick = 0; pick < 4; pick++)
        {
            var (state, answer) = (At(SceneId.LanternNight), pick);
            var before = state.Npcs.ToDictionary(n => n.Id, n => n.FriendshipPoints);
            var lines = Play(state, SceneId.LanternNight, answer).Lines;
            var friend = OnTheRoof[pick];
            Assert.Equal(friend, FairRounds.CompanionOf(state));
            Assert.True(talks.Add(string.Join('|', lines.Select(l => l.CurrentText))));
            var gained = state.Npcs.ToDictionary(n => n.Id, n => n.FriendshipPoints - before[n.Id]);
            Assert.True(OnTheRoof.All(f => f == friend || gained[f] < gained[friend]), $"{friend} gained {gained[friend]}");
            Assert.Equal(1, lines.Count(l => l.CurrentText.Contains("And it isn't raining", StringComparison.Ordinal)));

            state = At(SceneId.Goodbyes, companion: friend);
            var goodbyes = Play(state, SceneId.Goodbyes).Lines;
            foreach (var (who, says) in new[] { (NpcId.Danny, "the one from the roof"), (NpcId.Nadia, "For twelve minutes"), (NpcId.Rocco, "got a brother"), (NpcId.Tessa, "having a bell") })
                Assert.Equal(who == friend, goodbyes.Any(l => l.CurrentText.Contains(says, StringComparison.Ordinal)));
        }
    }

    [Fact]
    public void RoccosHaikuHasNineteenSyllables()
    {
        // Counted by hand, because no rule for English gets "raining" right.
        var syllables = new Dictionary<string, int> { ["raining"] = 2, ["many"] = 2, ["isn't"] = 2, ["there"] = 1, ["one"] = 1 };
        var state = At(SceneId.LanternNight);
        var haiku = Play(state, SceneId.LanternNight).Lines.Select(l => l.CurrentText).Single(t => t.Contains("one big cloud", StringComparison.Ordinal));
        var count = haiku.ToLowerInvariant().Split([' ', '/', '.', '"'], StringSplitOptions.RemoveEmptyEntries).Sum(w => syllables.GetValueOrDefault(w, 1));
        Assert.Equal(19, count);
    }

    [Fact]
    public void OldChoicesComeBackOnTheRoofAndAtTheGate()
    {
        foreach (var (flag, scene, says) in new[]
        {
            ("haiku_clap", SceneId.LanternNight, "You clapped last time"), ("haiku_slip", SceneId.LanternNight, "never said a word"), ("haiku_photo", SceneId.LanternNight, "I ASKED him"),
            ("tea_drunk", SceneId.LanternNight, "better batch"), ("tea_sniffed", SceneId.LanternNight, "safe to swallow"), ("tea_refused", SceneId.LanternNight, "offer stands"),
            ("haiku_clap", SceneId.Goodbyes, "Thanks for clapping"), ("haiku_slip", SceneId.Goodbyes, "giving me the paper back"), ("haiku_photo", SceneId.Goodbyes, "the bad spelling"),
            (SceneLibrary.MercerTruthFlag, SceneId.SettingUp, "supervised gate"), (SceneLibrary.MercerTruthFlag, SceneId.VipersShow, "eleven essays"), (SceneLibrary.MercerTruthFlag, SceneId.Goodbyes, "It is in pen"),
            (SceneLibrary.SuspectTessaFlag, SceneId.Goodbyes, "You thought it was me")
        })
            foreach (var chosen in new[] { true, false })
            {
                var state = At(scene);
                if (chosen) state.WorldFlags.Add(flag);
                Assert.Equal(chosen ? 1 : 0, Play(state, scene).Lines.Count(l => l.CurrentText.Contains(says, StringComparison.Ordinal)));
            }
    }

    [Fact]
    public void LouGoesInTheTankAndPipSaysWhereViperIs()
    {
        var state = At(SceneId.FairOpens);
        SceneDirector.Start(state, SceneId.FairOpens, 0);
        var splashed = false;
        var player = new ScenePlayer(state);
        Assert.True(player.PlayUntil(s =>
        {
            splashed |= s.Scene?.Effects.Any(e => e.Kind == SceneEffectKind.Splash) == true;
            return s.Scene?.Id != SceneId.FairOpens;
        }));
        Assert.True(splashed);
        Assert.Equal("...underwater.", player.Lines.SkipWhile(l => !l.CurrentText.Contains("UNDERCOVER--", StringComparison.Ordinal)).ElementAt(1).CurrentText);
        Assert.True(player.Lines.Any(l => l.CurrentText.Contains("gold star in his pocket", StringComparison.Ordinal)));
        Assert.True(new[] { SceneCast.Rocco, SceneCast.Nadia, SceneCast.Tessa }.All(k => player.Lines.Any(l => l.Speaker == state.Scene!.Find(k)?.Name)) || state.Scene?.Id == SceneId.VipersShow);
    }

    [Fact]
    public void ChalkRoundTakesTheLightOrTheTank()
    {
        var (state, combat, fair, viper) = Fight(FairPost.Lights);
        Assert.True(FairRounds.IsGuarded(fair, viper));
        Assert.Equal(0.3f, FairRounds.Weigh(combat, viper).Scale);
        for (var i = 0; i < 60 * 6 && FairRounds.IsGuarded(fair, viper); i++) Wait(state);
        Assert.Equal((1f, true), FairRounds.Weigh(combat, viper));

        (state, combat, fair, viper) = Fight(FairPost.Lights, everyoneAt: FairPost.Cannon);
        for (var i = 0; i < 60 * 12; i++) Wait(state);
        Assert.True(FairRounds.IsGuarded(fair, viper), "nobody is on the lights");
        (viper.WorldX, viper.WorldY) = (combat.FairMaze!.DunkTankX, combat.FairMaze.DunkTankY + 1f);
        combat.FairMaze.DunkTankCooldown = 0f;
        SchoolFairMaze.TriggerDunkTank(state, combat, []);
        Assert.False(FairRounds.IsGuarded(fair, viper));
    }

    [Fact]
    public void ReflectionsPopAndCannotHurtAnyone()
    {
        var (state, combat, fair, viper) = Fight(FairPost.Mirrors, everyoneAt: FairPost.Cannon);
        var decoys = combat.Enemies.Where(e => e.IsDecoy).ToList();
        Assert.Equal((2, 3), (decoys.Count, combat.Enemies.Count));
        var spots = combat.Enemies.Select(e => (e.WorldX, e.WorldY)).ToList();
        Assert.True(spots.All(a => spots.Count(b => CombatSystem.Hypot(a.WorldX - b.WorldX, a.WorldY - b.WorldY) < 1f) == 1));
        for (var i = 0; i < 60 * 7; i++)
        {
            (viper.StunTimer, viper.AiState) = (1f, EnemyAiState.Stunned);
            Wait(state);
            Assert.True(combat.Enemies.Where(e => e.IsDecoy).All(e => e.AiState is not (EnemyAiState.Windup or EnemyAiState.Dash)));
        }
        Assert.Equal(state.LocalPlayer.MaxHp, state.LocalPlayer.Hp);
        combat.Enemies.First(e => e.IsDecoy).Hp = 0f;
        Wait(state);
        Assert.Equal(1, combat.Enemies.Count(e => e.IsDecoy));
        Assert.True(combat.Active && viper.IsAlive);

        var shuffles = fair.Shuffles;
        FairRounds.NoteFound(state, combat, viper);
        viper.StunTimer = 0f;
        viper.AiState = EnemyAiState.Chase;
        for (var i = 0; i < 60 * 8 && fair.Shuffles == shuffles; i++) Wait(state);
        Assert.True(fair.Shuffles > shuffles && combat.Enemies.Count(e => e.IsDecoy) == 2, "he uses the mirrors again");
    }

    [Fact]
    public void OnlyTheCannonShiftsTheLastCloud()
    {
        var (state, combat, fair, viper) = Fight(FairPost.Cannon, everyoneAt: FairPost.Lights);
        Assert.True(FairRounds.IsGuarded(fair, viper));
        combat.FairMaze!.DunkTankCooldown = 0f;
        (viper.WorldX, viper.WorldY) = (combat.FairMaze.DunkTankX, combat.FairMaze.DunkTankY + 1f);
        SchoolFairMaze.TriggerDunkTank(state, combat, []);
        Assert.True(FairRounds.IsGuarded(fair, viper), "water is for the first round");
        (viper.WorldX, viper.WorldY) = (combat.FairMaze.ConfettiCannonX, combat.FairMaze.ConfettiCannonY - 3f);
        SchoolFairMaze.FireConfettiCannon(state, combat, [], manual: true);
        Assert.Equal((1f, true), FairRounds.Weigh(combat, viper));
    }

    [Fact]
    public void NoHitCanSkipARoundAndTheLastOneIsTheLongest()
    {
        var (state, combat, fair, viper) = Fight(FairPost.Lights);
        var lengths = new List<float>();
        for (var round = 0; round < FairRounds.Count; round++)
        {
            Assert.Equal(round, fair.Round);
            var end = FairRounds.MinimumHealth(combat, viper);
            lengths.Add(viper.Hp - end);
            viper.Hp = end + 1f;
            for (var i = 0; i < 60 * 8 && fair.Round == round && combat.Active; i++)
            {
                var me = state.LocalPlayer;
                me.Hp = me.MaxHp;
                (me.WorldX, me.WorldY, me.Facing) = (13f, 8.8f, Direction.E);
                (viper.WorldX, viper.WorldY, viper.VulnerableTimer, viper.StunTimer) = (13.9f, 8.8f, 1f, 1f);
                RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = new(HeavyAttackPressed: i % 40 == 0) }, Tick, [], minutesPerSecond: 0f);
                Assert.True(viper.Hp >= end, $"round {round + 1} ran into the next");
            }
        }
        Assert.True(!combat.Active && combat.LastOutcomeVictory);
        Assert.Equal(lengths.Max(), lengths[^1]);
    }

    [Fact]
    public void ALostFightGoesOnFromItsRoundAndGetsEasier()
    {
        foreach (var post in Enum.GetValues<FairPost>())
        {
            var (state, combat, _, _) = Fight(post);
            combat.Fair!.Losses = 0;
            var (guarded, hurt) = (FairRounds.Weigh(combat, combat.Enemies[0]).Scale, FairRounds.DamageScale(combat));
            for (var loss = 1; loss <= 3; loss++)
            {
                Lose(state);
                Assert.Equal(ZoneId.Courtyard, state.LocalPlayer.Zone);
                Assert.True(state.LocalPlayer.Hp > 0f);
                state = SaveSystem.Deserialize(SaveSystem.Serialize(state))!;
                UseTheArch(state);
                var again = state.Combat!;
                Assert.True(again.Active && state.Scene == null, RpgSimulation.GetDialogue(state, 0)?.CurrentText ?? "nothing happened");
                Assert.Equal(((int)post, loss), (again.Fair!.Round, again.Fair.Losses));
                Assert.True(FairRounds.DamageScale(again) < hurt || hurt <= 0.5f);
                if (post != FairPost.Mirrors) Assert.True(FairRounds.Weigh(again, again.Enemies[0]).Scale > guarded);
                (guarded, hurt) = (FairRounds.Weigh(again, again.Enemies[0]).Scale, FairRounds.DamageScale(again));
                Assert.True(again.Enemies.All(e => e.AiState is not (EnemyAiState.Windup or EnemyAiState.Dash)), "nobody is hit on the way in");
            }
        }
    }

    [Fact]
    public void SomebodyWhoOnlyMashesGetsThereInTheEnd()
    {
        var state = At(SceneId.VipersShow);
        var tries = 0;
        for (; tries < 12 && !CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.SchoolFairFinale); tries++)
        {
            var combat = CombatSystem.StartEncounter(state, CombatEncounterId.SchoolFairFinale, 0);
            for (var i = 0; i < 60 * 180 && combat.Active; i++)
            {
                var (me, viper) = (state.LocalPlayer, combat.Enemies.First(e => e.IsBoss));
                var (dx, dy) = (viper.WorldX - me.WorldX, viper.WorldY - me.WorldY);
                RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = new(Up: dy < -0.4f, Down: dy > 0.4f, Left: dx < -0.8f, Right: dx > 0.8f, LightAttackPressed: i % 20 == 0) }, Tick, [], minutesPerSecond: 0f);
            }
            Assert.False(combat.Active, $"the fight never ends: {state.LocalPlayer.WorldX:0.0},{state.LocalPlayer.WorldY:0.0} {state.LocalPlayer.Hp} {JsonSerializer.Serialize(combat.Enemies)} {JsonSerializer.Serialize(combat.Fair)}");
        }
        Console.WriteLine($"Mashing alone beats Viper on attempt {tries}");
        Assert.True(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.SchoolFairFinale));
        Assert.True(tries is > 1 and <= 9, $"{tries} tries");
    }

    [Fact]
    public void ReadingTheCardWinsWhoeverIsAtWhichPost()
    {
        (string Name, FairPost[] Posts)[] plans =
        [
            ("where they shine", [FairPost.Lights, FairPost.Mirrors, FairPost.Cannon]),
            ("all on the lights", [FairPost.Lights, FairPost.Lights, FairPost.Lights]),
            ("all by the mirrors", [FairPost.Mirrors, FairPost.Mirrors, FairPost.Mirrors]),
            ("all on the cannon", [FairPost.Cannon, FairPost.Cannon, FairPost.Cannon])
        ];
        foreach (var (name, posts) in plans)
        {
            var (won, seconds) = (0, 0f);
            for (var seed = 0; seed < 10; seed++)
            {
                var state = At(SceneId.VipersShow);
                Send(state, posts[0], posts[1], posts[2]);
                var combat = CombatSystem.StartEncounter(state, CombatEncounterId.SchoolFairFinale, 0);
                var fighter = new FairFighter(state, seed);
                for (; combat.Active && combat.ElapsedSeconds < 240f; seconds += Tick)
                {
                    RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = fighter.Next(Tick) }, Tick, [], minutesPerSecond: 0f);
                    if (combat.Remarks.Count > 0) DialogueTests.AssertFits(combat.Remarks[0]);
                }
                if (combat is { Active: false, LastOutcomeVictory: true }) won++;
            }
            Assert.True(won >= 8, $"{name}: {won} of 10");
            Assert.True(seconds / 10f is > 20f and < 75f, $"{name}: {seconds / 10f:0} seconds");
        }
    }

    [Fact]
    public void FriendsOpenHimUpSoonerTheCloserTheyAre()
    {
        float SecondsShut(Action<GameState> prepare)
        {
            var state = At(SceneId.VipersShow);
            prepare(state);
            CombatSystem.StartEncounter(state, CombatEncounterId.SchoolFairFinale, 0);
            var shut = 0f;
            for (var i = 0; i < 60 * 40; i++)
            {
                Wait(state);
                if (FairRounds.IsGuarded(state.Combat!.Fair!, state.Combat.Enemies.First(e => e.IsBoss))) shut += Tick;
            }
            return shut;
        }

        var stranger = SecondsShut(s => Send(s, FairPost.Cannon, FairPost.Lights, FairPost.Cannon));
        var suited = SecondsShut(_ => { });
        var trained = SecondsShut(s => s.SceneDays[SceneId.TrainWithDanny] = 3);
        var close = SecondsShut(s =>
        {
            s.SceneDays[SceneId.TrainWithDanny] = 3;
            s.Npcs.First(n => n.Id == NpcId.Danny).FriendshipHearts = 4;
        });
        Assert.True(stranger > suited && suited > trained && trained > close, $"{stranger} {suited} {trained} {close}");
    }

    [Fact]
    public void WhoeverWasOnTheRoofCatchesYouOnceAFight()
    {
        foreach (var friend in OnTheRoof)
        {
            var state = At(SceneId.VipersShow, companion: friend);
            var combat = CombatSystem.StartEncounter(state, CombatEncounterId.SchoolFairFinale, 0);
            var viper = combat.Enemies.First(e => e.IsBoss);
            KnockDown(state, viper);
            Assert.True(combat.Active && combat.Fair is { RescueUsed: true, RescueTimer: > 0f });
            Assert.True(state.LocalPlayer.Hp > state.LocalPlayer.MaxHp * 0.4f && !combat.GetOrCreatePlayerCombat(0).Downed);
            var helper = FairRounds.People(state, combat.Fair!).First(p => p.Key == FairRounds.KeyOf(friend));
            Assert.True(CombatSystem.Hypot(helper.X - state.LocalPlayer.WorldX, helper.Y - state.LocalPlayer.WorldY) < 1.6f, "they are standing over the player");
            for (var i = 0; i < 60 * 3; i++) Wait(state);
            combat.GetOrCreatePlayerCombat(0).InvulnTimer = 0f;
            KnockDown(state, viper);
            Assert.False(combat.Active);
            Assert.False(combat.LastOutcomeVictory);
        }
    }

    [Fact]
    public void NobodyGetsPastMsMercer()
    {
        foreach (var truth in new[] { true, false })
        {
            var (state, combat, fair, viper) = Fight(FairPost.Cannon, everyoneAt: FairPost.Lights, truth);
            Assert.Equal(truth, FairRounds.People(state, fair).Any(p => p.Key == SceneCast.Mercer));
            var late = false;
            for (var i = 0; i < 60 * 9; i++)
            {
                viper.StunTimer = 1f;
                Wait(state);
                late |= combat.Enemies.Any(e => !e.IsBoss);
            }
            Assert.Equal(!truth, late);
        }
    }

    [Fact]
    public void AFightSavedBeforeThereWereRoundsStillWorks()
    {
        var state = At(SceneId.VipersShow);
        state.SceneDays.Remove(SceneId.LanternNight);
        CombatSystem.StartEncounter(state, CombatEncounterId.SchoolFairFinale, 0);
        state.Combat!.Fair = null;
        state = SaveSystem.Deserialize(SaveSystem.Serialize(state))!;
        Assert.True(state.Combat is { Active: true, Fair: null });
        Wait(state);
        Assert.True(state.Combat!.Fair is { Round: 0, Helpers.Count: 3 });
        Win(state);
        Play(state, SceneId.Goodbyes);
        Assert.True(state.Act1Victory is { Showing: true });
    }

    [Fact]
    public void TheGuestSeesTheSameRounds()
    {
        var host = At(SceneId.VipersShow, MultiplayerMode.Host);
        var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");
        (host.Players[1].Zone, host.Players[1].WorldX, host.Players[1].WorldY) = (ZoneId.SchoolFairMaze, 14f, 10f);
        var combat = CombatSystem.StartEncounter(host, CombatEncounterId.SchoolFairFinale, 0);
        var seen = new HashSet<int>();
        for (var i = 0; combat.Active && i < 60 * 60; i++)
        {
            Wait(host);
            foreach (var player in host.Players) player.Hp = player.MaxHp;
            if (i % 300 == 299) combat.Enemies.First(e => e.IsBoss).Hp = FairRounds.MinimumHealth(combat, combat.Enemies.First(e => e.IsBoss));
            if (i % 20 != 0) continue;
            Pass(host, guest);
            Assert.Equal(JsonSerializer.Serialize(host.Combat!.Fair), JsonSerializer.Serialize(guest.Combat!.Fair));
            Assert.Equal(host.Combat.Enemies.Select(e => (e.Id, e.IsDecoy)), guest.Combat.Enemies.Select(e => (e.Id, e.IsDecoy)));
            Assert.Equal(FairRounds.People(host, host.Combat.Fair!), FairRounds.People(guest, guest.Combat.Fair!));
            seen.Add(guest.Combat.Fair!.Round);
        }
        Assert.Equal(3, seen.Count);
        Assert.Equal(SceneId.Goodbyes, host.Scene?.Id);
    }

    [Fact]
    public void TheBadgeGoesBackAndEverybodyIsStillThere()
    {
        for (var pick = 0; pick < 3; pick++)
        {
            var (state, answer) = (At(SceneId.Goodbyes), pick);
            state.Inventory.Add(new InventoryStack { ItemId = "mayors_star_badge", Label = "Badge" });
            var lines = Play(state, SceneId.Goodbyes, answer).Lines;
            Assert.False(state.Inventory.Any(i => i.ItemId == "mayors_star_badge"));
            Assert.True(new[] { "group_photo", "paper_lantern" }.All(k => state.Inventory.Count(i => i.ItemId == k) == 1));
            Assert.True(lines.Any(l => l.CurrentText == "How do you feel about boats?"));
            Assert.True(new[] { ("boats_seasick", "So does the suspect"), ("boats_hat", "There is a hat"), ("boats_mascot", "There is a lobster") }
                .Select((b, i) => state.WorldFlags.Contains(b.Item1) == (i == pick) && lines.Any(l => l.CurrentText.Contains(b.Item2, StringComparison.Ordinal)) == (i == pick)).All(ok => ok));
            Assert.Equal((ZoneId.Courtyard, true), (state.LocalPlayer.Zone, state.Sidekick.Following));
            RpgSimulation.DismissAct1Victory(state);
            var from = state.LocalPlayer.WorldY;
            for (var i = 0; i < 40; i++) RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = new(Down: true) }, Tick, []);
            Assert.True(state.LocalPlayer.WorldY > from + 0.5f, "Sam can walk away from the arch");
        }
    }

    [Fact]
    public void EverybodyFitsInThePhotoAndTheOneFromTheRoofIsNextToYou()
    {
        foreach (var mode in new[] { MultiplayerMode.Solo, MultiplayerMode.Host })
            foreach (var truth in new[] { true, false })
                foreach (var friend in OnTheRoof)
                {
                    var state = At(SceneId.Goodbyes, mode, friend);
                    if (truth) state.WorldFlags.Add(SceneLibrary.MercerTruthFlag);
                    var line = GroupPhoto.LineUp(state);
                    Assert.Equal(mode == MultiplayerMode.Solo ? 9 : 10, line.Count);
                    Assert.Equal(line.Count, line.Select(p => p.Key).Distinct().Count());
                    Assert.True(line.All(p => MathF.Abs(p.X) <= 0.95f));
                    foreach (var person in line)
                        Assert.True(line.All(o => o == person || o.Row != person.Row || MathF.Abs(o.X - person.X) > 0.17f), $"{friend}: {person}");
                    var you = line.Single(p => p.Player == 0);
                    var close = line.Single(p => p.Close);
                    Assert.Equal(FairRounds.KeyOf(friend), close.Key);
                    Assert.Equal(MathF.Abs(close.X - you.X), line.Where(p => p.Row == 1 && p.Player == null).Min(p => MathF.Abs(p.X - you.X)));
                    Assert.Equal(truth, line.Single(p => p.Key == SceneCast.Mercer).Facing == Direction.S);
                }
    }

    [Fact]
    public void TalkIsAlwaysAtTheBottomAndNeverOverAnyone()
    {
        Assert.True(DialogueLayout.ClearAbove > HudLayout.DesignHeight / 2 && DialogueLayout.Panel.Bottom <= HudLayout.DesignHeight);
        foreach (var id in FairScenes)
        {
            var state = At(id);
            SceneDirector.Start(state, id, 0);
            Assert.True(new ScenePlayer(state).PlayUntil(s =>
            {
                if (s.Scene?.Id != id) return true;
                if (s.Scene.Backdrop != SceneBackdrop.World || s.Scene.Photo != ScenePhoto.None || RpgSimulation.GetDialogue(s, 0) is not { } line) return false;
                var (_, cameraY) = WorldCamera.Target(s);
                float Feet(float y) => ((y + 0.5f) * WorldGeometry.Tile - cameraY) * HudLayout.DesignHeight / Constants.LogicalHeight;
                Assert.True(Feet(s.LocalPlayer.WorldY) <= DialogueLayout.ClearAbove, $"{id}, beat {s.Scene.Beat}: the talk is over the player");
                foreach (var speaker in s.Scene.Actors.Where(a => a.Name == line.Speaker))
                    Assert.True(Feet(speaker.Y) <= DialogueLayout.ClearAbove, $"{id}, beat {s.Scene.Beat}: the talk is over {speaker.Name}");
                return false;
            }));
        }
    }

    [Fact]
    public void NobodyFightsBehindARemark()
    {
        var state = At(SceneId.VipersShow);
        CombatSystem.StartEncounter(state, CombatEncounterId.SchoolFairFinale, 0);
        var zone = WillowCreekWorld.GetZone(ZoneId.SchoolFairMaze);
        for (var y = 2f; y <= zone.Height - 2f; y += 0.25f)
        {
            state.LocalPlayer.WorldY = y;
            var (_, cameraY) = WorldCamera.Target(state);
            var feet = ((y + 0.5f) * WorldGeometry.Tile - cameraY) * HudLayout.DesignHeight / Constants.LogicalHeight;
            Assert.InRange(feet, 0f, DialogueLayout.FightClearAbove);
        }
    }

    [Fact]
    public void TheFairSoundsLikeSchoolUntilTheFight()
    {
        foreach (var id in FairScenes) Assert.Equal((MusicTrack.ClassroomStudy, false), (SceneLibrary.Get(id).Music, SceneLibrary.Get(id).Hushed));
    }

    [Fact]
    public void SkippingLeavesTheSameWorldAsPlaying()
    {
        foreach (var id in FairScenes)
        {
            var (played, skipped) = (At(id), At(id));
            Play(played, id);
            if (skipped.Scene?.Id != id) SceneDirector.Start(skipped, id, 0);
            for (var i = 0; skipped.Scene?.Id == id && i < 8000; i++)
                RpgSimulation.Step(skipped, new Dictionary<int, RpgInputState> { [0] = i % 60 == 59 && RpgSimulation.GetDialogue(skipped, 0)?.Choices.Count > 0 ? new RpgInputState(HotbarSelect: 0) : Idle with { SkipPressed = true } }, Tick, []);
            Assert.False(skipped.Scene?.Id == id, $"{id}");
            Assert.True(played.WorldFlags.SetEquals(skipped.WorldFlags), $"{id}: {string.Join(' ', played.WorldFlags.Except(skipped.WorldFlags))}");
            Assert.Equal((played.Clock.DayNumber, played.LocalPlayer.Zone), (skipped.Clock.DayNumber, skipped.LocalPlayer.Zone));
            Assert.Equal(played.Npcs.Select(n => n.FriendshipPoints), skipped.Npcs.Select(n => n.FriendshipPoints));
            Assert.Equal(played.Inventory.Select(i => i.ItemId), skipped.Inventory.Select(i => i.ItemId));
            Assert.Equal((played.Sidekick.Following, played.Combat?.Active, played.Act1Victory?.Showing), (skipped.Sidekick.Following, skipped.Combat?.Active, skipped.Act1Victory?.Showing));
        }
    }

    [Fact]
    public void NobodyStandsInTheFurnitureOrInEachOther()
    {
        foreach (var id in FairScenes)
            for (var pick = 0; pick < 4; pick++)
            {
                var (state, answer) = (At(id, MultiplayerMode.Host), pick);
                if (pick % 2 == 1) state.WorldFlags.Add(SceneLibrary.MercerTruthFlag);
                SceneDirector.Start(state, id, 0);
                Assert.True(new ScenePlayer(state) { Pick = _ => answer }.PlayUntil(s =>
                {
                    if (s.Scene?.Id != id) return true;
                    if (s.Scene.Backdrop != SceneBackdrop.World || s.Scene.Goal != null || s.Scene.Actors.Any(a => a.Path.Count > 0)) return false;
                    var zone = WillowCreekWorld.GetZone(s.LocalPlayer.Zone);
                    var props = ZoneCollision.GetColliders(zone, s);
                    var people = s.Scene.Actors.Where(a => a.InTheWay && a.Look.Sheet is not CastSheet.SetPiece).Select(a => (Who: a.Key, a.X, a.Y))
                        .Concat(s.Players.Where(p => p.Zone == zone.Id).Select(p => (Who: p.Name, X: p.WorldX, Y: p.WorldY))).ToList();
                    foreach (var who in people)
                    {
                        Assert.False(ZoneCollision.FeetBlocked(zone, who.X, who.Y, props), $"{id}, beat {s.Scene.Beat}: {who}");
                        foreach (var other in people.Where(o => o.Who != who.Who))
                            Assert.True(CombatSystem.Hypot(who.X - other.X, who.Y - other.Y) > (state.Players.Any(p => p.Name == who.Who) && state.Players.Any(p => p.Name == other.Who) ? 0.5f : 0.7f), $"{id}, beat {s.Scene.Beat}: {who} and {other}");
                    }
                    return false;
                }), $"{id}: stuck at beat {state.Scene?.Beat}");
            }
    }

    [Fact]
    public void TheGuestSeesTheSameScenes()
    {
        foreach (var id in FairScenes)
        {
            var host = At(id, MultiplayerMode.Host);
            var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, "Sam", "Jules");
            (host.Players[1].Zone, host.Players[1].WorldX, host.Players[1].WorldY) = (host.LocalPlayer.Zone, host.LocalPlayer.WorldX, host.LocalPlayer.WorldY);
            SceneDirector.Start(host, id, 1);
            var player = new ScenePlayer(host);
            while (host.Scene?.Id == id)
            {
                for (var i = 0; i < 30 && host.Scene?.Id == id; i++) player.Tick();
                Pass(host, guest);
                Assert.Equal(JsonSerializer.Serialize(host.Scene), JsonSerializer.Serialize(guest.Scene));
                Assert.Equal(LanternStrings.For(host.LocalPlayer.Zone, host), LanternStrings.For(host.LocalPlayer.Zone, guest));
                Assert.Equal(GroupPhoto.LineUp(host), GroupPhoto.LineUp(guest));
            }
        }
    }

    [Fact]
    public void ASaveInTheMiddleOfASceneStartsItAgain()
    {
        foreach (var id in FairScenes)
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

    [Fact]
    public void AskingForSomewhereElseAfterALoadMovesEveryoneNotJustAddsAPost()
    {
        var state = At(SceneId.SettingUp);
        SceneDirector.Start(state, SceneId.SettingUp, 0);
        Assert.True(new ScenePlayer(state) { Pick = _ => 0 }.PlayUntil(s => s.WorldFlags.Contains(FairRounds.FlagFor(NpcId.Tessa, FairPost.Lights))));
        state = SaveSystem.Deserialize(SaveSystem.Serialize(state))!;
        Assert.True(new ScenePlayer(state) { Pick = _ => 2 }.PlayScene(SceneId.SettingUp));
        Assert.True(Posted.All(f => FairRounds.PostOf(state, f) == FairPost.Cannon));
        Assert.Equal(3, state.WorldFlags.Count(f => f.StartsWith("post_", StringComparison.Ordinal)));
    }

    /// <summary>The day a fair scene is due, with everything before it done.</summary>
    private static GameState At(SceneId id, MultiplayerMode mode = MultiplayerMode.Solo, NpcId? companion = null)
    {
        var state = RpgSimulation.CreateNewCampaign(mode, "Sam", "Jules");
        SkillSystem.AwardXp(state, SkillId.Combat, 280);
        foreach (var milestone in Enum.GetValues<MilestoneId>().TakeWhile(m => m != MilestoneId.SchoolFairFinale))
        {
            foreach (var clue in CaseBoard.GetMilestone(state.CaseBoard, milestone)!.RequiredClues) CaseBoard.AddClue(state, clue, "Clue", "For the board", ZoneId.ClassroomsHallway, 0);
            CaseBoard.CompleteMilestone(state, milestone, 0);
        }
        state.WorldFlags.Add("shed_gate_unlocked");
        CaseBoard.AddClue(state, "fair_maze_map", "Clue", "For the board", ZoneId.GangHangout, 0);
        foreach (var scene in Enum.GetValues<SceneId>().TakeWhile(s => s != SceneId.SettingUp).Where(s => StoryPlan.Training.All(t => t.Scene != s))) state.SceneDays[scene] = 2;
        (state.Sidekick.Recruited, state.Sidekick.Following) = (true, mode == MultiplayerMode.Solo);
        RpgSimulation.Sleep(state, 0, []);
        foreach (var before in FairScenes.TakeWhile(s => s != id))
        {
            state.SceneDays[before] = state.Clock.DayNumber;
            if (before != SceneId.LanternNight) continue;
            state.WorldFlags.UnionWith(LanternStrings.HungFlags.Append(LanternStrings.LitFlag));
            RpgSimulation.Sleep(state, 0, []);
        }
        if (companion is { } friend) state.WorldFlags.Add(FairRounds.CompanionFlag(friend));
        if (id == SceneId.Goodbyes) CaseBoard.CompleteMilestone(state, MilestoneId.SchoolFairFinale, 0);
        state.Suspicion = 0f;
        state.LocalPlayer.Hp = state.LocalPlayer.MaxHp;
        state.ActiveDialogueByPlayer.Clear();
        RpgSimulation.RefreshNpcSchedules(state);
        return state;
    }

    private static void Send(GameState state, params FairPost[] posts)
    {
        for (var i = 0; i < Posted.Length; i++) state.WorldFlags.Add(FairRounds.FlagFor(Posted[i], posts[i]));
    }

    /// <summary>A fight that has just reached the round, by losing it there once.</summary>
    private static (GameState State, CombatState Combat, FairRoundsState Fair, CombatEnemy Viper) Fight(FairPost round, FairPost? everyoneAt = null, bool truth = false)
    {
        var state = At(SceneId.VipersShow);
        state.SceneDays[SceneId.VipersShow] = state.Clock.DayNumber;
        if (everyoneAt is { } post) Send(state, post, post, post);
        if (truth) state.WorldFlags.Add(SceneLibrary.MercerTruthFlag);
        var combat = CombatSystem.StartEncounter(state, CombatEncounterId.SchoolFairFinale, 0);
        if (round != FairPost.Lights)
        {
            combat.Fair!.Round = (int)round;
            Lose(state);
            combat = CombatSystem.StartEncounter(state, CombatEncounterId.SchoolFairFinale, 0);
            combat.Fair!.Losses = 0;
        }
        return (state, combat, combat.Fair!, combat.Enemies.First(e => e.IsBoss));
    }

    private static void KnockDown(GameState state, CombatEnemy by)
    {
        var combat = state.Combat!;
        for (var i = 0; i < 60 * 60 && combat is { Active: true, Fair.RescueTimer: <= 0f }; i++)
        {
            state.LocalPlayer.Hp = Math.Min(state.LocalPlayer.Hp, 1f);
            Wait(state);
        }
        Assert.True(by.IsAlive);
    }

    private static void Wait(GameState state)
    {
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState>(), Tick, [], minutesPerSecond: 0f);
        if (state.Combat is { Remarks: [var remark, ..] }) DialogueTests.AssertFits(remark);
    }

    private static void Lose(GameState state)
    {
        foreach (var player in state.Players)
        {
            player.Hp = 0f;
            state.Combat!.GetOrCreatePlayerCombat(player.PlayerId).Downed = true;
        }
        Wait(state);
        Assert.False(state.Combat!.Active);
        state.ActiveDialogueByPlayer.Clear();
    }

    private static void Win(GameState state)
    {
        for (var i = 0; i < 60 * 30 && state.Combat!.Active; i++)
        {
            foreach (var enemy in state.Combat.Enemies) enemy.Hp = 0f;
            Wait(state);
        }
        Assert.True(state.Combat is { Active: false, LastOutcomeVictory: true });
    }

    private static ScenePlayer Play(GameState state, SceneId id, int pick = 0)
    {
        if (state.Scene?.Id != id) SceneDirector.Start(state, id, 0);
        var player = new ScenePlayer(state) { Pick = _ => pick };
        Assert.True(player.PlayScene(id), $"{id}: stuck at beat {state.Scene?.Beat}");
        return player;
    }

    private static void UseTheArch(GameState state)
    {
        state.ActiveDialogueByPlayer.Clear();
        state.LocalPlayer.Zone = ZoneId.Courtyard;
        (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY) = WillowCreekWorld.FairArchFront;
        RpgSimulation.Interact(state, 0, []);
    }

    private static void Pass(GameState host, GameState guest) =>
        Protocol.Decode(Protocol.Encode(new NetMessage { Type = "state_snapshot", Snapshot = RpgSnapshot.Pack(host) }))!.Snapshot!.ApplyToGuest(guest);
}
