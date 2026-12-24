namespace SchoolRush.Core;

/// <summary>
/// Player-paced Stardew-style day clock (07:00 to 24:00, Mon-Sun + Week counter).
/// Never enforces a campaign countdown or forced Act failure.
/// </summary>
public sealed class DayClock
{
    public int Week { get; set; } = 1;
    public DayOfWeekId DayOfWeek { get; set; } = DayOfWeekId.Mon;
    public int DayNumber { get; set; } = 1;
    public float MinuteOfDay { get; set; } = Constants.DayStartMinute;

    public int Hour => Math.Clamp((int)(MinuteOfDay / 60f), 0, 24);
    public int Minute => Math.Clamp((int)(MinuteOfDay % 60f), 0, 59);
    public bool IsWeekend => DayOfWeek is DayOfWeekId.Sat or DayOfWeekId.Sun;
    public bool IsCurfew => MinuteOfDay >= Constants.CurfewMinute;
    public bool IsPassOut => MinuteOfDay >= Constants.PassOutMinute;

    public void Advance(float dt, float minutesPerSecond = Constants.DefaultMinutesPerSecond)
    {
        if (dt <= 0f || minutesPerSecond <= 0f) return;
        MinuteOfDay = Math.Min(Constants.PassOutMinute, MinuteOfDay + dt * minutesPerSecond);
    }

    public void SleepToMorning()
    {
        AdvanceDay();
        MinuteOfDay = Constants.DayStartMinute;
    }

    public void PassOutToMorning()
    {
        AdvanceDay();
        MinuteOfDay = Constants.LateWakeMinute;
    }

    public bool IsBetween(int startHour, int endHour) =>
        MinuteOfDay >= startHour * 60 && MinuteOfDay < endHour * 60;

    public string FormatTime()
    {
        var total = Math.Clamp((int)MinuteOfDay, 0, Constants.PassOutMinute);
        var h = total / 60;
        var m = (total % 60) / 5 * 5;
        if (h >= 24) return "24:00";
        return $"{h:00}:{m:00}";
    }

    public string FormatDayStamp() => $"{DayLabel(DayOfWeek)}  W{Week}";

    public string TimePhase()
    {
        if (MinuteOfDay < 12 * 60) return "Morning";
        if (MinuteOfDay < 17 * 60) return "Afternoon";
        if (MinuteOfDay < Constants.CurfewMinute) return "Evening";
        return "Curfew";
    }

    public static string DayLabel(DayOfWeekId day) => day switch
    {
        DayOfWeekId.Mon => "Mon",
        DayOfWeekId.Tue => "Tue",
        DayOfWeekId.Wed => "Wed",
        DayOfWeekId.Thu => "Thu",
        DayOfWeekId.Fri => "Fri",
        DayOfWeekId.Sat => "Sat",
        DayOfWeekId.Sun => "Sun",
        _ => throw new ArgumentOutOfRangeException(nameof(day), day, null)
    };

    private void AdvanceDay()
    {
        DayNumber++;
        if (DayOfWeek == DayOfWeekId.Sun)
        {
            DayOfWeek = DayOfWeekId.Mon;
            Week++;
        }
        else
        {
            DayOfWeek = (DayOfWeekId)((int)DayOfWeek + 1);
        }
    }
}
