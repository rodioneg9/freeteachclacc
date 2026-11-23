using FreeTeachClass.Domain.Enums;

namespace FreeTeachClass.Domain.Entities;

/// <summary>
/// The state of the signed-in student's submission for one course work item,
/// kept as a light summary for filters ("выполненные / невыполненные").
/// The full <see cref="AssignmentSubmission"/> is still fetched on demand by
/// the assignment detail screen.
/// </summary>
public sealed record StudentSubmissionSummary(
    string CourseId,
    string CourseWorkId,
    SubmissionState State);
