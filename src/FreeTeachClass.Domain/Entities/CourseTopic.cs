namespace FreeTeachClass.Domain.Entities;

/// <summary>
/// A topic of a Google Classroom course (<c>Topic</c> resource). Assignments
/// reference topics only by id, so the names must be fetched separately.
/// </summary>
public sealed record CourseTopic(
    string Id,
    string CourseId,
    string Name);
