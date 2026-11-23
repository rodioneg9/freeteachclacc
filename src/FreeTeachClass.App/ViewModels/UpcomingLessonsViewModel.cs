using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FreeTeachClass.App.Services;
using FreeTeachClass.Application.Lessons;
using FreeTeachClass.Application.Services;
using FreeTeachClass.Domain.Abstractions;
using FreeTeachClass.Domain.Entities;
using FreeTeachClass.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace FreeTeachClass.App.ViewModels;

/// <summary>
/// Drafts (recognized automatically, waiting for the user) and confirmed
/// lessons. Nothing becomes confirmed without an explicit user action here;
/// dismissed lessons stay hidden and are never resurrected by a re-sync.
/// </summary>
public sealed partial class UpcomingLessonsViewModel : ObservableObject
{
    private readonly ILocalDataStore _store;
    private readonly IClassroomSyncService _sync;
    private readonly ILogger<UpcomingLessonsViewModel> _logger;

    [ObservableProperty] public partial bool IsBusy { get; set; }
    [ObservableProperty] public partial string? StatusMessage { get; set; }
    [ObservableProperty] public partial bool IsEmpty { get; set; }

    public ObservableCollection<UpcomingLessonItemViewModel> Lessons { get; } = [];

    /// <summary>The page subscribes to this to open the edit dialog.</summary>
    public event Action<UpcomingLessonItemViewModel>? EditRequested;

    public UpcomingLessonsViewModel(
        ILocalDataStore store,
        IClassroomSyncService sync,
        ILogger<UpcomingLessonsViewModel> logger)
    {
        _store = store;
        _sync = sync;
        _logger = logger;
    }

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var courses = await _store.LoadCoursesAsync(cancellationToken).ConfigureAwait(true);
        var lessons = await _store.LoadUpcomingLessonsAsync(cancellationToken).ConfigureAwait(true);

        var courseNames = courses.ToDictionary(c => c.Id, c => c.Name, StringComparer.Ordinal);

        // Drafts that need attention first, then by start time. Dismissed
        // lessons are hidden everywhere.
        var items = lessons
            .Where(l => l.Status != LessonStatus.Dismissed)
            .OrderBy(l => l.Status == LessonStatus.Draft ? 0 : 1)
            .ThenBy(l => l.StartsAt)
            .Select(l => new UpcomingLessonItemViewModel
            {
                Source = l,
                CourseName = courseNames.GetValueOrDefault(l.CourseId, "—"),
            })
            .ToList();

        // Commands live on the items: x:Bind inside a DataTemplate cannot
        // reach the page root (same pattern as the assignments list).
        foreach (var item in items)
        {
            var captured = item;
            item.ConfirmCommand = new RelayCommand(() => Confirm(captured));
            item.EditCommand = new RelayCommand(() => Edit(captured));
            item.DismissCommand = new RelayCommand(() => Dismiss(captured));
        }

        Lessons.Clear();
        foreach (var item in items)
        {
            Lessons.Add(item);
        }

        IsEmpty = Lessons.Count == 0;
    }

    [RelayCommand]
    private void Confirm(UpcomingLessonItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        _ = ApplyStatusAsync(item, LessonStatus.Confirmed);
    }

    [RelayCommand]
    private void Dismiss(UpcomingLessonItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        _ = ApplyStatusAsync(item, LessonStatus.Dismissed);
    }

    [RelayCommand]
    private void Edit(UpcomingLessonItemViewModel? item)
    {
        if (item is not null)
        {
            EditRequested?.Invoke(item);
        }
    }

    /// <summary>
    /// Applies the values edited in the dialog. The lesson keeps its id, so
    /// deduplication by announcement stays intact across re-syncs.
    /// </summary>
    public async Task ApplyEditAsync(
        UpcomingLessonItemViewModel item,
        string subject,
        DateOnly date,
        TimeOnly time,
        string? url)
    {
        var lesson = item.Source;
        var localDateTime = date.ToDateTime(time);
        var startsAt = new DateTimeOffset(localDateTime, TimeZoneInfo.Local.GetUtcOffset(localDateTime));

        var updated = lesson with
        {
            Subject = subject,
            SubjectFromCourse = false,
            StartsAt = startsAt,
            Url = url,
            Kind = LessonInvitationParser.ClassifyLink(url ?? string.Empty),
        };

        await SaveUpdatedAsync(item, updated).ConfigureAwait(true);
    }

    private async Task ApplyStatusAsync(UpcomingLessonItemViewModel item, LessonStatus status)
    {
        await SaveUpdatedAsync(item, item.Source with { Status = status }).ConfigureAwait(true);
    }

    private async Task SaveUpdatedAsync(UpcomingLessonItemViewModel item, UpcomingLesson updated)
    {
        try
        {
            var all = await _store.LoadUpcomingLessonsAsync(CancellationToken.None).ConfigureAwait(true);
            var list = all.ToList();
            var index = list.FindIndex(l => l.Id == updated.Id);
            if (index >= 0)
            {
                list[index] = updated;
                await _store.SaveUpcomingLessonsAsync(list, CancellationToken.None).ConfigureAwait(true);
            }

            await LoadAsync(CancellationToken.None).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to update lesson {LessonId}", updated.Id);
            StatusMessage = ErrorMessages.For(ex);
        }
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
            _logger.LogWarning(ex, "Upcoming lessons refresh failed");
            StatusMessage = ErrorMessages.For(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
