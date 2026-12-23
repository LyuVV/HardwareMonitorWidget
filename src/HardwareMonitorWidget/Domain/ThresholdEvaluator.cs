using HardwareMonitorWidget.Models;

namespace HardwareMonitorWidget.Domain;

public static class ThresholdEvaluator
{
    public static AlertLevel ForHigherIsWorse(double value, double warning, double critical)
    {
        if (value >= critical)
        {
            return AlertLevel.Critical;
        }

        return value >= warning ? AlertLevel.Warning : AlertLevel.Normal;
    }

    public static AlertLevel ForLowerIsWorse(double value, double warning, double critical)
    {
        if (value <= critical)
        {
            return AlertLevel.Critical;
        }

        return value <= warning ? AlertLevel.Warning : AlertLevel.Normal;
    }
}
