using FreeTeachClass.Domain.Entities;
using FreeTeachClass.Domain.Enums;

namespace FreeTeachClass.Application.Services;

/// <summary>Status dimension of the assignments list.</summary>
public enum AssignmentStatusFilter
{
    /// <summary>Everything the sync brought.</summary>
    All,

    /// <summary>Published recently (see <see cref="NewAssignmentWindowDays"/>), newest first.</summary>
    New,

    /// <summary>The student still has to turn them in.</summary>
    NotSubmitted,

    /// <summary>Turned in or graded and returned.</summary>
    Submitted,

    /// <summary>The deadline has passed and the work was not turned in.</summary>
    Overdue,
}

/// <summary>Sort dimension of the assignments list.</summary>
public enum AssignmentSortOrder
{
    /// <summary>Nearest deadlines on top; works without a deadline go last.</summary>
    DueDateAscending,

    DueDateDescending,

    /// <summary>Newest publication date first ("новые" view default).</summary>
    PublishedDescending,

    PublishedAscending,
}

/// <summary>Combined filter options for the assignments list.</summary>
public sealed record AssignmentFilterOptions(
    string? CourseId,
    string? TopicId,
    AssignmentStatusFilter Status,
    AssignmentSortOrder Sort);

/// <summary>
/// One filterable assignment: the domain record plus the per-student state
/// the list needs (submission state and resolved topic name).
/// </summary>
public sealed record AssignmentFilterEntry(
    Assignment Source,

    /// <summary>The student's submission state; null when Google has none yet.</summary>
    SubmissionState? Submission,

    /// <summary>Resolved topic name; null when the assignment has no topic.</summary>
    string? TopicName);

/// <summary>
/// Pure assignment list logic: combined course × topic × status filtering and
/// deadline/publication sorting. No I/O, no Google types — fully testable.
/// <para>
/// Publication date (<c>CreationTime</c>) and due date (<c>DueAt</c>) are
/// never mixed up: "новые" sorts by publication, deadlines always sort by
/// <see cref="Assignment.DueAt"/>. Works without a due date never appear as
/// overdue and are pushed to the end of deadline-ordered views.
/// </para>
/// </summary>
public static class AssignmentFilterService
{
    /// <summary>An assignment counts as "new" for this many days after publication.</summary>
    public const int NewAssignmentWindowDays = 7;

    public static IReadOnlyList<AssignmentFilterEntry> Apply(
        IReadOnlyList<AssignmentFilterEntry> entries,
        AssignmentFilterOptions options,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(entries);

        IEnumerable<AssignmentFilterEntry> filtered = entries;

        if (options.CourseId is { } courseId)
        {
            filtered = filtered.Where(e => e.Source.CourseId == courseId);
        }

        // TopicId filter: null = all topics; empty string = "без темы".
        if (options.TopicId is { } topicId)
        {
            filtered = topicId.Length == 0
                ? filtered.Where(e => string.IsNullOrEmpty(e.Source.TopicId))
                : filtered.Where(e => e.Source.TopicId == topicId);
        }

        filtered = options.Status switch
        {
            AssignmentStatusFilter.New => filtered.Where(e =>
                e.Source.CreationTime >= now.AddDays(-NewAssignmentWindowDays)),
            AssignmentStatusFilter.NotSubmitted => filtered.Where(IsNotSubmitted),
            AssignmentStatusFilter.Submitted => filtered.Where(e => !IsNotSubmitted(e)),
            AssignmentStatusFilter.Overdue => filtered.Where(e =>
                e.Source.DueAt is { } due && due < now && IsNotSubmitted(e)),
            _ => filtered,
        };

        var sorted = options.Sort switch
        {
            AssignmentSortOrder.PublishedDescending => filtered
                .OrderByDescending(e => e.Source.CreationTime)
                .ThenBy(e => e.Source.Title, StringComparer.CurrentCultureIgnoreCase),
            AssignmentSortOrder.PublishedAscending => filtered
                .OrderBy(e => e.Source.CreationTime)
                .ThenBy(e => e.Source.Title, StringComparer.CurrentCultureIgnoreCase),
            AssignmentSortOrder.DueDateDescending => filtered
                .OrderByDescending(e => e.Source.DueAt ?? DateTimeOffset.MinValue)
                .ThenBy(e => e.Source.Title, StringComparer.CurrentCultureIgnoreCase),
            _ => filtered
                .OrderBy(e => e.Source.DueAt is null ? 1 : 0)
                .ThenBy(e => e.Source.DueAt ?? DateTimeOffset.MaxValue)
                .ThenBy(e => e.Source.Title, StringComparer.CurrentCultureIgnoreCase),
        };

        return sorted.ToList();
    }

    /// <summary>A work needs attention when Google has no submission for it, or the submission is not in a final state.</summary>
    private static bool IsNotSubmitted(AssignmentFilterEntry entry) =>
        entry.Submission is not SubmissionState.TurnedIn and not SubmissionState.Returned;
}
