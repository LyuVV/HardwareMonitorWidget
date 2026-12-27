using HardwareMonitorWidget.Domain;
using HardwareMonitorWidget.Models;

namespace HardwareMonitorWidget.Tests;

public sealed class TaskbarDockLayoutTests
{
    private static readonly PixelRect HorizontalTaskbar = new(0, 1040, 1920, 40);
    private static readonly PixelRect HorizontalTray = new(1700, 1040, 220, 40);
    private static readonly PixelRect VerticalTaskbar = new(0, 0, 48, 1080);
    private static readonly PixelRect VerticalTray = new(0, 900, 48, 180);

    [Theory]
    [InlineData(1920, 48, TaskbarOrientation.Horizontal)]
    [InlineData(48, 1080, TaskbarOrientation.Vertical)]
    [InlineData(48, 48, TaskbarOrientation.Horizontal)]
    public void GetOrientation_ClassifiesTaskbarByAspectRatio(
        int width,
        int height,
        TaskbarOrientation expected)
    {
        Assert.Equal(expected, TaskbarDockLayout.GetOrientation(new PixelRect(0, 0, width, height)));
    }

    [Theory]
    [InlineData(TaskbarIconAlignment.Left, 1494)]
    [InlineData(TaskbarIconAlignment.Center, 6)]
    public void Calculate_HorizontalTaskbar_DocksOppositeIconAlignment(TaskbarIconAlignment iconAlignment, int expectedX)
    {
        DockBounds bounds = TaskbarDockLayout.Calculate(
            HorizontalTaskbar,
            HorizontalTray,
            windowWidthDip: 200,
            windowHeightDip: 40,
            marginDip: 6,
            dpi: 96,
            iconAlignment);

        Assert.Equal(new DockBounds(expectedX, 1040, 200, 40), bounds);
    }

    [Fact]
    public void Calculate_HorizontalTaskbarWithoutTray_FallsBackToTaskbarRightEdge()
    {
        DockBounds bounds = TaskbarDockLayout.Calculate(
            HorizontalTaskbar,
            tray: null,
            windowWidthDip: 200,
            windowHeightDip: 40,
            marginDip: 6,
            dpi: 96,
            iconAlignment: TaskbarIconAlignment.Left);

        Assert.Equal(new DockBounds(1714, 1040, 200, 40), bounds);
    }

    [Fact]
    public void Calculate_HorizontalTaskbar_TreatsZeroDpiAsStandardScale()
    {
        DockBounds bounds = TaskbarDockLayout.Calculate(
            HorizontalTaskbar,
            HorizontalTray,
            windowWidthDip: 200,
            windowHeightDip: 40,
            marginDip: 6,
            dpi: 0,
            iconAlignment: TaskbarIconAlignment.Left);

        Assert.Equal(new DockBounds(1494, 1040, 200, 40), bounds);
    }

    [Theory]
    [InlineData(TaskbarIconAlignment.Left, 694)]
    [InlineData(TaskbarIconAlignment.Center, 6)]
    public void Calculate_VerticalTaskbar_DocksOppositeIconAlignment(TaskbarIconAlignment iconAlignment, int expectedY)
    {
        DockBounds bounds = TaskbarDockLayout.Calculate(
            VerticalTaskbar,
            VerticalTray,
            windowWidthDip: 40,
            windowHeightDip: 200,
            marginDip: 6,
            dpi: 96,
            iconAlignment);

        Assert.Equal(new DockBounds(4, expectedY, 40, 200), bounds);
    }

    [Fact]
    public void Calculate_VerticalTaskbarWithoutTray_FallsBackToTaskbarBottomEdge()
    {
        DockBounds bounds = TaskbarDockLayout.Calculate(
            VerticalTaskbar,
            tray: null,
            windowWidthDip: 40,
            windowHeightDip: 200,
            marginDip: 6,
            dpi: 96,
            iconAlignment: TaskbarIconAlignment.Left);

        Assert.Equal(new DockBounds(4, 874, 40, 200), bounds);
    }

    [Fact]
    public void Calculate_HorizontalTaskbar_ClampsWindowThatIsWiderThanTaskbar()
    {
        var smallTaskbar = new PixelRect(10, 20, 100, 40);

        DockBounds left = TaskbarDockLayout.Calculate(
            smallTaskbar,
            tray: null,
            windowWidthDip: 200,
            windowHeightDip: 30,
            marginDip: 6,
            dpi: 96,
            iconAlignment: TaskbarIconAlignment.Center);
        DockBounds right = TaskbarDockLayout.Calculate(
            smallTaskbar,
            tray: null,
            windowWidthDip: 200,
            windowHeightDip: 30,
            marginDip: 6,
            dpi: 96,
            iconAlignment: TaskbarIconAlignment.Left);

        Assert.Equal(10, left.X);
        Assert.Equal(10, right.X);
        Assert.Equal(200, left.Width);
    }

    [Fact]
    public void Calculate_VerticalTaskbar_ClampsWindowThatIsTallerThanTaskbar()
    {
        var shortTaskbar = new PixelRect(0, 10, 48, 100);

        DockBounds bounds = TaskbarDockLayout.Calculate(
            shortTaskbar,
            tray: null,
            windowWidthDip: 40,
            windowHeightDip: 200,
            marginDip: 6,
            dpi: 96,
            iconAlignment: TaskbarIconAlignment.Left);

        Assert.Equal(10, bounds.Y);
        Assert.Equal(200, bounds.Height);
    }

    [Fact]
    public void Calculate_NegativeMonitorCoordinates_ArePreserved()
    {
        var taskbar = new PixelRect(-1920, 1040, 1920, 40);
        var tray = new PixelRect(-220, 1040, 220, 40);

        DockBounds bounds = TaskbarDockLayout.Calculate(
            taskbar,
            tray,
            windowWidthDip: 200,
            windowHeightDip: 40,
            marginDip: 6,
            dpi: 96,
            iconAlignment: TaskbarIconAlignment.Left);

        Assert.Equal(new DockBounds(-426, 1040, 200, 40), bounds);
    }

    [Fact]
    public void Calculate_HighDpi_ScalesWindowSizeAndMargin()
    {
        DockBounds bounds = TaskbarDockLayout.Calculate(
            new PixelRect(0, 0, 2560, 80),
            tray: null,
            windowWidthDip: 200,
            windowHeightDip: 40,
            marginDip: 6,
            dpi: 144,
            iconAlignment: TaskbarIconAlignment.Center);

        Assert.Equal(new DockBounds(9, 10, 300, 60), bounds);
    }

    [Fact]
    public void Calculate_LeftIconsHighDpi_UsesScaledWindowSize()
    {
        DockBounds bounds = TaskbarDockLayout.Calculate(
            new PixelRect(0, 0, 2100, 90),
            tray: null,
            windowWidthDip: 200,
            windowHeightDip: 40,
            marginDip: 6,
            dpi: 144,
            iconAlignment: TaskbarIconAlignment.Left);

        Assert.Equal(new DockBounds(1791, 15, 300, 60), bounds);
    }

    [Fact]
    public void Calculate_AutoHideThinTaskbar_StaysAnchoredToTaskbarEdge()
    {
        DockBounds bounds = TaskbarDockLayout.Calculate(
            new PixelRect(0, 1078, 1920, 2),
            tray: null,
            windowWidthDip: 200,
            windowHeightDip: 40,
            marginDip: 6,
            dpi: 96,
            iconAlignment: TaskbarIconAlignment.Center);

        Assert.Equal(new DockBounds(6, 1078, 200, 40), bounds);
    }

    [Fact]
    public void Calculate_NegativeMargin_IsClampedToZero()
    {
        DockBounds bounds = TaskbarDockLayout.Calculate(
            HorizontalTaskbar,
            HorizontalTray,
            windowWidthDip: 200,
            windowHeightDip: 40,
            marginDip: -10,
            dpi: 96,
            iconAlignment: TaskbarIconAlignment.Center);

        Assert.Equal(new DockBounds(0, 1040, 200, 40), bounds);
    }

    [Fact]
    public void Calculate_WithFractionalDimensions_RoundsToNearestPixel()
    {
        DockBounds bounds = TaskbarDockLayout.Calculate(
            new PixelRect(0, 0, 1920, 48),
            tray: null,
            windowWidthDip: 200.4,
            windowHeightDip: 39.6,
            marginDip: 6.4,
            dpi: 96,
            iconAlignment: TaskbarIconAlignment.Center);

        Assert.Equal(new DockBounds(6, 4, 200, 40), bounds);
    }

    [Theory]
    [InlineData(0, 40)]
    [InlineData(-10, 40)]
    [InlineData(double.NaN, 40)]
    [InlineData(double.PositiveInfinity, 40)]
    [InlineData(200, 0)]
    [InlineData(200, -10)]
    [InlineData(200, double.NaN)]
    [InlineData(200, double.PositiveInfinity)]
    public void Calculate_WithInvalidWindowSize_Throws(double width, double height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TaskbarDockLayout.Calculate(
                HorizontalTaskbar,
                HorizontalTray,
                width,
                height,
                marginDip: 6,
                dpi: 96,
                iconAlignment: TaskbarIconAlignment.Left));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Calculate_WithNonFiniteMargin_Throws(double margin)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TaskbarDockLayout.Calculate(
                HorizontalTaskbar,
                HorizontalTray,
                windowWidthDip: 200,
                windowHeightDip: 40,
                marginDip: margin,
                dpi: 96,
                iconAlignment: TaskbarIconAlignment.Left));
    }
}
