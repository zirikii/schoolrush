using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// Renders real-time slapstick action combat VFX, enemy telegraphs, Fair Maze hazards & cameos,
/// Boss HP bar, Gadget Hotbar, and the Act 1 Complete celebration screen.
/// </summary>
public sealed class CombatRenderer
{
    private const int T = Constants.TileSize;
    private readonly SpriteBatch _batch;
    private readonly ContentBank _art;
    private readonly UiSkin _skin;

    public CombatRenderer(SpriteBatch batch, ContentBank art, UiSkin skin)
    {
        _batch = batch;
        _art = art;
        _skin = skin;
    }

    public void DrawWorldGroundEffects(GameState state, ZoneId zoneId, int ox, int oy, float time)
    {
        var combat = state.Combat;
        if (combat == null || !combat.Active || combat.Zone != zoneId) return;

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
            var cy = oy + (int)MathF.Round(fx.WorldY * T);
            var r = (int)MathF.Round(fx.Radius * T);
            var alpha = Math.Clamp(fx.Remaining / Math.Max(0.2f, fx.Duration), 0.15f, 1f);

            switch (fx.Kind)
            {
                case AreaEffectKind.ChalkCloud:
                    DrawDisk(cx, cy, r, new Color(255, 250, 240) * (0.45f * alpha));
                    DrawDisk(cx + 8, cy - 6, (int)(r * 0.65f), new Color(242, 236, 224) * (0.5f * alpha));
                    DrawDisk(cx - 10, cy + 5, (int)(r * 0.55f), new Color(255, 252, 246) * (0.5f * alpha));
                    DrawRing(cx, cy, r, new Color(255, 246, 228) * (0.85f * alpha));
                    break;

                case AreaEffectKind.WalkieDecoy:
                    var waveR = (int)(12 + ((time * 48f) % 42f));
                    DrawRing(cx, cy, waveR, new Color(246, 212, 118) * 0.85f);
                    Fill(cx - 6, cy - 10, 12, 16, new Color(56, 62, 74));
                    Fill(cx + 2, cy - 18, 2, 10, new Color(180, 188, 198));
                    Fill(cx - 3, cy - 7, 6, 4, new Color(124, 218, 126));
                    DrawMiniText("BZZT", cx - 12, cy - 26, new Color(246, 212, 118));
                    break;

                case AreaEffectKind.StinkPellet:
                    DrawDisk(cx, cy, r, new Color(118, 198, 86) * (0.42f * alpha));
                    DrawRing(cx, cy, r, new Color(76, 152, 54) * (0.75f * alpha));
                    break;

                case AreaEffectKind.HallPassPulse:
                    var expand = (int)(r * (1.0f - fx.Remaining / Math.Max(0.1f, fx.Duration)));
                    DrawRing(cx, cy, Math.Max(10, expand), new Color(126, 200, 227) * 0.9f);
                    DrawRing(cx, cy, Math.Max(6, expand - 6), new Color(255, 246, 228) * 0.7f);
                    break;

                case AreaEffectKind.DunkSplash:
                    DrawDisk(cx, cy, r, new Color(96, 188, 228) * (0.48f * alpha));
                    DrawRing(cx, cy, r, new Color(224, 248, 255) * (0.85f * alpha));
                    break;

                case AreaEffectKind.ConfettiBurst:
                    DrawRing(cx, cy, r, new Color(246, 212, 118) * (0.7f * alpha));
                    for (var c = 0; c < 18; c++)
                    {
                        var ang = c * 0.35f + time * 2.2f;
                        var dist = (r * 0.25f) + ((c * 17) % Math.Max(12, r));
                        var px = cx + (int)(MathF.Cos(ang) * dist * 0.75f);
                        var py = cy + (int)(MathF.Sin(ang) * dist * 0.55f);
                        var col = (c % 4) switch
                        {
                            0 => new Color(232, 78, 72),
                            1 => new Color(246, 212, 118),
                            2 => new Color(96, 188, 228),
                            _ => new Color(126, 216, 126)
                        };
                        Fill(px, py, 5, 5, col * alpha);
                    }
                    break;

                case AreaEffectKind.EnemyChalkBomb:
                    DrawDisk(cx, cy, r, new Color(208, 56, 52) * (0.42f * alpha));
                    DrawRing(cx, cy, r, new Color(255, 138, 120) * (0.9f * alpha));
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(fx.Kind), fx.Kind, null);
            }
        }

        // 3. Enemy Telegraph Wind-Up Danger Zones
        foreach (var enemy in combat.Enemies)
        {
            if (!enemy.IsAlive || enemy.AiState != EnemyAiState.Windup) continue;
            var prog = enemy.WindupProgress;
            var ex = ox + (int)MathF.Round(enemy.WorldX * T);
            var ey = oy + (int)MathF.Round(enemy.WorldY * T);
            var radiusTiles = enemy.PendingMove switch
            {
                EnemyMoveKind.WillowSuplex => 2.55f,
                EnemyMoveKind.CaneWhip => 2.35f,
                EnemyMoveKind.ChalkBombToss => 2.1f,
                EnemyMoveKind.ShieldBash => 2.0f,
                _ => 1.75f
            };
            var rx = enemy.PendingMove == EnemyMoveKind.ChalkBombToss ? ox + (int)MathF.Round(enemy.TargetX * T) : ex;
            var ry = enemy.PendingMove == EnemyMoveKind.ChalkBombToss ? oy + (int)MathF.Round(enemy.TargetY * T) : ey;
            var rPx = (int)MathF.Round(radiusTiles * T);

            DrawDisk(rx, ry, (int)(rPx * prog), new Color(224, 62, 48) * (0.28f + 0.22f * prog));
            DrawRing(rx, ry, rPx, new Color(255, 118, 86) * 0.9f);

            if (enemy.PendingMove is EnemyMoveKind.ChargeTackle or EnemyMoveKind.MirrorDash)
            {
                var tx = ox + (int)MathF.Round(enemy.TargetX * T);
                var ty = oy + (int)MathF.Round(enemy.TargetY * T);
                Fill(Math.Min(ex, tx), Math.Min(ey, ty) - 4, Math.Max(8, Math.Abs(tx - ex)), Math.Max(8, Math.Abs(ty - ey)),
                    new Color(238, 128, 54) * 0.32f);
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

        // Combat enemies (Y-sorted seamlessly with props & players)
        foreach (var enemy in combat.Enemies)
        {
            if (!enemy.IsAlive) continue;
            var captured = enemy;
            draws.Add((WorldGeometry.ActorSortY(captured.WorldY), draws.Count, () =>
                DrawCombatEnemy(captured, ox, oy, time)));
        }

        // Fair Maze Marching Band & Ally Cameos (Danny, Rocco, Uncle Lou)
        if (combat.FairMaze != null)
        {
            foreach (var band in combat.FairMaze.MarchingBands)
            {
                var captured = band;
                draws.Add((WorldGeometry.ActorSortY(captured.WorldY), draws.Count, () =>
                    DrawMarchingBand(captured, ox, oy, time)));
            }

            // Ally cameos standing in the Fair Maze
            draws.Add((WorldGeometry.ActorSortY(15.2f), draws.Count, () =>
                DrawCameoAlly(11, Direction.N, 11.4f, 15.2f, ox, oy, "ROCCO", time)));
            draws.Add((WorldGeometry.ActorSortY(11.4f), draws.Count, () =>
                DrawCameoAlly(13, Direction.N, 14.3f, 11.4f, ox, oy, "UNCLE LOU", time)));
            var dannyFollowing = state.Mode == MultiplayerMode.Solo && state.Sidekick.Recruited && state.Sidekick.Following && state.Sidekick.Zone == ZoneId.SchoolFairMaze;
            if (!dannyFollowing)
            {
                draws.Add((WorldGeometry.ActorSortY(13.2f), draws.Count, () =>
                    DrawCameoAlly(3, Direction.N, 9.2f, 13.2f, ox, oy, "DANNY", time)));
            }
        }
    }

    public void DrawWorldForegroundEffects(GameState state, ZoneId zoneId, int ox, int oy, float time)
    {
        var combat = state.Combat;
        if (combat == null || !combat.Active || combat.Zone != zoneId) return;

        // Player shields, parry rings, dodge afterimages, downed revive progress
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
                DrawRing(px, py, 20, shieldColor * 0.95f);
                // Hardcover textbook graphic
                Fill(px + 8, py - 10, 12, 16, new Color(56, 98, 158));
                Fill(px + 10, py - 8, 8, 12, new Color(255, 246, 228));
                Stroke(px + 8, py - 10, 12, 16, new Color(42, 24, 16));
            }

            if (pc.ParryFlashTimer > 0f)
            {
                DrawRing(px, py, 26, new Color(255, 232, 118));
                DrawRing(px, py, 30, new Color(255, 250, 220) * 0.7f);
            }

            if (pc.DodgeTimer > 0f)
            {
                DrawDisk(px, py + 12, 12, new Color(242, 230, 208) * 0.55f);
            }

            if (pc.Downed)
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

        // Slapstick attack slash arcs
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
            DrawRing(ax, ay, r, col * alpha);
            DrawDisk(ax, ay, (int)(r * 0.6f), col * (0.28f * alpha));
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

    /// <summary>Draws Boss HP bar, Fair Maze cameo banner, and Combat Gadget Hotbar on the 1600x960 HUD.</summary>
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
            var phaseTag = boss.Archetype == EnemyArchetype.ViperCraneBoss ? $"  [PHASE {boss.BossPhase}/3]" : "";
            var statusTag = boss.VulnerableTimer > 0f ? "  VULNERABLE!" : (boss.StunTimer > 0f ? "  STUNNED!" : "");
            _skin.HudText(boss.Name + phaseTag + statusTag, barBox.X + 18, barBox.Y + 12, 1,
                boss.VulnerableTimer > 0f ? UiSkin.Confirm : UiSkin.Ink);

            var hpText = $"{(int)MathF.Ceiling(boss.Hp)}/{(int)boss.MaxHp}";
            _skin.HudText(hpText, barBox.Right - 18 - UiSkin.TextWidth(hpText, 1), barBox.Y + 12, 1, UiSkin.WoodDark);

            var ratio = boss.Hp / Math.Max(1f, boss.MaxHp);
            var fillCol = boss.VulnerableTimer > 0f
                ? new Color(242, 184, 62)
                : new Color(204, 58, 52);
            _skin.ColorBar(barBox.X + 18, barBox.Y + 38, barBox.W - 36, 20, ratio, fillCol);
        }

        // Boss Banner or Fair Maze Ally Cameo Banner
        var banner = combat.FairMaze?.CameoBanner ?? combat.BossBannerText;
        if (!string.IsNullOrEmpty(banner))
        {
            var rect = new UiRect(430, 96, 740, 34);
            _skin.TooltipCard(rect, false);
            var clipped = UiSkin.Trim(banner, 84);
            _skin.HudText(clipped, rect.CenterX - UiSkin.TextWidth(clipped, 1) / 2, rect.Y + 9, 1, UiSkin.Ink);
        }

        // Bottom Combat Gadget Hotbar + Control Legend
        var player = state.LocalPlayer;
        var pc = combat.GetOrCreatePlayerCombat(player.PlayerId);
        var controlsPill = new UiRect(360, HudLayout.DesignHeight - 122, 880, 30);
        _skin.TooltipCard(controlsPill, false);
        const string controls = "[J/LMB] Combo  |  [K/RMB] Heavy  |  [Space] Dodge  |  [L/Q] Block/Parry  |  [F] Gadget  |  [1-5] Select";
        _skin.HudText(controls, controlsPill.CenterX - UiSkin.TextWidth(controls, 1) / 2, controlsPill.Y + 7, 1, UiSkin.Ink);

        var bar = HudLayout.Hotbar();
        _skin.Window(bar);
        for (var i = 0; i < CombatSystem.HotbarGadgets.Length; i++)
        {
            var g = CombatSystem.HotbarGadgets[i];
            var slot = HudLayout.HotbarSlotAt(bar, i);
            var sel = player.HotbarIndex == i;
            _skin.HotbarSlot(slot, $"{i + 1}", sel, slot.Contains(mouseX, mouseY));

            var tag = CombatSystem.GadgetShortTag(g);
            var cd = pc.GadgetCooldowns.TryGetValue(g, out var rem) ? rem : 0f;
            var col = g switch
            {
                GadgetKind.ChalkCloud => new Color(255, 250, 240),
                GadgetKind.WalkieDecoy => new Color(232, 184, 84),
                GadgetKind.StinkPellet => new Color(118, 206, 98),
                GadgetKind.HallPassFlash => new Color(126, 200, 227),
                GadgetKind.GingerFizz => new Color(232, 108, 92),
                _ => UiSkin.Cream
            };
            Fill(slot.X + 7, slot.Y + 8, slot.W - 14, 24, col * (cd > 0f ? 0.35f : 0.92f));
            Stroke(slot.X + 7, slot.Y + 8, slot.W - 14, 24, UiSkin.Ink);
            _skin.HudText(tag, slot.CenterX - UiSkin.TextWidth(tag, 1) / 2, slot.Y + 13, 1, UiSkin.Ink);
            if (cd > 0f)
            {
                var cdTxt = $"{cd:0.0}s";
                _skin.Fill(slot.X + 4, slot.Y + 4, slot.W - 8, slot.H - 8, Color.Black * 0.52f);
                _skin.HudText(cdTxt, slot.CenterX - UiSkin.TextWidth(cdTxt, 1) / 2, slot.Y + 20, 1, UiSkin.Cream);
            }
        }
    }

    /// <summary>Celebratory Act 1 Complete summary overlay after defeating Viper Crane and recovering Chief Vance's badge.</summary>
    public void DrawAct1Victory(GameState state, int mouseX, int mouseY)
    {
        var v = state.Act1Victory;
        if (v == null || !v.Showing) return;

        _skin.Dim(HudLayout.DesignWidth, HudLayout.DesignHeight, 0.62f);
        var win = new UiRect(240, 110, 1120, 740);
        _skin.Window(win);

        // Golden header badge banner
        var header = new UiRect(win.X + 36, win.Y + 28, win.W - 72, 86);
        _skin.ParchmentPanel(header);
        _skin.Stroke(header, new Color(214, 158, 46));
        const string title = "ACT 1 COMPLETE - MAYOR'S STAR BADGE RECOVERED!";
        _skin.HudText(title, header.CenterX - UiSkin.TextWidth(title, 2) / 2, header.Y + 16, 2, UiSkin.Confirm);
        const string sub = "Willow Creek Boarding High is safe & the Red Chalk Syndicate is busted!";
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

        // Right column: 5 Skills & Top Friendships
        var right = new UiRect(left.Right + 24, win.Y + 132, 520, 340);
        _skin.ParchmentPanel(right);
        _skin.HudText("Detective Skills & Campus Allies", right.X + 18, right.Y + 14, 2, UiSkin.Ink);
        var ry = right.Y + 52;
        foreach (var skill in SkillSystem.AllSkills)
        {
            var lv = v.SkillLevels.TryGetValue(skill, out var found) ? found : 1;
            _skin.HudText($"{SkillSystem.Label(skill)}  Lv {lv}", right.X + 18, ry, 1, UiSkin.Ink);
            _skin.ColorBar(right.X + 210, ry + 2, 286, 14, lv / 10f, new Color(96, 168, 92));
            ry += 30;
        }
        ry += 14;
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

    private void DrawCombatEnemy(CombatEnemy enemy, int ox, int oy, float time)
    {
        var rect = WorldGeometry.ActorRect(enemy.WorldX, enemy.WorldY);
        var dest = new Rectangle(ox + rect.X, oy + rect.Y, rect.W, rect.H);

        // Ground shadow
        Fill(dest.X + 6, dest.Bottom - 6, 20, 5, new Color(30, 18, 12) * 0.35f);

        // Vulnerable gold aura (Confetti Cannon!)
        if (enemy.VulnerableTimer > 0f)
        {
            DrawRing(dest.Center.X, dest.Bottom - 10, 22, new Color(255, 224, 96));
        }

        var dir = enemy.Facing switch
        {
            Direction.N => 0,
            Direction.E => 1,
            Direction.S => 2,
            Direction.W => 3,
            _ => throw new ArgumentOutOfRangeException(nameof(enemy.Facing), enemy.Facing, null)
        };
        var frame = enemy.WalkPhase > 0.01f ? 2 + ((int)enemy.WalkPhase % 4) : 0;
        var sheet = _art.Act1Characters ?? _art.Characters;
        var safeRow = Math.Clamp(enemy.SpriteRow, 0, Math.Max(0, sheet.Height / WorldGeometry.ActorHeight - 1));
        var src = new Rectangle((dir * 7 + frame) * WorldGeometry.ActorWidth, safeRow * WorldGeometry.ActorHeight, WorldGeometry.ActorWidth, WorldGeometry.ActorHeight);

        var tint = enemy.HurtFlashTimer > 0f
            ? new Color(255, 160, 140)
            : (enemy.AiState == EnemyAiState.Windup && MathF.Sin(time * 24f) > 0f
                ? new Color(255, 198, 120)
                : (enemy.SlowTimer > 0f ? new Color(180, 236, 172) : Color.White));
        _batch.Draw(sheet, dest, src, tint);

        // Overhead HP bar for non-boss enemies (bosses also get the big top bar)
        var barW = enemy.IsBoss ? 40 : 28;
        var bx = dest.Center.X - barW / 2;
        var by = dest.Y - 8;
        Fill(bx - 1, by - 1, barW + 2, 6, new Color(42, 24, 16));
        Fill(bx, by, (int)MathF.Round(barW * Math.Clamp(enemy.Hp / Math.Max(1f, enemy.MaxHp), 0f, 1f)), 4,
            enemy.IsBoss ? new Color(214, 58, 52) : new Color(232, 118, 64));

        // Orbiting stun stars
        if (enemy.StunTimer > 0f)
        {
            for (var s = 0; s < 3; s++)
            {
                var ang = time * 6f + s * 2.1f;
                var sx = dest.Center.X + (int)(MathF.Cos(ang) * 12f);
                var sy = dest.Y - 12 + (int)(MathF.Sin(ang) * 4f);
                Fill(sx - 2, sy - 2, 4, 4, new Color(255, 224, 92));
            }
        }

        // Crisp enemy tag
        var tag = enemy.IsBoss ? enemy.Name.Split(' ')[0] : "GOON";
        var tw = tag.Length * 7;
        Fill(dest.Center.X - tw / 2 - 2, dest.Bottom, tw + 4, 10, new Color(128, 32, 28) * 0.8f);
        DrawMiniText(tag, dest.Center.X - tw / 2, dest.Bottom + 1, new Color(255, 244, 196));
    }

    private void DrawMarchingBand(MarchingBandUnit band, int ox, int oy, float time)
    {
        var cx = ox + (int)MathF.Round(band.WorldX * T);
        var cy = oy + (int)MathF.Round(band.WorldY * T);
        var bob = (int)MathF.Round(MathF.Sin(time * 12f) * 2f);
        // 3 mini marching band musicians with brass horns
        for (var i = -1; i <= 1; i++)
        {
            var mx = cx + i * 14;
            var my = cy + (i % 2) * 3 + bob;
            Fill(mx - 5, my - 22, 10, 14, new Color(188, 46, 42));
            Fill(mx - 4, my - 29, 8, 7, new Color(252, 224, 190));
            Fill(mx - 5, my - 34, 10, 5, new Color(242, 198, 72));
            // Brass tuba glint
            Fill(mx + band.Dir * 5, my - 20, 6, 8, new Color(246, 212, 118));
        }
        DrawMiniText("BAND", cx - 14, cy + 2, new Color(255, 244, 196));
    }

    private void DrawCameoAlly(int row, Direction facing, float wx, float wy, int ox, int oy, string label, float time)
    {
        var rect = WorldGeometry.ActorRect(wx, wy);
        var dest = new Rectangle(ox + rect.X, oy + rect.Y, rect.W, rect.H);
        Fill(dest.X + 7, dest.Bottom - 6, 18, 5, new Color(30, 18, 12) * 0.28f);
        var sheet = _art.Act1Characters ?? _art.Characters;
        var safeRow = Math.Clamp(row, 0, Math.Max(0, sheet.Height / WorldGeometry.ActorHeight - 1));
        var frame = ((int)(time * 2f) + row) % 2;
        var src = new Rectangle(frame * WorldGeometry.ActorWidth, safeRow * WorldGeometry.ActorHeight, WorldGeometry.ActorWidth, WorldGeometry.ActorHeight);
        _batch.Draw(sheet, dest, src, Color.White);
        var lw = label.Length * 7;
        Fill(dest.Center.X - lw / 2 - 2, dest.Bottom, lw + 4, 10, new Color(46, 114, 58) * 0.85f);
        DrawMiniText(label, dest.Center.X - lw / 2, dest.Bottom + 1, new Color(255, 244, 196));
    }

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
