using FreeTeachClass.Application.Lessons;
using FreeTeachClass.Domain.Entities;
using FreeTeachClass.Domain.Enums;

namespace FreeTeachClass.Application.Tests;

/// <summary>
/// Lesson invitation recognition. All tests run in UTC so the expected
/// instants are exact; production passes TimeZoneInfo.Local.
/// </summary>
public class LessonInvitationParserTests
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.Utc;

    private static readonly DateTimeOffset Now =
        new(2026, 11, 10, 12, 0, 0, TimeSpan.Zero);

    private static LessonInvitation? Parse(string text, string courseName = "Курс") =>
        LessonInvitationParser.Parse(TestData.Announcement(text: text), courseName, Now, Zone);

    // ---- полный пример из требований --------------------------------------

    [Fact]
    public void UkrainianExample_ParsesDateTimeSubjectAndLink()
    {
        var invitation = Parse(
            "16.11.26. Запрошую о 13.10 на урок з математики за посиланням https://meet.google.com/abc-defg-hijk");

        Assert.NotNull(invitation);
        Assert.Equal(new DateTimeOffset(2026, 11, 16, 13, 10, 0, TimeSpan.Zero), invitation!.StartsAt);
        Assert.Equal("Математика", invitation.Subject);
        Assert.False(invitation.SubjectFromCourse);
        Assert.Equal("https://meet.google.com/abc-defg-hijk", invitation.Url);
        Assert.Equal(LessonKind.GoogleMeet, invitation.Kind);
        Assert.False(invitation.YearAssumed);
        Assert.False(invitation.IsAmbiguous);
    }

    [Fact]
    public void FourDigitYear_IsAccepted()
    {
        var invitation = Parse("Урок 16.11.2026 о 13.10 https://meet.google.com/abc-defg-hijk");
        Assert.NotNull(invitation);
        Assert.Equal(new DateTimeOffset(2026, 11, 16, 13, 10, 0, TimeSpan.Zero), invitation!.StartsAt);
    }

    [Fact]
    public void SlashDateSeparator_IsAccepted()
    {
        var invitation = Parse("Урок 16/11/2026 о 13:10 https://meet.google.com/abc-defg-hijk");
        Assert.NotNull(invitation);
        Assert.Equal(new DateTimeOffset(2026, 11, 16, 13, 10, 0, TimeSpan.Zero), invitation!.StartsAt);
    }

    // ---- время -------------------------------------------------------------

    [Fact]
    public void ColonTime_IsAccepted()
    {
        var invitation = Parse("Встреча в 18:45 16.11.26 https://meet.google.com/abc-defg-hijk");
        Assert.Equal(new DateTimeOffset(2026, 11, 16, 18, 45, 0, TimeSpan.Zero), invitation!.StartsAt);
        Assert.False(invitation.IsAmbiguous);
    }

    [Fact]
    public void SpacedTimeWithPreposition_IsParsedButFlaggedAmbiguous()
    {
        var invitation = Parse("Урок о 13 10 16.11.26 https://meet.google.com/abc-defg-hijk");
        Assert.Equal(new DateTimeOffset(2026, 11, 16, 13, 10, 0, TimeSpan.Zero), invitation!.StartsAt);
        Assert.True(invitation.IsAmbiguous);
    }

    [Fact]
    public void MissingTime_FallsBackToMidnightAndFlagsAmbiguity()
    {
        var invitation = Parse("Урок 16.11.26 https://meet.google.com/abc-defg-hijk");
        Assert.Equal(new DateTimeOffset(2026, 11, 16, 0, 0, 0, TimeSpan.Zero), invitation!.StartsAt);
        Assert.True(invitation.IsAmbiguous);
    }

    // ---- защита от путаницы дата/время --------------------------------------

    [Fact]
    public void FullDateIsNeverReadAsATime()
    {
        // "16.11.26" contains "16.11", a valid time reading; the date wins
        // and the time comes from the preposition phrase.
        var invitation = Parse("16.11.26 — урок з математики о 15.00 https://meet.google.com/abc-defg-hijk");
        Assert.Equal(new DateTimeOffset(2026, 11, 16, 15, 0, 0, TimeSpan.Zero), invitation!.StartsAt);
    }

    // ---- предполагаемый год ------------------------------------------------

    [Fact]
    public void MonthNameDateWithoutYear_AssumesNearestFutureYear()
    {
        // Now is 2026-11-10: "16 листопада" without a year means 2026.
        var invitation = Parse("Збори 16 листопада о 18:00 https://meet.google.com/abc-defg-hijk");
        Assert.Equal(new DateTimeOffset(2026, 11, 16, 18, 0, 0, TimeSpan.Zero), invitation!.StartsAt);
        Assert.True(invitation.YearAssumed);
    }

    [Fact]
    public void MonthNameDateWithoutYear_AssumesNextYearWhenPast()
    {
        // Now is 2026-11-10: "5 листопада" already passed this year → 2027.
        var invitation = Parse("Збори 5 листопада о 18:00 https://meet.google.com/abc-defg-hijk");
        Assert.Equal(new DateTimeOffset(2027, 11, 5, 18, 0, 0, TimeSpan.Zero), invitation!.StartsAt);
        Assert.True(invitation.YearAssumed);
    }

    // ---- русский текст ------------------------------------------------------

    [Fact]
    public void RussianWording_IsRecognized()
    {
        var invitation = Parse(
            "17.11.26 в 09:30 консультация по физике, ссылка: https://zoom.us/j/123456789");
        Assert.NotNull(invitation);
        Assert.Equal(new DateTimeOffset(2026, 11, 17, 9, 30, 0, TimeSpan.Zero), invitation!.StartsAt);
        Assert.Equal("Физика", invitation.Subject);
        Assert.Equal(LessonKind.Zoom, invitation.Kind);
    }

    // ---- предмет -------------------------------------------------------------

    [Theory]
    [InlineData("Урок з математики 16.11.26 о 13.10 https://meet.google.com/abc-defg-hijk", "Математика")]
    [InlineData("урок української мови 16.11.26 о 13.10 https://meet.google.com/abc-defg-hijk", "Украинский язык")]
    [InlineData("Урок истории 16.11.26 о 13.10 https://meet.google.com/abc-defg-hijk", "История")]
    public void SubjectDictionary_IsMatched(string text, string expected)
    {
        var invitation = Parse(text);
        Assert.Equal(expected, invitation!.Subject);
        Assert.False(invitation.SubjectFromCourse);
    }

    [Fact]
    public void UnknownSubject_FallsBackToCourseName()
    {
        var invitation = Parse("Урок 16.11.26 о 13.10 https://meet.google.com/abc-defg-hijk", "Биология 8А");
        Assert.Equal("Биология 8А", invitation!.Subject);
        Assert.True(invitation.SubjectFromCourse);
    }

    // ---- ссылки ---------------------------------------------------------------

    [Fact]
    public void MeetLinkOnUnknownWording_IsStillAccepted()
    {
        var invitation = Parse("Материалы: https://meet.google.com/abc-defg-hijk");
        Assert.NotNull(invitation);
        Assert.Equal(LessonKind.GoogleMeet, invitation!.Kind);
    }

    [Fact]
    public void GenericLinkWithoutLessonWording_IsIgnored()
    {
        Assert.Null(Parse("Домашнее задание: https://example.com/workbook"));
    }

    [Fact]
    public void GenericLinkWithLessonWording_IsAcceptedButAmbiguous()
    {
        var invitation = Parse("Урок онлайн 16.11.26 о 13.10: https://example.com/room");
        Assert.NotNull(invitation);
        Assert.Equal(LessonKind.OtherOnline, invitation!.Kind);
        Assert.True(invitation.IsAmbiguous);
    }

    [Fact]
    public void UnknownPlatformLinkIsPreferredOverUnrelatedKnownLink_WhenOnlyKnownPresent()
    {
        var invitation = Parse(
            "Урок 16.11.26 о 13.10 https://teams.microsoft.com/l/meetup-join/xyz");
        Assert.Equal(LessonKind.MicrosoftTeams, invitation!.Kind);
    }

    [Fact]
    public void MeetLinkWinsOverGenericLink()
    {
        var invitation = Parse(
            "Урок 16.11.26 о 13.10 https://example.com/notes и https://meet.google.com/abc-defg-hijk");
        Assert.Equal("https://meet.google.com/abc-defg-hijk", invitation!.Url);
    }

    [Fact]
    public void TrailingPunctuationIsTrimmedFromLink()
    {
        var invitation = Parse("Урок 16.11.26 о 13.10 https://meet.google.com/abc-defg-hijk.");
        Assert.Equal("https://meet.google.com/abc-defg-hijk", invitation!.Url);
    }

    // ---- нет данных ---------------------------------------------------------

    [Fact]
    public void EmptyText_ReturnsNull()
    {
        Assert.Null(Parse(""));
        Assert.Null(Parse("   "));
        Assert.Null(Parse("Обычное объявление без ссылок и дат."));
    }

    [Fact]
    public void RelativeDay_Tomorrow()
    {
        var invitation = Parse("Завтра о 18:00 збори https://meet.google.com/abc-defg-hijk");
        Assert.Equal(new DateTimeOffset(2026, 11, 11, 18, 0, 0, TimeSpan.Zero), invitation!.StartsAt);
        // The date is fully determined relative to now — no year was guessed.
        Assert.False(invitation.YearAssumed);
    }
}
