# Development

## Prerequisites

- Windows with the .NET SDK required by `global.json`: baseline 10.0.100 with `rollForward: latestFeature`, which selects the newest installed .NET 10.0 feature band (for example 10.0.405) and does not roll forward to a newer major SDK.
- The WPF and Windows desktop targeting packs, installed with the .NET SDK.

## Restore, build, and run

```powershell
dotnet restore HardwareMonitorWidget.slnx
dotnet build HardwareMonitorWidget.slnx -c Release --no-restore
dotnet run --project src\HardwareMonitorWidget\HardwareMonitorWidget.csproj
```

## Tests and coverage

```powershell
dotnet test tests\HardwareMonitorWidget.Tests\HardwareMonitorWidget.Tests.csproj -c Release --no-build --no-restore --collect:"XPlat Code Coverage" --results-directory artifacts\coverage
```

Tests use xUnit and coverlet. The core domain classes (`ThresholdEvaluator`, `HardwareMetricsCalculator`, `SettingsNormalizer`, `TaskbarDockLayout`, `TaskbarWidgetScale`, and `WindowDockPlacement`) are required to stay at 100% line coverage. With 199 tests, the measured project coverage is about 94.2% line and 92.6% branch across 1392 instrumented lines (about 94.9% line after excluding the 11 generated XAML helper lines). Only code that requires a desktop session, hardware sensors, OS interop, process startup, or DI composition remains marked `ExcludeFromCodeCoverage`: `App`, `MainWindow`, `Win32TaskbarNativeApi`, `LibreHardwareMonitorService`, `ProcessUpdateHelperStarter`, `ApplicationServices`, and `UpdaterHelper`. Testable logic from the update helper and launcher is extracted into `TaskbarDockLayout`, `TaskbarDockingService`, `TaskbarWidgetScale`, `UpdateHelperDirectory`, `UpdateResultStore`, `UpdateHelperRunner`, and `UpdateHelperLauncher`, which are covered without launching child processes or using real taskbar windows. `LegacyInstallationCleaner` is also covered with temporary directories, including locked files.

## Formatting

```powershell
dotnet format HardwareMonitorWidget.slnx --no-restore
dotnet format HardwareMonitorWidget.slnx --no-restore --verify-no-changes
```

Formatting follows `.editorconfig`: UTF-8, LF, final newline, four-space C# indentation, and two-space project, JSON, and YAML indentation.

## Continuous integration

`.github/workflows/ci.yml` sets up the latest .NET 10.0 SDK (`10.0.x`, matching the `global.json` baseline and `latestFeature` roll-forward), restores, builds in Release, verifies formatting, runs the tests with coverage, enforces minimum 90% line and 85% branch coverage, and uploads the coverage directory. `.github/workflows/release.yml` runs the same restore, build, formatting, and test checks before publishing the framework-dependent single-file `win-x64` package (about 14 MB, requiring the x64 .NET 10 Desktop Runtime) and creating a GitHub release. Push a `HardwareMonitorWidget-v<version>` tag to publish a release; the version is checked against an optional SemVer pattern and written into the published `appsettings.json`. See [Automatic updates](updates.md) for the tag and asset naming contract.

## Dependencies

| Package | Used for |
|---|---|
| `AppUp` | Update checks, downloads, and installation. |
| `LibreHardwareMonitorLib` | CPU, GPU, and memory sensors (0.9.4, the last version with an embedded kernel driver; 0.9.5+ requires a separate PawnIO installation for CPU temperature). |
| `MaterialDesignThemes` | Material Design controls, PackIcon set, and dark theme (currently 4.5.0 with MaterialDesign2 defaults). |
| `Microsoft.Extensions.Configuration.*`, `Microsoft.Extensions.DependencyInjection`, `Microsoft.Extensions.Logging.*`, `Microsoft.Extensions.Options.*` | Configuration, dependency injection, options, and logging. |
| `System.CommandLine` | Update helper command line parsing. |
| `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `coverlet.collector` | Test execution and coverage. |
