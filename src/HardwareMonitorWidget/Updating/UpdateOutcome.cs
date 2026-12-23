namespace HardwareMonitorWidget.Updating;

public sealed record UpdateOutcome(bool Succeeded, string Message, string? HelperDirectory = null);
