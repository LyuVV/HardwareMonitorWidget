using HardwareMonitorWidget.Models;

namespace HardwareMonitorWidget.Domain;

public static class SettingsNormalizer
{
    public static AppSettings Normalize(AppSettings? loaded, AppSettings defaults)
    {
        ArgumentNullException.ThrowIfNull(defaults);

        if (loaded is null)
        {
            return defaults;
        }

        (double cpuLoadWarning, double cpuLoadCritical) = NormalizeAscending(
            loaded.CpuLoadWarning, loaded.CpuLoadCritical, defaults.CpuLoadWarning, defaults.CpuLoadCritical);
        (double cpuTempWarning, double cpuTempCritical) = NormalizeAscending(
            loaded.CpuTempWarning, loaded.CpuTempCritical, defaults.CpuTempWarning, defaults.CpuTempCritical);
        (double gpuLoadWarning, double gpuLoadCritical) = NormalizeAscending(
            loaded.GpuLoadWarning, loaded.GpuLoadCritical, defaults.GpuLoadWarning, defaults.GpuLoadCritical);
        (double gpuTempWarning, double gpuTempCritical) = NormalizeAscending(
            loaded.GpuTempWarning, loaded.GpuTempCritical, defaults.GpuTempWarning, defaults.GpuTempCritical);
        (double ramLoadWarning, double ramLoadCritical) = NormalizeAscending(
            loaded.RamLoadWarning, loaded.RamLoadCritical, defaults.RamLoadWarning, defaults.RamLoadCritical);
        (double diskWarning, double diskCritical) = NormalizeDescending(
            loaded.DiskFreeWarningPercent, loaded.DiskFreeCriticalPercent,
            defaults.DiskFreeWarningPercent, defaults.DiskFreeCriticalPercent);

        return new AppSettings
        {
            WindowLeft = loaded.WindowLeft is { } left && double.IsFinite(left) ? left : null,
            WindowTop = loaded.WindowTop is { } top && double.IsFinite(top) ? top : null,
            UpdateInterval = loaded.UpdateInterval > 0 ? loaded.UpdateInterval : defaults.UpdateInterval,
            MonitorDrive = string.IsNullOrWhiteSpace(loaded.MonitorDrive) ? defaults.MonitorDrive : loaded.MonitorDrive,
            CpuLoadWarning = (int)cpuLoadWarning,
            CpuLoadCritical = (int)cpuLoadCritical,
            CpuTempWarning = (int)cpuTempWarning,
            CpuTempCritical = (int)cpuTempCritical,
            GpuLoadWarning = (int)gpuLoadWarning,
            GpuLoadCritical = (int)gpuLoadCritical,
            GpuTempWarning = (int)gpuTempWarning,
            GpuTempCritical = (int)gpuTempCritical,
            RamLoadWarning = (int)ramLoadWarning,
            RamLoadCritical = (int)ramLoadCritical,
            DiskFreeWarningPercent = diskWarning,
            DiskFreeCriticalPercent = diskCritical,
            ShowCpu = loaded.ShowCpu,
            ShowGpu = loaded.ShowGpu,
            ShowRam = loaded.ShowRam,
            ShowDisk = loaded.ShowDisk,
            DockToTaskbar = loaded.DockToTaskbar,
            TaskbarPlacement = Enum.IsDefined(loaded.TaskbarPlacement)
                ? loaded.TaskbarPlacement
                : defaults.TaskbarPlacement,
        };
    }

    private static (double Warning, double Critical) NormalizeAscending(
        double warning,
        double critical,
        double defaultWarning,
        double defaultCritical)
    {
        bool valid = IsPercent(warning) && IsPercent(critical) && warning < critical;
        return valid ? (warning, critical) : (defaultWarning, defaultCritical);
    }

    private static (double Warning, double Critical) NormalizeDescending(
        double warning,
        double critical,
        double defaultWarning,
        double defaultCritical)
    {
        bool valid = IsPercent(warning) && IsPercent(critical) && warning > critical;
        return valid ? (warning, critical) : (defaultWarning, defaultCritical);
    }

    private static bool IsPercent(double value) => double.IsFinite(value) && value >= 0 && value <= 100;
}
