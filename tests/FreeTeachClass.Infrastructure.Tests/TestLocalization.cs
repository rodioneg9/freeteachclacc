using System.Runtime.CompilerServices;
using System.Xml.Linq;
using FreeTeachClass.Application.Localization;

namespace FreeTeachClass.Infrastructure.Tests;

/// <summary>
/// Installs the Russian resource file copied next to the test assembly as the
/// Application-layer localization resolver, matching the Windows client's
/// runtime setup for tests that check localized mapper/service output.
/// </summary>
internal static class TestLocalization
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Strings", "ru", "Resources.resw");
        var values = XDocument.Load(path)
            .Root!
            .Elements("data")
            .Where(element => element.Attribute("name") is not null)
            .ToDictionary(
                element => element.Attribute("name")!.Value,
                element => element.Element("value")?.Value ?? string.Empty,
                StringComparer.Ordinal);

        AppText.SetResolver(key => values.GetValueOrDefault(key));
    }
}
