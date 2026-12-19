using FreeTeachClass.App.Services;

namespace FreeTeachClass.App;

/// <summary>
/// Formats deadlines in short localized phrases ("сегодня, 23:59", "завтра", …).
/// </summary>
public static class DateText
{
    public static string Format(DateTimeOffset due, DateTimeOffset now)
    {
        var local = due.ToLocalTime();
        var today = now.ToLocalTime().Date;
        var dayDiff = local.Date - today;
        var timeText = local.ToString("HH:mm");

        // dayDiff is a whole number of days (local.Date − today).
        return dayDiff.Days switch
        {
            < 0 => L.F("Date_Overdue", local.ToString("dd.MM"), timeText),
            0 when local.TimeOfDay >= new TimeSpan(23, 59, 0) => L.T("Date_Today2359"),
            0 => L.F("Date_Today", timeText),
            1 => L.F("Date_Tomorrow", timeText),
            _ => $"{local:dd.MM.yyyy}, {timeText}",
        };
    }
}
