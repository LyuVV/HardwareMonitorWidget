using HardwareMonitorWidget.Domain;
using HardwareMonitorWidget.Models;
using HardwareMonitorWidget.Services;
using Microsoft.Extensions.Logging;

namespace HardwareMonitorWidget.Tests;

public sealed class TaskbarDockingServiceTests
{
    private const long OriginalExStyle = 0x00040000L;

    [Fact]
    public void Constructor_RejectsNullDependencies()
    {
        var native = new FakeTaskbarNativeApi();
        var logger = new RecordingLogger<TaskbarDockingService>();

        Assert.Throws<ArgumentNullException>(() => new TaskbarDockingService(null!, logger));
        Assert.Throws<ArgumentNullException>(() => new TaskbarDockingService(native, null!));
    }

    [Theory]
    [InlineData(TaskbarSize.Default)]
    [InlineData(TaskbarSize.Small)]
    public void GetTaskbarSize_ReturnsNativeTaskbarSize(TaskbarSize taskbarSize)
    {
        var native = new FakeTaskbarNativeApi { TaskbarSize = taskbarSize };
        var service = CreateService(native);

        Assert.Equal(taskbarSize, service.GetTaskbarSize());
        Assert.Equal(1, native.GetTaskbarSizeCalls);
    }

    [Theory]
    [InlineData(1920, 40, TaskbarOrientation.Horizontal)]
    [InlineData(48, 1080, TaskbarOrientation.Vertical)]
    public void GetTaskbarOrientation_UsesTaskbarRect(int width, int height, TaskbarOrientation expected)
    {
        var native = new FakeTaskbarNativeApi
        {
            TaskbarRect = new PixelRect(0, 0, width, height),
        };
        var service = CreateService(native);

        Assert.Equal(expected, service.GetTaskbarOrientation());
    }

    [Fact]
    public void GetTaskbarOrientation_WhenTaskbarIsUnavailable_DefaultsToHorizontal()
    {
        var native = new FakeTaskbarNativeApi { TaskbarWindow = IntPtr.Zero };
        var service = CreateService(native);
        Assert.Equal(TaskbarOrientation.Horizontal, service.GetTaskbarOrientation());

        native.TaskbarWindow = new IntPtr(100);
        native.RectLookupSucceeds = false;
        Assert.Equal(TaskbarOrientation.Horizontal, service.GetTaskbarOrientation());
    }

    [Fact]
    public void Initialize_WithZeroHandle_FailsUntilRealHandleIsSupplied()
    {
        var native = new FakeTaskbarNativeApi { ExStyle = OriginalExStyle };
        var service = CreateService(native);

        Assert.False(service.Initialize(IntPtr.Zero));
        Assert.False(service.TryDock(200, 40, 6));
        Assert.True(service.Initialize(new IntPtr(42)));
        Assert.True(service.Initialize(new IntPtr(42)));
        Assert.Equal(1, native.GetExStyleCalls);
    }

    [Fact]
    public void TryDock_BeforeInitialize_ReturnsFalse()
    {
        var service = CreateService(new FakeTaskbarNativeApi());

        Assert.False(service.TryDock(200, 40, 6));
        Assert.False(service.IsDocked);
    }

    [Fact]
    public void TryDock_WhenTaskbarIsMissingOrRectFails_ReturnsFalse()
    {
        var native = new FakeTaskbarNativeApi { TaskbarWindow = IntPtr.Zero };
        var service = CreateService(native);
        service.Initialize(new IntPtr(42));

        Assert.False(service.TryDock(200, 40, 6));
        Assert.False(service.IsDocked);

        native.TaskbarWindow = new IntPtr(100);
        native.RectLookupSucceeds = false;

        Assert.False(service.TryDock(200, 40, 6));
        Assert.False(service.IsDocked);
        Assert.Empty(native.AssignedExStyles);
    }

    [Fact]
    public void TryDock_WithCenteredIcons_DocksWindowOnTaskbarLeftAsTopmostToolWindow()
    {
        var native = new FakeTaskbarNativeApi { IconAlignment = TaskbarIconAlignment.Center };
        var service = CreateService(native);
        service.Initialize(new IntPtr(42));

        bool docked = service.TryDock(200, 40, 6);

        Assert.True(docked);
        Assert.True(service.IsDocked);
        Assert.Equal(0x00000088L, native.AssignedExStyles[0]);
        Assert.Equal(new[] { new DockBounds(6, 1040, 200, 40) }, native.AssignedBounds);
        Assert.Equal(1, native.GetIconAlignmentCalls);
    }

    [Fact]
    public void TryDock_WithLeftIcons_DocksWindowBeforeTray()
    {
        var native = new FakeTaskbarNativeApi { IconAlignment = TaskbarIconAlignment.Left };
        var service = CreateService(native);
        service.Initialize(new IntPtr(42));

        bool docked = service.TryDock(200, 40, 6);

        Assert.True(docked);
        Assert.Equal(new[] { new DockBounds(1494, 1040, 200, 40) }, native.AssignedBounds);
        Assert.Equal(1, native.GetIconAlignmentCalls);
    }

    [Fact]
    public void TryDock_WhenTrayRectFails_FallsBackToTaskbarEdge()
    {
        var native = new FakeTaskbarNativeApi
        {
            IconAlignment = TaskbarIconAlignment.Left,
            FailingRectWindow = new IntPtr(200),
        };
        var service = CreateService(native);
        service.Initialize(new IntPtr(42));

        bool docked = service.TryDock(200, 40, 6);

        Assert.True(docked);
        Assert.Equal(new[] { new DockBounds(1714, 1040, 200, 40) }, native.AssignedBounds);
    }

    [Fact]
    public void TryDock_WhenSetWindowPosFails_DoesNotReportDocked()
    {
        var native = new FakeTaskbarNativeApi { SetBoundsSucceeds = false };
        var service = CreateService(native);
        service.Initialize(new IntPtr(42));

        bool docked = service.TryDock(200, 40, 6);

        Assert.False(docked);
        Assert.False(service.IsDocked);
        Assert.Empty(native.AssignedBounds);
    }

    [Fact]
    public void Undock_RestoresOriginalExtendedStyleOnlyWhenDocked()
    {
        var native = new FakeTaskbarNativeApi { ExStyle = OriginalExStyle };
        var service = CreateService(native);
        service.Undock();
        service.Initialize(new IntPtr(42));
        service.Undock();
        Assert.Empty(native.AssignedExStyles);

        Assert.True(service.TryDock(200, 40, 6));
        service.Undock();

        Assert.False(service.IsDocked);
        Assert.Equal(OriginalExStyle, native.AssignedExStyles[^1]);

        int assignments = native.AssignedExStyles.Count;
        service.Undock();
        Assert.Equal(assignments, native.AssignedExStyles.Count);
    }

    [Fact]
    public void Refresh_WhenHidden_DoesNothing()
    {
        var native = new FakeTaskbarNativeApi();
        var service = CreateService(native);
        service.Initialize(new IntPtr(42));

        service.Refresh(
            isVisible: false,
            windowWidthDip: 200,
            windowHeightDip: 40,
            marginDip: 6);

        Assert.False(service.IsDocked);
        Assert.Empty(native.AssignedBounds);
    }

    [Fact]
    public void Refresh_WhenTaskbarDisappearsAndReappears_RecoversUsingNewHandle()
    {
        var native = new FakeTaskbarNativeApi { IconAlignment = TaskbarIconAlignment.Center };
        var logger = new RecordingLogger<TaskbarDockingService>();
        var service = new TaskbarDockingService(native, logger);
        service.Initialize(new IntPtr(42));
        Assert.True(service.TryDock(200, 40, 6));

        native.TaskbarWindow = IntPtr.Zero;
        service.Refresh(true, 200, 40, 6);
        service.Refresh(true, 200, 40, 6);

        Assert.True(service.IsDocked);
        Assert.Single(native.AssignedBounds);
        Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Debug, logger.Entries[0].Level);

        native.TaskbarWindow = new IntPtr(300);
        native.TrayWindow = new IntPtr(400);
        native.TaskbarRect = new PixelRect(0, 1000, 1920, 40);
        native.TrayRect = new PixelRect(1700, 1000, 220, 40);
        native.IconAlignment = TaskbarIconAlignment.Left;
        service.Refresh(true, 200, 40, 6);

        Assert.True(service.IsDocked);
        Assert.Equal(2, native.AssignedBounds.Count);
        Assert.Equal(new DockBounds(1494, 1000, 200, 40), native.AssignedBounds[1]);
        Assert.Equal(2, native.GetIconAlignmentCalls);
    }

    [Fact]
    public void Refresh_WhenIconAlignmentChanges_RepositionsWindow()
    {
        var native = new FakeTaskbarNativeApi { IconAlignment = TaskbarIconAlignment.Left };
        var service = CreateService(native);
        service.Initialize(new IntPtr(42));
        Assert.True(service.TryDock(200, 40, 6));
        Assert.Equal(new DockBounds(1494, 1040, 200, 40), native.AssignedBounds[0]);

        native.IconAlignment = TaskbarIconAlignment.Center;
        service.Refresh(true, 200, 40, 6);

        Assert.Equal(2, native.AssignedBounds.Count);
        Assert.Equal(new DockBounds(6, 1040, 200, 40), native.AssignedBounds[1]);
        Assert.Equal(2, native.GetIconAlignmentCalls);
    }

    [Fact]
    public void Refresh_WhenNeverDockedAndTaskbarIsUnavailable_DoesNotLog()
    {
        var native = new FakeTaskbarNativeApi { TaskbarWindow = IntPtr.Zero };
        var logger = new RecordingLogger<TaskbarDockingService>();
        var service = new TaskbarDockingService(native, logger);
        service.Initialize(new IntPtr(42));

        service.Refresh(true, 200, 40, 6);

        Assert.False(service.IsDocked);
        Assert.Empty(logger.Entries);
    }

    private static TaskbarDockingService CreateService(FakeTaskbarNativeApi native) =>
        new(native, new RecordingLogger<TaskbarDockingService>());
}
