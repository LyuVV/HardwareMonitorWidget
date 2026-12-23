namespace HardwareMonitorWidget.Options;

public sealed class MonitoringOptions
{
    public const string SectionName = "Monitoring";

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
}
