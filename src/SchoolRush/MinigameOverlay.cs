using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// Renders and drives interactive school-life overlays and world-space visuals:
/// - Dorm editor cursor, item preview and controls
/// - Curfew Mr. Pembrook raycasted yellow flashlight vision cone + sneak/hidden badges
/// - Morning Class / Quiz / Term Exam Study-vs-Cheat overlay
/// - After-School Clubs & Odd Jobs hub + live timing drill
/// - Tessa's School Black Market shop
/// - The wardrobe's character customizer
/// - The garden's seed crate and basket
/// </summary>
public sealed class MinigameOverlay
{
    private const int T = Constants.TileSize;

    private readonly WorldBatch _batch;
    private readonly ContentBank _art;
    private readonly UiSkin _skin;
    private readonly CustomizerScreen _customizer;
    private readonly GardenScreen _garden;
    private readonly ReportCardScreen _reportCard;

    public MinigameOverlay(WorldBatch batch, ContentBank art, UiSkin skin, CustomizerScreen customizer, GardenScreen garden)
    {
        _batch = batch;
        _art = art;
        _skin = skin;
        _customizer = customizer;
        _garden = garden;
        _reportCard = new ReportCardScreen(skin);
        Music = new MusicOverlay(skin, art);
    }

    public MusicOverlay Music { get; }

    // =========================================================================
    // World-space overlays (800x480 logical world target)
    // =========================================================================

    /// <summary>What the dorm editor would put down at the cursor, or null when the cursor is on an item instead.</summary>
    private static (ZoneProp Prop, bool Valid, string Reason)? PreviewAt(GameState state, PlayerActivitySession session)
    {
        var held = HeldItem(state, session);
        var kind = held?.Kind ?? SelectedDormSpec(session).Kind;
        var valid = DormCustomization.CanPlaceAt(state, kind, session.DormCursorX, session.DormCursorY, session.DormFacing, held?.Id, out var reason);
        if (!valid && held == null && DormCustomization.PlacementAt(state, session.DormCursorX, session.DormCursorY) != null) return null;
        var prop = DormCustomization.PropFor(state, new DormPlacement
        {
            Id = held?.Id ?? "preview",
            Kind = kind,
            TileX = session.DormCursorX,
            TileY = session.DormCursorY,
            Facing = DormCustomization.FacingAt(kind, session.DormCursorX, session.DormFacing)
        });
        return (prop, valid, reason);
    }

    private static DormPlacement? HeldItem(GameState state, PlayerActivitySession session) =>
        session.DormHeldId == null ? null : state.DormDecor.FirstOrDefault(d => d.Id == session.DormHeldId);

    public void DrawDormEditorPreview(GameState state, ZoneDefinition zone, int ox, int oy, float time, ZoneRenderer renderer)
    {
        if (zone.Id != ZoneId.DormRoom) return;
        var session = SchoolLifeSystems.GetSession(state, state.LocalPlayerId);
        if (session is not { Kind: ActivityKind.DormEditor }) return;

        var pulse = 0.28f + 0.08f * MathF.Sin(time * 6f);
        _batch.Surface = Surface.OnTop;
        if (PreviewAt(state, session) is { } preview)
        {
            var color = preview.Valid ? new Color(92, 214, 104) : new Color(224, 68, 56);
            DrawFootprint(preview.Prop, ox, oy, color, pulse);
            foreach (var part in preview.Prop.View.Parts) renderer.DrawPropPart(state, preview.Prop, part, ox, oy, time, 0.75f);
            _batch.Surface = Surface.OnTop;
            if (_art.Act1Ui != null)
            {
                _batch.Draw(_art.Act1Ui, new Rectangle(ox + session.DormCursorX * T, oy + session.DormCursorY * T, 16, 16),
                    preview.Valid ? Act1Atlas.UiDormValid : Act1Atlas.UiDormLocked, Color.White);
            }
        }
        else if (DormCustomization.PlacementAt(state, session.DormCursorX, session.DormCursorY) is { } item)
        {
            DrawFootprint(DormCustomization.PropFor(state, item), ox, oy, new Color(255, 214, 96), pulse);
        }
        Stroke(ox + session.DormCursorX * T, oy + session.DormCursorY * T, T, T, new Color(255, 246, 228));
    }

    private void DrawFootprint(ZoneProp prop, int ox, int oy, Color color, float strength)
    {
        var x = ox + prop.TileX * T;
        var y = oy + prop.TileY * T;
        Fill(x, y, prop.TileW * T, prop.TileH * T, color * strength);
        Stroke(x, y, prop.TileW * T, prop.TileH * T, color);
        Stroke(x + 1, y + 1, prop.TileW * T - 2, prop.TileH * T - 2, color);
    }

    private void FillFlashlightWedge(List<(float X, float Y)> pts, float originX, float originY, int ox, int oy, Color color)
    {
        for (var i = 1; i < pts.Count; i++)
        {
            var dx = ox + pts[i].X * T - originX;
            var dy = oy + pts[i].Y * T - 8f - originY;
            var len = MathF.Sqrt(dx * dx + dy * dy);
            if (len < 1f) continue;
            var ang = MathF.Atan2(dy, dx);
            // Thick tapered wedge slices
            _batch.Draw(_art.Pixel, new Vector2(originX, originY), null, color * 0.24f, ang, new Vector2(0f, 0.5f), new Vector2(len, 10f), SpriteEffects.None, 0f);
            _batch.Draw(_art.Pixel, new Vector2(originX, originY), null, color * 0.14f, ang, new Vector2(0f, 0.5f), new Vector2(len * 0.72f, 18f), SpriteEffects.None, 0f);
        }
    }

    public void DrawCurfewWorldExtras(GameState state, ZoneDefinition zone, int ox, int oy, float time)
    {
        var patrol = state.CurfewPatrol;
        if (patrol.Active && zone.Id == patrol.Zone)
        {
            var pts = CurfewStealth.ComputeFlashlightConePoints(patrol, zone, state, rays: 24);
            var originX = ox + patrol.WorldX * T;
            var originY = oy + patrol.WorldY * T - 8f;

            // Render translucent golden-yellow flashlight beam via dense radial strips (safe on all GL backends)
            var alertBlend = Math.Clamp(patrol.AlertLevel / 100f, 0f, 1f);
            var beamColor = Color.Lerp(new Color(255, 232, 108), new Color(255, 92, 68), alertBlend);
            _batch.Surface = Surface.InAir;
            // Dim spill shows how far the torch reaches; the bright part is where this player is actually seen
            FillFlashlightWedge(pts, originX, originY, ox, oy, beamColor * 0.30f);
            if (!patrol.IsExcused(state.LocalPlayerId))
            {
                var seenRange = CurfewStealth.EffectiveDetectionRange(state, state.LocalPlayer);
                var seen = CurfewStealth.ComputeFlashlightConePoints(patrol, zone, state, rays: 24, range: seenRange);
                FillFlashlightWedge(seen, originX, originY, ox, oy, beamColor);
                _batch.Surface = Surface.OnTop;
                for (var i = 2; i < seen.Count; i++)
                    DrawLine(ox + seen[i - 1].X * T, oy + seen[i - 1].Y * T - 8f, ox + seen[i].X * T, oy + seen[i].Y * T - 8f, beamColor * 0.80f, 2f);
                DrawLine(originX, originY, ox + seen[1].X * T, oy + seen[1].Y * T - 8f, beamColor * 0.80f, 2f);
                DrawLine(originX, originY, ox + seen[^1].X * T, oy + seen[^1].Y * T - 8f, beamColor * 0.80f, 2f);
            }

            // Bright flashlight bulb glow at Mr. Pembrook's hand
            Fill((int)originX - 5, (int)originY - 5, 10, 10, new Color(255, 248, 192) * 0.85f);

            // Alert gauge above Mr. Pembrook when spotting a student
            if (patrol.AlertLevel > 2f)
            {
                var bx = (int)originX - 18;
                var by = (int)originY - 52;
                Fill(bx, by, 36, 7, new Color(42, 24, 16));
                Fill(bx + 1, by + 1, (int)MathF.Round(34 * alertBlend), 5, alertBlend > 0.6f ? new Color(224, 62, 52) : new Color(246, 204, 72));
            }
        }

        _batch.Surface = Surface.OnTop;
        // Draw [SNEAK] / [HIDDEN] status indicator above crouching players
        foreach (var p in state.Players)
        {
            if (!p.IsConnected || p.Zone != zone.Id) continue;
            if (!p.IsSneaking && !p.IsHidden) continue;
            var px = ox + (int)MathF.Round(p.WorldX * T);
            var py = oy + (int)MathF.Round(p.WorldY * T) - 56;
            var tag = p.IsHidden ? "HIDDEN" : "SNEAK";
            var bg = p.IsHidden ? new Color(42, 118, 62) : new Color(92, 62, 152);
            var w = tag.Length * 7 + 8;
            Fill(px - w / 2, py, w, 12, new Color(42, 24, 16));
            Fill(px - w / 2 + 1, py + 1, w - 2, 10, bg);
            DrawWorldPixelText(tag, px - w / 2 + 4, py + 2, new Color(255, 246, 228));
        }
    }

    // =========================================================================
    // Screen-space modal overlays (1600x960 HUD canvas)
    // =========================================================================

    /// <summary>Whether the open window uses the keys being pressed, so the pause menu must leave them alone.</summary>
    public bool Claims(GameState state, KeyboardState keys)
    {
        var kind = SchoolLifeSystems.GetSession(state, state.LocalPlayerId)?.Kind ?? ActivityKind.None;
        return kind switch
        {
            ActivityKind.DormEditor => keys.IsKeyDown(Keys.Escape) || DormKeys.Any(k => keys.IsKeyDown(k.Key)),
            ActivityKind.ClubHub or ActivityKind.BlackMarket or ActivityKind.ReportCard => keys.IsKeyDown(Keys.Escape),
            ActivityKind.Customizer or ActivityKind.SeedCrate or ActivityKind.Basket => true,
            // The song book uses letters that open other things elsewhere.
            ActivityKind.SongPicker => true,
            ActivityKind.Rhythm => MusicOverlay.Claims(state, keys),
            ActivityKind.None or ActivityKind.Exam or ActivityKind.ClubDrill => false,
            _ => throw new ArgumentOutOfRangeException(nameof(state), kind, null)
        };
    }

    public bool UpdateOverlay(
        GameState state,
        KeyboardState keys,
        KeyboardState prevKeys,
        MouseState mouse,
        MouseState prevMouse,
        List<SimSoundEvent> events)
    {
        var pid = state.LocalPlayerId;
        var session = SchoolLifeSystems.GetSession(state, pid);
        if (session == null || session.Kind == ActivityKind.None) return false;

        var clicked = mouse.LeftButton == ButtonState.Pressed && prevMouse.LeftButton == ButtonState.Released;
        var mp = mouse.Position;

        if (session.Kind is not (ActivityKind.Customizer or ActivityKind.SeedCrate or ActivityKind.Basket or ActivityKind.ReportCard or ActivityKind.SongPicker or ActivityKind.Rhythm) && Pressed(keys, prevKeys, Keys.Escape))
        {
            if (session.Kind == ActivityKind.DormEditor) CancelDormEditor(state, pid, session, events);
            else SchoolLifeSystems.CloseSession(state, pid);
            events.Add(SimSoundEvent.DialogueAdvance);
            return true;
        }

        switch (session.Kind)
        {
            case ActivityKind.Exam:
                UpdateExam(state, pid, session, keys, prevKeys, clicked, mp, events);
                return true;
            case ActivityKind.ClubHub:
                UpdateClubHub(state, pid, session, keys, prevKeys, clicked, mp, events);
                return true;
            case ActivityKind.ClubDrill:
                UpdateClubDrill(state, pid, session, keys, prevKeys, clicked, mp, events);
                return true;
            case ActivityKind.BlackMarket:
                UpdateBlackMarket(state, pid, session, keys, prevKeys, clicked, mp, events);
                return true;
            case ActivityKind.DormEditor:
                UpdateDormEditor(state, pid, session, keys, prevKeys, clicked, mp, events);
                return true;
            case ActivityKind.Customizer:
                UpdateCustomizer(state, pid, session, keys, prevKeys, clicked, mp, events);
                return true;
            case ActivityKind.ReportCard:
                if (_reportCard.Update(keys, prevKeys, clicked, mp))
                {
                    Request(state, pid, new NetMessage { Type = NetMessage.GradesType, Grades = new GradesRequest { Open = false } }, events);
                    events.Add(SimSoundEvent.DialogueAdvance);
                }
                return true;
            case ActivityKind.SeedCrate:
            case ActivityKind.Basket:
                _garden.Update(state, session, keys, prevKeys, clicked, mp, message => Request(state, pid, message, events));
                return true;
            case ActivityKind.SongPicker:
                if (Music.UpdateBook(state, session.Songs!, keys, prevKeys, clicked, mp,
                        music => Request(state, pid, new NetMessage { Type = NetMessage.MusicType, PlayerId = pid, Music = music }, events),
                        campus => Request(state, pid, new NetMessage { Type = NetMessage.CampusType, PlayerId = pid, Campus = campus }, events)))
                    events.Add(SimSoundEvent.DialogueAdvance);
                return true;
            case ActivityKind.Rhythm:
            case ActivityKind.None:
                return false;
            default:
                throw new ArgumentOutOfRangeException(nameof(session.Kind), session.Kind, null);
        }
    }

    public void DrawOverlay(GameState state, int mouseX, int mouseY, float time)
    {
        var session = SchoolLifeSystems.GetSession(state, state.LocalPlayerId);
        if (session == null || session.Kind == ActivityKind.None) return;

        switch (session.Kind)
        {
            case ActivityKind.Exam:
                DrawExam(state, session, mouseX, mouseY, time);
                break;
            case ActivityKind.ClubHub:
                DrawClubHub(state, session, mouseX, mouseY);
                break;
            case ActivityKind.ClubDrill:
                DrawClubDrill(state, session, mouseX, mouseY);
                break;
            case ActivityKind.BlackMarket:
                DrawBlackMarket(state, session, mouseX, mouseY);
                break;
            case ActivityKind.DormEditor:
                DrawDormEditorHud(state, session, mouseX, mouseY);
                break;
            case ActivityKind.Customizer:
                if (session.Customizer is { } draft) _customizer.Draw(draft, mouseX, mouseY, time, asForm: state.Scene != null);
                break;
            case ActivityKind.ReportCard:
                _reportCard.Draw(state, session.Report, mouseX, mouseY, time);
                break;
            case ActivityKind.SeedCrate:
            case ActivityKind.Basket:
                _garden.Draw(state, session, mouseX, mouseY);
                break;
            case ActivityKind.SongPicker:
                Music.DrawBook(state, session.Songs!, mouseX, mouseY, time);
                break;
            case ActivityKind.Rhythm:
                Music.DrawRhythm(state, mouseX, mouseY, time);
                break;
            case ActivityKind.None:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(session.Kind), session.Kind, null);
        }
    }

    // -------------------------------------------------------------------------
    // Exam / Study-vs-Cheat Overlay
    // -------------------------------------------------------------------------

    private void UpdateExam(GameState state, int pid, PlayerActivitySession session, KeyboardState keys, KeyboardState prevKeys, bool clicked, Point mp, List<SimSoundEvent> events)
    {
        var exam = session.Exam;
        if (exam == null) { SchoolLifeSystems.CloseSession(state, pid); return; }

        if (exam.Completed)
        {
            if (Pressed(keys, prevKeys, Keys.Space) || Pressed(keys, prevKeys, Keys.Enter) || (clicked && Hit(mp, 680, 720, 240, 44)))
            {
                SchoolLifeSystems.CloseSession(state, pid);
                events.Add(SimSoundEvent.DialogueAdvance);
            }
            return;
        }

        if (Pressed(keys, prevKeys, Keys.D1)) { SchoolLifeSystems.SubmitLegitimateAnswer(state, pid, 0, events); return; }
        if (Pressed(keys, prevKeys, Keys.D2)) { SchoolLifeSystems.SubmitLegitimateAnswer(state, pid, 1, events); return; }
        if (Pressed(keys, prevKeys, Keys.D3)) { SchoolLifeSystems.SubmitLegitimateAnswer(state, pid, 2, events); return; }
        if (Pressed(keys, prevKeys, Keys.Q)) { SchoolLifeSystems.AttemptCheat(state, pid, CheatMethod.CribSheetPeek, events); return; }
        if (Pressed(keys, prevKeys, Keys.W)) { SchoolLifeSystems.AttemptCheat(state, pid, CheatMethod.PassTheNote, events, exam.PassNoteTargetDir); return; }
        if (Pressed(keys, prevKeys, Keys.D)) { SchoolLifeSystems.AttemptCheat(state, pid, CheatMethod.PartnerDistraction, events); return; }

        if (!clicked) return;
        for (var i = 0; i < 3; i++)
        {
            var r = ExamChoiceRect(i);
            if (r.Contains(mp.X, mp.Y)) { SchoolLifeSystems.SubmitLegitimateAnswer(state, pid, i, events); return; }
        }
        if (ExamCribBtn().Contains(mp.X, mp.Y)) { SchoolLifeSystems.AttemptCheat(state, pid, CheatMethod.CribSheetPeek, events); return; }
        if (ExamNoteBtn().Contains(mp.X, mp.Y)) { SchoolLifeSystems.AttemptCheat(state, pid, CheatMethod.PassTheNote, events, exam.PassNoteTargetDir); return; }
        if (ExamDistractBtn().Contains(mp.X, mp.Y)) { SchoolLifeSystems.AttemptCheat(state, pid, CheatMethod.PartnerDistraction, events); return; }
    }

    private void DrawExam(GameState state, PlayerActivitySession session, int mx, int my, float time)
    {
        var exam = session.Exam;
        if (exam == null) return;

        _skin.Dim(0.56f);
        var win = new UiRect(240, 140, 1120, 680);
        _skin.Window(win);

        var kindLabel = exam.Kind switch
        {
            ExamKind.MorningClass => "Homeroom 2B - Morning Class Drill",
            ExamKind.WeeklyQuiz => "Homeroom 2B - Friday Weekly Quiz",
            ExamKind.TermExam => "Homeroom 2B - Willow Creek Term Exam",
            _ => throw new ArgumentOutOfRangeException(nameof(exam.Kind), exam.Kind, null)
        };
        _skin.HudText(kindLabel, win.X + 28, win.Y + 24, 2, UiSkin.Ink);
        _skin.HudText($"Knowledge: {state.SchoolLife.Knowledge}/100  |  Academics Lv {SkillSystem.GetLevel(state, SkillId.Academics)}  |  Suspicion {(int)state.Suspicion}%", win.X + 28, win.Y + 54, 1, UiSkin.WoodDark);

        // Ms. Mercer gaze indicator card (top-right inside modal)
        var gazeCard = new UiRect(win.Right - 360, win.Y + 22, 332, 66);
        _skin.ParchmentPanel(gazeCard);
        _skin.Portrait(3, gazeCard.X + 8, gazeCard.Y + 4, 28, 56);
        var away = exam.MercerLookingAway;
        _skin.HudText("Ms. Mercer:", gazeCard.X + 44, gazeCard.Y + 10, 1, UiSkin.WoodDark);
        _skin.HudText(
            exam.DistractionTimer > 0f ? $"DISTRACTED ({exam.DistractionTimer:0.0}s)!" : (away ? "FACING CHALKBOARD (SAFE)" : "WATCHING CLASS!"),
            gazeCard.X + 44, gazeCard.Y + 32, 1,
            away ? UiSkin.Confirm : UiSkin.AlertRed);

        if (exam.Completed)
        {
            var res = new UiRect(win.X + 120, win.Y + 160, win.W - 240, 320);
            _skin.ParchmentPanel(res);
            _skin.HudText($"Final Grade: {exam.FinalGrade}   ({exam.CorrectCount}/3 Correct)", res.X + 32, res.Y + 36, 2, UiSkin.Ink);
            _skin.Wrapped(exam.Feedback, res.X + 32, res.Y + 90, 1, UiSkin.Ink, 74);
            _skin.HudText($"Cheats succeeded: {exam.CheatsSucceeded}   |   Caught by red pen: {exam.CheatsCaught}", res.X + 32, res.Y + 170, 1, UiSkin.WoodDark);
            _skin.HudText("Remember: Willow Creek is 100% player-paced - you can study or retake anytime!", res.X + 32, res.Y + 210, 1, UiSkin.Confirm);
            var doneBtn = new UiRect(680, 720, 240, 44);
            _skin.Button(doneBtn, "Back to Class", true, doneBtn.Contains(mx, my), false);
            return;
        }

        var q = exam.CurrentQuestion;
        if (q == null) return;

        // Left panel: Legitimate Study / Answer sheet
        var left = new UiRect(win.X + 28, win.Y + 104, 620, 470);
        _skin.ParchmentPanel(left);
        _skin.HudText($"Question {exam.QuestionIndex + 1} of {exam.Questions.Count}   (Score: {exam.CorrectCount})", left.X + 18, left.Y + 14, 1, UiSkin.WoodDark);
        _skin.Wrapped(q.Prompt, left.X + 18, left.Y + 42, 2, UiSkin.Ink, 34);

        if (SchoolLifeSystems.HasStudyHint(state))
        {
            var hintBox = new UiRect(left.X + 18, left.Y + 126, left.W - 36, 54);
            _skin.TooltipCard(hintBox, true);
            _skin.HudText("Study Hint Unlocked:", hintBox.X + 12, hintBox.Y + 8, 1, UiSkin.Confirm);
            _skin.HudText(q.StudyHint, hintBox.X + 12, hintBox.Y + 26, 1, UiSkin.Ink);
        }
        else
        {
            _skin.HudText("Tip: Study at your Dorm Desk to unlock Study Hints on every question!", left.X + 18, left.Y + 142, 1, UiSkin.WoodDark);
        }

        for (var i = 0; i < q.Choices.Length; i++)
        {
            var btn = ExamChoiceRect(i);
            _skin.Button(btn, $"[{i + 1}] {q.Choices[i]}", true, btn.Contains(mx, my), false);
        }

        // Right panel: Comedic Cheat Minigames!
        var right = new UiRect(left.Right + 20, win.Y + 104, win.Right - left.Right - 48, 470);
        _skin.ParchmentPanel(right);
        _skin.HudText("High-Risk Comedic Cheats", right.X + 16, right.Y + 14, 2, UiSkin.AlertRed);
        _skin.Wrapped("Saves study time, but getting caught spikes Suspicion!", right.X + 16, right.Y + 44, 1, UiSkin.WoodDark, 44);

        // 1. Crib Sheet Peek meter
        _skin.HudText("1) Crib Sheet Peek (hit gold while Mercer turns!)", right.X + 16, right.Y + 84, 1, UiSkin.Ink);
        var bar = new UiRect(right.X + 16, right.Y + 108, right.W - 32, 26);
        _skin.Fill(bar, UiSkin.WoodDark);
        var dannyBoost = SchoolLifeSystems.HasFriendshipPerk(state, NpcId.Danny);
        var sMin = dannyBoost ? 0.25f : 0.32f;
        var sMax = dannyBoost ? 0.75f : 0.68f;
        _skin.Fill(bar.X + (int)(bar.W * sMin), bar.Y + 2, (int)(bar.W * (sMax - sMin)), bar.H - 4, new Color(232, 184, 68));
        var curX = bar.X + (int)(bar.W * exam.PeekMeterPos) - 4;
        _skin.Fill(curX, bar.Y - 3, 8, bar.H + 6, away ? new Color(96, 224, 112) : UiSkin.AlertRed);
        var cribBtn = ExamCribBtn();
        _skin.Button(cribBtn, "[Q] Crib Sheet Peek", false, cribBtn.Contains(mx, my), false);

        // 2. Pass the Note
        var hasPartner = SchoolLifeSystems.HasPartnerAvailableForExam(state, state.LocalPlayerId, SchoolLifeSystems.HasItem(state, "walkie_talkie"));
        _skin.HudText($"2) Pass the Note  (Target Dir: {exam.PassNoteTargetDir} | Partner: {(hasPartner ? "READY" : "NONE")})", right.X + 16, right.Y + 216, 1, UiSkin.Ink);
        var noteBtn = ExamNoteBtn();
        _skin.Button(noteBtn, $"[W] Pass Note ({exam.PassNoteTargetDir})", hasPartner, noteBtn.Contains(mx, my), false);

        // 3. Partner Distraction
        var partnerLbl = state.Mode != MultiplayerMode.Solo ? "Co-op Partner" : "Danny";
        _skin.HudText($"3) {partnerLbl} Distraction (locks Mercer away 5s)", right.X + 16, right.Y + 324, 1, UiSkin.Ink);
        var distBtn = ExamDistractBtn();
        _skin.Button(distBtn, $"[D] {partnerLbl} Distract", hasPartner, distBtn.Contains(mx, my), false);

        // Bottom feedback strip
        var fb = new UiRect(win.X + 28, win.Bottom - 84, win.W - 56, 56);
        _skin.TooltipCard(fb, false);
        _skin.HudText(UiSkin.Trim(exam.Feedback, 110), fb.X + 16, fb.Y + 18, 1, UiSkin.Ink);
    }

    private static UiRect ExamChoiceRect(int idx) => new(288, 446 + idx * 62, 580, 48);
    private static UiRect ExamCribBtn() => new(924, 386, 392, 44);
    private static UiRect ExamNoteBtn() => new(924, 486, 392, 44);
    private static UiRect ExamDistractBtn() => new(924, 594, 392, 44);

    // -------------------------------------------------------------------------
    // After-School Clubs & Odd Jobs Hub + Drill
    // -------------------------------------------------------------------------

    private void UpdateClubHub(GameState state, int pid, PlayerActivitySession session, KeyboardState keys, KeyboardState prevKeys, bool clicked, Point mp, List<SimSoundEvent> events)
    {
        if (Pressed(keys, prevKeys, Keys.D1)) { SchoolLifeSystems.StartClubDrill(state, pid, ClubKind.Music); return; }
        if (Pressed(keys, prevKeys, Keys.D2)) { SchoolLifeSystems.StartClubDrill(state, pid, ClubKind.MartialArts); return; }
        if (Pressed(keys, prevKeys, Keys.D3)) { SchoolLifeSystems.StartClubDrill(state, pid, ClubKind.Photography); return; }
        if (Pressed(keys, prevKeys, Keys.D4)) { SchoolLifeSystems.StartClubDrill(state, pid, ClubKind.ArcadeCooking); return; }
        if (Pressed(keys, prevKeys, Keys.D5)) { SchoolLifeSystems.DoOddJob(state, pid, OddJobKind.LibraryShelving, out _, events); return; }
        if (Pressed(keys, prevKeys, Keys.D6)) { SchoolLifeSystems.DoOddJob(state, pid, OddJobKind.CourtyardFlyers, out _, events); return; }
        if (Pressed(keys, prevKeys, Keys.D7)) { SchoolLifeSystems.DoOddJob(state, pid, OddJobKind.JanitorAssist, out _, events); return; }

        if (!clicked) return;
        ClubKind[] clubs = [ClubKind.Music, ClubKind.MartialArts, ClubKind.Photography, ClubKind.ArcadeCooking];
        for (var i = 0; i < clubs.Length; i++)
        {
            if (ClubCardBtn(i).Contains(mp.X, mp.Y)) { SchoolLifeSystems.StartClubDrill(state, pid, clubs[i]); return; }
        }
        OddJobKind[] jobs = [OddJobKind.LibraryShelving, OddJobKind.CourtyardFlyers, OddJobKind.JanitorAssist];
        for (var i = 0; i < jobs.Length; i++)
        {
            if (JobCardBtn(i).Contains(mp.X, mp.Y)) { SchoolLifeSystems.DoOddJob(state, pid, jobs[i], out _, events); return; }
        }
        if (new UiRect(1180, 742, 160, 40).Contains(mp.X, mp.Y))
        {
            SchoolLifeSystems.CloseSession(state, pid);
        }
    }

    private void DrawClubHub(GameState state, PlayerActivitySession session, int mx, int my)
    {
        _skin.Dim(0.56f);
        var win = new UiRect(240, 140, 1120, 666);
        _skin.Window(win);
        _skin.HudText("Willow Creek After-School Clubs & Campus Odd Jobs", win.X + 28, win.Y + 24, 2, UiSkin.Ink);
        _skin.HudText($"Money: ${state.Money}  |  Stamina: {(int)state.LocalPlayer.Stamina}/{(int)state.LocalPlayer.MaxStamina}  |  Clubs joined: {state.ClubsJoined.Count}/4", win.X + 28, win.Y + 56, 1, UiSkin.WoodDark);

        // Left: 4 After-School Clubs
        var left = new UiRect(win.X + 28, win.Y + 86, 560, 496);
        _skin.ParchmentPanel(left);
        _skin.HudText("Playable After-School Clubs", left.X + 16, left.Y + 12, 2, UiSkin.Ink);

        (string Name, string Leader, string Reward)[] clubInfo =
        [
            ("[1] Music Club", "Leader: Nadia Al-Mansoor", "+28 Charm XP, +Nadia Hearts, School Fair Stage Perk"),
            ("[2] Sports / Martial Arts", "Leader: Rocco Kowalski", "+30 Combat XP, +5 Max HP & Stamina, +Rocco Hearts"),
            ("[3] Photography / Art", "Leader: Danny Okafor", "+28 Investigation XP, Clue Lens Perk, +Danny Hearts"),
            ("[4] Arcade & Cooking", "Courtyard & Dorm Hobby", "+$35 Cash, +1 Cafeteria Bento, +20 Stealth XP")
        ];
        for (var i = 0; i < clubInfo.Length; i++)
        {
            var card = new UiRect(left.X + 14, left.Y + 52 + i * 108, left.W - 28, 96);
            _skin.TooltipCard(card, false);
            _skin.HudText(clubInfo[i].Name, card.X + 12, card.Y + 10, 2, UiSkin.Ink);
            _skin.HudText(clubInfo[i].Leader, card.X + 12, card.Y + 36, 1, UiSkin.WoodDark);
            _skin.HudText(clubInfo[i].Reward, card.X + 12, card.Y + 64, 1, UiSkin.Confirm);
            var btn = ClubCardBtn(i);
            _skin.Button(btn, "Start", true, btn.Contains(mx, my), false);
        }

        // Right: 3 Odd Jobs
        var right = new UiRect(left.Right + 20, win.Y + 86, win.Right - left.Right - 48, 496);
        _skin.ParchmentPanel(right);
        _skin.HudText("Campus Odd Jobs (Pocket Money)", right.X + 16, right.Y + 12, 2, UiSkin.Ink);

        (string Name, string Cost, string Pay)[] jobInfo =
        [
            ("[5] Library Shelving", "Cost: 12 Stamina (Hallway)", "+$30 Cash  |  +14 Academics XP"),
            ("[6] Courtyard Flyer Run", "Cost: 14 Stamina (Courtyard)", "+$35 Cash  |  +14 Charm XP  |  +Nadia Hearts"),
            ("[7] Janitor Assist (Lou)", "Cost: 15 Stamina (Uncle Lou)", "+$40 Cash  |  +12 Stealth  |  -5 Suspicion")
        ];
        for (var i = 0; i < jobInfo.Length; i++)
        {
            var card = new UiRect(right.X + 14, right.Y + 56 + i * 124, right.W - 28, 108);
            _skin.TooltipCard(card, false);
            _skin.HudText(jobInfo[i].Name, card.X + 12, card.Y + 10, 2, UiSkin.Ink);
            _skin.HudText(jobInfo[i].Cost, card.X + 12, card.Y + 38, 1, UiSkin.WoodDark);
            _skin.HudText(jobInfo[i].Pay, card.X + 12, card.Y + 70, 1, UiSkin.Confirm);
            var btn = JobCardBtn(i);
            _skin.Button(btn, "Work", false, btn.Contains(mx, my), false);
        }

        var closeBtn = new UiRect(1180, 742, 160, 40);
        _skin.Button(closeBtn, "Close", false, closeBtn.Contains(mx, my), false);
        _skin.HudText("Press 1-4 for Clubs, 5-7 for Odd Jobs, or Esc to close", win.X + 28, win.Bottom - 46, 1, UiSkin.Ink);
    }

    private static UiRect ClubCardBtn(int i) => new(710, 290 + i * 108, 104, 36);
    private static UiRect JobCardBtn(int i) => new(1210, 294 + i * 124, 104, 36);

    private void UpdateClubDrill(GameState state, int pid, PlayerActivitySession session, KeyboardState keys, KeyboardState prevKeys, bool clicked, Point mp, List<SimSoundEvent> events)
    {
        var drill = session.ClubDrill;
        if (drill == null) { SchoolLifeSystems.CloseSession(state, pid); return; }

        if (drill.Completed)
        {
            if (Pressed(keys, prevKeys, Keys.Space) || Pressed(keys, prevKeys, Keys.Enter) || clicked)
            {
                SchoolLifeSystems.CloseSession(state, pid);
            }
            return;
        }

        if (Pressed(keys, prevKeys, Keys.Space) || Pressed(keys, prevKeys, Keys.Enter) || clicked)
        {
            SchoolLifeSystems.TapClubDrill(state, pid, events);
        }
    }

    private void DrawClubDrill(GameState state, PlayerActivitySession session, int mx, int my)
    {
        var drill = session.ClubDrill;
        if (drill == null) return;

        _skin.Dim(0.56f);
        var win = new UiRect(420, 250, 760, 420);
        _skin.Window(win);
        _skin.HudText($"Club Session: {drill.Club}  (Round {Math.Min(3, drill.StepIndex + 1)}/3 | Hits {drill.Hits})", win.X + 28, win.Y + 28, 2, UiSkin.Ink);
        _skin.Wrapped(drill.Feedback, win.X + 28, win.Y + 74, 1, UiSkin.WoodDark, 78);

        var bar = new UiRect(win.X + 60, win.Y + 170, win.W - 120, 46);
        _skin.Fill(bar, UiSkin.WoodDark);
        var zX = bar.X + (int)(bar.W * drill.TargetMin);
        var zW = (int)(bar.W * (drill.TargetMax - drill.TargetMin));
        _skin.Fill(zX, bar.Y + 4, zW, bar.H - 8, new Color(232, 184, 68));
        var cx = bar.X + (int)(bar.W * drill.CursorPos) - 6;
        _skin.Fill(cx, bar.Y - 6, 12, bar.H + 12, new Color(96, 224, 112));

        var btn = new UiRect(win.CenterX - 130, win.Bottom - 86, 260, 46);
        _skin.Button(btn, drill.Completed ? "Finish Session" : "[Space] Hit Beat!", true, btn.Contains(mx, my), false);
    }

    // -------------------------------------------------------------------------
    // Tessa's School Black Market Overlay
    // -------------------------------------------------------------------------

    private void UpdateBlackMarket(GameState state, int pid, PlayerActivitySession session, KeyboardState keys, KeyboardState prevKeys, bool clicked, Point mp, List<SimSoundEvent> events)
    {
        if (Pressed(keys, prevKeys, Keys.D1)) { session.ShopCategory = BlackMarketCategory.DormUpgrades; session.SelectedIndex = 0; return; }
        if (Pressed(keys, prevKeys, Keys.D2)) { session.ShopCategory = BlackMarketCategory.SnacksAndGifts; session.SelectedIndex = 0; return; }
        if (Pressed(keys, prevKeys, Keys.D3)) { session.ShopCategory = BlackMarketCategory.SpyGadgets; session.SelectedIndex = 0; return; }

        var items = SchoolLifeSystems.BlackMarketCatalog.Where(i => i.Category == session.ShopCategory).ToList();
        if (Pressed(keys, prevKeys, Keys.Up) || Pressed(keys, prevKeys, Keys.W))
            session.SelectedIndex = (session.SelectedIndex + items.Count - 1) % Math.Max(1, items.Count);
        if (Pressed(keys, prevKeys, Keys.Down) || Pressed(keys, prevKeys, Keys.S))
            session.SelectedIndex = (session.SelectedIndex + 1) % Math.Max(1, items.Count);
        if (Pressed(keys, prevKeys, Keys.Space) || Pressed(keys, prevKeys, Keys.Enter))
        {
            if (session.SelectedIndex >= 0 && session.SelectedIndex < items.Count)
                SchoolLifeSystems.TryBuyBlackMarketItem(state, pid, items[session.SelectedIndex].ItemId, out _, events);
            return;
        }

        if (!clicked) return;
        BlackMarketCategory[] cats = [BlackMarketCategory.DormUpgrades, BlackMarketCategory.SnacksAndGifts, BlackMarketCategory.SpyGadgets];
        for (var i = 0; i < cats.Length; i++)
        {
            if (ShopCatBtn(i).Contains(mp.X, mp.Y)) { session.ShopCategory = cats[i]; session.SelectedIndex = 0; return; }
        }
        for (var i = 0; i < items.Count; i++)
        {
            if (ShopBuyBtn(i).Contains(mp.X, mp.Y))
            {
                SchoolLifeSystems.TryBuyBlackMarketItem(state, pid, items[i].ItemId, out _, events);
                return;
            }
        }
        if (new UiRect(1180, 742, 160, 40).Contains(mp.X, mp.Y))
        {
            SchoolLifeSystems.CloseSession(state, pid);
        }
    }

    private void DrawBlackMarket(GameState state, PlayerActivitySession session, int mx, int my)
    {
        _skin.Dim(0.56f);
        var win = new UiRect(240, 130, 1120, 676);
        _skin.Window(win);

        _skin.Portrait(7, win.X + 26, win.Y + 18, 38, 76);
        _skin.HudText("Tessa 'Pocket' Nguyen - School Black Market", win.X + 76, win.Y + 22, 2, UiSkin.Ink);
        var disc = SchoolLifeSystems.GetTotalDiscountPercent(state);
        _skin.HudText($"Funds: ${state.Money}   |   Active Discount: {disc}% OFF (Charm + Tessa Hearts)   |   Contraband: {(DormCustomization.HasUnhiddenContraband(state) ? "EXPOSED!" : "Safe")}", win.X + 76, win.Y + 56, 1, UiSkin.WoodDark);

        string[] catLabels = ["[1] Dorm Upgrades", "[2] Snacks & Gifts", "[3] Spy Gadgets"];
        BlackMarketCategory[] cats = [BlackMarketCategory.DormUpgrades, BlackMarketCategory.SnacksAndGifts, BlackMarketCategory.SpyGadgets];
        for (var i = 0; i < cats.Length; i++)
        {
            var r = ShopCatBtn(i);
            _skin.Button(r, catLabels[i], session.ShopCategory == cats[i], r.Contains(mx, my), false);
        }

        var items = SchoolLifeSystems.BlackMarketCatalog.Where(i => i.Category == session.ShopCategory).ToList();
        var listBox = new UiRect(win.X + 28, win.Y + 152, win.W - 56, 444);
        _skin.ParchmentPanel(listBox);

        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var row = new UiRect(listBox.X + 14, listBox.Y + 12 + i * 70, listBox.W - 28, 62);
            _skin.TooltipCard(row, session.SelectedIndex == i);
            var price = SchoolLifeSystems.GetEffectivePrice(state, item);
            var owned = state.Inventory.FirstOrDefault(s => s.ItemId == item.ItemId)?.Quantity ?? 0;

            _skin.HudText(SchoolLifeSystems.LabelOf(state, item), row.X + 14, row.Y + 8, 2, UiSkin.Ink);
            if (item.IsContraband)
            {
                _skin.HudText("[CONTRABAND]", row.X + 360, row.Y + 12, 1, UiSkin.AlertRed);
            }
            if (owned > 0)
            {
                _skin.HudText($"Owned: x{owned}", row.X + 510, row.Y + 12, 1, UiSkin.Confirm);
            }
            _skin.HudText(item.Description, row.X + 14, row.Y + 36, 1, UiSkin.WoodDark);

            var buyBtn = ShopBuyBtn(i);
            var soldOut = item.ItemId == "desk_upgrade" && state.Dorm.StudyDeskTier >= DormCustomization.TopTier || item.ItemId == "bag_upgrade" && state.Dorm.PunchingBagTier >= DormCustomization.TopTier;
            _skin.Button(buyBtn, soldOut ? "In 204" : $"Buy ${price}", !soldOut && state.Money >= price, buyBtn.Contains(mx, my), false);
        }

        var closeBtn = new UiRect(1180, 742, 160, 40);
        _skin.Button(closeBtn, "Close", false, closeBtn.Contains(mx, my), false);
        _skin.HudText("Space / Click Buy  |  1-3 Switch Shelf  |  Gadgets auto-stock your Combat Hotbar!  |  Esc Close", win.X + 28, win.Bottom - 46, 1, UiSkin.Ink);
    }

    private static UiRect ShopCatBtn(int i) => new(268 + i * 316, 232, 300, 40);
    private static UiRect ShopBuyBtn(int i) => new(1152, 304 + i * 70, 152, 42);

    // -------------------------------------------------------------------------
    // Dorm Room Editor Docked Bar
    // -------------------------------------------------------------------------

    /// <summary>Set for a co-op guest. Editor steps then go to the host instead of changing this copy of the room.</summary>
    public Action<DormRequest>? SendDormRequest { get; set; }

    /// <summary>Set in a guest's game, where the host decides who is at a wardrobe and what they wear.</summary>
    public Action<AppearanceRequest>? SendAppearanceRequest { get; set; }

    public void RequestAppearance(GameState state, int pid, AppearanceRequest request, List<SimSoundEvent> events)
    {
        if (SendAppearanceRequest == null) CharacterCustomization.Apply(state, pid, request, events);
        else SendAppearanceRequest(request);
    }

    /// <summary>Set in a guest's game, where the host decides what happens in the garden, the Music Room and the campus.</summary>
    public Action<NetMessage>? SendToHost { get; set; }

    /// <summary>Asks for something in the garden, the Music Room or the campus, wherever that is decided.</summary>
    public void Request(GameState state, int pid, NetMessage message, List<SimSoundEvent> events)
    {
        message.PlayerId = pid;
        if (SendToHost == null) CozyLife.Apply(state, pid, message, events);
        else SendToHost(message);
    }

    private void UpdateCustomizer(GameState state, int pid, PlayerActivitySession session, KeyboardState keys, KeyboardState prevKeys, bool clicked, Point mp, List<SimSoundEvent> events)
    {
        if (session.Customizer is not { } draft) { SchoolLifeSystems.CloseSession(state, pid); return; }
        if (_customizer.Update(draft, keys, prevKeys, clicked, mp, events) is { } action)
            RequestAppearance(state, pid, new AppearanceRequest { Action = action, Look = draft.Look, Alias = draft.Alias }, events);
    }

    public void RequestDorm(GameState state, int pid, DormRequest request, List<SimSoundEvent> events)
    {
        if (SendDormRequest == null)
        {
            DormCustomization.Apply(state, pid, request, events);
            return;
        }
        SendDormRequest(request);
        events.Add(SimSoundEvent.Interact);
    }

    private void CancelDormEditor(GameState state, int pid, PlayerActivitySession session, List<SimSoundEvent> events)
    {
        if (session.DormHeldId != null) session.DormHeldId = null;
        else RequestDorm(state, pid, new DormRequest { Action = DormAction.CloseEditor }, events);
    }

    private void UpdateDormEditor(GameState state, int pid, PlayerActivitySession session, KeyboardState keys, KeyboardState prevKeys, bool clicked, Point mp, List<SimSoundEvent> events)
    {
        if (Pressed(keys, prevKeys, Keys.W) || Pressed(keys, prevKeys, Keys.Up)) session.DormCursorY = Math.Max(1, session.DormCursorY - 1);
        if (Pressed(keys, prevKeys, Keys.S) || Pressed(keys, prevKeys, Keys.Down)) session.DormCursorY = Math.Min(10, session.DormCursorY + 1);
        if (Pressed(keys, prevKeys, Keys.A) || Pressed(keys, prevKeys, Keys.Left)) session.DormCursorX = Math.Max(0, session.DormCursorX - 1);
        if (Pressed(keys, prevKeys, Keys.D) || Pressed(keys, prevKeys, Keys.Right)) session.DormCursorX = Math.Min(15, session.DormCursorX + 1);
        if (session.DormHeldId != null && HeldItem(state, session) == null) session.DormHeldId = null;

        var button = clicked ? DormButtons.Where(b => b.Rect.Contains(mp.X, mp.Y)).Select(b => (DormButton?)b.Id).FirstOrDefault() : null;
        foreach (var (key, id) in DormKeys)
        {
            if (Pressed(keys, prevKeys, key)) button = id;
        }
        if (button is not { } chosen) return;

        var held = HeldItem(state, session);
        var under = DormCustomization.PlacementAt(state, session.DormCursorX, session.DormCursorY);
        switch (chosen)
        {
            case DormButton.Next:
                if (held == null) session.SelectedIndex = (session.SelectedIndex + 1) % DormCustomization.PlaceableSpecs.Count;
                break;
            case DormButton.Place:
                PutDown(state, pid, session, held, events);
                break;
            case DormButton.PickUp:
                if (held != null)
                {
                    PutDown(state, pid, session, held, events);
                }
                else if (under != null)
                {
                    session.DormHeldId = under.Id;
                    session.DormFacing = under.Facing;
                    session.DormCursorX = under.TileX;
                    session.DormCursorY = under.TileY;
                    events.Add(SimSoundEvent.Interact);
                }
                break;
            case DormButton.Turn:
                if (held == null && under != null)
                {
                    RequestDorm(state, pid, new DormRequest { Action = DormAction.Turn, PlacementId = under.Id }, events);
                }
                else
                {
                    var definition = PropCatalog.Get(held?.Kind ?? SelectedDormSpec(session).Kind);
                    session.DormFacing = definition.NextFacing(definition.Has(session.DormFacing) ? session.DormFacing : Direction.S);
                    events.Add(SimSoundEvent.Interact);
                }
                break;
            case DormButton.Remove:
                if ((held ?? under) is { } target)
                {
                    session.DormHeldId = null;
                    RequestDorm(state, pid, new DormRequest { Action = DormAction.Remove, PlacementId = target.Id }, events);
                }
                break;
            case DormButton.Disguise:
                RequestDorm(state, pid, new DormRequest { Action = DormAction.FlipCorkboard }, events);
                break;
            case DormButton.Stash:
                RequestDorm(state, pid, new DormRequest { Action = DormAction.ToggleStash }, events);
                break;
            case DormButton.Inspect:
                RequestDorm(state, pid, new DormRequest { Action = DormAction.Inspect }, events);
                break;
            case DormButton.Done:
                CancelDormEditor(state, pid, session, events);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(chosen), chosen, null);
        }
    }

    private void PutDown(GameState state, int pid, PlayerActivitySession session, DormPlacement? held, List<SimSoundEvent> events)
    {
        var kind = held?.Kind ?? SelectedDormSpec(session).Kind;
        var fits = DormCustomization.CanPlaceAt(state, kind, session.DormCursorX, session.DormCursorY, session.DormFacing, held?.Id, out _);
        RequestDorm(state, pid, new DormRequest
        {
            Action = held == null ? DormAction.Place : DormAction.Move,
            PlacementId = held?.Id,
            Kind = kind,
            TileX = session.DormCursorX,
            TileY = session.DormCursorY,
            Facing = session.DormFacing
        }, events);
        if (fits) session.DormHeldId = null;
    }

    private void DrawDormEditorHud(GameState state, PlayerActivitySession session, int mx, int my)
    {
        // Docked bottom bar so the entire Dorm Room 204 floor stays visible!
        var bar = new UiRect(120, 742, 1360, 206);
        _skin.Window(bar);
        var held = HeldItem(state, session);
        var under = DormCustomization.PlacementAt(state, session.DormCursorX, session.DormCursorY);
        var preview = PreviewAt(state, session);

        _skin.HudText($"Dorm 204  |  Cozy {DormCustomization.ComputeCozyRating(state)} (+{(int)DormCustomization.MorningStaminaBonus(state)} Morning ST)  |  {DormCustomization.DeskName(state.Dorm.StudyDeskTier)}  |  {DormCustomization.BagName(state.Dorm.PunchingBagTier)}", bar.X + 24, bar.Y + 18, 2, UiSkin.Ink);

        var spec = SelectedDormSpec(session);
        var subject = held != null ? $"Carrying: {DormCustomization.LabelFor(held.Kind)}" : $"New item: {spec.Label} ({spec.BonusText})";
        var status = preview is { } p
            ? p.Valid ? "FITS HERE" : p.Reason
            : under != null ? $"On {DormCustomization.LabelFor(under.Kind)}: pick up or turn it" : "";
        _skin.HudText($"{subject}   |   {status}", bar.X + 24, bar.Y + 50, 1, preview is { Valid: false } ? UiSkin.AlertRed : UiSkin.Confirm);

        var corkStatus = state.Dorm.CorkboardDisguised ? "DISGUISED (Band Poster)" : "EXPOSED (Case Clues!)";
        var stashStatus = DormCustomization.HasUnhiddenContraband(state) ? "EXPOSED CONTRABAND!" : "SAFE / HIDDEN";
        _skin.HudText($"Corkboard: {corkStatus}   |   Secret Stash: {stashStatus}   |   Inspections Passed: {state.Dorm.InspectionsPassed}", bar.X + 24, bar.Y + 72, 1, UiSkin.WoodDark);

        foreach (var (id, rect, label) in DormButtons)
        {
            var hover = rect.Contains(mx, my);
            switch (id)
            {
                case DormButton.Place:
                    _skin.Button(rect, held != null ? "[Space] Put Down" : label, preview is { Valid: true }, hover, false);
                    break;
                case DormButton.PickUp:
                    _skin.Button(rect, label, held == null && under != null, hover, false);
                    break;
                case DormButton.Disguise:
                    _skin.Button(rect, label, state.Dorm.CorkboardDisguised, hover, false);
                    break;
                case DormButton.Stash:
                    _skin.Button(rect, label, state.Dorm.SecretStashHidden, hover, false);
                    break;
                case DormButton.Done:
                    _skin.DangerButton(rect, held != null ? "[Esc] Cancel" : label, hover);
                    break;
                case DormButton.Next:
                case DormButton.Turn:
                case DormButton.Remove:
                case DormButton.Inspect:
                    _skin.Button(rect, label, false, hover, false);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(id), id, null);
            }
        }
    }

    private enum DormButton { Next, Place, PickUp, Turn, Remove, Disguise, Stash, Inspect, Done }

    private static readonly (DormButton Id, UiRect Rect, string Label)[] DormButtons =
    [
        (DormButton.Next, new(144, 834, 248, 42), "[Q] Next Item"),
        (DormButton.Place, new(404, 834, 260, 42), "[Space] Place"),
        (DormButton.PickUp, new(676, 834, 248, 42), "[E] Pick Up"),
        (DormButton.Turn, new(936, 834, 248, 42), "[R] Turn"),
        (DormButton.Remove, new(1196, 834, 260, 42), "[X] Remove"),
        (DormButton.Disguise, new(144, 886, 316, 42), "[G] Flip Corkboard"),
        (DormButton.Stash, new(472, 886, 316, 42), "[H] Toggle Stash"),
        (DormButton.Inspect, new(800, 886, 316, 42), "[I] Inspection"),
        (DormButton.Done, new(1128, 886, 328, 42), "[Esc] Done")
    ];

    private static readonly (Keys Key, DormButton Id)[] DormKeys =
    [
        (Keys.Q, DormButton.Next), (Keys.Tab, DormButton.Next),
        (Keys.Space, DormButton.Place), (Keys.Enter, DormButton.Place),
        (Keys.E, DormButton.PickUp), (Keys.R, DormButton.Turn),
        (Keys.X, DormButton.Remove), (Keys.Delete, DormButton.Remove),
        (Keys.G, DormButton.Disguise), (Keys.H, DormButton.Stash), (Keys.I, DormButton.Inspect)
    ];

    private static DormCatalogSpec SelectedDormSpec(PlayerActivitySession session) =>
        DormCustomization.PlaceableSpecs[Math.Clamp(session.SelectedIndex, 0, DormCustomization.PlaceableSpecs.Count - 1)];

    // =========================================================================
    // Helpers
    // =========================================================================

    private static bool Pressed(KeyboardState keys, KeyboardState prev, Keys key) =>
        keys.IsKeyDown(key) && prev.IsKeyUp(key);

    private static bool Hit(Point p, int x, int y, int w, int h) =>
        p.X >= x && p.Y >= y && p.X < x + w && p.Y < y + h;

    private void Fill(int x, int y, int w, int h, Color color) =>
        _batch.Draw(_art.Pixel, new Rectangle(x, y, w, h), color);

    private void Stroke(int x, int y, int w, int h, Color color)
    {
        Fill(x, y, w, 1, color);
        Fill(x, y + h - 1, w, 1, color);
        Fill(x, y, 1, h, color);
        Fill(x + w - 1, y, 1, h, color);
    }

    private void DrawLine(float x0, float y0, float x1, float y1, Color color, float thickness)
    {
        var dx = x1 - x0;
        var dy = y1 - y0;
        var len = MathF.Sqrt(dx * dx + dy * dy);
        if (len < 0.5f) return;
        _batch.Draw(_art.Pixel, new Vector2(x0, y0), null, color, MathF.Atan2(dy, dx), new Vector2(0f, 0.5f), new Vector2(len, thickness), SpriteEffects.None, 0f);
    }

    private void DrawWorldPixelText(string text, int x, int y, Color color)
    {
        var cx = x;
        foreach (var ch in text)
        {
            if (ch < 32 || ch > 126) { cx += 7; continue; }
            var idx = ch - 32;
            var src = new Rectangle((idx % 16) * 8, (idx / 16) * 10, 8, 10);
            _batch.Draw(_art.Font, new Rectangle(cx, y, 7, 9), src, color);
            cx += 7;
        }
    }
}
