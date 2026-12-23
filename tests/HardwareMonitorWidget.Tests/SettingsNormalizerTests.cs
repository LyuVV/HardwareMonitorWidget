using HardwareMonitorWidget.Domain;
using HardwareMonitorWidget.Models;

namespace HardwareMonitorWidget.Tests;

public sealed class SettingsNormalizerTests
{
    private static readonly AppSettings Defaults = new()
    {
        UpdateInterval = 1000,
        MonitorDrive = "C:\\",
        CpuLoadWarning = 50,
        CpuLoadCritical = 80,
        CpuTempWarning = 60,
        CpuTempCritical = 80,
        GpuLoadWarning = 50,
        GpuLoadCritical = 80,
        GpuTempWarning = 60,
        GpuTempCritical = 80,
        RamLoadWarning = 50,
        RamLoadCritical = 80,
        DiskFreeWarningPercent = 10,
        DiskFreeCriticalPercent = 5,
    };

    [Fact]
    public void Normalize_WithNullLoadedSettings_ReturnsDefaults()
    {
        Assert.Same(Defaults, SettingsNormalizer.Normalize(null, Defaults));
    }

    [Fact]
    public void Normalize_KeepsValidValues()
    {
        var loaded = new AppSettings
        {
            WindowLeft = -1920,
            WindowTop = 42.5,
            UpdateInterval = 2500,
            MonitorDrive = "D:\\",
            CpuLoadWarning = 40,
            CpuLoadCritical = 90,
            CpuTempWarning = 55,
            CpuTempCritical = 85,
            GpuLoadWarning = 45,
            GpuLoadCritical = 95,
            GpuTempWarning = 65,
            GpuTempCritical = 90,
            RamLoadWarning = 60,
            RamLoadCritical = 85,
            DiskFreeWarningPercent = 20,
            DiskFreeCriticalPercent = 8,
        };

        AppSettings result = SettingsNormalizer.Normalize(loaded, Defaults);

        Assert.Equal(-1920, result.WindowLeft);
        Assert.Equal(42.5, result.WindowTop);
        Assert.Equal(2500, result.UpdateInterval);
        Assert.Equal("D:\\", result.MonitorDrive);
        Assert.Equal(40, result.CpuLoadWarning);
        Assert.Equal(90, result.CpuLoadCritical);
        Assert.Equal(55, result.CpuTempWarning);
        Assert.Equal(85, result.CpuTempCritical);
        Assert.Equal(45, result.GpuLoadWarning);
        Assert.Equal(95, result.GpuLoadCritical);
        Assert.Equal(65, result.GpuTempWarning);
        Assert.Equal(90, result.GpuTempCritical);
        Assert.Equal(60, result.RamLoadWarning);
        Assert.Equal(85, result.RamLoadCritical);
        Assert.Equal(20, result.DiskFreeWarningPercent);
        Assert.Equal(8, result.DiskFreeCriticalPercent);
    }

    [Fact]
    public void Normalize_RepairsMissingAndInvalidValues()
    {
        var loaded = new AppSettings
        {
            WindowLeft = double.NaN,
            WindowTop = double.PositiveInfinity,
            UpdateInterval = 0,
            MonitorDrive = "   ",
            CpuLoadWarning = 90,
            CpuLoadCritical = 80,
            CpuTempWarning = -1,
            CpuTempCritical = 80,
            GpuLoadWarning = 50,
            GpuLoadCritical = 150,
            GpuTempWarning = 80,
            GpuTempCritical = 80,
            RamLoadWarning = 101,
            RamLoadCritical = 80,
            DiskFreeWarningPercent = 5,
            DiskFreeCriticalPercent = 10,
        };

        AppSettings result = SettingsNormalizer.Normalize(loaded, Defaults);

        Assert.Null(result.WindowLeft);
        Assert.Null(result.WindowTop);
        Assert.Equal(1000, result.UpdateInterval);
        Assert.Equal("C:\\", result.MonitorDrive);
        Assert.Equal(50, result.CpuLoadWarning);
        Assert.Equal(80, result.CpuLoadCritical);
        Assert.Equal(60, result.CpuTempWarning);
        Assert.Equal(80, result.CpuTempCritical);
        Assert.Equal(50, result.GpuLoadWarning);
        Assert.Equal(80, result.GpuLoadCritical);
        Assert.Equal(60, result.GpuTempWarning);
        Assert.Equal(80, result.GpuTempCritical);
        Assert.Equal(50, result.RamLoadWarning);
        Assert.Equal(80, result.RamLoadCritical);
        Assert.Equal(10, result.DiskFreeWarningPercent);
        Assert.Equal(5, result.DiskFreeCriticalPercent);
    }

    [Fact]
    public void Normalize_ThrowsForNullDefaults()
    {
        Assert.Throws<ArgumentNullException>(() => SettingsNormalizer.Normalize(new AppSettings(), null!));
    }

    [Fact]
    public void Normalize_PreservesSectionVisibilityAndTaskbarDockFlags()
    {
        var loaded = new AppSettings
        {
            ShowCpu = false,
            ShowGpu = true,
            ShowRam = false,
            ShowDisk = true,
            DockToTaskbar = false,
            TaskbarPlacement = TaskbarPlacement.Left,
        };

        AppSettings result = SettingsNormalizer.Normalize(loaded, Defaults);

        Assert.False(result.ShowCpu);
        Assert.True(result.ShowGpu);
        Assert.False(result.ShowRam);
        Assert.True(result.ShowDisk);
        Assert.False(result.DockToTaskbar);
        Assert.Equal(TaskbarPlacement.Left, result.TaskbarPlacement);
    }

    [Fact]
    public void Normalize_WithUnknownTaskbarPlacement_UsesDefault()
    {
        var loaded = new AppSettings { TaskbarPlacement = (TaskbarPlacement)99 };

        AppSettings result = SettingsNormalizer.Normalize(loaded, Defaults);

        Assert.Equal(TaskbarPlacement.Left, result.TaskbarPlacement);
    }
}
