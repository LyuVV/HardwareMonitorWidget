# HardwareMonitorWidget

A lightweight, always-on-top Windows desktop widget for monitoring real-time hardware statistics — CPU/GPU load, temperature, and disk space.

![Screenshot](screenshot.png)

## Features

- **Real-time monitoring**: CPU load (%), CPU temperature (°C), GPU load (%), GPU temperature (°C), free disk space (GB / %)
- **Draggable, borderless window**: click and drag anywhere to reposition
- **Always on top**: stays above all other windows
- **System tray integration**: close minimizes to tray; use the tray icon to restore or exit
- **Configurable thresholds**: set warning (orange) and critical (red) levels for each metric
- **Persistent settings**: window position, update interval, monitored drive, and thresholds are saved to `appsettings.json`

## Requirements

- **Windows** (uses Win32 P/Invoke and OpenHardwareMonitor)
- **.NET Framework 4.8** (Developer Pack / SDK)
- **Visual Studio 2022** (or later) with the **.NET desktop development** workload

## Getting Started

1. Open `HardwareMonitorWidget.slnx` in Visual Studio.
2. NuGet packages restore automatically on first build. If needed, right-click the solution → **Restore NuGet Packages**.
3. Build: **Build** → **Build Solution** (or `msbuild` from the command line).
4. Launch `HardwareMonitorWidget.exe` from `bin\Debug` or `bin\Release`.

## Usage

- The widget appears as a small semi-transparent bar at the last-saved position.
- Click the gear icon to open the settings panel — adjust the update interval, choose a drive to monitor, and set warning/critical thresholds.
- Closing the window hides it to the system tray. Right-click the tray icon to show the window or exit the application.

## Technologies

- **C# / WPF** (.NET Framework 4.8)
- **MVVM** architecture
- **OpenHardwareMonitor** — hardware sensor library
- **Newtonsoft.Json** — settings serialization

## Configuration

Settings are stored in `HardwareMonitorWidget\appsettings.json`:

| Setting          | Description                         | Default |
|------------------|-------------------------------------|---------|
| `UpdateInterval` | Polling interval in milliseconds    | `1000`  |
| `MonitorDrive`   | Drive letter to monitor             | `R:\`   |
| `CpuLoadYellow`  | CPU load warning threshold (%)      | `50`    |
| `CpuLoadRed`     | CPU load critical threshold (%)     | `80`    |
| `CpuTempYellow`  | CPU temperature warning threshold   | `60`    |
| `CpuTempRed`     | CPU temperature critical threshold  | `80`    |
| `GpuLoadYellow`  | GPU load warning threshold (%)      | `50`    |
| `GpuLoadRed`     | GPU load critical threshold (%)     | `80`    |
| `GpuTempYellow`  | GPU temperature warning threshold   | `60`    |
| `GpuTempRed`     | GPU temperature critical threshold  | `80`    |
| `DiskFreeYellow` | Free disk space warning threshold   | `10`    |
| `DiskFreeRed`    | Free disk space critical threshold  | `5`     |

## License

This project is provided as-is. See the source files for author and copyright information.
