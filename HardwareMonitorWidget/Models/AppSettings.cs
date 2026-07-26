namespace HardwareMonitorWidget.Models
{
    public class AppSettings
    {
        public double WindowLeft { get; set; } = -1;
        public double WindowTop { get; set; } = -1;
        public int UpdateInterval { get; set; } = 1000;
        public string MonitorDrive { get; set; } = "C:\\";

        public int CpuLoadYellow { get; set; } = 50;
        public int CpuLoadRed { get; set; } = 80;
        public int CpuTempYellow { get; set; } = 60;
        public int CpuTempRed { get; set; } = 80;
        public int GpuLoadYellow { get; set; } = 50;
        public int GpuLoadRed { get; set; } = 80;
        public int GpuTempYellow { get; set; } = 60;
        public int GpuTempRed { get; set; } = 80;
        public double DiskFreeYellow { get; set; } = 10;
        public double DiskFreeRed { get; set; } = 5;
    }
}
