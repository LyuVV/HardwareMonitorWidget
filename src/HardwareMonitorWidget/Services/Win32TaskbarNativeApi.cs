using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using HardwareMonitorWidget.Domain;

namespace HardwareMonitorWidget.Services;

[ExcludeFromCodeCoverage]
public sealed class Win32TaskbarNativeApi : ITaskbarNativeApi
{
    private const int GwlExStyle = -20;
    private const uint SwpNoActivate = 0x0010;
    private static readonly IntPtr HwndTopmost = new(-1);

    public IntPtr FindTaskbarWindow() => FindWindow("Shell_TrayWnd", null);

    public IntPtr FindTrayWindow(IntPtr taskbarWindow) =>
        taskbarWindow == IntPtr.Zero
            ? IntPtr.Zero
            : FindWindowEx(taskbarWindow, IntPtr.Zero, "TrayNotifyWnd", null);

    public bool TryGetWindowRect(IntPtr windowHandle, out PixelRect rect)
    {
        if (GetWindowRect(windowHandle, out Rect nativeRect))
        {
            rect = new PixelRect(
                nativeRect.Left,
                nativeRect.Top,
                nativeRect.Right - nativeRect.Left,
                nativeRect.Bottom - nativeRect.Top);
            return true;
        }

        rect = default;
        return false;
    }

    public uint GetDpiForWindow(IntPtr windowHandle) =>
        windowHandle == IntPtr.Zero ? 96u : GetDpiForWindowNative(windowHandle);

    public long GetWindowExStyle(IntPtr windowHandle) => GetWindowLongPtr(windowHandle, GwlExStyle);

    public long SetWindowExStyle(IntPtr windowHandle, long exStyle) =>
        SetWindowLongPtr(windowHandle, GwlExStyle, exStyle);

    public bool SetTopmostWindowBounds(IntPtr windowHandle, DockBounds bounds) =>
        SetWindowPos(
            windowHandle,
            HwndTopmost,
            bounds.X,
            bounds.Y,
            bounds.Width,
            bounds.Height,
            SwpNoActivate);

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
    private static extern bool GetWindowRect(IntPtr handle, out Rect rect);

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

    [DllImport("user32.dll", EntryPoint = "GetDpiForWindow", SetLastError = true)]
    private static extern uint GetDpiForWindowNative(IntPtr handle);

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }
}
