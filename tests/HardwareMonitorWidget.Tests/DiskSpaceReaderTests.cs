using HardwareMonitorWidget.Models;
using HardwareMonitorWidget.Services;

namespace HardwareMonitorWidget.Tests;

public sealed class DiskSpaceReaderTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("?:\\")]
    public void Read_WithMissingOrUnknownDrive_ReturnsNotFound(string? drive)
    {
        DiskSpaceInfo info = DiskSpaceReader.Read(drive);

        Assert.Equal(DiskStatus.NotFound, info.Status);
        Assert.Equal(0, info.FreeGb);
        Assert.Equal(0, info.FreePercent);
    }

    [Fact]
    public void Read_WithSystemDrive_ReturnsConsistentFreeSpace()
    {
        string? root = Path.GetPathRoot(Environment.SystemDirectory);
        Assert.False(string.IsNullOrWhiteSpace(root));

        DiskSpaceInfo info = DiskSpaceReader.Read(root);

        Assert.Equal(DiskStatus.Ok, info.Status);
        Assert.True(info.FreeGb >= 0);
        Assert.InRange(info.FreePercent, 0, 100);
    }

    [Fact]
    public void Read_AcceptsDriveWithoutTrailingSeparator()
    {
        string? root = Path.GetPathRoot(Environment.SystemDirectory);
        Assert.NotNull(root);
        string driveWithoutSeparator = root!.TrimEnd('\\');

        DiskSpaceInfo info = DiskSpaceReader.Read(driveWithoutSeparator);

        Assert.Equal(DiskStatus.Ok, info.Status);
    }
}
