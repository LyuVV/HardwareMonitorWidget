using AppUp;
using HardwareMonitorWidget.Models;
using HardwareMonitorWidget.Services;
using HardwareMonitorWidget.Updating;

namespace HardwareMonitorWidget.Tests;

internal sealed class FakeUpdater : IUpdater
{
    public UpdateCheckResult CheckResult { get; set; } =
        UpdateCheckResult.Success("1.1.0", null, false, "You are up to date.");

    public DownloadResult DownloadResult { get; set; } = DownloadResult.Failed("No download was configured.");

    public Func<CancellationToken, Task<UpdateCheckResult>>? CheckHandler { get; set; }

    public Func<IProgress<double>?, CancellationToken, Task<DownloadResult>>? DownloadHandler { get; set; }

    public int CheckCalls { get; private set; }

    public int DownloadCalls { get; private set; }

    public Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken cancellationToken = default)
    {
        CheckCalls++;
        return CheckHandler is not null
            ? CheckHandler(cancellationToken)
            : Task.FromResult(CheckResult);
    }

    public Task<DownloadResult> DownloadLatestAsync(
        string? destinationFilePath = null,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        DownloadCalls++;
        return DownloadHandler is not null
            ? DownloadHandler(progress, cancellationToken)
            : Task.FromResult(DownloadResult);
    }

    public Task<DownloadResult> DownloadAsync(
        string version,
        string? destinationFilePath = null,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<InstallResult> InstallAsync(
        DownloadedUpdate update,
        bool? restart = null,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<UpdateCheckResult> UpdateAsync(
        string? destinationFilePath = null,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public void Dispose()
    {
    }
}

internal sealed class FakeUpdateLauncher : IUpdateLauncher
{
    public DownloadedUpdate? LastUpdate { get; private set; }

    public int LaunchCalls { get; private set; }

    public Action<DownloadedUpdate>? OnLaunch { get; set; }

    public void Launch(DownloadedUpdate update)
    {
        LaunchCalls++;
        LastUpdate = update;
        OnLaunch?.Invoke(update);
    }
}

internal sealed class RecordingProgress : IProgress<double>
{
    public List<double> Values { get; } = [];

    public void Report(double value) => Values.Add(value);
}

internal sealed class FakeHardwareMonitorService : IHardwareMonitorService
{
    public HardwareMetrics Metrics { get; set; } = new();

    public int ReadCalls { get; private set; }

    public HardwareMetrics Read(string driveName)
    {
        ReadCalls++;
        return Metrics;
    }

    public void Dispose()
    {
    }
}

internal sealed class FakeUpdateCoordinator : IUpdateCoordinator
{
    public UpdateCheckResult CheckResult { get; set; } =
        UpdateCheckResult.Success("1.1.0", null, false, "You are up to date.");

    public UpdateOperationResult OperationResult { get; set; } = UpdateOperationResult.Success();

    public Func<CancellationToken, Task<UpdateCheckResult>>? CheckHandler { get; set; }

    public Func<IProgress<double>?, CancellationToken, Task<UpdateOperationResult>>? OperationHandler { get; set; }

    public int CheckCalls { get; private set; }

    public int OperationCalls { get; private set; }

    public Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken cancellationToken = default)
    {
        CheckCalls++;
        return CheckHandler is not null
            ? CheckHandler(cancellationToken)
            : Task.FromResult(CheckResult);
    }

    public Task<UpdateOperationResult> DownloadAndInstallAsync(
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        OperationCalls++;
        return OperationHandler is not null
            ? OperationHandler(progress, cancellationToken)
            : Task.FromResult(OperationResult);
    }
}
