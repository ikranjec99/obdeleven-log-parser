using OBDelevenLogParser.Cli.Helpers;

namespace OBDelevenLogParser.Tests;

public class FileHelpersTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), "obd-parser-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public void WriteToFile_CreatesMissingDirectories()
    {
        var path = Path.Combine(_tempDir, "nested", "out.json");

        FileHelpers.WriteToFile(path, "{ \"ok\": true }");

        Assert.True(File.Exists(path));
        Assert.Equal("{ \"ok\": true }", File.ReadAllText(path));
    }

    [Fact]
    public void WriteToFile_OverwritesExistingFile()
    {
        var path = Path.Combine(_tempDir, "out.json");
        FileHelpers.WriteToFile(path, "first");

        FileHelpers.WriteToFile(path, "second");

        Assert.Equal("second", File.ReadAllText(path));
    }
}
