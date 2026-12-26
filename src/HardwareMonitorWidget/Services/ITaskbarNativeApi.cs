using HardwareMonitorWidget.Domain;
using HardwareMonitorWidget.Models;

namespace HardwareMonitorWidget.Services;

public interface ITaskbarNativeApi
{
    IntPtr FindTaskbarWindow();

    IntPtr FindTrayWindow(IntPtr taskbarWindow);

    TaskbarIconAlignment GetTaskbarIconAlignment();

    TaskbarSize GetTaskbarSize();

    bool TryGetWindowRect(IntPtr windowHandle, out PixelRect rect);

    uint GetDpiForWindow(IntPtr windowHandle);

    long GetWindowExStyle(IntPtr windowHandle);

    long SetWindowExStyle(IntPtr windowHandle, long exStyle);

    bool SetTopmostWindowBounds(IntPtr windowHandle, DockBounds bounds);
}
