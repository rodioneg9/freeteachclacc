using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using FreeTeachClass.App.Services;
using FreeTeachClass.Domain.Abstractions;
using FreeTeachClass.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace FreeTeachClass.App.ViewModels;

/// <summary>
/// Confirmed lessons only. A lesson lands here after the user confirms it on
/// the "Предстоящие уроки" screen; drafts never leak into the plan.
/// </summary>
public sealed partial class PlanViewModel : ObservableObject
{
    private readonly ILocalDataStore _store;
    private readonly ILogger<PlanViewModel> _logger;

    [ObservableProperty] public partial bool IsEmpty { get; set; }

    public ObservableCollection<PlanLessonItemViewModel> Lessons { get; } = [];

    public PlanViewModel(
        ILocalDataStore store,
        ILogger<PlanViewModel> logger)
    {
        _store = store;
        _logger = logger;
    }

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var courses = await _store.LoadCoursesAsync(cancellationToken).ConfigureAwait(true);
            var lessons = await _store.LoadUpcomingLessonsAsync(cancellationToken).ConfigureAwait(true);

            var courseNames = courses.ToDictionary(c => c.Id, c => c.Name, StringComparer.Ordinal);

            var items = lessons
                .Where(l => l.Status == LessonStatus.Confirmed)
                .OrderBy(l => l.StartsAt)
                .Select(l => PlanLessonItemViewModel.Create(
                    l,
                    courseNames.GetValueOrDefault(l.CourseId, "—")))
                .ToList();

            Lessons.Clear();
            foreach (var item in items)
            {
                Lessons.Add(item);
            }

            IsEmpty = Lessons.Count == 0;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Plan load failed");
        }
    }
}
