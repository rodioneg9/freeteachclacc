using FreeTeachClass.Domain.Entities;
using FreeTeachClass.Domain.Enums;

namespace FreeTeachClass.Application.Lessons;

/// <summary>
/// Merges freshly recognized invitations into the stored lesson list.
/// <list type="bullet">
/// <item>One announcement never produces two lessons: an existing entry for
/// the same announcement is updated in place (drafts) or left untouched
/// (confirmed / dismissed lessons belong to the user, not to the parser).</item>
/// <item>A dismissed invitation stays dismissed — re-syncing the same
/// announcement cannot resurrect it.</item>
/// <item>The id of an existing draft never changes, so UI selections stay
/// stable across syncs even if the user edited the draft meanwhile.</item>
/// </list>
/// </summary>
public static class UpcomingLessonMerger
{
    public static IReadOnlyList<UpcomingLesson> Merge(
        IReadOnlyList<UpcomingLesson> existing,
        IReadOnlyList<LessonInvitation> invitations,
        DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(existing);
        ArgumentNullException.ThrowIfNull(invitations);

        var lessons = existing.ToList();
        var byAnnouncement = lessons
            .GroupBy(l => l.AnnouncementId, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

        foreach (var invitation in invitations)
        {
            if (byAnnouncement.TryGetValue(invitation.AnnouncementId, out var present))
            {
                if (present.Status != LessonStatus.Draft)
                {
                    // Confirmed or dismissed: the user's decision wins.
                    continue;
                }

                // Refresh the draft's data but keep its identity.
                var index = lessons.IndexOf(present);
                lessons[index] = present with
                {
                    Subject = invitation.Subject,
                    SubjectFromCourse = invitation.SubjectFromCourse,
                    StartsAt = invitation.StartsAt,
                    Url = invitation.Url,
                    Kind = invitation.Kind,
                    IsAmbiguous = invitation.IsAmbiguous,
                    YearAssumed = invitation.YearAssumed,
                };
                continue;
            }

            var lesson = new UpcomingLesson(
                Id: UpcomingLesson.BuildId(invitation.AnnouncementId, invitation.StartsAt, invitation.Url),
                AnnouncementId: invitation.AnnouncementId,
                CourseId: invitation.CourseId,
                Subject: invitation.Subject,
                SubjectFromCourse: invitation.SubjectFromCourse,
                StartsAt: invitation.StartsAt,
                Url: invitation.Url,
                Kind: invitation.Kind,
                IsAmbiguous: invitation.IsAmbiguous,
                YearAssumed: invitation.YearAssumed,
                Status: LessonStatus.Draft,
                CreatedAtUtc: nowUtc);

            lessons.Add(lesson);
            byAnnouncement[invitation.AnnouncementId] = lesson;
        }

        return lessons
            .OrderBy(l => l.StartsAt)
            .ThenBy(l => l.CreatedAtUtc)
            .ToList();
    }
}
