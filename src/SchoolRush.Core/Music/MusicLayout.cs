namespace SchoolRush.Core;

/// <summary>Where the music goes on the 1600x960 HUD canvas: the sheet of notes, the song book, and the cards that say how it went.</summary>
public static class MusicLayout
{
    /// <summary>How far a note travels each second. Half a beat of the fastest song is still wider than a note.</summary>
    public const float PixelsPerSecond = 270f;
    public const int NoteSize = 34;
    public const int HeaderH = 34;
    private const int EasyRowH = 78;
    private const int Pad = 8;
    private const int KeyW = 64;
    private const int BarW = 1240;
    private const int BarH = 172;

    private static int Left => (HudLayout.DesignWidth - BarW) / 2;

    /// <summary>
    /// The sheet of notes. In a recital it sits right above whoever is talking, under the front row; in practice there is
    /// nobody to talk, so it has the bottom of the picture to itself.
    /// </summary>
    public static UiRect Bar(bool forRecital) => new(Left, forRecital ? DialogueLayout.ClearAbove - BarH - 8 : HudLayout.DesignHeight - HudLayout.SafeInset - BarH - 40, BarW, BarH);

    private static UiRect Rows(UiRect bar) => new(bar.X + Pad, bar.Y + HeaderH + 4, bar.W - Pad * 2, bar.H - HeaderH - 4 - Pad);

    /// <summary>One lane of the sheet. The highest notes are at the top, as on any sheet of music. Cozy Easy has one wide lane.</summary>
    public static UiRect Row(UiRect bar, int lane, bool easy)
    {
        var rows = Rows(bar);
        if (easy) return new(rows.X, rows.Y + (rows.H - EasyRowH) / 2, rows.W, EasyRowH);
        var h = rows.H / SongCharts.Lanes;
        return new(rows.X, rows.Y + (SongCharts.Lanes - 1 - lane) * h, rows.W, h - 2);
    }

    public static UiRect Key(UiRect row) => new(row.X + 4, row.Y + 3, KeyW - 8, row.H - 6);

    /// <summary>Where a note is when it should be played.</summary>
    public static int HitX(UiRect bar) => bar.X + Pad + KeyW + 56;

    /// <summary>The middle of a note that is due in so many seconds.</summary>
    public static int NoteX(UiRect bar, float dueIn) => HitX(bar) + (int)MathF.Round(dueIn * PixelsPerSecond);

    public static UiRect Hint(UiRect bar) => new(bar.X, bar.Bottom + 6, bar.W, 28);

    public static UiRect Book => new(210, 90, 1180, 760);

    public static UiRect Song(int index) => new(Book.X + 28, Book.Y + 118 + index * 124, 640, 114);

    public static UiRect Details => new(Book.X + 692, Book.Y + 118, 460, 486);

    public static UiRect Instrument(int index) => new(Details.X + 20 + index * 214, Details.Y + 122, 206, 42);

    public static UiRect Easy => new(Details.X + 20, Details.Y + 226, 420, 42);

    public static UiRect Medley => new(Details.X + 20, Details.Y + 318, 420, 42);

    public static UiRect Practice => new(Book.X + 28, Book.Bottom - 126, 312, 50);

    public static UiRect Recital => new(Practice.Right + 16, Practice.Y, 312, 50);

    public static UiRect Upgrade => new(Details.X, Practice.Y, 322, 50);

    public static UiRect Close => new(Upgrade.Right + 12, Practice.Y, 126, 50);

    /// <summary>How a practice piece went.</summary>
    public static UiRect Result => new(450, 170, 700, 540);

    public static UiRect ResultButton => new(Result.CenterX - 150, Result.Bottom - 78, 300, 50);

    /// <summary>The medal. It hangs over the empty side of the room, so the stage stays in sight.</summary>
    public static UiRect Medal => new(60, 130, 700, 430);

    public static UiRect MedalButton => new(Medal.X + 250, Medal.Bottom - 74, 300, 48);

    /// <summary>What is going on before a recital, across the top.</summary>
    public static UiRect FrontRowNote => Notice with { X = (HudLayout.DesignWidth - 640) / 2, Y = Notice.Bottom + 8, W = 640 };
    public static UiRect Notice => new((HudLayout.DesignWidth - 760) / 2, 22, 760, 44);
}
