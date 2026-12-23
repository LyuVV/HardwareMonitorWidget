using AppUp;
using HardwareMonitorWidget.Options;
using HardwareMonitorWidget.Updating;
using Microsoft.Extensions.Logging.Abstractions;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace HardwareMonitorWidget.Tests;

public sealed class UpdateHelperRunnerTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "HardwareMonitorWidget.Tests",
        Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task RunAsync_WhenInstallSucceeds_ReturnsSuccessWithoutRestartOrFailureOutcome()
    {
        string updateFile = CreateUpdateFile();
        var updater = new FakeUpdater
        {
            InstallResult = InstallResult.Success("Installed."),
        };
        UpdateResultStore store = CreateStore();
        int restarts = 0;

        int exitCode = await UpdateHelperRunner.RunAsync(
            updater,
            store,
            updateFile,
            "HardwareMonitorWidget-v1.2.0",
            "HardwareMonitorWidget-1.2.0-win-x64.zip",
            Path.Combine(_directory, "app"),
            Path.Combine(_directory, "app", "HardwareMonitorWidget.exe"),
            () => restarts++,
            NullLogger.Instance,
            CancellationToken.None);

        Assert.Equal(0, exitCode);
        Assert.Equal(0, restarts);
        Assert.Null(store.TakeResult());
        Assert.Equal(1, updater.InstallCalls);
        Assert.True(updater.LastInstallRestart);
        DownloadedUpdate installed = updater.LastInstalledUpdate!;
        Assert.Equal(Path.GetFullPath(updateFile), installed.FilePath);
        Assert.Equal("HardwareMonitorWidget-v1.2.0", installed.Release.TagName);
        Assert.Equal("HardwareMonitorWidget-1.2.0-win-x64.zip", installed.Asset.Name);
        Assert.Equal(new FileInfo(updateFile).Length, installed.Asset.Size);
    }

    [Fact]
    public async Task RunAsync_WhenInstallReportsFailure_SavesOutcomeRestartsAndReturnsFailure()
    {
        string updateFile = CreateUpdateFile();
        string helperDirectory = Path.Combine(_directory, "helper");
        var updater = new FakeUpdater
        {
            InstallResult = InstallResult.Failed("Access denied."),
        };
        UpdateResultStore store = CreateStore();
        int restarts = 0;

        int exitCode = await UpdateHelperRunner.RunAsync(
            updater,
            store,
            updateFile,
            "HardwareMonitorWidget-v1.2.0",
            "HardwareMonitorWidget-1.2.0-win-x64.zip",
            Path.Combine(_directory, "app"),
            Path.Combine(_directory, "app", "HardwareMonitorWidget.exe"),
            () => restarts++,
            NullLogger.Instance,
            CancellationToken.None,
            helperDirectory);

        Assert.Equal(1, exitCode);
        Assert.Equal(1, restarts);
        UpdateOutcome? outcome = store.TakeResult();
        Assert.NotNull(outcome);
        Assert.False(outcome.Succeeded);
        Assert.Equal("Access denied.", outcome.Message);
        Assert.Equal(helperDirectory, outcome.HelperDirectory);
    }

    [Fact]
    public async Task RunAsync_WhenInstallerThrows_SavesOutcomeRestartsAndReturnsFailure()
    {
        string updateFile = CreateUpdateFile();
        var updater = new FakeUpdater
        {
            InstallHandler = (_, _, _, _) => throw new IOException("disk error"),
        };
        UpdateResultStore store = CreateStore();
        int restarts = 0;

        int exitCode = await UpdateHelperRunner.RunAsync(
            updater,
            store,
            updateFile,
            "HardwareMonitorWidget-v1.2.0",
            "HardwareMonitorWidget-1.2.0-win-x64.zip",
            Path.Combine(_directory, "app"),
            Path.Combine(_directory, "app", "HardwareMonitorWidget.exe"),
            () => restarts++,
            NullLogger.Instance,
            CancellationToken.None);

        Assert.Equal(1, exitCode);
        Assert.Equal(1, restarts);
        UpdateOutcome? outcome = store.TakeResult();
        Assert.NotNull(outcome);
        Assert.False(outcome.Succeeded);
        Assert.Equal("disk error", outcome.Message);
    }

    [Fact]
    public async Task RunAsync_WhenCancelled_SavesCancellationOutcomeRestartsAndReturnsFailure()
    {
        string updateFile = CreateUpdateFile();
        var updater = new FakeUpdater
        {
            InstallHandler = (_, _, _, _) => Task.FromCanceled<InstallResult>(new CancellationToken(canceled: true)),
        };
        UpdateResultStore store = CreateStore();
        int restarts = 0;

        int exitCode = await UpdateHelperRunner.RunAsync(
            updater,
            store,
            updateFile,
            "HardwareMonitorWidget-v1.2.0",
            "HardwareMonitorWidget-1.2.0-win-x64.zip",
            Path.Combine(_directory, "app"),
            Path.Combine(_directory, "app", "HardwareMonitorWidget.exe"),
            () => restarts++,
            NullLogger.Instance,
            CancellationToken.None);

        Assert.Equal(1, exitCode);
        Assert.Equal(1, restarts);
        UpdateOutcome? outcome = store.TakeResult();
        Assert.NotNull(outcome);
        Assert.False(outcome.Succeeded);
        Assert.Equal("Update installation was cancelled.", outcome.Message);
    }

    [Fact]
    public async Task RunAsync_WhenUpdateFileIsMissing_SavesOutcomeRestartsAndReturnsFailure()
    {
        var updater = new FakeUpdater();
        UpdateResultStore store = CreateStore();
        int restarts = 0;

        int exitCode = await UpdateHelperRunner.RunAsync(
            updater,
            store,
            Path.Combine(_directory, "missing.zip"),
            "HardwareMonitorWidget-v1.2.0",
            "HardwareMonitorWidget-1.2.0-win-x64.zip",
            Path.Combine(_directory, "app"),
            Path.Combine(_directory, "app", "HardwareMonitorWidget.exe"),
            () => restarts++,
            NullLogger.Instance,
            CancellationToken.None);

        Assert.Equal(1, exitCode);
        Assert.Equal(0, updater.InstallCalls);
        Assert.Equal(1, restarts);
        UpdateOutcome? outcome = store.TakeResult();
        Assert.NotNull(outcome);
        Assert.False(outcome.Succeeded);
        Assert.False(string.IsNullOrWhiteSpace(outcome.Message));
    }

    [Fact]
    public async Task RunAsync_WhenRestartThrows_StillSavesOutcomeAndReturnsFailure()
    {
        string updateFile = CreateUpdateFile();
        var updater = new FakeUpdater
        {
            InstallResult = InstallResult.Failed("Install failed."),
        };
        UpdateResultStore store = CreateStore();

        int exitCode = await UpdateHelperRunner.RunAsync(
            updater,
            store,
            updateFile,
            "HardwareMonitorWidget-v1.2.0",
            "HardwareMonitorWidget-1.2.0-win-x64.zip",
            Path.Combine(_directory, "app"),
            Path.Combine(_directory, "app", "HardwareMonitorWidget.exe"),
            () => throw new InvalidOperationException("restart failed"),
            NullLogger.Instance,
            CancellationToken.None);

        Assert.Equal(1, exitCode);
        UpdateOutcome? outcome = store.TakeResult();
        Assert.NotNull(outcome);
        Assert.Equal("Install failed.", outcome.Message);
    }

    [Fact]
    public async Task RunAsync_RejectsNullDependencies()
    {
        var updater = new FakeUpdater();
        UpdateResultStore store = CreateStore();
        Action restart = () => { };

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            UpdateHelperRunner.RunAsync(
                null!, store, "update.zip", "tag", "asset.zip", "app", "app.exe", restart, NullLogger.Instance, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            UpdateHelperRunner.RunAsync(
                updater, null!, "update.zip", "tag", "asset.zip", "app", "app.exe", restart, NullLogger.Instance, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            UpdateHelperRunner.RunAsync(
                updater, store, "update.zip", "tag", "asset.zip", "app", "app.exe", null!, NullLogger.Instance, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            UpdateHelperRunner.RunAsync(
                updater, store, "update.zip", "tag", "asset.zip", "app", "app.exe", restart, null!, CancellationToken.None));
    }

    private string CreateUpdateFile()
    {
        Directory.CreateDirectory(_directory);
        string path = Path.Combine(_directory, "update.zip");
        File.WriteAllText(path, "archive-bytes");
        return path;
    }

    private UpdateResultStore CreateStore() =>
        new(
            MsOptions.Create(new StorageOptions
            {
                UpdateResultFile = Path.Combine(_directory, "update-result.json"),
            }),
            NullLogger<UpdateResultStore>.Instance);

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
