using HardwareMonitorWidget.Models;
using HardwareMonitorWidget.Services;

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Timers;
using System.Windows.Media;

namespace HardwareMonitorWidget.ViewModels
{
    public class MainWindowViewModel : INotifyPropertyChanged
    {
        private readonly SettingsService _settingsService;
        private readonly HardwareMonitorService _monitorService;
        private AppSettings _appSettings;
        private Timer _updateTimer;

        private double _cpuLoadValue;
        private double _cpuTempValue;
        private double _gpuLoadValue;
        private double _gpuTempValue;
        private double _freeDiskSpaceGb;
        private double _freeDiskSpacePercent;

        private string _cpuLoad = "0";
        public string CpuLoad
        {
            get => _cpuLoad;
            set
            {
                if (_cpuLoad != value)
                {
                    _cpuLoad = value;
                    OnPropertyChanged();
                }
            }
        }

        private string _cpuTemperature = "0";
        public string CpuTemperature
        {
            get => _cpuTemperature;
            set
            {
                if (_cpuTemperature != value)
                {
                    _cpuTemperature = value;
                    OnPropertyChanged();
                }
            }
        }

        private string _gpuLoad = "0";
        public string GpuLoad
        {
            get => _gpuLoad;
            set
            {
                if (_gpuLoad != value)
                {
                    _gpuLoad = value;
                    OnPropertyChanged();
                }
            }
        }

        private string _gpuTemperature = "0";
        public string GpuTemperature
        {
            get => _gpuTemperature;
            set
            {
                if (_gpuTemperature != value)
                {
                    _gpuTemperature = value;
                    OnPropertyChanged();
                }
            }
        }

        public double FreeDiskSpaceGb
        {
            get => _freeDiskSpaceGb;
            set
            {
                if (!Equals(_freeDiskSpaceGb, value))
                {
                    _freeDiskSpaceGb = value;
                    OnPropertyChanged();
                }
            }
        }

        private int _updateInterval;
        public int UpdateInterval
        {
            get => _updateInterval;
            set
            {
                if (_updateInterval != value)
                {
                    _updateInterval = value;
                    OnPropertyChanged();
                    RestartUpdateTimer();
                    SaveSettings();
                }
            }
        }

        private string _monitorDrive;
        public string MonitorDrive
        {
            get => _monitorDrive;
            set
            {
                if (_monitorDrive != value)
                {
                    _monitorDrive = value;
                    OnPropertyChanged();
                    SaveSettings();
                }
            }
        }

        public ObservableCollection<string> AvailableDrives { get; } = new ObservableCollection<string>();

        private double _windowLeft;
        public double WindowLeft
        {
            get => _windowLeft;
            set
            {
                if (!Equals(_windowLeft, value))
                {
                    _windowLeft = value;
                    OnPropertyChanged();
                }
            }
        }

        private double _windowTop;
        public double WindowTop
        {
            get => _windowTop;
            set
            {
                if (!Equals(_windowTop, value))
                {
                    _windowTop = value;
                    OnPropertyChanged();
                }
            }
        }

        // ── Threshold properties ──

        private int _cpuLoadYellow;
        public int CpuLoadYellow
        {
            get => _cpuLoadYellow;
            set { if (_cpuLoadYellow != value) { _cpuLoadYellow = value; OnPropertyChanged(); OnPropertyChanged(nameof(CpuLoadForeground)); SaveSettings(); } }
        }

        private int _cpuLoadRed;
        public int CpuLoadRed
        {
            get => _cpuLoadRed;
            set { if (_cpuLoadRed != value) { _cpuLoadRed = value; OnPropertyChanged(); OnPropertyChanged(nameof(CpuLoadForeground)); SaveSettings(); } }
        }

        private int _cpuTempYellow;
        public int CpuTempYellow
        {
            get => _cpuTempYellow;
            set { if (_cpuTempYellow != value) { _cpuTempYellow = value; OnPropertyChanged(); OnPropertyChanged(nameof(CpuTempForeground)); SaveSettings(); } }
        }

        private int _cpuTempRed;
        public int CpuTempRed
        {
            get => _cpuTempRed;
            set { if (_cpuTempRed != value) { _cpuTempRed = value; OnPropertyChanged(); OnPropertyChanged(nameof(CpuTempForeground)); SaveSettings(); } }
        }

        private int _gpuLoadYellow;
        public int GpuLoadYellow
        {
            get => _gpuLoadYellow;
            set { if (_gpuLoadYellow != value) { _gpuLoadYellow = value; OnPropertyChanged(); OnPropertyChanged(nameof(GpuLoadForeground)); SaveSettings(); } }
        }

        private int _gpuLoadRed;
        public int GpuLoadRed
        {
            get => _gpuLoadRed;
            set { if (_gpuLoadRed != value) { _gpuLoadRed = value; OnPropertyChanged(); OnPropertyChanged(nameof(GpuLoadForeground)); SaveSettings(); } }
        }

        private int _gpuTempYellow;
        public int GpuTempYellow
        {
            get => _gpuTempYellow;
            set { if (_gpuTempYellow != value) { _gpuTempYellow = value; OnPropertyChanged(); OnPropertyChanged(nameof(GpuTempForeground)); SaveSettings(); } }
        }

        private int _gpuTempRed;
        public int GpuTempRed
        {
            get => _gpuTempRed;
            set { if (_gpuTempRed != value) { _gpuTempRed = value; OnPropertyChanged(); OnPropertyChanged(nameof(GpuTempForeground)); SaveSettings(); } }
        }

        private double _diskFreeYellow;
        public double DiskFreeYellow
        {
            get => _diskFreeYellow;
            set { if (!Equals(_diskFreeYellow, value)) { _diskFreeYellow = value; OnPropertyChanged(); OnPropertyChanged(nameof(DiskForeground)); SaveSettings(); } }
        }

        private double _diskFreeRed;
        public double DiskFreeRed
        {
            get => _diskFreeRed;
            set { if (!Equals(_diskFreeRed, value)) { _diskFreeRed = value; OnPropertyChanged(); OnPropertyChanged(nameof(DiskForeground)); SaveSettings(); } }
        }

        // ── Color (Foreground) properties ──

        public Brush CpuLoadForeground => GetLoadColor(_cpuLoadValue, CpuLoadYellow, CpuLoadRed);
        public Brush CpuTempForeground => GetTempColor(_cpuTempValue, CpuTempYellow, CpuTempRed);
        public Brush GpuLoadForeground => GetLoadColor(_gpuLoadValue, GpuLoadYellow, GpuLoadRed);
        public Brush GpuTempForeground => GetTempColor(_gpuTempValue, GpuTempYellow, GpuTempRed);
        public Brush DiskForeground => GetDiskColor(_freeDiskSpacePercent, DiskFreeYellow, DiskFreeRed);

        // ── Constructor ──

        public MainWindowViewModel()
        {
            _settingsService = new SettingsService();
            _monitorService = new HardwareMonitorService(_settingsService);
            _appSettings = _settingsService.LoadSettings();

            CpuLoad = "0";
            CpuTemperature = "0";
            GpuLoad = "0";
            GpuTemperature = "0";
            FreeDiskSpaceGb = 0;

            _updateInterval = _appSettings.UpdateInterval;
            _monitorDrive = _appSettings.MonitorDrive;
            _windowLeft = _appSettings.WindowLeft;
            _windowTop = _appSettings.WindowTop;

            _cpuLoadYellow = _appSettings.CpuLoadYellow;
            _cpuLoadRed = _appSettings.CpuLoadRed;
            _cpuTempYellow = _appSettings.CpuTempYellow;
            _cpuTempRed = _appSettings.CpuTempRed;
            _gpuLoadYellow = _appSettings.GpuLoadYellow;
            _gpuLoadRed = _appSettings.GpuLoadRed;
            _gpuTempYellow = _appSettings.GpuTempYellow;
            _gpuTempRed = _appSettings.GpuTempRed;
            _diskFreeYellow = _appSettings.DiskFreeYellow;
            _diskFreeRed = _appSettings.DiskFreeRed;

            foreach (var drive in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed || d.DriveType == DriveType.Removable))
            {
                AvailableDrives.Add(drive.Name);
            }

            StartUpdateTimer();
        }

        public void LoadWindowPosition(double left, double top)
        {
            WindowLeft = left;
            WindowTop = top;
        }

        public void SaveWindowPosition(double left, double top)
        {
            _appSettings.WindowLeft = left;
            _appSettings.WindowTop = top;
            SaveSettings();
        }

        private void StartUpdateTimer()
        {
            _updateTimer = new Timer(UpdateInterval);
            _updateTimer.Elapsed += OnTimerElapsed;
            _updateTimer.AutoReset = true;
            _updateTimer.Enabled = true;
        }

        private void RestartUpdateTimer()
        {
            _updateTimer?.Stop();
            StartUpdateTimer();
        }

        private async void OnTimerElapsed(object sender, ElapsedEventArgs e)
        {
            try
            {
                var systemInfo = await _monitorService.GetSystemInfoAsync();
                UpdateMonitoringData(
                    systemInfo.CpuLoad,
                    systemInfo.CpuTemperature,
                    systemInfo.GpuLoad,
                    systemInfo.GpuTemperature,
                    systemInfo.FreeDiskSpaceGb,
                    systemInfo.FreeDiskSpacePercent
                );
            }
            catch (Exception ex) { }
        }

        private void SaveSettings()
        {
            _appSettings.UpdateInterval = UpdateInterval;
            _appSettings.MonitorDrive = MonitorDrive;
            _appSettings.CpuLoadYellow = CpuLoadYellow;
            _appSettings.CpuLoadRed = CpuLoadRed;
            _appSettings.CpuTempYellow = CpuTempYellow;
            _appSettings.CpuTempRed = CpuTempRed;
            _appSettings.GpuLoadYellow = GpuLoadYellow;
            _appSettings.GpuLoadRed = GpuLoadRed;
            _appSettings.GpuTempYellow = GpuTempYellow;
            _appSettings.GpuTempRed = GpuTempRed;
            _appSettings.DiskFreeYellow = DiskFreeYellow;
            _appSettings.DiskFreeRed = DiskFreeRed;
            _settingsService.SaveSettings(_appSettings);
        }

        // ── Color helpers ──

        private static Brush GetLoadColor(double value, double yellow, double red)
        {
            if (value >= red) return Brushes.Red;
            if (value >= yellow) return Brushes.Orange;
            return Brushes.White;
        }

        private static Brush GetTempColor(double value, double yellow, double red)
        {
            if (value >= red) return Brushes.Red;
            if (value >= yellow) return Brushes.Orange;
            return Brushes.White;
        }

        private static Brush GetDiskColor(double freeGb, double yellow, double red)
        {
            if (freeGb <= red) return Brushes.Red;
            if (freeGb <= yellow) return Brushes.Orange;
            return Brushes.White;
        }

        private void UpdateColors()
        {
            OnPropertyChanged(nameof(CpuLoadForeground));
            OnPropertyChanged(nameof(CpuTempForeground));
            OnPropertyChanged(nameof(GpuLoadForeground));
            OnPropertyChanged(nameof(GpuTempForeground));
            OnPropertyChanged(nameof(DiskForeground));
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public void UpdateMonitoringData(double cpuLoad, double cpuTemp, double gpuLoad, double gpuTemp, double freeSpaceGb, double freeSpacePercent)
        {
            _cpuLoadValue = cpuLoad;
            _cpuTempValue = cpuTemp;
            _gpuLoadValue = gpuLoad;
            _gpuTempValue = gpuTemp;
            _freeDiskSpacePercent = freeSpacePercent;

            CpuLoad = $"{Math.Ceiling(cpuLoad)}";
            CpuTemperature = $"{cpuTemp}";
            GpuLoad = $"{Math.Ceiling(gpuLoad)}";
            GpuTemperature = $"{gpuTemp}";
            _freeDiskSpaceGb = freeSpaceGb;
            OnPropertyChanged(nameof(FreeDiskSpaceGb));

            UpdateColors();
        }
    }
}
