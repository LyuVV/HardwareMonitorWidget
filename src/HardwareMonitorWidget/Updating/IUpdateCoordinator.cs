using AppUp;

namespace HardwareMonitorWidget.Updating;

public interface IUpdateCoordinator
{
    Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken cancellationToken = default);

    Task<UpdateOperationResult> DownloadAndInstallAsync(
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default);
}
