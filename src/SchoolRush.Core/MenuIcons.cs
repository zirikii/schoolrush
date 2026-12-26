using System.Text.Json;

namespace SchoolRush.Core;

/// <summary>The pictures in Content/menu-icons.png. tools/build_menu_icons.py draws one for each name here.</summary>
public enum MenuIcon
{
    CaseBoard,
    Skills,
    People,
    CampusMap,
    Bag,
    Settings,
    Save,
    Load,
    Leave,
    Customize,
    Close,
    NewGame,
    HostRoom,
    JoinRoom,
    Volume,
    Mute,
    WindowSize,
    FullScreen,
    MoveUp,
    MoveDown,
    MoveLeft,
    MoveRight,
    Sprint,
    Talk,
    Gadget,
    Sidekick,
    QuickCaseBoard,
    Journal,
    Milestones,
    Clues,
    Dorm,
    ReportCard,
    Incidents,
    Classrooms,
    Rooftop,
    Courtyard,
    Hangout,
    Garden,
    MusicRoom,
    Walk,
    Planner,
    Today,
    Notebook,
    Gift,
    Animals,
    Upgrades,
    Hearts,
    PoliceBadge,
    BlossomPin
}

public static class MenuIcons
{
    public static MenuIcon For(MenuTab tab) => tab switch
    {
        MenuTab.CaseBoard => MenuIcon.CaseBoard,
        MenuTab.Skills => MenuIcon.Skills,
        MenuTab.Relationships => MenuIcon.People,
        MenuTab.Map => MenuIcon.CampusMap,
        MenuTab.Dorm => MenuIcon.Bag,
        MenuTab.Settings => MenuIcon.Settings,
        _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
    };

    public static MenuIcon For(GameAction action) => action switch
    {
        GameAction.MoveUp => MenuIcon.MoveUp,
        GameAction.MoveDown => MenuIcon.MoveDown,
        GameAction.MoveLeft => MenuIcon.MoveLeft,
        GameAction.MoveRight => MenuIcon.MoveRight,
        GameAction.Dash => MenuIcon.Sprint,
        GameAction.Interact => MenuIcon.Talk,
        GameAction.PopQuiz => MenuIcon.Gadget,
        GameAction.Rotate => MenuIcon.Sidekick,
        GameAction.Bell => MenuIcon.QuickCaseBoard,
        GameAction.Menu or GameAction.Pause => MenuIcon.Journal,
        GameAction.Mute => MenuIcon.Mute,
        GameAction.Planner => MenuIcon.Planner,
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, null)
    };

    public static MenuIcon For(PlannerTab tab) => tab switch
    {
        PlannerTab.Today => MenuIcon.Today,
        PlannerTab.Grades => MenuIcon.ReportCard,
        PlannerTab.Garden => MenuIcon.Garden,
        PlannerTab.Music => MenuIcon.MusicRoom,
        PlannerTab.Notebook => MenuIcon.Notebook,
        PlannerTab.Hearts => MenuIcon.Hearts,
        _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
    };

    /// <summary>For the places in <see cref="HudLayout.MapZones"/>.</summary>
    public static MenuIcon For(ZoneId zone) => zone switch
    {
        ZoneId.DormRoom => MenuIcon.Dorm,
        ZoneId.ClassroomsHallway => MenuIcon.Classrooms,
        ZoneId.Rooftop => MenuIcon.Rooftop,
        ZoneId.Courtyard => MenuIcon.Courtyard,
        ZoneId.GangHangout => MenuIcon.Hangout,
        ZoneId.SchoolGarden => MenuIcon.Garden,
        ZoneId.MusicRoom => MenuIcon.MusicRoom,
        _ => throw new ArgumentOutOfRangeException(nameof(zone), zone, null)
    };
}

/// <summary>Where an icon lands on the screen: which drawing to use, how many times to enlarge it, and its corner in window pixels from the corner of the canvas.</summary>
public readonly record struct IconPlacement(int Px, int Zoom, int Left, int Top)
{
    public int Pixels => Px * Zoom;
}

/// <summary>
/// Finds icons in menu-icons.png. Each icon is drawn there at several sizes, and the one that fits is shown at a whole
/// multiple on whole window pixels, so icons stay sharp at every window size.
/// </summary>
public sealed class MenuIconSheet
{
    private readonly int _columns;
    private readonly int _gap;
    private readonly SortedDictionary<int, int> _tops = [];
    private readonly Dictionary<MenuIcon, int> _cells = [];

    public MenuIconSheet(string layoutJson)
    {
        using var doc = JsonDocument.Parse(layoutJson);
        var root = doc.RootElement;
        _columns = root.GetProperty("columns").GetInt32();
        _gap = root.GetProperty("gap").GetInt32();
        foreach (var size in root.GetProperty("sizes").EnumerateArray()) _tops[size.GetProperty("px").GetInt32()] = size.GetProperty("y").GetInt32();
        foreach (var name in root.GetProperty("icons").EnumerateArray()) _cells[Enum.Parse<MenuIcon>(name.GetString()!)] = _cells.Count;
    }

    public IReadOnlyCollection<int> Sizes => _tops.Keys;
    public IReadOnlyCollection<MenuIcon> Icons => _cells.Keys;

    public UiRect Source(MenuIcon icon, int px)
    {
        var cell = _cells[icon];
        return new(_gap / 2 + cell % _columns * (px + _gap), _tops[px] + cell / _columns * (px + _gap), px, px);
    }

    /// <summary>Centres the biggest icon that fits a slot. Where not even the smallest fits, that one is used and reaches a little past the slot.</summary>
    public IconPlacement Place(UiRect slot, float scale)
    {
        var room = (int)MathF.Floor(Math.Min(slot.W, slot.H) * scale + 0.001f);
        var (px, zoom) = (_tops.Keys.First(), 1);
        foreach (var size in _tops.Keys)
        {
            var times = room / size;
            // A bigger drawing has more detail than a smaller one enlarged to the same size.
            if (times > 0 && size * times >= px * zoom) (px, zoom) = (size, times);
        }
        var half = px * zoom / 2f;
        return new(px, zoom,
            (int)MathF.Round((slot.X + slot.W / 2f) * scale - half),
            (int)MathF.Round((slot.Y + slot.H / 2f) * scale - half));
    }
}
