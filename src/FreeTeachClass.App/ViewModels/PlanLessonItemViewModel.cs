using FreeTeachClass.App.Services;
using FreeTeachClass.Application.Services;
using FreeTeachClass.Domain.Entities;

namespace FreeTeachClass.App.ViewModels;

/// <summary>One confirmed lesson on the "План" screen.</summary>
public sealed class PlanLessonItemViewModel
{
    public required UpcomingLesson Source { get; init; }
    public required string CourseName { get; init; }

    public string SubjectText =>
        string.IsNullOrWhiteSpace(Source.Subject)
            ? L.T("Upcoming_NoSubject")
            : Source.Subject!;

    public string StartsAtText => Source.StartsAt.ToLocalTime().ToString("dd.MM.yyyy, HH:mm");

    public Uri? LinkUri => ExternalLinkResolver.Resolve(Source.Url, allowMailto: false);
    public bool HasLink => LinkUri is not null;

    /// <summary>Google Calendar event-template link; null when the lesson has no link.</summary>
    public Uri? CalendarUri { get; private set; }
    public bool HasCalendar => CalendarUri is not null;

    public static PlanLessonItemViewModel Create(UpcomingLesson lesson, string courseName)
    {
        var item = new PlanLessonItemViewModel
        {
            Source = lesson,
            CourseName = courseName,
        };
        item.CalendarUri = CalendarLinkBuilder.Build(lesson, lesson.Subject, courseName);
        return item;
    }
}
