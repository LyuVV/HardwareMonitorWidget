# Development

## Prerequisites

- Windows with the .NET SDK required by `global.json` (baseline 10.0.100, roll-forward to the newest installed major).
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

Tests use xUnit and coverlet. The core domain classes (`ThresholdEvaluator`, `HardwareMetricsCalculator`, and `SettingsNormalizer`) are required to stay at 100% line coverage. The total project line coverage measured after the taskbar UI changes was about 92.1%, including services and view models. UI shell, interop, composition, and helper-process code is marked `ExcludeFromCodeCoverage` because it needs a desktop, hardware sensors, or a child process.

## Formatting

```powershell
dotnet format HardwareMonitorWidget.slnx --no-restore
dotnet format HardwareMonitorWidget.slnx --no-restore --verify-no-changes
```

Formatting follows `.editorconfig`: UTF-8, LF, final newline, four-space C# indentation, and two-space project, JSON, and YAML indentation.

## Continuous integration

`.github/workflows/ci.yml` restores, builds in Release, runs the tests with coverage, uploads the coverage directory, and verifies formatting. `.github/workflows/release.yml` publishes the self-contained single-file `win-x64` package and creates a GitHub release. See [Automatic updates](updates.md) for the tag and asset naming contract.

## Dependencies

| Package | Used for |
|---|---|
| `AppUp` | Update checks, downloads, and installation. |
| `LibreHardwareMonitorLib` | CPU, GPU, and memory sensors. |
| `MaterialDesignThemes` | Material Design controls, PackIcon set, and theme. |
| `Microsoft.Extensions.Configuration.*`, `Microsoft.Extensions.DependencyInjection`, `Microsoft.Extensions.Logging.*`, `Microsoft.Extensions.Options.*` | Configuration, dependency injection, options, and logging. |
| `System.CommandLine` | Update helper command line parsing. |
| `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `coverlet.collector` | Test execution and coverage. |
