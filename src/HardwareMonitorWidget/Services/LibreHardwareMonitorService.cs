using System.Diagnostics.CodeAnalysis;
using HardwareMonitorWidget.Domain;
using HardwareMonitorWidget.Models;
using LibreHardwareMonitor.Hardware;
using Microsoft.Extensions.Logging;

namespace HardwareMonitorWidget.Services;

[ExcludeFromCodeCoverage]
public sealed class LibreHardwareMonitorService : IHardwareMonitorService
{
    private readonly Computer _computer;
    private readonly ILogger<LibreHardwareMonitorService> _logger;
    private readonly object _syncRoot = new();
    private bool _opened;
    private bool _disposed;

    public LibreHardwareMonitorService(ILogger<LibreHardwareMonitorService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _computer = new Computer
        {
            IsCpuEnabled = true,
            IsGpuEnabled = true,
            IsMemoryEnabled = true,
        };

        try
        {
            _computer.Open();
            _opened = true;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Hardware sensor initialization failed; sensor metrics are unavailable.");
        }
    }

    public HardwareMetrics Read(string driveName)
    {
        HardwareMetrics metrics;
        lock (_syncRoot)
        {
            var readings = new List<SensorReading>();
            if (_opened && !_disposed)
            {
                try
                {
                    foreach (IHardware hardware in _computer.Hardware)
                    {
                        CollectReadings(hardware, readings);
                    }
                }
                catch (Exception exception)
                {
                    _logger.LogWarning(exception, "Failed to read hardware sensors.");
                }
            }

            metrics = HardwareMetricsCalculator.Calculate(readings);
        }

        DiskSpaceInfo disk = DiskSpaceReader.Read(driveName);
        return metrics with
        {
            FreeDiskSpaceGb = disk.FreeGb,
            FreeDiskSpacePercent = disk.FreePercent,
            DiskStatus = disk.Status,
        };
    }

    public void Dispose()
    {
        lock (_syncRoot)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (!_opened)
            {
                return;
            }

            try
            {
                _computer.Close();
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Failed to close hardware sensors cleanly.");
            }
        }
    }

    private static void CollectReadings(IHardware hardware, ICollection<SensorReading> readings)
    {
        hardware.Update();
        HardwareCategory category = MapCategory(hardware.HardwareType, hardware.Name);

        foreach (ISensor sensor in hardware.Sensors)
        {
            SensorCategory sensorCategory = MapSensor(sensor.SensorType);
            if (sensorCategory == SensorCategory.Other)
            {
                continue;
            }

            readings.Add(new SensorReading(category, sensorCategory, sensor.Name, sensor.Value));
        }

        foreach (IHardware subHardware in hardware.SubHardware)
        {
            CollectReadings(subHardware, readings);
        }
    }

    private static HardwareCategory MapCategory(HardwareType hardwareType, string hardwareName) => hardwareType switch
    {
        HardwareType.Cpu => HardwareCategory.Cpu,
        HardwareType.Memory when IsVirtualMemory(hardwareName) => HardwareCategory.VirtualMemory,
        HardwareType.Memory => HardwareCategory.Memory,
        HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel => HardwareCategory.Gpu,
        _ => HardwareCategory.Other,
    };

    private static bool IsVirtualMemory(string hardwareName) =>
        hardwareName.Contains("Virtual", StringComparison.OrdinalIgnoreCase) ||
        hardwareName.Contains("Page File", StringComparison.OrdinalIgnoreCase);

    private static SensorCategory MapSensor(SensorType sensorType) => sensorType switch
    {
        SensorType.Load => SensorCategory.Load,
        SensorType.Temperature => SensorCategory.Temperature,
        SensorType.Data => SensorCategory.Data,
        _ => SensorCategory.Other,
    };
}
