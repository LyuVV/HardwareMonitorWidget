using HardwareMonitorWidget.Models;
using Newtonsoft.Json;
using System.IO;

namespace HardwareMonitorWidget.Services
{
    public class SettingsService
    {
        private const string SettingsFile = "appsettings.json";
        private AppSettings _settings;

        public AppSettings LoadSettings()
        {
            if (File.Exists(SettingsFile))
            {
                var json = File.ReadAllText(SettingsFile);
                _settings = JsonConvert.DeserializeObject<AppSettings>(json);
            }
            else
            {
                _settings = new AppSettings(); // Создаём с значениями по умолчанию
            }
            return _settings;
        }

        public void SaveSettings(AppSettings settings)
        {
            var json = JsonConvert.SerializeObject(settings, Formatting.Indented);
            File.WriteAllText(SettingsFile, json);
        }
    }
}
