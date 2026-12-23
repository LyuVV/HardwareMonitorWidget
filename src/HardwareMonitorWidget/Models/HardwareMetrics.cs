namespace HardwareMonitorWidget.Models;

public sealed record HardwareMetrics
{
    public double CpuLoadPercent { get; init; }

    public double? CpuTemperatureCelsius { get; init; }

    public double GpuLoadPercent { get; init; }

    public double? GpuTemperatureCelsius { get; init; }

    public double? MemoryUsedPercent { get; init; }

    public double? MemoryUsedGb { get; init; }

    public double? MemoryTotalGb { get; init; }

    public double FreeDiskSpaceGb { get; init; }

    public double FreeDiskSpacePercent { get; init; }

    public DiskStatus DiskStatus { get; init; } = DiskStatus.Ok;
}
