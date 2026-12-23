using System.Diagnostics;
using AppUp;
using HardwareMonitorWidget.Updating;

namespace HardwareMonitorWidget.Tests;

public sealed class UpdateHelperLauncherTests : IDisposable
{
    private static readonly ReleaseInfo Release = new(
        "HardwareMonitorWidget-v1.2.0",
        "1.2.0",
        null,
        null,
        false,
        null,
        [new ReleaseAsset("HardwareMonitorWidget-1.2.0-win-x64.zip", 1024, null, "application/zip")]);

    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "HardwareMonitorWidget.Tests",
        Guid.NewGuid().ToString("N"));

    private string TempDirectory => Path.Combine(_directory, "temp");

    private string ApplicationDirectory => Path.Combine(_directory, "app");

    private string CurrentExecutable => Path.Combine(ApplicationDirectory, "HardwareMonitorWidget.exe");

    [Fact]
    public void Constructor_RejectsNullDependencies()
    {
        var logger = new RecordingLogger<UpdateHelperLauncher>();
        var starter = new FakeUpdateHelperProcessStarter();
        string directory = Path.Combine(_directory, "work");

        Assert.Throws<ArgumentNullException>(() =>
            new UpdateHelperLauncher(null!, starter, directory, directory, "app.exe"));
        Assert.Throws<ArgumentNullException>(() =>
            new UpdateHelperLauncher(logger, null!, directory, directory, "app.exe"));
        Assert.Throws<ArgumentNullException>(() =>
            new UpdateHelperLauncher(logger, starter, null!, directory, "app.exe"));
        Assert.Throws<ArgumentNullException>(() =>
            new UpdateHelperLauncher(logger, starter, directory, null!, "app.exe"));
    }

    [Fact]
    public void Launch_CopiesApplicationFilesAndStartsRenamedHelperWithArguments()
    {
        CreateApplicationFiles();
        var starter = new FakeUpdateHelperProcessStarter();
        var launcher = CreateLauncher(starter);
        var update = CreateUpdate();

        launcher.Launch(update);

        Assert.NotNull(starter.LastStartInfo);
        ProcessStartInfo startInfo = starter.LastStartInfo;
        string helperDirectory = Path.GetDirectoryName(startInfo.FileName)!;
        Assert.Equal(UpdateHelperDirectory.HelperExecutableName, Path.GetFileName(startInfo.FileName));
        Assert.StartsWith(UpdateHelperDirectory.GetRoot(TempDirectory), helperDirectory, StringComparison.OrdinalIgnoreCase);
        Assert.True(File.Exists(startInfo.FileName));
        Assert.Equal("exe-bytes", File.ReadAllText(startInfo.FileName));
        Assert.Equal("settings", File.ReadAllText(Path.Combine(helperDirectory, "appsettings.json")));
        Assert.Equal("native", File.ReadAllText(Path.Combine(helperDirectory, "runtimes", "native.dll")));
        Assert.False(File.Exists(Path.Combine(helperDirectory, "HardwareMonitorWidget.exe")));
        Assert.False(startInfo.UseShellExecute);
        Assert.True(startInfo.CreateNoWindow);
        Assert.Equal(System.Diagnostics.ProcessWindowStyle.Hidden, startInfo.WindowStyle);
        Assert.Equal(ApplicationDirectory, startInfo.WorkingDirectory);
        Assert.Equal(
            new[]
            {
                "--update-file", update.FilePath,
                "--release-tag", update.Release.TagName,
                "--asset-name", update.Asset.Name,
                "--application-directory", ApplicationDirectory,
                "--main-executable", CurrentExecutable,
                "--config", Path.Combine(ApplicationDirectory, "appsettings.json"),
            },
            startInfo.ArgumentList.ToArray());
        Assert.NotNull(starter.StartedProcess);
        Assert.True(starter.StartedProcess.Disposed);
    }

    [Fact]
    public void Launch_RemovesStaleHelperDirectoriesBeforeStarting()
    {
        CreateApplicationFiles();
        string stale = UpdateHelperDirectory.Create(TempDirectory);
        File.WriteAllText(Path.Combine(stale, "old.txt"), "old");
        Directory.SetLastWriteTimeUtc(stale, DateTime.UtcNow.AddHours(-1));
        var starter = new FakeUpdateHelperProcessStarter();
        var launcher = CreateLauncher(starter);

        launcher.Launch(CreateUpdate());

        Assert.False(Directory.Exists(stale));
        string newDirectory = Path.GetDirectoryName(starter.LastStartInfo!.FileName)!;
        Assert.True(Directory.Exists(newDirectory));
    }

    [Fact]
    public void Launch_WhenProcessStartFails_RemovesCreatedHelperDirectoryAndRethrows()
    {
        CreateApplicationFiles();
        var starter = new FakeUpdateHelperProcessStarter
        {
            StartException = new InvalidOperationException("cannot start"),
        };
        var launcher = CreateLauncher(starter);
        string root = UpdateHelperDirectory.GetRoot(TempDirectory);

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => launcher.Launch(CreateUpdate()));

        Assert.Equal("cannot start", exception.Message);
        Assert.Empty(Directory.GetDirectories(root));
    }

    [Fact]
    public void Launch_WhenCopyFails_RemovesCreatedHelperDirectoryAndRethrows()
    {
        Directory.CreateDirectory(TempDirectory);
        var launcher = CreateLauncher(new FakeUpdateHelperProcessStarter());
        string root = UpdateHelperDirectory.GetRoot(TempDirectory);

        Assert.Throws<DirectoryNotFoundException>(() => launcher.Launch(CreateUpdate()));

        Assert.Empty(Directory.GetDirectories(root));
    }

    [Fact]
    public void Launch_WithBlankArgumentValue_RemovesHelperDirectoryAndThrows()
    {
        CreateApplicationFiles();
        var launcher = CreateLauncher(new FakeUpdateHelperProcessStarter());
        var update = new DownloadedUpdate(Release, Release.Assets[0], " ");
        string root = UpdateHelperDirectory.GetRoot(TempDirectory);

        Assert.Throws<ArgumentException>(() => launcher.Launch(update));

        Assert.Empty(Directory.GetDirectories(root));
    }

    [Fact]
    public void Launch_WithMissingProcessPath_ThrowsInvalidOperationException()
    {
        var launcher = new UpdateHelperLauncher(
            new RecordingLogger<UpdateHelperLauncher>(),
            new FakeUpdateHelperProcessStarter(),
            TempDirectory,
            ApplicationDirectory,
            processPath: null);

        Assert.Throws<InvalidOperationException>(() => launcher.Launch(CreateUpdate()));
    }

    [Fact]
    public void Launch_WithDotnetHost_ThrowsInvalidOperationException()
    {
        var launcher = new UpdateHelperLauncher(
            new RecordingLogger<UpdateHelperLauncher>(),
            new FakeUpdateHelperProcessStarter(),
            TempDirectory,
            ApplicationDirectory,
            processPath: Path.Combine(ApplicationDirectory, "dotnet.exe"));

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => launcher.Launch(CreateUpdate()));

        Assert.Contains("published application executable", exception.Message);
    }

    private UpdateHelperLauncher CreateLauncher(FakeUpdateHelperProcessStarter starter) =>
        new(
            new RecordingLogger<UpdateHelperLauncher>(),
            starter,
            TempDirectory,
            ApplicationDirectory,
            CurrentExecutable);

    private void CreateApplicationFiles()
    {
        Directory.CreateDirectory(Path.Combine(ApplicationDirectory, "runtimes"));
        File.WriteAllText(CurrentExecutable, "exe-bytes");
        File.WriteAllText(Path.Combine(ApplicationDirectory, "appsettings.json"), "settings");
        File.WriteAllText(Path.Combine(ApplicationDirectory, "runtimes", "native.dll"), "native");
    }

    private static DownloadedUpdate CreateUpdate() =>
        new(Release, Release.Assets[0], Path.Combine(Path.GetTempPath(), "HardwareMonitorWidget-1.2.0-win-x64.zip"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
