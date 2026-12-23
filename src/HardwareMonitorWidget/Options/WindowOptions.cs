using HardwareMonitorWidget.Models;

namespace HardwareMonitorWidget.Options;

public sealed class WindowOptions
{
    public const string SectionName = "Window";

    public bool DockToTaskbar { get; set; } = true;

    public double DockMargin { get; set; } = 6;

    public TaskbarPlacement TaskbarPlacement { get; set; } = TaskbarPlacement.Left;
}
