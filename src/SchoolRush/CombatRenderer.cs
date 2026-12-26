using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// Renders real-time slapstick action combat VFX from act1-vfx.png, bespoke cast combat poses
/// from act1-characters.png (rows 20..29), enemy telegraphs, Fair Maze hazards & cameos,
/// Boss HP bar, live Black-Market-synced Gadget Hotbar, and the Act 1 Victory dossier.
/// </summary>
public sealed class CombatRenderer
{
    private const int T = Constants.TileSize;
    private readonly WorldBatch _batch;
    private readonly ContentBank _art;
    private readonly UiSkin _skin;

    public CombatRenderer(WorldBatch batch, ContentBank art, UiSkin skin)
    {
        _batch = batch;
        _art = art;
        _skin = skin;
    }

    public void DrawWorldGroundEffects(GameState state, ZoneId zoneId, int ox, int oy, float time)
    {
        var combat = state.Combat;
        if (combat == null || !combat.Active || combat.Zone != zoneId) return;

        _batch.Surface = ZoneRenderer.SelfLit;
        // 1. Danny's Fair Maze shortcut arrows
        if (combat.FairMaze != null)
        {
            foreach (var sc in combat.FairMaze.DannyShortcuts)
            {
                var sx = ox + (int)MathF.Round(sc.WorldX * T);
                var sy = oy + (int)MathF.Round(sc.WorldY * T);
                var pulse = 0.55f + 0.35f * MathF.Sin(time * 6f);
                Fill(sx - 12, sy - 6, 24, 12, new Color(246, 212, 118) * (0.35f * pulse));
                DrawMiniText("^ GO ^", sx - 18, sy - 4, new Color(255, 244, 196) * pulse);
            }
        }

        // 2. Active Area Effects (Chalk Cloud, Walkie Decoy, Stink Pellet, Hall Pass, Dunk Splash, Confetti)
        foreach (var fx in combat.AreaEffects)
        {
            var cx = ox + (int)MathF.Round(fx.WorldX * T);
            // A chalk bomb is a hazard to step out of, so it lies at foot level like its warning
            var groundY = fx.Kind == AreaEffectKind.EnemyChalkBomb ? WorldGeometry.FootY(fx.WorldY) : fx.WorldY;
            var cy = oy + (int)MathF.Round(groundY * T);
            var r = (int)MathF.Round(fx.Radius * T);
            var alpha = Math.Clamp(fx.Remaining / Math.Max(0.2f, fx.Duration), 0.18f, 1f);

            switch (fx.Kind)
            {
                case AreaEffectKind.ChalkCloud:
                    DrawDisk(cx, cy, r, new Color(255, 250, 240) * (0.35f * alpha));
                    DrawRing(cx, cy, r, new Color(255, 246, 228) * (0.85f * alpha));
                    if (_art.Act1Vfx != null)
                    {
                        var puffCol = ((int)(time * 6f)) % 5;
                        BlitVfx(puffCol, 1, cx - 28, cy - 28, 56, 56, Color.White * alpha);
                        BlitVfx((puffCol + 2) % 5, 1, cx + 6, cy - 20, 40, 40, Color.White * (0.9f * alpha));
                        BlitVfx((puffCol + 3) % 5, 1, cx - 42, cy - 8, 38, 38, Color.White * (0.9f * alpha));
                    }
                    break;

                case AreaEffectKind.WalkieDecoy:
                    var waveR = (int)(12 + ((time * 48f) % 42f));
                    DrawRing(cx, cy, waveR, new Color(246, 212, 118) * 0.85f);
                    Fill(cx - 6, cy - 10, 12, 16, new Color(56, 62, 74));
                    Fill(cx + 2, cy - 18, 2, 10, new Color(180, 188, 198));
                    Fill(cx - 3, cy - 7, 6, 4, new Color(124, 218, 126));
                    if (_art.Act1Vfx != null)
                    {
                        BlitVfx(((int)(time * 5f) & 1) == 0 ? 1 : 0, 2, cx - 8, cy - 34, 16, 16, Color.White);
                    }
                    break;

                case AreaEffectKind.StinkPellet:
                    DrawDisk(cx, cy, r, new Color(118, 198, 86) * (0.38f * alpha));
                    DrawRing(cx, cy, r, new Color(76, 152, 54) * (0.75f * alpha));
                    if (_art.Act1Vfx != null)
                    {
                        var wispCol = 5 + (((int)(time * 6f)) % 3);
                        BlitVfx(wispCol, 1, cx - 22, cy - 24, 44, 44, new Color(168, 242, 132) * alpha);
                        BlitVfx(5 + ((wispCol + 1) % 3), 1, cx + 4, cy - 14, 34, 34, new Color(148, 232, 118) * alpha);
                    }
                    break;

                case AreaEffectKind.HallPassPulse:
                    var expand = (int)(r * (1.0f - fx.Remaining / Math.Max(0.1f, fx.Duration)));
                    DrawRing(cx, cy, Math.Max(10, expand), new Color(126, 200, 227) * 0.9f);
                    DrawRing(cx, cy, Math.Max(6, expand - 6), new Color(255, 246, 228) * 0.7f);
                    if (_art.Act1Vfx != null)
                    {
                        BlitVfx(6, 0, cx - 24, cy - 24, 48, 48, new Color(188, 236, 255) * alpha);
                    }
                    break;

                case AreaEffectKind.DunkSplash:
                    DrawDisk(cx, cy, r, new Color(96, 188, 228) * (0.45f * alpha));
                    DrawRing(cx, cy, r, new Color(224, 248, 255) * (0.85f * alpha));
                    break;

                case AreaEffectKind.ConfettiBurst:
                    DrawRing(cx, cy, r, new Color(246, 212, 118) * (0.7f * alpha));
                    if (_art.Act1Vfx != null)
                    {
                        var cFrame = 4 + (((int)(time * 8f)) % 4);
                        BlitVfx(cFrame, 3, cx - 28, cy - 28, 56, 56, Color.White * alpha);
                        BlitVfx(4 + ((cFrame + 1) % 4), 3, cx + 10, cy - 24, 42, 42, Color.White * alpha);
                        BlitVfx(4 + ((cFrame + 2) % 4), 3, cx - 44, cy - 10, 42, 42, Color.White * alpha);
                        BlitVfx(4 + ((cFrame + 3) % 4), 3, cx - 12, cy + 4, 42, 42, Color.White * alpha);
                    }
                    break;

                case AreaEffectKind.EnemyChalkBomb:
                    DrawDisk(cx, cy, r, new Color(208, 56, 52) * (0.40f * alpha));
                    DrawRing(cx, cy, r, new Color(255, 138, 120) * (0.9f * alpha));
                    if (_art.Act1Vfx != null)
                    {
                        var puff = ((int)(time * 6f)) % 5;
                        BlitVfx(puff, 1, cx - 22, cy - 22, 44, 44, new Color(255, 140, 124) * alpha);
                    }
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(fx.Kind), fx.Kind, null);
            }
        }

        // 3. Enemy Telegraph Wind-Up Danger Zones, painted from the same shapes that decide the hits
        var zone = WillowCreekWorld.GetZone(zoneId);
        var colliders = ZoneCollision.GetColliders(zone, state);
        foreach (var enemy in combat.Enemies)
        {
            if (!enemy.IsAlive || enemy.AiState is not (EnemyAiState.Windup or EnemyAiState.Dash)) continue;
            var progress = enemy.AiState == EnemyAiState.Dash ? 1f : enemy.WindupProgress;
            DrawStrikeWarning(CombatShapes.ForEnemy(enemy, zone, colliders), progress, ox, oy);
        }
    }

    /// <summary>
    /// Fills the ground a strike will hit, at foot level: standing with your feet outside it is safe.
    /// The darker part grows outward and reaches the edge as the hit lands.
    /// </summary>
    private void DrawStrikeWarning(StrikeShape shape, float progress, int ox, int oy)
    {
        const int cell = 2;
        const float cellTiles = cell / (float)T;
        var pale = new Color(224, 62, 48) * 0.20f;
        var deep = new Color(224, 62, 48) * (0.34f + 0.18f * progress);
        var edge = new Color(255, 118, 86) * 0.9f;
        var left = (int)MathF.Floor((shape.X - shape.Extent) * T / cell) - 1;
        var right = (int)MathF.Ceiling((shape.X + shape.Extent) * T / cell) + 1;
        var top = (int)MathF.Floor((shape.Y - shape.Extent) * T / cell) - 1;
        var bottom = (int)MathF.Ceiling((shape.Y + shape.Extent) * T / cell) + 1;
        var footPx = (int)(WorldGeometry.FootBelow * T);

        for (var row = top; row <= bottom; row++)
        {
            var y = (row + 0.5f) * cellTiles;
            var runStart = left;
            Color? run = null;
            for (var col = left; col <= right + 1; col++)
            {
                var x = (col + 0.5f) * cellTiles;
                Color? here = null;
                if (col <= right && shape.Contains(x, y))
                {
                    var onEdge = !shape.Contains(x - cellTiles, y) || !shape.Contains(x + cellTiles, y) ||
                                 !shape.Contains(x, y - cellTiles) || !shape.Contains(x, y + cellTiles);
                    here = onEdge ? edge : shape.Depth(x, y) <= progress ? deep : pale;
                }
                if (here == run) continue;
                if (run is { } color) Fill(ox + runStart * cell, oy + row * cell + footPx, (col - runStart) * cell, cell, color);
                run = here;
                runStart = col;
            }
        }
    }

    public void AddWorldActorDraws(
        GameState state,
        ZoneId zoneId,
        int ox,
        int oy,
        float time,
        List<(float Y, int Order, Action Draw)> draws)
    {
        var combat = state.Combat;
        if (combat == null || !combat.Active || combat.Zone != zoneId) return;

        for (var i = 0; i < combat.Enemies.Count; i++)
        {
            var (captured, key) = (combat.Enemies[i], ZoneRenderer.Enemies + i);
            if (!captured.IsAlive) continue;
            var finisher = captured.Archetype == EnemyArchetype.EarlyRocco ? combat.Finisher : null;
            // In the air he passes in front of everything
            var sortY = WorldGeometry.ActorSortY(captured.WorldY) + (finisher is { IsAirborne: true } ? 100f : 0f);
            draws.Add((sortY, draws.Count, () => DrawCombatEnemy(key, combat, captured, finisher, ox, oy, time)));
        }

        if (combat.FairMaze != null)
        {
            foreach (var band in combat.FairMaze.MarchingBands)
            {
                var captured = band;
                draws.Add((WorldGeometry.ActorSortY(captured.WorldY), draws.Count, () =>
                    DrawMarchingBand(captured, ox, oy, time)));
            }

            // Lou is behind the glass, so the front of the tank covers his legs
            draws.Add((WorldGeometry.ActorSortY(LouInTheTank.Y), draws.Count, () => DrawHelper(new FairPerson(SceneCast.Lou, LouInTheTank.X, LouInTheTank.Y, Direction.S), ox, oy, time)));
        }

        if (combat.Fair is { } fair)
        {
            foreach (var person in FairRounds.People(state, fair))
                draws.Add((WorldGeometry.ActorSortY(person.Y), draws.Count, () => DrawHelper(person, ox, oy, time)));
        }
    }

    private static readonly ScenePoint LouInTheTank = new(12.9f, 4.2f);

    public void DrawWorldForegroundEffects(GameState state, ZoneId zoneId, int ox, int oy, float time)
    {
        var combat = state.Combat;
        if (combat == null || !combat.Active || combat.Zone != zoneId) return;

        _batch.Surface = Surface.OnTop;
        if (combat.FairMaze is { } maze)
        {
            Tag(maze.ConfettiCannonX, maze.ConfettiCannonY - 1.5f, maze.ConfettiTimer);
            Tag(maze.DunkTankX, maze.DunkTankY + 0.55f, maze.DunkTankCooldown);
        }

        void Tag(float x, float y, float wait)
        {
            var near = state.LocalPlayer.Zone == zoneId && SceneStage.Distance(state.LocalPlayer, x, y) < 2.6f;
            var text = wait > 0f ? $"{MathF.Ceiling(wait)}" : near ? "[E]" : "READY";
            var (cx, cy, w) = (ox + (int)(x * T), oy + (int)(y * T), text.Length * 7);
            Fill(cx - w / 2 - 3, cy - 2, w + 5, 12, new Color(42, 24, 16) * 0.8f);
            DrawMiniText(text, cx - w / 2, cy, wait > 0f ? new Color(196, 180, 160) : new Color(255, 228, 118));
        }

        // Player textbook shields, parry starbursts, dodge dust, downed revive
        foreach (var p in state.Players)
        {
            if (p.Zone != zoneId) continue;
            var pc = combat.GetOrCreatePlayerCombat(p.PlayerId);
            var px = ox + (int)MathF.Round(p.WorldX * T);
            var py = oy + (int)MathF.Round(p.WorldY * T) - 18;

            if (pc.IsBlocking)
            {
                var parryReady = pc.BlockHeldTime <= CombatSystem.ParryWindowSeconds;
                var shieldColor = parryReady ? new Color(255, 224, 104) : new Color(118, 194, 232);
                DrawRing(px, py, 20, shieldColor * 0.9f);
                if (_art.Act1Vfx != null)
                {
                    BlitVfx(parryReady ? 5 : 4, 0, px + 2, py - 14, 24, 24, Color.White);
                }
            }

            if (pc.ParryFlashTimer > 0f)
            {
                DrawRing(px, py, 26, new Color(255, 232, 118));
                if (_art.Act1Vfx != null)
                {
                    BlitVfx(6, 0, px - 18, py - 18, 36, 36, Color.White);
                }
            }

            if (pc.DodgeTimer > 0f)
            {
                if (_art.Act1Vfx != null)
                {
                    BlitVfx(7, 0, px - 16, py + 2, 32, 32, Color.White * 0.85f);
                }
                else
                {
                    DrawDisk(px, py + 12, 12, new Color(242, 230, 208) * 0.55f);
                }
            }

            if (pc.Downed && combat.Finisher == null)
            {
                DrawRing(px, py + 8, 22, new Color(224, 68, 56) * (0.6f + 0.4f * MathF.Sin(time * 8f)));
                DrawMiniText("REVIVE", px - 18, py - 24, new Color(255, 244, 196));
                if (pc.ReviveProgress > 0.01f)
                {
                    Fill(px - 18, py - 14, 36, 5, new Color(42, 24, 16));
                    Fill(px - 17, py - 13, (int)(34 * Math.Clamp(pc.ReviveProgress, 0f, 1f)), 3, new Color(118, 216, 124));
                }
            }
        }

        _batch.Surface = Surface.InAir;
        // Slapstick attack slash arcs using act1-vfx.png hit bursts & crescent arcs
        foreach (var arc in combat.SlashArcs)
        {
            var ax = ox + (int)MathF.Round(arc.WorldX * T);
            var ay = oy + (int)MathF.Round(arc.WorldY * T) - 12;
            var r = (int)MathF.Round(arc.Radius * T);
            var alpha = Math.Clamp(arc.Remaining / Math.Max(0.05f, arc.Duration), 0f, 1f);
            var col = arc.Kind switch
            {
                AttackKind.Heavy => new Color(248, 152, 62),
                AttackKind.Light3 => new Color(255, 228, 114),
                _ => new Color(255, 248, 228)
            };
            if (_art.Act1Vfx != null)
            {
                var vfxCol = arc.Kind switch
                {
                    AttackKind.Heavy => 3,
                    AttackKind.Light3 => 2,
                    AttackKind.Light2 => 1,
                    _ => 0
                };
                var sz = Math.Max(32, r * 2);
                BlitVfx(vfxCol, 0, ax - sz / 2, ay - sz / 2, sz, sz, Color.White * alpha);
            }
            else
            {
                DrawRing(ax, ay, r, col * alpha);
            }
        }

        // Combat impact particles & dust puffs
        foreach (var pt in combat.Particles)
        {
            var alpha = Math.Clamp(pt.Remaining / Math.Max(0.05f, pt.Duration), 0f, 1f);
            var px = ox + (int)MathF.Round(pt.WorldX * T);
            var py = oy + (int)MathF.Round(pt.WorldY * T) - 10;
            var sz = (int)MathF.Round(pt.SizePx);
            Fill(px - sz / 2, py - sz / 2, sz, sz, ParseHex(pt.ColorHex) * alpha);
        }
    }

    /// <summary>Draws Boss HP bar, Fair Maze cameo banner, and Tessa-synced Combat Gadget Hotbar on the 1600x960 HUD.</summary>
    public void DrawCombatHud(GameState state, int mouseX, int mouseY, float time)
    {
        var combat = state.Combat;
        if (combat == null || !combat.Active || combat.Zone != state.LocalPlayer.Zone) return;

        // Top-center Boss HP Bar
        var boss = combat.PrimaryBoss;
        if (boss != null)
        {
            var barBox = new UiRect(460, 14, 680, 74);
            _skin.Window(barBox);
            _skin.Act1Icon(Act1Atlas.UiRedChalkEmblem, barBox.X + 16, barBox.Y + 10, 20, 20);
            var guarded = combat.Fair is { } chalked && FairRounds.IsGuarded(chalked, boss);
            var statusTag = boss.VulnerableTimer > 0f ? "  VULNERABLE!" : (boss.StunTimer > 0f ? "  STUNNED!" : combat.Finisher != null ? "  UNSTOPPABLE!" : guarded ? "  WRAPPED IN CHALK" : "");
            _skin.HudText(boss.Name + statusTag, barBox.X + 42, barBox.Y + 12, 1,
                boss.VulnerableTimer > 0f ? UiSkin.Confirm : UiSkin.Ink);

            var hpText = $"{(int)MathF.Ceiling(boss.Hp)}/{(int)boss.MaxHp}";
            _skin.HudText(hpText, barBox.Right - 18 - UiSkin.TextWidth(hpText, 1), barBox.Y + 12, 1, UiSkin.WoodDark);

            var ratio = boss.Hp / Math.Max(1f, boss.MaxHp);
            var fillCol = boss.VulnerableTimer > 0f
                ? new Color(242, 184, 62)
                : new Color(204, 58, 52);
            _skin.ColorBar(barBox.X + 18, barBox.Y + 38, barBox.W - 36, 20, ratio, fillCol);
            if (combat.Fair != null)
                foreach (var mark in FairRounds.BarMarks) _skin.Fill(barBox.X + 17 + (int)((barBox.W - 36) * mark), barBox.Y + 38, 3, 20, UiSkin.Ink);
        }

        var banner = combat.BossBannerText;
        if (!string.IsNullOrEmpty(banner))
        {
            var rect = new UiRect(410, 96, 780, 34);
            _skin.TooltipCard(rect, false);
            var clipped = UiSkin.Trim(banner, 84);
            _skin.HudText(clipped, rect.CenterX - UiSkin.TextWidth(clipped, 1) / 2, rect.Y + 9, 1, UiSkin.Ink);
        }

        if (combat.Lesson is { } lesson)
        {
            var card = new UiRect(410, 136, 780, 52);
            var (title, text) = FightLesson.Prompt(lesson.Step);
            var needed = FightLesson.Needed(lesson.Step);
            _skin.TooltipCard(card, true);
            _skin.HudText(title, card.X + 20, card.Y + 15, 2, UiSkin.WoodDark);
            _skin.HudText(text, card.X + 130, card.Y + 18, 1, UiSkin.Ink);
            for (var i = 0; i < needed; i++)
            {
                var pip = new UiRect(card.Right - 24 - (needed - i) * 30, card.Y + 15, 22, 22);
                _skin.Fill(pip, UiSkin.WoodDark);
                _skin.Fill(pip.Inset(3), i < lesson.Done ? UiSkin.Confirm : UiSkin.Parchment);
            }
        }

        if (combat.Rounds is { } rounds)
        {
            var card = new UiRect(410, 136, 780, 52);
            var (title, text) = RooftopRounds.Prompt(rounds);
            _skin.TooltipCard(card, true);
            _skin.HudText(title, card.X + 20, card.Y + 15, 2, UiSkin.WoodDark);
            _skin.HudText(text, card.X + 236, card.Y + 18, 1, UiSkin.Ink);
            for (var i = 0; i < RooftopRounds.Count; i++)
            {
                var pip = new UiRect(card.Right - 24 - (RooftopRounds.Count - i) * 30, card.Y + 15, 22, 22);
                _skin.Fill(pip, UiSkin.WoodDark);
                _skin.Fill(pip.Inset(3), i < rounds.Round || i == rounds.Round && rounds.BreakTimer > 0f ? UiSkin.Confirm : UiSkin.Parchment);
            }
        }

        if (combat.Fair is { } fair)
        {
            var card = new UiRect(460, 96, 680, 64);
            var (title, text) = FairRounds.Prompt(fair);
            _skin.TooltipCard(card, true);
            _skin.HudText(title, card.X + 20, card.Y + 12, 2, UiSkin.WoodDark);
            _skin.HudText(text, card.X + 20, card.Y + 38, 1, UiSkin.Ink);
            for (var i = 0; i < FairRounds.Count; i++)
            {
                var pip = new UiRect(card.Right - 20 - (FairRounds.Count - i) * 28, card.Y + 10, 22, 22);
                _skin.Fill(pip, UiSkin.WoodDark);
                _skin.Fill(pip.Inset(3), i < fair.Round || i == fair.Round && fair.BreakTimer > 0f ? UiSkin.Confirm : UiSkin.Parchment);
            }
        }

        // Bottom Combat Gadget Hotbar + Control Legend
        var player = state.LocalPlayer;
        var pc = combat.GetOrCreatePlayerCombat(player.PlayerId);
        // The keys rest where people talk, and make room for whoever has something to say.
        if (CombatRemarks.LineFor(state) == null)
        {
            var controlsPill = DialogueLayout.ControlsPill;
            _skin.TooltipCard(controlsPill, false);
            const string controls = "[J/LMB] Combo  |  [K/RMB] Heavy  |  [Space] Dodge  |  [L/Q] Block/Parry  |  [F] Gadget  |  [1-5] Select";
            _skin.HudText(controls, controlsPill.CenterX - UiSkin.TextWidth(controls, 1) / 2, controlsPill.Y + 7, 1, UiSkin.Ink);
        }

        var bar = DialogueLayout.CombatHotbar;
        _skin.Window(bar);
        for (var i = 0; i < CombatSystem.HotbarGadgets.Length; i++)
        {
            var g = CombatSystem.HotbarGadgets[i];
            var slot = HudLayout.HotbarSlotAt(bar, i);
            var sel = player.HotbarIndex == i;
            var stock = CombatSystem.GetGadgetStockCount(state, g);
            _skin.HotbarSlot(slot, $"{i + 1}", sel, slot.Contains(mouseX, mouseY));

            var cd = pc.GadgetCooldowns.TryGetValue(g, out var rem) ? rem : 0f;
            var tint = cd > 0f ? Color.White * 0.35f : Color.White;

            if (_art.Act1Vfx != null)
            {
                var (vx, vy) = g switch
                {
                    GadgetKind.ChalkCloud => (2, 1),
                    GadgetKind.WalkieDecoy => (1, 2),
                    GadgetKind.StinkPellet => (6, 1),
                    GadgetKind.HallPassFlash => (4, 2),
                    GadgetKind.GingerFizz => (6, 2),
                    _ => (0, 0)
                };
                _skin.Act1VfxIcon(vx, vy, slot.CenterX - 14, slot.Y + 4, 28, 28, tint);
            }

            var stockTag = stock > 0 ? $"x{stock}" : "KIT";
            _skin.HudText(stockTag, slot.X + 6, slot.Bottom - 16, 1, stock > 0 ? new Color(255, 228, 118) : new Color(218, 204, 184));

            if (cd > 0f)
            {
                var cdTxt = $"{cd:0.0}s";
                _skin.Fill(slot.X + 4, slot.Y + 4, slot.W - 8, slot.H - 8, Color.Black * 0.58f);
                _skin.HudText(cdTxt, slot.CenterX - UiSkin.TextWidth(cdTxt, 1) / 2, slot.Y + 20, 1, UiSkin.Cream);
            }
        }
    }

    /// <summary>Celebratory Act 1 Complete summary overlay after defeating Viper Crane and recovering Chief Vance's badge.</summary>
    public void DrawAct1Victory(GameState state, int mouseX, int mouseY)
    {
        var v = state.Act1Victory;
        if (v == null || !v.Showing) return;

        _skin.Dim(0.62f);
        var win = new UiRect(240, 110, 1120, 740);
        _skin.Window(win);

        // Golden header badge banner with bespoke Mayor's Star Badge icons!
        var header = new UiRect(win.X + 36, win.Y + 28, win.W - 72, 86);
        _skin.ParchmentPanel(header);
        _skin.Stroke(header, new Color(214, 158, 46));
        _skin.Act1Icon(Act1Atlas.UiMayorsStarBadgeLg, header.X + 18, header.Y + 18, 48, 48);
        _skin.Act1Icon(Act1Atlas.UiMayorsStarBadgeLg, header.Right - 66, header.Y + 18, 48, 48);
        const string title = "ACT 1 COMPLETE - THE BADGE IS BACK IN ITS CASE";
        _skin.HudText(title, header.CenterX - UiSkin.TextWidth(title, 2) / 2, header.Y + 16, 2, UiSkin.Confirm);
        const string sub = "The fees are paid until the end of term, so you may as well finish it. Danny has saved you a seat.";
        _skin.HudText(sub, header.CenterX - UiSkin.TextWidth(sub, 1) / 2, header.Y + 52, 1, UiSkin.Ink);

        // Left column: Campaign & Combat Stats
        var left = new UiRect(win.X + 36, win.Y + 132, 504, 340);
        _skin.ParchmentPanel(left);
        _skin.HudText("Case Dossier Summary", left.X + 18, left.Y + 14, 2, UiSkin.Ink);
        var sy = left.Y + 52;
        DrawStatRow(left, sy, "Days Undercover", $"Day {v.DaysSpent} (Week {v.WeekReached})"); sy += 34;
        DrawStatRow(left, sy, "Clues Pinned", $"{v.CluesCollected}"); sy += 34;
        DrawStatRow(left, sy, "Syndicate Goons KO'd", $"{v.EnemiesDefeated}"); sy += 34;
        DrawStatRow(left, sy, "Gadgets Deployed", $"{v.GadgetsUsed}"); sy += 34;
        DrawStatRow(left, sy, "Co-op Tag-Team Assists", $"{v.TagTeamAssists}"); sy += 34;
        DrawStatRow(left, sy, "Cover-Blown Resets", $"{v.CoverBlownCount}"); sy += 34;
        DrawStatRow(left, sy, "Precinct Stipend", $"${state.Money}");

        // Right column: 5 Skills (with bespoke skill icons!) & Top Friendships
        var right = new UiRect(left.Right + 24, win.Y + 132, 520, 340);
        _skin.ParchmentPanel(right);
        _skin.HudText("Detective Skills & Campus Allies", right.X + 18, right.Y + 14, 2, UiSkin.Ink);
        var ry = right.Y + 50;
        foreach (var skill in SkillSystem.AllSkills)
        {
            var lv = v.SkillLevels.TryGetValue(skill, out var found) ? found : 1;
            _skin.SkillIcon(skill, right.X + 16, ry - 2, 20);
            _skin.HudText($"{SkillSystem.Label(skill)}  Lv {lv}", right.X + 42, ry, 1, UiSkin.Ink);
            _skin.ColorBar(right.X + 236, ry + 2, 260, 14, lv / 10f, new Color(96, 168, 92));
            ry += 30;
        }
        ry += 12;
        _skin.HudText("Top Friendships", right.X + 18, ry, 1, UiSkin.WoodDark);
        ry += 24;
        foreach (var friend in v.TopFriendships)
        {
            _skin.HudText("- " + friend, right.X + 22, ry, 1, UiSkin.Ink);
            ry += 22;
        }

        // Act 2 Teaser Box
        var teaser = new UiRect(win.X + 36, win.Y + 492, win.W - 72, 134);
        _skin.TooltipCard(teaser, false);
        _skin.HudText("NEXT CASE: ACT 2 - HARBOURVIEW INTERNATIONAL ACADEMY", teaser.X + 18, teaser.Y + 14, 2, UiSkin.WoodDark);
        _skin.Wrapped(v.NextActTeaser, teaser.X + 18, teaser.Y + 48, 1, UiSkin.Ink, 108);

        // Continue Free-Roam button
        var btn = Act1VictoryContinueButton();
        _skin.Button(btn, "Continue Free-Roam [Space]", true, btn.Contains(mouseX, mouseY), false);
    }

    public static UiRect Act1VictoryContinueButton() => new(590, 766, 420, 52);

    private void DrawStatRow(UiRect box, int y, string label, string value)
    {
        _skin.HudText(label, box.X + 18, y, 1, UiSkin.WoodDark);
        _skin.HudText(value, box.Right - 18 - UiSkin.TextWidth(value, 1), y, 1, UiSkin.Ink);
    }

    private void DrawCombatEnemy(int key, CombatState combat, CombatEnemy enemy, RoccoFinisherState? finisher, int ox, int oy, float time)
    {
        var rect = WorldGeometry.ActorRect(enemy.WorldX, enemy.WorldY);
        var dest = new Rectangle(ox + rect.X, oy + rect.Y, rect.W, rect.H);

        _batch.Follow(key, dest.X, dest.Y);
        // In the air he is drawn in front of everybody, but his shadow stays where he is.
        _batch.Surface = Surface.Standing(dest.Bottom) with { Casts = !enemy.IsDecoy };
        // A reflection has no shadow, which is how to tell. So the real one's is easy to see while there are any.
        if (!enemy.IsDecoy) Act1Fixtures.DrawActorShadow(_batch, _art, dest);
        if (combat.Fair is { Post: FairPost.Mirrors } && enemy.IsBoss) Act1Fixtures.DrawShadow(_batch, _art, new Rectangle(dest.X - 2, dest.Bottom - 11, dest.Width + 4, 16));

        var standing = _batch.Surface;
        _batch.Surface = ZoneRenderer.SelfLit;
        if (finisher != null)
        {
            DrawFinisherGround(finisher, dest.Center.X, dest.Bottom - 6, time);
            var leap = finisher.LeapProgress;
            dest.Y -= (int)(4f * leap * (1f - leap) * 2.4f * T);
        }

        // Vulnerable gold aura (Confetti Cannon!)
        if (enemy.VulnerableTimer > 0f)
        {
            DrawRing(dest.Center.X, dest.Bottom - 10, 22, new Color(255, 224, 96));
        }

        _batch.Surface = standing;
        var isCrew = enemy.Sheet == CastSheet.Crew;
        var sheet = isCrew ? _art.Act1Crew : _art.Act1Characters ?? _art.Characters;
        var hasAct1 = isCrew || _art.Act1Characters != null;
        var fightingRow = isCrew ? PlayerSprites.CrewSize : 20;
        var safeRow = Math.Clamp(enemy.SpriteRow, 0, hasAct1 ? fightingRow - 1 : Math.Max(0, sheet.Height / WorldGeometry.ActorHeight - 1));

        Rectangle src;
        if (hasAct1 && (enemy.StunTimer > 0f || enemy.HurtFlashTimer > 0.04f))
        {
            var kbCol = ((int)(time * 8f) & 1) == 0 ? 22 : 23;
            src = new Rectangle(kbCol * WorldGeometry.ActorWidth, (fightingRow + safeRow) * WorldGeometry.ActorHeight, WorldGeometry.ActorWidth, WorldGeometry.ActorHeight);
        }
        else if (hasAct1 && (enemy.AiState is EnemyAiState.Windup or EnemyAiState.Dash || finisher is { IsAirborne: true }))
        {
            var atkCol = enemy.Facing == Direction.W ? 17 : 16;
            src = new Rectangle(atkCol * WorldGeometry.ActorWidth, (fightingRow + safeRow) * WorldGeometry.ActorHeight, WorldGeometry.ActorWidth, WorldGeometry.ActorHeight);
        }
        else if (hasAct1 && enemy.AiState == EnemyAiState.Recover)
        {
            var recCol = enemy.Facing == Direction.W ? 27 : 26;
            src = new Rectangle(recCol * WorldGeometry.ActorWidth, (fightingRow + safeRow) * WorldGeometry.ActorHeight, WorldGeometry.ActorWidth, WorldGeometry.ActorHeight);
        }
        else
        {
            var dir = enemy.Facing switch
            {
                Direction.N => 0,
                Direction.E => 1,
                Direction.S => 2,
                Direction.W => 3,
                _ => throw new ArgumentOutOfRangeException(nameof(enemy.Facing), enemy.Facing, null)
            };
            var frame = enemy.WalkPhase > 0.01f ? 2 + ((int)enemy.WalkPhase % 4) : 0;
            src = new Rectangle((dir * 7 + frame) * WorldGeometry.ActorWidth, safeRow * WorldGeometry.ActorHeight, WorldGeometry.ActorWidth, WorldGeometry.ActorHeight);
        }

        var baseTint = enemy.IsBoss || enemy.IsDecoy || isCrew ? Color.White : new Color(224, 178, 178);
        var poweringUp = enemy.AiState == EnemyAiState.Windup || finisher is { Stage: RoccoFinisherStage.Taunt };
        var tint = enemy.HurtFlashTimer > 0f
            ? new Color(255, 160, 140)
            : (poweringUp && MathF.Sin(time * 24f) > 0f
                ? new Color(255, 198, 120)
                : (enemy.SlowTimer > 0f ? new Color(180, 236, 172) : baseTint));
        _batch.Draw(sheet, dest, src, tint);
        _batch.Surface = Surface.InAir;

        if (combat.Fair is { } fair && enemy.IsBoss && _art.Act1Vfx != null)
        {
            if (FairRounds.IsGuarded(fair, enemy))
            {
                for (var i = 0; i < 5; i++)
                {
                    var turn = time * 2.6f + i * MathF.Tau / 5f;
                    BlitVfx((i + (int)(time * 6f)) % 5, 1, dest.Center.X - 11 + (int)(MathF.Cos(turn) * 17f), dest.Center.Y - 2 + (int)(MathF.Sin(turn) * 7f) - i * 4, 22, 22, new Color(222, 58, 54) * 0.8f);
                }
            }
            if (fair.MarkTimer > 0f)
            {
                var top = dest.Y - 34 + (int)(MathF.Sin(time * 9f) * 3f);
                for (var i = 0; i < 6; i++) Fill(dest.Center.X - 6 + i, top + i * 2, 12 - i * 2, 2, new Color(255, 224, 96));
                Fill(dest.Center.X - 2, top - 8, 4, 8, new Color(255, 224, 96));
            }
        }

        _batch.Surface = Surface.OnTop;
        // Overhead HP bar. A reflection copies his, too.
        var likeBoss = enemy.IsBoss || enemy.IsDecoy;
        var shown = enemy.IsDecoy ? combat.PrimaryBoss ?? enemy : enemy;
        var barW = likeBoss ? 40 : 28;
        var bx = dest.Center.X - barW / 2;
        var by = dest.Y - 8;
        Fill(bx - 1, by - 1, barW + 2, 6, new Color(42, 24, 16));
        Fill(bx, by, (int)MathF.Round(barW * Math.Clamp(shown.Hp / Math.Max(1f, shown.MaxHp), 0f, 1f)), 4,
            likeBoss ? new Color(214, 58, 52) : new Color(232, 118, 64));

        // Orbiting stun stars from act1-vfx.png
        if (enemy.StunTimer > 0f)
        {
            if (_art.Act1Vfx != null)
            {
                var sp = ((int)(time * 6f) & 1) == 0 ? 4 : 5;
                BlitVfx(sp, 2, dest.Center.X - 10, dest.Y - 26, 20, 20, Color.White);
            }
            else
            {
                for (var s = 0; s < 3; s++)
                {
                    var ang = time * 6f + s * 2.1f;
                    var sx = dest.Center.X + (int)(MathF.Cos(ang) * 12f);
                    var sy = dest.Y - 12 + (int)(MathF.Sin(ang) * 4f);
                    Fill(sx - 2, sy - 2, 4, 4, new Color(255, 224, 92));
                }
            }
        }

        // Crisp enemy tag
        var tag = combat.Fair != null && likeBoss ? "Viper" : likeBoss || enemy.Sheet == CastSheet.Crew ? enemy.Name.Split(' ')[0] : "GOON";
        var tw = tag.Length * 7;
        Fill(dest.Center.X - tw / 2 - 2, dest.Bottom, tw + 4, 10, new Color(128, 32, 28) * 0.85f);
        DrawMiniText(tag, dest.Center.X - tw / 2, dest.Bottom + 1, new Color(255, 244, 196));
    }

    /// <summary>Gold while he powers up and cream dust when he lands, so it never looks like a red warning to step out of.</summary>
    private void DrawFinisherGround(RoccoFinisherState finisher, int cx, int cy, float time)
    {
        switch (finisher.Stage)
        {
            case RoccoFinisherStage.Taunt:
                var build = Math.Clamp(finisher.Elapsed / RoccoFinisher.TauntSeconds, 0f, 1f);
                DrawDisk(cx, cy, (int)(22 + 14 * build), new Color(255, 196, 48) * (0.45f + 0.25f * build));
                for (var i = 0; i < 3; i++)
                {
                    var inward = 1f - (time * 1.4f + i / 3f) % 1f;
                    DrawRing(cx, cy, (int)(20 + 44 * inward), new Color(255, 240, 150) * (1f - 0.7f * inward));
                }
                break;

            case RoccoFinisherStage.Leap:
                DrawDisk(cx, cy, (int)(8 + 12 * finisher.LeapProgress), new Color(30, 18, 12) * 0.35f);
                break;

            case RoccoFinisherStage.Flattened:
                var spread = Math.Clamp(finisher.Elapsed / 0.6f, 0f, 1f);
                for (var i = 0; i < 3; i++)
                    DrawRing(cx, cy, (int)((spread * 12f - i * 0.5f) * T), new Color(255, 246, 228) * (1f - spread));
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(finisher.Stage), finisher.Stage, null);
        }
    }

    /// <summary>The three of them from the band, in step, the tuba bringing up the rear.</summary>
    private void DrawMarchingBand(MarchingBandUnit band, int ox, int oy, float time)
    {
        string[] players = [SceneCast.TubaPlayer, SceneCast.Trumpeter, SceneCast.Drummer];
        for (var i = 0; i < players.Length; i++)
        {
            var x = band.WorldX + (i - 1) * 0.72f * band.Dir;
            DrawStanding(players[i], x, band.WorldY + (i % 2) * 0.12f, band.Dir > 0 ? Direction.E : Direction.W, 2 + ((int)(time * 9f) + i) % 4, ox, oy);
        }
    }

    private void DrawHelper(FairPerson person, int ox, int oy, float time)
    {
        var dest = DrawStanding(person.Key, person.X, person.Y, person.Facing, (int)(time * 1.5f) % 2, ox, oy);
        var label = person.Key == SceneCast.Mercer ? "MS. MERCER" : SceneCast.Get(person.Key).Name.Split(' ') is var name && name[0] == "Uncle" ? "LOU" : name[0].ToUpperInvariant();
        var w = label.Length * 7;
        _batch.Surface = Surface.OnTop;
        Fill(dest.Center.X - w / 2 - 2, dest.Bottom, w + 4, 10, new Color(38, 84, 52) * 0.85f);
        DrawMiniText(label, dest.Center.X - w / 2, dest.Bottom + 1, new Color(214, 252, 206));
    }

    private Rectangle DrawStanding(string key, float x, float y, Direction facing, int frame, int ox, int oy)
    {
        var rect = WorldGeometry.ActorRect(x, y);
        var dest = new Rectangle(ox + rect.X, oy + rect.Y, rect.W, rect.H);
        Act1Fixtures.DrawActorShadow(_batch, _art, dest);
        var sheet = _skin.SheetOf(SceneCast.Get(key).Look);
        _batch.Draw(sheet.Texture, dest, sheet.WalkFrame(facing, frame), Color.White);
        return dest;
    }

    private void BlitVfx(int col, int row, int x, int y, int w, int h, Color tint) =>
        _batch.Draw(_art.Act1Vfx!, new Rectangle(x, y, w, h), Act1Atlas.VfxRect(col, row), tint);

    private void DrawDisk(int cx, int cy, int r, Color color)
    {
        if (r <= 1) return;
        for (var dy = -r; dy <= r; dy += 2)
        {
            var span = (int)MathF.Sqrt(Math.Max(0, r * r - dy * dy));
            Fill(cx - span, cy + dy, span * 2, 2, color);
        }
    }

    private void DrawRing(int cx, int cy, int r, Color color)
    {
        if (r <= 2) return;
        const int steps = 28;
        for (var i = 0; i < steps; i++)
        {
            var ang = (MathF.PI * 2f / steps) * i;
            var px = cx + (int)MathF.Round(MathF.Cos(ang) * r);
            var py = cy + (int)MathF.Round(MathF.Sin(ang) * r);
            Fill(px - 1, py - 1, 3, 3, color);
        }
    }

    private void Fill(int x, int y, int w, int h, Color color) =>
        _batch.Draw(_art.Pixel, new Rectangle(x, y, w, h), color);

    private void Stroke(int x, int y, int w, int h, Color color)
    {
        Fill(x, y, w, 1, color);
        Fill(x, y + h - 1, w, 1, color);
        Fill(x, y, 1, h, color);
        Fill(x + w - 1, y, 1, h, color);
    }

    private void DrawMiniText(string text, int x, int y, Color color)
    {
        var cx = x;
        foreach (var ch in text)
        {
            var code = ch - 32;
            if (code is >= 0 and < 96)
            {
                _batch.Draw(_art.Font, new Rectangle(cx, y, 7, 9), new Rectangle((code % 16) * 8, (code / 16) * 10, 8, 10), color);
            }
            cx += 7;
        }
    }

    private static Color ParseHex(string hex)
    {
        if (string.IsNullOrEmpty(hex) || hex.Length < 7 || hex[0] != '#') return Color.White;
        if (byte.TryParse(hex.AsSpan(1, 2), System.Globalization.NumberStyles.HexNumber, null, out var r) &&
            byte.TryParse(hex.AsSpan(3, 2), System.Globalization.NumberStyles.HexNumber, null, out var g) &&
            byte.TryParse(hex.AsSpan(5, 2), System.Globalization.NumberStyles.HexNumber, null, out var b))
        {
            return new Color(r, g, b);
        }
        return Color.White;
    }
}
