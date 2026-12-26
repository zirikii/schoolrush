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
    /// <summary>How far apart the letters of body text and of button labels are.</summary>
    public const int BodyAdvance = 8;
    public const int LabelAdvance = 14;
    public const int PageTitleIndent = 42;
    public const int HeadingIndent = 40;
    private const int SettingHeadingHeight = 22;
    private const int SettingRowStep = 38;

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

    /// <summary>
    /// The student planner's badge under the money and the clues: how much of today is done, and how grades, the garden
    /// and the band are doing. Clicking it opens the planner.
    /// </summary>
    public static UiRect PlannerBadge(int width = DesignWidth)
    {
        var chips = MoneyChip(width);
        return new(chips.X, chips.Bottom + 6, ClockPlaque(width).W, 56);
    }

    public static UiRect ToastBanner(int width = DesignWidth) =>
        new(width / 2 - 270, SafeInset, 540, 38);

    public static UiRect Hotbar(int slotCount = 5, int width = DesignWidth, int height = DesignHeight)
    {
        var count = Math.Max(1, slotCount);
        var w = count * HotbarSlot + (count - 1) * HotbarGap + 24;
        return new(width / 2 - w / 2, height - SafeInset - HotbarSlot - 16, w, HotbarSlot + 16);
    }

    public static UiRect HotbarSlotAt(UiRect bar, int index) =>
        new(bar.X + 12 + index * (HotbarSlot + HotbarGap), bar.Y + 8, HotbarSlot, HotbarSlot);

    public static UiRect InteractPill(int width = DesignWidth, int height = DesignHeight)
    {
        var bar = Hotbar(5, width, height);
        return new(width / 2 - 190, bar.Y - 40, 380, 32);
    }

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
        return new(menu.X + 24, menu.Bottom - 54, 100, 36);
    }

    public static UiRect MenuTitle(int width = DesignWidth, int height = DesignHeight)
    {
        var menu = MenuWindow(width, height);
        return new(menu.X + 138, menu.Bottom - 54, 114, 36);
    }

    public static UiRect MenuCustomize(int width = DesignWidth, int height = DesignHeight)
    {
        var menu = MenuWindow(width, height);
        return new(menu.X + 266, menu.Bottom - 54, 170, 36);
    }

    public static UiRect MenuReport(int width = DesignWidth, int height = DesignHeight)
    {
        var menu = MenuWindow(width, height);
        return new(menu.X + 450, menu.Bottom - 54, 198, 36);
    }

    public static UiRect MenuPlanner(int width = DesignWidth, int height = DesignHeight)
    {
        var menu = MenuWindow(width, height);
        return new(menu.X + 662, menu.Bottom - 54, 146, 36);
    }

    public static UiRect MenuClose(int width = DesignWidth, int height = DesignHeight)
    {
        var menu = MenuWindow(width, height);
        return new(menu.X + 822, menu.Bottom - 54, 114, 36);
    }

    /// <summary>The icon in front of the title of a journal page. The title starts <see cref="PageTitleIndent"/> to the right of the page.</summary>
    public static UiRect MenuPageIcon()
    {
        var body = MenuBody();
        return new(body.X, body.Y - 7, 32, 32);
    }

    public static UiRect MenuTabIcon(UiRect tab) => new(tab.CenterX - 16, tab.CenterY - 17, 32, 32);

    /// <summary>The icon in front of a heading at the top of a panel, with the text <see cref="HeadingIndent"/> from the panel's edge.</summary>
    public static UiRect HeadingIcon(int panelX, int textY) => new(panelX + 8, textY - 6, 24, 24);

    /// <summary>Centres an icon and a label together on a button.</summary>
    public static (UiRect Icon, int TextX) ButtonFace(UiRect button, string label)
    {
        const int icon = 24, gap = 8;
        var x = button.CenterX - (icon + gap + label.Length * LabelAdvance) / 2;
        return (new(x, button.CenterY - icon / 2, icon, icon), x + icon + gap);
    }

    public static UiRect HotbarIcon(UiRect slot) => new(slot.X + 14, slot.Y + 7, 28, 28);

    public static UiRect SettingHeading(SettingGroup group)
    {
        var body = MenuBody();
        var above = SettingsPage.Groups.Where(g => g.Column == group.Column && g.FirstRow < group.FirstRow).ToList();
        return new(body.X + group.Column * 464, body.Y + 38 + above.Count * (SettingHeadingHeight + 8) + above.Sum(g => g.RowCount) * SettingRowStep, 448, SettingHeadingHeight);
    }

    public static UiRect SettingRow(int row)
    {
        var group = SettingsPage.Groups.First(g => row >= g.FirstRow && row < g.FirstRow + g.RowCount);
        var heading = SettingHeading(group);
        return new(heading.X, heading.Bottom + (row - group.FirstRow) * SettingRowStep, heading.W, SettingRowStep - 4);
    }

    /// <summary>The wooden plaque an icon sits on, at the left end of a setting.</summary>
    public static UiRect SettingPlaque(UiRect row) => new(row.X + 1, row.Y + 1, row.H - 2, row.H - 2);
    public static UiRect SettingIcon(UiRect row) => SettingPlaque(row).Inset(2);
    public static UiRect SettingLabel(UiRect row, string label) => new(SettingPlaque(row).Right + 10, row.CenterY - 4, label.Length * BodyAdvance, 15);
    public static UiRect SettingValue(UiRect row, string value) => new(row.Right - 12 - value.Length * BodyAdvance, row.CenterY - 4, value.Length * BodyAdvance, 15);
    /// <summary>The keys that also do it, in front of an "On" or "Off".</summary>
    public static UiRect SettingHint(UiRect row, string hint) => SettingValue(row, hint) with { X = row.Right - 48 - hint.Length * BodyAdvance };
    public static UiRect KeyCap(UiRect value) => new(value.X - 9, value.Y - 6, value.W + 18, 25);
    public static UiRect VolumeBar(UiRect row) => new(row.Right - 62 - 200, row.CenterY - 7, 200, 14);

    /// <summary>The places on the campus map. The fairground and the places only scenes go to are left off.</summary>
    public static readonly IReadOnlyList<ZoneId> MapZones = [ZoneId.DormRoom, ZoneId.ClassroomsHallway, ZoneId.Rooftop, ZoneId.Courtyard, ZoneId.GangHangout, ZoneId.SchoolGarden, ZoneId.MusicRoom];

    public static UiRect MapCard(ZoneId zone)
    {
        var body = MenuBody();
        var card = zone switch
        {
            ZoneId.DormRoom => new UiRect(4, 210, 190, 110),
            ZoneId.ClassroomsHallway => new(230, 200, 240, 130),
            ZoneId.Rooftop => new(250, 46, 200, 110),
            ZoneId.Courtyard => new(508, 200, 200, 130),
            ZoneId.GangHangout => new(734, 210, 178, 110),
            ZoneId.SchoolGarden => new(508, 46, 200, 110),
            ZoneId.MusicRoom => new(250, 356, 200, 96),
            _ => throw new ArgumentOutOfRangeException(nameof(zone), zone, null)
        };
        return card with { X = body.X + card.X, Y = body.Y + card.Y };
    }

    public static UiRect MapCardIcon(UiRect card) => new(card.Right - 40, card.Y + 30, 32, 32);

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
            PlannerBadge(width),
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
