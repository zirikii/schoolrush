using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// Full-screen Stardew-style RPG HUD & 6-tab Journal Menu (Case Board, Skills, People,
/// Campus Map, Dorm & Bag, Settings), rendered crisp via UiSkin and BodyFont.
/// </summary>
public sealed class RpgHud
{
    private readonly UiSkin _skin;

    private readonly PlayerSprites _players;
    private readonly DialoguePanel _talk;
    private readonly SceneHud _scenes;
    private readonly GardenScreen _garden;
    private readonly PlannerOverlay _planner;

    public RpgHud(UiSkin skin, PlayerSprites players, GardenScreen garden, PlannerOverlay planner)
    {
        _skin = skin;
        _players = players;
        _garden = garden;
        _planner = planner;
        _talk = new DialoguePanel(skin);
        _scenes = new SceneHud(skin, players, _talk);
    }

    /// <summary>All there is on screen while somebody plays: whoever has something to say about it.</summary>
    public void DrawAside(GameState state, Conversation conversation) => _talk.DrawAside(state, conversation);

    public void DrawWorldChrome(
        GameState state,
        GameSettings settings,
        Conversation conversation,
        InteractablePrompt? prompt,
        int mouseX,
        int mouseY,
        bool menuOpen,
        float time,
        CombatRenderer? combatRenderer = null)
    {
        if (state.Scene is { } scene)
        {
            _scenes.Draw(state, scene, settings, conversation, mouseX, mouseY, menuOpen, time);
            return;
        }
        DrawVitals(state, time);
        var inCombat = CombatSystem.IsInActiveCombat(state, state.LocalPlayerId);
        // The health bar of whoever is in charge goes across the top in a fight, right where the card would be.
        if (!inCombat) DrawStudentId(state);
        DrawObjectivePin(state);
        DrawClockAndChips(state);
        if (!inCombat) _planner.DrawBadge(state, settings, mouseX, mouseY, time);

        if (!inCombat && state.ToastMessage != null)
        {
            var toast = HudLayout.ToastBanner();
            _skin.TooltipCard(toast, false);
            _skin.HudText(UiSkin.Trim(state.ToastMessage, 64), toast.X + 14, toast.Y + 11, 1, UiSkin.Ink);
        }

        if (state.Act1Victory is { Showing: true })
        {
            combatRenderer?.DrawAct1Victory(state, mouseX, mouseY);
            return;
        }

        if (RpgSimulation.HasActiveDialogue(state, state.LocalPlayerId))
        {
            _talk.DrawTalk(state, settings, conversation, mouseX, mouseY, time);
        }
        else if (!menuOpen)
        {
            if (inCombat)
            {
                combatRenderer?.DrawCombatHud(state, mouseX, mouseY, time);
                _talk.DrawRemark(state, conversation);
            }
            else if (CurfewWalk.LineFor(state) != null) _talk.DrawAside(state, conversation);
            else
            {
                if (prompt != null)
                {
                    var pill = HudLayout.InteractPill();
                    _skin.TooltipCard(pill, true);
                    var tx = pill.CenterX - UiSkin.TextWidth(prompt.Label, 1) / 2;
                    _skin.HudText(prompt.Label, tx, pill.Y + 9, 1, UiSkin.Ink);
                }
                if (!_garden.DrawControls(state, prompt, mouseX, mouseY)) DrawHotbar(state, settings, mouseX, mouseY);
            }
        }
    }

    public void DrawMenu(GameState state, GameMenuState menu, GameSettings settings, int mouseX, int mouseY, bool muted)
    {
        _skin.Dim(0.52f);
        var window = HudLayout.MenuWindow();
        _skin.Window(window);

        MenuTab? hovered = null;
        for (var i = 0; i < GameMenuState.Tabs.Length; i++)
        {
            var tab = GameMenuState.Tabs[i];
            var rect = HudLayout.MenuTab(i);
            var isHover = rect.Contains(mouseX, mouseY);
            if (isHover) hovered = tab;
            _skin.IconTab(rect, MenuIcons.For(tab), menu.Tab == tab, isHover);
        }

        var body = HudLayout.MenuBody();
        switch (menu.Tab)
        {
            case MenuTab.CaseBoard: DrawCaseBoardTab(state, body); break;
            case MenuTab.Skills: DrawSkillsTab(state, body); break;
            case MenuTab.Relationships: DrawRelationshipsTab(state, body); break;
            case MenuTab.Map: DrawMapTab(state, body); break;
            case MenuTab.Dorm: DrawDormTab(state, body); break;
            case MenuTab.Settings: DrawSettingsTab(menu, settings, mouseX, mouseY, muted); break;
            default:
                throw new ArgumentOutOfRangeException(nameof(menu.Tab), menu.Tab, null);
        }

        var saveBtn = HudLayout.MenuSave();
        var titleBtn = HudLayout.MenuTitle();
        var closeBtn = HudLayout.MenuClose();
        _skin.Button(saveBtn, "Save", true, saveBtn.Contains(mouseX, mouseY), false, MenuIcon.Save);
        _skin.DangerButton(titleBtn, "Title", titleBtn.Contains(mouseX, mouseY), MenuIcon.Leave);
        _skin.Button(closeBtn, "Close", false, closeBtn.Contains(mouseX, mouseY), false, MenuIcon.Close);
        var lookBtn = HudLayout.MenuCustomize();
        var canChange = CharacterCustomization.CanOpen(state, state.LocalPlayerId);
        _skin.Button(lookBtn, canChange ? "Customize" : "(Busy)", canChange, canChange && lookBtn.Contains(mouseX, mouseY), false, MenuIcon.Customize, canChange);
        var reportBtn = HudLayout.MenuReport();
        var canRead = AcademicRecordSystem.CanPreview(state, state.LocalPlayerId);
        _skin.Button(reportBtn, "Report Card", canRead, canRead && reportBtn.Contains(mouseX, mouseY), false, MenuIcon.ReportCard, canRead);
        var plannerBtn = HudLayout.MenuPlanner();
        var canPlan = StudentPlanner.CanOpen(state, state.LocalPlayerId);
        _skin.Button(plannerBtn, "Planner", canPlan, canPlan && plannerBtn.Contains(mouseX, mouseY), false, MenuIcon.Planner, canPlan);
        const string hint = "Esc close";
        _skin.HudText(hint, window.Right - 24 - UiSkin.TextWidth(hint, 1), window.Y + 18, 1, UiSkin.Ink);

        if (hovered != null)
        {
            var tip = HudLayout.MenuTabTooltip(Array.IndexOf(GameMenuState.Tabs, hovered.Value));
            _skin.TooltipCard(tip, false);
            var lbl = GameMenuState.TabLabel(hovered.Value);
            _skin.HudText(lbl, tip.CenterX - UiSkin.TextWidth(lbl, 1) / 2, tip.Y + 7, 1, UiSkin.Ink);
        }
    }

    private void DrawVitals(GameState state, float time)
    {
        var panel = HudLayout.VitalsPanel();
        _skin.Window(panel);
        var p = state.LocalPlayer;

        _skin.HudText($"HP {(int)p.Hp}/{(int)p.MaxHp}", panel.X + 14, panel.Y + 14, 1, UiSkin.Ink);
        _skin.ColorBar(panel.X + 106, panel.Y + 14, 138, 14, p.Hp / Math.Max(1f, p.MaxHp), new Color(76, 168, 72));

        _skin.HudText($"ST {(int)p.Stamina}/{(int)p.MaxStamina}", panel.X + 14, panel.Y + 42, 1, UiSkin.Ink);
        _skin.ColorBar(panel.X + 106, panel.Y + 42, 138, 14, p.Stamina / Math.Max(1f, p.MaxStamina), new Color(232, 184, 68));

        var alert = SuspicionSystem.IsHighAlert(state);
        var susColor = alert
            ? (MathF.Sin(time * 8f) > 0 ? UiSkin.AlertRed : new Color(232, 108, 62))
            : new Color(84, 134, 196);
        _skin.Act1Icon(alert ? Act1Atlas.UiSuspicionAlert : Act1Atlas.UiSuspicionCalm, panel.X + 12, panel.Y + 69, 16, 16);
        _skin.HudText($"{(int)state.Suspicion}%", panel.X + 34, panel.Y + 70, 1, alert ? UiSkin.AlertRed : UiSkin.Ink);
        _skin.ColorBar(panel.X + 106, panel.Y + 70, 138, 14, state.Suspicion / Constants.MaxSuspicion, susColor);
    }

    private void DrawStudentId(GameState state)
    {
        var card = HudLayout.StudentId();
        _skin.Window(card);
        var player = state.LocalPlayer;
        var photo = new UiRect(card.X + 12, card.Y + 12, 68, 78);
        _skin.ParchmentPanel(photo);
        _skin.PlayerFace(_players.Sheet(player.PlayerId), photo.X + 2, photo.Y + 4, 2);
        _skin.Act1Icon(Act1Atlas.UiMayorsStarBadge, card.X + 90, card.Y + 16, 16, 16);
        _skin.HudText("Student ID", card.X + 112, card.Y + 17, 1, UiSkin.WoodDark);
        _skin.HudText(player.Name, card.X + 90, card.Y + 42, 1, UiSkin.Ink);
        _skin.HudText("Willow Creek", card.X + 90, card.Y + 66, 1, UiSkin.WoodDark);
    }

    private void DrawObjectivePin(GameState state)
    {
        var pin = HudLayout.ObjectivePin();
        _skin.TooltipCard(pin, false);
        var active = CaseBoard.ActiveMilestone(state.CaseBoard);
        var goal = StoryPlan.Next(state);
        var complete = state.WorldFlags.Contains("act1_complete");
        _skin.Act1Icon(complete ? Act1Atlas.UiMayorsStarBadge : Act1Atlas.UiPinRed, pin.X + 10, pin.Y + 8, 16, 16);
        var status = complete
            ? "ACT 1 COMPLETE!"
            : $"[{active.Order}/9] {goal.Title}";
        _skin.HudText(UiSkin.Trim(status, 34), pin.X + 30, pin.Y + 10, 1, UiSkin.WoodDark);
        _skin.Wrapped(goal.Text, pin.X + 12, pin.Y + 28, 1, UiSkin.Ink, 38);
    }

    private void DrawClockAndChips(GameState state)
    {
        var box = HudLayout.ClockPlaque();
        _skin.Window(box);
        _skin.Glyph(UiGlyph.Clock, box.X + 12, box.Y + 12, 16, UiSkin.Ink);
        var dayText = $"{state.Clock.FormatDayStamp()}  {state.Clock.TimePhase()}";
        _skin.HudText(dayText, box.X + 34, box.Y + 12, 1, state.Clock.IsCurfew ? UiSkin.AlertRed : UiSkin.Ink);
        _skin.HudText(state.Clock.FormatTime(), box.X + 34, box.Y + 29, 2, state.Clock.IsCurfew ? UiSkin.AlertRed : UiSkin.Ink);
        var zoneName = WillowCreekWorld.GetZone(state.LocalPlayer.Zone).DisplayName;
        _skin.HudText(UiSkin.Trim(zoneName, 24), box.X + 14, box.Y + 54, 1, UiSkin.Ink);

        var money = HudLayout.MoneyChip();
        var clues = HudLayout.ClueChip();
        _skin.Window(money);
        _skin.Window(clues);
        _skin.Glyph(UiGlyph.Coin, money.X + 8, money.Y + 7, 16);
        _skin.HudText("$" + state.Money, money.X + 28, money.Y + 8, 1, UiSkin.Ink);
        _skin.Act1Icon(Act1Atlas.UiMayorsStarBadge, clues.X + 8, clues.Y + 7, 16, 16);
        _skin.HudText($"Clues {state.CaseBoard.Clues.Count}", clues.X + 28, clues.Y + 8, 1, UiSkin.Ink);
    }

    private void DrawHotbar(GameState state, GameSettings settings, int mouseX, int mouseY)
    {
        var bar = HudLayout.Hotbar(5);
        _skin.Window(bar);
        var slots = new (MenuIcon Icon, string Key)[]
        {
            (MenuIcon.Walk, "WASD"),
            (MenuIcons.For(GameAction.Dash), UiSkin.ShortKey(settings.KeyName(GameAction.Dash))),
            (MenuIcons.For(GameAction.Interact), UiSkin.ShortKey(settings.KeyName(GameAction.Interact))),
            (MenuIcons.For(GameAction.Rotate), UiSkin.ShortKey(settings.KeyName(GameAction.Rotate))),
            (MenuIcons.For(GameAction.Menu), UiSkin.ShortKey(settings.KeyName(GameAction.Menu)))
        };

        for (var i = 0; i < slots.Length; i++)
        {
            var r = HudLayout.HotbarSlotAt(bar, i);
            var hover = r.Contains(mouseX, mouseY);
            _skin.HotbarSlot(r, slots[i].Key, i == state.LocalPlayer.HotbarIndex, hover);
            _skin.Icon(slots[i].Icon, HudLayout.HotbarIcon(r));
        }
    }

    private void DrawCaseBoardTab(GameState state, UiRect body)
    {
        DrawPageTitle(MenuTab.CaseBoard, "Act 1 Case Board - Willow Creek Boarding High");
        var left = new UiRect(body.X, body.Y + 34, 480, body.H - 40);
        var right = new UiRect(left.Right + 16, body.Y + 34, body.W - left.W - 16, body.H - 40);

        _skin.ParchmentPanel(left);
        _skin.Heading(MenuIcon.Milestones, $"Story Milestones ({CaseBoard.CompletedCount(state.CaseBoard)}/9)", left.X, left.Y + 10);
        var active = CaseBoard.ActiveMilestone(state.CaseBoard);
        var goal = StoryPlan.Next(state);
        var y = left.Y + 36;
        foreach (var node in state.CaseBoard.Milestones)
        {
            var isCurrent = node.Id == active.Id && !node.Completed;
            if (isCurrent) _skin.Fill(left.X + 6, y - 3, left.W - 12, 42, new Color(255, 244, 192));
            var mark = node.Completed ? "[X]" : isCurrent ? "[>]" : "[ ]";
            var tag = node.TagTeamBonus ? " (2P Tag-Team!)" : "";
            var color = node.Completed ? UiSkin.Confirm : isCurrent ? UiSkin.WoodDark : UiSkin.Ink * 0.72f;
            _skin.HudText($"{mark} {node.Order}. {node.Title}{tag}", left.X + 12, y, 1, color);
            _skin.HudText(UiSkin.Trim(isCurrent ? goal.Text : node.ObjectiveText, 54), left.X + 36, y + 17, 1, UiSkin.Ink * 0.85f);
            y += 44;
        }

        _skin.ParchmentPanel(right);
        _skin.Heading(MenuIcon.Clues, $"Pinned Clues ({state.CaseBoard.Clues.Count})", right.X, right.Y + 10);
        if (state.CaseBoard.Clues.Count == 0)
        {
            _skin.Wrapped("No clues pinned yet! Meet Uncle Lou by the Hallway Janitor Closet or inspect the Trophy Case.", right.X + 12, right.Y + 40, 1, UiSkin.Ink, 46);
        }
        else
        {
            var cy = right.Y + 40;
            foreach (var clue in state.CaseBoard.Clues.TakeLast(6))
            {
                _skin.Act1Icon(Act1Atlas.UiPinRed, right.X + 6, cy, 16, 16);
                _skin.HudText($"{clue.Title} ({WillowCreekWorld.GetZone(clue.FoundZone).DisplayName})", right.X + 26, cy, 1, UiSkin.WoodDark);
                _skin.Wrapped(UiSkin.Trim(clue.Summary, 108), right.X + 26, cy + 16, 1, UiSkin.Ink, 44);
                cy += 64;
            }
        }
    }

    private void DrawSkillsTab(GameState state, UiRect body)
    {
        DrawPageTitle(MenuTab.Skills, "Undercover Skills & Stats");
        var y = body.Y + 40;
        var colors = new Dictionary<SkillId, Color>
        {
            [SkillId.Academics] = new(78, 152, 206),
            [SkillId.Combat] = new(216, 104, 58),
            [SkillId.Stealth] = new(138, 96, 202),
            [SkillId.Investigation] = new(216, 168, 56),
            [SkillId.Charm] = new(214, 96, 144)
        };
        foreach (var skill in SkillSystem.AllSkills)
        {
            var prog = state.Skills.TryGetValue(skill, out var found) ? found : new SkillProgress();
            var row = new UiRect(body.X, y, body.W, 70);
            _skin.ParchmentPanel(row);
            _skin.SkillIcon(skill, row.X + 12, row.Y + 6, 32);
            _skin.HudText($"{SkillSystem.Label(skill)}   Lv {prog.Level}", row.X + 54, row.Y + 10, 2, UiSkin.Ink);
            _skin.ColorBar(row.X + 420, row.Y + 14, 300, 16, prog.ProgressRatio, colors[skill]);
            _skin.HudText($"{prog.Xp}/{prog.XpToNext} XP", row.X + 734, row.Y + 14, 1, UiSkin.Ink);
            _skin.HudText(SkillSystem.Description(skill), row.X + 54, row.Y + 42, 1, UiSkin.WoodDark);
            y += 78;
        }

        var combatLv = SkillSystem.GetLevel(state, SkillId.Combat);
        var acadLv = SkillSystem.GetLevel(state, SkillId.Academics);
        var stealthLv = SkillSystem.GetLevel(state, SkillId.Stealth);
        var charmLv = SkillSystem.GetLevel(state, SkillId.Charm);
        var summary = $"Derived Stats:  Max HP {(int)SkillSystem.MaxHpFor(combatLv)}   Max Stamina {(int)SkillSystem.MaxStaminaFor(combatLv, acadLv)}   Attack {SkillSystem.AttackPowerFor(combatLv)}   Stealth Mult {SkillSystem.SuspicionGainMultiplier(stealthLv):0.00}x   Shop Discount {SkillSystem.ShopDiscountPercent(charmLv)}%";
        _skin.HudText(summary, body.X + 6, y + 6, 1, UiSkin.Ink);
    }

    private void DrawRelationshipsTab(GameState state, UiRect body)
    {
        DrawPageTitle(MenuTab.Relationships, "Willow Creek Cast & Friendships");
        for (var i = 0; i < state.Npcs.Count; i++)
        {
            var npc = state.Npcs[i];
            var col = i % 2;
            var rowIdx = i / 2;
            var card = new UiRect(body.X + col * 462, body.Y + 34 + rowIdx * 93, 446, 88);
            _skin.ParchmentPanel(card);
            var (name, role, look) = SceneCast.KnownAs(state, npc);
            _skin.Portrait(look, card.X + 10, card.Y + 10, 34, 68);
            var courted = RomanceSystem.IsCandidate(npc.Id);
            _skin.HudText(name, card.X + 54, card.Y + 8, 2, UiSkin.Ink);
            if (courted && RomanceSystem.IsPartner(state, state.LocalPlayerId, npc.Id))
                _skin.Icon(MenuIcon.BlossomPin, new UiRect(card.X + 62 + UiSkin.TextWidth(name, 2), card.Y + 4, 24, 24));
            _skin.HudText($"{role} | {SceneCast.WhereIs(state, npc)}", card.X + 54, card.Y + 32, 1, UiSkin.WoodDark);
            var (hearts, most) = courted ? (RomanceSystem.Hearts(state, state.LocalPlayerId, npc.Id), RomanceSystem.MaxHearts) : (npc.FriendshipHearts, SchoolLifeSystems.MaxFriendshipHearts);
            for (var h = 0; h < most; h++)
            {
                _skin.Heart(card.X + 54 + h * 16, card.Y + 50, h < hearts, isFriendship: !courted);
            }
            var perkUnlocked = SchoolLifeSystems.HasFriendshipPerk(state, npc.Id);
            var standing = courted ? RomanceSystem.Standing(state, state.LocalPlayerId, npc.Id) : null;
            _skin.HudText(standing ?? UiSkin.Trim(SchoolLifeSystems.GetPerkLabel(state, npc.Id), 42), card.X + 54, card.Y + 68, 1, standing != null || perkUnlocked ? UiSkin.Confirm : UiSkin.WoodDark);
            if (courted)
            {
                var gifts = $"Gifts {RomanceSystem.GiftsThisWeek(state, state.LocalPlayerId, npc.Id)}/{RomanceSystem.GiftsPerWeek} this week";
                _skin.HudText(gifts, card.Right - 14 - UiSkin.TextWidth(gifts, 1), card.Y + 50, 1, UiSkin.WoodDark);
            }
            if (npc.Id == NpcId.Danny && state.Sidekick.Recruited && !StoryPlan.DannyIsAway(state))
            {
                _skin.HudText(state.Sidekick.Following ? "Following" : "Recruited", card.Right - 88, card.Y + 50, 1, UiSkin.Confirm);
            }
        }
    }

    private void DrawMapTab(GameState state, UiRect body)
    {
        DrawPageTitle(MenuTab.Map, "Willow Creek Boarding High - Campus Map");
        var activeZone = StoryPlan.Next(state).Zone;

        var rects = HudLayout.MapZones.ToDictionary(z => z, HudLayout.MapCard);

        // Connection bridges
        _skin.Fill(rects[ZoneId.DormRoom].Right, body.Y + 260, 36, 8, UiSkin.WoodDark);
        _skin.Fill(rects[ZoneId.Rooftop].CenterX - 4, rects[ZoneId.Rooftop].Bottom, 8, 44, UiSkin.WoodDark);
        _skin.Fill(rects[ZoneId.ClassroomsHallway].Right, body.Y + 260, 38, 8, UiSkin.WoodDark);
        _skin.Fill(rects[ZoneId.SchoolGarden].CenterX - 4, rects[ZoneId.SchoolGarden].Bottom, 8, 44, UiSkin.WoodDark);
        _skin.Fill(rects[ZoneId.ClassroomsHallway].CenterX - 4, rects[ZoneId.ClassroomsHallway].Bottom, 8, 26, UiSkin.WoodDark);
        var shedOpen = state.WorldFlags.Contains("shed_gate_unlocked");
        _skin.Fill(rects[ZoneId.Courtyard].Right, body.Y + 260, 26, 8, shedOpen ? UiSkin.Confirm : UiSkin.AlertRed);

        foreach (var (zid, r) in rects)
        {
            var here = state.LocalPlayer.Zone == zid;
            _skin.TooltipCard(r, here);
            var def = WillowCreekWorld.GetZone(zid);
            _skin.HudText(def.DisplayName, r.X + 10, r.Y + 12, 1, UiSkin.Ink);
            _skin.Icon(MenuIcons.For(zid), HudLayout.MapCardIcon(r));
            if (zid == ZoneId.GangHangout && !shedOpen)
                _skin.HudText("(Locked Gate)", r.X + 10, r.Y + 32, 1, UiSkin.AlertRed);
            if (zid == activeZone && !state.WorldFlags.Contains("act1_complete"))
                _skin.HudText("* Active Lead", r.X + 10, r.Bottom - 26, 1, UiSkin.WoodDark);

            var py = r.Y + 52;
            foreach (var p in state.Players.Where(pl => pl.IsConnected && pl.Zone == zid))
            {
                _skin.HudText($"P{p.PlayerId + 1}: {UiSkin.Trim(SceneCast.NameOf(state, p), 12)}", r.X + 10, py, 1, UiSkin.Confirm);
                py += 16;
            }
        }

        _skin.HudText("Co-op tip: P1 and P2 can split across zones or tag-team together; every clue syncs!", body.X + 20, body.Bottom - 36, 1, UiSkin.Ink);
    }

    private void DrawDormTab(GameState state, UiRect body)
    {
        DrawPageTitle(MenuTab.Dorm, "Undercover Bag & Dorm Room 204");
        var left = new UiRect(body.X, body.Y + 36, 440, body.H - 42);
        var right = new UiRect(left.Right + 16, body.Y + 36, body.W - left.W - 16, body.H - 42);

        _skin.ParchmentPanel(left);
        _skin.Heading(MenuIcon.Bag, "Inventory & Gear", left.X, left.Y + 10);
        // The basket and the seed packets are pictures along the bottom, so a good harvest can't push the gear off the page.
        const int fullRow = 56, packedRow = 20;
        var gear = state.Inventory.Where(i => !GardenScreen.IsFromGarden(i.ItemId)).ToList();
        var top = left.Y + 40;
        var room = _garden.DrawBag(state, left) - top;
        var row = Math.Clamp(room / Math.Max(1, gear.Count), packedRow, fullRow);
        for (var i = 0; i < gear.Count; i++)
        {
            _skin.HudText($"- {gear[i].Label}  x{gear[i].Quantity}", left.X + 14, top + i * row, 1, UiSkin.Ink);
            if (row == fullRow) _skin.Wrapped(gear[i].Description, left.X + 26, top + i * row + 16, 1, UiSkin.WoodDark, 46);
        }

        _skin.ParchmentPanel(right);
        _skin.Heading(MenuIcon.Dorm, $"Dorm 204 | Cozy {DormCustomization.ComputeCozyRating(state)}", right.X, right.Y + 10);
        var ry = right.Y + 38;
        var corkText = state.Dorm.CorkboardDisguised ? "Disguised (Band Poster)" : "EXPOSED (Case Clues)";
        var stashText = DormCustomization.HasUnhiddenContraband(state) ? "EXPOSED CONTRABAND" : "Hidden / Clean";
        string[] room204 = [$"{DormCustomization.DeskName(state.Dorm.StudyDeskTier)} | {DormCustomization.BagName(state.Dorm.PunchingBagTier)}", $"Corkboard: {corkText}", $"Stash: {stashText}",
            .. state.DormDecor.Take(6).Select(d => $"- {DormCustomization.LabelFor(d.Kind)}")];
        foreach (var line in room204)
        {
            _skin.HudText(line, right.X + 14, ry, 1, UiSkin.Ink);
            ry += 17;
        }
        ry += 8;
        _skin.Heading(MenuIcon.ReportCard, "Report Card", right.X, ry);
        ry += 24;
        _skin.HudText($"Knowledge: {state.SchoolLife.Knowledge}/100 | GPA {AcademicRecordSystem.Gpa(state):0.0} | Exams Passed: {state.ExamsPassed}", right.X + 14, ry, 1, UiSkin.Confirm);
        ry += 26;
        _skin.Heading(MenuIcon.Incidents, $"Incident Log (Cover blows: {state.CoverBlownCount} | Pass-outs: {state.PassOutCount})", right.X, ry);
        ry += 24;
        if (state.CaseBoard.IncidentLog.Count == 0)
        {
            _skin.HudText("Clean undercover record so far!", right.X + 14, ry, 1, UiSkin.Confirm);
        }
        else
        {
            foreach (var entry in state.CaseBoard.IncidentLog.TakeLast(4))
            {
                _skin.Wrapped(entry, right.X + 14, ry, 1, UiSkin.AlertRed, 48);
                ry += 44;
            }
        }
    }

    private void DrawSettingsTab(GameMenuState menu, GameSettings settings, int mouseX, int mouseY, bool muted)
    {
        DrawPageTitle(MenuTab.Settings, "Settings & Controls");
        foreach (var group in SettingsPage.Groups)
        {
            var heading = HudLayout.SettingHeading(group);
            _skin.HudText(group.Title, heading.X + 2, heading.Y + 2, 1, UiSkin.WoodDark);
            var lineX = heading.X + 12 + UiSkin.TextWidth(group.Title, 1);
            _skin.Fill(lineX, heading.Y + 9, heading.Right - lineX, 2, UiSkin.WoodMid * 0.6f);
        }

        for (var i = 0; i < SettingsPage.Rows.Count; i++)
        {
            var (row, area) = (SettingsPage.Rows[i], HudLayout.SettingRow(i));
            var focused = menu.FocusIndex == i;
            var lit = focused || area.Contains(mouseX, mouseY);
            _skin.Fill(area, lit ? new Color(255, 240, 188) : UiSkin.Cream * 0.4f);
            if (focused) _skin.Stroke(area, UiSkin.Confirm);
            _skin.IconPlaque(HudLayout.SettingPlaque(area), lit);
            _skin.Icon(row.Icon, HudLayout.SettingIcon(area));

            var label = HudLayout.SettingLabel(area, row.Label);
            _skin.HudText(row.Label, label.X, label.Y, 1, focused ? UiSkin.Confirm : UiSkin.Ink);
            var value = SettingsPage.Value(row, settings, muted, menu.ListeningFor);
            var place = HudLayout.SettingValue(area, value);
            switch (row.Kind)
            {
                case SettingKind.Key:
                    _skin.KeyCap(place, value, menu.ListeningFor == row.Action);
                    break;
                case SettingKind.Volume:
                    var bar = HudLayout.VolumeBar(area);
                    _skin.ColorBar(bar.X, bar.Y, bar.W, bar.H, settings.Volume, muted ? new Color(150, 132, 112) : new Color(232, 184, 68));
                    _skin.HudText(value, place.X, place.Y, 1, UiSkin.Ink);
                    break;
                case SettingKind.FullScreen:
                    _skin.HudText(KeyHints.FullScreen, HudLayout.SettingHint(area, KeyHints.FullScreen).X, place.Y, 1, UiSkin.WoodDark);
                    _skin.HudText(value, place.X, place.Y, 1, UiSkin.Ink);
                    break;
                case SettingKind.Mute or SettingKind.WindowSize:
                    _skin.HudText(value, place.X, place.Y, 1, UiSkin.Ink);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(menu), row.Kind, null);
            }
        }
    }

    private void DrawPageTitle(MenuTab tab, string title)
    {
        var body = HudLayout.MenuBody();
        _skin.Icon(MenuIcons.For(tab), HudLayout.MenuPageIcon());
        _skin.HudText(title, body.X + HudLayout.PageTitleIndent, body.Y, 2, UiSkin.Ink);
    }
}
