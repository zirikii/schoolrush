namespace SchoolRush.Core;

/// <summary>Where the open student planner sits on the 1600x960 canvas: a row of tabs, two pages, and a strip along the bottom.</summary>
public static class PlannerLayout
{
    /// <summary>How many tabs the row has room for. All of it is taken.</summary>
    public const int MostTabs = 6;

    /// <summary>Space between the edge of a page and what is written on it.</summary>
    public const int Margin = 20;

    private const int TabW = 184;
    private const int TabGap = 8;
    private const int TabH = 48;
    private const int TaskStep = 82;
    private const int PersonStep = 116;

    public static readonly UiRect Window = new(140, 104, 1320, 792);

    public static readonly UiRect LeftPage = new(Window.X + 28, Window.Y + 26, 620, 690);

    public static readonly UiRect RightPage = new(Window.Right - 28 - 620, LeftPage.Y, 620, 690);

    public static readonly UiRect Close = new(Window.Right - 28 - 150, Window.Bottom - 60, 150, 40);

    /// <summary>The keys that work here, written along the bottom.</summary>
    public static readonly UiRect Keys = new(LeftPage.X, Close.Y, Close.X - LeftPage.X - 20, Close.H);

    public static UiRect Tab(int index) => new(LeftPage.X + index * (TabW + TabGap), Window.Y - 40, TabW, TabH);

    /// <summary>The part of a page that gets written on.</summary>
    public static UiRect Inside(UiRect page) => page.Inset(Margin);

    /// <summary>One line of today's list. Clicking it turns to the page with more about it.</summary>
    public static UiRect Task(int row)
    {
        var page = Inside(LeftPage);
        return new(page.X, page.Y + 78 + row * TaskStep, page.W, TaskStep - 8);
    }

    /// <summary>One of the four on the Hearts page. Clicking it fills the page beside it.</summary>
    public static UiRect Person(int row)
    {
        var page = Inside(LeftPage);
        return new(page.X, page.Y + 70 + row * PersonStep, page.W, PersonStep - 8);
    }

    /// <summary>The bar at the foot of the Hearts page about who calls in the morning. Clicking it changes who that is.</summary>
    public static UiRect Mornings => Inside(RightPage) is var page ? new(page.X, page.Bottom - 48, page.W, 48) : default;

    /// <summary>What goes where on <see cref="HudLayout.PlannerBadge"/>: a line with the day so far, and one with three small signs.</summary>
    public static class Badge
    {
        public static UiRect Icon(UiRect badge) => new(badge.X + 8, badge.Y + 8, 20, 20);
        public static UiRect Title(UiRect badge) => new(badge.X + 33, badge.Y + 11, 7 * HudLayout.BodyAdvance, 15);
        public static UiRect Key(UiRect badge, string key) => new(badge.X + 106, badge.Y + 11, key.Length * HudLayout.BodyAdvance, 15);
        public static UiRect Count(UiRect badge, string count) => new(badge.Right - 11 - count.Length * HudLayout.BodyAdvance, badge.Y + 11, count.Length * HudLayout.BodyAdvance, 15);
        /// <summary>Grades, the garden and the band, with a little more room for the longer words.</summary>
        public static UiRect Sign(UiRect badge, int index) => new(badge.X + index switch { 0 => 8, 1 => 58, _ => 149 }, badge.Y + 34, 16, 16);
        public static UiRect SignText(UiRect badge, int index, string text) => new(Sign(badge, index).Right + 4, badge.Y + 36, text.Length * HudLayout.BodyAdvance, 15);
    }
}
