using System.Diagnostics;

namespace HardwareMonitorWidget.Updating;

public interface IUpdateHelperProcess : IDisposable
{
    int Id { get; }
}

public interface IUpdateHelperProcessStarter
{
    IUpdateHelperProcess Start(ProcessStartInfo startInfo);
}
