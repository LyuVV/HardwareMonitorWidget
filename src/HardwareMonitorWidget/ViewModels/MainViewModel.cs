using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using System.Windows.Threading;
using AppUp;
using HardwareMonitorWidget.Domain;
using HardwareMonitorWidget.Models;
using HardwareMonitorWidget.Options;
using HardwareMonitorWidget.Services;
using HardwareMonitorWidget.Updating;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HardwareMonitorWidget.ViewModels;

public sealed class MainViewModel : ObservableObject, IDisposable
{
    private readonly SettingsService _settingsService;
    private readonly IHardwareMonitorService _monitorService;
    private readonly IUpdateCoordinator _updateCoordinator;
    private readonly UpdateBehaviorOptions _updateOptions;
    private readonly ILogger<MainViewModel> _logger;
    private readonly UpdateResultStore _updateResultStore;
    private readonly AppSettings _appSettings;
    private readonly DispatcherTimer _updateTimer;
    private readonly AsyncRelayCommand _installUpdateCommand;
    private readonly AsyncRelayCommand _checkForUpdatesCommand;

    private DispatcherTimer? _startupUpdateTimer;
    private DispatcherTimer? _periodicUpdateTimer;
    private CancellationTokenSource? _lifetimeCts;
    private bool _isStarted;
    private bool _isPolling;
    private bool _isCheckingForUpdates;
    private bool _isUpdateBusy;
    private bool _isUpdateAvailable;
    private string _availableVersion = string.Empty;
    private AlertSeverity _alertSeverity = AlertSeverity.None;
    private string _alertMessage = string.Empty;
    private string _thresholdError = string.Empty;
    private bool _hasUnacknowledgedUpdateFailure;

    private bool _hasMetrics;
    private double _cpuLoadPercent;
    private double? _cpuTemperatureCelsius;
    private double _gpuLoadPercent;
    private double? _gpuTemperatureCelsius;
    private double? _memoryUsedPercent;
    private double? _memoryUsedGb;
    private double? _memoryTotalGb;
    private double _freeDiskGb;
    private double _freeDiskPercent;
    private DiskStatus _diskStatus = DiskStatus.NotFound;

    public MainViewModel(
        SettingsService settingsService,
        IHardwareMonitorService monitorService,
        IUpdateCoordinator updateCoordinator,
        UpdateResultStore updateResultStore,
        IOptions<UpdateBehaviorOptions> updateOptions,
        ILogger<MainViewModel> logger)
    {
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        _monitorService = monitorService ?? throw new ArgumentNullException(nameof(monitorService));
        _updateCoordinator = updateCoordinator ?? throw new ArgumentNullException(nameof(updateCoordinator));
        _updateResultStore = updateResultStore ?? throw new ArgumentNullException(nameof(updateResultStore));
        _updateOptions = updateOptions?.Value ?? throw new ArgumentNullException(nameof(updateOptions));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _appSettings = _settingsService.LoadSettings();

        UpdateOutcome? pendingOutcome = _updateResultStore.TakeResult();
        if (pendingOutcome is { Succeeded: false })
        {
            _logger.LogWarning("The previous update failed: {Message}", pendingOutcome.Message);
            _hasUnacknowledgedUpdateFailure = true;
            SetAlert(AlertSeverity.Error, FormatAlertMessage("Update failed", pendingOutcome.Message));
            if (pendingOutcome.HelperDirectory is not null)
            {
                UpdateHelperDirectory.TryDelete(
                    pendingOutcome.HelperDirectory,
                    Path.GetTempPath(),
                    _logger);
            }
        }

        AvailableDrives = new ObservableCollection<string>();
        LoadAvailableDrives();

        _installUpdateCommand = new AsyncRelayCommand(
            InstallUpdateAsync,
            () => IsUpdateAvailable && !IsUpdateBusy);
        _checkForUpdatesCommand = new AsyncRelayCommand(
            () => CheckForUpdatesAsync(userInitiated: true),
            () => !IsCheckingForUpdates && !IsUpdateBusy);
        _updateTimer = new DispatcherTimer(DispatcherPriority.Normal)
        {
            Interval = TimeSpan.FromMilliseconds(Math.Max(1, UpdateInterval)),
        };
        _updateTimer.Tick += OnUpdateTimerTick;
    }

    public event EventHandler? UpdateReadyToRestart;

    public ObservableCollection<string> AvailableDrives { get; }

    public ICommand InstallUpdateCommand => _installUpdateCommand;

    public ICommand CheckForUpdatesCommand => _checkForUpdatesCommand;

    public string CpuLoadText => _hasMetrics
        ? Format($"{Math.Ceiling(_cpuLoadPercent):0}%")
        : "—";

    public string CpuTemperatureText => _hasMetrics && _cpuTemperatureCelsius is { } temperature
        ? Format($"{temperature:0}°C")
        : "—";

    public string GpuLoadText => _hasMetrics
        ? Format($"{Math.Ceiling(_gpuLoadPercent):0}%")
        : "—";

    public string GpuTemperatureText => _hasMetrics && _gpuTemperatureCelsius is { } temperature
        ? Format($"{temperature:0}°C")
        : "—";

    public string RamLoadText => _hasMetrics && _memoryUsedPercent is { } percent
        ? Format($"{Math.Ceiling(percent):0}%")
        : "—";

    public string RamDetailText => _hasMetrics && _memoryUsedGb is { } used
        ? _memoryTotalGb is { } total && total > 0
            ? Format($"{used:F1}/{total:F1} GB")
            : Format($"{used:F1} GB")
        : "—";

    public string DiskHeader => "DISK";

    public string DiskPrimaryText
    {
        get
        {
            if (!_hasMetrics)
            {
                return "—";
            }

            return _diskStatus switch
            {
                DiskStatus.Ok => Format($"{_freeDiskGb:F1} GB"),
                DiskStatus.NotReady => "Not ready",
                DiskStatus.NotFound => "Not found",
                _ => "Unavailable",
            };
        }
    }

    public string DiskSecondaryText => _hasMetrics && _diskStatus == DiskStatus.Ok
        ? Format($"{MonitorDrive} · {_freeDiskPercent:F1}% free")
        : "—";

    public AlertLevel CpuLoadLevel => _hasMetrics
        ? ThresholdEvaluator.ForHigherIsWorse(_cpuLoadPercent, CpuLoadWarning, CpuLoadCritical)
        : AlertLevel.Normal;

    public AlertLevel CpuTemperatureLevel => _hasMetrics && _cpuTemperatureCelsius is { } temperature
        ? ThresholdEvaluator.ForHigherIsWorse(temperature, CpuTempWarning, CpuTempCritical)
        : AlertLevel.Normal;

    public AlertLevel GpuLoadLevel => _hasMetrics
        ? ThresholdEvaluator.ForHigherIsWorse(_gpuLoadPercent, GpuLoadWarning, GpuLoadCritical)
        : AlertLevel.Normal;

    public AlertLevel GpuTemperatureLevel => _hasMetrics && _gpuTemperatureCelsius is { } temperature
        ? ThresholdEvaluator.ForHigherIsWorse(temperature, GpuTempWarning, GpuTempCritical)
        : AlertLevel.Normal;

    public AlertLevel RamLoadLevel => _hasMetrics && _memoryUsedPercent is { } percent
        ? ThresholdEvaluator.ForHigherIsWorse(percent, RamLoadWarning, RamLoadCritical)
        : AlertLevel.Normal;

    public AlertLevel DiskLevel => _hasMetrics && _diskStatus == DiskStatus.Ok
        ? ThresholdEvaluator.ForLowerIsWorse(_freeDiskPercent, DiskFreeWarningPercent, DiskFreeCriticalPercent)
        : AlertLevel.Normal;

    public double? WindowLeft => _appSettings.WindowLeft;

    public double? WindowTop => _appSettings.WindowTop;

    public int UpdateInterval
    {
        get => _appSettings.UpdateInterval;
        set
        {
            if (value <= 0)
            {
                _logger.LogWarning("Ignoring non-positive update interval {Value}.", value);
                OnPropertyChanged();
                return;
            }

            if (_appSettings.UpdateInterval == value)
            {
                return;
            }

            _appSettings.UpdateInterval = value;
            OnPropertyChanged();
            if (_isStarted)
            {
                _updateTimer.Interval = TimeSpan.FromMilliseconds(value);
            }

            SaveSettings();
        }
    }

    public string MonitorDrive
    {
        get => _appSettings.MonitorDrive;
        set
        {
            if (string.IsNullOrWhiteSpace(value) || string.Equals(_appSettings.MonitorDrive, value, StringComparison.Ordinal))
            {
                OnPropertyChanged();
                return;
            }

            _appSettings.MonitorDrive = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DiskHeader));
            OnPropertyChanged(nameof(DiskSecondaryText));
            SaveSettings();
        }
    }

    public int CpuLoadWarning
    {
        get => _appSettings.CpuLoadWarning;
        set
        {
            if (_appSettings.CpuLoadWarning == value) return;
            if (!TryValidateThreshold("CPU load", value, _appSettings.CpuLoadCritical, isWarning: true, ascending: true))
            {
                OnPropertyChanged();
                return;
            }

            _appSettings.CpuLoadWarning = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CpuLoadLevel));
            SaveSettings();
        }
    }

    public int CpuLoadCritical
    {
        get => _appSettings.CpuLoadCritical;
        set
        {
            if (_appSettings.CpuLoadCritical == value) return;
            if (!TryValidateThreshold("CPU load", value, _appSettings.CpuLoadWarning, isWarning: false, ascending: true))
            {
                OnPropertyChanged();
                return;
            }

            _appSettings.CpuLoadCritical = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CpuLoadLevel));
            SaveSettings();
        }
    }

    public int CpuTempWarning
    {
        get => _appSettings.CpuTempWarning;
        set
        {
            if (_appSettings.CpuTempWarning == value) return;
            if (!TryValidateThreshold("CPU temperature", value, _appSettings.CpuTempCritical, isWarning: true, ascending: true))
            {
                OnPropertyChanged();
                return;
            }

            _appSettings.CpuTempWarning = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CpuTemperatureLevel));
            SaveSettings();
        }
    }

    public int CpuTempCritical
    {
        get => _appSettings.CpuTempCritical;
        set
        {
            if (_appSettings.CpuTempCritical == value) return;
            if (!TryValidateThreshold("CPU temperature", value, _appSettings.CpuTempWarning, isWarning: false, ascending: true))
            {
                OnPropertyChanged();
                return;
            }

            _appSettings.CpuTempCritical = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CpuTemperatureLevel));
            SaveSettings();
        }
    }

    public int GpuLoadWarning
    {
        get => _appSettings.GpuLoadWarning;
        set
        {
            if (_appSettings.GpuLoadWarning == value) return;
            if (!TryValidateThreshold("GPU load", value, _appSettings.GpuLoadCritical, isWarning: true, ascending: true))
            {
                OnPropertyChanged();
                return;
            }

            _appSettings.GpuLoadWarning = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(GpuLoadLevel));
            SaveSettings();
        }
    }

    public int GpuLoadCritical
    {
        get => _appSettings.GpuLoadCritical;
        set
        {
            if (_appSettings.GpuLoadCritical == value) return;
            if (!TryValidateThreshold("GPU load", value, _appSettings.GpuLoadWarning, isWarning: false, ascending: true))
            {
                OnPropertyChanged();
                return;
            }

            _appSettings.GpuLoadCritical = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(GpuLoadLevel));
            SaveSettings();
        }
    }

    public int GpuTempWarning
    {
        get => _appSettings.GpuTempWarning;
        set
        {
            if (_appSettings.GpuTempWarning == value) return;
            if (!TryValidateThreshold("GPU temperature", value, _appSettings.GpuTempCritical, isWarning: true, ascending: true))
            {
                OnPropertyChanged();
                return;
            }

            _appSettings.GpuTempWarning = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(GpuTemperatureLevel));
            SaveSettings();
        }
    }

    public int GpuTempCritical
    {
        get => _appSettings.GpuTempCritical;
        set
        {
            if (_appSettings.GpuTempCritical == value) return;
            if (!TryValidateThreshold("GPU temperature", value, _appSettings.GpuTempWarning, isWarning: false, ascending: true))
            {
                OnPropertyChanged();
                return;
            }

            _appSettings.GpuTempCritical = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(GpuTemperatureLevel));
            SaveSettings();
        }
    }

    public int RamLoadWarning
    {
        get => _appSettings.RamLoadWarning;
        set
        {
            if (_appSettings.RamLoadWarning == value) return;
            if (!TryValidateThreshold("RAM load", value, _appSettings.RamLoadCritical, isWarning: true, ascending: true))
            {
                OnPropertyChanged();
                return;
            }

            _appSettings.RamLoadWarning = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(RamLoadLevel));
            SaveSettings();
        }
    }

    public int RamLoadCritical
    {
        get => _appSettings.RamLoadCritical;
        set
        {
            if (_appSettings.RamLoadCritical == value) return;
            if (!TryValidateThreshold("RAM load", value, _appSettings.RamLoadWarning, isWarning: false, ascending: true))
            {
                OnPropertyChanged();
                return;
            }

            _appSettings.RamLoadCritical = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(RamLoadLevel));
            SaveSettings();
        }
    }

    public double DiskFreeWarningPercent
    {
        get => _appSettings.DiskFreeWarningPercent;
        set
        {
            if (_appSettings.DiskFreeWarningPercent.Equals(value)) return;
            if (!TryValidateThreshold("Disk free space", value, _appSettings.DiskFreeCriticalPercent, isWarning: true, ascending: false))
            {
                OnPropertyChanged();
                return;
            }

            _appSettings.DiskFreeWarningPercent = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DiskLevel));
            SaveSettings();
        }
    }

    public double DiskFreeCriticalPercent
    {
        get => _appSettings.DiskFreeCriticalPercent;
        set
        {
            if (_appSettings.DiskFreeCriticalPercent.Equals(value)) return;
            if (!TryValidateThreshold("Disk free space", value, _appSettings.DiskFreeWarningPercent, isWarning: false, ascending: false))
            {
                OnPropertyChanged();
                return;
            }

            _appSettings.DiskFreeCriticalPercent = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DiskLevel));
            SaveSettings();
        }
    }

    public string ThresholdError => _thresholdError;

    public bool HasThresholdError => _thresholdError.Length > 0;

    public bool IsCpuVisible
    {
        get => _appSettings.ShowCpu;
        set
        {
            if (_appSettings.ShowCpu == value) return;
            _appSettings.ShowCpu = value;
            NotifySectionProperties();
            SaveSettings();
        }
    }

    public bool IsGpuVisible
    {
        get => _appSettings.ShowGpu;
        set
        {
            if (_appSettings.ShowGpu == value) return;
            _appSettings.ShowGpu = value;
            NotifySectionProperties();
            SaveSettings();
        }
    }

    public bool IsRamVisible
    {
        get => _appSettings.ShowRam;
        set
        {
            if (_appSettings.ShowRam == value) return;
            _appSettings.ShowRam = value;
            NotifySectionProperties();
            SaveSettings();
        }
    }

    public bool IsDiskVisible
    {
        get => _appSettings.ShowDisk;
        set
        {
            if (_appSettings.ShowDisk == value) return;
            _appSettings.ShowDisk = value;
            NotifySectionProperties();
            SaveSettings();
        }
    }

    public bool IsCpuDividerVisible => IsCpuVisible && (IsGpuVisible || IsRamVisible || IsDiskVisible);

    public bool IsGpuDividerVisible => IsGpuVisible && (IsRamVisible || IsDiskVisible);

    public bool IsRamDividerVisible => IsRamVisible && IsDiskVisible;

    public bool DockToTaskbar
    {
        get => _appSettings.DockToTaskbar;
        set
        {
            if (_appSettings.DockToTaskbar == value) return;
            _appSettings.DockToTaskbar = value;
            OnPropertyChanged();
            SaveSettings();
        }
    }

    public IReadOnlyList<TaskbarPlacement> TaskbarPlacementOptions { get; } = Enum.GetValues<TaskbarPlacement>();

    public TaskbarPlacement TaskbarPlacement
    {
        get => _appSettings.TaskbarPlacement;
        set
        {
            if (_appSettings.TaskbarPlacement == value) return;
            _appSettings.TaskbarPlacement = value;
            OnPropertyChanged();
            SaveSettings();
        }
    }

    public bool IsUpdateAvailable => _isUpdateAvailable;

    public bool IsUpdateBusy => _isUpdateBusy;

    public bool IsCheckingForUpdates => _isCheckingForUpdates;

    public bool IsUpdateButtonVisible => _isUpdateAvailable || _isUpdateBusy;

    public AlertSeverity AlertSeverity => _alertSeverity;

    public bool HasAlert => _alertSeverity != AlertSeverity.None;

    public bool IsErrorAlert => _alertSeverity == AlertSeverity.Error;

    public bool IsWarningAlert => _alertSeverity == AlertSeverity.Warning;

    public string AlertMessage => _alertMessage;

    public string UpdateButtonToolTip
    {
        get
        {
            if (_isUpdateBusy)
            {
                return "Update in progress";
            }

            if (_isUpdateAvailable)
            {
                return string.IsNullOrEmpty(_availableVersion)
                    ? "Update available. Click to download and install."
                    : $"{_availableVersion} is available. Click to download and install.";
            }

            return "Check for updates";
        }
    }

    public void Start()
    {
        if (_isStarted)
        {
            return;
        }

        _isStarted = true;
        _lifetimeCts = new CancellationTokenSource();
        _updateTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(1, UpdateInterval));
        _updateTimer.Start();
        _ = PollAsync();

        if (_updateOptions.CheckOnStartup)
        {
            _startupUpdateTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(Math.Max(0.1, _updateOptions.CheckDelaySeconds)),
            };
            _startupUpdateTimer.Tick += OnStartupUpdateTimerTick;
            _startupUpdateTimer.Start();
        }

        if (_updateOptions.CheckIntervalHours > 0)
        {
            _periodicUpdateTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromHours(Math.Max(0.01, _updateOptions.CheckIntervalHours)),
            };
            _periodicUpdateTimer.Tick += OnPeriodicUpdateTimerTick;
            _periodicUpdateTimer.Start();
        }
    }

    public void ApplyMetrics(HardwareMetrics metrics)
    {
        ArgumentNullException.ThrowIfNull(metrics);

        _cpuLoadPercent = metrics.CpuLoadPercent;
        _cpuTemperatureCelsius = metrics.CpuTemperatureCelsius;
        _gpuLoadPercent = metrics.GpuLoadPercent;
        _gpuTemperatureCelsius = metrics.GpuTemperatureCelsius;
        _memoryUsedPercent = metrics.MemoryUsedPercent;
        _memoryUsedGb = metrics.MemoryUsedGb;
        _memoryTotalGb = metrics.MemoryTotalGb;
        _freeDiskGb = metrics.FreeDiskSpaceGb;
        _freeDiskPercent = metrics.FreeDiskSpacePercent;
        _diskStatus = metrics.DiskStatus;
        _hasMetrics = true;
        NotifyMetricProperties();
    }

    public void SaveWindowPosition(double left, double top)
    {
        if (!double.IsFinite(left) || !double.IsFinite(top))
        {
            return;
        }

        _appSettings.WindowLeft = left;
        _appSettings.WindowTop = top;
        SaveSettings();
    }

    public async Task CheckForUpdatesAsync(bool userInitiated)
    {
        if (_isCheckingForUpdates || _isUpdateBusy)
        {
            return;
        }

        _isCheckingForUpdates = true;
        OnPropertyChanged(nameof(IsCheckingForUpdates));
        _checkForUpdatesCommand.RaiseCanExecuteChanged();
        if (userInitiated)
        {
            _hasUnacknowledgedUpdateFailure = false;
            SetAlert(AlertSeverity.None, string.Empty);
        }

        try
        {
            CancellationToken cancellationToken = _lifetimeCts?.Token ?? CancellationToken.None;
            UpdateCheckResult result = await _updateCoordinator.CheckForUpdatesAsync(cancellationToken);
            if (!result.Succeeded)
            {
                _logger.LogWarning("Update check failed: {Message}", result.Message);
                _hasUnacknowledgedUpdateFailure = false;
                SetAlert(AlertSeverity.Error, FormatAlertMessage("Update check failed", result.Message));
                return;
            }

            if (result.IsUpdateAvailable)
            {
                _availableVersion = result.LatestRelease?.TagName ?? string.Empty;
                SetUpdateAvailable(true);
                _hasUnacknowledgedUpdateFailure = false;
                SetAlert(
                    AlertSeverity.Warning,
                    string.IsNullOrEmpty(_availableVersion)
                        ? "Update available. Click the download button to install it."
                        : $"Update {_availableVersion} is available. Click the download button to install it.");
                return;
            }

            _availableVersion = string.Empty;
            SetUpdateAvailable(false);
            if (!_hasUnacknowledgedUpdateFailure)
            {
                SetAlert(AlertSeverity.None, string.Empty);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Update check failed.");
            _hasUnacknowledgedUpdateFailure = false;
            SetAlert(AlertSeverity.Error, FormatAlertMessage("Update check failed", exception.Message));
        }
        finally
        {
            _isCheckingForUpdates = false;
            OnPropertyChanged(nameof(IsCheckingForUpdates));
            _checkForUpdatesCommand.RaiseCanExecuteChanged();
        }
    }

    public void Dispose()
    {
        _lifetimeCts?.Cancel();
        _updateTimer.Stop();
        if (_startupUpdateTimer is not null)
        {
            _startupUpdateTimer.Stop();
            _startupUpdateTimer.Tick -= OnStartupUpdateTimerTick;
            _startupUpdateTimer = null;
        }

        if (_periodicUpdateTimer is not null)
        {
            _periodicUpdateTimer.Stop();
            _periodicUpdateTimer.Tick -= OnPeriodicUpdateTimerTick;
            _periodicUpdateTimer = null;
        }

        _lifetimeCts?.Dispose();
        _lifetimeCts = null;
        _isStarted = false;
    }

    private async Task InstallUpdateAsync()
    {
        if (_isUpdateBusy || !_isUpdateAvailable)
        {
            return;
        }

        SetUpdateBusy(true);
        SetAlert(AlertSeverity.Warning, "Downloading update… 0%");
        try
        {
            var progress = new Progress<double>(value =>
            {
                if (_isUpdateBusy)
                {
                    SetAlert(
                        AlertSeverity.Warning,
                        FormattableString.Invariant($"Downloading update… {Math.Clamp(value * 100, 0, 100):0}%"));
                }
            });
            UpdateOperationResult result = await _updateCoordinator.DownloadAndInstallAsync(
                progress,
                _lifetimeCts?.Token ?? CancellationToken.None);
            if (!result.Succeeded)
            {
                _logger.LogError("Update failed: {Error}", result.Error);
                SetAlert(AlertSeverity.Error, FormatAlertMessage("Update failed", result.Error));
                return;
            }

            SetUpdateAvailable(false);
            SetAlert(AlertSeverity.Warning, "Update downloaded. Restarting to install it…");
            UpdateReadyToRestart?.Invoke(this, EventArgs.Empty);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Update failed.");
            SetAlert(AlertSeverity.Error, FormatAlertMessage("Update failed", exception.Message));
        }
        finally
        {
            SetUpdateBusy(false);
        }
    }

    private async void OnUpdateTimerTick(object? sender, EventArgs e) => await PollAsync();

    private async void OnStartupUpdateTimerTick(object? sender, EventArgs e)
    {
        if (_startupUpdateTimer is not null)
        {
            _startupUpdateTimer.Stop();
            _startupUpdateTimer.Tick -= OnStartupUpdateTimerTick;
            _startupUpdateTimer = null;
        }

        await CheckForUpdatesAsync(userInitiated: false);
    }

    private async void OnPeriodicUpdateTimerTick(object? sender, EventArgs e) =>
        await CheckForUpdatesAsync(userInitiated: false);

    private async Task PollAsync()
    {
        if (_isPolling)
        {
            return;
        }

        CancellationToken cancellationToken = _lifetimeCts?.Token ?? CancellationToken.None;
        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        _isPolling = true;
        try
        {
            string drive = MonitorDrive;
            HardwareMetrics metrics = await Task.Run(() => _monitorService.Read(drive), cancellationToken);
            if (!cancellationToken.IsCancellationRequested)
            {
                ApplyMetrics(metrics);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Failed to read hardware metrics.");
        }
        finally
        {
            _isPolling = false;
        }
    }

    private void NotifyMetricProperties()
    {
        OnPropertyChanged(nameof(CpuLoadText));
        OnPropertyChanged(nameof(CpuTemperatureText));
        OnPropertyChanged(nameof(GpuLoadText));
        OnPropertyChanged(nameof(GpuTemperatureText));
        OnPropertyChanged(nameof(RamLoadText));
        OnPropertyChanged(nameof(RamDetailText));
        OnPropertyChanged(nameof(DiskPrimaryText));
        OnPropertyChanged(nameof(DiskSecondaryText));
        OnPropertyChanged(nameof(CpuLoadLevel));
        OnPropertyChanged(nameof(CpuTemperatureLevel));
        OnPropertyChanged(nameof(GpuLoadLevel));
        OnPropertyChanged(nameof(GpuTemperatureLevel));
        OnPropertyChanged(nameof(RamLoadLevel));
        OnPropertyChanged(nameof(DiskLevel));
    }

    private void NotifySectionProperties()
    {
        OnPropertyChanged(nameof(IsCpuVisible));
        OnPropertyChanged(nameof(IsGpuVisible));
        OnPropertyChanged(nameof(IsRamVisible));
        OnPropertyChanged(nameof(IsDiskVisible));
        OnPropertyChanged(nameof(IsCpuDividerVisible));
        OnPropertyChanged(nameof(IsGpuDividerVisible));
        OnPropertyChanged(nameof(IsRamDividerVisible));
    }

    private void SetUpdateAvailable(bool value)
    {
        if (_isUpdateAvailable == value)
        {
            return;
        }

        _isUpdateAvailable = value;
        NotifyUpdateButtonProperties();
    }

    private void SetUpdateBusy(bool value)
    {
        if (_isUpdateBusy == value)
        {
            return;
        }

        _isUpdateBusy = value;
        NotifyUpdateButtonProperties();
    }

    private void NotifyUpdateButtonProperties()
    {
        OnPropertyChanged(nameof(IsUpdateAvailable));
        OnPropertyChanged(nameof(IsUpdateBusy));
        OnPropertyChanged(nameof(IsUpdateButtonVisible));
        OnPropertyChanged(nameof(UpdateButtonToolTip));
        _installUpdateCommand.RaiseCanExecuteChanged();
        _checkForUpdatesCommand.RaiseCanExecuteChanged();
    }

    private void SetAlert(AlertSeverity severity, string message)
    {
        if (_alertSeverity == severity && _alertMessage == message)
        {
            return;
        }

        _alertSeverity = severity;
        _alertMessage = message;
        OnPropertyChanged(nameof(AlertSeverity));
        OnPropertyChanged(nameof(HasAlert));
        OnPropertyChanged(nameof(IsErrorAlert));
        OnPropertyChanged(nameof(IsWarningAlert));
        OnPropertyChanged(nameof(AlertMessage));
    }

    private static string FormatAlertMessage(string prefix, string? detail)
    {
        if (string.IsNullOrWhiteSpace(detail))
        {
            return prefix + ".";
        }

        string summary = detail.Trim()
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)[0]
            .Trim();
        int payloadStart = summary.IndexOf('{');
        if (payloadStart > 0)
        {
            summary = summary[..payloadStart].TrimEnd();
        }

        if (summary.Length > 200)
        {
            summary = summary[..200].TrimEnd() + "…";
        }

        return $"{prefix}: {summary}";
    }

    private void SaveSettings()
    {
        _settingsService.SaveSettings(_appSettings);
    }

    private bool TryValidateThreshold(
        string label,
        double value,
        double partnerValue,
        bool isWarning,
        bool ascending)
    {
        if (!double.IsFinite(value) || value < 0 || value > 100)
        {
            SetThresholdError($"{label} threshold must be between 0 and 100.");
            return false;
        }

        bool valid = ascending
            ? isWarning ? value < partnerValue : value > partnerValue
            : isWarning ? value > partnerValue : value < partnerValue;
        if (!valid)
        {
            SetThresholdError(ascending
                ? $"{label} warning must be less than critical."
                : $"{label} warning must be greater than critical.");
            return false;
        }

        ClearThresholdError();
        return true;
    }

    private void SetThresholdError(string message)
    {
        if (_thresholdError == message)
        {
            return;
        }

        _thresholdError = message;
        OnPropertyChanged(nameof(ThresholdError));
        OnPropertyChanged(nameof(HasThresholdError));
    }

    private void ClearThresholdError()
    {
        if (_thresholdError.Length == 0)
        {
            return;
        }

        _thresholdError = string.Empty;
        OnPropertyChanged(nameof(ThresholdError));
        OnPropertyChanged(nameof(HasThresholdError));
    }

    private void LoadAvailableDrives()
    {
        try
        {
            foreach (DriveInfo drive in DriveInfo.GetDrives())
            {
                if (drive.DriveType is DriveType.Fixed or DriveType.Removable or DriveType.Network)
                {
                    AvailableDrives.Add(drive.Name);
                }
            }
        }
        catch (IOException exception)
        {
            _logger.LogWarning(exception, "Failed to enumerate drives.");
        }

        if (!AvailableDrives.Any(drive => string.Equals(drive, MonitorDrive, StringComparison.OrdinalIgnoreCase)))
        {
            AvailableDrives.Add(MonitorDrive);
        }
    }

    private static string Format(FormattableString value) => value.ToString(CultureInfo.InvariantCulture);
}
