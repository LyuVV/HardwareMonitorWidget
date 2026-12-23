using System.Diagnostics.CodeAnalysis;
using AppUp;
using HardwareMonitorWidget.Composition;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HardwareMonitorWidget.Updating;

[ExcludeFromCodeCoverage]
public static class UpdaterHelper
{
    public static async Task<int> RunAsync(
        string updateFile,
        string releaseTag,
        string assetName,
        string applicationDirectory,
        string mainExecutable,
        string configPath,
        CancellationToken cancellationToken)
    {
        if (!File.Exists(configPath) || !File.Exists(updateFile))
        {
            return 1;
        }

        using ServiceProvider provider = ApplicationServices.Build(
            configPath,
            options =>
            {
                options.ApplicationDirectory = Path.GetFullPath(applicationDirectory);
                options.MainExecutablePath = Path.GetFullPath(mainExecutable);
                options.AutoRestart = true;
            });
        ILogger logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("HardwareMonitorWidget.Updater");

        try
        {
            IUpdater updater = provider.GetRequiredService<IUpdater>();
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
            return 1;
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("Update installation was cancelled.");
            return 1;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Update installation failed.");
            return 1;
        }
    }
}
