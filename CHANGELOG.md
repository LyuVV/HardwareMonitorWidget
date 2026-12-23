# Changelog

All notable changes to this project are documented in this file.
The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Taskbar-embedded placement: the widget is now a taskbar-owned topmost window positioned inside the Windows taskbar between task buttons and the system tray.
- Settings checkboxes to show or hide the CPU, GPU, RAM, and Disk sections.
- A **Dock to taskbar** checkbox in the settings panel for `Window:DockToTaskbar`.
- Alert indicator icons: a red exclamation circle for errors and an amber exclamation triangle for warnings, with the message shown on hover and on click.
- Taskbar placement dropdown in the settings panel with Left, Center, and Right options, persisted as `Window:TaskbarPlacement`.

### Changed

- The main widget no longer displays inline status text and is more compact in both width and height.
- The main widget surface is transparent, while the settings popup stays opaque for readability.

### Fixed

- Settings input text, borders, caret, and backgrounds now contrast clearly with the dark panel.
- Turning taskbar docking off restores the window above the taskbar without hiding it.
- RAM now reports the physical memory hardware group instead of the virtual-memory group, so a 32 GB PC shows about 31.9 GB total rather than 58.9 GB.

## [1.1.0] - 2026-12-23

### Added

- Memory usage monitoring through LibreHardwareMonitor.
- Automatic update checks and one-click installation through AppUp, with an in-app helper process for replacing files and restarting.
- Configurable JSON logging to a rotating local log file.
- xUnit test project with coverlet coverage for thresholds, sensor aggregation, settings, update coordination, and the view model.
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
- Startup configuration errors are logged before the error dialog is shown.
- Settings input fields now use a contrasting surface, visible border, and light text on the dark panel.

### Removed

- Legacy .NET Framework project files, `packages.config`, and the bundled `packages/` folder.
