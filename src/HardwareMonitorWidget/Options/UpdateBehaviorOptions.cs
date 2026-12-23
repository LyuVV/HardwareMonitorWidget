namespace HardwareMonitorWidget.Options;

public sealed class UpdateBehaviorOptions
{
    public const string SectionName = "Updates";

    public bool CheckOnStartup { get; set; } = true;

    public double CheckIntervalHours { get; set; } = 6;

    public double CheckDelaySeconds { get; set; } = 10;
}
