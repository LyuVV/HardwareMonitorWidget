using AppUp;
using Microsoft.Extensions.Logging;

namespace HardwareMonitorWidget.Updating;

public sealed class UpdateCoordinator : IUpdateCoordinator
{
    private readonly IUpdater _updater;
    private readonly IUpdateLauncher _launcher;
    private readonly ILogger<UpdateCoordinator> _logger;
    private bool _updateAvailable;

    public UpdateCoordinator(IUpdater updater, IUpdateLauncher launcher, ILogger<UpdateCoordinator> logger)
    {
        _updater = updater ?? throw new ArgumentNullException(nameof(updater));
        _launcher = launcher ?? throw new ArgumentNullException(nameof(launcher));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken cancellationToken = default)
    {
        UpdateCheckResult result;
        try
        {
            result = await _updater.CheckForUpdatesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Update check failed.");
            result = UpdateCheckResult.Failed(exception.Message);
        }

        _updateAvailable = result.Succeeded && result.IsUpdateAvailable;
        if (result.Succeeded && result.IsUpdateAvailable)
        {
            _logger.LogInformation("Update {Version} is available.", result.LatestRelease?.TagName);
        }
        else if (result.Succeeded)
        {
            _logger.LogDebug("No update is available: {Message}", result.Message);
        }
        else
        {
            _logger.LogWarning("Update check failed: {Message}", result.Message);
        }

        return result;
    }

    public async Task<UpdateOperationResult> DownloadAndInstallAsync(
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (!_updateAvailable)
        {
            return UpdateOperationResult.Failed("No update is available.");
        }

        try
        {
            DownloadResult download = await _updater
                .DownloadLatestAsync(progress: progress, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            if (!download.Succeeded || download.Update is null)
            {
                string error = download.Error ?? "The update download did not return an update.";
                _logger.LogError("Update download failed: {Error}", error);
                return UpdateOperationResult.Failed(error);
            }

            _launcher.Launch(download.Update);
            _updateAvailable = false;
            _logger.LogInformation(
                "Update {Version} downloaded and the update helper was started.",
                download.Update.Release.TagName);
            return UpdateOperationResult.Success();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Update installation preparation failed.");
            return UpdateOperationResult.Failed(exception.Message);
        }
    }
}
