# Architecture

The application is a single WPF project targeting `net10.0-windows`. It uses `Microsoft.Extensions.DependencyInjection` for composition and `Microsoft.Extensions.Configuration` for settings.

## Layers

| Area | Responsibility |
|---|---|
| `Views` | Borderless compact window, taskbar-size scaling and orientation-aware layout, tray icon, taskbar docking, optional drag handling, popup settings panel, and topmost enforcement. |
| `ViewModels` | Observable state, threshold levels, polling timer, settings persistence, and update UI state. |
| `Domain` | `ThresholdEvaluator`, `HardwareMetricsCalculator`, `SettingsNormalizer`, `TaskbarDockLayout`, `TaskbarWidgetScale`, and `WindowDockPlacement`; pure logic with no UI or I/O. |
| `Services` | LibreHardwareMonitor adapter, disk space reader, JSON settings store, taskbar docking, file logger provider, and obsolete-file cleanup for upgraded installations. |
| `Updating` | AppUp coordinator, update launcher, update helper directory/result handling, helper command line, and helper installation runner. |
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

`ThresholdEvaluator` returns `AlertLevel.Normal`, `Warning`, or `Critical` using inclusive boundaries. Higher-is-worse applies to load and temperature; lower-is-worse applies to free disk percentage. `MainViewModel` exposes a level per metric and the converter maps it to the Material colour token in `App.xaml`. Threshold edits are validated before they are persisted: values must be finite and between 0 and 100, warning must be below critical for load and temperature, and warning must be above critical for free disk space. Invalid edits are rejected and show an inline message in the settings panel.

## Settings

`SettingsService` loads `appsettings.json` defaults through `IOptions<MonitoringOptions>` and merges the user file through `SettingsNormalizer`. Saves write a temporary file and then move it over the target, which avoids partially written JSON. The view model saves after each valid user change; invalid values in the file fall back to the configured defaults.

Window placement uses `TaskbarDockingService` when `DockToTaskbar` is enabled. It locates `Shell_TrayWnd` and `TrayNotifyWnd`, reads the current Windows taskbar icon alignment and size through `ITaskbarNativeApi`, and computes pixel bounds with the pure `TaskbarDockLayout` domain class. The widget is positioned opposite the icons: left-aligned icons place it just before the system tray, while centered icons place it at the taskbar's left edge plus the margin. On a vertical taskbar these map to the bottom and top edges respectively. The widget remains a top-level topmost tool window and is not owned by `Shell_TrayWnd`, so an Explorer restart does not destroy it. The docking service is refreshed every second and on size changes, which recovers onto the replacement taskbar and follows auto-hide, icon-alignment, size, and DPI adjustments. `MainWindow` applies the taskbar size scale through a `LayoutTransform` on the widget surface: `TaskbarWidgetScale` maps the Windows **Default** and **Small** taskbar sizes to full scale and two thirds respectively, and the timer re-reads the setting so the scaled window bounds feed the next dock calculation. Popups are not part of the scaled surface and keep their normal size. `TaskbarDockLayout.GetOrientation` classifies the taskbar rectangle as horizontal or vertical; on a vertical taskbar `MainWindow` rearranges the metric tiles and toolbar into a narrow single-column grid with wrapping vertical styles, and places popups to the side. The orientation is refreshed with the same timer, so moving the taskbar between horizontal and vertical edges updates both layout and docking. `WindowDockPlacement` remains the fallback position above the taskbar work area when docking is disabled and no saved position exists. Windows does not reserve taskbar space for third-party widgets.

Section visibility (`ShowCpu`, `ShowGpu`, `ShowRam`, `ShowDisk`) is stored in user settings. The view model exposes computed divider visibility flags so separators collapse cleanly. Update state is surfaced as `AlertSeverity`: `Warning` shows an amber triangle with an exclamation mark, `Error` shows a red circle with an exclamation mark, and the message is shown through the icon tooltip and click popup rather than inline text.

## Updating

`UpdateCoordinator` wraps `IUpdater` from AppUp, tracks whether a checked update is still available, and prevents installation without a successful check. `UpdateHelperLauncher` copies the application files to a unique directory in `%TEMP%\HardwareMonitorWidget\updater`, renames the copied executable, and starts it with the update metadata; it removes the copied directory if launch preparation fails and cleans old helper directories before starting a new one. `UpdaterHelper` reconstructs a `DownloadedUpdate` and delegates to `UpdateHelperRunner`, which calls `IUpdater.InstallAsync` from that separate process. If installation fails or is cancelled, the runner writes an `UpdateOutcome` to `Storage:UpdateResultFile` and restarts the widget; on the next start `MainViewModel` consumes the failed outcome, shows an error alert, and removes the helper directory. `UpdateHelperLauncher` depends on an interface, and the runner depends on `IUpdater` and `UpdateResultStore`, so both can be tested without starting processes. Stale helper directories older than ten minutes are also removed at application startup, and `LegacyInstallationCleaner` removes obsolete native libraries and legacy dependency files left by earlier releases.

## Logging and errors

All services accept `ILogger<T>`. `ApplicationServices` configures level filtering from `Logging:LogLevel`, debugger output, and `FileLoggerProvider`. The file logger rotates at the configured maximum size. If service composition fails before a logger exists, the startup error dialog is still shown, but that early failure cannot be written to the log; once logging is configured, startup and UI dispatcher exceptions are logged. Update transport failures are logged and shown without terminating the widget.
