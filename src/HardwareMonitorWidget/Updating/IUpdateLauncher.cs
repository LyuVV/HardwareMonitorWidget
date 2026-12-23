using AppUp;

namespace HardwareMonitorWidget.Updating;

public interface IUpdateLauncher
{
    void Launch(DownloadedUpdate update);
}
