namespace HardwareMonitorWidget.Models
{
    public class SystemInfoModel
    {
        public double CpuLoad { get; set; }
        public int CpuTemperature { get; set; }
        public double GpuLoad { get; set; }
        public int GpuTemperature { get; set; }
        public double FreeDiskSpaceGb { get; set; }
        public double FreeDiskSpacePercent { get; set; }
    }
}
