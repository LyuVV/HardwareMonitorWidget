using HardwareMonitorWidget.Options;
using HardwareMonitorWidget.Updating;
using Microsoft.Extensions.Logging.Abstractions;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace HardwareMonitorWidget.Tests;

public sealed class UpdateResultStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "HardwareMonitorWidget.Tests",
        Guid.NewGuid().ToString("N"));

    [Fact]
    public void SaveAndTakeResult_RoundTripsOutcomeAndRemovesFile()
    {
        UpdateResultStore store = CreateStore(Path.Combine(_directory, "nested", "update-result.json"));

        store.Save(new UpdateOutcome(false, "Access denied."));

        Assert.True(File.Exists(store.ResultPath));
        UpdateOutcome? outcome = store.TakeResult();
        Assert.NotNull(outcome);
        Assert.False(outcome.Succeeded);
        Assert.Equal("Access denied.", outcome.Message);
        Assert.False(File.Exists(store.ResultPath));
        Assert.Null(store.TakeResult());
    }

    [Fact]
    public void TakeResult_WithoutFile_ReturnsNull()
    {
        UpdateResultStore store = CreateStore(Path.Combine(_directory, "missing.json"));

        Assert.Null(store.TakeResult());
    }

    [Fact]
    public void TakeResult_WithCorruptFile_ReturnsNull()
    {
        string path = Path.Combine(_directory, "corrupt.json");
        Directory.CreateDirectory(_directory);
        File.WriteAllText(path, "{ not valid json");
        UpdateResultStore store = CreateStore(path);

        Assert.Null(store.TakeResult());
    }

    [Fact]
    public void Save_WhenDirectoryCreationFails_LogsAndDoesNotThrow()
    {
        Directory.CreateDirectory(_directory);
        string blocker = Path.Combine(_directory, "blocker");
        File.WriteAllText(blocker, "file");
        UpdateResultStore store = CreateStore(Path.Combine(blocker, "update-result.json"));

        store.Save(new UpdateOutcome(false, "Failed."));

        Assert.False(File.Exists(store.ResultPath));
    }

    [Fact]
    public void Constructor_RejectsNullDependencies()
    {
        var options = MsOptions.Create(new StorageOptions
        {
            UpdateResultFile = Path.Combine(_directory, "update-result.json"),
        });

        Assert.Throws<ArgumentNullException>(() => new UpdateResultStore(null!, NullLogger<UpdateResultStore>.Instance));
        Assert.Throws<ArgumentNullException>(() => new UpdateResultStore(options, null!));
    }

    [Fact]
    public void Save_WithNullOutcome_ThrowsArgumentNullException()
    {
        UpdateResultStore store = CreateStore(Path.Combine(_directory, "update-result.json"));

        Assert.Throws<ArgumentNullException>(() => store.Save(null!));
    }

    private static UpdateResultStore CreateStore(string resultFile) =>
        new(
            MsOptions.Create(new StorageOptions { UpdateResultFile = resultFile }),
            NullLogger<UpdateResultStore>.Instance);

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
