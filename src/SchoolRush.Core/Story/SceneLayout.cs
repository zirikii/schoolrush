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

    /// <summary>What people say is always at the bottom of the screen. The picture moves up for it instead: see <see cref="Lift"/>.</summary>
    public static UiRect Talk
    {
        get
        {
            const int h = 158;
            return HudLayout.DialogueBox() with { Y = HudLayout.DesignHeight - Inset - h, H = h };
        }
    }

    /// <summary>
    /// How far to move the camera down, in game pixels, so that the talk covers neither the player, the people around
    /// them, nor whoever is speaking. It holds for the whole scene, so the picture does not bob between lines.
    /// </summary>
    public static float Lift(GameState state, float cameraY)
    {
        const float company = 6f, nameplate = 16f, most = 104f;
        if (state.Scene is not { Backdrop: SceneBackdrop.World } scene) return 0f;
        var player = state.LocalPlayer;
        var speaker = RpgSimulation.GetDialogue(state, state.LocalPlayerId)?.Speaker;
        var lowest = scene.Actors
            .Where(a => a.Look.Sheet != CastSheet.Unseen && (a.Name == speaker || SceneStage.Distance(player, a.X, a.Y) <= company))
            .Select(a => a.Y).Append(player.WorldY).Max();
        var clear = Talk.Y * (float)Constants.LogicalHeight / HudLayout.DesignHeight;
        return Math.Clamp((lowest + 0.5f) * WorldGeometry.Tile + nameplate - cameraY - clear, 0f, most);
    }

    public static UiRect TalkPortrait(UiRect talk) =>
        new(talk.X + 14, talk.Y + 15, WorldGeometry.ActorWidth * PortraitScale + 8, HudLayout.FaceRows * PortraitScale + 8);

    /// <summary>Choices stack above the talk.</summary>
    public static UiRect Choice(int index, int count)
    {
        const int w = ChoiceTextX + ChoiceChars * 8 + 14;
        return new(Talk.Right - w, Talk.Y - 2 - (count - index) * ChoiceStep, w, ChoiceH);
    }

    /// <summary>The goal moves to the bottom when what it asks for is high in the picture, so it does not cover it.</summary>
    public static bool GoalSitsLow(GameState state) => SceneDirector.TalkTargets(state).Any(a => a.Y < 3.2f);

    public static UiRect Goal(bool low) => new(Width / 2 - 400, low ? HudLayout.DesignHeight - Inset - 44 : Inset, 800, 44);
    /// <summary>The bar a player taps along to, under the goal that explains it.</summary>
    public static UiRect Rhythm => new(Width / 2 - 330, Goal(low: false).Bottom + 5, 660, 24);
    public static UiRect Suspicion => new(Inset, Inset, 340, 44);
    public static UiRect SkipHint => new(Width - Inset - 210, Inset, 210, 36);
    public static UiRect Caption(SceneBackdrop backdrop = SceneBackdrop.World) =>
        new(Width / 2 - 330, backdrop == SceneBackdrop.CaseBoard ? BoardStar.Bottom + 14 : 92, 660, 66);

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

    /// <summary>In the top right corner. On a call the toast lies on the Chief's desk, so it does not cover her face.</summary>
    public static UiRect Toast(SceneBackdrop backdrop) =>
        backdrop == SceneBackdrop.VideoCall ? new(Width / 2 - 270, CallScreen.Bottom - 39, 540, 38) : new(Width - Inset - 446, 60, 446, 38);

    /// <summary>A photo held up beside the talk, clear of its answers.</summary>
    public static UiRect Photo => new(960, 200, 400, 432);

    /// <summary>The goodbye photo fills the screen above the talk.</summary>
    public static UiRect GroupPhoto => new(Width / 2 - 500, 110, 1000, 640);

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
