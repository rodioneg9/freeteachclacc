namespace FreeTeachClass.Domain.Enums;

/// <summary>
/// Lifecycle of a lesson recognized from a Classroom announcement. Nothing
/// ever becomes <see cref="Confirmed"/> without an explicit user action.
/// </summary>
public enum LessonStatus
{
    /// <summary>Recognized automatically, waiting for the user's decision.</summary>
    Draft,

    /// <summary>The user checked (possibly corrected) the data and approved it.</summary>
    Confirmed,

    /// <summary>The user rejected the recognition; re-syncs must not bring it back.</summary>
    Dismissed,
}
