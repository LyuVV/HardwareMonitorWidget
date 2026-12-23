using HardwareMonitorWidget.Services;
using Microsoft.Extensions.Logging;

namespace HardwareMonitorWidget.Tests;

public sealed class FileLoggerProviderTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "HardwareMonitorWidget.Tests",
        Guid.NewGuid().ToString("N"));

    [Fact]
    public void Log_WritesFormattedMessageAndExceptionToFile()
    {
        string path = Path.Combine(_directory, "nested", "widget.log");
        using var provider = new FileLoggerProvider(path, 1024 * 1024);
        ILogger logger = provider.CreateLogger("HardwareMonitorWidget.Tests");

        logger.LogInformation("Sample message {Value}", 42);
        logger.LogError(new InvalidOperationException("boom"), "Failure");
        provider.Dispose();

        string text = File.ReadAllText(path);
        Assert.Contains("[Information] HardwareMonitorWidget.Tests: Sample message 42", text);
        Assert.Contains("[Error] HardwareMonitorWidget.Tests: Failure", text);
        Assert.Contains("InvalidOperationException", text);
        Assert.Contains("boom", text);
    }

    [Fact]
    public void Log_WhenFileExceedsLimit_RotatesPreviousFile()
    {
        string path = Path.Combine(_directory, "widget.log");
        using var provider = new FileLoggerProvider(path, 1024);
        ILogger logger = provider.CreateLogger("Rotation");
        string payload = new('x', 700);

        logger.LogInformation("{Payload}", payload);
        logger.LogInformation("{Payload}", payload);
        logger.LogInformation("{Payload}", payload);
        provider.Dispose();

        Assert.True(File.Exists(path));
        Assert.True(File.Exists(path + ".old"));
        Assert.True(new FileInfo(path + ".old").Length > 0);
    }

    [Fact]
    public void Logger_DoesNotLogNoneLevelAndReturnsNullScope()
    {
        using var provider = new FileLoggerProvider(Path.Combine(_directory, "scope.log"), 4096);
        ILogger logger = provider.CreateLogger("Scope");

        Assert.Null(logger.BeginScope("scope"));
        Assert.False(logger.IsEnabled(LogLevel.None));
        Assert.True(logger.IsEnabled(LogLevel.Information));
    }

    [Fact]
    public void Constructor_RejectsBlankPath()
    {
        Assert.Throws<ArgumentException>(() => new FileLoggerProvider(" ", 1024));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
