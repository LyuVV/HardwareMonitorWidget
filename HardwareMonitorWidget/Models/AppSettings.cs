using System.Windows;

namespace HardwareMonitorWidget.Models
{
    public class AppSettings
    {
        public double WindowLeft { get; set; } = -1;
        public double WindowTop { get; set; } = -1;
        public int UpdateInterval { get; set; } = 1000;
        public string MonitorDrive { get; set; } = "C:\\";
    }
}
