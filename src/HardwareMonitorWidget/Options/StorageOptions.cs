namespace HardwareMonitorWidget.Options;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    public string SettingsFile { get; set; } = "%LOCALAPPDATA%\\HardwareMonitorWidget\\settings.json";

    public string UpdateResultFile { get; set; } = "%LOCALAPPDATA%\\HardwareMonitorWidget\\update-result.json";
}
