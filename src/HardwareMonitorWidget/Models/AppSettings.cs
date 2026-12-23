using HardwareMonitorWidget.Options;

namespace HardwareMonitorWidget.Models;

public sealed class AppSettings
{
    public double? WindowLeft { get; set; }

    public double? WindowTop { get; set; }

    public int UpdateInterval { get; set; } = 1000;

    public string MonitorDrive { get; set; } = "C:\\";

    public int CpuLoadWarning { get; set; } = 50;

    public int CpuLoadCritical { get; set; } = 80;

    public int CpuTempWarning { get; set; } = 60;

    public int CpuTempCritical { get; set; } = 80;

    public int GpuLoadWarning { get; set; } = 50;

    public int GpuLoadCritical { get; set; } = 80;

    public int GpuTempWarning { get; set; } = 60;

    public int GpuTempCritical { get; set; } = 80;

    public int RamLoadWarning { get; set; } = 50;

    public int RamLoadCritical { get; set; } = 80;

    public double DiskFreeWarningPercent { get; set; } = 10;

    public double DiskFreeCriticalPercent { get; set; } = 5;

    public bool ShowCpu { get; set; } = true;

    public bool ShowGpu { get; set; } = true;

    public bool ShowRam { get; set; } = true;

    public bool ShowDisk { get; set; } = true;

    public bool DockToTaskbar { get; set; } = true;

    public TaskbarPlacement TaskbarPlacement { get; set; } = TaskbarPlacement.Left;

    public static AppSettings FromOptions(MonitoringOptions options, WindowOptions? windowOptions = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        return new AppSettings
        {
            UpdateInterval = options.UpdateInterval,
            MonitorDrive = options.MonitorDrive,
            CpuLoadWarning = options.CpuLoadWarning,
            CpuLoadCritical = options.CpuLoadCritical,
            CpuTempWarning = options.CpuTempWarning,
            CpuTempCritical = options.CpuTempCritical,
            GpuLoadWarning = options.GpuLoadWarning,
            GpuLoadCritical = options.GpuLoadCritical,
            GpuTempWarning = options.GpuTempWarning,
            GpuTempCritical = options.GpuTempCritical,
            RamLoadWarning = options.RamLoadWarning,
            RamLoadCritical = options.RamLoadCritical,
            DiskFreeWarningPercent = options.DiskFreeWarningPercent,
            DiskFreeCriticalPercent = options.DiskFreeCriticalPercent,
            ShowCpu = options.ShowCpu,
            ShowGpu = options.ShowGpu,
            ShowRam = options.ShowRam,
            ShowDisk = options.ShowDisk,
            DockToTaskbar = windowOptions?.DockToTaskbar ?? true,
            TaskbarPlacement = windowOptions?.TaskbarPlacement ?? TaskbarPlacement.Left,
        };
    }
}
