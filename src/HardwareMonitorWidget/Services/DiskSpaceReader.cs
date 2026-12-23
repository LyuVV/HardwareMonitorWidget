using HardwareMonitorWidget.Models;

namespace HardwareMonitorWidget.Services;

public static class DiskSpaceReader
{
    private const double BytesPerGigabyte = 1024d * 1024d * 1024d;

    public static DiskSpaceInfo Read(string? driveName)
    {
        if (string.IsNullOrWhiteSpace(driveName))
        {
            return DiskSpaceInfo.Unavailable(DiskStatus.NotFound);
        }

        string normalized = NormalizeDriveName(driveName);

        try
        {
            DriveInfo? drive = DriveInfo.GetDrives()
                .FirstOrDefault(candidate => candidate.Name.Equals(normalized, StringComparison.OrdinalIgnoreCase));

            if (drive is null)
            {
                return DiskSpaceInfo.Unavailable(DiskStatus.NotFound);
            }

            if (!drive.IsReady)
            {
                return DiskSpaceInfo.Unavailable(DiskStatus.NotReady);
            }

            long totalBytes = drive.TotalSize;
            if (totalBytes <= 0)
            {
                return DiskSpaceInfo.Unavailable(DiskStatus.Unavailable);
            }

            long freeBytes = drive.TotalFreeSpace;
            double freeGb = Math.Round(freeBytes / BytesPerGigabyte, 1);
            double freePercent = Math.Round((double)freeBytes / totalBytes * 100, 1);
            return new DiskSpaceInfo(freeGb, freePercent, DiskStatus.Ok);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return DiskSpaceInfo.Unavailable(DiskStatus.Unavailable);
        }
    }

    private static string NormalizeDriveName(string driveName)
    {
        string trimmed = driveName.Trim();
        if (trimmed.Length == 2 && trimmed[1] == ':')
        {
            return trimmed + "\\";
        }

        return trimmed;
    }
}
