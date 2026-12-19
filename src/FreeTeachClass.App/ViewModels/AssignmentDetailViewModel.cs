using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FreeTeachClass.Application.Services;
using FreeTeachClass.Application.Submissions;
using FreeTeachClass.App.Services;
using FreeTeachClass.Domain.Entities;
using FreeTeachClass.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace FreeTeachClass.App.ViewModels;

/// <summary>
/// Full view of one assignment: description, attachments, meta data,
/// read-only submission status and the official Google Classroom link.
/// Beta never submits assignments itself; it only opens the validated
/// official Classroom web page in the system browser.
/// </summary>
public sealed partial class AssignmentDetailViewModel : ObservableObject
{
    private readonly INavigator _navigator;
    private readonly IAssignmentSubmissionService _submissions;
    private readonly AssistantViewModel _assistant;
    private readonly ILogger<AssignmentDetailViewModel> _logger;

    private AssignmentItemViewModel? _item;
    private AssignmentSubmission? _submission;

    [ObservableProperty] public partial string Title { get; set; } = string.Empty;
    [ObservableProperty] public partial string CourseName { get; set; } = string.Empty;
    [ObservableProperty] public partial string DueText { get; set; } = string.Empty;
    [ObservableProperty] public partial string? Description { get; set; }
    [ObservableProperty] public partial string? WorkTypeText { get; set; }
    [ObservableProperty] public partial string? MaxPointsText { get; set; }

    [ObservableProperty] public partial string SubmissionStatusText { get; set; } = string.Empty;
    [ObservableProperty] public partial bool IsSubmissionBusy { get; set; }
    [ObservableProperty] public partial string? SubmissionWarning { get; set; }
    [ObservableProperty] public partial string? ClassroomLinkWarning { get; set; }

    public ObservableCollection<AssignmentMaterialViewModel> Materials { get; } = [];

    public ObservableCollection<AssignmentMaterialViewModel> SubmissionAttachments { get; } = [];

    /// <summary>False until an assignment is opened.</summary>
    public bool HasAssignment { get; private set; }

    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);

    public bool HasMaterials => Materials.Count > 0;

    public bool IsSubmissionLoaded => _submission is not null;

    public bool IsTurnedIn => _submission?.State == SubmissionState.TurnedIn;

    public bool IsReturned => _submission?.State == SubmissionState.Returned;

    public Uri? ClassroomUri => _item?.ClassroomUri;

    public bool HasClassroomLink => ClassroomUri is not null;

    public bool HasExistingAttachments => SubmissionAttachments.Count > 0;

    public bool HasSubmissionWarning => !string.IsNullOrWhiteSpace(SubmissionWarning);

    public bool HasClassroomLinkWarning => !string.IsNullOrWhiteSpace(ClassroomLinkWarning);

    public AssignmentDetailViewModel(
        INavigator navigator,
        IAssignmentSubmissionService submissions,
        AssistantViewModel assistant,
        ILogger<AssignmentDetailViewModel> logger)
    {
        _navigator = navigator;
        _submissions = submissions;
        _assistant = assistant;
        _logger = logger;
    }

    /// <summary>Fills the view with the data of the chosen assignment.</summary>
    public void Show(AssignmentItemViewModel item)
    {
        _item = item;
        _submission = null;

        Title = item.Title;
        CourseName = item.CourseName;
        DueText = item.DueText;
        Description = item.Description;
        WorkTypeText = item.WorkTypeText;
        MaxPointsText = item.MaxPointsText;

        Materials.Clear();
        foreach (var material in item.Materials)
        {
            Materials.Add(material);
        }

        SubmissionAttachments.Clear();
        SubmissionWarning = null;
        SubmissionStatusText = L.T("Detail_StatusChecking");
        ClassroomLinkWarning = DescribeLinkWarning(item);

        HasAssignment = true;
        NotifyAssignmentChanged();
        NotifySubmissionChanged();
    }

    partial void OnDescriptionChanged(string? value) => OnPropertyChanged(nameof(HasDescription));

    /// <summary>Shows the assignment and opens its page.</summary>
    public void Open(AssignmentItemViewModel item)
    {
        Show(item);
        _navigator.Navigate(PageKey.AssignmentDetail);
    }

    partial void OnIsSubmissionBusyChanged(bool value) => NotifySubmissionChanged();

    partial void OnSubmissionWarningChanged(string? value) =>
        OnPropertyChanged(nameof(HasSubmissionWarning));

    partial void OnClassroomLinkWarningChanged(string? value) =>
        OnPropertyChanged(nameof(HasClassroomLinkWarning));

    /// <summary>Reads the current submission status from Google. Called on page load.</summary>
    public async Task LoadSubmissionAsync(CancellationToken cancellationToken)
    {
        var item = _item;
        if (item is null)
        {
            return;
        }

        IsSubmissionBusy = true;
        try
        {
            var submission = await _submissions
                .GetAsync(item.CourseId, item.Id, cancellationToken)
                .ConfigureAwait(true);

            if (!ReferenceEquals(_item, item))
            {
                return;
            }

            ApplySubmission(submission);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not load submission state");
            if (ReferenceEquals(_item, item))
            {
                SubmissionStatusText = L.T("Detail_StatusFailed");
                SubmissionWarning = ErrorMessages.For(ex);
                SubmissionAttachments.Clear();
                NotifySubmissionChanged();
            }
        }
        finally
        {
            if (ReferenceEquals(_item, item))
            {
                IsSubmissionBusy = false;
            }
        }
    }

    [RelayCommand]
    private void AskAssistant()
    {
        if (_item is null)
        {
            return;
        }

        _assistant.SetContext(_item);
        _navigator.Navigate(PageKey.Assistant);
    }

    [RelayCommand]
    private void Back() => _navigator.Navigate(PageKey.Assignments);

    private void ApplySubmission(AssignmentSubmission? submission)
    {
        _submission = submission;

        SubmissionAttachments.Clear();
        if (submission is not null)
        {
            foreach (var attachment in submission.Attachments)
            {
                SubmissionAttachments.Add(ToViewModel(attachment));
            }
        }

        SubmissionStatusText = DescribeState(submission);
        SubmissionWarning = submission is null ? L.T("Detail_NoSubmissionFromGoogle") : null;

        NotifySubmissionChanged();
    }

    private string? DescribeLinkWarning(AssignmentItemViewModel item)
    {
        if (item.HasClassroomLink)
        {
            return null;
        }

        return string.IsNullOrWhiteSpace(item.Source.AlternateLink)
            ? L.T("Detail_LinkMissing")
            : L.T("Detail_LinkInvalid");
    }

    private void NotifyAssignmentChanged()
    {
        OnPropertyChanged(nameof(HasAssignment));
        OnPropertyChanged(nameof(HasDescription));
        OnPropertyChanged(nameof(HasMaterials));
        OnPropertyChanged(nameof(ClassroomUri));
        OnPropertyChanged(nameof(HasClassroomLink));
        OnPropertyChanged(nameof(HasClassroomLinkWarning));
    }

    private void NotifySubmissionChanged()
    {
        OnPropertyChanged(nameof(IsSubmissionLoaded));
        OnPropertyChanged(nameof(IsTurnedIn));
        OnPropertyChanged(nameof(IsReturned));
        OnPropertyChanged(nameof(HasClassroomLink));
        OnPropertyChanged(nameof(ClassroomUri));
        OnPropertyChanged(nameof(HasExistingAttachments));
    }

    private static string DescribeState(AssignmentSubmission? submission)
    {
        if (submission is null)
        {
            return L.T("Detail_WorkNotFound");
        }

        var updated = submission.UpdateTime == DateTimeOffset.UnixEpoch
            ? null
            : submission.UpdateTime.ToLocalTime().ToString("dd.MM.yyyy HH:mm", CultureInfo.CurrentCulture);

        return submission.State switch
        {
            SubmissionState.TurnedIn =>
                L.T("Detail_StatusTurnedIn")
                + (updated is null ? string.Empty : $" {updated}")
                + (submission.IsLate ? L.T("Detail_StatusLate") : string.Empty)
                + GradeText(submission),
            SubmissionState.Returned =>
                L.T("Detail_StatusReturned") + GradeText(submission),
            SubmissionState.Reclaimed =>
                L.T("Detail_StatusReturnedForRevision")
                + (updated is null ? string.Empty : $" {updated}"),
            _ =>
                L.T("Detail_StatusNotTurnedIn")
                + (updated is null ? string.Empty : L.F("Detail_StatusUpdated", updated)),
        };
    }

    private static string GradeText(AssignmentSubmission submission)
    {
        if (submission.AssignedGrade is { } grade)
        {
            return L.F("Detail_Grade", grade.ToString("0.##", CultureInfo.CurrentCulture));
        }

        if (submission.DraftGrade is { } draft)
        {
            return L.F("Detail_DraftGrade", draft.ToString("0.##", CultureInfo.CurrentCulture));
        }

        return string.Empty;
    }

    private static AssignmentMaterialViewModel ToViewModel(SubmissionAttachment attachment)
    {
        var url = attachment.Url;
        var uri = ExternalLinkResolver.Resolve(url);

        return new AssignmentMaterialViewModel
        {
            Title = attachment.Title ?? url ?? L.T("Common_AttachmentFallback"),
            KindText = attachment.Kind switch
            {
                CourseMaterialKind.DriveFile => L.T("MaterialKind_DriveFile"),
                CourseMaterialKind.Link => L.T("MaterialKind_Link"),
                CourseMaterialKind.YouTubeVideo => L.T("MaterialKind_YouTube"),
                CourseMaterialKind.Form => L.T("MaterialKind_Form"),
                _ => L.T("Common_AttachmentFallback"),
            },
            Url = url,
            LinkUri = uri,
            HostText = uri?.Host,
        };
    }
}
