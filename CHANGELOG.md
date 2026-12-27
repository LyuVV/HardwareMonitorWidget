# Changelog

All notable changes to this project are documented in this file.
The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.4.0] - 2026-12-27

### Changed

- On vertical taskbars (taskbar at the left or right screen edge), the widget now arranges its metric tiles and toolbar vertically in a narrow column so it fits within the taskbar thickness, and popups open beside the widget instead of above it.

## [1.3.0] - 2026-12-27

### Added

- Dependency overview in `README.md` describing the .NET desktop stack, runtime packages, and test packages.

### Changed

- Taskbar docking now anchors the widget on the side opposite the current Windows taskbar icon alignment: left-aligned icons place it just before the system tray, and centered icons place it at the left taskbar edge. The docking refresh follows alignment changes.
- The widget now scales with the Windows taskbar size setting: **Default** keeps full size, while **Small** scales the widget to two thirds so it fits the shorter taskbar. The scale and dock position refresh automatically when the setting changes, while settings and alert popups remain unscaled.

### Removed

- `Window:TaskbarPlacement` and the Taskbar placement dropdown; the docking side is now selected automatically from the Windows taskbar settings.

## [1.2.2] - 2026-12-23

### Changed

- Release packages are now framework-dependent single-file builds instead of self-contained builds, reducing the installed footprint from about 178 MB to about 14 MB. Running the release requires the x64 .NET 10 Desktop Runtime.
- On startup the widget removes obsolete native libraries and legacy dependency files left by earlier releases.

## [1.2.1] - 2026-12-23

### Fixed

- CPU temperature is available again when the widget runs elevated. `LibreHardwareMonitorLib` is pinned to 0.9.4, the last version with an embedded kernel driver; 0.9.5 and newer require a separate PawnIO driver installation for CPU temperature.

## [1.2.0] - 2026-12-23

### Added

- Taskbar docking: the widget is a top-level topmost tool window positioned inside the Windows taskbar at a configurable **Left**, **Center**, or **Right** anchor, including vertical taskbars and high-DPI displays.
- Settings checkboxes to show or hide the CPU, GPU, RAM, and Disk sections.
- A **Dock to taskbar** checkbox in the settings panel for `Window:DockToTaskbar`.
- Inline threshold validation in the settings panel: out-of-range or misordered warning and critical values are rejected with a visible message and are not saved.
- Update failure recovery: the helper records the failure in `%LOCALAPPDATA%\HardwareMonitorWidget\update-result.json`, restarts the widget, and the widget shows an error alert describing what failed.
- Automatic cleanup of failed and stale temporary update helper directories.
- Alert indicator icons: a red exclamation circle for errors and an amber exclamation triangle for warnings, with the message shown on hover and on click.
- Taskbar placement dropdown in the settings panel with Left, Center, and Right options, persisted as `Window:TaskbarPlacement`.

### Changed

- The main widget no longer displays inline status text and is more compact in both width and height.
- The main widget surface is transparent, while the settings popup stays opaque for readability.
- Taskbar docking no longer makes the widget an owned window of `Shell_TrayWnd`; it stays top-level and re-docks every second, so it survives Explorer restarts and follows taskbar bounds changes.
- `global.json` now pins builds to the 10.0 SDK feature bands (`rollForward: latestFeature`) instead of rolling forward to newer major SDKs.
- Pure taskbar layout, docking state transitions, converter mapping, update-helper directory/result handling, helper installation flow, and updater command-line parsing are covered by unit tests; taskbar layout is extracted into the pure `TaskbarDockLayout` domain type.

### Fixed

- Settings input text, borders, caret, and backgrounds now contrast clearly with the dark panel.
- Turning taskbar docking off restores the window above the taskbar without hiding it.
- RAM now reports the physical memory hardware group instead of the virtual-memory group, so a 32 GB PC shows about 31.9 GB total rather than 58.9 GB.
- Taskbar docking recovers after Explorer restarts or taskbar handle changes instead of losing the widget window.
- The update helper cleans up its copied files when it cannot start and no longer exits silently when its configuration is missing; it attempts to restart the widget so the failure is visible.

## [1.1.0] - 2026-12-23

### Added

- Memory usage monitoring through LibreHardwareMonitor.
- Automatic update checks and one-click installation through AppUp, with an in-app helper process for replacing files and restarting.
- Configurable JSON logging to a rotating local log file.
- xUnit test project with coverlet coverage for thresholds, sensor aggregation, settings, update coordination, taskbar layout and docking, updating helpers, and the view model.
- GitHub Actions workflows for continuous integration and release packaging.

### Changed

- Migrated the application from .NET Framework 4.8 to .NET 10 WPF with MaterialDesignInXamlToolkit.
- Moved production code to `src/` and tests to `tests/`, with shared build settings, an `.editorconfig`, and a pinned `global.json` baseline.
- Replaced OpenHardwareMonitor and Newtonsoft.Json with LibreHardwareMonitorLib and System.Text.Json.
- Configuration is loaded through Microsoft.Extensions.Configuration; user preferences are stored separately in `%LOCALAPPDATA%`.
- Reworked the widget and settings panel for a dark Material Design layout with accessible icon-only controls.
- Reduced widget height with compact two-row metric tiles and an icon toolbar.

### Fixed

- Window positions on monitors with negative coordinates are preserved.
- Settings writes are atomic and invalid or corrupt settings fall back to configured defaults.
- Disk free-space thresholds consistently use free-space percentages.
- Startup failures show an error dialog; failures after logging is configured are also logged.
- Settings input fields now use a contrasting surface, visible border, and light text on the dark panel.

### Removed

- Legacy .NET Framework project files, `packages.config`, and the bundled `packages/` folder.
