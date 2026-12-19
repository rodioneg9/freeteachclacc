using FreeTeachClass.Domain.Entities;

namespace FreeTeachClass.App.Services;

/// <summary>
/// Builds a Google Calendar "event template" web link for a confirmed
/// lesson. Works without any extra OAuth scope: the user finishes the event
/// in the browser. Times are sent as floating local times with the local
/// time zone hint (<c>ctz</c>).
/// </summary>
public static class CalendarLinkBuilder
{
    private const string TemplateBase =
        "https://calendar.google.com/calendar/render?action=TEMPLATE";

    public static Uri? Build(UpcomingLesson lesson, string? subject, string? courseName)
    {
        if (string.IsNullOrWhiteSpace(lesson.Url))
        {
            return null;
        }

        var title = subject is { Length: > 0 } ? subject : (courseName ?? "Lesson");
        var startLocal = lesson.StartsAt.ToLocalTime();
        var endLocal = startLocal.AddHours(1);

        var query = new Dictionary<string, string>
        {
            ["text"] = title,
            ["dates"] = $"{Format(startLocal)}/{Format(endLocal)}",
            ["details"] = lesson.Url,
            ["location"] = lesson.Url,
            ["ctz"] = TimeZoneInfo.Local.Id,
        };

        var url = TemplateBase + string.Concat(
            query.Select(kv => $"&{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value)}"));

        return Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri : null;
    }

    private static string Format(DateTimeOffset local) =>
        local.ToString("yyyyMMdd'T'HHmmss");
}
