using FreeTeachClass.Application.Services;
using FreeTeachClass.Domain.Entities;
using FreeTeachClass.Domain.Enums;

namespace FreeTeachClass.Application.Tests;

internal static class TestData
{
    public static Course Course(
        string id = "course-1",
        string name = "Математика",
        CourseState state = CourseState.Active) =>
        new(id, name, Section: null, Room: null, DescriptionHeading: null, state,
            CreationTime: DateTimeOffset.UnixEpoch, UpdateTime: DateTimeOffset.UnixEpoch);

    public static Assignment Assignment(
        string id = "work-1",
        string courseId = "course-1",
        string title = "Домашка",
        DateTimeOffset? dueAt = null,
        AssignmentState state = AssignmentState.Published,
        string? topicId = null,
        DateTimeOffset? creationTime = null) =>
        new(
            Id: id,
            CourseId: courseId,
            Title: title,
            Description: null,
            DueAt: dueAt,
            State: state,
            Source: AssignmentSource.GoogleClassroom,
            WorkType: AssignmentWorkType.Assignment,
            CreationTime: creationTime ?? DateTimeOffset.UnixEpoch,
            UpdateTime: creationTime ?? DateTimeOffset.UnixEpoch,
            MaxPoints: null,
            TopicId: topicId,
            Materials: Array.Empty<CourseMaterial>());

    public static Announcement Announcement(
        string id = "ann-1",
        string courseId = "course-1",
        string? text = null,
        string? creatorUserId = null) =>
        new(
            Id: id,
            CourseId: courseId,
            Text: text,
            CreatorUserId: creatorUserId,
            CreatorName: null,
            CreationTime: DateTimeOffset.UnixEpoch,
            UpdateTime: DateTimeOffset.UnixEpoch,
            Materials: Array.Empty<CourseMaterial>(),
            AlternateLink: null);

    public static UpcomingLesson UpcomingLesson(
        string id = "lesson-1",
        string announcementId = "ann-1",
        string courseId = "course-1",
        LessonStatus status = LessonStatus.Draft,
        DateTimeOffset? startsAt = null) =>
        new(
            Id: id,
            AnnouncementId: announcementId,
            CourseId: courseId,
            Subject: "Математика",
            SubjectFromCourse: false,
            StartsAt: startsAt ?? new DateTimeOffset(2026, 11, 16, 13, 10, 0, TimeSpan.Zero),
            Url: "https://meet.google.com/abc-defg-hijk",
            Kind: LessonKind.GoogleMeet,
            IsAmbiguous: false,
            YearAssumed: false,
            Status: status,
            CreatedAtUtc: DateTimeOffset.UnixEpoch);
}
