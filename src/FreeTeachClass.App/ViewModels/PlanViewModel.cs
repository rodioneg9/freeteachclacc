using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FreeTeachClass.App.Services;
using FreeTeachClass.Application.Services;
using FreeTeachClass.Domain.Abstractions;
using FreeTeachClass.Domain.Entities;
using FreeTeachClass.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace FreeTeachClass.App.ViewModels;

/// <summary>
/// Plan view: confirmed lessons and published assignments with due dates,
/// merged into a single chronological list.
/// </summary>
public sealed partial class PlanViewModel : ObservableObject
{
    private readonly ILocalDataStore _store;
    private readonly AssignmentDetailViewModel _detail;
    private readonly ILogger<PlanViewModel> _logger;

    [ObservableProperty] public partial bool IsEmpty { get; set; }

    public ObservableCollection<object> Entries { get; } = [];

    /// <summary>Backward-compatible access to lessons only.</summary>
    public IReadOnlyList<PlanLessonItemViewModel> Lessons =>
        Entries.OfType<PlanLessonItemViewModel>().ToList();

    public PlanViewModel(
        ILocalDataStore store,
        AssignmentDetailViewModel detail,
        ILogger<PlanViewModel> logger)
    {
        _store = store;
        _detail = detail;
        _logger = logger;
    }

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var courses = await _store.LoadCoursesAsync(cancellationToken).ConfigureAwait(true);
            var courseNames = courses.ToDictionary(c => c.Id, c => c.Name, StringComparer.Ordinal);

            // 1. Confirmed lessons
            var lessons = await _store.LoadUpcomingLessonsAsync(cancellationToken).ConfigureAwait(true);
            var lessonEntries = lessons
                .Where(l => l.Status == LessonStatus.Confirmed)
                .OrderBy(l => l.StartsAt)
                .Select(l => PlanLessonItemViewModel.Create(
                    l,
                    courseNames.GetValueOrDefault(l.CourseId, "—")))
                .Cast<object>();

            // 2. Published assignments with due dates
            var assignments = await _store.LoadAssignmentsAsync(cancellationToken).ConfigureAwait(true);
            var assignmentEntries = assignments
                .Where(a => a.State == AssignmentState.Published && a.DueAt != null)
                .OrderBy(a => a.DueAt)
                .Select(a => CreatePlanAssignmentItem(a, courseNames))
                .Cast<object>();

            // 3. Merge and sort chronologically; lessons before assignments on tie
            var allEntries = lessonEntries
                .Concat(assignmentEntries)
                .OrderBy(e => e is PlanLessonItemViewModel l ? l.Source.StartsAt : ((PlanAssignmentItemViewModel)e).DueAt)
                .ThenBy(e => e is PlanLessonItemViewModel ? 0 : 1)
                .ToList();

            // Replace contents in one batch to avoid per-item change notifications.
            Entries.Clear();
            foreach (var entry in allEntries)
            {
                Entries.Add(entry);
            }

            IsEmpty = Entries.Count == 0;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Plan load failed");
        }
    }

    private PlanAssignmentItemViewModel CreatePlanAssignmentItem(
        Assignment assignment,
        IReadOnlyDictionary<string, string> courseNames)
    {
        var dueAt = assignment.DueAt!.Value;
        var isOverdue = dueAt < DateTimeOffset.Now;

        // Reuse the existing factory to get the ClassroomUri and HasClassroomLink
        var item = AssignmentItemFactory.Create(
            assignment,
            courseNames,
            submissionStates: null,
            topicNames: null);

        return new PlanAssignmentItemViewModel
        {
            Id = assignment.Id,
            Title = string.IsNullOrWhiteSpace(assignment.Title)
                ? L.T("Common_Untitled")
                : assignment.Title,
            CourseName = courseNames.GetValueOrDefault(assignment.CourseId, "—"),
            DueAt = dueAt,
            DueText = DateText.Format(dueAt, DateTimeOffset.Now),
            IsOverdue = isOverdue,
            ClassroomUri = item.ClassroomUri,
            HasClassroomLink = item.HasClassroomLink,
            OpenCommand = new RelayCommand(() => _detail.Open(item))
        };
    }
}
