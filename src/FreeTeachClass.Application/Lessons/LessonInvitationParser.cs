using System.Text.RegularExpressions;
using FreeTeachClass.Application.Services;
using FreeTeachClass.Domain.Entities;
using FreeTeachClass.Domain.Enums;

namespace FreeTeachClass.Application.Lessons;

/// <summary>A lesson invitation recognized inside one announcement.</summary>
public sealed record LessonInvitation(
    string AnnouncementId,
    string CourseId,
    string? Subject,
    bool SubjectFromCourse,
    DateTimeOffset StartsAt,
    string? Url,
    LessonKind Kind,
    bool IsAmbiguous,
    bool YearAssumed);

/// <summary>
/// Recognizes online-lesson invitations in Classroom announcement texts
/// (Russian and Ukrainian), for example:
/// <c>"16.11.26. Запрошую о 13.10 на урок з математики за посиланням
/// https://meet.google.com/abc-defg-hijk"</c>.
/// <para>
/// Pure and deterministic: no I/O; the caller supplies "now" and the time
/// zone (the local machine zone in production, UTC in tests). The result is
/// always a <em>draft</em> — nothing is ever added to the calendar without
/// user confirmation, and low-confidence recognitions are flagged with
/// <see cref="LessonInvitation.IsAmbiguous"/>.
/// </para>
/// <para>
/// Date and time are never confused: the full date (day.month.year or a
/// month name) is matched first and its span is excluded from the time
/// search; "16.11.26" can never be read as "16:11".
/// </para>
/// </summary>
public static partial class LessonInvitationParser
{
    // ---- links -----------------------------------------------------------

    private static readonly Regex UrlRegex = new(
        @"(?:https?://|www\.)[^\s<>""'\]}]+",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private const string TrailingPunctuation = ".,;:!?\"'»”";

    /// <summary>
    /// Hosts that reliably identify an online-lesson platform. A link on one
    /// of these is accepted even when the wording gives no extra context.
    /// </summary>
    private static readonly (string HostSuffix, LessonKind Kind)[] KnownPlatforms =
    [
        ("meet.google.com", LessonKind.GoogleMeet),
        ("zoom.us", LessonKind.Zoom),
        ("teams.microsoft.com", LessonKind.MicrosoftTeams),
        ("teams.live.com", LessonKind.MicrosoftTeams),
        ("meet.jit.si", LessonKind.Jitsi),
    ];

    // ---- date & time -----------------------------------------------------

    /// <summary>dd.mm.yy(yy) and dd/mm/yyyy — the day comes first in ru and uk texts.</summary>
    [GeneratedRegex(@"(?<![\d])(\d{1,2})[./](\d{1,2})[./](\d{2}|\d{4})(?![\d])", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex FullDateRegex();

    /// <summary>"16 листопада 2026", "16 ноября" — month names in genitive (and nominative) ru/uk.</summary>
    [GeneratedRegex(
        @"(?<![\d])(\d{1,2})\s+(січня|лютого|березня|квітня|травня|червня|липня|серпня|вересня|жовтня|листопада|грудня|січень|лютий|березень|квітень|травень|червень|липень|серпень|вересень|жовтень|листопад|грудень|января|февраля|марта|апреля|мая|июня|июля|августа|сентября|октября|ноября|декабря)(?:\s+(\d{4}))?",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex MonthNameDateRegex();

    /// <summary>"о 13.10", "в 13:10" — an explicit time preposition makes the reading reliable.</summary>
    [GeneratedRegex(@"(?:^|[^\p{L}\d])(?:о|об|в|at|about)\s+(\d{1,2})[.:](\d{2})(?![\d])", RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex TimeWithPrepositionRegex();

    /// <summary>"13:10", "13.10" without a preposition — a supported time form.</summary>
    [GeneratedRegex(@"(?<![\d.])(\d{1,2})[.:](\d{2})(?![\d])", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex TimePlainRegex();

    /// <summary>"о 13 10" — separated by a space; understood, but easy to misread, so never auto-trusted.</summary>
    [GeneratedRegex(@"(?:^|[^\p{L}\d])(?:о|об|в|at)\s+(\d{1,2})\s+(\d{2})(?![\d])", RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex TimeSpacedRegex();

    // ---- subject ---------------------------------------------------------

    private static readonly (string[] Keys, string Canonical)[] SubjectDictionary =
    [
        (["математик"], "Математика"),
        (["алгебр"], "Алгебра"),
        (["геометр"], "Геометрия"),
        (["українськ", "украинском язык"], "Украинский язык"),
        (["англійськ", "английск"], "Английский язык"),
        (["літер", "литер"], "Литература"),
        (["фізик", "физик"], "Физика"),
        (["хімі", "хими"], "Химия"),
        (["біолог", "биолог"], "Биология"),
        (["істор", "истор"], "История"),
        (["географ"], "География"),
        (["інформат", "информат"], "Информатика"),
        (["образотвор", "малюван", "рисован", "ізо"], "ИЗО"),
        (["музик"], "Музыка"),
        (["фізкультур", "физкультур", "фізвихован"], "Физкультура"),
        (["трудов", "технолог"], "Технологии"),
        (["природознав"], "Природоведение"),
        (["основи здоров", "основ здоров"], "Основы здоровья"),
        (["громадянськ", "правознав"], "Обществознание"),
        (["польськ", "польском"], "Польский язык"),
        (["німецьк", "немецк"], "Немецкий язык"),
        (["французьк", "французск"], "Французский язык"),
    ];

    /// <summary>Words that make a generic (non-platform) link count as a lesson invitation.</summary>
    private static readonly string[] LessonWordHints =
    [
        "урок", "занятт", "консультац", "лекц", "пар",
        "lesson", "class", "meeting", "збор", "собран",
    ];

    /// <summary>
    /// Tries to recognize a lesson invitation in one announcement.
    /// Returns null when the text contains no link, or a link without any
    /// lesson context (no date, no time, no lesson wording).
    /// </summary>
    /// <param name="announcement">The announcement to analyze.</param>
    /// <param name="courseName">Fallback subject when the text names none.</param>
    /// <param name="now">Current moment; used to resolve an assumed year and relative days.</param>
    /// <param name="zone">Time zone of the lesson time (the local machine zone in production).</param>
    public static LessonInvitation? Parse(
        Announcement announcement,
        string courseName,
        DateTimeOffset now,
        TimeZoneInfo? zone = null)
    {
        ArgumentNullException.ThrowIfNull(announcement);

        zone ??= TimeZoneInfo.Local;
        var text = announcement.Text;
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var link = FindLessonLink(text, out var linkIsKnown, out var hasLessonWording);
        if (link is null)
        {
            return null;
        }

        var (date, time, timeIsConfident, yearAssumed) = FindStart(text, now, zone);
        if (date is null && time is null && !hasLessonWording && !linkIsKnown)
        {
            // A bare link without any lesson context is not an invitation;
            // a link on a known lesson platform still is.
            return null;
        }

        var ambiguous = false;

        var day = date ?? DateOnly.FromDateTime(now.LocalDateTime);
        if (date is null)
        {
            // No date at all: the draft starts today until the user fixes it.
            ambiguous = true;
        }

        var timeOfDay = time ?? new TimeOnly(0, 0);
        if (time is null || !timeIsConfident)
        {
            ambiguous = true;
        }

        if (!linkIsKnown)
        {
            ambiguous = true;
        }

        var localDateTime = day.ToDateTime(timeOfDay);
        var startsAt = new DateTimeOffset(localDateTime, zone.GetUtcOffset(localDateTime));

        var (subject, fromCourse) = FindSubject(text, courseName);

        return new LessonInvitation(
            AnnouncementId: announcement.Id,
            CourseId: announcement.CourseId,
            Subject: subject,
            SubjectFromCourse: fromCourse,
            StartsAt: startsAt,
            Url: link,
            Kind: ClassifyLink(link),
            IsAmbiguous: ambiguous,
            YearAssumed: yearAssumed);
    }

    // ---- links -----------------------------------------------------------

    private static string? FindLessonLink(
        string text,
        out bool isKnownPlatform,
        out bool hasLessonWording)
    {
        isKnownPlatform = false;
        // Lesson-word hints are matched on the lowercased text so "Урок"
        // capitalized at the start of a sentence still counts.
        hasLessonWording = ContainsAny(text.ToLowerInvariant(), LessonWordHints);

        string? first = null;
        string? known = null;
        foreach (Match match in UrlRegex.Matches(text))
        {
            var url = TrimTrailingPunctuation(match.Value);
            if (url.Length == 0)
            {
                continue;
            }

            first ??= ToAbsoluteUrl(url);
            if (known is null && IsKnownPlatformUrl(url))
            {
                known = ToAbsoluteUrl(url);
            }
        }

        if (known is not null)
        {
            isKnownPlatform = true;
            return known;
        }

        if (first is null)
        {
            return null;
        }

        // A link on an unknown host is usable only when the wording itself
        // talks about a lesson/meeting — otherwise it may be homework material.
        return hasLessonWording ? first : null;
    }

    private static bool IsKnownPlatformUrl(string url) =>
        Array.Exists(KnownPlatforms, p => url.Contains(p.HostSuffix, StringComparison.OrdinalIgnoreCase));

    public static LessonKind ClassifyLink(string url)
    {
        foreach (var (hostSuffix, kind) in KnownPlatforms)
        {
            if (url.Contains(hostSuffix, StringComparison.OrdinalIgnoreCase))
            {
                return kind;
            }
        }

        return ExternalLinkResolver.Resolve(url, allowMailto: false) is not null
            ? LessonKind.OtherOnline
            : LessonKind.Unknown;
    }

    // ---- date & time -----------------------------------------------------

    /// <summary>Finds the start (date, time) of the lesson in the text.</summary>
    private static (DateOnly? Date, TimeOnly? Time, bool TimeIsConfident, bool YearAssumed) FindStart(
        string text,
        DateTimeOffset now,
        TimeZoneInfo zone)
    {
        // 1) A full numeric date (day.month.year) wins; its span is excluded
        //    from the time search so "16.11.26" is never read as "16:11".
        var dateMatch = FullDateRegex().Match(text);
        if (dateMatch.Success)
        {
            var date = TryCreateDate(
                int.Parse(dateMatch.Groups[1].Value),
                int.Parse(dateMatch.Groups[2].Value),
                dateMatch.Groups[3].Value.Length == 2
                    ? 2000 + int.Parse(dateMatch.Groups[3].Value)
                    : int.Parse(dateMatch.Groups[3].Value));
            if (date is not null)
            {
                var (time, confident) = FindTime(text, dateMatch.Index, dateMatch.Length);
                return (date, time, confident, false);
            }
        }

        // 2) A month-name date ("16 листопада 2026", "16 ноября"); the year
        //    may be omitted — then it is assumed and shown for confirmation.
        var namedMatch = MonthNameDateRegex().Match(text);
        if (namedMatch.Success)
        {
            var hasYear = namedMatch.Groups[3].Success;
            var day = int.Parse(namedMatch.Groups[1].Value);
            var month = MonthNumber(namedMatch.Groups[2].Value);
            var year = hasYear ? int.Parse(namedMatch.Groups[3].Value) : ResolveAssumedYear(now, day, month, zone);
            var date = TryCreateDate(day, month, year);
            if (date is not null)
            {
                var (time, confident) = FindTime(text, namedMatch.Index, namedMatch.Length);
                return (date, time, confident, !hasYear);
            }
        }

        // 3) No explicit date. Relative words ("сьогодні", "завтра") still
        //    give a date; otherwise the draft starts today and is flagged.
        DateOnly? relative = ResolveRelativeDay(text, now);
        var (relativeTime, relativeConfident) = FindTime(text, -1, 0);
        return (relative, relativeTime, relativeConfident, false);
    }

    /// <summary>
    /// Picks the year that makes the stated day/month the nearest future one
    /// (today or later, tolerating a lesson earlier today).
    /// </summary>
    private static int ResolveAssumedYear(DateTimeOffset now, int day, int month, TimeZoneInfo zone)
    {
        foreach (var year in new[] { now.Year, now.Year + 1 })
        {
            var candidate = TryCreateDate(day, month, year);
            if (candidate is null)
            {
                continue;
            }

            var candidateStart = candidate.Value.ToDateTime(TimeOnly.MinValue);
            var candidateUtc = new DateTimeOffset(candidateStart, zone.GetUtcOffset(candidateStart));
            if (candidateUtc >= now.AddDays(-1))
            {
                return year;
            }
        }

        return now.Year;
    }

    /// <summary>
    /// Finds the lesson time. "о/в 13.10" and plain "13.10" are confident;
    /// the spaced "о 13 10" is understood but never auto-trusted. Matches
    /// overlapping the date span are skipped so a date is never re-read
    /// as a time.
    /// </summary>
    private static (TimeOnly? Time, bool Confident) FindTime(string text, int excludeIndex, int excludeLength)
    {
        var spaced = TimeSpacedRegex().Match(text);
        if (spaced.Success && !Overlaps(spaced, excludeIndex, excludeLength))
        {
            var time = TryCreateTime(int.Parse(spaced.Groups[1].Value), int.Parse(spaced.Groups[2].Value));
            if (time is not null)
            {
                return (time, Confident: false);
            }
        }

        var withPreposition = TimeWithPrepositionRegex().Match(text);
        if (withPreposition.Success && !Overlaps(withPreposition, excludeIndex, excludeLength))
        {
            var time = TryCreateTime(
                int.Parse(withPreposition.Groups[1].Value),
                int.Parse(withPreposition.Groups[2].Value));
            if (time is not null)
            {
                return (time, Confident: true);
            }
        }

        var plain = TimePlainRegex().Match(text);
        if (plain.Success && !Overlaps(plain, excludeIndex, excludeLength))
        {
            var time = TryCreateTime(int.Parse(plain.Groups[1].Value), int.Parse(plain.Groups[2].Value));
            if (time is not null)
            {
                return (time, Confident: true);
            }
        }

        return (null, Confident: false);
    }

    private static bool Overlaps(Match match, int excludeIndex, int excludeLength) =>
        excludeLength > 0
        && match.Index < excludeIndex + excludeLength
        && excludeIndex < match.Index + match.Length;

    private static DateOnly? ResolveRelativeDay(string text, DateTimeOffset now)
    {
        var lowered = text.ToLowerInvariant();
        if (ContainsAny(lowered, ["сьогодні", "сегодня", "today"]))
        {
            return DateOnly.FromDateTime(now.LocalDateTime);
        }

        if (ContainsAny(lowered, ["завтра", "післязавтра", "tomorrow"]))
        {
            return ContainsAny(lowered, ["післязавтра"])
                ? DateOnly.FromDateTime(now.LocalDateTime.AddDays(2))
                : DateOnly.FromDateTime(now.LocalDateTime.AddDays(1));
        }

        return null;
    }

    private static DateOnly? TryCreateDate(int day, int month, int year)
    {
        if (month is < 1 or > 12 || day is < 1 or > 31 || year is < 2000 or > 2100)
        {
            return null;
        }

        try
        {
            return new DateOnly(year, month, day);
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    private static TimeOnly? TryCreateTime(int hour, int minute)
    {
        if (hour is < 0 or > 23 || minute is < 0 or > 59)
        {
            return null;
        }

        return new TimeOnly(hour, minute);
    }

    private static int MonthNumber(string name) => name.ToLowerInvariant() switch
    {
        "січня" or "січень" or "января" => 1,
        "лютого" or "лютий" or "февраля" => 2,
        "березня" or "березень" or "марта" => 3,
        "квітня" or "квітень" or "апреля" => 4,
        "травня" or "травень" or "мая" => 5,
        "червня" or "червень" or "июня" => 6,
        "липня" or "липень" or "июля" => 7,
        "серпня" or "серпень" or "августа" => 8,
        "вересня" or "вересень" or "сентября" => 9,
        "жовтня" or "жовтень" or "октября" => 10,
        "листопада" or "листопад" or "ноября" => 11,
        _ => 12, // грудня / грудень / декабря
    };

    // ---- subject ---------------------------------------------------------

    private static (string? Subject, bool FromCourse) FindSubject(string text, string courseName)
    {
        var lowered = text.ToLowerInvariant();
        foreach (var (keys, canonical) in SubjectDictionary)
        {
            if (keys.Any(k => lowered.Contains(k, StringComparison.Ordinal)))
            {
                return (canonical, false);
            }
        }

        return string.IsNullOrWhiteSpace(courseName) ? (null, false) : (courseName, true);
    }

    // ---- helpers ---------------------------------------------------------

    private static bool ContainsAny(string text, string[] keys) =>
        Array.Exists(keys, k => text.Contains(k, StringComparison.Ordinal));

    private static string TrimTrailingPunctuation(string value)
    {
        var end = value.Length;
        while (end > 0 && TrailingPunctuation.Contains(value[end - 1]))
        {
            end--;
        }

        return value[..end];
    }

    private static string ToAbsoluteUrl(string value) =>
        value.StartsWith("www.", StringComparison.OrdinalIgnoreCase)
            ? "https://" + value
            : value;
}
