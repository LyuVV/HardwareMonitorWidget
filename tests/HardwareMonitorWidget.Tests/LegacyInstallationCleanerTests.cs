using HardwareMonitorWidget.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace HardwareMonitorWidget.Tests;

public sealed class LegacyInstallationCleanerTests : IDisposable
{
    private readonly string _tempDirectory = Path.Combine(
        Path.GetTempPath(),
        "HardwareMonitorWidget.Tests",
        Guid.NewGuid().ToString("N"));

    [Fact]
    public void Cleanup_DeletesObsoleteFilesAndKeepsCurrentAndUnrelatedFiles()
    {
        Directory.CreateDirectory(_tempDirectory);
        string[] obsoleteFiles =
        [
            "D3DCompiler_47_cor3.dll",
            "wpfgfx_cor3.dll",
            "libMonoPosixHelper.dll",
            "OpenHardwareMonitorLib.dll",
            "System.Text.Json.dll",
            "Newtonsoft.Json.xml",
        ];
        string[] keptFiles =
        [
            "HardwareMonitorWidget.exe",
            "appsettings.json",
            "libMonoPosixHelper-current.dll",
            "custom-notes.txt",
        ];
        foreach (string fileName in obsoleteFiles.Concat(keptFiles))
        {
            File.WriteAllText(Path.Combine(_tempDirectory, fileName), "content");
        }

        var logger = new RecordingLogger<string>();
        LegacyInstallationCleaner.Cleanup(_tempDirectory, logger);

        foreach (string fileName in obsoleteFiles)
        {
            Assert.False(File.Exists(Path.Combine(_tempDirectory, fileName)));
        }

        foreach (string fileName in keptFiles)
        {
            Assert.True(File.Exists(Path.Combine(_tempDirectory, fileName)));
        }

        Assert.Equal(obsoleteFiles.Length, logger.Entries.Count);
        Assert.All(logger.Entries, entry => Assert.Equal(LogLevel.Information, entry.Level));
    }

    [Fact]
    public void Cleanup_WhenDirectoryDoesNotExist_DoesNotThrow()
    {
        var logger = new RecordingLogger<string>();

        LegacyInstallationCleaner.Cleanup(_tempDirectory, logger);

        Assert.Empty(logger.Entries);
    }

    [Fact]
    public void Cleanup_WhenObsoleteFileIsLocked_LogsWarningAndContinues()
    {
        Directory.CreateDirectory(_tempDirectory);
        string lockedFile = Path.Combine(_tempDirectory, "D3DCompiler_47_cor3.dll");
        string removableFile = Path.Combine(_tempDirectory, "wpfgfx_cor3.dll");
        File.WriteAllText(lockedFile, "locked");
        File.WriteAllText(removableFile, "removable");
        var logger = new RecordingLogger<string>();
        using (var stream = new FileStream(lockedFile, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            LegacyInstallationCleaner.Cleanup(_tempDirectory, logger);

            Assert.True(File.Exists(lockedFile));
        }

        Assert.False(File.Exists(removableFile));
        Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Warning);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Cleanup_WithInvalidDirectory_Throws(string? directory)
    {
        Assert.ThrowsAny<ArgumentException>(() => LegacyInstallationCleaner.Cleanup(directory!, NullLogger.Instance));
    }

    [Fact]
    public void Cleanup_WithNullLogger_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => LegacyInstallationCleaner.Cleanup(_tempDirectory, null!));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }
}
