using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class MenuIconTests
{
    /// <summary>The longest name MonoGame has for a key.</summary>
    private const string LongestKeyName = "LaunchApplication1";
    private const int LabelHeight = 24;

    private static readonly MenuIconSheet Sheet = new(File.ReadAllText(PngImage.ContentPath("menu-icons.json")));

    /// <summary>From the smallest window the game allows up to 5K, in steps finer than any two common sizes.</summary>
    private static IEnumerable<float> WindowScales()
    {
        var largest = ScreenView.Fit(5120, 2880).Scale;
        for (var scale = ScreenView.Fit(WindowSizing.MinWidth, WindowSizing.MinHeight).Scale; scale <= largest; scale += 0.025f) yield return scale;
    }

    [Fact]
    public void EveryIconIsDrawnAtEverySize()
    {
        var png = PngImage.Load("menu-icons.png");
        var pixels = png.PackedPixels();
        Assert.Equal(Enum.GetValues<MenuIcon>().Order(), Sheet.Icons.Order());
        Assert.Equal([16, 20, 24, 28, 32], Sheet.Sizes);

        var claimed = new HashSet<(int, int)>();
        foreach (var px in Sheet.Sizes)
        {
            var seen = new Dictionary<string, MenuIcon>();
            foreach (var icon in Sheet.Icons)
            {
                var at = Sheet.Source(icon, px);
                // The clear pixel all round keeps a neighbour from showing at the edge of an enlarged icon.
                Assert.True(at.X >= 1 && at.Y >= 1 && at.Right < png.Width && at.Bottom < png.Height, $"{icon} at {px}px leaves the sheet");
                for (var i = -1; i <= px; i++)
                {
                    Assert.False(png.IsOpaque(at.X + i, at.Y - 1) || png.IsOpaque(at.X + i, at.Bottom) || png.IsOpaque(at.X - 1, at.Y + i) || png.IsOpaque(at.Right, at.Y + i),
                        $"{icon} at {px}px touches its neighbour");
                }

                var cells = from y in Enumerable.Range(at.Y, px) from x in Enumerable.Range(at.X, px) select (X: x, Y: y);
                var solid = 0;
                foreach (var cell in cells)
                {
                    Assert.True(claimed.Add(cell), $"{icon} at {px}px shares pixels with another icon");
                    if (png.IsOpaque(cell.X, cell.Y)) solid++;
                }
                Assert.True(solid > px * px / 5, $"{icon} at {px}px is nearly empty");
                Assert.True(seen.TryAdd(string.Join(',', cells.Select(c => pixels[c.Y * png.Width + c.X])), icon), $"{icon} at {px}px is the same picture as another icon");
            }
        }
    }

    [Fact]
    public void IconsHaveHardEdges() =>
        Assert.All(PngImage.Load("menu-icons.png").PackedPixels(), p => Assert.True(p >> 24 is 0 or 255, "a see-through pixel looks blurred on parchment"));

    [Fact]
    public void EveryTabSettingAndPlaceHasItsOwnIcon()
    {
        Assert.Distinct(GameMenuState.Tabs.Select(MenuIcons.For));
        Assert.Distinct(HudLayout.MapZones.Select(MenuIcons.For));
        // The Mute key is the one row that repeats another: it does the same thing as the Mute setting.
        Assert.Distinct(SettingsPage.Rows.Where(r => r.Action != GameAction.Mute).Select(r => r.Icon));
        Assert.Equal(GameSettings.BindableActions, SettingsPage.Rows.Where(r => r.Kind == SettingKind.Key).Select(r => r.Action!.Value));
        Assert.All(Enum.GetValues<SettingKind>(), kind => Assert.Contains(SettingsPage.Rows, r => r.Kind == kind));
    }

    [Fact]
    public void SettingGroupsHoldEveryRowOnce() =>
        Assert.Equal(Enumerable.Range(0, SettingsPage.Rows.Count), SettingsPage.Groups.SelectMany(g => Enumerable.Range(g.FirstRow, g.RowCount)));

    [Fact]
    public void IconsAreWholeMultiplesCentredInTheirSlotAtEveryWindowSize()
    {
        foreach (var scale in WindowScales())
        {
            foreach (var slot in IconSlots())
            {
                var at = Sheet.Place(slot, scale);
                Assert.Contains(at.Px, Sheet.Sizes);
                Assert.True(at.Zoom >= 1);

                // Only the smallest windows have slots with less room than the smallest drawing, and then by a pixel or so.
                var spill = Math.Max(0, at.Pixels - slot.W * scale);
                Assert.True(spill < 2, $"a {slot.W}px slot at scale {scale} got a {at.Pixels}px icon");
                Assert.True(at.Pixels > slot.W * scale * 0.74f, $"a {slot.W}px slot at scale {scale} got only a {at.Pixels}px icon");
                Assert.InRange(at.Left + at.Pixels / 2f, (slot.X + slot.W / 2f) * scale - 1, (slot.X + slot.W / 2f) * scale + 1);
                Assert.InRange(at.Top + at.Pixels / 2f, (slot.Y + slot.H / 2f) * scale - 1, (slot.Y + slot.H / 2f) * scale + 1);
            }
        }
    }

    [Fact]
    public void IconsNeverReachTheTextBesideThem()
    {
        var pairs = new List<(UiRect Icon, int TextX, string What)>();
        foreach (var (button, label) in Buttons())
        {
            var face = HudLayout.ButtonFace(button, label);
            pairs.Add((face.Icon, face.TextX, label));
        }
        pairs.Add((HudLayout.MenuPageIcon(), HudLayout.MenuBody().X + HudLayout.PageTitleIndent, "page title"));
        pairs.Add((HudLayout.HeadingIcon(400, 300), 400 + HudLayout.HeadingIndent, "heading"));
        for (var i = 0; i < SettingsPage.Rows.Count; i++)
        {
            var row = HudLayout.SettingRow(i);
            pairs.Add((HudLayout.SettingIcon(row), HudLayout.SettingLabel(row, SettingsPage.Rows[i].Label).X, SettingsPage.Rows[i].Label));
        }

        foreach (var scale in WindowScales())
            foreach (var (icon, textX, what) in pairs)
            {
                var at = Sheet.Place(icon, scale);
                Assert.True(at.Left + at.Pixels < textX * scale, $"the icon touches \"{what}\" at scale {scale}");
            }
    }

    [Fact]
    public void ButtonIconsAndLabelsFitInsideTheirButtons()
    {
        foreach (var (button, label) in Buttons())
        {
            var (icon, textX) = HudLayout.ButtonFace(button, label);
            var text = new UiRect(textX, button.CenterY - LabelHeight / 2, label.Length * HudLayout.LabelAdvance, LabelHeight);
            AssertInside(icon, button.Inset(4), label);
            AssertInside(text, button.Inset(4), label);
        }
        AssertApart([HudLayout.MenuSave(), HudLayout.MenuTitle(), HudLayout.MenuCustomize(), HudLayout.MenuReport(), HudLayout.MenuPlanner(), HudLayout.MenuClose(), HudLayout.MenuBody()]);
        var title = new[] { TitleLayout.NameBox, TitleLayout.Photo, TitleLayout.Customize, TitleLayout.NewSolo, TitleLayout.Continue, TitleLayout.Host, TitleLayout.FullScreen, TitleLayout.JoinCode, TitleLayout.Join };
        AssertApart(title);
        Assert.All(title, r => AssertInside(r, TitleLayout.Card, "title card"));
        AssertApart([TitleLayout.LobbyIcon, TitleLayout.LobbyCancel]);
        AssertInside(TitleLayout.LobbyIcon, TitleLayout.Lobby, "lobby");
        AssertInside(TitleLayout.LobbyCancel, TitleLayout.Lobby, "lobby");
    }

    [Fact]
    public void SettingRowsStayOnThePageAndApart()
    {
        var areas = Enumerable.Range(0, SettingsPage.Rows.Count).Select(HudLayout.SettingRow)
            .Concat(SettingsPage.Groups.Select(HudLayout.SettingHeading))
            .Append(HudLayout.MenuPageIcon()).ToList();
        AssertApart(areas);
        Assert.All(areas.SkipLast(1), a => AssertInside(a, HudLayout.MenuBody(), "settings page"));
    }

    [Fact]
    public void NothingInASettingRowCollides()
    {
        var widest = new GameSettings { WindowWidth = 5120, WindowHeight = 2880, Maximized = true, Volume = 1f };
        for (var i = 0; i < SettingsPage.Rows.Count; i++)
        {
            var (row, area) = (SettingsPage.Rows[i], HudLayout.SettingRow(i));
            string[] values = row.Kind == SettingKind.Key ? [LongestKeyName, SettingsPage.ListeningText] : [SettingsPage.Value(row, widest, false, null)];
            foreach (var value in values)
            {
                var place = HudLayout.SettingValue(area, value);
                List<UiRect> parts = [HudLayout.SettingPlaque(area), HudLayout.SettingLabel(area, row.Label), row.Kind == SettingKind.Key ? HudLayout.KeyCap(place) : place];
                if (row.Kind == SettingKind.Volume) parts.Add(HudLayout.VolumeBar(area));
                if (row.Kind == SettingKind.FullScreen) parts.Add(HudLayout.SettingHint(area, "[Ctrl+Cmd+F or Option+Enter]"));
                AssertApart(parts);
                Assert.All(parts, p => AssertInside(p, area, row.Label));
                AssertInside(HudLayout.SettingIcon(area), HudLayout.SettingPlaque(area), row.Label);
            }
        }
    }

    [Fact]
    public void MapCardsKeepTheirIconClearOfTheirText()
    {
        var cards = HudLayout.MapZones.Select(HudLayout.MapCard).ToList();
        AssertApart(cards);
        foreach (var zone in HudLayout.MapZones)
        {
            var card = HudLayout.MapCard(zone);
            AssertInside(card, HudLayout.MenuBody(), zone.ToString());
            var icon = HudLayout.MapCardIcon(card);
            UiRect Line(int y, int letters) => new(card.X + 10, y, letters * HudLayout.BodyAdvance, 15);
            var name = Line(card.Y + 12, WillowCreekWorld.GetZone(zone).DisplayName.Length);
            AssertInside(name, card, zone.ToString());
            AssertInside(icon, card, zone.ToString());
            // Below the name: the locked gate, up to two players with names cut to 12 letters, and the lead.
            AssertApart([icon, name, Line(card.Y + 32, "(Locked Gate)".Length)]);
            AssertApart([icon, Line(card.Y + 52, "P1: ".Length + 12), Line(card.Y + 68, "P2: ".Length + 12)]);
            AssertApart([icon, Line(card.Bottom - 26, "* Active Lead".Length)]);
        }
    }

    [Fact]
    public void TabIconsSitInsideTheirFrames()
    {
        for (var i = 0; i < HudLayout.TabCount; i++) AssertInside(HudLayout.MenuTabIcon(HudLayout.MenuTab(i)), HudLayout.MenuTab(i).Inset(6), "tab");
    }

    private static (UiRect Button, string Label)[] Buttons() =>
    [
        (HudLayout.MenuSave(), "Save"), (HudLayout.MenuTitle(), "Title"), (HudLayout.MenuCustomize(), "Customize"), (HudLayout.MenuReport(), "Report Card"), (HudLayout.MenuPlanner(), "Planner"), (HudLayout.MenuClose(), "Close"),
        (TitleLayout.Customize, "Customize"), (TitleLayout.NewSolo, "New Solo"), (TitleLayout.Continue, "Continue"), (TitleLayout.Host, "Host 2P Co-op"),
        (TitleLayout.FullScreen, "Full Screen"), (TitleLayout.Join, "Join 2P"), (TitleLayout.LobbyCancel, "Cancel")
    ];

    private static IEnumerable<UiRect> IconSlots() =>
        Buttons().Select(b => HudLayout.ButtonFace(b.Button, b.Label).Icon)
            .Concat(Enumerable.Range(0, HudLayout.TabCount).Select(i => HudLayout.MenuTabIcon(HudLayout.MenuTab(i))))
            .Concat(Enumerable.Range(0, SettingsPage.Rows.Count).Select(i => HudLayout.SettingIcon(HudLayout.SettingRow(i))))
            .Concat(HudLayout.MapZones.Select(z => HudLayout.MapCardIcon(HudLayout.MapCard(z))))
            .Concat(PlannerState.Tabs.Select((t, i) => HudLayout.ButtonFace(PlannerLayout.Tab(i), PlannerState.Label(t)).Icon))
            .Append(HudLayout.MenuPageIcon())
            .Append(HudLayout.HeadingIcon(400, 300))
            .Append(TitleLayout.LobbyIcon);

    private static void AssertInside(UiRect inner, UiRect outer, string what) =>
        Assert.True(inner.X >= outer.X && inner.Y >= outer.Y && inner.Right <= outer.Right && inner.Bottom <= outer.Bottom, $"{what}: {inner} is not inside {outer}");

    private static void AssertApart(IReadOnlyList<UiRect> areas)
    {
        for (var i = 0; i < areas.Count; i++)
            for (var j = i + 1; j < areas.Count; j++)
                Assert.False(areas[i].Overlaps(areas[j]), $"{areas[i]} overlaps {areas[j]}");
    }
}
