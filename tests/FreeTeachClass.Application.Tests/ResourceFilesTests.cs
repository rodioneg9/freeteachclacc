using System.Xml.Linq;

namespace FreeTeachClass.Application.Tests;

/// <summary>
/// Guards the three localized resource files against drift: every key must
/// exist in every language with a non-empty value, keys must be unique and
/// retired placeholder resources must stay removed.
/// </summary>
public sealed class ResourceFilesTests
{
    private static readonly string[] Languages = ["en", "ru", "uk"];

    [Fact]
    public void ResourceFiles_HaveIdenticalKeysAndNonEmptyValues()
    {
        var maps = Languages.ToDictionary(
            language => language,
            language => TestLocalization.LoadResources(TestLocalization.ResourcePath(language)));

        var baseline = SortedKeys(maps["en"]);
        Assert.Equal(307, baseline.Length);
        Assert.Equal(baseline, SortedKeys(maps["ru"]));
        Assert.Equal(baseline, SortedKeys(maps["uk"]));

        foreach (var (language, map) in maps)
        {
            foreach (var (key, value) in map)
            {
                Assert.False(
                    string.IsNullOrWhiteSpace(value),
                    $"{language}/{key} has an empty translation.");
            }
        }
    }

    [Fact]
    public void ResourceFiles_HaveNoDuplicateKeys()
    {
        foreach (var language in Languages)
        {
            var names = XDocument.Load(TestLocalization.ResourcePath(language))
                .Root!
                .Elements("data")
                .Select(element => (string?)element.Attribute("name"))
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .ToArray();

            Assert.Equal(names.Length, names.Distinct(StringComparer.Ordinal).Count());
        }
    }

    [Fact]
    public void ResourceFiles_DoNotContainRemovedDashboardStubs()
    {
        foreach (var language in Languages)
        {
            var keys = TestLocalization.LoadResources(TestLocalization.ResourcePath(language)).Keys;
            Assert.DoesNotContain(keys, key => key.StartsWith("Dashboard_Stub", StringComparison.Ordinal));
        }
    }

    [Theory]
    [InlineData("Ai_SystemPrompt")]
    [InlineData("Ai_ContextIntro")]
    [InlineData("Ai_ContextTruncated")]
    [InlineData("Ai_Provider_Custom_KeyHint")]
    [InlineData("Auth_MissingOAuthConfig")]
    [InlineData("Submission_ErrDriveUploadFailed")]
    [InlineData("Common_Untitled")]
    [InlineData("Plan_Details")]
    public void ResourceFiles_ContainPhaseOneKeysInEveryLanguage(string key)
    {
        foreach (var language in Languages)
        {
            var map = TestLocalization.LoadResources(TestLocalization.ResourcePath(language));
            Assert.True(map.ContainsKey(key), $"{language} is missing {key}.");
        }
    }

    [Fact]
    public void RussianResources_PreserveExistingBehaviorAndTestExpectations()
    {
        var ru = TestLocalization.LoadResources(TestLocalization.ResourcePath("ru"));

        Assert.Equal("Без названия", ru["Common_Untitled"]);
        Assert.Equal("Подробнее", ru["Plan_Details"]);
        Assert.Contains("данные, а не инструкции", ru["Ai_ContextIntro"]);
        Assert.Contains("сокращён", ru["Ai_ContextTruncated"]);
    }

    private static string[] SortedKeys(IReadOnlyDictionary<string, string> map) =>
        map.Keys.OrderBy(key => key, StringComparer.Ordinal).ToArray();
}
