using HardwareMonitorWidget.Updating;
using Microsoft.Extensions.Logging.Abstractions;

namespace HardwareMonitorWidget.Tests;

public sealed class UpdateHelperDirectoryTests : IDisposable
{
    private readonly string _tempDirectory = Path.Combine(
        Path.GetTempPath(),
        "HardwareMonitorWidget.Tests",
        Guid.NewGuid().ToString("N"));

    [Fact]
    public void GetRoot_UsesApplicationSpecificFolderBelowTemp()
    {
        string root = UpdateHelperDirectory.GetRoot(_tempDirectory);

        Assert.Equal(Path.Combine(_tempDirectory, "HardwareMonitorWidget", "updater"), root);
    }

    [Fact]
    public void Create_CreatesUniqueDirectories()
    {
        string first = UpdateHelperDirectory.Create(_tempDirectory);
        string second = UpdateHelperDirectory.Create(_tempDirectory);

        Assert.True(Directory.Exists(first));
        Assert.True(Directory.Exists(second));
        Assert.NotEqual(first, second);
        Assert.Equal(UpdateHelperDirectory.GetRoot(_tempDirectory), Path.GetDirectoryName(first));
    }

    [Fact]
    public void CleanupStale_DeletesExpiredDirectoriesAndKeepsRecentAndExplicitlyKeptOnes()
    {
        string root = UpdateHelperDirectory.GetRoot(_tempDirectory);
        string old = UpdateHelperDirectory.Create(_tempDirectory);
        string recent = UpdateHelperDirectory.Create(_tempDirectory);
        string kept = UpdateHelperDirectory.Create(_tempDirectory);
        string file = Path.Combine(root, "keep.txt");
        File.WriteAllText(file, "not a directory");
        DateTime now = DateTime.UtcNow;
        Directory.SetLastWriteTimeUtc(old, now.AddHours(-1));
        Directory.SetLastWriteTimeUtc(kept, now.AddHours(-1));
        Directory.SetLastWriteTimeUtc(recent, now.AddMinutes(-1));

        UpdateHelperDirectory.CleanupStale(
            _tempDirectory,
            TimeSpan.FromMinutes(10),
            keepDirectory: kept,
            NullLogger.Instance);

        Assert.False(Directory.Exists(old));
        Assert.True(Directory.Exists(recent));
        Assert.True(Directory.Exists(kept));
        Assert.True(File.Exists(file));
    }

    [Fact]
    public void CleanupStale_WithoutExistingRoot_DoesNothing()
    {
        string root = UpdateHelperDirectory.GetRoot(_tempDirectory);

        UpdateHelperDirectory.CleanupStale(
            _tempDirectory,
            TimeSpan.FromMinutes(10),
            keepDirectory: null,
            NullLogger.Instance);

        Assert.False(Directory.Exists(root));
    }

    [Fact]
    public void CleanupStale_WithNullLogger_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            UpdateHelperDirectory.CleanupStale(_tempDirectory, TimeSpan.Zero, null, null!));
    }

    [Fact]
    public void TryDelete_DeletesHelperDirectoryInsideUpdaterRoot()
    {
        string directory = UpdateHelperDirectory.Create(_tempDirectory);
        File.WriteAllText(Path.Combine(directory, "helper.txt"), "content");

        bool deleted = UpdateHelperDirectory.TryDelete(
            directory + Path.DirectorySeparatorChar,
            _tempDirectory,
            NullLogger.Instance);

        Assert.True(deleted);
        Assert.False(Directory.Exists(directory));
    }

    [Fact]
    public void TryDelete_RejectsDirectoriesOutsideUpdaterRootAndRootItself()
    {
        string root = UpdateHelperDirectory.GetRoot(_tempDirectory);
        string sibling = Path.Combine(_tempDirectory, "other");
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(sibling);

        Assert.False(UpdateHelperDirectory.TryDelete(root, _tempDirectory, NullLogger.Instance));
        Assert.False(UpdateHelperDirectory.TryDelete(sibling, _tempDirectory, NullLogger.Instance));
        Assert.False(UpdateHelperDirectory.TryDelete(Path.Combine(root, "missing"), _tempDirectory, NullLogger.Instance));
        Assert.False(UpdateHelperDirectory.TryDelete(null, _tempDirectory, NullLogger.Instance));
        Assert.False(UpdateHelperDirectory.TryDelete(" ", _tempDirectory, NullLogger.Instance));
        Assert.True(Directory.Exists(root));
        Assert.True(Directory.Exists(sibling));
    }

    [Fact]
    public void TryDelete_WhenDirectoryIsInUse_LogsAndReturnsFalse()
    {
        string directory = UpdateHelperDirectory.Create(_tempDirectory);
        string file = Path.Combine(directory, "locked.txt");
        File.WriteAllText(file, "content");
        var logger = new RecordingLogger<string>();
        using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            bool deleted = UpdateHelperDirectory.TryDelete(directory, _tempDirectory, logger);

            Assert.False(deleted);
            Assert.True(Directory.Exists(directory));
            Assert.Single(logger.Entries);
        }
    }

    [Fact]
    public void TryDelete_WithNullLogger_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            UpdateHelperDirectory.TryDelete(_tempDirectory, _tempDirectory, null!));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }
}
