using HardwareMonitorWidget.Models;

namespace HardwareMonitorWidget.Services;

public interface IHardwareMonitorService : IDisposable
{
    HardwareMetrics Read(string driveName);
}
