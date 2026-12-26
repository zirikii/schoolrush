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

    public RpgHud(UiSkin skin, PlayerSprites players, GardenScreen garden)
    {
        _skin = skin;
        _players = players;
        _garden = garden;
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
            _skin.IconTab(rect, UiSkin.TabGlyph(tab), menu.Tab == tab, isHover);
        }

        var body = HudLayout.MenuBody();
        switch (menu.Tab)
        {
            case MenuTab.CaseBoard: DrawCaseBoardTab(state, body); break;
            case MenuTab.Skills: DrawSkillsTab(state, body); break;
            case MenuTab.Relationships: DrawRelationshipsTab(state, body); break;
            case MenuTab.Map: DrawMapTab(state, body); break;
            case MenuTab.Dorm: DrawDormTab(state, body); break;
            case MenuTab.Settings: DrawSettingsTab(menu, settings, body, mouseX, mouseY, muted); break;
            default:
                throw new ArgumentOutOfRangeException(nameof(menu.Tab), menu.Tab, null);
        }

        var saveBtn = HudLayout.MenuSave();
        var titleBtn = HudLayout.MenuTitle();
        var closeBtn = HudLayout.MenuClose();
        _skin.Button(saveBtn, "Save", true, saveBtn.Contains(mouseX, mouseY), false);
        _skin.DangerButton(titleBtn, "Title", titleBtn.Contains(mouseX, mouseY));
        _skin.Button(closeBtn, "Close", false, closeBtn.Contains(mouseX, mouseY), false);
        var lookBtn = HudLayout.MenuCustomize();
        var canChange = CharacterCustomization.CanOpen(state, state.LocalPlayerId);
        _skin.Button(lookBtn, canChange ? "Customize" : "(Busy)", canChange, canChange && lookBtn.Contains(mouseX, mouseY), false);
        var reportBtn = HudLayout.MenuReport();
        var canRead = AcademicRecordSystem.CanPreview(state, state.LocalPlayerId);
        _skin.Button(reportBtn, "Report Card", canRead, canRead && reportBtn.Contains(mouseX, mouseY), false);
        _skin.HudText("Esc close", window.X + 730, window.Bottom - 42, 1, UiSkin.Ink);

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
        var slots = new (UiGlyph Glyph, string Key, string Tip)[]
        {
            (UiGlyph.Walk, "WASD", "Walk around Willow Creek"),
            (UiGlyph.Dash, ShortKey(settings.KeyName(GameAction.Dash)), "Hold to Sprint"),
            (UiGlyph.Help, ShortKey(settings.KeyName(GameAction.Interact)), "Talk / Inspect"),
            (UiGlyph.Sidekick, ShortKey(settings.KeyName(GameAction.Rotate)), state.Sidekick.Recruited ? "Toggle Danny Follow" : "Sidekick (Unlocks in Story)"),
            (UiGlyph.CaseBoard, ShortKey(settings.KeyName(GameAction.Menu)), "Open Case Board & Journal")
        };

        for (var i = 0; i < slots.Length; i++)
        {
            var r = HudLayout.HotbarSlotAt(bar, i);
            var hover = r.Contains(mouseX, mouseY);
            _skin.HotbarSlot(r, slots[i].Key, i == state.LocalPlayer.HotbarIndex, hover);
            _skin.Glyph(slots[i].Glyph, r.X + 16, r.Y + 10, 24, UiSkin.Cream);
        }
    }

    private void DrawCaseBoardTab(GameState state, UiRect body)
    {
        _skin.HudText("Act 1 Case Board - Willow Creek Boarding High", body.X, body.Y, 2, UiSkin.Ink);
        var left = new UiRect(body.X, body.Y + 34, 480, body.H - 40);
        var right = new UiRect(left.Right + 16, body.Y + 34, body.W - left.W - 16, body.H - 40);

        _skin.ParchmentPanel(left);
        _skin.HudText($"Story Milestones ({CaseBoard.CompletedCount(state.CaseBoard)}/9)", left.X + 12, left.Y + 10, 1, UiSkin.WoodDark);
        var active = CaseBoard.ActiveMilestone(state.CaseBoard);
        var goal = StoryPlan.Next(state);
        var y = left.Y + 32;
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
        _skin.HudText($"Pinned Clues ({state.CaseBoard.Clues.Count})", right.X + 12, right.Y + 10, 1, UiSkin.WoodDark);
        if (state.CaseBoard.Clues.Count == 0)
        {
            _skin.Wrapped("No clues pinned yet! Meet Uncle Lou by the Hallway Janitor Closet or inspect the Trophy Case.", right.X + 12, right.Y + 36, 1, UiSkin.Ink, 46);
        }
        else
        {
            var cy = right.Y + 34;
            foreach (var clue in state.CaseBoard.Clues.TakeLast(6))
            {
                _skin.Act1Icon(Act1Atlas.UiPinRed, right.X + 10, cy, 16, 16);
                _skin.HudText($"{clue.Title} ({WillowCreekWorld.GetZone(clue.FoundZone).DisplayName})", right.X + 30, cy, 1, UiSkin.WoodDark);
                _skin.Wrapped(UiSkin.Trim(clue.Summary, 108), right.X + 30, cy + 16, 1, UiSkin.Ink, 44);
                cy += 64;
            }
        }
    }

    private void DrawSkillsTab(GameState state, UiRect body)
    {
        _skin.HudText("Undercover Skills & Stats", body.X, body.Y, 2, UiSkin.Ink);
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
            _skin.SkillIcon(skill, row.X + 14, row.Y + 10, 24);
            _skin.HudText($"{SkillSystem.Label(skill)}   Lv {prog.Level}", row.X + 46, row.Y + 10, 2, UiSkin.Ink);
            _skin.ColorBar(row.X + 420, row.Y + 14, 300, 16, prog.ProgressRatio, colors[skill]);
            _skin.HudText($"{prog.Xp}/{prog.XpToNext} XP", row.X + 734, row.Y + 14, 1, UiSkin.Ink);
            _skin.HudText(SkillSystem.Description(skill), row.X + 46, row.Y + 42, 1, UiSkin.WoodDark);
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
        _skin.HudText("Willow Creek Cast & Friendships", body.X, body.Y, 2, UiSkin.Ink);
        for (var i = 0; i < state.Npcs.Count; i++)
        {
            var npc = state.Npcs[i];
            var col = i % 2;
            var rowIdx = i / 2;
            var card = new UiRect(body.X + col * 462, body.Y + 34 + rowIdx * 93, 446, 88);
            _skin.ParchmentPanel(card);
            var (name, role, look) = SceneCast.KnownAs(state, npc);
            _skin.Portrait(look, card.X + 10, card.Y + 10, 34, 68);
            _skin.HudText(name, card.X + 54, card.Y + 8, 2, UiSkin.Ink);
            _skin.HudText($"{role} | {SceneCast.WhereIs(state, npc)}", card.X + 54, card.Y + 32, 1, UiSkin.WoodDark);
            var courted = RomanceSystem.IsCandidate(npc.Id);
            var (hearts, most) = courted ? (RomanceSystem.Hearts(state, state.LocalPlayerId, npc.Id), RomanceSystem.MaxHearts) : (npc.FriendshipHearts, SchoolLifeSystems.MaxFriendshipHearts);
            for (var h = 0; h < most; h++)
            {
                _skin.Heart(card.X + 54 + h * 16, card.Y + 50, h < hearts);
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
        _skin.HudText("Willow Creek Boarding High - Campus Map", body.X, body.Y, 2, UiSkin.Ink);
        var activeZone = StoryPlan.Next(state).Zone;

        var rects = new Dictionary<ZoneId, UiRect>
        {
            [ZoneId.DormRoom] = new(body.X + 24, body.Y + 210, 190, 110),
            [ZoneId.ClassroomsHallway] = new(body.X + 250, body.Y + 200, 240, 130),
            [ZoneId.Rooftop] = new(body.X + 270, body.Y + 46, 200, 110),
            [ZoneId.Courtyard] = new(body.X + 528, body.Y + 200, 200, 130),
            [ZoneId.GangHangout] = new(body.X + 754, body.Y + 210, 150, 110),
            [ZoneId.SchoolGarden] = new(body.X + 528, body.Y + 46, 200, 110),
            [ZoneId.MusicRoom] = new(body.X + 270, body.Y + 356, 200, 96)
        };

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
        _skin.HudText("Undercover Bag & Dorm Room 204", body.X, body.Y, 2, UiSkin.Ink);
        var left = new UiRect(body.X, body.Y + 36, 440, body.H - 42);
        var right = new UiRect(left.Right + 16, body.Y + 36, body.W - left.W - 16, body.H - 42);

        _skin.ParchmentPanel(left);
        _skin.HudText("Inventory & Gear", left.X + 12, left.Y + 10, 1, UiSkin.WoodDark);
        // The basket and the seed packets are pictures along the bottom, so a good harvest can't push the gear off the page.
        const int fullRow = 56, packedRow = 20;
        var gear = state.Inventory.Where(i => !GardenScreen.IsFromGarden(i.ItemId)).ToList();
        var top = left.Y + 36;
        var room = _garden.DrawBag(state, left) - top;
        var row = Math.Clamp(room / Math.Max(1, gear.Count), packedRow, fullRow);
        for (var i = 0; i < gear.Count; i++)
        {
            _skin.HudText($"- {gear[i].Label}  x{gear[i].Quantity}", left.X + 14, top + i * row, 1, UiSkin.Ink);
            if (row == fullRow) _skin.Wrapped(gear[i].Description, left.X + 26, top + i * row + 16, 1, UiSkin.WoodDark, 46);
        }

        _skin.ParchmentPanel(right);
        _skin.HudText($"Dorm 204 | Cozy {DormCustomization.ComputeCozyRating(state)} | {DormCustomization.DeskName(state.Dorm.StudyDeskTier)} | {DormCustomization.BagName(state.Dorm.PunchingBagTier)}", right.X + 12, right.Y + 10, 1, UiSkin.WoodDark);
        var ry = right.Y + 34;
        var corkText = state.Dorm.CorkboardDisguised ? "Disguised (Band Poster)" : "EXPOSED (Case Clues)";
        var stashText = DormCustomization.HasUnhiddenContraband(state) ? "EXPOSED CONTRABAND" : "Hidden / Clean";
        _skin.HudText($"Corkboard: {corkText} | Stash: {stashText}", right.X + 14, ry, 1, UiSkin.Ink);
        ry += 20;
        _skin.HudText($"Knowledge: {state.SchoolLife.Knowledge}/100 | GPA {AcademicRecordSystem.Gpa(state):0.0} | Exams Passed: {state.ExamsPassed}", right.X + 14, ry, 1, UiSkin.Confirm);
        ry += 24;
        foreach (var d in state.DormDecor.Take(6))
        {
            _skin.HudText($"- {DormCustomization.LabelFor(d.Kind)}", right.X + 14, ry, 1, UiSkin.Ink);
            ry += 20;
        }
        ry += 10;
        _skin.HudText($"Incident Log (Cover blows: {state.CoverBlownCount} | Pass-outs: {state.PassOutCount})", right.X + 12, ry, 1, UiSkin.WoodDark);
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

    private void DrawSettingsTab(GameMenuState menu, GameSettings settings, UiRect body, int mouseX, int mouseY, bool muted)
    {
        _skin.HudText("Settings & Controls", body.X, body.Y, 2, UiSkin.Ink);
        DrawSettingRow(body, 0, menu, $"Volume  {(int)MathF.Round(settings.Volume * 100)}%", mouseX, mouseY);
        DrawSettingRow(body, 1, menu, $"Mute    {(muted ? "On" : "Off")}", mouseX, mouseY);
        DrawSettingRow(body, 2, menu, $"Window size   {settings.WindowWidth} x {settings.WindowHeight}{(settings.Maximized ? " (maximized)" : "")}", mouseX, mouseY);
        DrawSettingRow(body, 3, menu, $"Full screen   {(settings.Fullscreen ? "On" : "Off")}   {KeyHints.FullScreen}", mouseX, mouseY);

        for (var i = 0; i < GameSettings.BindableActions.Length; i++)
        {
            var action = GameSettings.BindableActions[i];
            var key = menu.ListeningFor == action ? "Press a key..." : settings.KeyName(action);
            DrawSettingRow(body, 4 + i, menu, $"{GameSettings.ActionLabel(action)}   [{key}]", mouseX, mouseY);
        }
    }

    private void DrawSettingRow(UiRect body, int row, GameMenuState menu, string label, int mouseX, int mouseY)
    {
        var col = row < 8 ? 0 : 1;
        var idx = row < 8 ? row : row - 8;
        var x = body.X + col * 440;
        var y = body.Y + 42 + idx * 38;
        var hit = new UiRect(x - 6, y - 4, 420, 32);
        var focused = menu.FocusIndex == row || hit.Contains(mouseX, mouseY);
        if (focused) _skin.Fill(hit, new Color(255, 240, 188));
        _skin.HudText((focused ? "> " : "  ") + label, x, y + 4, 1, focused ? UiSkin.Confirm : UiSkin.Ink);
    }

    private static string ShortKey(string key) => key switch
    {
        "LeftShift" => "Shft",
        "Space" => "Spc",
        "Enter" => "Ent",
        _ => UiSkin.Trim(key, 4)
    };
}
