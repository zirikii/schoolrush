using Microsoft.Xna.Framework;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>What is on screen while a story scene plays: the caption, the goal, the talk with its choices, and the Chief's video call.</summary>
public sealed class SceneHud(UiSkin skin, PlayerSprites players)
{
    private static readonly Color CallWall = new(38, 46, 78);
    private static readonly Color CallBlind = new(62, 78, 124);
    private static readonly Color CallDesk = new(74, 48, 34);
    private static readonly Color CallBezel = new(26, 24, 34);

    /// <summary>Whether this player may skip the scene: they lead it, and it has been played to the end here before.</summary>
    public static bool CanSkip(GameState state, GameSettings settings) =>
        state.Scene is { } scene && scene.LeaderId == state.LocalPlayerId && settings.SeenScenes.Contains(scene.Id);

    /// <summary>The choice under the mouse, or -1.</summary>
    public static int ChoiceAt(GameState state, int mouseX, int mouseY)
    {
        if (state.Scene is not { } scene || scene.LeaderId != state.LocalPlayerId) return -1;
        if (RpgSimulation.GetDialogue(state, state.LocalPlayerId) is not { } line) return -1;
        var onTop = SceneLayout.TalksOnTop(state);
        for (var i = 0; i < line.Choices.Count; i++)
        {
            if (SceneLayout.Choice(i, line.Choices.Count, onTop).Contains(mouseX, mouseY)) return i;
        }
        return -1;
    }

    public void Draw(GameState state, SceneState scene, GameSettings settings, int mouseX, int mouseY, bool covered, float time)
    {
        if (scene.Backdrop == SceneBackdrop.VideoCall) DrawVideoCall(state, time);
        if (covered) return;

        var onTop = SceneLayout.TalksOnTop(state);
        if (RpgSimulation.GetDialogue(state, state.LocalPlayerId) is { } line) DrawTalk(state, scene, settings, line, onTop, ChoiceAt(state, mouseX, mouseY));
        else if (scene.Goal != null) DrawGoal(scene, settings, SceneLayout.GoalSitsLow(state));
        else if (scene.Backdrop == SceneBackdrop.VideoCall) DrawCard(SceneLayout.Goal(low: false), "Waiting for the other student ID...");

        if (scene.CaptionTime > 0f && scene.Caption is { } caption) DrawCaption(scene, caption, onTop);
        if (scene.ShowsSuspicion) DrawSuspicion(state, time);
        if (state.ToastMessage is { } toast) DrawCard(SceneLayout.Toast(scene.Backdrop, onTop), UiSkin.Trim(toast, SceneLayout.ToastChars));
        if (CanSkip(state, settings)) DrawCard(SceneLayout.SkipHint, SceneLayout.SkipText);
    }

    private void DrawTalk(GameState state, SceneState scene, GameSettings settings, DialogueState line, bool onTop, int hovered)
    {
        var box = SceneLayout.Talk(onTop);
        skin.DialogueBox(box);
        if (line.Look is { } look)
        {
            var frame = SceneLayout.TalkPortrait(box);
            skin.ParchmentPanel(frame);
            skin.Face(look, frame.X + 4, frame.Y + 4, SceneLayout.PortraitScale);
        }
        var x = box.X + SceneLayout.TalkTextX;
        skin.HudText(line.Speaker, x, box.Y + 16, 2, UiSkin.Ink);
        skin.HudText(line.Role, x, box.Y + 42, 1, UiSkin.WoodDark);
        skin.Wrapped(line.CurrentText, x, box.Y + SceneLayout.TalkTextY, 1, UiSkin.Ink, SceneLayout.TalkChars);

        var leads = scene.LeaderId == state.LocalPlayerId;
        var hint = !leads ? $"{state.GetPlayer(scene.LeaderId).Name} is {(line.Choices.Count > 0 ? "choosing" : "talking")}..."
            : line.Choices.Count > 0 ? $"[{Short(settings.KeyName(GameAction.MoveUp))}/{Short(settings.KeyName(GameAction.MoveDown))}] Pick   [{Short(settings.KeyName(GameAction.Interact))}] Say it"
            : $"[{Short(settings.KeyName(GameAction.Interact))}] Next";
        skin.HudText(hint, box.Right - UiSkin.TextWidth(hint, 1) - 20, box.Y + 18, 1, leads ? UiSkin.Confirm : UiSkin.WoodDark);

        for (var i = 0; i < line.Choices.Count; i++)
        {
            var r = SceneLayout.Choice(i, line.Choices.Count, onTop);
            skin.TooltipCard(r, i == line.ChoiceIndex);
            skin.HudText($"{i + 1}.", r.X + 14, r.Y + 14, 1, UiSkin.WoodDark);
            skin.HudText(line.Choices[i], r.X + SceneLayout.ChoiceTextX, r.Y + 14, 1, i == hovered ? UiSkin.Confirm : UiSkin.Ink);
        }
    }

    private void DrawGoal(SceneState scene, GameSettings settings, bool low)
    {
        var card = SceneLayout.Goal(low);
        DrawCard(card, WithKeys(scene.Goal!, settings));
        if (scene.GoalProgress is { } progress) skin.ColorBar(card.X + 10, card.Bottom + 4, card.W - 20, 12, progress, UiSkin.Confirm);
    }

    private void DrawCard(UiRect card, string text)
    {
        skin.TooltipCard(card, false);
        skin.HudText(text, card.CenterX - UiSkin.TextWidth(text, 1) / 2, card.CenterY - UiSkin.LineStep(1) / 2, 1, UiSkin.Ink);
    }

    private void DrawCaption(SceneState scene, string caption, bool onTop)
    {
        const float fadeSeconds = 0.5f;
        var strength = Math.Clamp(Math.Min(scene.CaptionTime, SceneDirector.CaptionSeconds - scene.CaptionTime) / fadeSeconds, 0f, 1f);
        var band = SceneLayout.Caption(onTop);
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
