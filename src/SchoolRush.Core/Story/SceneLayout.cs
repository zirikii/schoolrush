namespace SchoolRush.Core;

/// <summary>Where everything sits while a story scene plays, on the 1600x960 HUD canvas.</summary>
public static class SceneLayout
{
    public const int ToastChars = 53;
    public const int ChiefScale = 12;
    public const int SelfScale = 4;
    public const string SkipText = "[Backspace] Skip scene";

    private const int Width = HudLayout.DesignWidth;
    private const int Inset = HudLayout.SafeInset;

    /// <summary>The goal moves to the bottom when what it asks for is high in the picture, so it does not cover it.</summary>
    public static bool GoalSitsLow(GameState state) => SceneDirector.TalkTargets(state).Any(a => a.Y < 3.2f);

    public static UiRect Goal(bool low) => new(Width / 2 - 400, low ? HudLayout.DesignHeight - Inset - 44 : Inset, 800, 44);
    /// <summary>The bar a player taps along to, under the goal that explains it.</summary>
    public static UiRect Rhythm => new(Width / 2 - 330, Goal(low: false).Bottom + 5, 660, 24);
    public static UiRect Suspicion => new(Inset, Inset, 340, 44);
    public static UiRect SkipHint => new(Width - Inset - 210, Inset, 210, 36);
    /// <summary>High in the picture, or on the corkboard under its notes, beside where the answers hang.</summary>
    public static UiRect Caption(SceneBackdrop backdrop) => backdrop switch
    {
        SceneBackdrop.World => new(Width / 2 - 330, 92, 660, 66),
        SceneBackdrop.VideoCall => new(CallScreen.X + 130, 92, 660, 66),
        SceneBackdrop.CaseBoard => new(130, 560, 660, 66),
        _ => throw new ArgumentOutOfRangeException(nameof(backdrop), backdrop, null)
    };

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
    public static UiRect BoardStar => new(Width / 2 - 48, 430, 96, 96);

    /// <summary>On a call the toast lies on the Chief's desk, so it does not cover her face.</summary>
    public static UiRect Toast(SceneBackdrop backdrop) =>
        backdrop == SceneBackdrop.VideoCall ? new(CallScreen.X + 20, CallScreen.Bottom - 42, 446, 38) : new(Width - Inset - 446, 60, 446, 38);

    /// <summary>A photo held up above the talk, clear of its answers.</summary>
    public static UiRect Photo => new(960, 104, 400, 432);
    public static UiRect PhotoOnTheLeft => Photo with { X = Width - Photo.Right };

    /// <summary>The photo goes on the right, unless that hides somebody the left would not.</summary>
    public static UiRect PhotoClearOf(GameState state)
    {
        if (state.Scene is not { Backdrop: SceneBackdrop.World } scene) return Photo;
        var people = scene.Actors.Where(a => a.Look.Sheet is not (CastSheet.SetPiece or CastSheet.Unseen)).Select(a => (a.X, a.Y))
            .Concat(state.Players.Where(p => p.Zone == state.LocalPlayer.Zone).Select(p => (X: p.WorldX, Y: p.WorldY)))
            .Select(p => WorldCamera.OnScreen(state, WorldGeometry.ActorRect(p.X, p.Y))).ToList();
        return people.Count(PhotoOnTheLeft.Overlaps) < people.Count(Photo.Overlaps) ? PhotoOnTheLeft : Photo;
    }

    /// <summary>The goodbye photo fills the screen above the talk.</summary>
    public static UiRect GroupPhoto => new(Width / 2 - 500, 44, 1000, 640);

    public static UiRect CallScreen => new(290, 34, 1020, 644);

    /// <summary>The Chief sits to the left of the picture, because the answers come up on the right.</summary>
    public static UiRect CallChief
    {
        get
        {
            const int w = WorldGeometry.ActorWidth * ChiefScale;
            const int h = HudLayout.FaceRows * ChiefScale;
            return new(CallScreen.X + 128, CallScreen.Bottom - 40 - h, w, h);
        }
    }

    /// <summary>The little pictures of the players themselves, in the corner of the call.</summary>
    public static UiRect CallSelf(int playerId)
    {
        const int w = WorldGeometry.ActorWidth * SelfScale + 24;
        const int h = HudLayout.FaceRows * SelfScale + 8;
        return new(CallScreen.Right - 24 - w, CallScreen.Y + 24 + playerId * (h + 16), w, h);
    }
}
