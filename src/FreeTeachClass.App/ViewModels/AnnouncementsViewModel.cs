using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FreeTeachClass.App.Services;
using FreeTeachClass.Application.Services;
using FreeTeachClass.Domain.Abstractions;
using Microsoft.Extensions.Logging;

namespace FreeTeachClass.App.ViewModels;

public sealed class AnnouncementCourseFilterItem
{
    public string? CourseId { get; init; }
    public required string Name { get; init; }
}

/// <summary>
/// Announcements of all courses, newest first, with a per-course filter.
/// Reads the local cache only; Google is touched through the sync service.
/// </summary>
public sealed partial class AnnouncementsViewModel : ObservableObject
{
    private readonly ILocalDataStore _store;
    private readonly IClassroomSyncService _sync;
    private readonly ILogger<AnnouncementsViewModel> _logger;

    private List<AnnouncementItemViewModel> _allItems = [];

    [ObservableProperty] public partial bool IsBusy { get; set; }
    [ObservableProperty] public partial string? StatusMessage { get; set; }
    [ObservableProperty] public partial bool IsEmpty { get; set; }
    [ObservableProperty] public partial AnnouncementCourseFilterItem? SelectedCourseFilter { get; set; }

    public ObservableCollection<AnnouncementCourseFilterItem> CourseFilters { get; } = [];
    public ObservableCollection<AnnouncementItemViewModel> Announcements { get; } = [];

    public AnnouncementsViewModel(
        ILocalDataStore store,
        IClassroomSyncService sync,
        ILogger<AnnouncementsViewModel> logger)
    {
        _store = store;
        _sync = sync;
        _logger = logger;
    }

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var courses = await _store.LoadCoursesAsync(cancellationToken).ConfigureAwait(true);
        var announcements = await _store.LoadAnnouncementsAsync(cancellationToken).ConfigureAwait(true);

        var courseNames = courses.ToDictionary(c => c.Id, c => c.Name, StringComparer.Ordinal);

        // Newest first is the whole point of an announcement feed.
        _allItems = announcements
            .OrderByDescending(a => a.CreationTime)
            .ThenBy(a => a.Id, StringComparer.Ordinal)
            .Select(a => AnnouncementItemViewModel.Create(
                a,
                courseNames.GetValueOrDefault(a.CourseId, "—")))
            .ToList();

        var previous = SelectedCourseFilter?.CourseId;

        CourseFilters.Clear();
        CourseFilters.Add(new AnnouncementCourseFilterItem { CourseId = null, Name = L.T("Filter_AllCourses") });
        foreach (var course in courses.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            CourseFilters.Add(new AnnouncementCourseFilterItem { CourseId = course.Id, Name = course.Name });
        }

        SelectedCourseFilter = CourseFilters.FirstOrDefault(f => f.CourseId == previous)
                               ?? CourseFilters.FirstOrDefault();
    }

    partial void OnSelectedCourseFilterChanged(AnnouncementCourseFilterItem? value) => ApplyFilter();

    private void ApplyFilter()
    {
        Announcements.Clear();

        var filtered = SelectedCourseFilter?.CourseId is { } courseId
            ? _allItems.Where(a => a.CourseId == courseId)
            : _allItems;

        foreach (var item in filtered)
        {
            Announcements.Add(item);
        }

        IsEmpty = Announcements.Count == 0;
    }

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
            _logger.LogWarning(ex, "Announcements refresh failed");
            StatusMessage = ErrorMessages.For(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
