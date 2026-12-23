# Architecture

The application is a single WPF project targeting `net10.0-windows`. It uses `Microsoft.Extensions.DependencyInjection` for composition and `Microsoft.Extensions.Configuration` for settings.

## Layers

| Area | Responsibility |
|---|---|
| `Views` | Borderless compact window, tray icon, taskbar docking, optional drag handling, popup settings panel, and topmost enforcement. |
| `ViewModels` | Observable state, threshold levels, polling timer, settings persistence, and update UI state. |
| `Domain` | `ThresholdEvaluator`, `HardwareMetricsCalculator`, and `SettingsNormalizer`; pure logic with no UI or I/O. |
| `Services` | LibreHardwareMonitor adapter, disk space reader, JSON settings store, taskbar docking, and file logger provider. |
| `Updating` | AppUp coordinator, update launcher, helper command line, and helper installation entry point. |
| `Options` and `Models` | Strongly typed configuration sections, immutable sensor snapshots, and settings records. |

## Sensor pipeline

`LibreHardwareMonitorService` opens CPU, GPU, and memory sensors once. Each poll calls `Hardware.Update()` recursively and maps hardware and sensor types into small `SensorReading` values. `HardwareMetricsCalculator` turns those readings into a `HardwareMetrics` snapshot:

- CPU load prefers the `CPU Total` sensor, then any load sensor whose name contains `Total`.
- CPU temperature is the maximum positive matching `Core`, `CPU`, or `Temperature` sensor.
- GPU load prefers sensors named `GPU` and falls back to any GPU load sensor.
- GPU temperature prefers core values and avoids hotspot or memory sensors when a normal sensor exists.
- Memory load uses LibreHardwareMonitor's physical `Total Memory` hardware group: its `Memory` load sensor, or values derived from physical memory used and available. The separate `Virtual Memory` hardware group and page-file sensors are ignored, so the displayed total matches the installed RAM.
- Disk free space is read from `DriveInfo` in `DiskSpaceReader`; missing, not-ready, and unavailable drives have explicit `DiskStatus` values.

Unavailable values are represented as `null` and displayed as `—`.

## Thresholds

`ThresholdEvaluator` returns `AlertLevel.Normal`, `Warning`, or `Critical` using inclusive boundaries. Higher-is-worse applies to load and temperature; lower-is-worse applies to free disk percentage. `MainViewModel` exposes a level per metric and the converter maps it to the Material colour token in `App.xaml`.

## Settings

`SettingsService` loads `appsettings.json` defaults through `IOptions<MonitoringOptions>` and merges the user file through `SettingsNormalizer`. Saves write a temporary file and then move it over the target, which avoids partially written JSON. The view model saves after each user change; invalid values in the file fall back to the configured defaults.

Window placement uses `TaskbarDockingService` when `DockToTaskbar` is enabled: it locates `Shell_TrayWnd` and `TrayNotifyWnd`, makes the widget an owned topmost tool window, and anchors it inside the taskbar according to `Window:TaskbarPlacement` (`Left`, `Center`, or `Right`). This avoids cross-process `SetParent` rendering issues while still appearing inside the taskbar. `WindowDockPlacement` remains the fallback position above the taskbar work area when docking is disabled and no saved position exists. Windows does not reserve taskbar space for third-party widgets; `Left` uses the taskbar's left edge, `Center` its center, and `Right` the area just before the tray.

Section visibility (`ShowCpu`, `ShowGpu`, `ShowRam`, `ShowDisk`) is stored in user settings. The view model exposes computed divider visibility flags so separators collapse cleanly. Update state is surfaced as `AlertSeverity`: `Warning` shows an amber triangle with an exclamation mark, `Error` shows a red circle with an exclamation mark, and the message is shown through the icon tooltip and click popup rather than inline text.

## Updating

`UpdateCoordinator` wraps `IUpdater` from AppUp, tracks whether a checked update is still available, and prevents installation without a successful check. `UpdateHelperLauncher` copies the application files to a unique directory in `%TEMP%\HardwareMonitorWidget\updater`, renames the copied executable, and starts it with the update metadata. `UpdaterHelper` reconstructs a `DownloadedUpdate` and calls `IUpdater.InstallAsync` from that separate process. `UpdateHelperLauncher` depends on an interface, so `UpdateCoordinator` can be tested without starting processes.

## Logging and errors

All services accept `ILogger<T>`. `ApplicationServices` configures level filtering from `Logging:LogLevel`, debugger output, and `FileLoggerProvider`. The file logger rotates at the configured maximum size. UI exceptions are logged by the application dispatcher handler; update transport failures are logged and shown without terminating the widget.
