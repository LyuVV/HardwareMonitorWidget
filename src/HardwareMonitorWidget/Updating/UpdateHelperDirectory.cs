using Microsoft.Extensions.Logging;

namespace HardwareMonitorWidget.Updating;

public static class UpdateHelperDirectory
{
    public const string HelperExecutableName = "HardwareMonitorWidget.Updater.exe";

    public static string GetRoot(string tempDirectory) =>
        Path.Combine(tempDirectory, "HardwareMonitorWidget", "updater");

    public static string Create(string tempDirectory)
    {
        string root = GetRoot(tempDirectory);
        Directory.CreateDirectory(root);
        string directory = Path.Combine(root, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }

    public static void CleanupStale(
        string tempDirectory,
        TimeSpan minimumAge,
        string? keepDirectory,
        ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);

        string root = GetRoot(tempDirectory);
        if (!Directory.Exists(root))
        {
            return;
        }

        DateTime cutoff = DateTime.UtcNow - minimumAge;
        string? keepFullPath = string.IsNullOrEmpty(keepDirectory) ? null : Path.GetFullPath(keepDirectory);
        foreach (string directory in Directory.EnumerateDirectories(root))
        {
            try
            {
                if (keepFullPath is not null &&
                    string.Equals(Path.GetFullPath(directory), keepFullPath, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (Directory.GetLastWriteTimeUtc(directory) > cutoff)
                {
                    continue;
                }

                Directory.Delete(directory, recursive: true);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogDebug(exception, "Could not remove the stale update helper directory {Directory}.", directory);
            }
        }
    }

    public static bool TryDelete(string? directory, string tempDirectory, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        if (string.IsNullOrWhiteSpace(directory))
        {
            return false;
        }

        try
        {
            string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(GetRoot(tempDirectory)));
            string rootPrefix = root + Path.DirectorySeparatorChar;
            string fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
            if (!fullPath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase) ||
                !Directory.Exists(fullPath))
            {
                return false;
            }

            Directory.Delete(fullPath, recursive: true);
            return true;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            logger.LogDebug(exception, "Could not remove the update helper directory {Directory}.", directory);
            return false;
        }
    }
}
