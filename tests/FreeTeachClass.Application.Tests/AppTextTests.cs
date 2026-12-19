using FreeTeachClass.Application.Localization;

namespace FreeTeachClass.Application.Tests;

public sealed class AppTextTests
{
    [Fact]
    public void T_ReturnsInstalledResourceValue()
    {
        Assert.Equal("Без названия", AppText.T("Common_Untitled"));
        Assert.Equal("Подробнее", AppText.T("Plan_Details"));
    }

    [Theory]
    [InlineData("MissingKey_UpcomingLessons", "Upcoming Lessons")]
    [InlineData("MissingKey_simple", "Simple")]
    [InlineData("SingleWord", "Single Word")]
    public void T_MissingKey_FallsBackToHumanizedText(string key, string expected)
    {
        Assert.Equal(expected, AppText.T(key));
    }

    [Fact]
    public void T_EmptyKey_ReturnsEmptyString()
    {
        Assert.Equal(string.Empty, AppText.T(string.Empty));
    }

    [Fact]
    public void F_FillsPlaceholdersFromInstalledResource()
    {
        Assert.Equal(
            "К работе можно прикрепить не больше 20 вложений.",
            AppText.F("Detail_TooManyAttachments", 20));
    }

    [Fact]
    public void F_InvalidFormat_ReturnsTemplateWithoutThrowing()
    {
        Assert.Equal("Без названия", AppText.F("Common_Untitled", 42));
    }

    [Fact]
    public void F_MissingKey_ReturnsHumanizedFallback()
    {
        Assert.Equal("Could Not Load", AppText.F("MissingKey_CouldNotLoad", 42));
    }
}
