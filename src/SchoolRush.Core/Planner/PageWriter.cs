namespace SchoolRush.Core;

/// <summary>Puts things on one page of the planner and keeps count of the room they take.</summary>
internal sealed class PageWriter(List<PlannerMark> marks, UiRect page)
{
    private const int HeadingH = 30;

    /// <summary>The part of the page that gets written on.</summary>
    public UiRect Inside { get; } = PlannerLayout.Inside(page);

    public void Add(PlannerMark mark) => marks.Add(mark);

    public static int WidthOf(string text, PlannerType type) => text.Length * TextMark.Advance(type);

    public void Text(string text, int x, int y, PlannerType type = PlannerType.Note, PlannerInk ink = PlannerInk.Ink)
    {
        if (text.Length > 0) Add(new TextMark(new(x, y, WidthOf(text, type), TextMark.Height(type)), text, type, ink));
    }

    public void TextRight(string text, int right, int y, PlannerType type = PlannerType.Note, PlannerInk ink = PlannerInk.Ink) =>
        Text(text, right - WidthOf(text, type), y, type, ink);

    public void TextCentered(string text, int center, int y, PlannerType type = PlannerType.Note, PlannerInk ink = PlannerInk.Ink) =>
        Text(text, center - WidthOf(text, type) / 2, y, type, ink);

    /// <summary>Writes on as many lines as it takes, and returns where the next thing can go.</summary>
    public int Wrapped(string text, int x, int y, int width, PlannerType type = PlannerType.Note, PlannerInk ink = PlannerInk.Ink)
    {
        foreach (var (start, length) in DialogueLayout.Wrap(text, width / TextMark.Advance(type)))
        {
            Text(text.Substring(start, length), x, y, type, ink);
            y += TextMark.Height(type) + 2;
        }
        return y;
    }

    public void Panel(UiRect area, bool lit = false) => Add(new PanelMark(area, lit));

    public void Icon(MenuIcon icon, int x, int y, int size, bool faded = false) => Add(new IconMark(new(x, y, size, size), icon, faded));

    public void Face(CastLook look, int x, int y, int scale) => Add(new FaceMark(new(x, y, WorldGeometry.ActorWidth * scale, HudLayout.FaceRows * scale), look));

    public void Tick(int x, int y, bool isDone, int size = 16) => Add(new TickMark(new(x, y, size, size), isDone));

    /// <summary>The name of the page along the top, with something short about it at the far end. Returns where the page goes on.</summary>
    public int Title(MenuIcon icon, string title, string aside)
    {
        Icon(icon, Inside.X, Inside.Y - 4, 32);
        Text(title, Inside.X + 42, Inside.Y + 4, PlannerType.Title);
        TextRight(aside, Inside.Right, Inside.Y + 4, PlannerType.Note, PlannerInk.Soft);
        return Inside.Y + 40;
    }

    public int Heading(MenuIcon icon, string text, int y, string aside = "")
    {
        Icon(icon, Inside.X, y, 24);
        Text(text, Inside.X + 32, y + 1, PlannerType.Head);
        TextRight(aside, Inside.Right, y + 3, PlannerType.Note, PlannerInk.Soft);
        return y + HeadingH;
    }
}
