using System.Diagnostics;
using AppUp;
using Microsoft.Extensions.Logging;

namespace HardwareMonitorWidget.Updating;

public sealed class UpdateHelperLauncher : IUpdateLauncher
{
    private readonly ILogger<UpdateHelperLauncher> _logger;
    private readonly IUpdateHelperProcessStarter _processStarter;
    private readonly string _tempDirectory;
    private readonly string _applicationDirectory;
    private readonly string? _processPath;

    public UpdateHelperLauncher(ILogger<UpdateHelperLauncher> logger)
        : this(
            logger,
            new ProcessUpdateHelperStarter(),
            Path.GetTempPath(),
            AppContext.BaseDirectory,
            Environment.ProcessPath)
    {
    }

    public UpdateHelperLauncher(
        ILogger<UpdateHelperLauncher> logger,
        IUpdateHelperProcessStarter processStarter,
        string tempDirectory,
        string applicationDirectory,
        string? processPath)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _processStarter = processStarter ?? throw new ArgumentNullException(nameof(processStarter));
        _tempDirectory = tempDirectory ?? throw new ArgumentNullException(nameof(tempDirectory));
        _applicationDirectory = applicationDirectory ?? throw new ArgumentNullException(nameof(applicationDirectory));
        _processPath = processPath;
    }

    public void Launch(DownloadedUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);

        string currentExecutable = _processPath
            ?? throw new InvalidOperationException("The current executable path could not be determined.");
        if (Path.GetFileNameWithoutExtension(currentExecutable).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Self-update requires the published application executable.");
        }

        UpdateHelperDirectory.CleanupStale(_tempDirectory, TimeSpan.Zero, keepDirectory: null, _logger);
        string helperDirectory = UpdateHelperDirectory.Create(_tempDirectory);
        try
        {
            string helperExecutable = Path.Combine(helperDirectory, UpdateHelperDirectory.HelperExecutableName);
            CopyApplicationFiles(_applicationDirectory, currentExecutable, helperDirectory, helperExecutable);

            ProcessStartInfo startInfo = BuildStartInfo(update, helperExecutable, currentExecutable);
            using IUpdateHelperProcess process = _processStarter.Start(startInfo);
            _logger.LogInformation(
                "Started update helper process {ProcessId} from {HelperDirectory}.",
                process.Id,
                helperDirectory);
        }
        catch
        {
            UpdateHelperDirectory.TryDelete(helperDirectory, _tempDirectory, _logger);
            throw;
        }
    }

    private ProcessStartInfo BuildStartInfo(
        DownloadedUpdate update,
        string helperExecutable,
        string currentExecutable)
    {
        var startInfo = new ProcessStartInfo(helperExecutable)
        {
            UseShellExecute = false,
            WorkingDirectory = _applicationDirectory,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
        };
        AddArgument(startInfo, "--update-file", update.FilePath);
        AddArgument(startInfo, "--release-tag", update.Release.TagName);
        AddArgument(startInfo, "--asset-name", update.Asset.Name);
        AddArgument(startInfo, "--application-directory", _applicationDirectory);
        AddArgument(startInfo, "--main-executable", currentExecutable);
        AddArgument(startInfo, "--config", Path.Combine(_applicationDirectory, "appsettings.json"));
        return startInfo;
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
