using System.Windows;
using HardwareMonitorWidget.Domain;

namespace HardwareMonitorWidget.Tests;

public sealed class WindowDockPlacementTests
{
    [Fact]
    public void GetBottomRight_PlacesWindowInsideWorkAreaAboveTaskbar()
    {
        Point location = WindowDockPlacement.GetBottomRight(
            new Rect(0, 0, 1920, 1040),
            new Size(480, 50),
            margin: 6);

        Assert.Equal(1434, location.X);
        Assert.Equal(984, location.Y);
    }

    [Fact]
    public void GetBottomRight_ClampsToWorkAreaWhenWindowDoesNotFit()
    {
        Point location = WindowDockPlacement.GetBottomRight(
            new Rect(100, 50, 300, 200),
            new Size(400, 250),
            margin: 6);

        Assert.Equal(100, location.X);
        Assert.Equal(50, location.Y);
    }
}
