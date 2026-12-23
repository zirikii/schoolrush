namespace SchoolRush.Core;

public enum MenuTab
{
    Students,
    Forecast,
    Layout,
    Upgrades,
    Map,
    Rival,
    Settings,
    Help
}

public sealed class GameMenuState
{
    public bool Open { get; private set; }
    public MenuTab Tab { get; private set; } = MenuTab.Students;
    public int FocusIndex { get; private set; }
    public bool WaitingForBind { get; set; }
    public GameAction? BindTarget { get; set; }

    public static readonly MenuTab[] Tabs =
    [
        MenuTab.Students,
        MenuTab.Forecast,
        MenuTab.Layout,
        MenuTab.Upgrades,
        MenuTab.Map,
        MenuTab.Rival,
        MenuTab.Settings,
        MenuTab.Help
    ];

    public void Toggle()
    {
        if (Open) Close();
        else Show();
    }

    public void Show(MenuTab tab = MenuTab.Students)
    {
        Open = true;
        Tab = tab;
        FocusIndex = 0;
        WaitingForBind = false;
        BindTarget = null;
    }

    public void Close()
    {
        Open = false;
        WaitingForBind = false;
        BindTarget = null;
        FocusIndex = 0;
    }

    public void SelectTab(MenuTab tab)
    {
        Tab = tab;
        FocusIndex = 0;
        WaitingForBind = false;
        BindTarget = null;
    }

    public void NextTab()
    {
        var idx = Array.IndexOf(Tabs, Tab);
        SelectTab(Tabs[(idx + 1) % Tabs.Length]);
    }

    public void PrevTab()
    {
        var idx = Array.IndexOf(Tabs, Tab);
        SelectTab(Tabs[(idx + Tabs.Length - 1) % Tabs.Length]);
    }

    public void MoveFocus(int delta, int itemCount)
    {
        if (itemCount <= 0)
        {
            FocusIndex = 0;
            return;
        }
        FocusIndex = (FocusIndex + delta % itemCount + itemCount) % itemCount;
    }

    public void SetFocus(int index, int itemCount)
    {
        if (itemCount <= 0)
        {
            FocusIndex = 0;
            return;
        }
        FocusIndex = Math.Clamp(index, 0, itemCount - 1);
    }

    public static string TabLabel(MenuTab tab) => tab switch
    {
        MenuTab.Students => "Students",
        MenuTab.Forecast => "Forecast",
        MenuTab.Layout => "Layout",
        MenuTab.Upgrades => "Upgrades",
        MenuTab.Map => "Map",
        MenuTab.Rival => "Rival",
        MenuTab.Settings => "Settings",
        MenuTab.Help => "Help",
        _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
    };

    public static int SettingsItemCount => 6 + GameSettings.BindableActions.Length;
}
