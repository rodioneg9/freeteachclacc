using FreeTeachClass.App.Services;
using FreeTeachClass.Application.Services;
using FreeTeachClass.Domain.Entities;
using FreeTeachClass.Domain.Enums;

namespace FreeTeachClass.App.ViewModels;

/// <summary>One recognized lesson on the "Предстоящие уроки" screen.</summary>
public sealed class UpcomingLessonItemViewModel
{
    public required UpcomingLesson Source { get; init; }
    public required string CourseName { get; init; }

    public string Id => Source.Id;
    public LessonStatus Status => Source.Status;
    public string? Url => Source.Url;
    public Uri? LinkUri => ExternalLinkResolver.Resolve(Source.Url, allowMailto: false);
    public bool HasLink => LinkUri is not null;

    /// <summary>Displayed subject; never empty in the UI.</summary>
    public string SubjectText =>
        string.IsNullOrWhiteSpace(Source.Subject) ? L.T("Upcoming_NoSubject") : Source.Subject!;

    public string StartsAtText => Source.StartsAt.ToLocalTime().ToString("dd.MM.yyyy, HH:mm");

    /// <summary>The assumed year, highlighted when the announcement did not state one.</summary>
    public string? YearWarningText => Source.YearAssumed
        ? L.F("Upcoming_WarningYear", Source.StartsAt.ToLocalTime().Year)
        : null;

    public bool IsDraft => Status == LessonStatus.Draft;
    public bool IsConfirmed => Status == LessonStatus.Confirmed;

    public string StatusBadgeText => IsConfirmed
        ? L.T("Upcoming_BadgeConfirmed")
        : L.T("Upcoming_BadgeDraft");

    public string KindText => Source.Kind switch
    {
        LessonKind.GoogleMeet => L.T("Kind_GoogleMeet"),
        LessonKind.Zoom => L.T("Kind_Zoom"),
        LessonKind.MicrosoftTeams => L.T("Kind_MicrosoftTeams"),
        LessonKind.Jitsi => L.T("Kind_Jitsi"),
        LessonKind.OtherOnline => L.T("Kind_OtherOnline"),
        _ => L.T("Kind_Unknown"),
    };

    public string LinkText => HasLink ? KindText : L.T("Upcoming_NoLink");

    /// <summary>
    /// Commands assigned by <see cref="UpcomingLessonsViewModel"/> when the
    /// list is loaded — the same pattern the assignments list uses, because
    /// x:Bind inside a DataTemplate cannot reach the page root.
    /// </summary>
    public System.Windows.Input.ICommand? ConfirmCommand { get; set; }
    public System.Windows.Input.ICommand? EditCommand { get; set; }
    public System.Windows.Input.ICommand? DismissCommand { get; set; }
}
