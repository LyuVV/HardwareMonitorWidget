# HardwareMonitorWidget

[![License](https://img.shields.io/github/license/LyuVV/HardwareMonitorWidget.svg?style=flat)](https://github.com/LyuVV/HardwareMonitorWidget/blob/master/LICENSE)
[![CI](https://github.com/LyuVV/HardwareMonitorWidget/actions/workflows/ci.yml/badge.svg)](https://github.com/LyuVV/HardwareMonitorWidget/actions/workflows/ci.yml)

![HardwareMonitorWidget icon](icon.png)

A compact, always-on-top Windows desktop widget that shows live CPU, GPU, memory, and disk statistics. It is built with .NET 10 WPF, MaterialDesignInXamlToolkit, LibreHardwareMonitor, and AppUp.

## Overview

The widget is designed to stay out of the way: it has no title bar, uses a transparent background, and is positioned inside the Windows taskbar opposite the taskbar icons. When Windows aligns taskbar icons to the left, the widget docks just before the system tray; when they are centered, it docks at the left taskbar edge. It also scales with the Windows taskbar size setting so it fits both **Default** and **Small** taskbars. It is a top-level topmost tool window rather than an owner-owned child of Explorer, so it survives Explorer restarts and re-docks onto the new taskbar. Sensor values are colour-coded as normal, warning, or critical. AppUp checks GitHub Releases for new versions and applies updates with a restart.

![Hardware Monitor Widget](docs/images/screenshot.png)

## Features

- Real-time CPU, GPU, and memory load and temperature readings, plus free space on a selected drive.
- Two-row tile layout with compact typography, compact icon toolbar, and toggleable CPU, GPU, RAM, and Disk sections.
- Configurable warning and critical thresholds for every metric, with inline validation in the settings panel: out-of-range or misordered values are rejected with a visible message and are not saved.
- Always-on-top, borderless dark widget with Material Design icons, tooltips, and accessible names.
- Transparent rounded widget surface that lets the taskbar show through.
- Embedded in the taskbar by default; optional free positioning can be enabled in the settings panel.
- Taskbar docking that follows the current Windows taskbar icon alignment: left-aligned icons place the widget before the system tray, and centered icons place it at the left taskbar edge, on horizontal and vertical taskbars.
- Automatic widget scaling for the Windows taskbar size setting: **Default** keeps the full size and **Small** scales the widget to two thirds so it fits the shorter taskbar.
- Vertical layout on taskbars at the left or right screen edge: CPU, GPU, RAM, Disk, and the toolbar stack in a narrow column so the widget fits within the taskbar thickness.
- Durable taskbar docking: the widget is not owned by `Shell_TrayWnd`, and it re-docks automatically after Explorer restarts, taskbar layout, size, or alignment changes, or DPI changes.
- Red circle error icon and yellow triangle warning icon; the message appears in a tooltip on hover and in a popup on click instead of inline text.
- System tray icon with Show and Exit actions; closing the window hides it to the tray.
- Automatic update checks on startup and at a configurable interval, with an update button when a release is available.
- Update failure recovery: if the helper cannot install an update, it records the failure and restarts the widget, which shows an error alert; failed and stale helper directories are cleaned up.
- JSON configuration with environment variable overrides, user settings in `%LOCALAPPDATA%`, and a rotating log file.

## Requirements

- Windows 10 or Windows 11 (x64 for the published release).
- The published release requires the x64 [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0). This keeps the package at about 14 MB; publishing self-contained would bundle the runtime and grow it to roughly 178 MB.
- To build: .NET SDK 10.0.100 or a newer 10.0 feature band, as pinned by `global.json` (`rollForward: latestFeature`). The build was verified with SDK 10.0.405 targeting `net10.0-windows`.

## Installation

Download the latest `HardwareMonitorWidget-<version>-win-x64.zip` from [GitHub Releases](https://github.com/LyuVV/HardwareMonitorWidget/releases), extract it to a writable folder, and run `HardwareMonitorWidget.exe`.

## Usage

```powershell
# Run the application
.\HardwareMonitorWidget.exe
```

- With `Window:DockToTaskbar` enabled, the widget stays inside the taskbar on the side opposite the current taskbar icons: left-aligned icons dock it before the system tray, while centered icons dock it at the left edge. Its size follows the Windows taskbar size setting (**Default** or **Small**), and it switches to a vertical layout on left- or right-edge taskbars. Clear **Dock to taskbar** in the settings panel to drag the widget freely and remember its position.
- Use the **Visible sections** checkboxes to show or hide CPU, GPU, RAM, and Disk. The widget shrinks to fit the remaining sections.
- Select the gear button to change the polling interval, drive, and thresholds. Valid changes are saved immediately; invalid threshold values are rejected inline with an explanatory message.
- Closing the window hides it to the tray. Left-click the tray icon to restore it; right-click it for Show and Exit.
- The download button appears when a newer release is found. Select it to download the update, start the helper, and restart; if installation fails, the widget is restarted with an error alert describing the failure.
- Hover the alert icon to read a message, or select it to pin the message in a popup.

## Configuration

Application defaults live in `appsettings.json` next to the executable. User preferences are persisted to `%LOCALAPPDATA%\HardwareMonitorWidget\settings.json`, and logs are written to `%LOCALAPPDATA%\HardwareMonitorWidget\logs\widget.log`.

Settings can be overridden with environment variables using the `HARDWAREMONITOR_` prefix, for example:

```powershell
$env:HARDWAREMONITOR_Monitoring__UpdateInterval = '500'
$env:HARDWAREMONITOR_Monitoring__MonitorDrive = 'D:\'
```

The update feed and every configuration key are described in [Configuration](docs/configuration.md).

## Build & run

```powershell
dotnet restore HardwareMonitorWidget.slnx
dotnet build HardwareMonitorWidget.slnx -c Release --no-restore
dotnet test tests\HardwareMonitorWidget.Tests\HardwareMonitorWidget.Tests.csproj -c Release --no-build --no-restore
dotnet run --project src\HardwareMonitorWidget\HardwareMonitorWidget.csproj
```

To produce the framework-dependent single-file archive used for releases:

```powershell
dotnet publish src\HardwareMonitorWidget\HardwareMonitorWidget.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o artifacts\publish\win-x64
```

For a portable build that does not require the .NET 10 Desktop Runtime, publish with `--self-contained true -p:EnableCompressionInSingleFile=true`; the result is a single compressed executable of roughly 77 MB.

## Dependencies

| Dependency | Version | Purpose |
|---|---|---|
| .NET 10 (`net10.0-windows`, WPF, Windows Forms) | 10.0 | Desktop UI, taskbar integration, tray icon, and built-in JSON/HTTP APIs. |
| `AppUp` | 2.0.2 | GitHub release update checks, download, installation, and restart. |
| `LibreHardwareMonitorLib` | 0.9.4 | CPU, GPU, and memory sensors. Pinned to 0.9.4, the last version with an embedded kernel driver, because 0.9.5+ requires a separate PawnIO installation for CPU temperature. |
| `MaterialDesignThemes` | 4.5.0 | Material Design controls, styles, `PackIcon` icons, and the dark theme. |
| `Microsoft.Extensions.*` | 10.0.x | Configuration, dependency injection, HTTP client, options, and logging. |
| `System.CommandLine` | 2.0.16 | Command-line parsing for the update helper. |
| `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `coverlet.collector` | 2.9.3, 3.1.5, 18.12.0, 6.0.4 | Unit tests, test runner integration, and coverage collection. |

Packages are restored from NuGet during `dotnet restore`. See [Development](docs/development.md#dependencies) for additional package notes.

## Repository layout

```text
src/HardwareMonitorWidget/          WPF application, services, view models, and update helper
tests/HardwareMonitorWidget.Tests/  xUnit tests with coverlet coverage
docs/                               Configuration, update, architecture, and development guides
.github/workflows/                  CI and release packaging workflows
```

## Notes & limitations

- Sensor availability depends on LibreHardwareMonitor and hardware drivers. CPU temperature requires running the widget as administrator (`Run as administrator`); the embedded sensor driver is bundled, so no separate PawnIO installation is needed. A reading that is unavailable is shown as `—`.
- The built-in installer does not request elevation. The application folder must be writable by the current user.
- Updates only install from release assets named `HardwareMonitorWidget-<version>-win-x64.zip`.
- Private release repositories require the `APPUP_GITHUB_TOKEN` environment variable with read access to the repository.
- Windows does not reserve taskbar space for third-party widgets. The widget is positioned opposite the taskbar icons; a crowded taskbar may place it over task buttons, so hide some sections if the widget does not fit.

## Documentation

- [Configuration](docs/configuration.md)
- [Automatic updates](docs/updates.md)
- [Architecture](docs/architecture.md)
- [Development](docs/development.md)

## License

MIT. See [LICENSE](LICENSE).
