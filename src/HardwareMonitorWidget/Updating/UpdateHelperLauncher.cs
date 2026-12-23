using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using AppUp;
using Microsoft.Extensions.Logging;

namespace HardwareMonitorWidget.Updating;

[ExcludeFromCodeCoverage]
public sealed class UpdateHelperLauncher : IUpdateLauncher
{
    private const string HelperExecutableName = "HardwareMonitorWidget.Updater.exe";
    private readonly ILogger<UpdateHelperLauncher> _logger;

    public UpdateHelperLauncher(ILogger<UpdateHelperLauncher> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public void Launch(DownloadedUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);

        string currentExecutable = Environment.ProcessPath
            ?? throw new InvalidOperationException("The current executable path could not be determined.");
        if (Path.GetFileNameWithoutExtension(currentExecutable).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Self-update requires the published application executable.");
        }

        string applicationDirectory = AppContext.BaseDirectory;
        string helperDirectory = Path.Combine(
            Path.GetTempPath(),
            "HardwareMonitorWidget",
            "updater",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(helperDirectory);
        string helperExecutable = Path.Combine(helperDirectory, HelperExecutableName);

        CopyApplicationFiles(applicationDirectory, currentExecutable, helperDirectory, helperExecutable);

        var startInfo = new ProcessStartInfo(helperExecutable)
        {
            UseShellExecute = false,
            WorkingDirectory = applicationDirectory,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
        };
        AddArgument(startInfo, "--update-file", update.FilePath);
        AddArgument(startInfo, "--release-tag", update.Release.TagName);
        AddArgument(startInfo, "--asset-name", update.Asset.Name);
        AddArgument(startInfo, "--application-directory", applicationDirectory);
        AddArgument(startInfo, "--main-executable", currentExecutable);
        AddArgument(startInfo, "--config", Path.Combine(applicationDirectory, "appsettings.json"));

        using Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("The update helper process could not be started.");
        _logger.LogInformation(
            "Started update helper process {ProcessId} from {HelperDirectory}.",
            process.Id,
            helperDirectory);
    }

    private static void CopyApplicationFiles(
        string sourceDirectory,
        string currentExecutable,
        string helperDirectory,
        string helperExecutable)
    {
        foreach (string directory in Directory.GetDirectories(sourceDirectory, "*", SearchOption.AllDirectories))
        {
            Directory.CreateDirectory(Path.Combine(helperDirectory, Path.GetRelativePath(sourceDirectory, directory)));
        }

        string currentExecutableName = Path.GetFileName(currentExecutable);
        foreach (string file in Directory.GetFiles(sourceDirectory, "*", SearchOption.AllDirectories))
        {
            string relativePath = Path.GetRelativePath(sourceDirectory, file);
            if (relativePath.Equals(currentExecutableName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string targetPath = Path.Combine(helperDirectory, relativePath);
            string? targetDirectory = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(targetDirectory))
            {
                Directory.CreateDirectory(targetDirectory);
            }

            File.Copy(file, targetPath, overwrite: true);
        }

        File.Copy(currentExecutable, helperExecutable, overwrite: true);
    }

    private static void AddArgument(ProcessStartInfo startInfo, string name, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("An update helper argument is missing.", nameof(value));
        }

        startInfo.ArgumentList.Add(name);
        startInfo.ArgumentList.Add(value);
    }
}
