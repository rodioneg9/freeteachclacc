using FreeTeachClass.Application.Lessons;
using FreeTeachClass.Domain.Abstractions;
using FreeTeachClass.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace FreeTeachClass.Application.Services;

public interface IClassroomSyncService
{
    /// <summary>
    /// Pulls courses, coursework, submission states, topics and announcements
    /// from Google Classroom and writes them to the local cache. Failing to
    /// sync a single course does not abort the run. Recognized lesson
    /// invitations are merged into the "Предстоящие уроки" drafts.
    /// </summary>
    Task<SyncResult> SyncAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Owns the sync pipeline: Google API → Application → local storage → UI.
/// UI never calls Google directly; it only reads the local cache.
/// </summary>
public sealed class ClassroomSyncService : IClassroomSyncService
{
    private readonly IClassroomDataSource _dataSource;
    private readonly ILocalDataStore _localDataStore;
    private readonly ILogger<ClassroomSyncService> _logger;

    public ClassroomSyncService(
        IClassroomDataSource dataSource,
        ILocalDataStore localDataStore,
        ILogger<ClassroomSyncService> logger)
    {
        _dataSource = dataSource;
        _localDataStore = localDataStore;
        _logger = logger;
    }

    public async Task<SyncResult> SyncAsync(CancellationToken cancellationToken)
    {
        var syncedAt = DateTimeOffset.UtcNow;
        var courses = await _dataSource.GetCoursesAsync(cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Fetched {Count} courses", courses.Count);

        var courseNames = courses.ToDictionary(c => c.Id, c => c.Name, StringComparer.Ordinal);
        var assignments = new List<Assignment>();
        var topics = new List<CourseTopic>();
        var announcements = new List<Announcement>();
        var failedCourses = 0;

        foreach (var course in courses)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var courseFailed = false;

            try
            {
                var courseAssignments = await _dataSource
                    .GetAssignmentsAsync(course.Id, cancellationToken)
                    .ConfigureAwait(false);
                assignments.AddRange(courseAssignments);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                courseFailed = true;
                _logger.LogWarning(ex, "Failed to fetch coursework for course {CourseId}", course.Id);
            }

            try
            {
                topics.AddRange(await _dataSource
                    .GetTopicsAsync(course.Id, cancellationToken)
                    .ConfigureAwait(false));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to fetch topics for course {CourseId}", course.Id);
            }

            try
            {
                announcements.AddRange(await _dataSource
                    .GetAnnouncementsAsync(course.Id, cancellationToken)
                    .ConfigureAwait(false));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to fetch announcements for course {CourseId}", course.Id);
            }

            if (courseFailed)
            {
                failedCourses++;
            }
        }

        var submissionStates = new List<StudentSubmissionSummary>();
        try
        {
            submissionStates.AddRange(await _dataSource
                .GetSubmissionStatesAsync(cancellationToken)
                .ConfigureAwait(false));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Submission states power the submitted/not-submitted filters;
            // without them those filters show "not submitted" for everything.
            _logger.LogWarning(ex, "Failed to fetch submission states");
        }

        await FillAuthorNamesAsync(announcements, cancellationToken).ConfigureAwait(false);
        var lessons = await DetectLessonsAsync(announcements, courseNames, syncedAt, cancellationToken)
            .ConfigureAwait(false);

        await _localDataStore.SaveCoursesAsync(courses, cancellationToken).ConfigureAwait(false);
        await _localDataStore.SaveAssignmentsAsync(assignments, cancellationToken).ConfigureAwait(false);
        await _localDataStore.SaveTopicsAsync(topics, cancellationToken).ConfigureAwait(false);
        await _localDataStore.SaveSubmissionStatesAsync(submissionStates, cancellationToken).ConfigureAwait(false);
        await _localDataStore.SaveAnnouncementsAsync(announcements, cancellationToken).ConfigureAwait(false);
        await _localDataStore.SaveUpcomingLessonsAsync(lessons, cancellationToken).ConfigureAwait(false);
        await _localDataStore.SaveLastSyncUtcAsync(syncedAt, cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "Sync finished: {Assignments} assignments, {Topics} topics, {Announcements} announcements," +
            " {Submissions} submission states, {Lessons} lessons total, {Failed} courses failed",
            assignments.Count,
            topics.Count,
            announcements.Count,
            submissionStates.Count,
            lessons.Count,
            failedCourses);

        return new SyncResult(
            courses.Count - failedCourses,
            assignments.Count,
            failedCourses,
            syncedAt,
            AnnouncementsSynced: announcements.Count,
            TopicsSynced: topics.Count,
            LessonsDetected: lessons.Count(l => l.Status == Domain.Enums.LessonStatus.Draft));
    }

    /// <summary>
    /// Resolves announcement authors to display names best-effort; failures
    /// leave the name empty and are logged without personal data.
    /// </summary>
    private async Task FillAuthorNamesAsync(List<Announcement> announcements, CancellationToken cancellationToken)
    {
        var authorIds = announcements
            .Select(a => a.CreatorUserId)
            .Where(id => id is not null)
            .Select(id => id!)
            .Distinct()
            .ToHashSet(StringComparer.Ordinal);

        if (authorIds.Count == 0)
        {
            return;
        }

        try
        {
            var names = await _dataSource.GetUserNamesAsync(authorIds, cancellationToken).ConfigureAwait(false);
            for (var i = 0; i < announcements.Count; i++)
            {
                var announcement = announcements[i];
                var name = names.GetValueOrDefault(announcement.CreatorUserId ?? string.Empty);
                if (name is not null)
                {
                    announcements[i] = announcement with { CreatorName = name };
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Announcement author resolution failed");
        }
    }

    /// <summary>
    /// Runs the invitation parser over the synced announcements and merges
    /// the results into the stored lessons (deduplication included).
    /// </summary>
    private async Task<IReadOnlyList<UpcomingLesson>> DetectLessonsAsync(
        IReadOnlyList<Announcement> announcements,
        IReadOnlyDictionary<string, string> courseNames,
        DateTimeOffset syncedAtUtc,
        CancellationToken cancellationToken)
    {
        var existing = await _localDataStore
            .LoadUpcomingLessonsAsync(cancellationToken)
            .ConfigureAwait(false);

        var invitations = new List<LessonInvitation>();
        foreach (var announcement in announcements)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var invitation = LessonInvitationParser.Parse(
                    announcement,
                    courseNames.GetValueOrDefault(announcement.CourseId, string.Empty),
                    DateTimeOffset.Now,
                    TimeZoneInfo.Local);
                if (invitation is not null)
                {
                    invitations.Add(invitation);
                }
            }
            catch (Exception ex)
            {
                // One unreadable announcement must never break the sync.
                _logger.LogWarning(
                    ex,
                    "Lesson recognition failed for announcement {AnnouncementId}",
                    announcement.Id);
            }
        }

        var merged = UpcomingLessonMerger.Merge(existing, invitations, syncedAtUtc);
        _logger.LogInformation(
            "Lesson detection: {Invitations} invitations, {Existing} existing, {Total} lessons stored",
            invitations.Count,
            existing.Count,
            merged.Count);
        return merged;
    }
}
