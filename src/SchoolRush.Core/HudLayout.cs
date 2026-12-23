namespace SchoolRush.Core;

public readonly record struct UiRect(int X, int Y, int W, int H)
{
    public int Right => X + W;
    public int Bottom => Y + H;
    public int CenterX => X + W / 2;
    public int CenterY => Y + H / 2;

    public bool Contains(int px, int py) => px >= X && py >= Y && px < X + W && py < Y + H;

    public UiRect Inset(int amount) => new(X + amount, Y + amount, Math.Max(0, W - amount * 2), Math.Max(0, H - amount * 2));

    public bool Overlaps(UiRect other) =>
        X < other.Right && Right > other.X && Y < other.Bottom && Bottom > other.Y;
}

public static class HudLayout
{
    public const int DesignWidth = 1600;
    public const int DesignHeight = 960;
    public const int SafeInset = 16;
    public const int TabCount = 8;
    public const int HotbarSlot = 64;
    public const int HotbarGap = 8;
    public const int StudentRow = 50;
    public const int StudentTipOffset = 24;

    public static UiRect FullView(int width = DesignWidth, int height = DesignHeight) =>
        new(0, 0, width, height);

    public static UiRect RaceBanner(int width = DesignWidth) =>
        new(width / 2 - 340, SafeInset, 680, 40);

    public static UiRect ClockBox(int width = DesignWidth) =>
        new(width - SafeInset - 268, SafeInset, 268, 108);

    public static UiRect EnergyBar(int width = DesignWidth, int height = DesignHeight) =>
        new(width - SafeInset - 36, height - SafeInset - 196, 28, 168);

    public static UiRect StressBar(int width = DesignWidth, int height = DesignHeight) =>
        new(width - SafeInset - 76, height - SafeInset - 196, 28, 168);

    public static UiRect GoldChip(int width = DesignWidth) =>
        new(width - SafeInset - 268, SafeInset + 124, 128, 32);

    public static UiRect PrestigeChip(int width = DesignWidth) =>
        new(width - SafeInset - 132, SafeInset + 124, 132, 32);

    public static UiRect Hotbar(int slotCount, int width = DesignWidth, int height = DesignHeight)
    {
        var count = Math.Max(1, slotCount);
        var w = count * HotbarSlot + (count - 1) * HotbarGap + 16;
        return new(width / 2 - w / 2, height - SafeInset - HotbarSlot - 12, w, HotbarSlot + 12);
    }

    public static UiRect HotbarSlotAt(UiRect bar, int index) =>
        new(bar.X + 8 + index * (HotbarSlot + HotbarGap), bar.Y + 4, HotbarSlot, HotbarSlot);

    public static UiRect LayoutToolbar(int width = DesignWidth, int height = DesignHeight) =>
        new(width / 2 - 210, height - SafeInset - 168, 420, 52);

    public static UiRect RotateButton(int width = DesignWidth, int height = DesignHeight)
    {
        var bar = LayoutToolbar(width, height);
        return new(bar.X + 12, bar.Y + 8, 140, 36);
    }

    public static UiRect BellButton(int width = DesignWidth, int height = DesignHeight)
    {
        var bar = LayoutToolbar(width, height);
        return new(bar.X + 168, bar.Y + 8, 240, 36);
    }

    public static UiRect DialogueBox(int width = DesignWidth, int height = DesignHeight) =>
        new(width / 2 - 340, height - SafeInset - 292, 680, 88);

    public static UiRect TutorialBanner(int width = DesignWidth) =>
        new(width / 2 - 360, 108, 720, 36);

    public static UiRect ToastBanner(int width = DesignWidth) =>
        new(width / 2 - 280, 64, 560, 32);

    public static UiRect MenuWindow(int width = DesignWidth, int height = DesignHeight) =>
        new(width / 2 - 460, height / 2 - 300, 920, 600);

    public static UiRect MenuTab(int index, int width = DesignWidth, int height = DesignHeight)
    {
        var menu = MenuWindow(width, height);
        var tabW = (menu.W - 32) / TabCount;
        return new(menu.X + 16 + index * tabW, menu.Y + 16, tabW - 4, 36);
    }

    public static UiRect MenuBody(int width = DesignWidth, int height = DesignHeight)
    {
        var menu = MenuWindow(width, height);
        return new(menu.X + 24, menu.Y + 64, menu.W - 48, menu.H - 120);
    }

    public static UiRect MenuClose(int width = DesignWidth, int height = DesignHeight)
    {
        var menu = MenuWindow(width, height);
        return new(menu.X + menu.W - 140, menu.Bottom - 48, 116, 32);
    }

    public static UiRect MenuQuit(int width = DesignWidth, int height = DesignHeight)
    {
        var menu = MenuWindow(width, height);
        return new(menu.X + 24, menu.Bottom - 48, 160, 32);
    }

    public static UiRect ExamModal(int width = DesignWidth, int height = DesignHeight) =>
        new(width / 2 - 480, height / 2 - 236, 960, 472);

    public static UiRect ExamCard(int index, int width = DesignWidth, int height = DesignHeight)
    {
        var modal = ExamModal(width, height);
        return new(modal.X + 24 + index * 304, modal.Y + 188, 292, 168);
    }

    public static UiRect ExamReroll(int width = DesignWidth, int height = DesignHeight)
    {
        var modal = ExamModal(width, height);
        return new(modal.X + 24, modal.Bottom - 64, 160, 40);
    }

    public static UiRect ExamGadget(int width = DesignWidth, int height = DesignHeight)
    {
        var modal = ExamModal(width, height);
        return new(modal.X + 200, modal.Bottom - 64, 160, 40);
    }

    public static UiRect ExamNext(int width = DesignWidth, int height = DesignHeight)
    {
        var modal = ExamModal(width, height);
        return new(modal.Right - 284, modal.Bottom - 64, 260, 40);
    }

    public static UiRect FinaleModal(int width = DesignWidth, int height = DesignHeight) =>
        new(width / 2 - 320, height / 2 - 140, 640, 280);

    public static UiRect FinaleNext(int width = DesignWidth, int height = DesignHeight)
    {
        var modal = FinaleModal(width, height);
        return new(modal.CenterX - 140, modal.Bottom - 64, 280, 44);
    }

    public static UiRect RotationBanner(int width = DesignWidth) =>
        new(width / 2 - 340, 168, 680, 148);

    public static UiRect WorldTooltip(int cursorX, int cursorY, int textWidth, int width = DesignWidth, int height = DesignHeight)
    {
        var w = Math.Clamp(textWidth + 20, 120, 360);
        const int h = 52;
        var x = Math.Clamp(cursorX + 18, SafeInset, width - SafeInset - w);
        var y = Math.Clamp(cursorY + 18, SafeInset, height - SafeInset - h);
        return new(x, y, w, h);
    }

    public static int PlayZoom(GamePhase phase) => phase switch
    {
        GamePhase.Title or GamePhase.Layout or GamePhase.Period or GamePhase.Rotation or GamePhase.Exam or GamePhase.Finale => 4,
        _ => throw new ArgumentOutOfRangeException(nameof(phase), phase, null)
    };

    public static bool HudWidgetsFitAndAvoidOverlap(int width = DesignWidth, int height = DesignHeight)
    {
        var widgets = new[]
        {
            RaceBanner(width),
            ClockBox(width),
            GoldChip(width),
            PrestigeChip(width),
            EnergyBar(width, height),
            StressBar(width, height),
            Hotbar(6, width, height),
            LayoutToolbar(width, height)
        };
        var view = FullView(width, height);
        foreach (var widget in widgets)
        {
            if (widget.X < 0 || widget.Y < 0 || widget.Right > view.W || widget.Bottom > view.H) return false;
        }
        if (RaceBanner(width).Overlaps(ClockBox(width))) return false;
        if (EnergyBar(width, height).Overlaps(Hotbar(4, width, height))) return false;
        if (StressBar(width, height).Overlaps(Hotbar(4, width, height))) return false;
        if (RaceBanner(width).Overlaps(ClockBox(width))) return false;
        if (DialogueBox(width, height).Overlaps(LayoutToolbar(width, height))) return false;
        if (ClockBox(width).Overlaps(GoldChip(width))) return false;
        if (ClockBox(width).Overlaps(PrestigeChip(width))) return false;
        if (ToastBanner(width).Overlaps(ClockBox(width))) return false;
        if (ToastBanner(width).Overlaps(RaceBanner(width))) return false;
        if (ToastBanner(width).Overlaps(TutorialBanner(width))) return false;
        return true;
    }
}
