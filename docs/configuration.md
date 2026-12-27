# Configuration

The application reads `appsettings.json` from its installation directory at startup. User preferences are saved separately to `%LOCALAPPDATA%\HardwareMonitorWidget\settings.json`, so updating or reinstalling the application does not overwrite them.

## Precedence

1. User settings saved through the widget or the settings file.
2. Environment variables prefixed with `HARDWAREMONITOR_`.
3. `appsettings.json`.
4. Built-in option defaults.

Nested environment variables use a double underscore, for example `HARDWAREMONITOR_Monitoring__UpdateInterval=500`.

## Monitoring

| Key | Default | Description |
|---|---|---|
| `Monitoring:UpdateInterval` | `1000` | Polling interval in milliseconds; must be positive. |
| `Monitoring:MonitorDrive` | `C:\` | Drive whose free space is displayed. |
| `Monitoring:CpuLoadWarning` | `50` | CPU load warning threshold, percent. |
| `Monitoring:CpuLoadCritical` | `80` | CPU load critical threshold, percent. |
| `Monitoring:CpuTempWarning` | `60` | CPU temperature warning threshold, °C. |
| `Monitoring:CpuTempCritical` | `80` | CPU temperature critical threshold, °C. |
| `Monitoring:GpuLoadWarning` | `50` | GPU load warning threshold, percent. |
| `Monitoring:GpuLoadCritical` | `80` | GPU load critical threshold, percent. |
| `Monitoring:GpuTempWarning` | `60` | GPU temperature warning threshold, °C. |
| `Monitoring:GpuTempCritical` | `80` | GPU temperature critical threshold, °C. |
| `Monitoring:RamLoadWarning` | `50` | Memory load warning threshold, percent. |
| `Monitoring:RamLoadCritical` | `80` | Memory load critical threshold, percent. |
| `Monitoring:DiskFreeWarningPercent` | `10` | Free disk space warning threshold, percent. |
| `Monitoring:DiskFreeCriticalPercent` | `5` | Free disk space critical threshold, percent. |
| `Monitoring:ShowCpu` | `true` | Show the CPU section in the main window. |
| `Monitoring:ShowGpu` | `true` | Show the GPU section in the main window. |
| `Monitoring:ShowRam` | `true` | Show the RAM section in the main window. |
| `Monitoring:ShowDisk` | `true` | Show the Disk section in the main window. |

For load and temperature values, the critical level applies when the value is greater than or equal to the critical threshold, and warning applies from the warning threshold upward. For free disk space the comparison is reversed: critical applies at or below the critical threshold.

Changes made in the settings panel are written to the user settings file after each valid change. Invalid threshold edits are rejected before saving and show an inline error: thresholds must be between 0 and 100, warning must be below critical for load and temperature, and warning must be above critical for free disk space. Section visibility is stored as `ShowCpu`, `ShowGpu`, `ShowRam`, and `ShowDisk`; dividers are hidden automatically when they have no visible neighbour. Window coordinates are saved when a drag finishes and when the window closes. Negative coordinates are supported for secondary monitors.

Invalid persisted values, such as a non-positive interval, a blank drive, out-of-range thresholds, or warning and critical thresholds in the wrong order, are replaced with values from `appsettings.json`. A corrupt or unreadable file also falls back to the configured defaults.

## Updates

| Key | Default | Description |
|---|---|---|
| `Updates:CheckOnStartup` | `true` | Check for an update after the startup delay. |
| `Updates:CheckIntervalHours` | `6` | Recurring check interval in hours; set to `0` to disable recurring checks. |
| `Updates:CheckDelaySeconds` | `10` | Delay before the startup check. |

The `Updater` section is bound by AppUp. The main keys used by this application are:

| Key | Value | Description |
|---|---|---|
| `Updater:CurrentVersion` | `1.4.0` | Installed version compared using Semantic Versioning. The release workflow replaces it with the tag version. |
| `Updater:TagPrefix` | `HardwareMonitorWidget-` | Only matching GitHub release tags are considered. |
| `Updater:AssetPrefix` | `HardwareMonitorWidget` | Prefix of the downloaded asset name. |
| `Updater:Rid` | empty | Empty lets AppUp detect the process RID; the release asset contains `win-x64`. |
| `Updater:IncludePrereleases` | `false` | Pre-release versions are ignored by default. |
| `Updater:AutoRestart` | `true` | Restart the widget after installing an update. |
| `Updater:Source:Kind` | `GitHub` | Use GitHub Releases or the AppUp `Manifest` source. |
| `Updater:Source:Owner` | `LyuVV` | GitHub user or organisation owning the release repository. |
| `Updater:Source:Repository` | `HardwareMonitorWidget` | Repository that hosts GitHub Releases. |
| `Updater:Source:TokenEnvironmentVariable` | `APPUP_GITHUB_TOKEN` | Environment variable with a read-only token for a private release repository. |
| `Updater:Source:TimeoutSeconds` | `30` | HTTP timeout for update requests. |

Do not put a GitHub token in `appsettings.json`. For a private repository set `APPUP_GITHUB_TOKEN` in the environment of the running process.

## Window

| Key | Default | Description |
|---|---|---|
| `Window:DockToTaskbar` | `true` | Keep the widget inside the primary taskbar on the side opposite the current taskbar icon alignment. Set to `false` or clear **Dock to taskbar** in the settings panel to allow dragging and restore the saved position. |
| `Window:DockMargin` | `6` | Gap in WPF device-independent pixels between the docked widget and its anchor: the system-tray area for left-aligned icons, or the left taskbar edge for centered icons. On a vertical taskbar it applies to the bottom or top edge respectively. |

The dock position is recalculated from the taskbar and `TrayNotifyWnd` rectangles every second and after every size change, so it follows taskbar layout changes, DPI changes, auto-hide bounds, and taskbar alignment changes. The current Windows taskbar icon alignment is read from `TaskbarAl` in `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`: `0` (left-aligned icons) docks the widget just before the system tray, and `1` (centered icons) docks it at the left taskbar edge plus the margin. A missing value is treated as left-aligned. The widget is a top-level topmost tool window with a transparent rounded surface; it is not owned by `Shell_TrayWnd`, so an Explorer restart does not destroy it and the next refresh re-docks it onto the replacement taskbar. Dragging is disabled while `DockToTaskbar` is `true`. The settings panel opens upward from the widget. Windows does not reserve taskbar space for third-party widgets; if the taskbar is crowded, hide sections to reduce the widget width.

The widget scale follows the Windows taskbar size setting in the same registry key: `TaskbarSize` `0` (or a missing value) is the **Default** taskbar size and keeps the full widget scale, while `1` is the **Small** taskbar size and scales the widget visual tree and layout to two thirds. The scale is re-read every second, and the scaled widget bounds are used for docking, so switching the taskbar size updates both size and position without restarting the widget. The settings panel and alert popup keep their normal unscaled size for readability.

When the taskbar is on the left or right screen edge, its `Shell_TrayWnd` rectangle is taller than it is wide and the widget switches to a vertical layout: metric tiles and the icon toolbar stack in a narrow column with compact text wrapping so the widget fits within the taskbar thickness. Popups open to the side of the widget in this layout. The orientation is re-checked with the other taskbar settings every second, so moving the taskbar between horizontal and vertical edges updates the layout and dock position automatically.

## Storage and logging

| Key | Default | Description |
|---|---|---|
| `Storage:SettingsFile` | `%LOCALAPPDATA%\HardwareMonitorWidget\settings.json` | Path of the persisted user settings. Environment variables are expanded. |
| `Storage:UpdateResultFile` | `%LOCALAPPDATA%\HardwareMonitorWidget\update-result.json` | Path where the update helper records a failed installation outcome for the next widget start. Environment variables are expanded. |
| `Logging:LogLevel:Default` | `Information` | Minimum level for the default logging category. |
| `Logging:LogLevel:Microsoft` | `Warning` | Minimum level for Microsoft framework categories. |
| `Logging:File:Path` | `%LOCALAPPDATA%\HardwareMonitorWidget\logs\widget.log` | Log file path. Omit the setting to disable the file logger. |
| `Logging:File:MaxFileSizeBytes` | `5242880` | When the next entry would exceed this size the current file becomes `widget.log.old`. |

Logging uses `Microsoft.Extensions.Logging` with levels configurable through the `Logging:LogLevel` section. The supplied configuration writes to the local file and to the debugger output. Errors that occur before service composition creates the logger are shown only in the startup error dialog.
