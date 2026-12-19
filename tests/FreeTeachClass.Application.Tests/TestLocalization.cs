using System.Runtime.CompilerServices;
using System.Xml.Linq;
using FreeTeachClass.Application.Localization;

namespace FreeTeachClass.Application.Tests;

/// <summary>
/// Loads the Russian resource file copied next to the test assembly and
/// installs it as the Application-layer localization resolver, reproducing
/// the Windows client's runtime setup for tests that expect localized text.
/// </summary>
internal static class TestLocalization
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        var values = LoadResources(ResourcePath("ru"));
        AppText.SetResolver(key => values.GetValueOrDefault(key));
    }

    internal static string ResourcePath(string language) =>
        Path.Combine(AppContext.BaseDirectory, "Strings", language, "Resources.resw");

    internal static Dictionary<string, string> LoadResources(string path)
    {
        var document = XDocument.Load(path);
        return document.Root!
            .Elements("data")
            .Where(element => element.Attribute("name") is not null)
            .ToDictionary(
                element => element.Attribute("name")!.Value,
                element => element.Element("value")?.Value ?? string.Empty,
                StringComparer.Ordinal);
    }
}
