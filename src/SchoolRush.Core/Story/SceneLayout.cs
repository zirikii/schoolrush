namespace SchoolRush.Core;

/// <summary>Where everything sits while a story scene plays, on the 1600x960 HUD canvas.</summary>
public static class SceneLayout
{
    public const int PortraitScale = 3;
    public const int TalkTextX = 134;
    public const int TalkTextY = 62;
    public const int TalkChars = 84;
    public const int TalkLines = 3;
    public const int ChoiceTextX = 38;
    public const int ChoiceChars = 50;
    public const int ToastChars = 53;
    public const int ChiefScale = 12;
    public const int SelfScale = 4;
    public const string SkipText = "[Backspace] Skip scene";

    private const int ChoiceH = 42;
    private const int ChoiceStep = 46;
    private const int Width = HudLayout.DesignWidth;
    private const int Inset = HudLayout.SafeInset;

    /// <summary>The talk moves to the top of the screen for someone standing low in the picture, so it does not cover them.</summary>
    public static bool TalksOnTop(GameState state) =>
        state.Scene is { Backdrop: SceneBackdrop.World } && state.LocalPlayer.WorldY > WillowCreekWorld.GetZone(state.LocalPlayer.Zone).Height * 0.72f;

    public static UiRect Talk(bool onTop)
    {
        const int h = 158;
        return HudLayout.DialogueBox() with { Y = onTop ? Inset : HudLayout.DesignHeight - Inset - h, H = h };
    }

    public static UiRect TalkPortrait(UiRect talk) =>
        new(talk.X + 14, talk.Y + 15, WorldGeometry.ActorWidth * PortraitScale + 8, HudLayout.FaceRows * PortraitScale + 8);

    /// <summary>Choices stack above the talk, or below it when it is at the top.</summary>
    public static UiRect Choice(int index, int count, bool onTop)
    {
        var talk = Talk(onTop);
        var first = onTop ? talk.Bottom + 6 : talk.Y - 2 - count * ChoiceStep;
        const int w = ChoiceTextX + ChoiceChars * 8 + 14;
        return new(talk.Right - w, first + index * ChoiceStep, w, ChoiceH);
    }

    /// <summary>The goal moves to the bottom when what it asks for is high in the picture, so it does not cover it.</summary>
    public static bool GoalSitsLow(GameState state) => SceneDirector.TalkTargets(state).Any(a => a.Y < 3.2f);

    public static UiRect Goal(bool low) => new(Width / 2 - 400, low ? HudLayout.DesignHeight - Inset - 44 : Inset, 800, 44);
    /// <summary>The bar a player taps along to, under the goal that explains it.</summary>
    public static UiRect Rhythm => new(Width / 2 - 330, Goal(low: false).Bottom + 5, 660, 24);
    public static UiRect Suspicion => new(Inset, Inset, 340, 44);
    public static UiRect SkipHint => new(Width - Inset - 210, Inset, 210, 36);
    public static UiRect Caption(bool onTop, SceneBackdrop backdrop = SceneBackdrop.World) =>
        new(Width / 2 - 330, backdrop == SceneBackdrop.CaseBoard ? BoardStar.Bottom + 14 : onTop ? Talk(true).Bottom + 16 : 92, 660, 66);

    public const int NarrationChars = 84;
    public const int NarrationStep = 32;

    /// <summary>The black bars above and below a filmed part of a scene. What the storyteller says goes in the lower one.</summary>
    public static UiRect FilmBar(bool top) => top ? new(0, 0, Width, 56) : new(0, HudLayout.DesignHeight - 128, Width, 128);

    /// <summary>The narration broken into as few lines as it takes, all about as long as each other.</summary>
    public static IReadOnlyList<string> NarrationLines(string text)
    {
        var lines = Wrapped(text, NarrationChars);
        for (var width = NarrationChars - 1; width > 0 && Wrapped(text, width) is var tighter && tighter.Count == lines.Count && tighter.All(l => l.Length <= width); width--) lines = tighter;
        return lines;
    }

    private static List<string> Wrapped(string text, int width)
    {
        var lines = new List<string> { "" };
        foreach (var word in text.Split(' '))
        {
            if (lines[^1].Length + word.Length + 1 > width) lines.Add("");
            lines[^1] = lines[^1].Length == 0 ? word : $"{lines[^1]} {word}";
        }
        return lines;
    }

    public const int SuspectScale = 5;

    /// <summary>The four faces pinned along the top of the corkboard, none of them quite level.</summary>
    public static UiRect Suspect(int index)
    {
        const int w = WorldGeometry.ActorWidth * SuspectScale + 36;
        const int h = HudLayout.FaceRows * SuspectScale + 72;
        return new(Width / 2 - 510 + index * 340 - w / 2, 60 + index % 2 * 22 - index / 2 * 10, w, h);
    }

    /// <summary>Where the strings from every face meet.</summary>
    public static UiRect BoardStar => new(Width / 2 - 48, 446, 96, 96);

    /// <summary>In the corner the talk leaves free. On a call the toast lies on the Chief's desk, so it does not cover her face.</summary>
    public static UiRect Toast(SceneBackdrop backdrop, bool onTop = false) =>
        backdrop == SceneBackdrop.VideoCall ? new(Width / 2 - 270, CallScreen.Bottom - 39, 540, 38) : new(Width - Inset - 446, onTop ? HudLayout.DesignHeight - Inset - 88 : 60, 446, 38);

    /// <summary>A photo held up beside the talk, clear of its answers.</summary>
    public static UiRect Photo(bool onTop) => new(960, onTop ? 330 : 200, 400, 432);

    public static UiRect CallScreen => new(290, 60, 1020, 680);

    public static UiRect CallChief
    {
        get
        {
            const int w = WorldGeometry.ActorWidth * ChiefScale;
            const int h = HudLayout.FaceRows * ChiefScale;
            return new(CallScreen.CenterX - w / 2, CallScreen.Bottom - 40 - h, w, h);
        }
    }

    /// <summary>The little pictures of the players themselves, in the corner of the call.</summary>
    public static UiRect CallSelf(int playerId)
    {
        const int w = WorldGeometry.ActorWidth * SelfScale + 24;
        const int h = HudLayout.FaceRows * SelfScale + 8;
        return new(CallScreen.Right - 20 - w - playerId * (w + 16), CallScreen.Bottom - 66 - h, w, h);
    }
}
