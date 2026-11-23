using System.Net.Http.Headers;
using System.Text.Json;
using FreeTeachClass.Domain.Abstractions;
using FreeTeachClass.Domain.Entities;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Classroom.v1;
using Google.Apis.Services;
using Microsoft.Extensions.Logging;
using ApiAnnouncement = Google.Apis.Classroom.v1.Data.Announcement;
using ApiTopic = Google.Apis.Classroom.v1.Data.Topic;

namespace FreeTeachClass.Infrastructure.Google;

/// <summary>
/// Calls the official Google Classroom API v1 with the user's credential.
/// Handles pagination; the Application layer decides when to sync.
/// </summary>
public sealed class GoogleClassroomDataSource : IClassroomDataSource
{
    private const int PageSize = 100;
    private const string ApplicationName = "FreeTeachClass";

    private readonly IGoogleCredentialProvider _credentialProvider;
    private readonly ILogger<GoogleClassroomDataSource> _logger;

    public GoogleClassroomDataSource(
        IGoogleCredentialProvider credentialProvider,
        ILogger<GoogleClassroomDataSource> logger)
    {
        _credentialProvider = credentialProvider;
        _logger = logger;
    }

    public async Task<IReadOnlyList<Course>> GetCoursesAsync(CancellationToken cancellationToken)
    {
        var credential = await _credentialProvider.GetCredentialAsync(cancellationToken).ConfigureAwait(false);
        using var service = CreateService(credential);

        var courses = new List<Course>();
        var request = service.Courses.List();
        request.CourseStatesList = new[] { CoursesResource.ListRequest.CourseStatesEnum.ACTIVE };
        request.PageSize = PageSize;

        do
        {
            var page = await request.ExecuteAsync(cancellationToken).ConfigureAwait(false);
            if (page.Courses is not null)
            {
                courses.AddRange(page.Courses.Select(GoogleClassroomMapper.ToDomain));
            }

            request.PageToken = page.NextPageToken;
        }
        while (!string.IsNullOrEmpty(request.PageToken));

        _logger.LogDebug("Fetched {Count} active courses from Classroom", courses.Count);
        return courses;
    }

    public async Task<IReadOnlyList<Assignment>> GetAssignmentsAsync(
        string courseId,
        CancellationToken cancellationToken)
    {
        var credential = await _credentialProvider.GetCredentialAsync(cancellationToken).ConfigureAwait(false);
        using var service = CreateService(credential);

        var assignments = new List<Assignment>();

        // courses.courseWork.list with the read-only "me" scope
        // (classroom.coursework.me.readonly): coursework the signed-in user may
        // see. PUBLISHED is requested server-side — drafts are out of MVP scope
        // and students never receive drafts anyway.
        var request = service.Courses.CourseWork.List(courseId);
        request.CourseWorkStates = CoursesResource.CourseWorkResource.ListRequest.CourseWorkStatesEnum.PUBLISHED;
        request.PageSize = PageSize;

        do
        {
            var page = await request.ExecuteAsync(cancellationToken).ConfigureAwait(false);
            if (page.CourseWork is not null)
            {
                assignments.AddRange(page.CourseWork.Select(work =>
                    GoogleClassroomMapper.ToDomain(work, courseId)));
            }

            request.PageToken = page.NextPageToken;
        }
        while (!string.IsNullOrEmpty(request.PageToken));

        _logger.LogDebug("Fetched {Count} assignments for course {CourseId}", assignments.Count, courseId);
        return assignments;
    }

    public async Task<IReadOnlyList<Announcement>> GetAnnouncementsAsync(
        string courseId,
        CancellationToken cancellationToken)
    {
        var credential = await _credentialProvider.GetCredentialAsync(cancellationToken).ConfigureAwait(false);
        using var service = CreateService(credential);

        // PUBLISHED only: DRAFT announcements are visible to teachers, not to
        // the students this app is built for.
        var request = service.Courses.Announcements.List(courseId);
        request.AnnouncementStates = CoursesResource.AnnouncementsResource.ListRequest.AnnouncementStatesEnum.PUBLISHED;
        request.PageSize = PageSize;

        var announcements = new List<Announcement>();
        do
        {
            var page = await request.ExecuteAsync(cancellationToken).ConfigureAwait(false);
            if (page.Announcements is not null)
            {
                announcements.AddRange(page.Announcements.Select(a =>
                    GoogleClassroomMapper.ToDomain(a, courseId)));
            }

            request.PageToken = page.NextPageToken;
        }
        while (!string.IsNullOrEmpty(request.PageToken));

        _logger.LogDebug("Fetched {Count} announcements for course {CourseId}", announcements.Count, courseId);
        return announcements;
    }

    public async Task<IReadOnlyList<CourseTopic>> GetTopicsAsync(
        string courseId,
        CancellationToken cancellationToken)
    {
        var credential = await _credentialProvider.GetCredentialAsync(cancellationToken).ConfigureAwait(false);
        using var service = CreateService(credential);

        var request = service.Courses.Topics.List(courseId);
        request.PageSize = PageSize;

        var topics = new List<CourseTopic>();
        do
        {
            var page = await request.ExecuteAsync(cancellationToken).ConfigureAwait(false);
            if (page.Topic is not null)
            {
                topics.AddRange(page.Topic.Select(t => GoogleClassroomMapper.ToDomain(t, courseId)));
            }

            request.PageToken = page.NextPageToken;
        }
        while (!string.IsNullOrEmpty(request.PageToken));

        _logger.LogDebug("Fetched {Count} topics for course {CourseId}", topics.Count, courseId);
        return topics;
    }

    public async Task<IReadOnlyList<StudentSubmissionSummary>> GetSubmissionStatesAsync(
        CancellationToken cancellationToken)
    {
        var credential = await _credentialProvider.GetCredentialAsync(cancellationToken).ConfigureAwait(false);
        using var service = CreateService(credential);

        // The "-" wildcard for both course and courseWork is documented for
        // studentSubmissions.list when userId is "me": one request instead of
        // one per assignment.
        var request = service.Courses.CourseWork.StudentSubmissions.List("-", "-");
        request.UserId = "me";
        request.PageSize = PageSize;

        var submissions = new List<StudentSubmissionSummary>();
        do
        {
            var page = await request.ExecuteAsync(cancellationToken).ConfigureAwait(false);
            if (page.StudentSubmissions is not null)
            {
                submissions.AddRange(page.StudentSubmissions.Select(GoogleClassroomMapper.ToSummary));
            }

            request.PageToken = page.NextPageToken;
        }
        while (!string.IsNullOrEmpty(request.PageToken));

        _logger.LogDebug("Fetched {Count} submission states", submissions.Count);
        return submissions;
    }

    public async Task<IReadOnlyDictionary<string, string>> GetUserNamesAsync(
        IReadOnlyCollection<string> userIds,
        CancellationToken cancellationToken)
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);

        if (userIds.Count == 0)
        {
            return names;
        }

        try
        {
            var credential = await _credentialProvider.GetCredentialAsync(cancellationToken).ConfigureAwait(false);
            using var service = CreateService(credential);

            foreach (var userId in userIds)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var profile = await service.UserProfiles.Get(userId).ExecuteAsync(cancellationToken)
                        .ConfigureAwait(false);
                    var name = GoogleClassroomMapper.UserNameOrNull(profile);
                    if (name is not null)
                    {
                        names[userId] = name;
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Reading other users' profiles is permission-dependent;
                    // an author without a resolved name is shown without one.
                    _logger.LogDebug(ex, "Could not resolve name for user {UserId}", userId);
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Author name resolution failed entirely");
        }

        return names;
    }

    private static ClassroomService CreateService(ICredential credential) =>
        new(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = ApplicationName,
        });
}
