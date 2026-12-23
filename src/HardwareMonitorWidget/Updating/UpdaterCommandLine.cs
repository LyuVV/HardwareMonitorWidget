using System.CommandLine;
using System.Diagnostics.CodeAnalysis;

namespace HardwareMonitorWidget.Updating;

[ExcludeFromCodeCoverage]
public static class UpdaterCommandLine
{
    private static readonly Option<string?> UpdateFile = new("--update-file")
    {
        Description = "Path to the downloaded update archive.",
    };

    private static readonly Option<string?> ReleaseTag = new("--release-tag")
    {
        Description = "Release tag of the downloaded update.",
    };

    private static readonly Option<string?> AssetName = new("--asset-name")
    {
        Description = "Name of the downloaded release asset.",
    };

    private static readonly Option<string?> ApplicationDirectory = new("--application-directory")
    {
        Description = "Application directory that receives the update.",
    };

    private static readonly Option<string?> MainExecutable = new("--main-executable")
    {
        Description = "Main application executable to restart after installation.",
    };

    private static readonly Option<string?> ConfigPath = new("--config")
    {
        Description = "Path to the application configuration file.",
    };

    public static Option<string?> UpdateFileOption => UpdateFile;

    public static RootCommand Create()
    {
        var command = new RootCommand("Applies a downloaded Hardware Monitor Widget update.")
        {
            UpdateFile,
            ReleaseTag,
            AssetName,
            ApplicationDirectory,
            MainExecutable,
            ConfigPath,
        };

        command.SetAction(async (parseResult, cancellationToken) =>
        {
            string? updateFile = parseResult.GetValue(UpdateFile);
            string? releaseTag = parseResult.GetValue(ReleaseTag);
            string? assetName = parseResult.GetValue(AssetName);
            string? applicationDirectory = parseResult.GetValue(ApplicationDirectory);
            string? mainExecutable = parseResult.GetValue(MainExecutable);
            string? configPath = parseResult.GetValue(ConfigPath);

            if (string.IsNullOrWhiteSpace(updateFile) ||
                string.IsNullOrWhiteSpace(releaseTag) ||
                string.IsNullOrWhiteSpace(assetName) ||
                string.IsNullOrWhiteSpace(applicationDirectory) ||
                string.IsNullOrWhiteSpace(mainExecutable) ||
                string.IsNullOrWhiteSpace(configPath))
            {
                return 1;
            }

            return await UpdaterHelper.RunAsync(
                updateFile,
                releaseTag,
                assetName,
                applicationDirectory,
                mainExecutable,
                configPath,
                cancellationToken);
        });

        return command;
    }
}
