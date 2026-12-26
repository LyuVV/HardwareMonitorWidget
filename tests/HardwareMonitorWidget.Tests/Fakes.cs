using System.Diagnostics;
using AppUp;
using HardwareMonitorWidget.Domain;
using HardwareMonitorWidget.Models;
using HardwareMonitorWidget.Services;
using HardwareMonitorWidget.Updating;
using Microsoft.Extensions.Logging;

namespace HardwareMonitorWidget.Tests;

internal sealed class FakeUpdater : IUpdater
{
    public UpdateCheckResult CheckResult { get; set; } =
        UpdateCheckResult.Success("1.1.0", null, false, "You are up to date.");

    public DownloadResult DownloadResult { get; set; } = DownloadResult.Failed("No download was configured.");

    public Func<CancellationToken, Task<UpdateCheckResult>>? CheckHandler { get; set; }

    public Func<IProgress<double>?, CancellationToken, Task<DownloadResult>>? DownloadHandler { get; set; }

    public InstallResult InstallResult { get; set; } = InstallResult.Success("Installed.");

    public Func<DownloadedUpdate, bool?, IProgress<double>?, CancellationToken, Task<InstallResult>>? InstallHandler { get; set; }

    public int CheckCalls { get; private set; }

    public int DownloadCalls { get; private set; }

    public int InstallCalls { get; private set; }

    public DownloadedUpdate? LastInstalledUpdate { get; private set; }

    public bool? LastInstallRestart { get; private set; }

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
        CancellationToken cancellationToken = default)
    {
        InstallCalls++;
        LastInstalledUpdate = update;
        LastInstallRestart = restart;
        return InstallHandler is not null
            ? InstallHandler(update, restart, progress, cancellationToken)
            : Task.FromResult(InstallResult);
    }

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

internal sealed class FakeTaskbarNativeApi : ITaskbarNativeApi
{
    public IntPtr TaskbarWindow { get; set; } = new(100);

    public IntPtr TrayWindow { get; set; } = new(200);

    public bool RectLookupSucceeds { get; set; } = true;

    public TaskbarIconAlignment IconAlignment { get; set; } = TaskbarIconAlignment.Center;

    public TaskbarSize TaskbarSize { get; set; } = TaskbarSize.Default;

    public int GetIconAlignmentCalls { get; private set; }

    public int GetTaskbarSizeCalls { get; private set; }

    public IntPtr FailingRectWindow { get; set; }

    public PixelRect TaskbarRect { get; set; } = new(0, 1040, 1920, 40);

    public PixelRect TrayRect { get; set; } = new(1700, 1040, 220, 40);

    public uint Dpi { get; set; } = 96;

    public long ExStyle { get; set; } = 0x00040000L;

    public bool SetBoundsSucceeds { get; set; } = true;

    public int GetExStyleCalls { get; private set; }

    public List<long> AssignedExStyles { get; } = [];

    public List<DockBounds> AssignedBounds { get; } = [];

    public IntPtr FindTaskbarWindow() => TaskbarWindow;

    public IntPtr FindTrayWindow(IntPtr taskbarWindow) =>
        taskbarWindow == TaskbarWindow ? TrayWindow : IntPtr.Zero;

    public TaskbarIconAlignment GetTaskbarIconAlignment()
    {
        GetIconAlignmentCalls++;
        return IconAlignment;
    }

    public TaskbarSize GetTaskbarSize()
    {
        GetTaskbarSizeCalls++;
        return TaskbarSize;
    }

    public bool TryGetWindowRect(IntPtr windowHandle, out PixelRect rect)
    {
        if (!RectLookupSucceeds || windowHandle == FailingRectWindow)
        {
            rect = default;
            return false;
        }

        if (windowHandle == TaskbarWindow)
        {
            rect = TaskbarRect;
            return true;
        }

        if (windowHandle == TrayWindow)
        {
            rect = TrayRect;
            return true;
        }

        rect = default;
        return false;
    }

    public uint GetDpiForWindow(IntPtr windowHandle) => Dpi;

    public long GetWindowExStyle(IntPtr windowHandle)
    {
        GetExStyleCalls++;
        return ExStyle;
    }

    public long SetWindowExStyle(IntPtr windowHandle, long exStyle)
    {
        AssignedExStyles.Add(exStyle);
        ExStyle = exStyle;
        return exStyle;
    }

    public bool SetTopmostWindowBounds(IntPtr windowHandle, DockBounds bounds)
    {
        if (!SetBoundsSucceeds)
        {
            return false;
        }

        AssignedBounds.Add(bounds);
        return true;
    }
}

internal sealed class FakeUpdateHelperProcess : IUpdateHelperProcess
{
    public int Id { get; init; } = 4242;

    public bool Disposed { get; private set; }

    public void Dispose() => Disposed = true;
}

internal sealed class FakeUpdateHelperProcessStarter : IUpdateHelperProcessStarter
{
    public ProcessStartInfo? LastStartInfo { get; private set; }

    public Exception? StartException { get; set; }

    public FakeUpdateHelperProcess? StartedProcess { get; private set; }

    public IUpdateHelperProcess Start(ProcessStartInfo startInfo)
    {
        LastStartInfo = startInfo;
        if (StartException is not null)
        {
            throw StartException;
        }

        StartedProcess = new FakeUpdateHelperProcess();
        return StartedProcess;
    }
}

internal sealed class RecordingLogger<T> : ILogger<T>
{
    public List<(LogLevel Level, string Message)> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        Entries.Add((logLevel, formatter(state, exception)));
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
