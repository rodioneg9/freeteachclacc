using System.Security.Cryptography;
using System.Text;
using FreeTeachClass.Domain.Enums;

namespace FreeTeachClass.Domain.Entities;

/// <summary>
/// A lesson recognized from a Classroom announcement by
/// <c>LessonInvitationParser</c>, waiting on the "Предстоящие уроки" screen.
/// <para>
/// <see cref="StartsAt"/> is expressed in the user's local time zone (the
/// parser builds it from local date/time components). <see cref="Id"/> is a
/// deterministic fingerprint of (announcement, start time, link), so a
/// re-sync produces the same id instead of a duplicate.
/// </para>
/// </summary>
public sealed record UpcomingLesson(
    string Id,
    string AnnouncementId,
    string CourseId,
    string? Subject,

    /// <summary>The subject came from the course name, not from the text.</summary>
    bool SubjectFromCourse,
    DateTimeOffset StartsAt,
    string? Url,
    LessonKind Kind,

    /// <summary>Recognition is not reliable (e.g. "о 13 10" without punctuation).</summary>
    bool IsAmbiguous,

    /// <summary>The announcement did not state a year; one was assumed.</summary>
    bool YearAssumed,
    LessonStatus Status,
    DateTimeOffset CreatedAtUtc)
{
    /// <summary>
    /// Stable identity of a recognized lesson: the same announcement with the
    /// same parsed start time and link always produces the same id.
    /// </summary>
    public static string BuildId(string announcementId, DateTimeOffset startsAt, string? url)
    {
        var payload = string.Join('|',
            announcementId,
            startsAt.ToUniversalTime().Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture),
            url ?? string.Empty);

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        var builder = new StringBuilder(bytes.Length * 2);
        foreach (var b in bytes)
        {
            builder.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
        }

        return builder.ToString();
    }
}
