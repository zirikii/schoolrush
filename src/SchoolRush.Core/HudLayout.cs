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
    public const int HotbarSlot = 56;
    public const int HotbarGap = 6;
    public const int StudentRow = 56;
    public const int StudentTipOffset = 28;
    public const int MenuTabSize = 48;

    public static UiRect FullView(int width = DesignWidth, int height = DesignHeight) =>
        new(0, 0, width, height);

    public static UiRect RaceBanner(int width = DesignWidth) =>
        new(width / 2 - 280, SafeInset, 560, 40);

    public static UiRect ClockBox(int width = DesignWidth) =>
        new(width - SafeInset - 176, SafeInset, 176, 72);

    public static UiRect GoldChip(int width = DesignWidth)
    {
        var clock = ClockBox(width);
        return new(clock.X, clock.Bottom + 6, 84, 28);
    }

    public static UiRect PrestigeChip(int width = DesignWidth)
    {
        var clock = ClockBox(width);
        return new(clock.Right - 86, clock.Bottom + 6, 86, 28);
    }

    public static UiRect EnergyBar(int width = DesignWidth, int height = DesignHeight) =>
        new(width - SafeInset - 22, height - SafeInset - 168, 18, 132);

    public static UiRect StressBar(int width = DesignWidth, int height = DesignHeight) =>
        new(width - SafeInset - 50, height - SafeInset - 168, 18, 132);

    public static UiRect EnergyIcon(int width = DesignWidth, int height = DesignHeight)
    {
        var bar = EnergyBar(width, height);
        return new(bar.X - 1, bar.Y - 22, 20, 20);
    }

    public static UiRect StressIcon(int width = DesignWidth, int height = DesignHeight)
    {
        var bar = StressBar(width, height);
        return new(bar.X - 1, bar.Y - 22, 20, 20);
    }

    public static UiRect Hotbar(int slotCount, int width = DesignWidth, int height = DesignHeight)
    {
        var count = Math.Max(1, slotCount);
        var w = count * HotbarSlot + (count - 1) * HotbarGap + 24;
        return new(width / 2 - w / 2, height - SafeInset - HotbarSlot - 16, w, HotbarSlot + 16);
    }

    public static UiRect HotbarSlotAt(UiRect bar, int index) =>
        new(bar.X + 12 + index * (HotbarSlot + HotbarGap), bar.Y + 8, HotbarSlot, HotbarSlot);

    public static UiRect LayoutToolbar(int inventoryCount = 0, int width = DesignWidth, int height = DesignHeight)
    {
        var y = height - SafeInset - 56;
        if (inventoryCount > 0) y -= HotbarSlot + 24;
        return new(width / 2 - 176, y, 352, 56);
    }

    public static UiRect RotateButton(int inventoryCount = 0, int width = DesignWidth, int height = DesignHeight)
    {
        var bar = LayoutToolbar(inventoryCount, width, height);
        return new(bar.X + 12, bar.Y + 12, 120, 32);
    }

    public static UiRect BellButton(int inventoryCount = 0, int width = DesignWidth, int height = DesignHeight)
    {
        var bar = LayoutToolbar(inventoryCount, width, height);
        return new(bar.X + 140, bar.Y + 12, 200, 32);
    }

    public static UiRect DialogueBox(int width = DesignWidth, int height = DesignHeight) =>
        new(SafeInset, height - SafeInset - 96, 392, 96);

    public static UiRect PlayerRoomFocus(int width = DesignWidth, int height = DesignHeight) =>
        new(width / 2 - 280, height / 2 - 140, 280, 220);

    public static UiRect TutorialTooltip(int anchorX, int anchorY, int textWidth, int width = DesignWidth, int height = DesignHeight)
    {
        var w = Math.Clamp(textWidth + 36, 220, 360);
        const int h = 80;
        var x = anchorX + 22;
        if (x + w > width - SafeInset) x = anchorX - w - 22;
        x = Math.Clamp(x, SafeInset, width - SafeInset - w);
        var y = anchorY - h - 12;
        if (y < SafeInset + 40) y = Math.Min(height - SafeInset - h, anchorY + 20);
        y = Math.Clamp(y, SafeInset, height - SafeInset - h);
        return new(x, y, w, h);
    }

    public static UiRect TutorialDismiss(UiRect tip) =>
        new(tip.Right - 22, tip.Y + 6, 16, 16);

    public static UiRect ToastBanner(int width = DesignWidth) =>
        new(width / 2 - 240, 60, 480, 32);

    public static UiRect MenuWindow(int width = DesignWidth, int height = DesignHeight) =>
        new(width / 2 - 460, height / 2 - 292, 920, 600);

    public static UiRect MenuTab(int index, int width = DesignWidth, int height = DesignHeight)
    {
        var menu = MenuWindow(width, height);
        return new(menu.X + 20 + index * (MenuTabSize + 6), menu.Y - 18, MenuTabSize, MenuTabSize);
    }

    public static UiRect MenuTabTooltip(int index, int width = DesignWidth, int height = DesignHeight)
    {
        var tab = MenuTab(index, width, height);
        const int w = 88;
        const int h = 28;
        var x = Math.Clamp(tab.CenterX - w / 2, SafeInset, width - SafeInset - w);
        var y = Math.Max(SafeInset, tab.Y - h - 4);
        return new(x, y, w, h);
    }

    public static UiRect MenuBody(int width = DesignWidth, int height = DesignHeight)
    {
        var menu = MenuWindow(width, height);
        return new(menu.X + 24, menu.Y + 44, menu.W - 48, menu.H - 108);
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
        new(width / 2 - 340, 96, 680, 148);

    public static UiRect WorldTooltip(int cursorX, int cursorY, int textWidth, int width = DesignWidth, int height = DesignHeight)
    {
        var w = Math.Clamp(textWidth + 20, 120, 360);
        const int h = 60;
        var x = Math.Clamp(cursorX + 18, SafeInset, width - SafeInset - w);
        var y = Math.Clamp(cursorY + 18, SafeInset, height - SafeInset - h);
        return new(x, y, w, h);
    }

    public static UiRect MeterHoverLabel(UiRect bar, int width = DesignWidth) =>
        new(Math.Max(SafeInset, bar.X - 92), bar.Y + 8, 86, 28);

    public static int PlayZoom(GamePhase phase) => phase switch
    {
        GamePhase.Title or GamePhase.Layout or GamePhase.Period or GamePhase.Rotation or GamePhase.Exam or GamePhase.Finale => Constants.RenderScale,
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
            LayoutToolbar(0, width, height),
            DialogueBox(width, height)
        };
        var view = FullView(width, height);
        foreach (var widget in widgets)
        {
            if (widget.X < 0 || widget.Y < 0 || widget.Right > view.W || widget.Bottom > view.H) return false;
        }
        if (RaceBanner(width).Overlaps(ClockBox(width))) return false;
        if (EnergyBar(width, height).Overlaps(Hotbar(4, width, height))) return false;
        if (StressBar(width, height).Overlaps(Hotbar(4, width, height))) return false;
        if (DialogueBox(width, height).Overlaps(LayoutToolbar(0, width, height))) return false;
        if (DialogueBox(width, height).Overlaps(LayoutToolbar(2, width, height))) return false;
        if (DialogueBox(width, height).Overlaps(Hotbar(4, width, height))) return false;
        if (DialogueBox(width, height).Overlaps(PlayerRoomFocus(width, height))) return false;
        if (ClockBox(width).Overlaps(GoldChip(width))) return false;
        if (ClockBox(width).Overlaps(PrestigeChip(width))) return false;
        if (GoldChip(width).Overlaps(PrestigeChip(width))) return false;
        if (ToastBanner(width).Overlaps(ClockBox(width))) return false;
        if (ToastBanner(width).Overlaps(RaceBanner(width))) return false;
        if (ClockBox(width).W > 200 || ClockBox(width).H > 72) return false;
        if (DialogueBox(width, height).X > SafeInset + 8) return false;
        if (DialogueBox(width, height).Bottom < height - SafeInset - 8) return false;
        return true;
    }
}
