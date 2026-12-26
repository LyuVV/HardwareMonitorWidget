using HardwareMonitorWidget.Domain;
using HardwareMonitorWidget.Models;

namespace HardwareMonitorWidget.Tests;

public sealed class TaskbarWidgetScaleTests
{
    [Fact]
    public void Calculate_DefaultTaskbarSize_ReturnsFullScale()
    {
        Assert.Equal(1d, TaskbarWidgetScale.Calculate(TaskbarSize.Default));
    }

    [Fact]
    public void Calculate_SmallTaskbarSize_ReturnsTwoThirdsScale()
    {
        Assert.Equal(2d / 3d, TaskbarWidgetScale.Calculate(TaskbarSize.Small));
    }

    [Fact]
    public void Calculate_UnknownTaskbarSize_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TaskbarWidgetScale.Calculate((TaskbarSize)99));
    }
}
