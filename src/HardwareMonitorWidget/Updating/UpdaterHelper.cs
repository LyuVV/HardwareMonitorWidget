using System.Diagnostics;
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
        if (!File.Exists(configPath))
        {
            TryRestartApplication(mainExecutable, applicationDirectory);
            return 1;
        }

        try
        {
            using ServiceProvider provider = ApplicationServices.Build(
                configPath,
                options =>
                {
                    options.ApplicationDirectory = Path.GetFullPath(applicationDirectory);
                    options.MainExecutablePath = Path.GetFullPath(mainExecutable);
                    options.AutoRestart = true;
                });
            ILoggerFactory loggerFactory = provider.GetRequiredService<ILoggerFactory>();
            ILogger logger = loggerFactory.CreateLogger("HardwareMonitorWidget.Updater");
            IUpdater updater = provider.GetRequiredService<IUpdater>();
            UpdateResultStore resultStore = provider.GetRequiredService<UpdateResultStore>();
            string fullMainExecutable = Path.GetFullPath(mainExecutable);
            string fullApplicationDirectory = Path.GetFullPath(applicationDirectory);

            return await UpdateHelperRunner.RunAsync(
                updater,
                resultStore,
                updateFile,
                releaseTag,
                assetName,
                fullApplicationDirectory,
                fullMainExecutable,
                () => StartMainApplication(fullMainExecutable, fullApplicationDirectory),
                logger,
                cancellationToken,
                AppContext.BaseDirectory);
        }
        catch
        {
            TryRestartApplication(mainExecutable, applicationDirectory);
            throw;
        }
    }

    private static void TryRestartApplication(string executable, string workingDirectory)
    {
        try
        {
            StartMainApplication(executable, workingDirectory);
        }
        catch (Exception)
        {
            // Best-effort recovery when the helper cannot initialize its services.
        }
    }

    private static void StartMainApplication(string executable, string workingDirectory)
    {
        _ = Process.Start(new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            WorkingDirectory = workingDirectory,
        }) ?? throw new InvalidOperationException("The main application process could not be restarted.");
    }
}
