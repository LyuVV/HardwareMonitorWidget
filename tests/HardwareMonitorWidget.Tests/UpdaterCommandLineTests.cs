using System.CommandLine;
using HardwareMonitorWidget.Updating;

namespace HardwareMonitorWidget.Tests;

public sealed class UpdaterCommandLineTests
{
    [Fact]
    public void Create_ExposesUpdateFileOptionAndDescription()
    {
        RootCommand command = UpdaterCommandLine.Create();

        Assert.Equal("Applies a downloaded Hardware Monitor Widget update.", command.Description);
        Assert.Contains(UpdaterCommandLine.UpdateFileOption, command.Options);
    }

    [Fact]
    public void Parse_ReadsUpdateFileOption()
    {
        RootCommand command = UpdaterCommandLine.Create();

        ParseResult result = command.Parse("--update-file update.zip");

        Assert.Empty(result.Errors);
        Assert.Equal("update.zip", result.GetValue(UpdaterCommandLine.UpdateFileOption));
    }

    [Fact]
    public void Create_CanBeCalledMultipleTimes()
    {
        RootCommand first = UpdaterCommandLine.Create();
        RootCommand second = UpdaterCommandLine.Create();

        Assert.Equal("first.zip", first.Parse("--update-file first.zip").GetValue(UpdaterCommandLine.UpdateFileOption));
        Assert.Equal("second.zip", second.Parse("--update-file second.zip").GetValue(UpdaterCommandLine.UpdateFileOption));
    }

    [Fact]
    public async Task InvokeAsync_WithoutArguments_ReturnsFailure()
    {
        int exitCode = await UpdaterCommandLine.Create().Parse(string.Empty).InvokeAsync();

        Assert.Equal(1, exitCode);
    }

    [Fact]
    public async Task InvokeAsync_WithBlankArgument_ReturnsFailure()
    {
        ParseResult parseResult = UpdaterCommandLine.Create().Parse(
        [
            "--update-file", " ",
            "--release-tag", "tag",
            "--asset-name", "asset.zip",
            "--application-directory", "app",
            "--main-executable", "app.exe",
            "--config", "appsettings.json",
        ]);

        int exitCode = await parseResult.InvokeAsync();

        Assert.Equal(1, exitCode);
    }

    [Fact]
    public async Task InvokeAsync_WithMissingConfigFile_ReturnsFailureWithoutInstalling()
    {
        string directory = Path.Combine(
            Path.GetTempPath(),
            "HardwareMonitorWidget.Tests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            ParseResult parseResult = UpdaterCommandLine.Create().Parse(
                [
                    "--update-file", Path.Combine(directory, "update.zip"),
                    "--release-tag", "HardwareMonitorWidget-v1.2.0",
                    "--asset-name", "HardwareMonitorWidget-1.2.0-win-x64.zip",
                    "--application-directory", directory,
                    "--main-executable", Path.Combine(directory, "missing.exe"),
                    "--config", Path.Combine(directory, "missing-appsettings.json"),
                ]);

            int exitCode = await parseResult.InvokeAsync();

            Assert.Equal(1, exitCode);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
