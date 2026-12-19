using FreeTeachClass.Application.Lessons;
using FreeTeachClass.Domain.Entities;
using FreeTeachClass.Domain.Enums;

namespace FreeTeachClass.Application.Tests;

public class UpcomingLessonMergerTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 15, 10, 0, 0, TimeSpan.Zero);

    private static LessonInvitation Invitation(
        string announcementId = "ann-1",
        string courseId = "course-1",
        string? subject = "Математика",
        DateTimeOffset? startsAt = null,
        string? url = "https://meet.google.com/abc-defg-hijk") =>
        new(
            AnnouncementId: announcementId,
            CourseId: courseId,
            Subject: subject,
            SubjectFromCourse: false,
            StartsAt: startsAt ?? new DateTimeOffset(2026, 11, 16, 13, 10, 0, TimeSpan.Zero),
            Url: url,
            Kind: LessonKind.GoogleMeet,
            IsAmbiguous: false,
            YearAssumed: false);

    // ---- dedup -------------------------------------------------------------

    [Fact]
    public void SameAnnouncementNeverProducesTwoLessons()
    {
        var invitation = Invitation();
        var existing = new List<UpcomingLesson>
        {
            TestData.UpcomingLesson(id: "lesson-1", announcementId: "ann-1"),
        };

        var merged = UpcomingLessonMerger.Merge(existing, [invitation], Now);

        var lesson = Assert.Single(merged);
        Assert.Equal("lesson-1", lesson.Id);
    }

    [Fact]
    public void ResyncingTheSameAnnouncementsDoesNotDuplicate()
    {
        var invitations = new[] { Invitation("ann-1"), Invitation("ann-2") };

        var first = UpcomingLessonMerger.Merge([], invitations, Now);
        var second = UpcomingLessonMerger.Merge(first, invitations, Now);

        Assert.Equal(2, second.Count);
        Assert.Equal(2, second.Select(l => l.AnnouncementId).Distinct().Count());
    }

    [Fact]
    public void DraftIsRefreshedButKeepsItsIdentity()
    {
        var existing = new List<UpcomingLesson>
        {
            TestData.UpcomingLesson(
                id: "lesson-1",
                announcementId: "ann-1",
                startsAt: new DateTimeOffset(2026, 11, 16, 9, 0, 0, TimeSpan.Zero)),
        };
        var invitation = Invitation(announcementId: "ann-1", subject: "Физика", startsAt: new DateTimeOffset(2026, 11, 17, 13, 10, 0, TimeSpan.Zero));

        var merged = UpcomingLessonMerger.Merge(existing, [invitation], Now);

        var lesson = Assert.Single(merged);
        Assert.Equal("lesson-1", lesson.Id);
        Assert.Equal("Физика", lesson.Subject);
        Assert.Equal(new DateTimeOffset(2026, 11, 17, 13, 10, 0, TimeSpan.Zero), lesson.StartsAt);
    }

    [Fact]
    public void ConfirmedLessonIsNotTouchedByResync()
    {
        var confirmed = TestData.UpcomingLesson(
            id: "lesson-1",
            announcementId: "ann-1",
            status: LessonStatus.Confirmed,
            startsAt: new DateTimeOffset(2026, 11, 20, 15, 0, 0, TimeSpan.Zero));
        var invitation = Invitation(announcementId: "ann-1", subject: "Физика", startsAt: new DateTimeOffset(2026, 11, 17, 13, 10, 0, TimeSpan.Zero));

        var merged = UpcomingLessonMerger.Merge([confirmed], [invitation], Now);

        var lesson = Assert.Single(merged);
        Assert.Equal(LessonStatus.Confirmed, lesson.Status);
        Assert.Equal(new DateTimeOffset(2026, 11, 20, 15, 0, 0, TimeSpan.Zero), lesson.StartsAt);
        Assert.Equal("Математика", lesson.Subject);
    }

    [Fact]
    public void DismissedLessonStaysDismissed()
    {
        var dismissed = TestData.UpcomingLesson(
            id: "lesson-1",
            announcementId: "ann-1",
            status: LessonStatus.Dismissed);
        var invitation = Invitation(announcementId: "ann-1");

        var merged = UpcomingLessonMerger.Merge([dismissed], [invitation], Now);

        var lesson = Assert.Single(merged);
        Assert.Equal(LessonStatus.Dismissed, lesson.Status);
    }

    [Fact]
    public void NewInvitationBecomesDraftWithFingerprintId()
    {
        var invitation = Invitation(
            announcementId: "ann-new",
            startsAt: new DateTimeOffset(2026, 11, 18, 10, 0, 0, TimeSpan.Zero),
            url: "https://meet.google.com/xyz-wabc-def");

        var merged = UpcomingLessonMerger.Merge([], [invitation], Now);

        var lesson = Assert.Single(merged);
        Assert.Equal(LessonStatus.Draft, lesson.Status);
        Assert.Equal(UpcomingLesson.BuildId("ann-new", invitation.StartsAt, invitation.Url), lesson.Id);
        Assert.Equal("ann-new", lesson.AnnouncementId);
        Assert.Equal("course-1", lesson.CourseId);
        Assert.Equal(Now, lesson.CreatedAtUtc);
    }

    // ---- ordering ----------------------------------------------------------

    [Fact]
    public void ResultIsSortedByStartsAt()
    {
        var invitations = new[]
        {
            Invitation("ann-late", startsAt: new DateTimeOffset(2026, 11, 20, 9, 0, 0, TimeSpan.Zero)),
            Invitation("ann-early", startsAt: new DateTimeOffset(2026, 11, 16, 8, 0, 0, TimeSpan.Zero)),
            Invitation("ann-mid", startsAt: new DateTimeOffset(2026, 11, 18, 12, 0, 0, TimeSpan.Zero)),
        };

        var merged = UpcomingLessonMerger.Merge([], invitations, Now);

        Assert.Equal(
            ["ann-early", "ann-mid", "ann-late"],
            merged.Select(l => l.AnnouncementId));
    }

    [Fact]
    public void ExistingLessonsKeepTheirPlaceInTheSortedResult()
    {
        var existing = new List<UpcomingLesson>
        {
            TestData.UpcomingLesson(id: "old", announcementId: "ann-old", startsAt: new DateTimeOffset(2026, 11, 10, 9, 0, 0, TimeSpan.Zero)),
        };
        var invitations = new[] { Invitation("ann-new", startsAt: new DateTimeOffset(2026, 11, 16, 8, 0, 0, TimeSpan.Zero)) };

        var merged = UpcomingLessonMerger.Merge(existing, invitations, Now);

        Assert.Equal(["ann-old", "ann-new"], merged.Select(l => l.AnnouncementId));
    }
}
