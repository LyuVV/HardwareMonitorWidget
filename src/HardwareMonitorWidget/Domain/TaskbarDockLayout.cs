using HardwareMonitorWidget.Models;

namespace HardwareMonitorWidget.Domain;

public readonly record struct PixelRect(int Left, int Top, int Width, int Height)
{
    public int Right => Left + Width;

    public int Bottom => Top + Height;
}

public readonly record struct DockBounds(int X, int Y, int Width, int Height);

public static class TaskbarDockLayout
{
    private const double StandardDpi = 96d;

    public static DockBounds Calculate(
        PixelRect taskbar,
        PixelRect? tray,
        double windowWidthDip,
        double windowHeightDip,
        double marginDip,
        uint dpi,
        TaskbarPlacement placement)
    {
        if (!double.IsFinite(windowWidthDip) || windowWidthDip <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(windowWidthDip), "The window width must be a positive finite value.");
        }

        if (!double.IsFinite(windowHeightDip) || windowHeightDip <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(windowHeightDip), "The window height must be a positive finite value.");
        }

        if (!double.IsFinite(marginDip))
        {
            throw new ArgumentOutOfRangeException(nameof(marginDip), "The margin must be finite.");
        }

        double scale = dpi > 0 ? dpi / StandardDpi : 1d;
        int width = Math.Max(1, (int)Math.Round(windowWidthDip * scale));
        int height = Math.Max(1, (int)Math.Round(windowHeightDip * scale));
        int margin = Math.Max(0, (int)Math.Round(marginDip * scale));

        if (taskbar.Width >= taskbar.Height)
        {
            int rightAnchor = tray is { } trayRect ? trayRect.Left : taskbar.Right;
            int x = placement switch
            {
                TaskbarPlacement.Left => taskbar.Left + margin,
                TaskbarPlacement.Center => taskbar.Left + ((taskbar.Width - width) / 2),
                _ => rightAnchor - width - margin,
            };
            x = Math.Clamp(x, taskbar.Left, Math.Max(taskbar.Left, taskbar.Right - width));
            int y = taskbar.Top + Math.Max(0, (taskbar.Height - height) / 2);
            return new DockBounds(x, y, width, height);
        }

        int bottomAnchor = tray is { } verticalTray ? verticalTray.Top : taskbar.Bottom;
        int verticalY = placement switch
        {
            TaskbarPlacement.Left => taskbar.Top + margin,
            TaskbarPlacement.Center => taskbar.Top + ((taskbar.Height - height) / 2),
            _ => bottomAnchor - height - margin,
        };
        verticalY = Math.Clamp(verticalY, taskbar.Top, Math.Max(taskbar.Top, taskbar.Bottom - height));
        int verticalX = taskbar.Left + Math.Max(0, (taskbar.Width - width) / 2);
        return new DockBounds(verticalX, verticalY, width, height);
    }
}
