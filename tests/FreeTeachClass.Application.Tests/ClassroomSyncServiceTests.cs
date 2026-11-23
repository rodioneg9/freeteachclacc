using FreeTeachClass.Application.Abstractions;
using FreeTeachClass.Application.Services;
using FreeTeachClass.Domain.Abstractions;
using FreeTeachClass.Domain.Entities;
using FreeTeachClass.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;

namespace FreeTeachClass.Application.Tests;

public class ClassroomSyncServiceTests
{
    [Fact]
    public async Task SyncWritesCoursesAssignmentsAndTimestampToStore()
    {
        var course = TestData.Course(id: "c1");
        var assignment = TestData.Assignment(id: "a1", courseId: "c1");
        var dataSource = new FakeDataSource(
            [course],
            new Dictionary<string, List<Assignment>> { ["c1"] = [assignment] });
        var store = new FakeStore();
        var service = new ClassroomSyncService(dataSource, store, NullLogger<ClassroomSyncService>.Instance);

        var result = await service.SyncAsync(CancellationToken.None);

        Assert.Equal(1, result.CoursesSynced);
        Assert.Equal(1, result.AssignmentsSynced);
        Assert.Equal(0, result.CoursesFailed);
        Assert.Single(store.Courses);
        Assert.Single(store.Assignments);
        Assert.NotNull(store.LastSyncUtc);
    }

    [Fact]
    public async Task FailingOneCourseDoesNotAbortTheWholeSync()
    {
        var good = TestData.Course(id: "good");
        var bad = TestData.Course(id: "bad");
        var dataSource = new FakeDataSource(
            [good, bad],
            new Dictionary<string, List<Assignment>>
            {
                ["good"] = [TestData.Assignment(courseId: "good")],
            });
        var store = new FakeStore();
        var service = new ClassroomSyncService(dataSource, store, NullLogger<ClassroomSyncService>.Instance);

        var result = await service.SyncAsync(CancellationToken.None);

        Assert.Equal(1, result.CoursesSynced);
        Assert.Equal(1, result.AssignmentsSynced);
        Assert.Equal(1, result.CoursesFailed);
        Assert.Single(store.Assignments);
        Assert.NotNull(store.LastSyncUtc);
    }

    [Fact]
    public async Task CancelledSyncThrowsAndKeepsStoreEmpty()
    {
        var dataSource = new FakeDataSource(
            [TestData.Course()],
            new Dictionary<string, List<Assignment>>());
        var store = new FakeStore();
        var service = new ClassroomSyncService(dataSource, store, NullLogger<ClassroomSyncService>.Instance);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.SyncAsync(cts.Token));

        Assert.Empty(store.Courses);
        Assert.Empty(store.Assignments);
    }

    [Fact]
    public async Task SyncWritesAnnouncementsTopicsSubmissionsAndResolvesAuthors()
    {
        var course = TestData.Course(id: "c1");
        var announcement = TestData.Announcement(id: "ann-1", courseId: "c1", creatorUserId: "teacher-1");
        var topic = new CourseTopic("t1", "c1", "Алгебра");
        var submission = new StudentSubmissionSummary("c1", "a1", SubmissionState.TurnedIn);
        var dataSource = new FakeDataSource(
            [course],
            new Dictionary<string, List<Assignment>> { ["c1"] = [TestData.Assignment(id: "a1", courseId: "c1")] },
            announcements: new Dictionary<string, List<Announcement>> { ["c1"] = [announcement] },
            topics: new Dictionary<string, List<CourseTopic>> { ["c1"] = [topic] },
            submissions: [submission],
            userNames: new Dictionary<string, string> { ["teacher-1"] = "Іван Панасюк" });
        var store = new FakeStore();
        var service = new ClassroomSyncService(dataSource, store, NullLogger<ClassroomSyncService>.Instance);

        var result = await service.SyncAsync(CancellationToken.None);

        Assert.Equal(1, result.AnnouncementsSynced);
        Assert.Equal(1, result.TopicsSynced);
        Assert.Equal(0, result.LessonsDetected);
        var stored = Assert.Single(store.Announcements);
        Assert.Equal("Іван Панасюк", stored.CreatorName);
        Assert.Single(store.Topics);
        Assert.Single(store.SubmissionStates);
    }

    [Fact]
    public async Task SyncDetectsLessonInvitationsFromAnnouncements()
    {
        var course = TestData.Course(id: "c1");
        var announcement = TestData.Announcement(
            id: "ann-1",
            courseId: "c1",
            text: "16.11.26. Запрошую о 13.10 на урок з математики за посиланням https://meet.google.com/abc-defg-hijk");
        var dataSource = new FakeDataSource(
            [course],
            new Dictionary<string, List<Assignment>>(),
            announcements: new Dictionary<string, List<Announcement>> { ["c1"] = [announcement] });
        var store = new FakeStore();
        var service = new ClassroomSyncService(dataSource, store, NullLogger<ClassroomSyncService>.Instance);

        var result = await service.SyncAsync(CancellationToken.None);

        Assert.Equal(1, result.LessonsDetected);
        var lesson = Assert.Single(store.UpcomingLessons);
        Assert.Equal("ann-1", lesson.AnnouncementId);
        Assert.Equal("c1", lesson.CourseId);
        Assert.Equal(LessonStatus.Draft, lesson.Status);
        Assert.Equal(LessonKind.GoogleMeet, lesson.Kind);
    }

    [Fact]
    public async Task RepeatedSyncDoesNotDuplicateLessons()
    {
        var course = TestData.Course(id: "c1");
        var announcement = TestData.Announcement(
            id: "ann-1",
            courseId: "c1",
            text: "16.11.26. Запрошую о 13.10 на урок з математики за посиланням https://meet.google.com/abc-defg-hijk");
        var dataSource = new FakeDataSource(
            [course],
            new Dictionary<string, List<Assignment>>(),
            announcements: new Dictionary<string, List<Announcement>> { ["c1"] = [announcement] });
        var store = new FakeStore();
        var service = new ClassroomSyncService(dataSource, store, NullLogger<ClassroomSyncService>.Instance);

        await service.SyncAsync(CancellationToken.None);
        var second = await service.SyncAsync(CancellationToken.None);

        var lesson = Assert.Single(store.UpcomingLessons);
        Assert.Equal("ann-1", lesson.AnnouncementId);
        // The draft is refreshed in place: still exactly one draft after the re-sync.
        Assert.Equal(1, second.LessonsDetected);
    }

    [Fact]
    public async Task ConfirmedLessonSurvivesResync()
    {
        var course = TestData.Course(id: "c1");
        var announcement = TestData.Announcement(
            id: "ann-1",
            courseId: "c1",
            text: "16.11.26. Запрошую о 13.10 на урок з математики за посиланням https://meet.google.com/abc-defg-hijk");
        var dataSource = new FakeDataSource(
            [course],
            new Dictionary<string, List<Assignment>>(),
            announcements: new Dictionary<string, List<Announcement>> { ["c1"] = [announcement] });
        var store = new FakeStore();
        var service = new ClassroomSyncService(dataSource, store, NullLogger<ClassroomSyncService>.Instance);

        await service.SyncAsync(CancellationToken.None);
        var first = Assert.Single(store.UpcomingLessons);
        store.UpcomingLessons.Clear();
        store.UpcomingLessons.Add(first with { Status = LessonStatus.Confirmed });

        var second = await service.SyncAsync(CancellationToken.None);

        var lesson = Assert.Single(store.UpcomingLessons);
        Assert.Equal(LessonStatus.Confirmed, lesson.Status);
        Assert.Equal(0, second.LessonsDetected);
    }

    private sealed class FakeDataSource : IClassroomDataSource
    {
        private readonly IReadOnlyList<Course> _courses;
        private readonly IReadOnlyDictionary<string, List<Assignment>> _assignments;
        private readonly IReadOnlyDictionary<string, List<Announcement>> _announcements;
        private readonly IReadOnlyDictionary<string, List<CourseTopic>> _topics;
        private readonly IReadOnlyList<StudentSubmissionSummary> _submissions;
        private readonly IReadOnlyDictionary<string, string> _userNames;

        public FakeDataSource(
            IReadOnlyList<Course> courses,
            IReadOnlyDictionary<string, List<Assignment>> assignments,
            IReadOnlyDictionary<string, List<Announcement>>? announcements = null,
            IReadOnlyDictionary<string, List<CourseTopic>>? topics = null,
            IReadOnlyList<StudentSubmissionSummary>? submissions = null,
            IReadOnlyDictionary<string, string>? userNames = null)
        {
            _courses = courses;
            _assignments = assignments;
            _announcements = announcements ?? new Dictionary<string, List<Announcement>>();
            _topics = topics ?? new Dictionary<string, List<CourseTopic>>();
            _submissions = submissions ?? [];
            _userNames = userNames ?? new Dictionary<string, string>();
        }

        public Task<IReadOnlyList<Course>> GetCoursesAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(_courses);
        }

        public Task<IReadOnlyList<Assignment>> GetAssignmentsAsync(
            string courseId,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!_assignments.TryGetValue(courseId, out var list))
            {
                throw new HttpRequestException($"course {courseId} unavailable");
            }

            return Task.FromResult<IReadOnlyList<Assignment>>(list);
        }

        public Task<IReadOnlyList<Announcement>> GetAnnouncementsAsync(
            string courseId,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _announcements.TryGetValue(courseId, out var list);
            return Task.FromResult<IReadOnlyList<Announcement>>(list ?? []);
        }

        public Task<IReadOnlyList<CourseTopic>> GetTopicsAsync(
            string courseId,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _topics.TryGetValue(courseId, out var list);
            return Task.FromResult<IReadOnlyList<CourseTopic>>(list ?? []);
        }

        public Task<IReadOnlyList<StudentSubmissionSummary>> GetSubmissionStatesAsync(
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(_submissions);
        }

        public Task<IReadOnlyDictionary<string, string>> GetUserNamesAsync(
            IReadOnlyCollection<string> userIds,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<string, string>>(
                new Dictionary<string, string>(_userNames));
    }

    private sealed class FakeStore : ILocalDataStore
    {
        public List<Course> Courses { get; } = [];
        public List<Assignment> Assignments { get; } = [];
        public List<Announcement> Announcements { get; } = [];
        public List<CourseTopic> Topics { get; } = [];
        public List<StudentSubmissionSummary> SubmissionStates { get; } = [];
        public List<UpcomingLesson> UpcomingLessons { get; } = [];
        public DateTimeOffset? LastSyncUtc { get; private set; }
        public UserProfile? User { get; private set; }

        public Task<UserProfile?> LoadUserAsync(CancellationToken cancellationToken) =>
            Task.FromResult(User);

        public Task SaveUserAsync(UserProfile user, CancellationToken cancellationToken)
        {
            User = user;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Course>> LoadCoursesAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Course>>(Courses);

        public Task SaveCoursesAsync(IReadOnlyList<Course> courses, CancellationToken cancellationToken)
        {
            Courses.Clear();
            Courses.AddRange(courses);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Assignment>> LoadAssignmentsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Assignment>>(Assignments);

        public Task SaveAssignmentsAsync(
            IReadOnlyList<Assignment> assignments,
            CancellationToken cancellationToken)
        {
            Assignments.Clear();
            Assignments.AddRange(assignments);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Announcement>> LoadAnnouncementsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Announcement>>(Announcements);

        public Task SaveAnnouncementsAsync(
            IReadOnlyList<Announcement> announcements,
            CancellationToken cancellationToken)
        {
            Announcements.Clear();
            Announcements.AddRange(announcements);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<CourseTopic>> LoadTopicsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CourseTopic>>(Topics);

        public Task SaveTopicsAsync(IReadOnlyList<CourseTopic> topics, CancellationToken cancellationToken)
        {
            Topics.Clear();
            Topics.AddRange(topics);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<StudentSubmissionSummary>> LoadSubmissionStatesAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<StudentSubmissionSummary>>(SubmissionStates);

        public Task SaveSubmissionStatesAsync(
            IReadOnlyList<StudentSubmissionSummary> submissions,
            CancellationToken cancellationToken)
        {
            SubmissionStates.Clear();
            SubmissionStates.AddRange(submissions);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<UpcomingLesson>> LoadUpcomingLessonsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<UpcomingLesson>>(UpcomingLessons);

        public Task SaveUpcomingLessonsAsync(
            IReadOnlyList<UpcomingLesson> lessons,
            CancellationToken cancellationToken)
        {
            UpcomingLessons.Clear();
            UpcomingLessons.AddRange(lessons);
            return Task.CompletedTask;
        }

        public Task<DateTimeOffset?> LoadLastSyncUtcAsync(CancellationToken cancellationToken) =>
            Task.FromResult(LastSyncUtc);

        public Task SaveLastSyncUtcAsync(DateTimeOffset syncedAtUtc, CancellationToken cancellationToken)
        {
            LastSyncUtc = syncedAtUtc;
            return Task.CompletedTask;
        }

        public Task ClearAsync(CancellationToken cancellationToken)
        {
            Courses.Clear();
            Assignments.Clear();
            Announcements.Clear();
            Topics.Clear();
            SubmissionStates.Clear();
            UpcomingLessons.Clear();
            User = null;
            LastSyncUtc = null;
            return Task.CompletedTask;
        }
    }
}
