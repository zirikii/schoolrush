using Microsoft.Xna.Framework;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// Draws whatever is being said along the bottom of the screen: who, their face, and the words as they appear.
/// Story scenes, ordinary talks and shouts in a fight all come through here, so they all look the same.
/// </summary>
public sealed class DialoguePanel(UiSkin skin)
{
    private const int LettersPerNod = 5;
    private const int RolePx = 15;
    private const int RoleAdvance = 9;
    private const int NameScale = 3;
    private const int HintPx = 15;
    private const int HintAdvance = 9;
    private const int BadgeSize = 32;

    private static readonly Color FrameWall = new(214, 172, 118);

    /// <summary>The answer under the mouse, or -1. Answers can be pointed at once the question is out.</summary>
    public static int ChoiceAt(GameState state, Conversation talk, int mouseX, int mouseY)
    {
        if (state.Scene is { } scene && scene.LeaderId != state.LocalPlayerId || !talk.IsDone || talk.Line is not { } line) return -1;
        for (var i = 0; i < line.Choices.Count; i++)
        {
            if (DialogueLayout.Choice(i, line.Choices.Count).Contains(mouseX, mouseY)) return i;
        }
        return -1;
    }

    /// <summary>The full panel, for when the talk is all that is going on.</summary>
    public void DrawTalk(GameState state, GameSettings settings, Conversation talk, int mouseX, int mouseY, float time)
    {
        if (talk.Line is not { } line) return;
        Shade();
        var panel = DialogueLayout.Panel;
        DrawSpeech(state, line, talk, panel, DialogueLayout.PortraitScale);

        var leader = state.Scene?.LeaderId ?? state.LocalPlayerId;
        var leads = leader == state.LocalPlayerId;
        if (!leads) DrawHint(panel, $"{SceneCast.NameOf(state, state.GetPlayer(leader))} is {(line.Choices.Count > 0 ? "choosing" : "talking")}...", UiSkin.WoodDark);
        if (!talk.IsDone) return;

        if (line.Choices.Count > 0)
        {
            DrawChoices(line, ChoiceAt(state, talk, mouseX, mouseY));
            if (leads) DrawHint(panel, $"[{Key(settings, GameAction.MoveUp)}/{Key(settings, GameAction.MoveDown)}] Pick   [{Key(settings, GameAction.Interact)}] Say it", UiSkin.Confirm);
        }
        else if (leads)
        {
            var page = line.Pages.Count > 1 ? $"   {line.PageIndex + 1}/{line.Pages.Count}" : "";
            DrawHint(panel, $"[{Key(settings, GameAction.Interact)}] {(line.HasMore || state.Scene != null ? "Next" : "Close")}{page}", UiSkin.Confirm, right: 34);
            DrawArrow(panel.Right - 40, panel.Bottom - 38 + (int)MathF.Round(MathF.Abs(MathF.Sin(time * 4f)) * -5f));
        }
    }

    /// <summary>The smaller panel, for something shouted while everybody keeps fighting.</summary>
    public void DrawRemark(GameState state, Conversation talk)
    {
        if (talk.Line is { } line) DrawSpeech(state, line, talk, DialogueLayout.RemarkPanel, DialogueLayout.RemarkPortraitScale);
    }

    /// <summary>The full panel for something said out loud in a recital or on a walk. It goes by itself, because the player is busy.</summary>
    public void DrawAside(GameState state, Conversation talk)
    {
        if (talk.Line is not { } line) return;
        Shade();
        DrawSpeech(state, line, talk, DialogueLayout.Panel, DialogueLayout.PortraitScale);
    }

    private void DrawSpeech(GameState state, DialogueState line, Conversation talk, UiRect panel, int scale)
    {
        skin.TalkFrame(panel);
        if (line.Look is { } look)
        {
            var frame = DialogueLayout.Frame(panel, scale);
            var face = DialogueLayout.Face(frame);
            skin.Fill(frame, UiSkin.WoodDark);
            skin.Fill(frame.Inset(2), UiSkin.WoodLite);
            skin.Fill(frame.Inset(4), UiSkin.WoodDark);
            skin.Fill(face, FrameWall);
            skin.Fill(face with { Y = face.CenterY, H = face.H / 2 }, Color.White * 0.10f);
            // The head dips with the words, so it rests whenever they do.
            var dip = talk.IsTalking && talk.Shown / LettersPerNod % 2 == 1 ? 1 : 0;
            skin.Face(look, face.X, face.Y, scale, dip);
        }

        var textX = DialogueLayout.TextX(panel, scale, line.Look != null);
        DrawPlate(state, line, panel, textX);

        var text = line.CurrentText;
        var y = DialogueLayout.TextY(panel);
        foreach (var (start, length) in DialogueLayout.Wrap(text, scale == DialogueLayout.PortraitScale ? DialogueLayout.TextChars : DialogueLayout.RemarkChars))
        {
            var shown = Math.Min(length, talk.Shown - start);
            if (shown <= 0) break;
            skin.Body(text.Substring(start, shown), textX, y, DialogueLayout.TextPx, DialogueLayout.TextAdvance, UiSkin.Ink);
            y += DialogueLayout.LineStep;
        }
    }

    private void DrawPlate(GameState state, DialogueState line, UiRect panel, int textX)
    {
        var nameW = UiSkin.TextWidth(line.Speaker, NameScale);
        // The badge nobody at school may see is only on your own name, and only you can see that.
        var badge = line.Who == SceneCast.You || line.Who == SceneCast.Partner ? BadgeSize + 6 : 0;
        var plate = DialogueLayout.Plate(panel, textX, badge + nameW + 20 + line.Role.Length * RoleAdvance);
        skin.WoodPlate(plate);
        var x = plate.X + 24;
        if (badge > 0) skin.Act1Icon(Act1Atlas.UiMayorsStarBadge, x - 4, plate.CenterY - BadgeSize / 2, BadgeSize, BadgeSize);
        x += badge;
        skin.Text(line.Speaker, x + 3, plate.Y + 14, NameScale, UiSkin.Ink * 0.7f);
        skin.Text(line.Speaker, x, plate.Y + 11, NameScale, UiSkin.Cream);
        skin.Body(line.Role, x + nameW + 16, plate.Y + 16, RolePx, RoleAdvance, UiSkin.Parchment);
    }

    private void DrawChoices(DialogueState line, int hovered)
    {
        for (var i = 0; i < line.Choices.Count; i++)
        {
            var card = DialogueLayout.Choice(i, line.Choices.Count);
            var picked = i == line.ChoiceIndex;
            skin.TooltipCard(card, picked);
            var number = new UiRect(card.X + 12, card.Y + 11, 24, 24);
            skin.Fill(number, picked ? UiSkin.Confirm : UiSkin.WoodDark);
            skin.Body($"{i + 1}", number.X + 7, number.Y + 4, HintPx, HintAdvance, UiSkin.Cream);
            skin.Body(line.Choices[i], card.X + DialogueLayout.ChoiceTextX, card.Y + 13, DialogueLayout.ChoicePx, DialogueLayout.ChoiceAdvance, i == hovered ? UiSkin.Confirm : UiSkin.Ink);
        }
    }

    private void DrawHint(UiRect panel, string hint, Color color, int right = 0) =>
        skin.Body(hint, panel.Right - 28 - right - hint.Length * HintAdvance, panel.Bottom - 40, HintPx, HintAdvance, color);

    private void DrawArrow(int x, int y)
    {
        for (var row = 0; row < 4; row++) skin.Fill(x - 8 + row * 2, y + row * 3, 16 - row * 4, 3, UiSkin.Confirm);
    }

    /// <summary>Evening falls over the bottom of the picture, so the words stand out from any room behind them.</summary>
    private void Shade()
    {
        const int top = 560, step = 8;
        const float darkest = 0.62f;
        var view = skin.View.Covered;
        for (var y = top; y < view.Bottom; y += step)
            skin.Fill(view.X, y, view.W, Math.Min(step, view.Bottom - y), UiSkin.Ink * (darkest * Math.Min(1f, (y - top) / (float)(DialogueLayout.Panel.Y - top))));
    }

    private static string Key(GameSettings settings, GameAction action) => settings.KeyName(action) is var key && key is "LeftShift" or "RightShift" ? "Shift" : key;
}
