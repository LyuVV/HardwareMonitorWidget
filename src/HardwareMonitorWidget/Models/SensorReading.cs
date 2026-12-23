namespace HardwareMonitorWidget.Models;

public readonly record struct SensorReading(
    HardwareCategory Hardware,
    SensorCategory Sensor,
    string Name,
    double? Value);
