using HardwareMonitorWidget.Domain;
using HardwareMonitorWidget.Models;
using Microsoft.Extensions.Logging;

namespace HardwareMonitorWidget.Services;

public sealed class TaskbarDockingService
{
    private const long WsExToolWindow = 0x00000080L;
    private const long WsExAppWindow = 0x00040000L;
    private const long WsExTopMost = 0x00000008L;

    private readonly ITaskbarNativeApi _native;
    private readonly ILogger<TaskbarDockingService> _logger;
    private IntPtr _windowHandle;
    private long _originalExStyle;
    private bool _initialized;
    private bool _isDocked;
    private bool _taskbarUnavailableLogged;

    public TaskbarDockingService(ITaskbarNativeApi native, ILogger<TaskbarDockingService> logger)
    {
        _native = native ?? throw new ArgumentNullException(nameof(native));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public bool IsDocked => _isDocked;

    public TaskbarSize GetTaskbarSize() => _native.GetTaskbarSize();

    public TaskbarOrientation GetTaskbarOrientation()
    {
        IntPtr taskbar = _native.FindTaskbarWindow();
        if (taskbar == IntPtr.Zero || !_native.TryGetWindowRect(taskbar, out PixelRect rect))
        {
            return TaskbarOrientation.Horizontal;
        }

        return TaskbarDockLayout.GetOrientation(rect);
    }

    public bool Initialize(IntPtr windowHandle)
    {
        if (_initialized)
        {
            return true;
        }

        if (windowHandle == IntPtr.Zero)
        {
            return false;
        }

        _windowHandle = windowHandle;
        _originalExStyle = _native.GetWindowExStyle(windowHandle);
        _initialized = true;
        return true;
    }

    public bool TryDock(double windowWidthDip, double windowHeightDip, double marginDip)
    {
        if (!_initialized)
        {
            return false;
        }

        IntPtr taskbar = _native.FindTaskbarWindow();
        if (taskbar == IntPtr.Zero)
        {
            return false;
        }

        if (!_native.TryGetWindowRect(taskbar, out PixelRect taskbarRect))
        {
            return false;
        }

        IntPtr tray = _native.FindTrayWindow(taskbar);
        PixelRect? trayRect = tray != IntPtr.Zero && _native.TryGetWindowRect(tray, out PixelRect probe)
            ? probe
            : null;
        uint dpi = _native.GetDpiForWindow(_windowHandle);
        DockBounds bounds = TaskbarDockLayout.Calculate(
            taskbarRect,
            trayRect,
            windowWidthDip,
            windowHeightDip,
            marginDip,
            dpi,
            _native.GetTaskbarIconAlignment());

        // Keep the widget a top-level topmost tool window instead of making it an owned window
        // of Shell_TrayWnd. An owned window is destroyed together with its owner when Explorer
        // restarts; a top-level window survives and is repositioned onto the new taskbar.
        long exStyle = (_originalExStyle | WsExToolWindow | WsExTopMost) & ~WsExAppWindow;
        _ = _native.SetWindowExStyle(_windowHandle, exStyle);
        if (!_native.SetTopmostWindowBounds(_windowHandle, bounds))
        {
            return false;
        }

        _isDocked = true;
        _taskbarUnavailableLogged = false;
        return true;
    }

    public void Refresh(
        bool isVisible,
        double windowWidthDip,
        double windowHeightDip,
        double marginDip)
    {
        if (!isVisible)
        {
            return;
        }

        if (!TryDock(windowWidthDip, windowHeightDip, marginDip) && _isDocked && !_taskbarUnavailableLogged)
        {
            _logger.LogDebug("The taskbar window is not available for positioning right now.");
            _taskbarUnavailableLogged = true;
        }
    }

    public void Undock()
    {
        if (!_initialized || !_isDocked)
        {
            return;
        }

        _ = _native.SetWindowExStyle(_windowHandle, _originalExStyle);
        _isDocked = false;
    }
}
