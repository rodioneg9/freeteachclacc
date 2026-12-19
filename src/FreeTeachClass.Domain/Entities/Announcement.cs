using FreeTeachClass.Domain.Enums;

namespace FreeTeachClass.Domain.Entities;

/// <summary>
/// A course announcement ("стрічка" / announcement stream) from Google
/// Classroom. Maps to the <c>Announcement</c> resource; the author is stored
/// as a raw <c>creatorUserId</c> — resolving it to a name is a best-effort
/// step done by the infrastructure layer, API-optional and nullable.
/// </summary>
public sealed record Announcement(
    string Id,
    string CourseId,
    string? Text,
    string? CreatorUserId,
    string? CreatorName,
    DateTimeOffset CreationTime,
    DateTimeOffset UpdateTime,
    IReadOnlyList<CourseMaterial> Materials,
    string? AlternateLink = null);
