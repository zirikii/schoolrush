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
        string p1Name = "Sam Reyes",
        string p2Name = "Jules Park")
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
            DormDecor =
            [
                new DormPlacement { Id = "starter_bed", Kind = PropKind.Bed, TileX = 2, TileY = 2, Facing = Direction.S },
                new DormPlacement { Id = "starter_desk", Kind = PropKind.StudyDesk, TileX = 5, TileY = 2, Facing = Direction.S },
                new DormPlacement { Id = "starter_corkboard", Kind = PropKind.ClueCorkboard, TileX = 8, TileY = 2, Facing = Direction.S }
            ],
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
            Name = string.IsNullOrWhiteSpace(p1Name) ? "Sam Reyes" : p1Name.Trim(),
            SpriteRow = 1,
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
                Name = string.IsNullOrWhiteSpace(p2Name) ? "Jules Park" : p2Name.Trim(),
                SpriteRow = 6,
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

        var prevHour = state.Clock.Hour;
        var soloTalking = state.Mode == MultiplayerMode.Solo && HasActiveDialogue(state, 0);
        if (!soloTalking)
        {
            state.Clock.Advance(dt, minutesPerSecond);
        }

        if (state.Clock.IsCurfew && !state.CurfewWarnedToday)
        {
            state.CurfewWarnedToday = true;
            state.ToastMessage = "22:00 Curfew! Return to Dorm Room 204 or Mr. Pembrook's patrols raise Suspicion.";
            state.ToastTimer = 5f;
        }

        if (state.Clock.IsPassOut)
        {
            HandleMidnightPassOut(state, events);
            return;
        }

        if (state.Clock.Hour != prevHour)
        {
            RefreshNpcSchedules(state);
        }

        foreach (var player in state.Players)
        {
            if (!player.IsConnected) continue;
            if (player.PortalCooldown > 0f) player.PortalCooldown = Math.Max(0f, player.PortalCooldown - dt);
            var input = inputs.TryGetValue(player.PlayerId, out var found) ? found : default;
            StepPlayer(state, player, input, dt, events);
        }

        StepSidekick(state, dt);
        CurfewStealth.Step(state, dt, events);
        SchoolLifeSystems.StepActiveSessions(state, dt);

        var activePlayers = state.Players.Where(p => p.IsConnected).ToList();
        var allSafe = activePlayers.All(p => WillowCreekWorld.GetZone(p.Zone).IsSafeZone);
        var anyOutCurfew = state.Clock.IsCurfew && activePlayers.Any(p => !WillowCreekWorld.GetZone(p.Zone).IsSafeZone);
        SuspicionSystem.Tick(state, dt, allSafe, anyOutCurfew, events);

        // Auto-unlock Milestone 6 once player finishes training at their own pace.
        if (CaseBoard.CanComplete(state, MilestoneId.TrainAndLevelUp))
        {
            CaseBoard.CompleteMilestone(state, MilestoneId.TrainAndLevelUp, state.LocalPlayerId, events);
            RefreshNpcSchedules(state);
        }
    }

    public static bool HasActiveDialogue(GameState state, int playerId) =>
        state.ActiveDialogueByPlayer.TryGetValue(playerId, out var dlg) && dlg != null;

    public static DialogueState? GetDialogue(GameState state, int playerId) =>
        state.ActiveDialogueByPlayer.TryGetValue(playerId, out var dlg) ? dlg : null;

    public static void ToggleSidekickFollow(GameState state)
    {
        if (state.Mode != MultiplayerMode.Solo || !state.Sidekick.Recruited) return;
        state.Sidekick.Following = !state.Sidekick.Following;
        if (state.Sidekick.Following)
        {
            var p = state.GetPlayer(0);
            WarpSidekickNearPlayer(state, p);
            state.ToastMessage = "Danny Okafor is following you (+15% Investigation XP).";
        }
        else
        {
            state.ToastMessage = "Danny Okafor returned to his usual campus spot.";
        }
        state.ToastTimer = 3.5f;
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
        var player = state.GetPlayer(playerId);
        var zone = WillowCreekWorld.GetZone(player.Zone);
        InteractablePrompt? best = null;
        var bestDist = Constants.InteractRadius;

        foreach (var npc in state.Npcs)
        {
            if (npc.Zone != player.Zone) continue;
            if (npc.Id == state.Sidekick.NpcId && state.Mode == MultiplayerMode.Solo && state.Sidekick.Recruited && state.Sidekick.Following)
                continue;
            var d = Dist(player.WorldX, player.WorldY, npc.WorldX, npc.WorldY);
            if (d < bestDist)
            {
                bestDist = d;
                best = new InteractablePrompt
                {
                    Label = $"[Space] Talk to {npc.Name}",
                    WorldX = npc.WorldX,
                    WorldY = npc.WorldY,
                    IsNpc = true,
                    NpcId = npc.Id
                };
            }
        }

        if (state.Mode == MultiplayerMode.Solo && state.Sidekick.Recruited && state.Sidekick.Following && state.Sidekick.Zone == player.Zone)
        {
            var d = Dist(player.WorldX, player.WorldY, state.Sidekick.WorldX, state.Sidekick.WorldY);
            if (d < bestDist)
            {
                bestDist = d;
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

        foreach (var prop in zone.Props)
        {
            if (!prop.Interactive) continue;
            if (prop.UnlocksOnFlag != null && state.WorldFlags.Contains(prop.UnlocksOnFlag)) continue;
            var d = Dist(player.WorldX, player.WorldY, prop.CenterX, prop.CenterY);
            if (d < bestDist + 0.35f)
            {
                bestDist = d;
                best = new InteractablePrompt
                {
                    Label = $"[Space] {prop.Label}",
                    WorldX = prop.CenterX,
                    WorldY = prop.CenterY,
                    PropId = prop.Id
                };
            }
        }

        return best;
    }

    public static void Interact(GameState state, int playerId, List<SimSoundEvent> events)
    {
        if (state.ActiveDialogueByPlayer.TryGetValue(playerId, out var active) && active != null)
        {
            if (active.HasMore)
            {
                active.PageIndex++;
                events.Add(SimSoundEvent.DialogueAdvance);
            }
            else
            {
                state.ActiveDialogueByPlayer[playerId] = null;
                events.Add(SimSoundEvent.DialogueAdvance);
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

        if (prompt.PropId != null)
        {
            var zone = WillowCreekWorld.GetZone(player.Zone);
            var prop = zone.Props.FirstOrDefault(p => p.Id == prompt.PropId);
            if (prop != null) InteractWithProp(state, player, prop, events);
        }
    }

    public static void RefreshNpcSchedules(GameState state)
    {
        foreach (var npc in state.Npcs)
        {
            var slot = WillowCreekWorld.ScheduledPlacement(npc.Id, state);
            npc.Zone = slot.Zone;
            npc.WorldX = slot.X;
            npc.WorldY = slot.Y;
            npc.Facing = slot.Facing;
        }
    }

    private static void StepPlayer(GameState state, PlayerState player, RpgInputState input, float dt, List<SimSoundEvent> events)
    {
        if (SchoolLifeSystems.HasActiveSession(state, player.PlayerId)) return;

        if (input.InteractPressed)
        {
            Interact(state, player.PlayerId, events);
            return;
        }

        if (HasActiveDialogue(state, player.PlayerId)) return;

        player.IsSneaking = input.Sneak;
        var dx = (input.Right ? 1f : 0f) - (input.Left ? 1f : 0f);
        var dy = (input.Down ? 1f : 0f) - (input.Up ? 1f : 0f);
        var moving = dx != 0f || dy != 0f;

        if (moving)
        {
            var len = MathF.Sqrt(dx * dx + dy * dy);
            dx /= len;
            dy /= len;
            var sprinting = !player.IsSneaking && input.Sprint && player.Stamina > 2f;
            var speed = player.IsSneaking
                ? Constants.PlayerWalkSpeed * 0.62f
                : (sprinting ? Constants.PlayerSprintSpeed : Constants.PlayerWalkSpeed);
            if (sprinting) player.Stamina = Math.Max(0f, player.Stamina - Constants.SprintStaminaPerSec * dt);
            else player.Stamina = Math.Min(player.MaxStamina, player.Stamina + Constants.StaminaRegenPerSec * 0.45f * dt);

            var zone = WillowCreekWorld.GetZone(player.Zone);
            var colliders = ZoneCollision.GetColliders(zone, state);
            (player.WorldX, player.WorldY) = ZoneCollision.Move(zone, player.WorldX, player.WorldY, dx * speed * dt, dy * speed * dt, colliders);
            player.WalkPhase += dt * (sprinting ? 12f : 8.5f);
            player.Facing = Math.Abs(dx) >= Math.Abs(dy)
                ? (dx > 0 ? Direction.E : Direction.W)
                : (dy > 0 ? Direction.S : Direction.N);

            if (player.PortalCooldown <= 0f)
            {
                var footBox = WorldGeometry.FootBox(player.WorldX, player.WorldY);
                foreach (var portal in zone.Portals)
                {
                    if (footBox.Intersects(portal.TriggerRect))
                    {
                        TryTransferZone(state, player, portal, events);
                        break;
                    }
                }
            }
        }
        else
        {
            player.Stamina = Math.Min(player.MaxStamina, player.Stamina + Constants.StaminaRegenPerSec * dt);
        }
    }

    private static void StepSidekick(GameState state, float dt)
    {
        if (state.Mode != MultiplayerMode.Solo || !state.Sidekick.Recruited || !state.Sidekick.Following) return;
        var p1 = state.GetPlayer(0);
        if (state.Sidekick.Zone != p1.Zone)
        {
            WarpSidekickNearPlayer(state, p1);
            return;
        }
        var d = Dist(state.Sidekick.WorldX, state.Sidekick.WorldY, p1.WorldX, p1.WorldY);
        if (d <= 1.35f) return;

        var zone = WillowCreekWorld.GetZone(state.Sidekick.Zone);
        var colliders = ZoneCollision.GetColliders(zone, state);
        var nav = ZoneCollision.NavGrid(zone, colliders);
        var (wx, wy) = ZoneCollision.NextWaypoint(zone, nav, state.Sidekick.WorldX, state.Sidekick.WorldY, p1.WorldX, p1.WorldY);
        var dx = wx - state.Sidekick.WorldX;
        var dy = wy - state.Sidekick.WorldY;
        var len = MathF.Sqrt(dx * dx + dy * dy);
        if (len < 0.001f) return;
        var step = Math.Min(len, Constants.SidekickSpeed * dt);
        (state.Sidekick.WorldX, state.Sidekick.WorldY) = ZoneCollision.Move(
            zone, state.Sidekick.WorldX, state.Sidekick.WorldY, dx / len * step, dy / len * step, colliders);
        state.Sidekick.WalkPhase += dt * 8.5f;
        state.Sidekick.Facing = Math.Abs(dx) >= Math.Abs(dy)
            ? (dx > 0 ? Direction.E : Direction.W)
            : (dy > 0 ? Direction.S : Direction.N);
    }

    private static void WarpSidekickNearPlayer(GameState state, PlayerState player)
    {
        var zone = WillowCreekWorld.GetZone(player.Zone);
        var colliders = ZoneCollision.GetColliders(zone, state);
        var (sx, sy) = ZoneCollision.NearestFree(zone, player.WorldX - 1.0f, player.WorldY + 0.4f, colliders);
        state.Sidekick.Zone = player.Zone;
        state.Sidekick.WorldX = sx;
        state.Sidekick.WorldY = sy;
        state.Sidekick.Facing = player.Facing;
    }

    private static void InteractWithNpc(GameState state, PlayerState player, NpcId id, List<SimSoundEvent> events)
    {
        var npc = state.Npcs.First(n => n.Id == id);
        if (!npc.TalkedToday)
        {
            npc.TalkedToday = true;
            SchoolLifeSystems.AddFriendship(state, id, 10, events);
            SkillSystem.AwardXp(state, SkillId.Charm, 8, events);
        }

        var pages = new List<string>();
        switch (id)
        {
            case NpcId.UncleLou:
                if (CaseBoard.CanComplete(state, MilestoneId.HandlerBriefing))
                {
                    CaseBoard.AddClue(state, "badge_stolen", "Stolen Mayor's Star Badge",
                        "Chief Vance's solid-brass badge vanished from the trophy case during Civic Day. Red chalk dust was left behind.",
                        player.Zone, player.PlayerId, events);
                    CaseBoard.CompleteMilestone(state, MilestoneId.HandlerBriefing, player.PlayerId, events);
                    pages.Add("Psst! Over here, kid - don't look directly at the mop! Code phrase: The Pelican Sweeps at Noon.");
                    pages.Add("Chief Vance is losing her mind. Whoever swiped her Mayor's Star Badge left red chalk dust in the hallway trophy case.");
                    pages.Add("Keep your Suspicion under 100, attend Ms. Mercer's Homeroom 2B so you blend in, and pin every lead to your Dorm corkboard!");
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
                    pages.Add("Acting natural? Good. Kids nowadays love... uh... doing homework and respecting floor wax, right?");
                }
                break;

            case NpcId.MsMercer:
                if (CaseBoard.CanComplete(state, MilestoneId.CaughtCheating))
                {
                    CaseBoard.AddClue(state, "mercer_probation", "Front-Row Probation",
                        "Ms. Mercer caught your sloppy crib-sheet on quadratic equations. She's watching you, but hinted a gang is intimidating students.",
                        player.Zone, player.PlayerId, events);
                    SuspicionSystem.Add(state, 15f, "Caught peeking at crib notes in Homeroom 2B", events);
                    SkillSystem.AwardXp(state, SkillId.Academics, 18, events);
                    CaseBoard.CompleteMilestone(state, MilestoneId.CaughtCheating, player.PlayerId, events);
                    pages.Add("Ah, our new transfer student! And... is that an algebra formula scribbled on your wrist in precinct marker?");
                    pages.Add("Front-row probation starts today (+15 Suspicion). Still, you don't look like the Red Chalk troublemakers harassing my sophomores.");
                    pages.Add("Speak with Danny Okafor over by the desks - he looks rattled about something.");
                }
                else
                {
                    SkillSystem.AwardXp(state, SkillId.Academics, 10, events);
                    AddCallout(state, player.Zone, player.WorldX, player.WorldY - 0.5f, "+10 Academics", "#7EC8E3");
                    pages.Add("Keep studying at your desk and your cover will stay spotless. Honest work beats clumsy shortcuts.");
                }
                break;

            case NpcId.Danny:
                if (CaseBoard.CanComplete(state, MilestoneId.CoverForSidekick))
                {
                    var smooth = SkillSystem.PassesCheck(state, SkillId.Charm, 2);
                    if (!smooth) SuspicionSystem.Add(state, 10f, "Took the blame for Danny's contraband zine", events);
                    CaseBoard.AddClue(state, "locker_whisper", "Locker Drop-Off Tip",
                        "Danny saw varsity bully Rocco Kowalski guarding locker notes in the Courtyard after lunch.",
                        player.Zone, player.PlayerId, events);
                    state.Sidekick.Recruited = true;
                    if (state.Mode == MultiplayerMode.Solo)
                    {
                        state.Sidekick.Following = true;
                        WarpSidekickNearPlayer(state, player);
                    }
                    CaseBoard.CompleteMilestone(state, MilestoneId.CoverForSidekick, player.PlayerId, events);
                    pages.Add(smooth
                        ? "Whoa, you charmed Ms. Mercer right off my trail without even raising suspicion! You're a legend!"
                        : "You took the heat for my photo zine?! Nobody's ever stuck their neck out for me like that!");
                    pages.Add("Count me in as your campus sidekick! Press [R] anytime in Solo to have me follow or wait.");
                    pages.Add("Real tip: I saw Rocco Kowalski shaking down lockers and boasting in the Courtyard. Watch your chin!");
                }
                else
                {
                    var boost = state.Sidekick.Recruited ? 12 : 8;
                    SkillSystem.AwardXp(state, SkillId.Investigation, boost, events);
                    AddCallout(state, player.Zone, player.WorldX, player.WorldY - 0.5f, $"+{boost} Investigation", "#E8B854");
                    pages.Add("My camera lens spots red-chalk smudges from fifty paces. Check lockers, roof vents, and the lookout rail for extra clues!");
                }
                break;

            case NpcId.Rocco:
                if (CaseBoard.CanComplete(state, MilestoneId.EarlyBullyBeatdown))
                {
                    CaseBoard.AddClue(state, "rocco_turf", "Rocco's Courtyard Ambush",
                        "Rocco floored you in two seconds flat - he's tough, honor-bound, and spars on the Rooftop every afternoon.",
                        player.Zone, player.PlayerId, events);
                    player.Hp = Math.Max(20f, player.Hp - 45f);
                    SkillSystem.AwardXp(state, SkillId.Combat, 15, events);
                    CaseBoard.CompleteMilestone(state, MilestoneId.EarlyBullyBeatdown, player.PlayerId, events);
                    RefreshNpcSchedules(state);
                    pages.Add("Hey, transfer! Think you can poke around MY courtyard lockers? Taste the Willow Creek Double-Noogie!");
                    pages.Add("*WHAM!* ...Whoa, okay, you took a tumble. Train up at your dorm punching bag and meet me on the Rooftop when you're actually strong!");
                    pages.Add("Hint: Reach Combat Lv 2 AND Investigation or Stealth Lv 2 - take as many days as you want.");
                }
                else if (CaseBoard.CanComplete(state, MilestoneId.RooftopShowdown) && player.Zone == ZoneId.Rooftop)
                {
                    CompleteRooftopShowdown(state, player, events, pages);
                }
                else if (CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.RooftopShowdown))
                {
                    SkillSystem.AwardXp(state, SkillId.Combat, 14, events);
                    AddCallout(state, player.Zone, player.WorldX, player.WorldY - 0.5f, "+14 Combat", "#F28C52");
                    pages.Add("Autumn wind blows fierce / A rival becomes a friend / Go bust Viper's shed! ...I wrote that haiku for you.");
                }
                else
                {
                    pages.Add("Not ready for a Rooftop rematch yet, transfer! Punch that heavy bag until Combat hits Lv 2 and sharpen your detective skills!");
                }
                break;

            case NpcId.MrPembrook:
                if (state.Clock.IsCurfew)
                {
                    SuspicionSystem.Add(state, 12f, "Spotted by Dorm Warden Pembrook after curfew", events);
                    pages.Add("*Yawn* ...It is past 22:00, student! Back to Dorm Room 204 immediately, or I am logging a formal slip!");
                }
                else
                {
                    pages.Add("Lights out at 22:00 sharp. And keep your dorm desk tidy - I conduct surprise inspections whenever my tea runs cold.");
                }
                break;

            case NpcId.Tessa:
                SkillSystem.AwardXp(state, SkillId.Charm, 10, events);
                AddCallout(state, player.Zone, player.WorldX, player.WorldY - 0.5f, "+10 Charm", "#F5A3C7");
                SchoolLifeSystems.OpenBlackMarket(state, player.PlayerId);
                events.Add(SimSoundEvent.Interact);
                return;

            case NpcId.Nadia:
                SkillSystem.AwardXp(state, SkillId.Charm, 12, events);
                AddCallout(state, player.Zone, player.WorldX, player.WorldY - 0.5f, "+12 Charm", "#F5A3C7");
                pages.Add("The Autumn School Fair booths are almost up by the Courtyard Arch! Music Club and Student Council could really use an extra hand.");
                if (CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.GangLeaderLead))
                {
                    pages.Add("Wait - Viper Crane just ran straight into the Fairground Maze clutching a velvet box! Head to the Fairground Arch!");
                }
                break;

            case NpcId.ViperCrane:
                if (CaseBoard.CanComplete(state, MilestoneId.SchoolFairFinale) && player.Zone == ZoneId.Courtyard)
                {
                    CompleteSchoolFairFinale(state, player, events, pages);
                }
                else if (player.Zone == ZoneId.GangHangout)
                {
                    pages.Add("Well, well - the transfer kid sniffed out the Red Chalk Shed. Check my lockbox if you dare; the real show is at the School Fair!");
                }
                else
                {
                    pages.Add("Stay out of Red Chalk business, rookie.");
                }
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(id), id, null);
        }

        OpenDialogue(state, player.PlayerId, npc.Name, npc.Role, npc.SpriteRow, pages);
        events.Add(SimSoundEvent.Interact);
    }

    private static void InteractWithProp(GameState state, PlayerState player, ZoneProp prop, List<SimSoundEvent> events)
    {
        var sidekickInvestBonus = state.Mode == MultiplayerMode.Solo && state.Sidekick.Recruited && state.Sidekick.Following ? 4 : 0;
        switch (prop.Kind)
        {
            case PropKind.Bed:
                Sleep(state, player.PlayerId, events);
                return;

            case PropKind.StudyDesk:
                if (!SpendStamina(state, player, 12f, events)) return;
                var studyXp = SchoolLifeSystems.StudyLegitimately(state, player.PlayerId, prop.Label, events);
                AddCallout(state, player.Zone, prop.CenterX, prop.CenterY - 0.5f, $"+{studyXp} Academics", "#7EC8E3");
                return;

            case PropKind.TeacherPodium:
            case PropKind.HomeroomDesk:
                SchoolLifeSystems.StartExam(state, player.PlayerId);
                events.Add(SimSoundEvent.Interact);
                return;

            case PropKind.PunchingBag:
                if (!SpendStamina(state, player, 14f, events)) return;
                var roccoBoost = CaseBoard.IsCompleted(state.CaseBoard, MilestoneId.RooftopShowdown) || SchoolLifeSystems.HasFriendshipPerk(state, NpcId.Rocco) ? 6 : 0;
                var bagMult = player.Zone == ZoneId.DormRoom ? DormCustomization.CombatXpMultiplier(state) : 1f;
                var xp = (int)MathF.Round((24 + roccoBoost) * bagMult);
                SkillSystem.AwardXp(state, SkillId.Combat, xp, events);
                AddCallout(state, player.Zone, prop.CenterX, prop.CenterY - 0.5f, $"+{xp} Combat", "#F28C52");
                state.ToastMessage = $"Worked the heavy bag (+{xp} Combat XP).";
                state.ToastTimer = 3f;
                events.Add(SimSoundEvent.Interact);
                return;

            case PropKind.ClueCorkboard:
                if (CaseBoard.CanComplete(state, MilestoneId.TransferArrival))
                {
                    CaseBoard.CompleteMilestone(state, MilestoneId.TransferArrival, player.PlayerId, events);
                    var active = CaseBoard.ActiveMilestone(state.CaseBoard);
                    OpenDialogue(state, player.PlayerId, "Disguised Clue Corkboard", "Act 1 Case Board", player.SpriteRow,
                        [
                            $"Active Lead ({active.Order}/9): {active.Title} - {active.ObjectiveText}",
                            "Tip: Interact again (or press [G] in Dorm) to flip your Corkboard into a Band Poster before Mr. Pembrook's surprise inspections!"
                        ]);
                    events.Add(SimSoundEvent.Interact);
                    return;
                }
                DormCustomization.ToggleCorkboardDisguise(state, player.PlayerId, events);
                return;

            case PropKind.Wardrobe:
                SuspicionSystem.Reduce(state, 6f);
                AddCallout(state, player.Zone, prop.CenterX, prop.CenterY - 0.4f, "-6 Suspicion", "#7FD87E");
                state.ToastMessage = "Straightened your Willow Creek blazer tie (-6 Suspicion).";
                state.ToastTimer = 3f;
                events.Add(SimSoundEvent.Interact);
                return;

            case PropKind.SecretStash:
                DormCustomization.ToggleSecretStash(state, player.PlayerId, events);
                return;

            case PropKind.DormPoster:
            case PropKind.DormRug:
            case PropKind.DormLamp:
                SchoolLifeSystems.OpenDormEditor(state, player.PlayerId);
                events.Add(SimSoundEvent.Interact);
                return;

            case PropKind.TrophyCase:
                if (CaseBoard.AddClue(state, "chalk_dust_case", "Red Chalk Residue",
                    "Fine red chalk dust clings to the pried-open trophy latch - same chalk used by a campus syndicate.",
                    player.Zone, player.PlayerId, events))
                {
                    AddCallout(state, player.Zone, prop.CenterX, prop.CenterY - 0.5f, "Clue Found!", "#E8B854");
                    OpenDialogue(state, player.PlayerId, "Hallway Trophy Case", "Crime Scene", player.SpriteRow,
                        ["The velvet cushion for Chief Vance's Mayor's Star Badge is empty - but there's bright red chalk dust on the latch! Clue pinned."]);
                }
                else
                {
                    OpenDialogue(state, player.PlayerId, "Hallway Trophy Case", "Crime Scene", player.SpriteRow,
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
                OpenDialogue(state, player.PlayerId, "Janitor Closet", "Handler Drop", 13,
                    ["Uncle Lou's spare mop buckets, walkie-talkie batteries, and a sticky note reading 'ACT LIKE A NORMAL TEENAGER - TALK ABOUT SKATEBOARDS'."]);
                events.Add(SimSoundEvent.Interact);
                return;

            case PropKind.VendingStash:
                SchoolLifeSystems.OpenBlackMarket(state, player.PlayerId);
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
                    OpenDialogue(state, player.PlayerId, "Locked Shed Gate", "Courtyard Hedge", player.SpriteRow,
                        ["A heavy red-chalked padlock bars the boiler shed. Win Rocco's respect on the Rooftop (or reach Stealth Lv 3) to open it."]);
                    events.Add(SimSoundEvent.Error);
                }
                return;

            case PropKind.SparringMat:
                if (CaseBoard.CanComplete(state, MilestoneId.RooftopShowdown))
                {
                    var pages = new List<string>();
                    CompleteRooftopShowdown(state, player, events, pages);
                    OpenDialogue(state, player.PlayerId, "Rocco Kowalski", "Rooftop Showdown", 11, pages);
                }
                else
                {
                    if (!SpendStamina(state, player, 12f, events)) return;
                    SkillSystem.AwardXp(state, SkillId.Combat, 24, events);
                    AddCallout(state, player.Zone, prop.CenterX, prop.CenterY - 0.5f, "+24 Combat", "#F28C52");
                    state.ToastMessage = "Shadow-boxed in the rooftop chalk ring (+24 Combat XP).";
                    state.ToastTimer = 3f;
                    events.Add(SimSoundEvent.Interact);
                }
                return;

            case PropKind.BadgeLockbox:
                if (CaseBoard.CanComplete(state, MilestoneId.GangLeaderLead))
                {
                    CaseBoard.AddClue(state, "fair_maze_map", "Viper's Fairground Ledger",
                        "Viper moved Chief Vance's badge out of the shed - his ledger marks a handoff inside the Courtyard School Fair Maze!",
                        player.Zone, player.PlayerId, events);
                    CaseBoard.CompleteMilestone(state, MilestoneId.GangLeaderLead, player.PlayerId, events);
                    RefreshNpcSchedules(state);
                    OpenDialogue(state, player.PlayerId, "Viper's Lockbox", "Breakthrough Lead", player.SpriteRow,
                        [
                            "Cracked the lockbox! Inside is a velvet badge case - empty - plus Viper's red-chalk map of the Courtyard School Fair Maze!",
                            "Viper Crane just bolted for the Courtyard Fairground Arch! Head back through the Courtyard and corner him!"
                        ]);
                }
                else
                {
                    OpenDialogue(state, player.PlayerId, "Viper's Lockbox", "Red Chalk Shed", player.SpriteRow,
                        ["The lockbox is already logged on your Case Board. Confront Viper Crane at the Courtyard School Fair Arch!"]);
                    events.Add(SimSoundEvent.Interact);
                }
                return;

            case PropKind.FairgroundArch:
                if (CaseBoard.CanComplete(state, MilestoneId.SchoolFairFinale))
                {
                    var pages = new List<string>();
                    CompleteSchoolFairFinale(state, player, events, pages);
                    OpenDialogue(state, player.PlayerId, "Autumn School Fair Finale", "Act 1 Climax", 7, pages);
                }
                else if (state.WorldFlags.Contains("act1_complete"))
                {
                    OpenDialogue(state, player.PlayerId, "Autumn School Fair", "Case Closed!", player.SpriteRow,
                        ["The School Fair banners flutter peacefully! Chief Vance's Mayor's Star Badge is safe, and Harbourview International Academy awaits in Act 2."]);
                    events.Add(SimSoundEvent.Interact);
                }
                else
                {
                    OpenDialogue(state, player.PlayerId, "School Fair Arch", "Autumn Fairgrounds", 0,
                        ["Bunting and maze booths are being set up for the Willow Creek Autumn Fair. Uncover Viper's ledger in the Gang Hangout first!"]);
                    events.Add(SimSoundEvent.Interact);
                }
                return;

            case PropKind.WillowTree:
            case PropKind.FlowerPlanter:
            case PropKind.WaterTower:
            case PropKind.CrateBarricade:
                return;

            default:
                throw new ArgumentOutOfRangeException(nameof(prop.Kind), prop.Kind, null);
        }
    }

    private static void CompleteRooftopShowdown(GameState state, PlayerState player, List<SimSoundEvent> events, List<string> pages)
    {
        CaseBoard.AddClue(state, "viper_shed", "Rocco's Shed Key",
            "After a clean Rooftop Showdown, Rocco handed over the hedge-gate key to Viper Crane's Red Chalk Hangout.",
            player.Zone, player.PlayerId, events);
        state.WorldFlags.Add("shed_gate_unlocked");
        SkillSystem.AwardXp(state, SkillId.Combat, 30, events);
        CaseBoard.CompleteMilestone(state, MilestoneId.RooftopShowdown, player.PlayerId, events);
        pages.Add("You actually countered my Willow Suplex?! *Bows dramatically* Nobody's stood toe-to-toe with me since sophomore year!");
        pages.Add("Take this rusty iron key - the real troublemaker is Victor 'Viper' Crane hiding in the boiler shed behind the Courtyard east hedge.");
        pages.Add("From now on, Brick Kowalski has your back! (Courtyard Shed Gate unlocked!)");
    }

    private static void CompleteSchoolFairFinale(GameState state, PlayerState player, List<SimSoundEvent> events, List<string> pages)
    {
        CaseBoard.AddClue(state, "badge_recovered", "Mayor's Star Badge Recovered",
            "Recovered Chief Harriet Vance's ceremonial badge inside the School Fair Maze with Uncle Lou, Danny, and Rocco!",
            player.Zone, player.PlayerId, events);
        CaseBoard.CompleteMilestone(state, MilestoneId.SchoolFairFinale, player.PlayerId, events);
        state.Money += 150;
        pages.Add("Viper Crane dashes through the funhouse mirrors - straight into Uncle Lou's runaway confetti cannon and Rocco's textbook clothesline!");
        pages.Add("Chief Harriet Vance's solid-brass Mayor's Star Badge lands squarely in your hand while Danny snaps the front-page photo!");
        pages.Add("ACT 1 COMPLETE! Willow Creek Boarding High is safe. Feel free to keep exploring, training, and hanging out - Act 2 (Harbourview Academy) awaits!");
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

    private static void OpenDialogue(GameState state, int playerId, string speaker, string role, int portraitRow, List<string> pages)
    {
        state.ActiveDialogueByPlayer[playerId] = new DialogueState
        {
            Speaker = speaker,
            Role = role,
            PortraitRow = portraitRow,
            Pages = pages,
            PageIndex = 0
        };
    }

    private static void AddCallout(GameState state, ZoneId zone, float x, float y, string text, string colorHex)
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
