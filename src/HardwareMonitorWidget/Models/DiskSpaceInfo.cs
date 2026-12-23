namespace HardwareMonitorWidget.Models;

public readonly record struct DiskSpaceInfo(double FreeGb, double FreePercent, DiskStatus Status)
{
    public static DiskSpaceInfo Unavailable(DiskStatus status) => new(0, 0, status);
}
