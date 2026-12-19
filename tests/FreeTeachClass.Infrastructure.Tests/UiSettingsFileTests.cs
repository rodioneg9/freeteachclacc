using FreeTeachClass.Infrastructure.Storage;

namespace FreeTeachClass.Infrastructure.Tests;

/// <summary>
/// File-backed UI preferences: missing/corrupt files degrade to empty
/// settings, updates merge into the existing JSON so unrelated preferences
/// survive, and unreadable files never throw into the UI.
/// </summary>
public sealed class UiSettingsFileTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "FreeTeachClass.UiSettingsTests",
        Guid.NewGuid().ToString("N"));

    private string FilePath => Path.Combine(_directory, "ui-settings.json");

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, recursive: true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    [Fact]
    public void Read_MissingFile_ReturnsNull()
    {
        var file = new UiSettingsFile(FilePath);

        Assert.Null(file.Read("theme"));
    }

    [Fact]
    public void Read_CorruptJson_ReturnsNull()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath, "{not valid json");

        Assert.Null(new UiSettingsFile(FilePath).Read("theme"));
    }

    [Fact]
    public void Write_CreatesDirectoryAndRoundTripsValue()
    {
        var file = new UiSettingsFile(FilePath);

        file.Write("theme", "Dark");

        Assert.Equal("Dark", file.Read("theme"));
        Assert.True(File.Exists(FilePath));
    }

    [Fact]
    public void Write_MergesWithExistingUnknownKeysAndPreservesThem()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath, """{"theme":"Dark","window":"maximized"}""");
        var file = new UiSettingsFile(FilePath);

        file.Write("theme", "Light");

        Assert.Equal("Light", file.Read("theme"));
        Assert.Equal("maximized", file.Read("window"));
    }

    [Fact]
    public void Write_DictionaryOverload_MergesAllUpdatesWithExistingValues()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath, """{"theme":"System","window":"normal"}""");
        var file = new UiSettingsFile(FilePath);

        file.Write(new Dictionary<string, string>
        {
            ["theme"] = "Dark",
            ["sidebar"] = "expanded",
        });

        Assert.Equal("Dark", file.Read("theme"));
        Assert.Equal("expanded", file.Read("sidebar"));
        Assert.Equal("normal", file.Read("window"));
    }

    [Fact]
    public void Write_WhenExistingFileIsCorrupt_ReplacesItWithValidSettings()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath, "not json at all");
        var file = new UiSettingsFile(FilePath);

        file.Write("theme", "Light");

        Assert.Equal("Light", file.Read("theme"));
    }

    [Fact]
    public void ReadAndWrite_WhenFileIsLocked_DoNotThrow()
    {
        Directory.CreateDirectory(_directory);
        var file = new UiSettingsFile(FilePath);
        file.Write("theme", "Dark");

        using (File.Open(FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Null(file.Read("theme"));
            var exception = Record.Exception(() => file.Write("theme", "Light"));
            Assert.Null(exception);
        }

        Assert.Equal("Dark", file.Read("theme"));
    }
}
