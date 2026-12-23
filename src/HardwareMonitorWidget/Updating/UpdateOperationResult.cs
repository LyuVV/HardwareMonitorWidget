namespace HardwareMonitorWidget.Updating;

public sealed record UpdateOperationResult(bool Succeeded, string? Error)
{
    public static UpdateOperationResult Success() => new(true, null);

    public static UpdateOperationResult Failed(string error) => new(false, error);
}
