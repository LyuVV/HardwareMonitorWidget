using HardwareMonitorWidget.Models;
using HardwareMonitorWidget.Services;

using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Timers;

namespace HardwareMonitorWidget.ViewModels
{
    public class MainWindowViewModel : INotifyPropertyChanged
    {
        private readonly SettingsService _settingsService;
        private readonly HardwareMonitorService _monitorService;
        private AppSettings _appSettings;
        private Timer _updateTimer;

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

        private double _freeDiskSpaceGb = 0;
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

        public MainWindowViewModel()
        {
            _settingsService = new SettingsService();
            _monitorService = new HardwareMonitorService(_settingsService);
            _appSettings = _settingsService.LoadSettings();

            CpuLoad = "0";
            CpuTemperature = "0";
            FreeDiskSpaceGb = 0;

            _updateInterval = _appSettings.UpdateInterval;
            _monitorDrive = _appSettings.MonitorDrive;
            _windowLeft = _appSettings.WindowLeft;
            _windowTop = _appSettings.WindowTop;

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
                    systemInfo.CpuLoad.ToString(),
                    systemInfo.CpuTemperature.ToString(),
                    systemInfo.FreeDiskSpaceGb
                );
            }
            catch (Exception ex)
            {
                // В реальной реализации можно добавить логирование ошибки
            }
        }

        private void SaveSettings()
        {
            _appSettings.UpdateInterval = UpdateInterval;
            _appSettings.MonitorDrive = MonitorDrive;
            _settingsService.SaveSettings(_appSettings);
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public void UpdateMonitoringData(string cpuLoad, string cpuTemp, double freeSpace)
        {
            CpuLoad = cpuLoad;
            CpuTemperature = cpuTemp;
            FreeDiskSpaceGb = freeSpace;
        }
    }
}
