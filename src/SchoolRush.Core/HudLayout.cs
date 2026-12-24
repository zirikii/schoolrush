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
    public const int TabCount = 6;
    public const int HotbarSlot = 56;
    public const int HotbarGap = 6;
    public const int MenuTabSize = 48;
    /// <summary>How many sprite rows a face picture shows: hair down to the collar.</summary>
    public const int FaceRows = 36;

    public static UiRect FullView(int width = DesignWidth, int height = DesignHeight) =>
        new(0, 0, width, height);

    public static UiRect VitalsPanel(int width = DesignWidth)
    {
        _ = width;
        return new(SafeInset, SafeInset, 260, 102);
    }

    /// <summary>The student ID with the player's face and alias, beside the vitals.</summary>
    public static UiRect StudentId(int width = DesignWidth)
    {
        var vitals = VitalsPanel(width);
        return new(vitals.Right + 8, SafeInset, 236, vitals.H);
    }

    public static UiRect ObjectivePin(int width = DesignWidth)
    {
        var vitals = VitalsPanel(width);
        return new(SafeInset, vitals.Bottom + 8, 340, 74);
    }

    public static UiRect ClockPlaque(int width = DesignWidth) =>
        new(width - SafeInset - 220, SafeInset, 220, 78);

    public static UiRect MoneyChip(int width = DesignWidth)
    {
        var clock = ClockPlaque(width);
        return new(clock.X, clock.Bottom + 6, 106, 30);
    }

    public static UiRect ClueChip(int width = DesignWidth)
    {
        var clock = ClockPlaque(width);
        return new(clock.Right - 108, clock.Bottom + 6, 108, 30);
    }

    public static UiRect ToastBanner(int width = DesignWidth) =>
        new(width / 2 - 270, SafeInset, 540, 38);

    public static UiRect Hotbar(int slotCount = 5, int width = DesignWidth, int height = DesignHeight)
    {
        var count = Math.Max(1, slotCount);
        var w = count * HotbarSlot + (count - 1) * HotbarGap + 24;
        return new(width / 2 - w / 2, height - SafeInset - HotbarSlot - 16, w, HotbarSlot + 16);
    }

    /// <summary>The line of fight controls above the gadgets.</summary>
    public static UiRect FightControls => new(DesignWidth / 2 - 440, DesignHeight - 122, 880, 30);

    public static UiRect HotbarSlotAt(UiRect bar, int index) =>
        new(bar.X + 12 + index * (HotbarSlot + HotbarGap), bar.Y + 8, HotbarSlot, HotbarSlot);

    public static UiRect InteractPill(int width = DesignWidth, int height = DesignHeight)
    {
        var bar = Hotbar(5, width, height);
        return new(width / 2 - 190, bar.Y - 40, 380, 32);
    }

    public static UiRect DialogueBox(int width = DesignWidth, int height = DesignHeight) =>
        new(width / 2 - 420, height - SafeInset - 154, 840, 146);

    public static UiRect MenuWindow(int width = DesignWidth, int height = DesignHeight) =>
        new(width / 2 - 480, height / 2 - 300, 960, 610);

    public static UiRect MenuTab(int index, int width = DesignWidth, int height = DesignHeight)
    {
        var menu = MenuWindow(width, height);
        return new(menu.X + 20 + index * (MenuTabSize + 8), menu.Y - 22, MenuTabSize, MenuTabSize);
    }

    public static UiRect MenuTabTooltip(int index, int width = DesignWidth, int height = DesignHeight)
    {
        var tab = MenuTab(index, width, height);
        const int w = 112;
        const int h = 28;
        var x = Math.Clamp(tab.CenterX - w / 2, SafeInset, width - SafeInset - w);
        var y = Math.Max(SafeInset, tab.Y - h - 4);
        return new(x, y, w, h);
    }

    public static UiRect MenuBody(int width = DesignWidth, int height = DesignHeight)
    {
        var menu = MenuWindow(width, height);
        return new(menu.X + 24, menu.Y + 42, menu.W - 48, menu.H - 110);
    }

    public static UiRect MenuSave(int width = DesignWidth, int height = DesignHeight)
    {
        var menu = MenuWindow(width, height);
        return new(menu.X + 24, menu.Bottom - 54, 150, 36);
    }

    public static UiRect MenuTitle(int width = DesignWidth, int height = DesignHeight)
    {
        var menu = MenuWindow(width, height);
        return new(menu.X + 186, menu.Bottom - 54, 150, 36);
    }

    public static UiRect MenuCustomize(int width = DesignWidth, int height = DesignHeight)
    {
        var menu = MenuWindow(width, height);
        return new(menu.X + 348, menu.Bottom - 54, 170, 36);
    }

    public static UiRect MenuClose(int width = DesignWidth, int height = DesignHeight)
    {
        var menu = MenuWindow(width, height);
        return new(menu.Right - 144, menu.Bottom - 54, 120, 36);
    }

    public static bool HudWidgetsFitAndAvoidOverlap(int width = DesignWidth, int height = DesignHeight)
    {
        var bounds = FullView(width, height);
        var widgets = new[]
        {
            VitalsPanel(width),
            StudentId(width),
            ObjectivePin(width),
            ClockPlaque(width),
            MoneyChip(width),
            ClueChip(width),
            ToastBanner(width),
            Hotbar(5, width, height),
            InteractPill(width, height)
        };
        foreach (var w in widgets)
        {
            if (w.X < bounds.X || w.Y < bounds.Y || w.Right > bounds.Right || w.Bottom > bounds.Bottom)
                return false;
        }
        for (var i = 0; i < widgets.Length; i++)
        {
            for (var j = i + 1; j < widgets.Length; j++)
            {
                if (widgets[i].Overlaps(widgets[j])) return false;
            }
        }
        return true;
    }
}
