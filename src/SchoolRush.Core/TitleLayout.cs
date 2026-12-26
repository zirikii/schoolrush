namespace SchoolRush.Core;

/// <summary>Where things are on the title card and in the co-op waiting room.</summary>
public static class TitleLayout
{
    public static readonly UiRect Card = new(496, 540, 588, 344);
    public static readonly UiRect NameBox = new(520, 630, 284, 36);
    public static readonly UiRect Photo = new(816, 598, 44, 68);
    public static readonly UiRect Customize = new(872, 630, 184, 36);
    public static readonly UiRect NewSolo = new(520, 680, 260, 44);
    public static readonly UiRect Continue = new(796, 680, 260, 44);
    public static readonly UiRect Host = new(520, 732, 260, 32);
    public static readonly UiRect FullScreen = new(796, 732, 260, 32);
    public static readonly UiRect JoinCode = new(520, 770, 170, 36);
    public static readonly UiRect Join = new(706, 770, 160, 36);

    public static readonly UiRect Lobby = new(520, 480, 560, 240);
    public static readonly UiRect LobbyIcon = new(556, 507, 32, 32);
    public static readonly UiRect LobbyCancel = new(560, 660, 180, 40);
}
