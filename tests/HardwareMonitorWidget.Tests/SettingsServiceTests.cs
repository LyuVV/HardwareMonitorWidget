using HardwareMonitorWidget.Models;
using HardwareMonitorWidget.Options;
using HardwareMonitorWidget.Services;
using Microsoft.Extensions.Logging.Abstractions;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace HardwareMonitorWidget.Tests;

public sealed class SettingsServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "HardwareMonitorWidget.Tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public void LoadSettings_WhenFileDoesNotExist_UsesMonitoringOptions()
    {
        SettingsService service = CreateService(Path.Combine(_directory, "missing.json"), new MonitoringOptions
        {
            UpdateInterval = 1500,
            MonitorDrive = "D:\\",
            CpuLoadWarning = 35,
            CpuLoadCritical = 85,
        });

        AppSettings settings = service.LoadSettings();

        Assert.Equal(1500, settings.UpdateInterval);
        Assert.Equal("D:\\", settings.MonitorDrive);
        Assert.Equal(35, settings.CpuLoadWarning);
        Assert.Equal(85, settings.CpuLoadCritical);
        Assert.Null(settings.WindowLeft);
        Assert.Null(settings.WindowTop);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsAllSettingsIncludingNegativeWindowCoordinates()
    {
        string path = Path.Combine(_directory, "nested", "settings.json");
        SettingsService service = CreateService(path, new MonitoringOptions());
        var settings = new AppSettings
        {
            WindowLeft = -1920,
            WindowTop = -40.5,
            DockToTaskbar = false,
            ShowGpu = false,
            ShowDisk = false,
            UpdateInterval = 750,
            MonitorDrive = "E:\\",
            CpuLoadWarning = 30,
            CpuLoadCritical = 70,
            CpuTempWarning = 50,
            CpuTempCritical = 75,
            GpuLoadWarning = 35,
            GpuLoadCritical = 75,
            GpuTempWarning = 55,
            GpuTempCritical = 85,
            RamLoadWarning = 40,
            RamLoadCritical = 90,
            DiskFreeWarningPercent = 15,
            DiskFreeCriticalPercent = 3,
        };

        service.SaveSettings(settings);
        AppSettings loaded = service.LoadSettings();

        Assert.Equal(settings.WindowLeft, loaded.WindowLeft);
        Assert.Equal(settings.WindowTop, loaded.WindowTop);
        Assert.Equal(settings.UpdateInterval, loaded.UpdateInterval);
        Assert.Equal(settings.MonitorDrive, loaded.MonitorDrive);
        Assert.Equal(settings.CpuLoadWarning, loaded.CpuLoadWarning);
        Assert.Equal(settings.CpuLoadCritical, loaded.CpuLoadCritical);
        Assert.Equal(settings.CpuTempWarning, loaded.CpuTempWarning);
        Assert.Equal(settings.CpuTempCritical, loaded.CpuTempCritical);
        Assert.Equal(settings.GpuLoadWarning, loaded.GpuLoadWarning);
        Assert.Equal(settings.GpuLoadCritical, loaded.GpuLoadCritical);
        Assert.Equal(settings.GpuTempWarning, loaded.GpuTempWarning);
        Assert.Equal(settings.GpuTempCritical, loaded.GpuTempCritical);
        Assert.Equal(settings.RamLoadWarning, loaded.RamLoadWarning);
        Assert.Equal(settings.RamLoadCritical, loaded.RamLoadCritical);
        Assert.Equal(settings.DiskFreeWarningPercent, loaded.DiskFreeWarningPercent);
        Assert.Equal(settings.DiskFreeCriticalPercent, loaded.DiskFreeCriticalPercent);
        Assert.False(loaded.DockToTaskbar);
        Assert.False(loaded.ShowGpu);
        Assert.False(loaded.ShowDisk);
        Assert.True(loaded.ShowCpu);
        Assert.True(loaded.ShowRam);
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public void LoadSettings_WithInvalidValues_ReturnsDefaults()
    {
        string path = Path.Combine(_directory, "invalid.json");
        Directory.CreateDirectory(_directory);
        File.WriteAllText(path, """
            {
              "UpdateInterval": -5,
              "MonitorDrive": "",
              "CpuLoadWarning": 80,
              "CpuLoadCritical": 40
            }
            """);
        SettingsService service = CreateService(path, new MonitoringOptions());

        AppSettings loaded = service.LoadSettings();

        Assert.Equal(1000, loaded.UpdateInterval);
        Assert.Equal("C:\\", loaded.MonitorDrive);
        Assert.Equal(50, loaded.CpuLoadWarning);
        Assert.Equal(80, loaded.CpuLoadCritical);
    }

    [Fact]
    public void LoadSettings_WithLegacyTaskbarPlacement_IgnoresUnknownProperty()
    {
        string path = Path.Combine(_directory, "legacy.json");
        Directory.CreateDirectory(_directory);
        File.WriteAllText(path, """
            {
              "TaskbarPlacement": "Center",
              "DockToTaskbar": false
            }
            """);
        SettingsService service = CreateService(path, new MonitoringOptions());

        AppSettings loaded = service.LoadSettings();

        Assert.False(loaded.DockToTaskbar);
        Assert.Equal(1000, loaded.UpdateInterval);
    }

    [Fact]
    public void LoadSettings_WithMalformedJson_ReturnsDefaults()
    {
        string path = Path.Combine(_directory, "malformed.json");
        Directory.CreateDirectory(_directory);
        File.WriteAllText(path, "{ not valid json");
        SettingsService service = CreateService(path, new MonitoringOptions());

        AppSettings loaded = service.LoadSettings();

        Assert.Equal(1000, loaded.UpdateInterval);
        Assert.Equal("C:\\", loaded.MonitorDrive);
    }

    [Fact]
    public void LoadSettings_WithNullJson_ReturnsDefaults()
    {
        string path = Path.Combine(_directory, "null.json");
        Directory.CreateDirectory(_directory);
        File.WriteAllText(path, "null");
        SettingsService service = CreateService(path, new MonitoringOptions());

        Assert.Equal(1000, service.LoadSettings().UpdateInterval);
    }

    [Fact]
    public void Constructor_ExpandsEnvironmentVariablesInPath()
    {
        string path = Path.Combine(_directory, "env.json");
        Environment.SetEnvironmentVariable("HWM_TEST_SETTINGS_FILE", path);
        try
        {
            SettingsService service = CreateService("%HWM_TEST_SETTINGS_FILE%", new MonitoringOptions());
            Assert.Equal(Path.GetFullPath(path), service.SettingsPath);
        }
        finally
        {
            Environment.SetEnvironmentVariable("HWM_TEST_SETTINGS_FILE", null);
        }
    }

    [Fact]
    public void SaveSettings_WhenPathIsUnwritable_DoesNotThrow()
    {
        string directoryPath = Path.Combine(_directory, "file-as-directory");
        Directory.CreateDirectory(_directory);
        File.WriteAllText(directoryPath, "blocking file");
        SettingsService service = CreateService(Path.Combine(directoryPath, "settings.json"), new MonitoringOptions());

        service.SaveSettings(new AppSettings());

        Assert.True(File.Exists(directoryPath));
    }

    [Fact]
    public void SaveSettings_ThrowsForNullSettings()
    {
        SettingsService service = CreateService(Path.Combine(_directory, "settings.json"), new MonitoringOptions());
        Assert.Throws<ArgumentNullException>(() => service.SaveSettings(null!));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private static SettingsService CreateService(string settingsPath, MonitoringOptions options) =>
        new(
            MsOptions.Create(options),
            MsOptions.Create(new WindowOptions()),
            MsOptions.Create(new StorageOptions { SettingsFile = settingsPath }),
            NullLogger<SettingsService>.Instance);
}
