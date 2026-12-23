# Automatic updates

HardwareMonitorWidget uses the [AppUp](https://www.nuget.org/packages/AppUp/2.0.2) NuGet package for version checks, download selection, and file installation.

## Update flow

1. **Check.** A startup check runs after `Updates:CheckDelaySeconds`, and recurring checks run every `Updates:CheckIntervalHours`. The settings panel also has a manual Check for updates button. Checking calls `IUpdater.CheckForUpdatesAsync()` against the configured GitHub repository.
2. **Notify.** When a newer release is found, a download button appears on the widget. Its tooltip shows the available tag. The button is hidden while the application is up to date.
3. **Download.** Selecting the button starts `IUpdater.DownloadLatestAsync()`. Progress is shown in the widget, and failures are logged and reported as `Update failed` without removing the update button.
4. **Apply.** The downloaded archive and release metadata are passed to a helper process. After the helper has started, the widget shuts down. The helper calls `IUpdater.InstallAsync(update, restart: true)`, which waits for the main widget process to exit, extracts the archive, copies its files over the application directory, and restarts the widget.
5. **Recover from failure.** If installation fails or is cancelled, the helper writes a failed `UpdateOutcome` to `Storage:UpdateResultFile` (default `%LOCALAPPDATA%\HardwareMonitorWidget\update-result.json`) and starts the widget again. On startup the widget reads and deletes that result, shows an `Update failed` error alert with the message, and removes the helper's temporary directory. If the helper's configuration file is missing or service setup fails, the helper also attempts to restart the widget before exiting with a failure code.

The helper is a copy of the running application files in a temporary directory under `%TEMP%\HardwareMonitorWidget\updater`, with the executable renamed to `HardwareMonitorWidget.Updater.exe` so AppUp does not wait for the helper itself. This is why self-updating requires the published application executable. Running the application directly through `dotnet HardwareMonitorWidget.dll` is not a supported update scenario. The launcher removes the copied directory when preparation or process start fails, deletes older helper directories before launching a new helper, and the widget removes helper directories older than ten minutes at startup. A failed helper directory is removed immediately when the restarted widget consumes its failure outcome.

## Release contract

- Tags: `HardwareMonitorWidget-v<version>`, for example `HardwareMonitorWidget-v1.2.2`.
- Assets: `HardwareMonitorWidget-<version>-win-x64.zip`.
- The archive contains the published widget at its root. AppUp checks that an asset starting with `HardwareMonitorWidget` contains the process RID, such as `win-x64`.
- The release archive is a framework-dependent single-file build of about 14 MB and requires the x64 .NET 10 Desktop Runtime on the target machine.
- The release workflow rewrites `Updater:CurrentVersion` in the packaged `appsettings.json` to the release version.
- The release is compared using Semantic Versioning. Tags that are not valid versions after removing the prefix are ignored.

The repository's [release workflow](../.github/workflows/release.yml) creates the release and uploads the archive. Publish by pushing a matching tag:

```powershell
git tag HardwareMonitorWidget-v1.2.2
git push origin HardwareMonitorWidget-v1.2.2
```

Alternatively run the **Publish release** workflow manually and supply the version. The workflow needs the default `GITHUB_TOKEN` with `contents: write`; the repository workflow declares that permission.

## Requirements and limitations

- The application directory must be writable by the current user; AppUp does not request elevation.
- GitHub asset hashes are not supplied by AppUp's GitHub source, so verification relies on HTTPS and the selected repository.
- AppUp reads the first 20 releases returned by the GitHub API. Keep this application's recent releases within that window.
- A private release repository needs a read-only token in the `APPUP_GITHUB_TOKEN` environment variable, named by `Updater:Source:TokenEnvironmentVariable`. Never commit the token.
- `Updater:AutoRestart` and the explicit `restart: true` argument keep the restart behaviour deterministic. The application starts again in the same folder.
- Update installation runs from the helper copy; keep `%TEMP%` writable and avoid deleting `%TEMP%\HardwareMonitorWidget\updater` while an update is in progress.

See the [AppUp configuration reference](https://github.com/LyuVV/AppUp/blob/main/docs/configuration.md) for the complete set of updater options.
