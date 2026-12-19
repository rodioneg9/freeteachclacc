using FreeTeachClass.App.Services;
using FreeTeachClass.Application.Services;
using FreeTeachClass.Domain.Entities;

namespace FreeTeachClass.App.ViewModels;

/// <summary>One announcement card in the "Объявления" list.</summary>
public sealed class AnnouncementItemViewModel
{
    public required string Id { get; init; }
    public required string CourseId { get; init; }
    public required string CourseName { get; init; }

    /// <summary>Display name of the author; falls back to a localized "unknown".</summary>
    public required string AuthorText { get; init; }

    /// <summary>Full announcement text as Google returned it (links stay raw — LinkTextBlock makes them clickable).</summary>
    public string? Text { get; init; }

    /// <summary>Publication date shown in the card ("16.11.2026, 13:10").</summary>
    public required string PublishedText { get; init; }

    /// <summary>Attachments of the announcement, rendered like assignment materials.</summary>
    public IReadOnlyList<AssignmentMaterialViewModel> Materials { get; init; } = [];

    /// <summary>"3 материала" — a short summary for the card.</summary>
    public string? MaterialsText { get; init; }

    /// <summary>Link to the announcement in the Classroom web UI, when Google provides a valid official one.</summary>
    public Uri? ClassroomUri => ClassroomLinkResolver.Resolve(AlternateLink);

    public bool HasClassroomLink => ClassroomUri is not null;

    public bool HasMaterials => Materials.Count > 0;

    private string? AlternateLink { get; init; }

    public static AnnouncementItemViewModel Create(
        Announcement announcement,
        string courseName)
    {
        var materials = announcement.Materials
            .Select(AssignmentItemFactory.CreateMaterial)
            .ToArray();

        var author = !string.IsNullOrWhiteSpace(announcement.CreatorName)
            ? announcement.CreatorName
            : L.T("Announcements_AuthorUnknown");

        return new AnnouncementItemViewModel
        {
            Id = announcement.Id,
            CourseId = announcement.CourseId,
            CourseName = courseName,
            AuthorText = author,
            Text = announcement.Text,
            PublishedText = announcement.CreationTime.ToLocalTime().ToString("dd.MM.yyyy, HH:mm"),
            Materials = materials,
            MaterialsText = materials.Length > 0
                ? L.F(PluralKey(materials.Length), materials.Length)
                : null,
            AlternateLink = announcement.AlternateLink,
        };
    }

    private static string PluralKey(int count)
    {
        var absolute = Math.Abs(count);
        if (absolute % 100 is >= 11 and <= 14)
        {
            return "Materials_Many";
        }

        return (absolute % 10) switch
        {
            1 => "Materials_One",
            2 or 3 or 4 => "Materials_Few",
            _ => "Materials_Many",
        };
    }
}
