using AppUp;
using Microsoft.Extensions.Logging;

namespace HardwareMonitorWidget.Updating;

public static class UpdateHelperRunner
{
    public static async Task<int> RunAsync(
        IUpdater updater,
        UpdateResultStore resultStore,
        string updateFile,
        string releaseTag,
        string assetName,
        string applicationDirectory,
        string mainExecutable,
        Action restartApplication,
        ILogger logger,
        CancellationToken cancellationToken,
        string? helperDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(updater);
        ArgumentNullException.ThrowIfNull(resultStore);
        ArgumentNullException.ThrowIfNull(restartApplication);
        ArgumentNullException.ThrowIfNull(logger);

        try
        {
            long archiveSize = new FileInfo(updateFile).Length;
            var release = new ReleaseInfo(releaseTag, null, null, null, false, null, Array.Empty<ReleaseAsset>());
            var asset = new ReleaseAsset(assetName, archiveSize, null, null);
            var update = new DownloadedUpdate(release, asset, Path.GetFullPath(updateFile));

            logger.LogInformation(
                "Applying update {ReleaseTag} from {UpdateFile} to {ApplicationDirectory}.",
                releaseTag,
                updateFile,
                applicationDirectory);
            InstallResult result = await updater.InstallAsync(
                update,
                restart: true,
                cancellationToken: cancellationToken);

            if (result.Succeeded)
            {
                logger.LogInformation("Update {ReleaseTag} installed.", releaseTag);
                return 0;
            }

            logger.LogError("Update installation failed: {Message}", result.Message);
            return Fail(result.Message ?? "Update installation failed.");
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("Update installation was cancelled.");
            return Fail("Update installation was cancelled.");
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Update installation failed.");
            return Fail(exception.Message);
        }

        int Fail(string message)
        {
            resultStore.Save(new UpdateOutcome(false, message, helperDirectory));
            try
            {
                restartApplication();
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed to restart {Executable} after an update failure.", mainExecutable);
            }

            return 1;
        }
    }
}
