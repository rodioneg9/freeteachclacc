using FreeTeachClass.Domain.Entities;

namespace FreeTeachClass.Domain.Abstractions;

/// <summary>
/// Remote source of Classroom data. The UI layer must never call this directly;
/// the Application layer owns the sync flow.
/// </summary>
public interface IClassroomDataSource
{
    /// <summary>Fetches every course the user can see (active by default), following pagination.</summary>
    Task<IReadOnlyList<Course>> GetCoursesAsync(CancellationToken cancellationToken);

    /// <summary>Fetches the coursework assigned to the user in a single course.</summary>
    Task<IReadOnlyList<Assignment>> GetAssignmentsAsync(string courseId, CancellationToken cancellationToken);

    /// <summary>Fetches published announcements of a single course.</summary>
    Task<IReadOnlyList<Announcement>> GetAnnouncementsAsync(string courseId, CancellationToken cancellationToken);

    /// <summary>Fetches topic names of a single course (assignments reference topics by id only).</summary>
    Task<IReadOnlyList<CourseTopic>> GetTopicsAsync(string courseId, CancellationToken cancellationToken);

    /// <summary>
    /// Fetches the signed-in student's submission states for all coursework
    /// in one request ("me" wildcard). Powers the submitted / not-submitted
    /// filters without a call per assignment.
    /// </summary>
    Task<IReadOnlyList<StudentSubmissionSummary>> GetSubmissionStatesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Best-effort resolution of user ids (announcement authors) to display
    /// names. The Classroom API may deny the call depending on the account;
    /// failures leave the name null and never throw.
    /// </summary>
    Task<IReadOnlyDictionary<string, string>> GetUserNamesAsync(
        IReadOnlyCollection<string> userIds,
        CancellationToken cancellationToken);
}
