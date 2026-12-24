namespace SchoolRush.Core;

public enum MenuTab
{
    CaseBoard,
    Skills,
    Relationships,
    Map,
    Dorm,
    Settings
}

public sealed class GameMenuState
{
    public static readonly MenuTab[] Tabs =
    [
        MenuTab.CaseBoard,
        MenuTab.Skills,
        MenuTab.Relationships,
        MenuTab.Map,
        MenuTab.Dorm,
        MenuTab.Settings
    ];

    public bool Open { get; private set; }
    public MenuTab Tab { get; private set; } = MenuTab.CaseBoard;
    public int FocusIndex { get; private set; }
    public GameAction? ListeningFor { get; private set; }

    public void Toggle()
    {
        if (Open) Close();
        else OpenAt(Tab);
    }

    public void OpenAt(MenuTab tab)
    {
        Open = true;
        Tab = tab;
        FocusIndex = 0;
        ListeningFor = null;
    }

    public void Close()
    {
        Open = false;
        ListeningFor = null;
    }

    public void SelectTab(MenuTab tab)
    {
        Tab = tab;
        FocusIndex = 0;
        ListeningFor = null;
    }

    public void StepTab(int delta)
    {
        var idx = Array.IndexOf(Tabs, Tab);
        if (idx < 0) idx = 0;
        idx = (idx + delta + Tabs.Length) % Tabs.Length;
        SelectTab(Tabs[idx]);
    }

    public void MoveFocus(int delta, int itemCount)
    {
        if (itemCount <= 0)
        {
            FocusIndex = 0;
            return;
        }
        FocusIndex = (FocusIndex + delta + itemCount) % itemCount;
    }

    public void BeginRebind(GameAction action) => ListeningFor = action;
    public void CancelRebind() => ListeningFor = null;

    public static string TabLabel(MenuTab tab) => tab switch
    {
        MenuTab.CaseBoard => "Case Board",
        MenuTab.Skills => "Skills",
        MenuTab.Relationships => "People",
        MenuTab.Map => "Campus Map",
        MenuTab.Dorm => "Dorm & Bag",
        MenuTab.Settings => "Settings",
        _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
    };
}
