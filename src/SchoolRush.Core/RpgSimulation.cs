namespace SchoolRush.Core;

/// <summary>
/// Headless Act 1 RPG simulation: player movement, zone portals, day clock,
/// skill training, suspicion, NPC schedules, Solo sidekick following, and the
/// 9-milestone Willow Creek Case Board arc.
/// </summary>
public static class RpgSimulation
{
    public static GameState CreateNewCampaign(
        MultiplayerMode mode = MultiplayerMode.Solo,
        string? p1Name = null,
        string? p2Name = null,
        PlayerAppearance? p1Look = null,
        PlayerAppearance? p2Look = null)
    {
        var dorm = WillowCreekWorld.GetZone(ZoneId.DormRoom);
        var state = new GameState
        {
            Mode = mode,
            LocalPlayerId = mode == MultiplayerMode.Guest ? 1 : 0,
            Clock = new DayClock(),
            Skills = SkillSystem.CreateDefault(),
            Npcs = WillowCreekWorld.CreateInitialNpcs(),
            CaseBoard = CaseBoard.CreateAct1Board(),
            Money = Constants.StartingMoney,
            Inventory =
            [
                new InventoryStack { ItemId = "detective_notebook", Label = "Disguised Notebook", Description = "Looks like algebra homework; holds Act 1 case notes.", Quantity = 1 },
                new InventoryStack { ItemId = "precinct_snack", Label = "Precinct Granola Bar", Description = "Restores stamina during long training stretches.", Quantity = 2 }
            ],
            DormDecor = DormCustomization.CreateStarterDecor(),
            Sidekick = new SidekickState
            {
                NpcId = NpcId.Danny,
                Recruited = false,
                Following = false,
                Zone = ZoneId.ClassroomsHallway,
                WorldX = 10.2f,
                WorldY = 8.2f
            },
            ToastMessage = "Day 1 at Willow Creek! Check your Corkboard or explore.",
            ToastTimer = 5f
        };

        state.Players.Add(new PlayerState
        {
            PlayerId = 0,
            Name = PlayerAlias.Clean(p1Name, 0),
            SpriteRow = 0,
            Appearance = p1Look ?? PlayerAppearance.DefaultFor(0),
            Zone = ZoneId.DormRoom,
            WorldX = dorm.DefaultSpawnX,
            WorldY = dorm.DefaultSpawnY,
            Facing = Direction.S
        });

        if (mode != MultiplayerMode.Solo)
        {
            state.Players.Add(new PlayerState
            {
                PlayerId = 1,
                Name = PlayerAlias.Clean(p2Name, 1),
                SpriteRow = 1,
                Appearance = p2Look ?? PlayerAppearance.DefaultFor(1),
                Zone = ZoneId.DormRoom,
                WorldX = dorm.DefaultSpawnX + 1.2f,
                WorldY = dorm.DefaultSpawnY,
                Facing = Direction.S
            });
        }

        SkillSystem.SyncDerivedPlayerStats(state, refillDelta: true);
        RefreshNpcSchedules(state);
        return state;
    }

    public static void Step(
        GameState state,
        IReadOnlyDictionary<int, RpgInputState> inputs,
        float dt,
        List<SimSoundEvent> events,
        float minutesPerSecond = Constants.DefaultMinutesPerSecond)
    {
        if (dt <= 0f) return;

        if (state.ToastTimer > 0f)
        {
            state.ToastTimer = Math.Max(0f, state.ToastTimer - dt);
            if (state.ToastTimer == 0f) state.ToastMessage = null;
        }

        for (var i = state.Callouts.Count - 1; i >= 0; i--)
        {
            state.Callouts[i].Age += dt;
            if (state.Callouts[i].Age >= state.Callouts[i].Duration) state.Callouts.RemoveAt(i);
        }

        if (state.Act1Victory is { Showing: true })
        {
            if (inputs.Values.Any(i => i.InteractPressed || i.ActionPressed))
            {
                DismissAct1Victory(state);
            }
            return;
        }

        if (state.Scene != null)
        {
            SceneDirector.Step(state, inputs, dt, events);
            return;
        }

        var prevHour = state.Clock.Hour;
        var soloTalking = state.Mode == MultiplayerMode.Solo && HasActiveDialogue(state, 0);
        var inCombat = state.Combat is { Active: true };
        // A recital holds the evening still, so nobody has to leave in the middle.
        if (!soloTalking && !inCombat && state.Music.Recital == null)
        {
            state.Clock.Advance(dt, CurfewWalk.MinutesPerSecond(state, minutesPerSecond));
        }

        if (state.Clock.IsCurfew && !state.CurfewWarnedToday)
        {
            state.CurfewWarnedToday = true;
            var officers = state.Players.Where(p => p.IsConnected && CurfewWalk.HasPass(state, p.PlayerId)).ToList();
            state.ToastMessage = officers.Count == 0
                ? "22:00 Curfew! Return to Dorm Room 204 or Mr. Pembrook's patrols raise Suspicion."
                : $"22:00 Curfew! {(officers.Count == state.Players.Count(p => p.IsConnected) ? "You are" : $"{officers[0].Name} is")} on Mr. Pembrook's round until {CurfewWalk.Until}:00.";
            state.ToastTimer = 5f;
            if (officers.Count < state.Players.Count(p => p.IsConnected)) events.Add(SimSoundEvent.SuspicionUp);
        }

        if (state.Clock.IsPassOut && !inCombat)
        {
            HandleMidnightPassOut(state, events);
            return;
        }

        if (state.Clock.Hour != prevHour)
        {
            NpcWalks.SetOff(state, prevHour);
            Recitals.AnnounceNight(state);
        }
        if (state.Combat is not { Active: true })
        {
            NpcWalks.Step(state, dt);
            AnimalSystem.Step(state, dt);
        }

        if (inCombat)
        {
            CombatSystem.Step(state, inputs, dt, events);
        }

        foreach (var player in state.Players)
        {
            if (!player.IsConnected) continue;
            if (state.Combat is { Active: true } activeCombat && player.Zone == activeCombat.Zone) continue;
            if (player.PortalCooldown > 0f) player.PortalCooldown = Math.Max(0f, player.PortalCooldown - dt);
            var input = inputs.TryGetValue(player.PlayerId, out var found) ? found : new(HotbarSelect: -1);
            StepPlayer(state, player, input, dt, events);
        }

        Recitals.Step(state, dt, events);
        MorningHelp.Step(state, events);
        StepSidekick(state, dt);
        CurfewStealth.Step(state, dt, events);
        SchoolLifeSystems.StepActiveSessions(state, dt);

        var activePlayers = state.Players.Where(p => p.IsConnected).ToList();
        var allSafe = activePlayers.All(p => WillowCreekWorld.GetZone(p.Zone).IsSafeZone);
        var anyOutCurfew = state.Clock.IsCurfew && activePlayers.Any(p => !WillowCreekWorld.GetZone(p.Zone).IsSafeZone && !CurfewWalk.HasPass(state, p.PlayerId));
        SuspicionSystem.Tick(state, dt, allSafe, anyOutCurfew, events);

        StartTheEveningAtHome(state);
        CozyLife.Step(state, events);
    }

    /// <summary>Someone who is home by the evening gets their tea, or their night walk, without having to find the bed first.</summary>
    private static void StartTheEveningAtHome(GameState state)
    {
        if (state.Clock.Hour < StoryPlan.EveningHour || state.Combat is { Active: true } || StoryPlan.EveningScene(state) is not { } evening) return;
        var connected = state.Players.Where(p => p.IsConnected).ToList();
        if (connected.Any(p => HasActiveDialogue(state, p.PlayerId) || SchoolLifeSystems.HasActiveSession(state, p.PlayerId))) return;
        if (connected.FirstOrDefault(p => p.Zone == ZoneId.DormRoom) is { } home) SceneDirector.Start(state, evening, home.PlayerId);
    }

    public static void DismissAct1Victory(GameState state)
    {
        if (state.Act1Victory != null) state.Act1Victory.Showing = false;
        foreach (var p in state.Players)
        {
            if (p.Zone == ZoneId.SchoolFairMaze)
            {
                p.Zone = ZoneId.Courtyard;
                (p.WorldX, p.WorldY) = WillowCreekWorld.FairArchFront;
                p.Facing = Direction.S;
            }
        }
        state.ZoneTransitionCounter++;
        state.ToastMessage = "Free-roam unlocked! Keep exploring Willow Creek - Act 2 awaits!";
        state.ToastTimer = 4.5f;
    }

    public static bool HasActiveDialogue(GameState state, int playerId) =>
        state.ActiveDialogueByPlayer.TryGetValue(playerId, out var dlg) && dlg != null;

    public static DialogueState? GetDialogue(GameState state, int playerId) =>
        state.ActiveDialogueByPlayer.TryGetValue(playerId, out var dlg) ? dlg : null;

    public static void ToggleSidekickFollow(GameState state)
    {
        if (state.Mode != MultiplayerMode.Solo || !state.Sidekick.Recruited) return;
        if (StoryPlan.DannyIsAway(state))
        {
            (state.ToastMessage, state.ToastTimer) = ("Danny isn't here. You know why.", 3.5f);
            return;
        }
        if (Recitals.IsInAudience(state, NpcId.Danny)) return;
        if (!state.Sidekick.Following)
        {
            CallDanny(state);
            state.ToastMessage = "Danny Okafor is following you (+15% Investigation XP).";
        }
        else
        {
            LetDannyGo(state);
            state.ToastMessage = "Danny Okafor is heading back to his usual campus spot.";
        }
        state.ToastTimer = 3.5f;
    }

    /// <summary>He comes along, from where he stands if he is in sight.</summary>
    internal static void CallDanny(GameState state)
    {
        state.Sidekick.Following = true;
        var danny = state.Npcs.First(n => n.Id == state.Sidekick.NpcId);
        var p = state.GetPlayer(0);
        var zone = WillowCreekWorld.GetZone(p.Zone);
        if (danny.Zone != p.Zone) WarpSidekickNearPlayer(state, p);
        else
        {
            (state.Sidekick.Zone, state.Sidekick.Facing) = (p.Zone, danny.Facing);
            (state.Sidekick.WorldX, state.Sidekick.WorldY) = ZoneCollision.NearestFree(zone, danny.WorldX, danny.WorldY, ZoneCollision.GetColliders(zone, state));
        }
    }

    /// <summary>He goes back to his own day, on foot.</summary>
    internal static void LetDannyGo(GameState state)
    {
        state.Sidekick.Following = false;
        var danny = state.Npcs.First(n => n.Id == state.Sidekick.NpcId);
        (danny.Zone, danny.WorldX, danny.WorldY, danny.Facing, danny.Seated) =
            (state.Sidekick.Zone, state.Sidekick.WorldX, state.Sidekick.WorldY, state.Sidekick.Facing, false);
        NpcWalks.Leave(danny);
    }

    public static void Sleep(GameState state, int playerId, List<SimSoundEvent> events)
    {
        state.Clock.SleepToMorning();
        state.JanitorAlibiUsedToday = false;
        state.CurfewWarnedToday = false;
        SuspicionSystem.Reduce(state, 12f);
        foreach (var p in state.Players)
        {
            p.Hp = p.MaxHp;
            p.Stamina = p.MaxStamina;
        }
        foreach (var npc in state.Npcs) npc.TalkedToday = false;
        CurfewStealth.ResetForNewDay(state);
        SchoolLifeSystems.ResetForNewDay(state);
        DormCustomization.ApplyMorningBonuses(state);
        RefreshNpcSchedules(state);
        var actor = state.GetPlayer(playerId);
        AddCallout(state, actor.Zone, actor.WorldX, actor.WorldY - 0.5f, "Rested! Morning 07:00", "#7FD87E");
        state.ToastMessage = $"Good morning! {state.Clock.FormatDayStamp()} 07:00 - HP & Stamina full, Suspicion cooled.";
        state.ToastTimer = 4f;
        events.Add(SimSoundEvent.Sleep);
    }

    public static bool TryTransferZone(GameState state, PlayerState player, ZonePortal portal, List<SimSoundEvent> events)
    {
        if (portal.RequiredFlag != null && !state.WorldFlags.Contains(portal.RequiredFlag))
        {
            var hasLockpick = SchoolLifeSystems.HasItem(state, "lockpick_set");
            if (portal.RequiredFlag == "shed_gate_unlocked" && (SkillSystem.PassesCheck(state, SkillId.Stealth, 3) || hasLockpick))
            {
                state.WorldFlags.Add("shed_gate_unlocked");
                AddCallout(state, player.Zone, player.WorldX, player.WorldY - 0.4f, hasLockpick ? "Lockpick Used!" : "Stealth Lockpick!", "#E8B854");
                state.ToastMessage = hasLockpick
                    ? "Popped the shed padlock with Tessa's Brass Lockpick Set! Gang Hangout unlocked."
                    : "Picked the shed padlock with Stealth Lv 3! Gang Hangout unlocked.";
                state.ToastTimer = 4f;
            }
            else
            {
                state.ToastMessage = portal.LockedMessage ?? "That way is locked.";
                state.ToastTimer = 3.5f;
                player.PortalCooldown = Constants.PortalCooldownSeconds;
                events.Add(SimSoundEvent.Error);
                return false;
            }
        }

        if (portal.TargetZone == ZoneId.GangHangout && StoryPlan.ShedIsDue(state))
        {
            GoIntoTheShed(state, player, events);
            return false;
        }

        var prevZone = player.Zone;
        var destZone = WillowCreekWorld.GetZone(portal.TargetZone);
        var colliders = ZoneCollision.GetColliders(destZone, state);
        var (nx, ny) = ZoneCollision.NearestFree(destZone, portal.TargetX, portal.TargetY, colliders);
        player.Zone = portal.TargetZone;
        player.WorldX = nx;
        player.WorldY = ny;
        player.Facing = portal.TargetFacing;
        player.PortalCooldown = Constants.PortalCooldownSeconds;
        state.ZoneTransitionCounter++;
        events.Add(SimSoundEvent.DoorTransition);

        if (prevZone == ZoneId.ClassroomsHallway)
        {
            CurfewStealth.OnPlayerExitedHallwayAtCurfew(state, player, portal.TargetZone, events);
        }

        if (portal.TargetZone == ZoneId.DormRoom && DormCustomization.ShouldTriggerSurpriseInspection(state))
        {
            DormCustomization.RunSurpriseInspection(state, player.PlayerId, attemptCharmTalk: true, events);
        }

        if (player.PlayerId == 0 && state.Mode == MultiplayerMode.Solo && state.Sidekick.Recruited && state.Sidekick.Following)
        {
            WarpSidekickNearPlayer(state, player);
        }

        if (portal.TargetZone == ZoneId.ClassroomsHallway && CaseBoard.CanComplete(state, MilestoneId.TransferArrival))
        {
            CaseBoard.CompleteMilestone(state, MilestoneId.TransferArrival, player.PlayerId, events);
        }
        return true;
    }

    public static InteractablePrompt? FindNearbyInteractable(GameState state, int playerId)
    {
        if (state.Scene != null) return SceneDirector.Prompt(state, playerId);
        var player = state.GetPlayer(playerId);
        var zone = WillowCreekWorld.GetZone(player.Zone);
        InteractablePrompt? best = null;
        var bestScore = float.MaxValue;

        foreach (var npc in state.Npcs)
        {
            if (npc.Zone != player.Zone || Recitals.IsInAudience(state, npc.Id)) continue;
            if (npc.Id == state.Sidekick.NpcId && state.Mode == MultiplayerMode.Solo && state.Sidekick.Recruited && state.Sidekick.Following)
                continue;
            if (PromptScore(player, npc.WorldX, npc.WorldY, isPerson: true) is { } score && score < bestScore &&
                ZoneSweeps.HasClearLine(zone, player.WorldX, player.WorldY, npc.WorldX, npc.WorldY, []))
            {
                bestScore = score;
                best = new InteractablePrompt
                {
                    Label = $"[Space] Talk to {SceneCast.KnownAs(state, npc).Name}",
                    WorldX = npc.WorldX,
                    WorldY = npc.WorldY,
                    IsNpc = true,
                    NpcId = npc.Id
                };
            }
        }

        foreach (var prop in PropLayout.For(zone, state))
        {
            if (!prop.Interactive) continue;
            if (PromptScore(player, prop.CenterX, prop.CenterY, isPerson: false) - GardenSystem.Urgency(state, prop) is { } score && score < bestScore &&
                PropLayout.IsWithinReach(zone, prop, player.WorldX, player.WorldY))
            {
                bestScore = score;
                best = new InteractablePrompt
                {
                    Label = $"[Space] {prop.Label}",
                    WorldX = prop.CenterX,
                    WorldY = prop.CenterY,
                    PropId = prop.Id
                };
            }
        }

        if (GardenSystem.PlotAhead(state, player) is { } plot && plot.Score < bestScore)
        {
            var (tileX, tileY) = GardenSystem.TileOf(plot.Plot);
            bestScore = plot.Score;
            best = new InteractablePrompt { Label = GardenSystem.PromptFor(state, player, plot.Plot), WorldX = tileX + 0.5f, WorldY = tileY + 0.5f, Plot = plot.Plot };
        }

        if (AnimalSystem.AnimalAhead(state, player) is { } met && met.Score < bestScore)
        {
            bestScore = met.Score;
            best = new InteractablePrompt { Label = AnimalSystem.PromptFor(met.Animal), WorldX = met.Animal.WorldX, WorldY = met.Animal.WorldY, AnimalId = met.Animal.Id };
        }

        if (state.Mode == MultiplayerMode.Solo && state.Sidekick.Recruited && state.Sidekick.Following && state.Sidekick.Zone == player.Zone)
        {
            // He is always close, so unless the player looks right at him, everything else in reach comes first.
            if (PromptScore(player, state.Sidekick.WorldX, state.Sidekick.WorldY, isPerson: true) is { } score && (score < 0f || best == null) && score < bestScore)
            {
                best = new InteractablePrompt
                {
                    Label = "[Space] Chat with Danny (Sidekick)",
                    WorldX = state.Sidekick.WorldX,
                    WorldY = state.Sidekick.WorldY,
                    IsNpc = true,
                    NpcId = NpcId.Danny
                };
            }
        }

        return best;
    }

    /// <summary>
    /// Ranks something the player could talk to or use; lower wins, null is out of reach. Facing a person
    /// settles it. Otherwise nearer wins, with a small allowance for props because their centres sit
    /// further back than anyone can stand.
    /// </summary>
    private static float? PromptScore(PlayerState player, float x, float y, bool isPerson)
    {
        const float propAllowance = 0.35f;
        var dist = Dist(player.WorldX, player.WorldY, x, y);
        if (dist >= Constants.InteractRadius + (isPerson ? 0f : propAllowance)) return null;
        var (fx, fy) = CombatSystem.DirectionVector(player.Facing);
        var facing = (x - player.WorldX) * fx + (y - player.WorldY) * fy >= 0.7f * dist;
        if (!isPerson) return dist - propAllowance;
        return facing ? dist - 10f : dist;
    }

    public static void Interact(GameState state, int playerId, List<SimSoundEvent> events)
    {
        if (state.ActiveDialogueByPlayer.TryGetValue(playerId, out var active) && active != null)
        {
            if (active.HasMore)
            {
                active.PageIndex++;
            }
            else if (active.Menu != null)
            {
                RomanceTalk.Pick(state, playerId, active, events);
            }
            else
            {
                state.ActiveDialogueByPlayer[playerId] = null;
                if (active.Then == ActivityKind.SongPicker) SchoolLifeSystems.OpenSongPicker(state, playerId);
            }
            return;
        }

        var prompt = FindNearbyInteractable(state, playerId);
        if (prompt == null) return;

        var player = state.GetPlayer(playerId);
        if (prompt.IsNpc && prompt.NpcId != null)
        {
            InteractWithNpc(state, player, prompt.NpcId.Value, events);
            return;
        }

        if (prompt.Plot is { } plot)
        {
            GardenSystem.Tend(state, player, plot, events);
            return;
        }

        if (prompt.AnimalId != null)
        {
            AnimalSystem.Meet(state, player, prompt.AnimalId, events);
            return;
        }

        if (prompt.PropId != null)
        {
            var zone = WillowCreekWorld.GetZone(player.Zone);
            var prop = PropLayout.For(zone, state).FirstOrDefault(p => p.Id == prompt.PropId);
            if (prop != null) InteractWithProp(state, player, prop, events);
        }
    }

    /// <summary>Puts everyone where their day has them at once. While the player can watch, <see cref="NpcWalks"/> walks them there instead.</summary>
    public static void RefreshNpcSchedules(GameState state)
    {
        NpcWalks.SettleEveryone(state);
        FreeBlockedPlayers(state);
    }

    /// <summary>Steps players aside when a classmate sits down, or something new is built, where they stand.</summary>
    internal static void FreeBlockedPlayers(GameState state)
    {
        foreach (var p in state.Players)
        {
            var zone = WillowCreekWorld.GetZone(p.Zone);
            (p.WorldX, p.WorldY) = ZoneCollision.NearestFree(zone, p.WorldX, p.WorldY, ZoneCollision.GetColliders(zone, state));
        }
    }

    private static void StepPlayer(GameState state, PlayerState player, RpgInputState input, float dt, List<SimSoundEvent> events)
    {
        if (player.Performance != null)
        {
            Performers.Step(state, player, dt);
            return;
        }
        var busy = SchoolLifeSystems.HasActiveSession(state, player.PlayerId);
        // In a talk the number keys pick an answer.
        if (!busy && !HasActiveDialogue(state, player.PlayerId) && player.Zone == ZoneId.SchoolGarden && input.HotbarSelect >= 0 && input.HotbarSelect < GardenSystem.Crops.Count)
            GardenSystem.Apply(state, player.PlayerId, new GardenRequest { Action = GardenAction.ChooseSeed, Crop = GardenSystem.Crops[input.HotbarSelect].Kind }, events);
        if (busy || input.InteractPressed || HasActiveDialogue(state, player.PlayerId))
        {
            player.WalkPhase = 0f;
            if (busy) return;
            if (GetDialogue(state, player.PlayerId) is { Menu: not null } talk) RomanceTalk.StepMenu(state, player.PlayerId, talk, input, events);
            else if (input.InteractPressed) Interact(state, player.PlayerId, events);
            return;
        }

        if (!WalkPlayer(state, player, input, dt) || player.PortalCooldown > 0f) return;
        var footBox = WorldGeometry.FootBox(player.WorldX, player.WorldY);
        foreach (var portal in WillowCreekWorld.GetZone(player.Zone).Portals)
        {
            if (!footBox.Intersects(portal.TriggerRect)) continue;
            TryTransferZone(state, player, portal, events);
            return;
        }
    }

    /// <summary>Moves one player by their movement keys and returns whether any were held. Pace scales their speed.</summary>
    public static bool WalkPlayer(GameState state, PlayerState player, RpgInputState input, float dt, float pace = 1f)
    {
        var walkPhase = player.WalkPhase;
        player.WalkPhase = 0f;
        player.IsSneaking = input.Sneak;
        var dx = (input.Right ? 1f : 0f) - (input.Left ? 1f : 0f);
        var dy = (input.Down ? 1f : 0f) - (input.Up ? 1f : 0f);
        var moving = dx != 0f || dy != 0f;
        var zone = WillowCreekWorld.GetZone(player.Zone);
        var colliders = ZoneCollision.GetColliders(zone, state);

        if (moving)
        {
            var len = MathF.Sqrt(dx * dx + dy * dy);
            dx /= len;
            dy /= len;
            var sprinting = !player.IsSneaking && input.Sprint && player.Stamina > 2f;
            var speed = pace * (player.IsSneaking
                ? Constants.PlayerWalkSpeed * 0.62f
                : (sprinting ? Constants.PlayerSprintSpeed : Constants.PlayerWalkSpeed));
            if (sprinting) player.Stamina = Math.Max(0f, player.Stamina - Constants.SprintStaminaPerSec * dt);
            else player.Stamina = Math.Min(player.MaxStamina, player.Stamina + Constants.StaminaRegenPerSec * 0.45f * dt);

            var (fromX, fromY) = (player.WorldX, player.WorldY);
            (player.WorldX, player.WorldY) = ZoneCollision.Move(zone, player.WorldX, player.WorldY, dx * speed * dt, dy * speed * dt, colliders);
            ActorBodies.NudgeExplorer(state, player, zone, colliders, dx, dy, speed, dt);
            player.WalkPhase = ActorMotion.AdvanceWalk(walkPhase, fromX, fromY, player.WorldX, player.WorldY);
            player.Facing = Math.Abs(dx) >= Math.Abs(dy)
                ? (dx > 0 ? Direction.E : Direction.W)
                : (dy > 0 ? Direction.S : Direction.N);
        }
        else
        {
            ActorBodies.NudgeExplorer(state, player, zone, colliders, 0f, 0f, 0f, dt);
            player.Stamina = Math.Min(player.MaxStamina, player.Stamina + Constants.StaminaRegenPerSec * dt);
        }
        return moving;
    }

    private static void StepSidekick(GameState state, float dt)
    {
        if (state.Mode != MultiplayerMode.Solo || !state.Sidekick.Recruited || !state.Sidekick.Following) return;
        // During the fight at the fair he is at his post. He comes back when it is over.
        if (state.Combat is { Active: true, Fair: not null } || StoryPlan.FairIsHoldingOut(state))
        {
            state.Sidekick.Zone = WillowCreekWorld.OutOfSight.Zone;
            return;
        }
        var p1 = state.GetPlayer(0);
        if (state.Sidekick.Zone != p1.Zone)
        {
            WarpSidekickNearPlayer(state, p1);
            return;
        }
        var zone = WillowCreekWorld.GetZone(state.Sidekick.Zone);
        var danny = state.Sidekick;
        var at = Companion.Step(zone, ZoneCollision.GetColliders(zone, state), new(danny.WorldX, danny.WorldY, danny.Facing, danny.WalkPhase, danny.Via), p1, Constants.SidekickSpeed, dt);
        (danny.WorldX, danny.WorldY, danny.Facing, danny.WalkPhase, danny.Via) = (at.X, at.Y, at.Facing, at.WalkPhase, at.Via);
    }

    private static void WarpSidekickNearPlayer(GameState state, PlayerState player)
    {
        var zone = WillowCreekWorld.GetZone(player.Zone);
        var colliders = ZoneCollision.GetColliders(zone, state);
        var (sx, sy) = ZoneCollision.NearestFree(zone, player.WorldX - 1.0f, player.WorldY + 0.4f, colliders);
        state.Sidekick.Zone = player.Zone;
        state.Sidekick.Via = null;
        state.Sidekick.WorldX = sx;
        state.Sidekick.WorldY = sy;
        state.Sidekick.Facing = player.Facing;
    }

    /// <summary>Everybody comes to watch the first time. A rematch goes straight to the fight.</summary>
    private static void ChallengeRocco(GameState state, PlayerState player, List<SimSoundEvent> events)
    {
        if (StoryPlan.Played(state, SceneId.OnTheRoof)) CombatSystem.StartEncounter(state, CombatEncounterId.RooftopShowdown, player.PlayerId, events);
        else SceneDirector.Start(state, SceneId.OnTheRoof, player.PlayerId);
    }

    /// <summary>The first time in is a scene. After a knockout it goes straight back to the fight.</summary>
    private static void GoIntoTheShed(GameState state, PlayerState player, List<SimSoundEvent> events)
    {
        if (StoryPlan.Played(state, SceneId.InsideTheShed)) CombatSystem.StartEncounter(state, CombatEncounterId.GangHangoutRaid, player.PlayerId, events);
        else SceneDirector.Start(state, SceneId.InsideTheShed, player.PlayerId);
    }

    private static void InteractWithNpc(GameState state, PlayerState player, NpcId id, List<SimSoundEvent> events)
    {
        var npc = state.Npcs.First(n => n.Id == id);
        if (!npc.TalkedToday)
        {
            npc.TalkedToday = true;
            if (!RomanceSystem.IsCandidate(id)) SchoolLifeSystems.AddFriendship(state, id, 10, events);
            SkillSystem.AwardXp(state, SkillId.Charm, 8, events);
        }

        // Co-op players share their friends, but each of them has to say good morning to a sweetheart.
        if (RomanceSystem.IsCandidate(id)) RomanceSystem.Chat(state, player.PlayerId, id, events);

        var alibiFirst = id == NpcId.UncleLou && !state.JanitorAlibiUsedToday && state.Suspicion > 5f;
        if (!alibiFirst && StoryPlan.TrainingWith(state, id) is { } training)
        {
            SceneDirector.Start(state, training, player.PlayerId);
            events.Add(SimSoundEvent.Interact);
            return;
        }

        // Danny follows a solo player everywhere, but what he found is up on the roof.
        if (StoryPlan.LeadWith(state, id) is { } lead && (id != NpcId.Danny || player.Zone == ZoneId.Rooftop))
        {
            SceneDirector.Start(state, lead, player.PlayerId);
            events.Add(SimSoundEvent.Interact);
            return;
        }

        var pages = new List<string>();
        switch (id)
        {
            case NpcId.UncleLou:
                if (CaseBoard.CanComplete(state, MilestoneId.HandlerBriefing))
                {
                    SceneDirector.Start(state, SceneId.PelicanBriefing, player.PlayerId);
                    events.Add(SimSoundEvent.Interact);
                    return;
                }
                else if (StoryPlan.IsReady(state, MilestoneId.SchoolFairFinale))
                {
                    pages.Add(StoryPlan.Played(state, SceneId.VipersShow)
                        ? "They're all still in there, kid. So get back in there. I'll follow you as soon as I've stopped dripping."
                        : "The fair's open. I'm going in as a janitor. Meet me at the arch in the Courtyard. Try to look like somebody who wants candyfloss.");
                }
                else if (StoryPlan.SettingUpIsDue(state))
                {
                    pages.Add("That young lady with the clipboard has given me a job. Come to the arch in the Courtyard, kid. There are lanterns to put up.");
                }
                else if (StoryPlan.WaitsForTomorrow(state, MilestoneId.SchoolFairFinale))
                {
                    pages.Add("The fair opens tomorrow, kid, and so do we. Get some sleep. I'll be the one with the mop.");
                }
                else if (!state.JanitorAlibiUsedToday && state.Suspicion > 5f)
                {
                    state.JanitorAlibiUsedToday = true;
                    var alibiDrop = SchoolLifeSystems.HasFriendshipPerk(state, NpcId.UncleLou) ? 20f : 15f;
                    SuspicionSystem.Reduce(state, alibiDrop);
                    AddCallout(state, player.Zone, player.WorldX, player.WorldY - 0.5f, $"-{(int)alibiDrop} Suspicion", "#7FD87E");
                    pages.Add($"Relax, I told the front office you were helping me wax the gym floor. That cooled Suspicion down by {(int)alibiDrop}.");
                    pages.Add("Remember: no rush on the case. Take as many days as you need to train up and make friends.");
                }
                else
                {
                    pages.Add(CampusChatter.LineFor(state, player.PlayerId, id) ?? "Acting natural? Good. Kids nowadays love... uh... doing homework and respecting floor wax, right?");
                }
                break;

            case NpcId.MsMercer:
                if (CaseBoard.CanComplete(state, MilestoneId.CaughtCheating))
                {
                    SceneDirector.Start(state, SceneId.PopQuiz, player.PlayerId);
                    events.Add(SimSoundEvent.Interact);
                    return;
                }
                else if (StoryPlan.MercerIsDue(state) || StoryPlan.TermExamIsDue(state))
                {
                    SceneDirector.Start(state, StoryPlan.MercerIsDue(state) ? SceneId.MercerKnows : SceneId.EmptySeat, player.PlayerId);
                    events.Add(SimSoundEvent.Interact);
                    return;
                }
                else
                {
                    SkillSystem.AwardXp(state, SkillId.Academics, 10, events);
                    AddCallout(state, player.Zone, player.WorldX, player.WorldY - 0.5f, "+10 Academics", "#7EC8E3");
                    RomanceTalk.Open(state, player.PlayerId, npc);
                    events.Add(SimSoundEvent.Interact);
                    return;
                }

            case NpcId.Danny:
                if (CaseBoard.CanComplete(state, MilestoneId.CoverForSidekick))
                {
                    SceneDirector.Start(state, SceneId.TakeTheHeat, player.PlayerId);
                    events.Add(SimSoundEvent.Interact);
                    return;
                }
                else if (StoryPlan.LunchIsDue(state) && player.Zone != ZoneId.Courtyard)
                {
                    // He follows a solo player around, and stands next to them when they wake up.
                    pages = ["Lunch! Bleachers! The ones in the courtyard. I've got photos to show you AND a sandwich."];
                }
                else if (StoryPlan.LunchIsDue(state))
                {
                    SceneDirector.Start(state, SceneId.BleachersLunch, player.PlayerId);
                    events.Add(SimSoundEvent.Interact);
                    return;
                }
                else if (StoryPlan.BenchIsDue(state))
                {
                    SceneDirector.Start(state, SceneId.FullBench, player.PlayerId);
                    events.Add(SimSoundEvent.Interact);
                    return;
                }
                else if (StoryPlan.LeadWith(state, NpcId.Danny) != null)
                {
                    pages.Add("I've got something! Well, my camera has. It's up on the roof, by the lookout rail. Come and see!");
                }
                else
                {
                    var boost = state.Sidekick.Recruited ? 12 : 8;
                    SkillSystem.AwardXp(state, SkillId.Investigation, boost, events);
                    AddCallout(state, player.Zone, player.WorldX, player.WorldY - 0.5f, $"+{boost} Investigation", "#E8B854");
                    pages.Add(CampusChatter.LineFor(state, player.PlayerId, id) ?? "My camera lens spots red-chalk smudges from fifty paces. Check lockers, roof vents, and the lookout rail for extra clues!");
                }
                break;

            case NpcId.Rocco:
                if (StoryPlan.IsReady(state, MilestoneId.EarlyBullyBeatdown))
                {
                    SceneDirector.Start(state, SceneId.RoccoShakedown, player.PlayerId);
                    events.Add(SimSoundEvent.Interact);
                    return;
                }
                else if (StoryPlan.IsReady(state, MilestoneId.RooftopShowdown) && player.Zone == ZoneId.Rooftop)
                {
                    ChallengeRocco(state, player, events);
                    return;
                }
                else if (StoryPlan.IsReady(state, MilestoneId.GangLeaderLead))
                {
                    GoIntoTheShed(state, player, events);
                    return;
                }
                else if (StoryPlan.WaitsForTomorrow(state, MilestoneId.EarlyBullyBeatdown))
                {
                    pages.Add("Not today, new kid. I've got practice, and I like to give people a full night to worry about it.");
                }
                else if (StoryPlan.WaitsForTomorrow(state, MilestoneId.RooftopShowdown))
                {
                    pages.Add("Look at you, all trained up. Roof. Tomorrow. Eat something first - I'm not fighting anyone on an empty stomach.");
                }
                else if (CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.GangLeaderLead))
                {
                    SkillSystem.AwardXp(state, SkillId.Combat, 14, events);
                    AddCallout(state, player.Zone, player.WorldX, player.WorldY - 0.5f, "+14 Combat", "#F28C52");
                    pages.Add(CampusChatter.LineFor(state, player.PlayerId, id) ?? (CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.SchoolFairFinale)
                        ? "I held a gate. For the POLICE. My mum's told the whole street. I'm writing one about it. It's already twenty-three syllables."
                        : "If there's a gate at this fair, I'm holding it. I've been practising on my wardrobe."));
                }
                else if (CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.RooftopShowdown))
                {
                    SkillSystem.AwardXp(state, SkillId.Combat, 14, events);
                    AddCallout(state, player.Zone, player.WorldX, player.WorldY - 0.5f, "+14 Combat", "#F28C52");
                    pages.Add(CampusChatter.LineFor(state, player.PlayerId, id) ?? "Autumn wind blows fierce / A rival becomes a friend / Go bust Viper's shed! ...I wrote that haiku for you.");
                }
                else
                {
                    pages.Add(CampusChatter.LineFor(state, player.PlayerId, id) ?? "I heard you're training for a rematch. Good. I don't want it to be boring. Take your time. Stretch.");
                }
                break;

            case NpcId.MrPembrook:
                if (state.Clock.IsCurfew && !CurfewWalk.HasPass(state, player.PlayerId))
                {
                    SuspicionSystem.Add(state, 12f, "Spotted by Dorm Warden Pembrook after curfew", events);
                    pages.Add("*Yawn* ...It is past 22:00, student! Back to Dorm Room 204 immediately, or I am logging a formal slip!");
                }
                else
                {
                    RomanceTalk.Open(state, player.PlayerId, npc);
                    events.Add(SimSoundEvent.Interact);
                    return;
                }
                break;

            case NpcId.Clara:
            case NpcId.Julian:
                RomanceTalk.Open(state, player.PlayerId, npc);
                events.Add(SimSoundEvent.Interact);
                return;

            case NpcId.Tessa when StoryPlan.TessaIsCross(state):
                pages.Add("We're shut. For detectives, we're VERY shut. Come back tomorrow, and bring an apology. I accept cash.");
                break;

            case NpcId.Tessa:
                SkillSystem.AwardXp(state, SkillId.Charm, 10, events);
                AddCallout(state, player.Zone, player.WorldX, player.WorldY - 0.5f, "+10 Charm", "#F5A3C7");
                SchoolLifeSystems.OpenBlackMarket(state, player.PlayerId);
                events.Add(SimSoundEvent.Interact);
                return;

            case NpcId.Nadia:
                if (StoryPlan.BandPracticeIsDue(state))
                {
                    SceneDirector.Start(state, SceneId.BandPractice, player.PlayerId);
                    events.Add(SimSoundEvent.Interact);
                    return;
                }
                if (StoryPlan.FairScene(state) == SceneId.SettingUp)
                {
                    SceneDirector.Start(state, SceneId.SettingUp, player.PlayerId);
                    events.Add(SimSoundEvent.Interact);
                    return;
                }
                SkillSystem.AwardXp(state, SkillId.Charm, 12, events);
                AddCallout(state, player.Zone, player.WorldX, player.WorldY - 0.5f, "+12 Charm", "#F5A3C7");
                if (player.Zone == ZoneId.MusicRoom && MusicSystem.IsFree(state))
                {
                    pages.Add(Recitals.WhyNot(state) == null
                        ? "We're READY. I can hear it. Pick a song, and I'll go and knock on every door in this school. Twice."
                        : state.Music.Readiness >= MusicSystem.ReadyForRecital
                            ? "We're ready for a recital. We just need the school to stop being busy. Fridays and Saturdays are best, after five."
                            : "One song a day. That's all I ask. It doesn't have to be good. It has to be again tomorrow.");
                    var (nadia, organiser, face) = SceneCast.KnownAs(state, npc);
                    OpenDialogue(state, player.PlayerId, SceneCast.KeyOf(state, id), new(nadia, organiser, face), pages);
                    GetDialogue(state, player.PlayerId)!.Then = ActivityKind.SongPicker;
                    events.Add(SimSoundEvent.Interact);
                    return;
                }
                pages.Add(StoryPlan.IsReady(state, MilestoneId.SchoolFairFinale)
                    ? "It's OPEN! It's open and there's a QUEUE! Go in, go in, through the arch! And keep an eye out for him!"
                    : CampusChatter.LineFor(state, player.PlayerId, id) ?? (CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.SchoolFairFinale)
                        ? "Nine booths, four hundred visitors and one arrest. I've started the list for next year. It's going to need more string."
                        : "The Autumn School Fair booths are almost up by the Courtyard Arch! Music Club and Student Council could really use an extra hand."));
                break;

            case NpcId.ViperCrane:
                pages.Add(CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.RooftopShowdown)
                    ? "You look like somebody with a question. Ask me anything! I love questions. They tell you so much about a person."
                    : StoryPlan.Played(state, SceneId.BandPractice)
                        ? "Thank you again for the posters. Everybody's looking at them. Is there anything you need? Anything at all?"
                        : "How's Dorm 204? Is the window still sticking? I'll have a word with somebody. If you ever need anything, ask for me.");
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(id), id, null);
        }

        var (name, role, look) = SceneCast.KnownAs(state, npc);
        OpenDialogue(state, player.PlayerId, SceneCast.KeyOf(state, id), new(name, role, look), pages);
        events.Add(SimSoundEvent.Interact);
    }

    private static void InteractWithProp(GameState state, PlayerState player, ZoneProp prop, List<SimSoundEvent> events)
    {
        var sidekickInvestBonus = state.Mode == MultiplayerMode.Solo && state.Sidekick.Recruited && state.Sidekick.Following ? 4 : 0;
        switch (prop.Kind)
        {
            case PropKind.Bed:
                if (StoryPlan.EveningScene(state) is { } evening) SceneDirector.Start(state, evening, player.PlayerId);
                else Sleep(state, player.PlayerId, events);
                return;

            case PropKind.StudyDesk:
                if (!SpendStamina(state, player, 12f, events)) return;
                var studyXp = SchoolLifeSystems.StudyLegitimately(state, player.PlayerId, prop.Label, events);
                AddCallout(state, player.Zone, prop.CenterX, prop.CenterY - 0.5f, $"+{studyXp} Academics", "#7EC8E3");
                return;

            case PropKind.TeacherPodium:
            case PropKind.HomeroomDesk:
                if (CaseBoard.CanComplete(state, MilestoneId.CaughtCheating)) SceneDirector.Start(state, SceneId.PopQuiz, player.PlayerId);
                else if (StoryPlan.TermExamIsDue(state)) SceneDirector.Start(state, SceneId.EmptySeat, player.PlayerId);
                else SchoolLifeSystems.StartExam(state, player.PlayerId);
                events.Add(SimSoundEvent.Interact);
                return;

            case PropKind.PunchingBag:
                if (!SpendStamina(state, player, 14f, events)) return;
                var roccoBoost = CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.RooftopShowdown) || SchoolLifeSystems.HasFriendshipPerk(state, NpcId.Rocco) ? 6 : 0;
                var bagMult = player.Zone == ZoneId.DormRoom ? DormCustomization.CombatXpMultiplier(state) : 1f;
                var xp = (int)MathF.Round((24 + roccoBoost) * bagMult);
                SkillSystem.AwardXp(state, SkillId.Combat, xp, events);
                AddCallout(state, player.Zone, prop.CenterX, prop.CenterY - 0.5f, $"+{xp} Combat", "#F28C52");
                AcademicRecordSystem.Earn(state, SubjectId.Conduct, 2f);
                state.ToastMessage = $"Worked the heavy bag (+{xp} Combat XP).";
                state.ToastTimer = 3f;
                events.Add(SimSoundEvent.Interact);
                return;

            case PropKind.ClueCorkboard:
                if (CaseBoard.CanComplete(state, MilestoneId.TransferArrival))
                {
                    CaseBoard.CompleteMilestone(state, MilestoneId.TransferArrival, player.PlayerId, events);
                    var active = CaseBoard.ActiveMilestone(state.CaseBoard);
                    Describe(state, player.PlayerId, "Disguised Clue Corkboard", "Act 1 Case Board",
                        [
                            $"Active Lead ({active.Order}/9): {active.Title} - {active.ObjectiveText}",
                            "Tip: Interact again (or press [G] in Dorm) to flip your Corkboard into a Band Poster before Mr. Pembrook's surprise inspections!"
                        ]);
                    events.Add(SimSoundEvent.Interact);
                    return;
                }
                if (StoryPlan.PinIsDue(state))
                {
                    SceneDirector.Start(state, SceneId.PinTheSuspect, player.PlayerId);
                    events.Add(SimSoundEvent.Interact);
                    return;
                }
                DormCustomization.ToggleCorkboardDisguise(state, player.PlayerId, events);
                return;

            case PropKind.Wardrobe:
                SuspicionSystem.Reduce(state, 6f);
                AddCallout(state, player.Zone, prop.CenterX, prop.CenterY - 0.4f, "-6 Suspicion", "#7FD87E");
                state.ToastMessage = "Straightened your Willow Creek uniform (-6 Suspicion).";
                state.ToastTimer = 3f;
                CharacterCustomization.Open(state, player.PlayerId);
                events.Add(SimSoundEvent.Interact);
                return;

            case PropKind.SecretStash:
                DormCustomization.ToggleSecretStash(state, player.PlayerId, events);
                return;

            case PropKind.DormPoster:
            case PropKind.DormRug:
            case PropKind.DormLamp:
            case PropKind.ChamomilePot when player.Zone == ZoneId.DormRoom:
            case PropKind.RecitalPoster:
            case PropKind.HonorRibbonShelf:
            case PropKind.BunnyCushion:
            case PropKind.FairyLights:
                SchoolLifeSystems.OpenDormEditor(state, player.PlayerId);
                events.Add(SimSoundEvent.Interact);
                return;

            case PropKind.TrophyCase:
                if (CaseBoard.AddClue(state, "chalk_dust_case", "Red Chalk Residue",
                    "Fine red chalk dust clings to the pried-open trophy latch - same chalk used by a campus syndicate.",
                    player.Zone, player.PlayerId, events))
                {
                    AddCallout(state, player.Zone, prop.CenterX, prop.CenterY - 0.5f, "Clue Found!", "#E8B854");
                    Describe(state, player.PlayerId, "Hallway Trophy Case", "Crime Scene",
                        ["The Mayor's Star Badge lived in here until Civic Day. The velvet cushion is empty, but there's bright red chalk dust on the latch. Somebody tried here first! Clue pinned."]);
                }
                else
                {
                    Describe(state, player.PlayerId, "Hallway Trophy Case", "Crime Scene",
                        ["Already dusted this latch for red chalk. Follow the trail to the Courtyard and Red Chalk Hangout!"]);
                }
                return;

            case PropKind.StudentLockers:
            case PropKind.AirVent:
            case PropKind.BoilerConsole:
                if (!SpendStamina(state, player, 10f, events)) return;
                SkillSystem.AwardXp(state, SkillId.Stealth, 20, events);
                SkillSystem.AwardXp(state, SkillId.Investigation, 12 + sidekickInvestBonus, events);
                AddCallout(state, player.Zone, prop.CenterX, prop.CenterY - 0.5f, "+20 Stealth", "#B695F8");
                if (prop.Kind == PropKind.AirVent &&
                    CaseBoard.AddClue(state, "vent_overheard", "Overheard Shed Password",
                        "Through the roof vent you caught Viper's goons arguing about moving 'the brass star' before the School Fair.",
                        player.Zone, player.PlayerId, events))
                {
                    state.ToastMessage = "Clue discovered through the roof air vent! (+Stealth / +Investigation)";
                }
                else
                {
                    state.ToastMessage = $"Practiced quiet snooping at {prop.Label} (+20 Stealth, +{12 + sidekickInvestBonus} Investigation).";
                }
                state.ToastTimer = 3.5f;
                events.Add(SimSoundEvent.Interact);
                return;

            case PropKind.LookoutRail when StoryPlan.LeadWith(state, NpcId.Danny) is { } lead:
                SceneDirector.Start(state, lead, player.PlayerId);
                events.Add(SimSoundEvent.Interact);
                return;

            case PropKind.LookoutRail:
            case PropKind.RedChalkGraffiti:
                if (!SpendStamina(state, player, 10f, events)) return;
                var invXp = 22 + sidekickInvestBonus;
                SkillSystem.AwardXp(state, SkillId.Investigation, invXp, events);
                AddCallout(state, player.Zone, prop.CenterX, prop.CenterY - 0.5f, $"+{invXp} Investigation", "#E8B854");
                state.ToastMessage = $"Logged fresh syndicate notes from {prop.Label} (+{invXp} Investigation).";
                state.ToastTimer = 3f;
                events.Add(SimSoundEvent.Interact);
                return;

            case PropKind.ClubSignboard:
            case PropKind.NoticeBoard:
                SchoolLifeSystems.OpenClubHub(state, player.PlayerId);
                events.Add(SimSoundEvent.Interact);
                return;

            case PropKind.JanitorCloset:
                Describe(state, player.PlayerId, "Janitor Closet", "Handler Drop",
                    ["Uncle Lou's spare mop buckets, walkie-talkie batteries, and a sticky note reading 'ACT LIKE A NORMAL TEENAGER - TALK ABOUT SKATEBOARDS'."]);
                events.Add(SimSoundEvent.Interact);
                return;

            case PropKind.VendingStash when StoryPlan.TessaIsCross(state):
                Describe(state, player.PlayerId, "Vending Stash", "Tessa's shop",
                    ["There's a sign on it. \"CLOSED. You know what you did.\" It should be open again tomorrow."]);
                events.Add(SimSoundEvent.Interact);
                return;

            case PropKind.VendingStash:
                SchoolLifeSystems.OpenBlackMarket(state, player.PlayerId);
                events.Add(SimSoundEvent.Interact);
                return;

            case PropKind.TrainingBench when player.Zone == ZoneId.Courtyard && StoryPlan.LunchIsDue(state):
                SceneDirector.Start(state, SceneId.BleachersLunch, player.PlayerId);
                events.Add(SimSoundEvent.Interact);
                return;

            case PropKind.TrainingBench when player.Zone == ZoneId.Courtyard && StoryPlan.BenchIsDue(state):
                SceneDirector.Start(state, SceneId.FullBench, player.PlayerId);
                events.Add(SimSoundEvent.Interact);
                return;

            case PropKind.TrainingBench:
                player.Stamina = Math.Min(player.MaxStamina, player.Stamina + 25f);
                SuspicionSystem.Reduce(state, 4f);
                AddCallout(state, player.Zone, prop.CenterX, prop.CenterY - 0.5f, "+25 Stamina", "#7FD87E");
                state.ToastMessage = "Took a quiet breather on the bench (+25 Stamina, -4 Suspicion).";
                state.ToastTimer = 3f;
                events.Add(SimSoundEvent.Interact);
                return;

            case PropKind.ShedGate:
                if (SkillSystem.PassesCheck(state, SkillId.Stealth, 3))
                {
                    state.WorldFlags.Add("shed_gate_unlocked");
                    AddCallout(state, player.Zone, prop.CenterX, prop.CenterY - 0.5f, "Gate Unlocked!", "#E8B854");
                    state.ToastMessage = "Picked the shed padlock with Stealth Lv 3! Step east into the Gang Hangout.";
                    state.ToastTimer = 4f;
                    events.Add(SimSoundEvent.ClueFound);
                }
                else
                {
                    Describe(state, player.PlayerId, "Locked Shed Gate", "Courtyard Hedge",
                        ["A heavy red-chalked padlock bars the boiler shed. Win Rocco's respect on the Rooftop (or reach Stealth Lv 3) to open it."]);
                    events.Add(SimSoundEvent.Error);
                }
                return;

            case PropKind.SparringMat:
                if (StoryPlan.IsReady(state, MilestoneId.RooftopShowdown))
                {
                    ChallengeRocco(state, player, events);
                }
                else
                {
                    if (!SpendStamina(state, player, 12f, events)) return;
                    var roccoBonus = CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.RooftopShowdown) ? 5 : 0;
                    var gain = 24 + roccoBonus;
                    SkillSystem.AwardXp(state, SkillId.Combat, gain, events);
                    AddCallout(state, player.Zone, prop.CenterX, prop.CenterY - 0.5f, $"+{gain} Combat", "#F28C52");
                    AcademicRecordSystem.Earn(state, SubjectId.Conduct, 2f);
                    state.ToastMessage = $"Shadow-boxed in the rooftop chalk ring (+{gain} Combat XP).";
                    state.ToastTimer = 3f;
                    events.Add(SimSoundEvent.Interact);
                }
                return;

            case PropKind.BadgeLockbox:
                if (StoryPlan.IsReady(state, MilestoneId.GangLeaderLead))
                {
                    GoIntoTheShed(state, player, events);
                }
                else if (StoryPlan.WaitsForTomorrow(state, MilestoneId.GangLeaderLead))
                {
                    Describe(state, player.PlayerId, "Viper's Lockbox", "Red Chalk Shed",
                        ["It's bolted shut, and there are voices right behind the wall. Better to find out who they belong to first."]);
                    events.Add(SimSoundEvent.Interact);
                }
                else
                {
                    Describe(state, player.PlayerId, "Viper's Lockbox", "Red Chalk Shed",
                        ["An empty velvet case, with a star-shaped dent in the cushion. The badge is on its way to the School Fair."]);
                    events.Add(SimSoundEvent.Interact);
                }
                return;

            case PropKind.FairgroundArch:
                if (StoryPlan.FairScene(state) is { } fair)
                {
                    SceneDirector.Start(state, fair, player.PlayerId);
                    events.Add(SimSoundEvent.Interact);
                }
                else if (StoryPlan.IsReady(state, MilestoneId.SchoolFairFinale))
                {
                    CombatSystem.StartEncounter(state, CombatEncounterId.SchoolFairFinale, player.PlayerId, events);
                }
                else if (state.WorldFlags.Contains("act1_complete"))
                {
                    Describe(state, player.PlayerId, "Autumn School Fair", "Case Closed!",
                        ["They've left the lanterns up. Somebody has written \"SAME TIME NEXT YEAR\" on the banner, in very organised handwriting."]);
                    events.Add(SimSoundEvent.Interact);
                }
                else if (StoryPlan.WaitsForTomorrow(state, MilestoneId.SchoolFairFinale))
                {
                    Describe(state, player.PlayerId, "School Fair Arch", "Autumn Fairgrounds",
                        ["The banner says \"OPENS TOMORROW!\" in very organised handwriting. Get some sleep. Tomorrow is going to be busy."]);
                    events.Add(SimSoundEvent.Interact);
                }
                else
                {
                    Describe(state, player.PlayerId, "School Fair Arch", "Autumn Fairgrounds",
                        ["Bunting and maze booths are being set up for the Willow Creek Autumn Fair. Uncover Viper's ledger in the Gang Hangout first!"]);
                    events.Add(SimSoundEvent.Interact);
                }
                return;

            case PropKind.DunkTank:
                if (state.Combat is { Active: true }) SchoolFairMaze.TriggerDunkTank(state, state.Combat, events);
                return;

            case PropKind.ConfettiCannon:
                if (state.Combat is { Active: true }) SchoolFairMaze.FireConfettiCannon(state, state.Combat, events, manual: true);
                return;

            case PropKind.WillowTree:
            case PropKind.FlowerPlanter:
            case PropKind.WaterTower:
            case PropKind.CrateBarricade:
            case PropKind.CottonCandyStall:
            case PropKind.FunhouseMirror:
            case PropKind.HomeroomChair:
            case PropKind.MopBucket:
            case PropKind.SideDoor:
            case PropKind.GardenBed:
                return;

            default:
                if (CozyLife.Interact(state, player, prop, events)) return;
                throw new ArgumentOutOfRangeException(nameof(prop.Kind), prop.Kind, null);
        }
    }

    private static bool SpendStamina(GameState state, PlayerState player, float cost, List<SimSoundEvent> events)
    {
        if (player.Stamina < cost)
        {
            state.ToastMessage = "Too tired! Rest on a bench, grab a Ginger Fizz, or sleep in Dorm Room 204.";
            state.ToastTimer = 3.5f;
            events.Add(SimSoundEvent.Error);
            return false;
        }
        player.Stamina -= cost;
        return true;
    }

    private static void HandleMidnightPassOut(GameState state, List<SimSoundEvent> events)
    {
        state.PassOutCount++;
        state.Clock.PassOutToMorning();
        state.Money = Math.Max(0, state.Money - Constants.PassOutFine);
        state.JanitorAlibiUsedToday = false;
        state.CurfewWarnedToday = false;
        var dorm = WillowCreekWorld.GetZone(ZoneId.DormRoom);
        for (var i = 0; i < state.Players.Count; i++)
        {
            var p = state.Players[i];
            p.Zone = ZoneId.DormRoom;
            p.WorldX = dorm.DefaultSpawnX + i * 1.1f;
            p.WorldY = dorm.DefaultSpawnY;
            p.Facing = Direction.S;
            p.Hp = MathF.Round(p.MaxHp * 0.8f);
            p.Stamina = MathF.Round(p.MaxStamina * 0.65f);
            p.PortalCooldown = Constants.PortalCooldownSeconds;
        }
        if (state.Sidekick.Recruited && state.Sidekick.Following) WarpSidekickNearPlayer(state, state.GetPlayer(0));
        foreach (var npc in state.Npcs) npc.TalkedToday = false;
        CurfewStealth.ResetForNewDay(state);
        SchoolLifeSystems.ResetForNewDay(state);
        DormCustomization.ApplyMorningBonuses(state);
        RefreshNpcSchedules(state);
        state.ActiveDialogueByPlayer.Clear();
        state.ZoneTransitionCounter++;
        state.ToastMessage = $"Midnight pass-out! Uncle Lou carried you to Dorm Room 204 (-${Constants.PassOutFine}, woke 08:00).";
        state.ToastTimer = 5f;
        events.Add(SimSoundEvent.Sleep);
    }

    public static void OpenDialogue(GameState state, int playerId, string who, SceneCast.Member member, List<string> pages) =>
        state.ActiveDialogueByPlayer[playerId] = new DialogueState { Who = who, Speaker = member.Name, Role = member.Role, Look = member.Look, Pages = pages };

    /// <summary>Tells a player about a thing they are looking at. It has a title but no face, because nobody is talking.</summary>
    public static void Describe(GameState state, int playerId, string title, string place, List<string> pages) =>
        state.ActiveDialogueByPlayer[playerId] = new DialogueState { Speaker = title, Role = place, Pages = pages };

    public static void AddCallout(GameState state, ZoneId zone, float x, float y, string text, string colorHex)
    {
        state.Callouts.Add(new FloatingCallout
        {
            Zone = zone,
            WorldX = x,
            WorldY = y,
            Text = text,
            ColorHex = colorHex
        });
    }

    private static float Dist(float x1, float y1, float x2, float y2)
    {
        var dx = x2 - x1;
        var dy = y2 - y1;
        return MathF.Sqrt(dx * dx + dy * dy);
    }
}
