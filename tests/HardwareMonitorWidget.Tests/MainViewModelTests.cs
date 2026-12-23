using System.Globalization;
using AppUp;
using HardwareMonitorWidget.Models;
using HardwareMonitorWidget.Options;
using HardwareMonitorWidget.Services;
using HardwareMonitorWidget.Updating;
using HardwareMonitorWidget.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace HardwareMonitorWidget.Tests;

public sealed class MainViewModelTests : IDisposable
{
    private static readonly ReleaseInfo Release = new(
        "HardwareMonitorWidget-v1.2.0",
        "1.2.0",
        null,
        null,
        false,
        null,
        []);

    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "HardwareMonitorWidget.Tests",
        Guid.NewGuid().ToString("N"));
    private readonly FakeHardwareMonitorService _monitor = new();
    private readonly FakeUpdateCoordinator _coordinator = new();
    private readonly SettingsService _settingsService;
    private readonly UpdateResultStore _updateResultStore;
    private readonly MainViewModel _viewModel;

    public MainViewModelTests()
    {
        _settingsService = new SettingsService(
            MsOptions.Create(new MonitoringOptions()),
            MsOptions.Create(new WindowOptions()),
            MsOptions.Create(new StorageOptions { SettingsFile = Path.Combine(_directory, "settings.json") }),
            NullLogger<SettingsService>.Instance);
        _updateResultStore = CreateUpdateResultStore();
        _viewModel = new MainViewModel(
            _settingsService,
            _monitor,
            _coordinator,
            _updateResultStore,
            MsOptions.Create(new UpdateBehaviorOptions
            {
                CheckOnStartup = false,
                CheckIntervalHours = 0,
                CheckDelaySeconds = 0,
            }),
            NullLogger<MainViewModel>.Instance);
    }

    [Fact]
    public void BeforeFirstSample_ShowsPlaceholdersAndNormalLevels()
    {
        Assert.Equal("—", _viewModel.CpuLoadText);
        Assert.Equal("—", _viewModel.CpuTemperatureText);
        Assert.Equal("—", _viewModel.GpuLoadText);
        Assert.Equal("—", _viewModel.GpuTemperatureText);
        Assert.Equal("—", _viewModel.RamLoadText);
        Assert.Equal("—", _viewModel.RamDetailText);
        Assert.Equal("—", _viewModel.DiskPrimaryText);
        Assert.Equal("—", _viewModel.DiskSecondaryText);
        Assert.Equal(AlertLevel.Normal, _viewModel.CpuLoadLevel);
        Assert.Equal(AlertLevel.Normal, _viewModel.CpuTemperatureLevel);
        Assert.Equal(AlertLevel.Normal, _viewModel.GpuLoadLevel);
        Assert.Equal(AlertLevel.Normal, _viewModel.GpuTemperatureLevel);
        Assert.Equal(AlertLevel.Normal, _viewModel.RamLoadLevel);
        Assert.Equal(AlertLevel.Normal, _viewModel.DiskLevel);
    }

    [Fact]
    public void ApplyMetrics_FormatsValuesAndClassifiesEveryThreshold()
    {
        _viewModel.ApplyMetrics(new HardwareMetrics
        {
            CpuLoadPercent = 80,
            CpuTemperatureCelsius = 85,
            GpuLoadPercent = 10,
            GpuTemperatureCelsius = 20,
            MemoryUsedPercent = 55,
            MemoryUsedGb = 8,
            MemoryTotalGb = 16,
            FreeDiskSpaceGb = 4,
            FreeDiskSpacePercent = 4,
            DiskStatus = DiskStatus.Ok,
        });

        Assert.Equal("80%", _viewModel.CpuLoadText);
        Assert.Equal("85°C", _viewModel.CpuTemperatureText);
        Assert.Equal("10%", _viewModel.GpuLoadText);
        Assert.Equal("20°C", _viewModel.GpuTemperatureText);
        Assert.Equal("55%", _viewModel.RamLoadText);
        Assert.Equal("8.0/16.0 GB", _viewModel.RamDetailText);
        Assert.Equal("4.0 GB", _viewModel.DiskPrimaryText);
        Assert.Equal("C:\\ · 4.0% free", _viewModel.DiskSecondaryText);
        Assert.Equal(AlertLevel.Critical, _viewModel.CpuLoadLevel);
        Assert.Equal(AlertLevel.Critical, _viewModel.CpuTemperatureLevel);
        Assert.Equal(AlertLevel.Normal, _viewModel.GpuLoadLevel);
        Assert.Equal(AlertLevel.Normal, _viewModel.GpuTemperatureLevel);
        Assert.Equal(AlertLevel.Warning, _viewModel.RamLoadLevel);
        Assert.Equal(AlertLevel.Critical, _viewModel.DiskLevel);
    }

    [Fact]
    public void ApplyMetrics_UsesInvariantFormatting()
    {
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");
            _viewModel.ApplyMetrics(new HardwareMetrics
            {
                CpuLoadPercent = 12.1,
                MemoryUsedPercent = 40.2,
                MemoryUsedGb = 12.34,
                MemoryTotalGb = 32.1,
                FreeDiskSpaceGb = 123.45,
                FreeDiskSpacePercent = 12.34,
                DiskStatus = DiskStatus.Ok,
            });

            Assert.Equal("13%", _viewModel.CpuLoadText);
            Assert.Equal("41%", _viewModel.RamLoadText);
            Assert.Equal("12.3/32.1 GB", _viewModel.RamDetailText);
            Assert.Equal("123.5 GB", _viewModel.DiskPrimaryText);
            Assert.Equal("C:\\ · 12.3% free", _viewModel.DiskSecondaryText);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void ApplyMetrics_WhenSensorsUnavailable_UsesDashesAndNormalLevels()
    {
        _viewModel.ApplyMetrics(new HardwareMetrics
        {
            CpuLoadPercent = 20,
            CpuTemperatureCelsius = null,
            GpuLoadPercent = 30,
            GpuTemperatureCelsius = null,
            MemoryUsedPercent = null,
            MemoryUsedGb = 6,
            MemoryTotalGb = null,
            FreeDiskSpaceGb = 100,
            FreeDiskSpacePercent = 50,
            DiskStatus = DiskStatus.Ok,
        });

        Assert.Equal("—", _viewModel.CpuTemperatureText);
        Assert.Equal("—", _viewModel.GpuTemperatureText);
        Assert.Equal("—", _viewModel.RamLoadText);
        Assert.Equal("6.0 GB", _viewModel.RamDetailText);
        Assert.Equal(AlertLevel.Normal, _viewModel.CpuTemperatureLevel);
        Assert.Equal(AlertLevel.Normal, _viewModel.GpuTemperatureLevel);
        Assert.Equal(AlertLevel.Normal, _viewModel.RamLoadLevel);
        Assert.Equal(AlertLevel.Normal, _viewModel.DiskLevel);
    }

    [Theory]
    [InlineData(DiskStatus.NotFound, "Not found")]
    [InlineData(DiskStatus.NotReady, "Not ready")]
    [InlineData(DiskStatus.Unavailable, "Unavailable")]
    public void ApplyMetrics_WithUnavailableDisk_ShowsStatus(DiskStatus status, string expected)
    {
        _viewModel.ApplyMetrics(new HardwareMetrics { DiskStatus = status });

        Assert.Equal(expected, _viewModel.DiskPrimaryText);
        Assert.Equal("—", _viewModel.DiskSecondaryText);
        Assert.Equal(AlertLevel.Normal, _viewModel.DiskLevel);
    }

    [Fact]
    public void ApplyMetrics_RejectsNullAndRaisesChangeNotifications()
    {
        var changed = new List<string?>();
        _viewModel.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        Assert.Throws<ArgumentNullException>(() => _viewModel.ApplyMetrics(null!));
        _viewModel.ApplyMetrics(new HardwareMetrics());

        Assert.Contains(nameof(MainViewModel.CpuLoadText), changed);
        Assert.Contains(nameof(MainViewModel.CpuLoadLevel), changed);
        Assert.Contains(nameof(MainViewModel.DiskLevel), changed);
        Assert.Contains(nameof(MainViewModel.RamDetailText), changed);
    }

    [Fact]
    public void AllThresholdSetters_UpdateStateNotifyDependentLevelsAndPersist()
    {
        _viewModel.ApplyMetrics(new HardwareMetrics
        {
            CpuLoadPercent = 35,
            CpuTemperatureCelsius = 50,
            GpuLoadPercent = 35,
            GpuTemperatureCelsius = 50,
            MemoryUsedPercent = 35,
            FreeDiskSpacePercent = 15,
            DiskStatus = DiskStatus.Ok,
        });
        var changed = new List<string?>();
        _viewModel.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        _viewModel.CpuLoadWarning = 30;
        _viewModel.CpuLoadCritical = 70;
        _viewModel.CpuTempWarning = 45;
        _viewModel.CpuTempCritical = 75;
        _viewModel.GpuLoadWarning = 30;
        _viewModel.GpuLoadCritical = 70;
        _viewModel.GpuTempWarning = 45;
        _viewModel.GpuTempCritical = 75;
        _viewModel.RamLoadWarning = 30;
        _viewModel.RamLoadCritical = 70;
        _viewModel.DiskFreeWarningPercent = 20;
        _viewModel.DiskFreeCriticalPercent = 10;

        Assert.Equal(AlertLevel.Warning, _viewModel.CpuLoadLevel);
        Assert.Equal(AlertLevel.Warning, _viewModel.CpuTemperatureLevel);
        Assert.Equal(AlertLevel.Warning, _viewModel.GpuLoadLevel);
        Assert.Equal(AlertLevel.Warning, _viewModel.GpuTemperatureLevel);
        Assert.Equal(AlertLevel.Warning, _viewModel.RamLoadLevel);
        Assert.Equal(AlertLevel.Warning, _viewModel.DiskLevel);
        Assert.Contains(nameof(MainViewModel.CpuLoadLevel), changed);
        Assert.Contains(nameof(MainViewModel.CpuTemperatureLevel), changed);
        Assert.Contains(nameof(MainViewModel.GpuLoadLevel), changed);
        Assert.Contains(nameof(MainViewModel.GpuTemperatureLevel), changed);
        Assert.Contains(nameof(MainViewModel.RamLoadLevel), changed);
        Assert.Contains(nameof(MainViewModel.DiskLevel), changed);

        AppSettings saved = _settingsService.LoadSettings();
        Assert.Equal(30, saved.CpuLoadWarning);
        Assert.Equal(70, saved.CpuLoadCritical);
        Assert.Equal(45, saved.CpuTempWarning);
        Assert.Equal(75, saved.CpuTempCritical);
        Assert.Equal(30, saved.GpuLoadWarning);
        Assert.Equal(70, saved.GpuLoadCritical);
        Assert.Equal(45, saved.GpuTempWarning);
        Assert.Equal(75, saved.GpuTempCritical);
        Assert.Equal(30, saved.RamLoadWarning);
        Assert.Equal(70, saved.RamLoadCritical);
        Assert.Equal(20, saved.DiskFreeWarningPercent);
        Assert.Equal(10, saved.DiskFreeCriticalPercent);

        _viewModel.CpuLoadWarning = 30;
        _viewModel.CpuLoadCritical = 70;
        _viewModel.CpuTempWarning = 45;
        _viewModel.CpuTempCritical = 75;
        _viewModel.GpuLoadWarning = 30;
        _viewModel.GpuLoadCritical = 70;
        _viewModel.GpuTempWarning = 45;
        _viewModel.GpuTempCritical = 75;
        _viewModel.RamLoadWarning = 30;
        _viewModel.RamLoadCritical = 70;
        _viewModel.DiskFreeWarningPercent = 20;
        _viewModel.DiskFreeCriticalPercent = 10;
    }

    [Fact]
    public void UpdateInterval_RejectsNonPositiveValuesAndPersistsValidValues()
    {
        _viewModel.UpdateInterval = 0;
        _viewModel.UpdateInterval = -100;
        Assert.Equal(1000, _viewModel.UpdateInterval);
        Assert.Equal(1000, _settingsService.LoadSettings().UpdateInterval);

        _viewModel.UpdateInterval = 1250;
        Assert.Equal(1250, _viewModel.UpdateInterval);
        Assert.Equal(1250, _settingsService.LoadSettings().UpdateInterval);

        _viewModel.UpdateInterval = 1250;
        Assert.Equal(1250, _viewModel.UpdateInterval);
    }

    [Fact]
    public void MonitorDrive_UpdatesHeaderPersistsAndRejectsWhitespace()
    {
        _viewModel.MonitorDrive = "D:\\";

        Assert.Equal("D:\\", _viewModel.MonitorDrive);
        Assert.Equal("DISK", _viewModel.DiskHeader);
        Assert.Equal("D:\\", _settingsService.LoadSettings().MonitorDrive);

        _viewModel.MonitorDrive = "   ";
        _viewModel.MonitorDrive = "D:\\";
        Assert.Equal("D:\\", _viewModel.MonitorDrive);
    }

    [Fact]
    public void SaveWindowPosition_PersistsFiniteCoordinatesAndIgnoresInvalidOnes()
    {
        _viewModel.SaveWindowPosition(-1920, 120.5);

        Assert.Equal(-1920, _viewModel.WindowLeft);
        Assert.Equal(120.5, _viewModel.WindowTop);
        AppSettings loaded = _settingsService.LoadSettings();
        Assert.Equal(-1920, loaded.WindowLeft);
        Assert.Equal(120.5, loaded.WindowTop);

        _viewModel.SaveWindowPosition(double.NaN, double.PositiveInfinity);
        Assert.Equal(-1920, _viewModel.WindowLeft);
    }

    [Fact]
    public async Task CheckForUpdatesAsync_WithAvailableUpdate_ShowsInstallAction()
    {
        _coordinator.CheckResult = UpdateCheckResult.Success("1.1.0", Release, true, "Update available.");

        await _viewModel.CheckForUpdatesAsync(userInitiated: false);

        Assert.True(_viewModel.IsUpdateAvailable);
        Assert.True(_viewModel.IsUpdateButtonVisible);
        Assert.False(_viewModel.IsCheckingForUpdates);
        Assert.True(_viewModel.InstallUpdateCommand.CanExecute(null));
        Assert.Contains(Release.TagName, _viewModel.UpdateButtonToolTip);
        Assert.Equal(AlertSeverity.Warning, _viewModel.AlertSeverity);
        Assert.True(_viewModel.HasAlert);
        Assert.True(_viewModel.IsWarningAlert);
        Assert.False(_viewModel.IsErrorAlert);
        Assert.Contains(Release.TagName, _viewModel.AlertMessage);
    }

    [Fact]
    public async Task CheckForUpdatesAsync_NoUpdate_UserInitiated_ShowsUpToDate()
    {
        _coordinator.CheckResult = UpdateCheckResult.Success("1.1.0", Release, false, "You are up to date.");

        await _viewModel.CheckForUpdatesAsync(userInitiated: true);

        Assert.False(_viewModel.IsUpdateAvailable);
        Assert.False(_viewModel.IsUpdateButtonVisible);
        Assert.Equal(AlertSeverity.None, _viewModel.AlertSeverity);
        Assert.False(_viewModel.HasAlert);
        Assert.Equal(string.Empty, _viewModel.AlertMessage);
        Assert.Equal("Check for updates", _viewModel.UpdateButtonToolTip);
        Assert.False(_viewModel.InstallUpdateCommand.CanExecute(null));
    }

    [Fact]
    public async Task CheckForUpdatesAsync_Failure_UserInitiated_ReportsFailureAndKeepsAvailability()
    {
        _coordinator.CheckResult = UpdateCheckResult.Success("1.1.0", Release, true, "Update available.");
        await _viewModel.CheckForUpdatesAsync(userInitiated: false);
        Assert.True(_viewModel.IsUpdateAvailable);

        _coordinator.CheckResult = UpdateCheckResult.Failed("GitHub is unavailable.");
        await _viewModel.CheckForUpdatesAsync(userInitiated: true);

        Assert.True(_viewModel.IsUpdateAvailable);
        Assert.Equal(AlertSeverity.Error, _viewModel.AlertSeverity);
        Assert.True(_viewModel.IsErrorAlert);
        Assert.Contains("Update check failed", _viewModel.AlertMessage);
        Assert.Contains("GitHub is unavailable.", _viewModel.AlertMessage);

        _coordinator.CheckResult = UpdateCheckResult.Success("1.1.0", Release, false, "You are up to date.");
        await _viewModel.CheckForUpdatesAsync(userInitiated: false);
        Assert.False(_viewModel.IsUpdateAvailable);
        Assert.Equal(AlertSeverity.None, _viewModel.AlertSeverity);
    }

    [Fact]
    public async Task CheckForUpdatesAsync_WhenCoordinatorThrows_UserInitiated_ReportsFailure()
    {
        _coordinator.CheckHandler = _ => throw new InvalidOperationException("offline");

        await _viewModel.CheckForUpdatesAsync(userInitiated: true);

        Assert.Equal(AlertSeverity.Error, _viewModel.AlertSeverity);
        Assert.Contains("offline", _viewModel.AlertMessage);
        Assert.False(_viewModel.IsCheckingForUpdates);
    }

    [Fact]
    public async Task CheckForUpdatesAsync_ErrorWithJsonPayload_StripsPayloadFromAlertMessage()
    {
        _coordinator.CheckResult = UpdateCheckResult.Failed(
            "GitHub Releases request failed with status 404 (Not Found). {\"message\":\"Not Found\"}");

        await _viewModel.CheckForUpdatesAsync(userInitiated: false);

        Assert.Equal(AlertSeverity.Error, _viewModel.AlertSeverity);
        Assert.Equal(
            "Update check failed: GitHub Releases request failed with status 404 (Not Found).",
            _viewModel.AlertMessage);
    }

    [Fact]
    public async Task CheckForUpdatesAsync_LongError_TruncatesAlertMessage()
    {
        _coordinator.CheckResult = UpdateCheckResult.Failed(new string('x', 400));

        await _viewModel.CheckForUpdatesAsync(userInitiated: false);

        Assert.Equal(AlertSeverity.Error, _viewModel.AlertSeverity);
        Assert.True(_viewModel.AlertMessage.Length < 250);
        Assert.EndsWith("…", _viewModel.AlertMessage);
    }

    [Fact]
    public async Task CheckForUpdatesAsync_WhileCheckIsRunning_IgnoresSecondCheck()
    {
        var started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var gate = new TaskCompletionSource<UpdateCheckResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        _coordinator.CheckHandler = _ =>
        {
            started.TrySetResult(true);
            return gate.Task;
        };

        Task first = _viewModel.CheckForUpdatesAsync(userInitiated: true);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(_viewModel.IsCheckingForUpdates);

        await _viewModel.CheckForUpdatesAsync(userInitiated: true);
        Assert.Equal(1, _coordinator.CheckCalls);

        gate.SetResult(UpdateCheckResult.Success("1.1.0", Release, false, "You are up to date."));
        await first;
        Assert.False(_viewModel.IsCheckingForUpdates);
    }

    [Fact]
    public async Task InstallUpdateCommand_DownloadsSuccessfullyAndRaisesRestartEvent()
    {
        _coordinator.CheckResult = UpdateCheckResult.Success("1.1.0", Release, true, "Update available.");
        await _viewModel.CheckForUpdatesAsync(userInitiated: false);
        var restarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _viewModel.UpdateReadyToRestart += (_, _) => restarted.TrySetResult(true);
        _coordinator.OperationHandler = async (progress, _) =>
        {
            progress?.Report(0.5);
            await Task.Yield();
            return UpdateOperationResult.Success();
        };

        _viewModel.InstallUpdateCommand.Execute(null);
        await restarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await WaitUntilAsync(() => !_viewModel.IsUpdateBusy);

        Assert.Equal(1, _coordinator.OperationCalls);
        Assert.False(_viewModel.IsUpdateAvailable);
        Assert.Equal(AlertSeverity.Warning, _viewModel.AlertSeverity);
        Assert.Contains("Restarting to install", _viewModel.AlertMessage);
        Assert.Equal("Check for updates", _viewModel.UpdateButtonToolTip);
    }

    [Fact]
    public async Task InstallUpdateCommand_WhenOperationFails_ShowsFailureAndAllowsRetry()
    {
        _coordinator.CheckResult = UpdateCheckResult.Success("1.1.0", Release, true, "Update available.");
        await _viewModel.CheckForUpdatesAsync(userInitiated: false);
        _coordinator.OperationResult = UpdateOperationResult.Failed("download failed");

        _viewModel.InstallUpdateCommand.Execute(null);
        await WaitUntilAsync(() => _coordinator.OperationCalls == 1 && !_viewModel.IsUpdateBusy);

        Assert.Equal(AlertSeverity.Error, _viewModel.AlertSeverity);
        Assert.Contains("Update failed", _viewModel.AlertMessage);
        Assert.Contains("download failed", _viewModel.AlertMessage);
        Assert.True(_viewModel.IsUpdateButtonVisible);
        Assert.True(_viewModel.IsUpdateAvailable);
        Assert.True(_viewModel.InstallUpdateCommand.CanExecute(null));

        _coordinator.OperationResult = UpdateOperationResult.Success();
        _viewModel.InstallUpdateCommand.Execute(null);
        await WaitUntilAsync(() => _coordinator.OperationCalls == 2 && !_viewModel.IsUpdateBusy);
        Assert.False(_viewModel.IsUpdateAvailable);
        Assert.Equal(AlertSeverity.Warning, _viewModel.AlertSeverity);
        Assert.Contains("Restarting to install", _viewModel.AlertMessage);
    }

    [Fact]
    public async Task InstallUpdateCommand_WhenCoordinatorThrows_ShowsFailure()
    {
        _coordinator.CheckResult = UpdateCheckResult.Success("1.1.0", Release, true, "Update available.");
        await _viewModel.CheckForUpdatesAsync(userInitiated: false);
        _coordinator.OperationHandler = (_, _) => throw new InvalidOperationException("helper failed");

        _viewModel.InstallUpdateCommand.Execute(null);
        await WaitUntilAsync(() => _coordinator.OperationCalls == 1 && !_viewModel.IsUpdateBusy);

        Assert.Equal(AlertSeverity.Error, _viewModel.AlertSeverity);
        Assert.Contains("helper failed", _viewModel.AlertMessage);
        Assert.True(_viewModel.IsUpdateAvailable);
    }

    [Fact]
    public void InstallUpdateCommand_WithoutAvailableUpdate_CannotExecute()
    {
        _viewModel.InstallUpdateCommand.Execute(null);

        Assert.Equal(0, _coordinator.OperationCalls);
        Assert.False(_viewModel.InstallUpdateCommand.CanExecute(null));
    }

    [Fact]
    public async Task Start_ImmediatelyReadsMetricsAndDisposeStopsTimers()
    {
        _monitor.Metrics = new HardwareMetrics
        {
            CpuLoadPercent = 25,
            FreeDiskSpacePercent = 50,
            DiskStatus = DiskStatus.Ok,
        };

        _viewModel.Start();
        _viewModel.Start();

        await WaitUntilAsync(() => _viewModel.CpuLoadText == "25%");
        Assert.True(_monitor.ReadCalls >= 1);

        _viewModel.UpdateInterval = 500;
        _viewModel.Dispose();
        _viewModel.Dispose();
        Assert.Equal(500, _viewModel.UpdateInterval);
    }

    [Fact]
    public void SectionVisibility_TogglesPersistAndUpdateDividerState()
    {
        Assert.True(_viewModel.IsCpuVisible);
        Assert.True(_viewModel.IsGpuVisible);
        Assert.True(_viewModel.IsRamVisible);
        Assert.True(_viewModel.IsDiskVisible);
        Assert.True(_viewModel.IsCpuDividerVisible);
        Assert.True(_viewModel.IsGpuDividerVisible);
        Assert.True(_viewModel.IsRamDividerVisible);

        _viewModel.IsGpuVisible = false;
        Assert.True(_viewModel.IsCpuDividerVisible);
        Assert.False(_viewModel.IsGpuDividerVisible);
        Assert.True(_viewModel.IsRamDividerVisible);
        Assert.False(_settingsService.LoadSettings().ShowGpu);

        _viewModel.IsRamVisible = false;
        Assert.True(_viewModel.IsCpuDividerVisible);
        Assert.False(_viewModel.IsRamDividerVisible);
        Assert.False(_settingsService.LoadSettings().ShowRam);

        _viewModel.IsDiskVisible = false;
        Assert.False(_viewModel.IsCpuDividerVisible);
        Assert.False(_settingsService.LoadSettings().ShowDisk);

        _viewModel.IsCpuVisible = false;
        Assert.False(_viewModel.IsCpuDividerVisible);
        Assert.False(_viewModel.IsGpuDividerVisible);
        Assert.False(_viewModel.IsRamDividerVisible);
        Assert.False(_settingsService.LoadSettings().ShowCpu);

        _viewModel.IsCpuVisible = true;
        _viewModel.IsDiskVisible = true;
        Assert.True(_viewModel.IsCpuDividerVisible);
        Assert.False(_viewModel.IsGpuDividerVisible);
        Assert.False(_viewModel.IsRamDividerVisible);

        _viewModel.IsGpuVisible = true;
        _viewModel.IsRamVisible = true;
        Assert.True(_viewModel.IsCpuDividerVisible);
        Assert.True(_viewModel.IsGpuDividerVisible);
        Assert.True(_viewModel.IsRamDividerVisible);
        Assert.True(_settingsService.LoadSettings().ShowGpu);
        Assert.True(_settingsService.LoadSettings().ShowRam);
        Assert.True(_settingsService.LoadSettings().ShowCpu);
        Assert.True(_settingsService.LoadSettings().ShowDisk);
    }

    [Fact]
    public void DockToTaskbar_DefaultsToTrueAndCanBeDisabledAndPersisted()
    {
        Assert.True(_viewModel.DockToTaskbar);

        _viewModel.DockToTaskbar = false;

        Assert.False(_viewModel.DockToTaskbar);
        Assert.False(_settingsService.LoadSettings().DockToTaskbar);

        _viewModel.DockToTaskbar = false;
        _viewModel.DockToTaskbar = true;
        Assert.True(_viewModel.DockToTaskbar);
        Assert.True(_settingsService.LoadSettings().DockToTaskbar);
    }

    [Fact]
    public void TaskbarPlacement_DefaultsToLeftExposesAllOptionsAndPersists()
    {
        Assert.Equal(TaskbarPlacement.Left, _viewModel.TaskbarPlacement);
        Assert.Equal(
            new[] { TaskbarPlacement.Left, TaskbarPlacement.Center, TaskbarPlacement.Right },
            _viewModel.TaskbarPlacementOptions);

        _viewModel.TaskbarPlacement = TaskbarPlacement.Center;
        Assert.Equal(TaskbarPlacement.Center, _settingsService.LoadSettings().TaskbarPlacement);

        _viewModel.TaskbarPlacement = TaskbarPlacement.Center;
        _viewModel.TaskbarPlacement = TaskbarPlacement.Right;
        Assert.Equal(TaskbarPlacement.Right, _viewModel.TaskbarPlacement);
        Assert.Equal(TaskbarPlacement.Right, _settingsService.LoadSettings().TaskbarPlacement);

        _viewModel.TaskbarPlacement = TaskbarPlacement.Left;
        Assert.Equal(TaskbarPlacement.Left, _viewModel.TaskbarPlacement);
        Assert.Equal(TaskbarPlacement.Left, _settingsService.LoadSettings().TaskbarPlacement);
    }

    [Fact]
    public void Constructor_WithPendingUpdateFailure_ShowsErrorAlertAndCleansHelperDirectory()
    {
        UpdateResultStore store = CreateUpdateResultStore();
        string helperDirectory = UpdateHelperDirectory.Create(Path.GetTempPath());
        File.WriteAllText(Path.Combine(helperDirectory, "helper.txt"), "content");
        store.Save(new UpdateOutcome(false, "Access denied.", helperDirectory));

        using var viewModel = new MainViewModel(
            _settingsService,
            _monitor,
            _coordinator,
            store,
            MsOptions.Create(new UpdateBehaviorOptions()),
            NullLogger<MainViewModel>.Instance);

        Assert.Equal(AlertSeverity.Error, viewModel.AlertSeverity);
        Assert.True(viewModel.HasAlert);
        Assert.True(viewModel.IsErrorAlert);
        Assert.Contains("Update failed", viewModel.AlertMessage);
        Assert.Contains("Access denied.", viewModel.AlertMessage);
        Assert.Null(store.TakeResult());
        Assert.False(Directory.Exists(helperDirectory));
    }

    [Fact]
    public async Task Constructor_WithPendingUpdateFailure_AutomaticNoUpdateCheckPreservesErrorUntilUserAcknowledges()
    {
        UpdateResultStore store = CreateUpdateResultStore();
        store.Save(new UpdateOutcome(false, "Access denied."));
        using var viewModel = new MainViewModel(
            _settingsService,
            _monitor,
            _coordinator,
            store,
            MsOptions.Create(new UpdateBehaviorOptions()),
            NullLogger<MainViewModel>.Instance);
        _coordinator.CheckResult = UpdateCheckResult.Success("1.1.0", Release, false, "You are up to date.");

        await viewModel.CheckForUpdatesAsync(userInitiated: false);
        Assert.Equal(AlertSeverity.Error, viewModel.AlertSeverity);
        Assert.Contains("Access denied.", viewModel.AlertMessage);

        await viewModel.CheckForUpdatesAsync(userInitiated: true);
        Assert.Equal(AlertSeverity.None, viewModel.AlertSeverity);
        Assert.False(viewModel.HasAlert);
    }

    [Fact]
    public void Constructor_IgnoresSuccessfulPendingUpdateOutcome()
    {
        UpdateResultStore store = CreateUpdateResultStore();
        store.Save(new UpdateOutcome(true, "Installed."));

        using var viewModel = new MainViewModel(
            _settingsService,
            _monitor,
            _coordinator,
            store,
            MsOptions.Create(new UpdateBehaviorOptions()),
            NullLogger<MainViewModel>.Instance);

        Assert.Equal(AlertSeverity.None, viewModel.AlertSeverity);
        Assert.False(viewModel.HasAlert);
    }

    [Fact]
    public void ThresholdSetters_RejectInvalidValuesWithInlineErrorAndKeepSavedSettings()
    {
        Assert.False(_viewModel.HasThresholdError);
        Assert.Equal(string.Empty, _viewModel.ThresholdError);

        _viewModel.CpuLoadWarning = 101;
        Assert.Equal(50, _viewModel.CpuLoadWarning);
        Assert.True(_viewModel.HasThresholdError);
        Assert.Contains("CPU load threshold must be between 0 and 100.", _viewModel.ThresholdError);

        _viewModel.CpuLoadWarning = 80;
        Assert.Equal(50, _viewModel.CpuLoadWarning);
        Assert.Contains("CPU load warning must be less than critical.", _viewModel.ThresholdError);

        _viewModel.CpuLoadCritical = 40;
        Assert.Equal(80, _viewModel.CpuLoadCritical);
        Assert.Contains("less than critical", _viewModel.ThresholdError);

        _viewModel.CpuTempWarning = 80;
        Assert.Equal(60, _viewModel.CpuTempWarning);
        Assert.Contains("CPU temperature warning must be less than critical.", _viewModel.ThresholdError);

        _viewModel.CpuTempCritical = 40;
        Assert.Equal(80, _viewModel.CpuTempCritical);
        Assert.Contains("CPU temperature", _viewModel.ThresholdError);

        _viewModel.GpuLoadWarning = 90;
        Assert.Equal(50, _viewModel.GpuLoadWarning);
        Assert.Contains("GPU load warning must be less than critical.", _viewModel.ThresholdError);

        _viewModel.GpuLoadCritical = -1;
        Assert.Equal(80, _viewModel.GpuLoadCritical);
        Assert.Contains("GPU load threshold must be between 0 and 100.", _viewModel.ThresholdError);

        _viewModel.GpuTempWarning = 80;
        Assert.Equal(60, _viewModel.GpuTempWarning);
        Assert.Contains("GPU temperature warning must be less than critical.", _viewModel.ThresholdError);

        _viewModel.GpuTempCritical = 30;
        Assert.Equal(80, _viewModel.GpuTempCritical);
        Assert.Contains("GPU temperature", _viewModel.ThresholdError);

        _viewModel.RamLoadWarning = 85;
        Assert.Equal(50, _viewModel.RamLoadWarning);
        Assert.Contains("RAM load warning must be less than critical.", _viewModel.ThresholdError);

        _viewModel.RamLoadCritical = 20;
        Assert.Equal(80, _viewModel.RamLoadCritical);
        Assert.Contains("RAM load", _viewModel.ThresholdError);

        _viewModel.DiskFreeWarningPercent = 5;
        Assert.Equal(10, _viewModel.DiskFreeWarningPercent);
        Assert.Contains("Disk free space warning must be greater than critical.", _viewModel.ThresholdError);

        _viewModel.DiskFreeCriticalPercent = 20;
        Assert.Equal(5, _viewModel.DiskFreeCriticalPercent);
        Assert.Contains("Disk free space", _viewModel.ThresholdError);

        _viewModel.DiskFreeWarningPercent = double.NaN;
        Assert.Equal(10, _viewModel.DiskFreeWarningPercent);
        Assert.Contains("Disk free space threshold must be between 0 and 100.", _viewModel.ThresholdError);

        AppSettings saved = _settingsService.LoadSettings();
        Assert.Equal(50, saved.CpuLoadWarning);
        Assert.Equal(80, saved.CpuLoadCritical);
        Assert.Equal(60, saved.CpuTempWarning);
        Assert.Equal(80, saved.CpuTempCritical);
        Assert.Equal(50, saved.GpuLoadWarning);
        Assert.Equal(80, saved.GpuLoadCritical);
        Assert.Equal(60, saved.GpuTempWarning);
        Assert.Equal(80, saved.GpuTempCritical);
        Assert.Equal(50, saved.RamLoadWarning);
        Assert.Equal(80, saved.RamLoadCritical);
        Assert.Equal(10, saved.DiskFreeWarningPercent);
        Assert.Equal(5, saved.DiskFreeCriticalPercent);

        _viewModel.CpuLoadWarning = 45;
        Assert.False(_viewModel.HasThresholdError);
        Assert.Equal(string.Empty, _viewModel.ThresholdError);
        Assert.Equal(45, _viewModel.CpuLoadWarning);
    }

    [Fact]
    public void Constructor_RejectsNullDependencies()
    {
        IOptions<UpdateBehaviorOptions> options = MsOptions.Create(new UpdateBehaviorOptions());
        var logger = NullLogger<MainViewModel>.Instance;

        Assert.Throws<ArgumentNullException>(() =>
            new MainViewModel(null!, _monitor, _coordinator, _updateResultStore, options, logger));
        Assert.Throws<ArgumentNullException>(() =>
            new MainViewModel(_settingsService, null!, _coordinator, _updateResultStore, options, logger));
        Assert.Throws<ArgumentNullException>(() =>
            new MainViewModel(_settingsService, _monitor, null!, _updateResultStore, options, logger));
        Assert.Throws<ArgumentNullException>(() =>
            new MainViewModel(_settingsService, _monitor, _coordinator, null!, options, logger));
        Assert.Throws<ArgumentNullException>(() =>
            new MainViewModel(_settingsService, _monitor, _coordinator, _updateResultStore, null!, logger));
        Assert.Throws<ArgumentNullException>(() =>
            new MainViewModel(_settingsService, _monitor, _coordinator, _updateResultStore, options, null!));
    }

    public void Dispose()
    {
        _viewModel.Dispose();
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private UpdateResultStore CreateUpdateResultStore() =>
        new(
            MsOptions.Create(new StorageOptions { UpdateResultFile = Path.Combine(_directory, "update-result.json") }),
            NullLogger<UpdateResultStore>.Instance);

    private static async Task WaitUntilAsync(Func<bool> condition, int timeoutMilliseconds = 5000)
    {
        DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMilliseconds);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException("The expected asynchronous state was not reached in time.");
            }

            await Task.Delay(10);
        }
    }
}
