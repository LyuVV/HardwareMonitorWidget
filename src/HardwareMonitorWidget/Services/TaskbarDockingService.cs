using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using HardwareMonitorWidget.Models;
using Microsoft.Extensions.Logging;

namespace HardwareMonitorWidget.Services;

[ExcludeFromCodeCoverage]
public sealed class TaskbarDockingService
{
    private const int GwlExStyle = -20;
    private const int GwlOwner = -8;
    private const uint SwpNoActivate = 0x0010;
    private const long WsExToolWindow = 0x00000080L;
    private const long WsExAppWindow = 0x00040000L;
    private const long WsExTopMost = 0x00000008L;
    private static readonly IntPtr HwndTopmost = new(-1);

    private readonly ILogger<TaskbarDockingService> _logger;
    private IntPtr _windowHandle;
    private long _originalOwner;
    private long _originalExStyle;
    private bool _initialized;
    private bool _isDocked;

    public TaskbarDockingService(ILogger<TaskbarDockingService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public bool IsDocked => _isDocked;

    public void Initialize(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (_initialized)
        {
            return;
        }

        _windowHandle = new WindowInteropHelper(window).Handle;
        if (_windowHandle == IntPtr.Zero)
        {
            return;
        }

        _originalOwner = GetWindowLongPtr(_windowHandle, GwlOwner);
        _originalExStyle = GetWindowLongPtr(_windowHandle, GwlExStyle);
        _initialized = true;
    }

    public bool TryDock(Window window, double marginDip, TaskbarPlacement placement)
    {
        ArgumentNullException.ThrowIfNull(window);
        Initialize(window);
        if (!_initialized)
        {
            return false;
        }

        IntPtr taskbar = FindWindow("Shell_TrayWnd", null);
        if (taskbar == IntPtr.Zero)
        {
            return false;
        }

        if (!TryGetDockBounds(window, taskbar, marginDip, placement, out int x, out int y, out int width, out int height))
        {
            return false;
        }

        // The widget stays a top-level layered WPF window, owned by the taskbar and positioned
        // inside its free area. This keeps WPF rendering and popups intact while looking and
        // behaving like a taskbar-embedded widget.
        _ = SetWindowLongPtr(_windowHandle, GwlOwner, taskbar);
        long exStyle = (_originalExStyle | WsExToolWindow | WsExTopMost) & ~WsExAppWindow;
        _ = SetWindowLongPtr(_windowHandle, GwlExStyle, exStyle);
        _ = SetWindowPos(
            _windowHandle,
            HwndTopmost,
            x,
            y,
            width,
            height,
            SwpNoActivate);
        _isDocked = true;
        return true;
    }

    public void Refresh(Window window, double marginDip, TaskbarPlacement placement)
    {
        if (!window.IsVisible)
        {
            return;
        }

        if (!TryDock(window, marginDip, placement) && _isDocked)
        {
            _logger.LogDebug("The taskbar window is not available for positioning right now.");
        }
    }

    public void Undock(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (!_initialized || !_isDocked)
        {
            return;
        }

        _ = SetWindowLongPtr(_windowHandle, GwlOwner, _originalOwner);
        _ = SetWindowLongPtr(_windowHandle, GwlExStyle, _originalExStyle | WsExToolWindow);
        _isDocked = false;
    }

    private bool TryGetDockBounds(
        Window window,
        IntPtr taskbar,
        double marginDip,
        TaskbarPlacement placement,
        out int x,
        out int y,
        out int width,
        out int height)
    {
        x = y = width = height = 0;
        if (!GetWindowRect(taskbar, out RECT taskbarRect))
        {
            return false;
        }

        IntPtr tray = FindWindowEx(taskbar, IntPtr.Zero, "TrayNotifyWnd", null);
        RECT trayRect = tray != IntPtr.Zero && GetWindowRect(tray, out RECT probe) ? probe : taskbarRect;
        double scale = GetDpiForWindow(_windowHandle) / 96d;
        width = Math.Max(1, (int)Math.Round(window.ActualWidth * scale));
        height = Math.Max(1, (int)Math.Round(window.ActualHeight * scale));
        int margin = (int)Math.Round(marginDip * scale);

        if (taskbarRect.Width >= taskbarRect.Height)
        {
            x = placement switch
            {
                TaskbarPlacement.Left => taskbarRect.Left + margin,
                TaskbarPlacement.Center => taskbarRect.Left + ((taskbarRect.Width - width) / 2),
                _ => trayRect.Left - width - margin,
            };
            x = Math.Clamp(x, taskbarRect.Left, Math.Max(taskbarRect.Left, taskbarRect.Right - width));
            y = taskbarRect.Top + Math.Max(0, (taskbarRect.Height - height) / 2);
        }
        else
        {
            x = taskbarRect.Left + Math.Max(0, (taskbarRect.Width - width) / 2);
            y = placement switch
            {
                TaskbarPlacement.Left => taskbarRect.Top + margin,
                TaskbarPlacement.Center => taskbarRect.Top + ((taskbarRect.Height - height) / 2),
                _ => trayRect.Top - height - margin,
            };
            y = Math.Clamp(y, taskbarRect.Top, Math.Max(taskbarRect.Top, taskbarRect.Bottom - height));
        }

        return true;
    }

    private static long GetWindowLongPtr(IntPtr handle, int index) =>
        IntPtr.Size == 8 ? GetWindowLongPtr64(handle, index).ToInt64() : GetWindowLong32(handle, index);

    private static IntPtr SetWindowLongPtr(IntPtr handle, int index, long value) =>
        IntPtr.Size == 8
            ? SetWindowLongPtr64(handle, index, new IntPtr(value))
            : new IntPtr(SetWindowLong32(handle, index, unchecked((int)value)));

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindWindow(string? className, string? windowName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr childAfter, string? className, string? windowName);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetWindowRect(IntPtr handle, out RECT rect);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(
        IntPtr handle,
        IntPtr insertAfter,
        int x,
        int y,
        int width,
        int height,
        uint flags);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr64(IntPtr handle, int index, IntPtr value);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
    private static extern int SetWindowLong32(IntPtr handle, int index, int value);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr64(IntPtr handle, int index);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)]
    private static extern int GetWindowLong32(IntPtr handle, int index);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr handle);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public readonly int Width => Right - Left;

        public readonly int Height => Bottom - Top;
    }
}
