using HardwareMonitorWidget.Models;

namespace HardwareMonitorWidget.Domain;

public static class TaskbarWidgetScale
{
    public const double DefaultScale = 1d;

    public const double SmallScale = 2d / 3d;

    public static double Calculate(TaskbarSize taskbarSize) => taskbarSize switch
    {
        TaskbarSize.Default => DefaultScale,
        TaskbarSize.Small => SmallScale,
        _ => throw new ArgumentOutOfRangeException(
            nameof(taskbarSize),
            taskbarSize,
            "Unsupported taskbar size."),
    };
}
