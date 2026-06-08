using HardwareMonitorWidget.Models;

using OpenHardwareMonitor.Hardware;

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace HardwareMonitorWidget.Services
{
    /// <summary>
    /// Service for monitoring hardware metrics
    /// </summary>
    public class HardwareMonitorService
    {
        private Computer _computer;
        private readonly SettingsService _settingsService;

        public HardwareMonitorService(SettingsService settingsService)
        {
            _settingsService = settingsService;
            _computer = new Computer
            {
                CPUEnabled = true,
                MainboardEnabled = false,
                RAMEnabled = false,
                GPUEnabled = false,
                HDDEnabled = false
            };
            _computer.Open();
        }

        /// <summary>
        /// Asynchronously get system information
        /// </summary>
        public async Task<SystemInfoModel> GetSystemInfoAsync()
        {
            await Task.Yield();

            double cpuLoad = 0;
            int cpuTemp = 0;

            foreach (var hardware in _computer.Hardware)
            {
                if (hardware.HardwareType == HardwareType.CPU)
                {
                    hardware.Update();

                    // CPU load sensor
                    var loadSensor = hardware.Sensors.FirstOrDefault(s =>
                        s.SensorType == SensorType.Load &&
                        (s.Name == "CPU Total" || s.Name.Contains("Total")));
                    if (loadSensor?.Value.HasValue == true)
                    {
                        cpuLoad = Math.Ceiling(loadSensor.Value.Value);
                    }

                    // CPU temperature sensors
                    var tempSensors = hardware.Sensors.Where(s =>
                        s.SensorType == SensorType.Temperature &&
                        (s.Name.Contains("Core") || s.Name.Contains("CPU") || s.Name == "Temperature"));

                    foreach (var sensor in tempSensors)
                    {
                        if (sensor.Value.HasValue && sensor.Value.Value > cpuTemp)
                        {
                            cpuTemp = (int)sensor.Value.Value;
                        }
                    }
                }
            }

            // Free disk space on monitored drive
            double freeSpaceGb = 0;
            try
            {
                var settings = _settingsService.LoadSettings();
                var driveLetter = $"{settings.MonitorDrive}";

                var dd = DriveInfo.GetDrives();

                if (DriveInfo.GetDrives().Any(d => d.Name == driveLetter))
                {
                    var drive = new DriveInfo(driveLetter);
                    if (drive.IsReady)
                    {
                        freeSpaceGb = Math.Round(drive.TotalFreeSpace / (1024.0 * 1024 * 1024), 1);
                    }
                    else
                    {
                        freeSpaceGb = -1; // Drive not ready
                    }
                }
                else
                {
                    freeSpaceGb = -2; // Drive not found
                }
            }
            catch (Exception ex)
            {
                freeSpaceGb = -3; // Error occurred
                                  // Optional: log the exception
            }

            return new SystemInfoModel
            {
                CpuLoad = cpuLoad,
                CpuTemperature = cpuTemp,
                FreeDiskSpaceGb = freeSpaceGb
            };
        }

        /// <summary>
        /// Debug method to output all detected sensors to console
        /// </summary>
        public void DebugSensors()
        {
            foreach (var hardware in _computer.Hardware)
            {
                hardware.Update();
                Console.WriteLine($"Hardware: {hardware.Name} ({hardware.HardwareType})");
                foreach (var sensor in hardware.Sensors)
                {
                    Console.WriteLine($"  Sensor: {sensor.Name} [{sensor.SensorType}] = {sensor.Value}");
                }
            }
        }
    }
}
