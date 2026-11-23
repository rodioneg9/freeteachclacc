using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FreeTeachClass.App.Services;
using FreeTeachClass.Application.Services;
using FreeTeachClass.Domain.Abstractions;
using FreeTeachClass.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace FreeTeachClass.App.ViewModels;

public sealed class CourseFilterItem
{
    public string? CourseId { get; init; }
    public required string Name { get; init; }
}

public sealed class TopicFilterItem
{
    /// <summary>Topic id; null = all topics, empty string = "без темы".</summary>
    public string? TopicId { get; init; }
    public required string Name { get; init; }
}

public sealed class StatusFilterItem
{
    public required AssignmentStatusFilter Status { get; init; }
    public required string Name { get; init; }
}

public sealed class SortOrderItem
{
    public required AssignmentSortOrder Order { get; init; }
    public required string Name { get; init; }
}

/// <summary>
/// Assignments list with combined filters (course × topic × status) and
/// deadline/publication sorting. The heavy lifting is done by the pure
/// <see cref="AssignmentFilterService"/>; this class only wires data.
/// </summary>
public sealed partial class AssignmentsViewModel : ObservableObject
{
    private readonly ILocalDataStore _store;
    private readonly IClassroomSyncService _sync;
    private readonly AssignmentDetailViewModel _detail;
    private readonly ILogger<AssignmentsViewModel> _logger;

    private List<AssignmentFilterEntry> _allEntries = [];
    private IReadOnlyDictionary<string, string> _courseNames =
        new Dictionary<string, string>();

    [ObservableProperty] public partial bool IsBusy { get; set; }
    [ObservableProperty] public partial string? StatusMessage { get; set; }
    [ObservableProperty] public partial bool IsEmpty { get; set; }
    [ObservableProperty] public partial CourseFilterItem? SelectedCourseFilter { get; set; }
    [ObservableProperty] public partial TopicFilterItem? SelectedTopicFilter { get; set; }
    [ObservableProperty] public partial StatusFilterItem? SelectedStatusFilter { get; set; }
    [ObservableProperty] public partial SortOrderItem? SelectedSortOrder { get; set; }

    public ObservableCollection<CourseFilterItem> CourseFilters { get; } = [];
    public ObservableCollection<TopicFilterItem> TopicFilters { get; } = [];
    public ObservableCollection<AssignmentItemViewModel> Assignments { get; } = [];

    public IReadOnlyList<StatusFilterItem> StatusFilters { get; } =
    [
        new() { Status = AssignmentStatusFilter.All, Name = L.T("Filter_All") },
        new() { Status = AssignmentStatusFilter.New, Name = L.T("Filter_New") },
        new() { Status = AssignmentStatusFilter.NotSubmitted, Name = L.T("Filter_NotSubmitted") },
        new() { Status = AssignmentStatusFilter.Submitted, Name = L.T("Filter_Submitted") },
        new() { Status = AssignmentStatusFilter.Overdue, Name = L.T("Filter_Overdue") },
    ];

    public IReadOnlyList<SortOrderItem> SortOrders { get; } =
    [
        new() { Order = AssignmentSortOrder.DueDateAscending, Name = L.T("Sort_ByDueDate") },
        new() { Order = AssignmentSortOrder.DueDateDescending, Name = L.T("Sort_ByDueDateDesc") },
        new() { Order = AssignmentSortOrder.PublishedDescending, Name = L.T("Sort_ByPublishedDesc") },
        new() { Order = AssignmentSortOrder.PublishedAscending, Name = L.T("Sort_ByPublishedAsc") },
    ];

    public AssignmentsViewModel(
        ILocalDataStore store,
        IClassroomSyncService sync,
        AssignmentDetailViewModel detail,
        ILogger<AssignmentsViewModel> logger)
    {
        _store = store;
        _sync = sync;
        _detail = detail;
        _logger = logger;

        SelectedStatusFilter = StatusFilters[0];
        SelectedSortOrder = SortOrders[0];
    }

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var courses = await _store.LoadCoursesAsync(cancellationToken).ConfigureAwait(true);
        var assignments = await _store.LoadAssignmentsAsync(cancellationToken).ConfigureAwait(true);
        var topics = await _store.LoadTopicsAsync(cancellationToken).ConfigureAwait(true);
        var submissionStates = await _store.LoadSubmissionStatesAsync(cancellationToken).ConfigureAwait(true);

        var courseNames = courses.ToDictionary(c => c.Id, c => c.Name, StringComparer.Ordinal);
        var submissionMap = submissionStates.ToDictionary(s => s.CourseWorkId, s => s.State, StringComparer.Ordinal);
        var topicNames = topics.ToDictionary(t => t.Id, t => t.Name, StringComparer.Ordinal);

        _courseNames = courseNames;
        _allEntries = assignments
            .Select(a => new AssignmentFilterEntry(
                Source: a,
                Submission: submissionMap.TryGetValue(a.Id, out var state) ? state : null,
                TopicName: a.TopicId is { } topicId ? topicNames.GetValueOrDefault(topicId) : null))
            .ToList();

        var previousCourse = SelectedCourseFilter?.CourseId;
        var previousTopic = SelectedTopicFilter?.TopicId;

        CourseFilters.Clear();
        CourseFilters.Add(new CourseFilterItem { CourseId = null, Name = L.T("Filter_AllCourses") });
        foreach (var course in courses.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            CourseFilters.Add(new CourseFilterItem { CourseId = course.Id, Name = course.Name });
        }

        SelectedCourseFilter = CourseFilters.FirstOrDefault(f => f.CourseId == previousCourse)
                               ?? CourseFilters.FirstOrDefault();

        // Topic filters depend on the course selection; building them here
        // keeps SelectedTopicFilter pointing at the same topic when possible.
        var courseFilter = SelectedCourseFilter?.CourseId;
        var previousTopicWithinCourse = courseFilter is null || _allEntries.Exists(
            e => (courseFilter == null || e.Source.CourseId == courseFilter)
                 && e.Source.TopicId == previousTopic)
            ? previousTopic
            : null;

        TopicFilters.Clear();
        TopicFilters.Add(new TopicFilterItem { TopicId = null, Name = L.T("Topic_All") });
        foreach (var (topicId, topicName) in VisibleTopics(courseFilter))
        {
            TopicFilters.Add(new TopicFilterItem { TopicId = topicId, Name = topicName });
        }

        if (TopicFilters.Count > 1)
        {
            TopicFilters.Add(new TopicFilterItem { TopicId = string.Empty, Name = L.T("Topic_None") });
        }

        SelectedTopicFilter = TopicFilters.FirstOrDefault(f => f.TopicId == previousTopicWithinCourse)
                              ?? TopicFilters.FirstOrDefault();

        ApplyFilter();
    }

    partial void OnSelectedCourseFilterChanged(CourseFilterItem? value)
    {
        // The topic list depends on the chosen course.
        var previousTopic = SelectedTopicFilter?.TopicId;

        TopicFilters.Clear();
        TopicFilters.Add(new TopicFilterItem { TopicId = null, Name = L.T("Topic_All") });
        foreach (var (topicId, topicName) in VisibleTopics(value?.CourseId))
        {
            TopicFilters.Add(new TopicFilterItem { TopicId = topicId, Name = topicName });
        }

        if (TopicFilters.Count > 1)
        {
            TopicFilters.Add(new TopicFilterItem { TopicId = string.Empty, Name = L.T("Topic_None") });
        }

        SelectedTopicFilter = TopicFilters.FirstOrDefault(f => f.TopicId == previousTopic)
                              ?? TopicFilters.FirstOrDefault();
        ApplyFilter();
    }

    partial void OnSelectedTopicFilterChanged(TopicFilterItem? value) => ApplyFilter();
    partial void OnSelectedStatusFilterChanged(StatusFilterItem? value) => ApplyFilter();
    partial void OnSelectedSortOrderChanged(SortOrderItem? value) => ApplyFilter();

    /// <summary>Topic ids visible in the current course filter, with resolved names.</summary>
    private IEnumerable<(string TopicId, string Name)> VisibleTopics(string? courseId) =>
        _allEntries
            .Where(e => courseId is null || e.Source.CourseId == courseId)
            .Where(e => !string.IsNullOrEmpty(e.Source.TopicId))
            .GroupBy(e => e.Source.TopicId!, StringComparer.Ordinal)
            .Select(g => (TopicId: g.Key, Name: g.Select(e => e.TopicName).FirstOrDefault() ?? "—"))
            .OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase);

    private void ApplyFilter()
    {
        var options = new AssignmentFilterOptions(
            CourseId: SelectedCourseFilter?.CourseId,
            TopicId: SelectedTopicFilter?.TopicId,
            Status: SelectedStatusFilter?.Status ?? AssignmentStatusFilter.All,
            Sort: SelectedSortOrder?.Order ?? AssignmentSortOrder.DueDateAscending);

        var filtered = AssignmentFilterService.Apply(_allEntries, options, DateTimeOffset.Now);

        var items = filtered
            .Select(e => AssignmentItemFactory.Create(
                e.Source,
                _courseNames,
                SubmissionLookup(e),
                TopicNameLookup(e)))
            .ToList();

        // Every item opens its own full view.
        foreach (var item in items)
        {
            item.OpenCommand = new RelayCommand(() => _detail.Open(item));
        }

        Assignments.Clear();
        foreach (var item in items)
        {
            Assignments.Add(item);
        }

        IsEmpty = Assignments.Count == 0;
    }

    private static IReadOnlyDictionary<string, SubmissionState> SubmissionLookup(AssignmentFilterEntry entry) =>
        entry.Submission is { } state
            ? new Dictionary<string, SubmissionState> { [entry.Source.Id] = state }
            : new Dictionary<string, SubmissionState>();

    private static IReadOnlyDictionary<string, string> TopicNameLookup(AssignmentFilterEntry entry) =>
        string.IsNullOrEmpty(entry.Source.TopicId)
            ? new Dictionary<string, string>()
            : new Dictionary<string, string> { [entry.Source.TopicId!] = entry.TopicName ?? "—" };

    [RelayCommand]
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        StatusMessage = null;
        try
        {
            await _sync.SyncAsync(cancellationToken).ConfigureAwait(true);
            await LoadAsync(cancellationToken).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Assignments refresh failed");
            StatusMessage = ErrorMessages.For(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
