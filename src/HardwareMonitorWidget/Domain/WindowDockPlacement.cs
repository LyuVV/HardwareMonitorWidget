using System.Windows;

namespace HardwareMonitorWidget.Domain;

public static class WindowDockPlacement
{
    public static Point GetBottomRight(Rect workArea, Size windowSize, double margin)
    {
        double left = Math.Max(workArea.Left, workArea.Right - windowSize.Width - margin);
        double top = Math.Max(workArea.Top, workArea.Bottom - windowSize.Height - margin);
        return new Point(left, top);
    }
}
