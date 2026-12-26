using Microsoft.Xna.Framework;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>What is on screen while a story scene plays: the caption, the goal, the talk with its choices, and what fills the screen when it is not the world.</summary>
public sealed class SceneHud(UiSkin skin, PlayerSprites players, DialoguePanel panel)
{
    private static readonly Color CallWall = new(38, 46, 78);
    private static readonly Color CallBlind = new(62, 78, 124);
    private static readonly Color CallDesk = new(74, 48, 34);
    private static readonly Color CallBezel = new(26, 24, 34);

    /// <summary>Whether this player may skip the scene: they lead it, and it has been played to the end here before.</summary>
    public static bool CanSkip(GameState state, GameSettings settings) =>
        state.Scene is { } scene && scene.LeaderId == state.LocalPlayerId && settings.SeenScenes.Contains(scene.Id);

    public void Draw(GameState state, SceneState scene, GameSettings settings, Conversation talk, int mouseX, int mouseY, bool covered, float time)
    {
        switch (scene.Backdrop)
        {
            case SceneBackdrop.World:
                break;
            case SceneBackdrop.VideoCall:
                DrawVideoCall(state, time);
                break;
            case SceneBackdrop.CaseBoard:
                DrawCaseBoard(state);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(scene), scene.Backdrop, null);
        }
        if (scene.Shade > 0f) skin.Dim(scene.Shade);
        if (scene.Bars > 0f) DrawBars(scene.Bars);
        if (covered) return;
        if (scene.Narration is { } narration) DrawNarration(state, scene, settings, narration);

        if (scene.Photo != ScenePhoto.None) DrawPhoto(state, scene.Photo);
        if (RpgSimulation.HasActiveDialogue(state, state.LocalPlayerId)) panel.DrawTalk(state, settings, talk, mouseX, mouseY, time);
        else if (SceneDirector.RhythmMarker(state) is { } marker) DrawRhythm(scene, settings, marker);
        else if (scene.Goal != null) DrawGoal(scene, settings, SceneLayout.GoalSitsLow(state));
        else if (SceneDirector.WaitsForAnotherForm(state)) DrawCard(SceneLayout.Goal(low: false), "Waiting for the other student ID...");

        if (scene.CaptionTime > 0f && scene.Caption is { } caption) DrawCaption(scene, caption);
        if (scene.ShowsSuspicion) DrawSuspicion(state, time);
        if (state.ToastMessage is { } toast && scene.Photo != ScenePhoto.Group) DrawCard(SceneLayout.Toast(scene.Backdrop), UiSkin.Trim(toast, SceneLayout.ToastChars));
        if (CanSkip(state, settings)) DrawCard(SceneLayout.SkipHint, SceneLayout.SkipText);
    }

    /// <summary>The black bars of a film, sliding in from past the edges of the window.</summary>
    private void DrawBars(float shown)
    {
        var view = skin.View.Covered;
        var (top, bottom) = (SceneLayout.FilmBar(top: true), SceneLayout.FilmBar(top: false));
        var hidden = 1f - shown * shown * (3f - 2f * shown);
        skin.Fill(view.X, view.Y, view.W, top.Bottom - view.Y - (int)(top.H * hidden), Color.Black);
        var y = bottom.Y + (int)(bottom.H * hidden);
        skin.Fill(view.X, y, view.W, view.Bottom - y, Color.Black);
    }

    private void DrawNarration(GameState state, SceneState scene, GameSettings settings, string text)
    {
        const float fadeSeconds = 0.4f;
        var strength = Math.Clamp(scene.BeatTime / fadeSeconds, 0f, 1f);
        var bar = SceneLayout.FilmBar(top: false);
        var lines = SceneLayout.NarrationLines(text);
        var y = bar.CenterY - lines.Count * SceneLayout.NarrationStep / 2;
        foreach (var line in lines)
        {
            skin.Body(line, bar.CenterX - line.Length * DialogueLayout.TextAdvance / 2, y, DialogueLayout.TextPx, DialogueLayout.TextAdvance, UiSkin.Cream * strength);
            y += SceneLayout.NarrationStep;
        }
        if (scene.LeaderId != state.LocalPlayerId) return;
        var hint = $"[{Short(settings.KeyName(GameAction.Interact))}] Next";
        skin.HudText(hint, bar.Right - HudLayout.SafeInset - UiSkin.TextWidth(hint, 1), bar.Bottom - 30, 1, UiSkin.WoodLite * 0.8f);
    }

    private void DrawGoal(SceneState scene, GameSettings settings, bool low)
    {
        var card = SceneLayout.Goal(low);
        DrawCard(card, WithKeys(scene.Goal!, settings));
        if (scene.GoalProgress is { } progress) skin.ColorBar(card.X + 10, card.Bottom + 4, card.W - 20, 12, progress, UiSkin.Confirm);
    }

    private void DrawRhythm(SceneState scene, GameSettings settings, float marker)
    {
        var (from, to) = SceneDirector.RhythmWindow(scene);
        const int progressH = 7;
        DrawCard(SceneLayout.Goal(low: false), WithKeys(scene.Goal!, settings));
        var bar = SceneLayout.Rhythm with { H = SceneLayout.Rhythm.H - progressH };
        var inner = bar.Inset(3);
        var onBeat = marker >= from && marker <= to;
        skin.Fill(bar, UiSkin.Ink);
        skin.Fill(inner, UiSkin.Parchment);
        skin.Fill(inner.X + (int)(inner.W * from), inner.Y, (int)(inner.W * (to - from)), inner.H, onBeat ? new Color(150, 222, 128) : new Color(112, 178, 98));
        skin.ColorBar(bar.X, bar.Bottom + 1, bar.W, progressH - 1, scene.GoalProgress ?? 0f, UiSkin.Confirm);
        skin.Fill(inner.X + (int)((inner.W - 12) * marker), bar.Y - 2, 12, bar.H + 4, UiSkin.AlertRed);
    }

    /// <summary>A print held up for the players, put together from the same pictures the scenes themselves use.</summary>
    private void DrawPhoto(GameState state, ScenePhoto photo)
    {
        const int edge = 20;
        if (photo == ScenePhoto.Group)
        {
            DrawGroupPhoto(state);
            return;
        }
        var card = SceneLayout.PhotoClearOf(state);
        var picture = new UiRect(card.X + edge, card.Y + edge, card.W - edge * 2, card.W - edge * 2 - 16);
        skin.Fill(card.X + 8, card.Y + 10, card.W, card.H, UiSkin.Ink * 0.35f);
        skin.Fill(card.Inset(-3), UiSkin.Ink);
        skin.Fill(card, new Color(250, 246, 234));
        skin.Fill(picture, new Color(150, 200, 226));
        skin.Fill(picture.X, picture.Y + 210, picture.W, picture.H - 210, new Color(126, 168, 92));

        var story = players.SheetOf(SceneCast.Get(SceneCast.Thief).Look);
        string note;
        switch (photo)
        {
            case ScenePhoto.None or ScenePhoto.Group:
                return;
            case ScenePhoto.Thumb:
                skin.Fill(picture.X + 96, picture.Y + 60, 264, picture.H - 60, new Color(226, 158, 122));
                skin.Fill(picture.X + 116, picture.Y + 36, 224, 24, new Color(226, 158, 122));
                skin.Fill(picture.X + 146, picture.Y + 58, 156, 130, new Color(246, 200, 176));
                skin.Fill(picture.X + 146, picture.Y + 58, 156, 14, new Color(252, 228, 212));
                skin.Fill(picture.X + 110, picture.Y + 236, 236, 6, new Color(200, 128, 96));
                skin.Fill(picture.X + 110, picture.Y + 262, 236, 6, new Color(200, 128, 96));
                note = "me!! (thumb)";
                break;
            case ScenePhoto.Blur:
                for (var i = 0; i < 6; i++) skin.Image(story.Texture, story.WalkFrame(Direction.E, 3), picture.X + 8 + i * 34, picture.Y + 68, 4, Color.White * (0.14f + i * 0.05f));
                for (var i = 0; i < 9; i++) skin.Fill(picture.X, picture.Y + 90 + i * 24, picture.W - i * 31 % 140, 4, Color.White * 0.35f);
                note = "thief OR bus";
                break;
            case ScenePhoto.Dog:
                skin.Fill(picture.X + 70, picture.Y + 206, 220, 96, new Color(196, 52, 48));
                skin.Fill(picture.X + 62, picture.Y + 196, 236, 16, new Color(244, 236, 218));
                skin.Fill(picture.X + 62, picture.Y + 290, 236, 14, new Color(244, 236, 218));
                skin.Image(story.Texture, new Rectangle((int)SetPiece.FallenMascot * 64, ZoneRenderer.SetPieceRow * WorldGeometry.ActorHeight + 28, 64, 36), picture.X + 20, picture.Y + 32, 5, Color.White);
                skin.Text("z", picture.X + 60, picture.Y + 26, 2, UiSkin.Cream);
                skin.Text("Z", picture.X + 84, picture.Y + 8, 3, UiSkin.Cream);
                note = "BEST ONE. hero.";
                break;
            case ScenePhoto.Sleeve:
                var body = story.WalkFrame(Direction.S, 0);
                skin.Image(story.Texture, new Rectangle(body.X, body.Y + 18, 32, 30), picture.X + 4, picture.Y + 14, 11, Color.White);
                var (sleeveX, sleeveY) = (picture.X + 232, picture.Y + 170);
                foreach (var (dx, dy, size) in new[] { (0, 0, 22), (20, 18, 16), (-14, 26, 14), (8, 44, 18), (26, -14, 10) }) skin.Fill(sleeveX + dx, sleeveY + dy, size, size / 2 + 2, new Color(236, 58, 52));
                const int points = 40;
                for (var i = 0; i < points; i++)
                {
                    var angle = i * MathF.Tau / points;
                    skin.Fill(sleeveX + 14 + (int)(MathF.Cos(angle) * 70f), sleeveY + 24 + (int)(MathF.Sin(angle) * 62f), 10, 10, new Color(255, 226, 96));
                }
                note = "red chalk??";
                break;
            case ScenePhoto.Posters:
                DrawPosterMap(picture);
                note = "in, through, out";
                break;
            case ScenePhoto.Badge:
                DrawWallet(state, picture);
                note = "the real one";
                break;
            case ScenePhoto.Pin:
                DrawPin(picture);
                note = "for asking";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(photo), photo, null);
        }
        skin.Text(note, card.CenterX - UiSkin.TextWidth(note, 2) / 2, picture.Bottom + 22, 2, UiSkin.Ink);
    }

    /// <summary>
    /// Everybody at the front gate, on the same evening picture the scene itself is set in, three times the size. The
    /// players look the way they really look.
    /// </summary>
    private void DrawGroupPhoto(GameState state)
    {
        const int edge = 22, scale = 4, note = 58;
        var card = SceneLayout.GroupPhoto;
        var picture = new UiRect(card.X + edge, card.Y + edge, card.W - edge * 2, card.H - edge - note);
        skin.Fill(skin.View.Covered, UiSkin.Ink * 0.55f);
        skin.Fill(card.X + 10, card.Y + 12, card.W, card.H, UiSkin.Ink * 0.4f);
        skin.Fill(card.Inset(-3), UiSkin.Ink);
        skin.Fill(card, new Color(250, 246, 234));
        skin.GateView(picture);

        foreach (var person in GroupPhoto.LineUp(state).OrderBy(p => p.Row))
        {
            var facing = person.Facing;
            var size = person.Key == SceneCast.FirstYear ? scale - 1 : scale;
            var (w, h) = (WorldGeometry.ActorWidth * size, WorldGeometry.ActorHeight * size);
            var x = picture.CenterX + (int)(person.X * (picture.W / 2 - w / 2)) - w / 2;
            var y = picture.Bottom - 16 - h - (2 - person.Row) * 54;
            var sheet = person.Player is { } id ? players.Sheet(id) : players.SheetOf(SceneCast.Get(person.Key).Look);
            skin.Fill(x + 7 * size, y + h - 5 * size, 18 * size, 4 * size, UiSkin.Ink * 0.28f);
            if (person.Running)
                for (var trail = 3; trail > 0; trail--) skin.Image(sheet.Texture, sheet.WalkFrame(facing, 3), x + (facing == Direction.E ? -1 : 1) * trail * 9, y, size, Color.White * 0.16f);
            skin.Image(sheet.Texture, sheet.WalkFrame(facing, person.Running ? 3 : 0), x, y, size, Color.White);
            if (person.Close) skin.Heart(x + w / 2 - 12, y - 14, true, 2);
        }
        // The low sun comes in from the left and lands on everyone.
        for (var i = 0; i < 6; i++) skin.Fill(picture.X, picture.Y, picture.W * (6 - i) / 9, picture.H, new Color(255, 190, 96) * 0.035f);
        skin.Stroke(picture, UiSkin.Ink * 0.5f);
        var caption = GroupPhoto.Caption(state);
        skin.Text(caption, card.CenterX - UiSkin.TextWidth(caption, 2) / 2, picture.Bottom + 20, 2, UiSkin.Ink);
    }

    private void DrawCard(UiRect card, string text)
    {
        skin.TooltipCard(card, false);
        skin.HudText(text, card.CenterX - UiSkin.TextWidth(text, 1) / 2, card.CenterY - UiSkin.LineStep(1) / 2, 1, UiSkin.Ink);
    }

    private void DrawCaption(SceneState scene, string caption)
    {
        const float fadeSeconds = 0.5f;
        var strength = Math.Clamp(Math.Min(scene.CaptionTime, SceneDirector.CaptionSeconds - scene.CaptionTime) / fadeSeconds, 0f, 1f);
        var band = SceneLayout.Caption(scene.Backdrop);
        skin.Fill(band, UiSkin.Ink * (0.78f * strength));
        skin.Fill(band.X, band.Bottom - 3, band.W, 3, UiSkin.WoodLite * strength);
        skin.Text(caption, band.CenterX - UiSkin.TextWidth(caption, 2) / 2, band.Y + 12, 2, UiSkin.Cream * strength);
        var detail = scene.CaptionDetail ?? "";
        skin.Text(detail, band.CenterX - UiSkin.TextWidth(detail, 1) / 2, band.Y + 40, 1, UiSkin.Parchment * strength);
    }

    private void DrawSuspicion(GameState state, float time)
    {
        var card = SceneLayout.Suspicion;
        skin.TooltipCard(card, false);
        var high = state.Suspicion >= 15f;
        var bar = high && MathF.Sin(time * 8f) > 0f ? UiSkin.AlertRed : new Color(232, 108, 62);
        skin.Act1Icon(high ? Act1Atlas.UiSuspicionAlert : Act1Atlas.UiSuspicionCalm, card.X + 12, card.Y + 14, 16, 16);
        skin.HudText($"Suspicion {(int)state.Suspicion}%", card.X + 36, card.Y + 15, 1, high ? UiSkin.AlertRed : UiSkin.Ink);
        skin.ColorBar(card.X + 164, card.Y + 15, card.W - 178, 14, state.Suspicion / Constants.MaxSuspicion, high ? bar : new Color(84, 134, 196));
    }

    /// <summary>The three posters pinned over a plan of the fair, with the red mark in each corner joined up.</summary>
    private void DrawPosterMap(UiRect picture)
    {
        skin.Fill(picture, new Color(226, 206, 164));
        for (var i = 1; i < 7; i++)
        {
            skin.Fill(picture.X, picture.Y + i * 50, picture.W, 2, new Color(196, 170, 124));
            skin.Fill(picture.X + i * 52, picture.Y, 2, picture.H, new Color(196, 170, 124));
        }
        const int w = 92, h = 120;
        var chalk = new Color(214, 44, 40);
        var spots = new[] { (X: picture.X + 16, Y: picture.Y + 22), (X: picture.X + 134, Y: picture.Y + 172), (X: picture.X + 252, Y: picture.Y + 36) };
        foreach (var (x, y) in spots)
        {
            skin.Fill(x - 3, y - 3, w + 6, h + 6, UiSkin.Ink);
            skin.Fill(x, y, w, h, new Color(250, 238, 206));
            for (var i = 0; i < 4; i++) skin.Fill(x + 42 - i * 9, y + 12 + i * 9, 8 + i * 18, 9, i % 2 == 0 ? new Color(206, 84, 62) : new Color(240, 190, 74));
            skin.Fill(x + 18, y + 48, 56, 22, new Color(206, 84, 62));
            skin.Fill(x + 38, y + 52, 16, 18, new Color(92, 40, 34));
            for (var i = 0; i < 3; i++) skin.Fill(x + 14, y + 82 + i * 11, 64 - i * 14, 4, new Color(96, 74, 62));
        }
        (int X, int Y) Mark(int i) => (spots[i].X + w - 12, spots[i].Y + h - 12);
        skin.Line(picture.X + 6, picture.Bottom - 22, Mark(0).X, Mark(0).Y, 6, chalk);
        skin.Line(Mark(0).X, Mark(0).Y, Mark(1).X, Mark(1).Y, 6, chalk);
        skin.Line(Mark(1).X, Mark(1).Y, Mark(2).X, Mark(2).Y, 6, chalk);
        for (var i = 0; i < spots.Length; i++) skin.Fill(Mark(i).X - 9, Mark(i).Y - 9, 18, 18, chalk);
    }

    /// <summary>A police wallet, open on a desk: the star above, and below it the card with the leader's own face on it.</summary>
    private void DrawWallet(GameState state, UiRect picture)
    {
        const int star = 128, faceScale = 3;
        Color leather = new(74, 44, 34), stitch = new(166, 116, 78), pocket = new(52, 30, 26);
        skin.Fill(picture, new Color(196, 148, 98));
        for (var y = picture.Y + 42; y < picture.Bottom; y += 58) skin.Fill(picture.X, y, picture.W, 3, new Color(168, 120, 78));

        var wallet = new UiRect(picture.X + 24, picture.Y + 12, picture.W - 48, picture.H - 24);
        skin.Fill(wallet.X + 7, wallet.Y + 8, wallet.W, wallet.H, UiSkin.Ink * 0.35f);
        skin.Fill(wallet.Inset(-3), UiSkin.Ink);
        skin.Fill(wallet, leather);
        for (var x = wallet.X + 8; x + 8 < wallet.Right; x += 14)
        {
            skin.Fill(x, wallet.Y + 7, 8, 2, stitch);
            skin.Fill(x, wallet.Bottom - 9, 8, 2, stitch);
        }
        var fold = wallet.Y + wallet.H / 2;
        skin.Fill(wallet.X, fold - 3, wallet.W, 6, pocket);
        skin.Fill(wallet.CenterX - star / 2 - 8, wallet.Y + 14, star + 16, fold - wallet.Y - 24, pocket);
        skin.Act1Icon(Act1Atlas.UiMayorsStarBadgeLg, wallet.CenterX - star / 2, wallet.Y + 16, star, star);

        var card = new UiRect(wallet.X + 16, fold + 14, wallet.W - 32, wallet.Bottom - fold - 32);
        skin.Fill(card, new Color(246, 242, 226));
        skin.Fill(card.X, card.Y, card.W, 22, new Color(52, 84, 128));
        skin.Text("METRO POLICE", card.CenterX - UiSkin.TextWidth("METRO POLICE", 1) / 2, card.Y + 4, 1, UiSkin.Cream);
        var leader = state.GetPlayer(state.Scene?.LeaderId ?? state.LocalPlayerId);
        var face = new UiRect(card.X + 8, card.Y + 30, 32 * faceScale - 14, card.H - 38);
        skin.Fill(face, new Color(168, 196, 216));
        skin.Face(new CastLook(CastSheet.Act1, leader.PlayerId), face.X - 7, face.Bottom - HudLayout.FaceRows * faceScale, faceScale);
        skin.Text("DETECTIVE", face.Right + 12, face.Y + 4, 2, UiSkin.Ink);
        var signature = new Color(44, 62, 122);
        for (var i = 0; i < 26; i++) skin.Fill(face.Right + 14 + i * 5, face.Y + 48 + (int)(MathF.Sin(i * 1.1f) * (11f - i * 0.3f)), 5, 3, signature);
        skin.Fill(face.Right + 12, face.Y + 66, 142, 2, UiSkin.Ink * 0.5f);
    }

    /// <summary>A pressed double chamomile on a brass pin, on a square of felt.</summary>
    private void DrawPin(UiRect picture)
    {
        const int dot = 8;
        skin.Fill(picture, new Color(112, 58, 78));
        for (var y = picture.Y + 4; y < picture.Bottom - 3; y += 12)
            for (var x = picture.X + 4 + (y - picture.Y) / 12 % 2 * 6; x < picture.Right - 3; x += 12)
                skin.Fill(x, y, 3, 3, new Color(126, 68, 88));

        var (middleX, middleY) = (picture.CenterX, picture.Y + 142);
        void Dot(int x, int y, Color color) => skin.Fill(middleX + x * dot, middleY + y * dot, dot, dot, color);
        Color stem = new(92, 138, 84), stemDark = new(62, 100, 66), lavender = new(168, 142, 214), lavenderDark = new(128, 100, 178);
        for (var y = 5; y < 22; y++)
        {
            Dot(y / 8 - 1, y, stem);
            Dot(y / 8, y, stemDark);
        }
        foreach (var (x, y) in new[] { (3, 13), (4, 12), (5, 11), (6, 10), (-3, 16), (-4, 15), (-5, 14) }) Dot(x, y, stem);
        foreach (var (x, y) in new[] { (7, 9), (8, 7), (9, 5), (-6, 13), (-7, 11), (-8, 9) })
        {
            Dot(x, y, lavender);
            Dot(x + 1, y, lavenderDark);
            Dot(x, y - 1, lavenderDark);
            Dot(x + 1, y - 1, lavender);
        }
        for (var x = -15; x <= 15; x++)
        {
            Dot(x, 18, new Color(244, 208, 112));
            Dot(x, 19, new Color(178, 128, 52));
        }
        Dot(-16, 18, new Color(255, 240, 180));
        Dot(16, 18, new Color(206, 158, 72));

        const int reach = 11, petals = 9;
        for (var y = -reach; y <= reach; y++)
        {
            for (var x = -reach; x <= reach; x++)
            {
                var (distance, angle) = (MathF.Sqrt(x * x + y * y), MathF.Atan2(y, x));
                var edge = 7.4f + 2.6f * MathF.Abs(MathF.Cos(angle * petals / 2f));
                if (distance > edge + 0.8f) continue;
                var inner = 4.6f + 1.6f * MathF.Abs(MathF.Sin(angle * petals / 2f));
                Dot(x, y, distance > edge ? new Color(150, 126, 140)
                    : distance < 2.4f ? new Color(246, 198, 74)
                    : distance < 3.4f ? new Color(212, 150, 48)
                    : distance > inner && distance < inner + 0.9f ? new Color(226, 208, 214)
                    : MathF.Abs(MathF.Cos(angle * petals / 2f)) < 0.3f ? new Color(232, 216, 220)
                    : new Color(255, 250, 240));
            }
        }
    }

    private static readonly string[] Suspects = [SceneCast.Rocco, SceneCast.Tessa, SceneCast.Victor, SceneCast.Pembrook];
    private static readonly string[] BoardNotes = ["chalk on a cuff", "a tuba case, paid in full", "the fair key, signed out"];

    /// <summary>The corkboard up close. Every face has a string to the star until one of them is pinned.</summary>
    private void DrawCaseBoard(GameState state)
    {
        const int tile = 144, frame = 26, pin = 48;
        var view = skin.View.Covered;
        for (var y = view.Y; y < view.Bottom; y += tile)
            for (var x = view.X; x < view.Right; x += tile)
                skin.Act1Icon(Act1Atlas.UiCork, x, y, tile, tile);
        skin.Fill(view.X, view.Y, view.W, frame, UiSkin.WoodDark);
        skin.Fill(view.X, view.Bottom - frame, view.W, frame, UiSkin.WoodDark);
        skin.Fill(view.X, view.Y, frame, view.H, UiSkin.WoodDark);
        skin.Fill(view.Right - frame, view.Y, frame, view.H, UiSkin.WoodDark);

        var pinned = state.WorldFlags.Contains(SceneLibrary.SuspectVictorFlag) ? SceneCast.Victor
            : state.WorldFlags.Contains(SceneLibrary.SuspectTessaFlag) ? SceneCast.Tessa
            : null;
        var star = SceneLayout.BoardStar;
        for (var i = 0; i < Suspects.Length; i++)
        {
            if (pinned != null && pinned != Suspects[i]) continue;
            var card = SceneLayout.Suspect(i);
            skin.Line(card.CenterX, card.Bottom - 8, star.CenterX, star.CenterY, 4, new Color(92, 22, 26));
            skin.Line(card.CenterX, card.Bottom - 10, star.CenterX, star.CenterY - 2, 4, new Color(206, 48, 44));
        }
        for (var i = 0; i < Suspects.Length; i++)
        {
            var card = SceneLayout.Suspect(i);
            var picture = new UiRect(card.X + 18, card.Y + 22, card.W - 36, HudLayout.FaceRows * SceneLayout.SuspectScale);
            var member = SceneCast.Get(Suspects[i]);
            skin.Fill(card.X + 6, card.Y + 8, card.W, card.H, UiSkin.Ink * 0.35f);
            skin.Fill(card.Inset(-3), UiSkin.Ink);
            skin.Fill(card, new Color(250, 238, 206));
            skin.Fill(picture, new Color(168, 196, 216));
            skin.Face(member.Look, picture.X, picture.Y, SceneLayout.SuspectScale);
            skin.Text(Suspects[i].ToUpperInvariant(), card.CenterX - UiSkin.TextWidth(Suspects[i], 2) / 2, picture.Bottom + 14, 2, UiSkin.Ink);
            if (pinned == Suspects[i])
            {
                for (var edge = 0; edge < 3; edge++) skin.Stroke(card.Inset(-10 - edge * 2), new Color(214, 44, 40));
            }
            skin.Act1Icon(Act1Atlas.UiPinRedLg, card.CenterX - pin / 2, card.Y - pin / 2 - 4, pin, pin);
        }
        for (var i = 0; i < BoardNotes.Length; i++)
        {
            var note = new UiRect(150, 412 + i * 48, UiSkin.TextWidth(BoardNotes[i], 1) + 28, 36);
            skin.Fill(note.X + 3, note.Y + 4, note.W, note.H, UiSkin.Ink * 0.3f);
            skin.Fill(note, new Color(255, 250, 236));
            skin.Text(BoardNotes[i], note.X + 14, note.Y + 9, 1, UiSkin.Ink);
        }
        skin.Act1Icon(Act1Atlas.UiMayorsStarBadgeLg, star.X, star.Y, star.W, star.H);
    }

    private void DrawVideoCall(GameState state, float time)
    {
        skin.Fill(skin.View.Covered, new Color(24, 20, 28));
        var screen = SceneLayout.CallScreen;
        skin.Fill(screen.Inset(-18), CallBezel);
        skin.Fill(screen, CallWall);
        for (var x = screen.X + 101; x + 130 < screen.Right; x += 172)
        {
            skin.Fill(x, screen.Y + 48, 130, 300, CallBlind);
            for (var y = screen.Y + 60; y < screen.Y + 348; y += 24) skin.Fill(x, y, 130, 6, CallWall);
        }

        var chief = SceneLayout.CallChief;
        skin.Face(SceneCast.Get(SceneCast.Vance).Look, chief.X, chief.Y + (int)MathF.Round(MathF.Sin(time * 1.6f) * 2f), SceneLayout.ChiefScale);
        skin.Fill(screen.X, screen.Bottom - 46, screen.W, 46, CallDesk);
        skin.Fill(screen.X, screen.Bottom - 46, screen.W, 6, UiSkin.WoodMid);

        if ((int)(time * 1.5f) % 2 == 0) skin.Fill(screen.X + 20, screen.Y + 18, 12, 12, UiSkin.AlertRed);
        skin.Text("Chief Vance", screen.X + 42, screen.Y + 14, 2, UiSkin.Cream);

        foreach (var player in state.Players.Where(p => p.IsConnected))
        {
            var self = SceneLayout.CallSelf(player.PlayerId);
            skin.Fill(self.Inset(-4), CallBezel);
            skin.Fill(self, new Color(112, 82, 62));
            skin.PlayerFace(players.Sheet(player.PlayerId), self.X + 12, self.Y + 8, SceneLayout.SelfScale);
        }
    }

    /// <summary>Fills in the keys this player really uses.</summary>
    private static string WithKeys(string goal, GameSettings settings)
    {
        var walk = string.Concat(new[] { GameAction.MoveUp, GameAction.MoveLeft, GameAction.MoveDown, GameAction.MoveRight }
            .Select(a => Short(settings.KeyName(a))));
        return goal.Replace("{walk}", walk).Replace("{run}", Short(settings.KeyName(GameAction.Dash))).Replace("{down}", Short(settings.KeyName(GameAction.MoveDown))).Replace("{talk}", Short(settings.KeyName(GameAction.Interact)));
    }

    private static string Short(string key) => key is "LeftShift" or "RightShift" ? "Shift" : key;
}
