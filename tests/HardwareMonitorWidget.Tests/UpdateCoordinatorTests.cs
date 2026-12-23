using AppUp;
using HardwareMonitorWidget.Updating;
using Microsoft.Extensions.Logging.Abstractions;

namespace HardwareMonitorWidget.Tests;

public sealed class UpdateCoordinatorTests
{
    private static readonly ReleaseInfo Release = new(
        "HardwareMonitorWidget-v1.2.0",
        "1.2.0",
        "https://github.com/LyuVV/HardwareMonitorWidget/releases/tag/HardwareMonitorWidget-v1.2.0",
        "Release notes",
        false,
        new DateTimeOffset(2026, 12, 20, 0, 0, 0, TimeSpan.Zero),
        [new ReleaseAsset("HardwareMonitorWidget-1.2.0-win-x64.zip", 1024, null, "application/zip")]);

    [Fact]
    public async Task CheckForUpdatesAsync_WithAvailableUpdate_AllowsDownloadAndLaunchesHelper()
    {
        var update = new DownloadedUpdate(Release, Release.Assets[0], @"C:\Temp\update.zip");
        var updater = new FakeUpdater
        {
            CheckResult = UpdateCheckResult.Success("1.1.0", Release, true, "Update available."),
            DownloadResult = DownloadResult.Success(update),
            DownloadHandler = (progress, _) =>
            {
                progress?.Report(0.5);
                progress?.Report(1);
                return Task.FromResult(DownloadResult.Success(update));
            },
        };
        var launcher = new FakeUpdateLauncher();
        var coordinator = CreateCoordinator(updater, launcher);
        var progress = new RecordingProgress();

        UpdateCheckResult check = await coordinator.CheckForUpdatesAsync();
        UpdateOperationResult result = await coordinator.DownloadAndInstallAsync(progress);

        Assert.True(check.IsUpdateAvailable);
        Assert.True(result.Succeeded);
        Assert.Null(result.Error);
        Assert.Equal(1, updater.DownloadCalls);
        Assert.Equal(1, launcher.LaunchCalls);
        Assert.Same(update, launcher.LastUpdate);
        Assert.Equal(new[] { 0.5, 1 }, progress.Values);
    }

    [Fact]
    public async Task DownloadAndInstallAsync_WithoutCheck_ReturnsFailureAndDoesNotDownload()
    {
        var updater = new FakeUpdater();
        var launcher = new FakeUpdateLauncher();
        var coordinator = CreateCoordinator(updater, launcher);

        UpdateOperationResult result = await coordinator.DownloadAndInstallAsync();

        Assert.False(result.Succeeded);
        Assert.Equal("No update is available.", result.Error);
        Assert.Equal(0, updater.DownloadCalls);
        Assert.Equal(0, launcher.LaunchCalls);
    }

    [Fact]
    public async Task CheckForUpdatesAsync_WithNoUpdate_ClearsAvailability()
    {
        var updater = new FakeUpdater
        {
            CheckResult = UpdateCheckResult.Success("1.1.0", Release, true, "Update available."),
        };
        var launcher = new FakeUpdateLauncher();
        var coordinator = CreateCoordinator(updater, launcher);
        await coordinator.CheckForUpdatesAsync();

        updater.CheckResult = UpdateCheckResult.Success("1.1.0", Release, false, "You are up to date.");
        UpdateCheckResult check = await coordinator.CheckForUpdatesAsync();
        UpdateOperationResult result = await coordinator.DownloadAndInstallAsync();

        Assert.False(check.IsUpdateAvailable);
        Assert.False(result.Succeeded);
        Assert.Equal(0, updater.DownloadCalls);
        Assert.Equal(0, launcher.LaunchCalls);
    }

    [Fact]
    public async Task CheckForUpdatesAsync_WhenUpdaterThrows_ReturnsFailedResultAndDeniesInstall()
    {
        var updater = new FakeUpdater
        {
            CheckHandler = _ => throw new InvalidOperationException("network unavailable"),
        };
        var launcher = new FakeUpdateLauncher();
        var coordinator = CreateCoordinator(updater, launcher);

        UpdateCheckResult check = await coordinator.CheckForUpdatesAsync();
        UpdateOperationResult result = await coordinator.DownloadAndInstallAsync();

        Assert.False(check.Succeeded);
        Assert.Equal("network unavailable", check.Message);
        Assert.False(result.Succeeded);
        Assert.Equal(0, updater.DownloadCalls);
        Assert.Equal(0, launcher.LaunchCalls);
    }

    [Fact]
    public async Task CheckForUpdatesAsync_HonorsCancellation()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var updater = new FakeUpdater
        {
            CheckHandler = token => Task.FromCanceled<UpdateCheckResult>(token),
        };
        var coordinator = CreateCoordinator(updater, new FakeUpdateLauncher());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => coordinator.CheckForUpdatesAsync(cts.Token));
    }

    [Fact]
    public async Task DownloadAndInstallAsync_WhenDownloadFails_PreservesAvailabilityForRetry()
    {
        var update = new DownloadedUpdate(Release, Release.Assets[0], @"C:\Temp\update.zip");
        var updater = new FakeUpdater
        {
            CheckResult = UpdateCheckResult.Success("1.1.0", Release, true, "Update available."),
            DownloadResult = DownloadResult.Failed("disk full"),
        };
        var launcher = new FakeUpdateLauncher();
        var coordinator = CreateCoordinator(updater, launcher);
        await coordinator.CheckForUpdatesAsync();

        UpdateOperationResult failed = await coordinator.DownloadAndInstallAsync();
        Assert.False(failed.Succeeded);
        Assert.Equal("disk full", failed.Error);
        Assert.Equal(0, launcher.LaunchCalls);

        updater.DownloadResult = DownloadResult.Success(update);
        UpdateOperationResult retried = await coordinator.DownloadAndInstallAsync();
        Assert.True(retried.Succeeded);
        Assert.Equal(1, launcher.LaunchCalls);
    }

    [Fact]
    public async Task DownloadAndInstallAsync_WhenDownloadHasNoUpdateContext_ReturnsFailure()
    {
        var updater = new FakeUpdater
        {
            CheckResult = UpdateCheckResult.Success("1.1.0", Release, true, "Update available."),
            DownloadResult = DownloadResult.Success(@"C:\Temp\update.zip"),
        };
        var launcher = new FakeUpdateLauncher();
        var coordinator = CreateCoordinator(updater, launcher);
        await coordinator.CheckForUpdatesAsync();

        UpdateOperationResult result = await coordinator.DownloadAndInstallAsync();

        Assert.False(result.Succeeded);
        Assert.Equal("The update download did not return an update.", result.Error);
        Assert.Equal(0, launcher.LaunchCalls);
    }

    [Fact]
    public async Task DownloadAndInstallAsync_WhenDownloadThrows_ReturnsFailureAndAllowsRetry()
    {
        var updater = new FakeUpdater
        {
            CheckResult = UpdateCheckResult.Success("1.1.0", Release, true, "Update available."),
            DownloadHandler = (_, _) => throw new IOException("connection reset"),
        };
        var launcher = new FakeUpdateLauncher();
        var coordinator = CreateCoordinator(updater, launcher);
        await coordinator.CheckForUpdatesAsync();

        UpdateOperationResult result = await coordinator.DownloadAndInstallAsync();

        Assert.False(result.Succeeded);
        Assert.Equal("connection reset", result.Error);
        Assert.Equal(0, launcher.LaunchCalls);
    }

    [Fact]
    public async Task DownloadAndInstallAsync_WhenDownloadIsCancelled_PropagatesCancellation()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var updater = new FakeUpdater
        {
            CheckResult = UpdateCheckResult.Success("1.1.0", Release, true, "Update available."),
            DownloadHandler = (_, token) => Task.FromCanceled<DownloadResult>(token),
        };
        var coordinator = CreateCoordinator(updater, new FakeUpdateLauncher());
        await coordinator.CheckForUpdatesAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => coordinator.DownloadAndInstallAsync(cancellationToken: cts.Token));
    }

    [Fact]
    public async Task DownloadAndInstallAsync_WhenLauncherThrows_PreservesAvailabilityForRetry()
    {
        var update = new DownloadedUpdate(Release, Release.Assets[0], @"C:\Temp\update.zip");
        var updater = new FakeUpdater
        {
            CheckResult = UpdateCheckResult.Success("1.1.0", Release, true, "Update available."),
            DownloadResult = DownloadResult.Success(update),
        };
        var launcher = new FakeUpdateLauncher { OnLaunch = _ => throw new InvalidOperationException("cannot start") };
        var coordinator = CreateCoordinator(updater, launcher);
        await coordinator.CheckForUpdatesAsync();

        UpdateOperationResult failed = await coordinator.DownloadAndInstallAsync();
        Assert.False(failed.Succeeded);
        Assert.Equal("cannot start", failed.Error);

        launcher.OnLaunch = null;
        UpdateOperationResult retried = await coordinator.DownloadAndInstallAsync();
        Assert.True(retried.Succeeded);
        Assert.Equal(2, launcher.LaunchCalls);
    }

    [Fact]
    public void Constructor_RejectsNullDependencies()
    {
        var updater = new FakeUpdater();
        var launcher = new FakeUpdateLauncher();
        var logger = NullLogger<UpdateCoordinator>.Instance;

        Assert.Throws<ArgumentNullException>(() => new UpdateCoordinator(null!, launcher, logger));
        Assert.Throws<ArgumentNullException>(() => new UpdateCoordinator(updater, null!, logger));
        Assert.Throws<ArgumentNullException>(() => new UpdateCoordinator(updater, launcher, null!));
    }

    private static UpdateCoordinator CreateCoordinator(FakeUpdater updater, FakeUpdateLauncher launcher) =>
        new(updater, launcher, NullLogger<UpdateCoordinator>.Instance);
}
