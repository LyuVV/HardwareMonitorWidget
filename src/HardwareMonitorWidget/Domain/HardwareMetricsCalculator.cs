using HardwareMonitorWidget.Models;

namespace HardwareMonitorWidget.Domain;

public static class HardwareMetricsCalculator
{
    public static HardwareMetrics Calculate(IEnumerable<SensorReading> readings)
    {
        ArgumentNullException.ThrowIfNull(readings);

        SensorReading[] items = readings.ToArray();

        return new HardwareMetrics
        {
            CpuLoadPercent = CalculateCpuLoad(items),
            CpuTemperatureCelsius = CalculateCpuTemperature(items),
            GpuLoadPercent = CalculateGpuLoad(items),
            GpuTemperatureCelsius = CalculateGpuTemperature(items),
            MemoryUsedPercent = CalculateMemoryUsedPercent(items, out double? memoryUsedGb, out double? memoryTotalGb),
            MemoryUsedGb = memoryUsedGb,
            MemoryTotalGb = memoryTotalGb,
        };
    }

    private static double CalculateCpuLoad(SensorReading[] readings)
    {
        SensorReading? exact = null;
        SensorReading? partial = null;

        foreach (SensorReading reading in readings)
        {
            if (reading.Hardware != HardwareCategory.Cpu ||
                reading.Sensor != SensorCategory.Load ||
                !TryGetFinite(reading.Value, out _))
            {
                continue;
            }

            if (reading.Name.Equals("CPU Total", StringComparison.OrdinalIgnoreCase))
            {
                exact = reading;
                break;
            }

            if (reading.Name.Contains("Total", StringComparison.OrdinalIgnoreCase))
            {
                partial ??= reading;
            }
        }

        SensorReading? selected = exact ?? partial;
        return selected is { } reading2 ? ClampPercent(reading2.Value!.Value) : 0;
    }

    private static double? CalculateCpuTemperature(SensorReading[] readings)
    {
        double? maximum = null;

        foreach (SensorReading reading in readings)
        {
            if (reading.Hardware != HardwareCategory.Cpu ||
                reading.Sensor != SensorCategory.Temperature ||
                !TryGetFinite(reading.Value, out double value) ||
                value <= 0 ||
                !IsCpuTemperatureName(reading.Name))
            {
                continue;
            }

            maximum = maximum is null ? value : Math.Max(maximum.Value, value);
        }

        return maximum;
    }

    private static double CalculateGpuLoad(SensorReading[] readings)
    {
        double? maximumNamedGpu = null;
        double? maximumAnyLoad = null;

        foreach (SensorReading reading in readings)
        {
            if (reading.Hardware != HardwareCategory.Gpu ||
                reading.Sensor != SensorCategory.Load ||
                !TryGetFinite(reading.Value, out double value))
            {
                continue;
            }

            double clamped = ClampPercent(value);
            maximumAnyLoad = maximumAnyLoad is null ? clamped : Math.Max(maximumAnyLoad.Value, clamped);

            if (reading.Name.Contains("GPU", StringComparison.OrdinalIgnoreCase))
            {
                maximumNamedGpu = maximumNamedGpu is null ? clamped : Math.Max(maximumNamedGpu.Value, clamped);
            }
        }

        return maximumNamedGpu ?? maximumAnyLoad ?? 0;
    }

    private static double? CalculateGpuTemperature(SensorReading[] readings)
    {
        double? maximumPreferred = null;
        double? maximumFallback = null;

        foreach (SensorReading reading in readings)
        {
            if (reading.Hardware != HardwareCategory.Gpu ||
                reading.Sensor != SensorCategory.Temperature ||
                !TryGetFinite(reading.Value, out double value) ||
                value <= 0 ||
                !reading.Name.Contains("GPU", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            maximumFallback = maximumFallback is null ? value : Math.Max(maximumFallback.Value, value);

            if (!reading.Name.Contains("Hot", StringComparison.OrdinalIgnoreCase) &&
                !reading.Name.Contains("Memory", StringComparison.OrdinalIgnoreCase))
            {
                maximumPreferred = maximumPreferred is null ? value : Math.Max(maximumPreferred.Value, value);
            }
        }

        return maximumPreferred ?? maximumFallback;
    }

    private static double? CalculateMemoryUsedPercent(
        SensorReading[] readings,
        out double? memoryUsedGb,
        out double? memoryTotalGb)
    {
        double? reportedLoad = null;
        double? usedGb = null;
        double? availableGb = null;
        double? totalGb = null;

        foreach (SensorReading reading in readings)
        {
            if (reading.Hardware != HardwareCategory.Memory ||
                !TryGetFinite(reading.Value, out double value) ||
                !IsPhysicalMemoryName(reading.Name))
            {
                continue;
            }

            if (reading.Sensor == SensorCategory.Load && IsMemoryName(reading.Name))
            {
                reportedLoad ??= ClampPercent(value);
            }
            else if (reading.Sensor == SensorCategory.Data)
            {
                if (reading.Name.Contains("Used", StringComparison.OrdinalIgnoreCase))
                {
                    usedGb ??= Math.Max(0, value);
                }
                else if (reading.Name.Contains("Available", StringComparison.OrdinalIgnoreCase))
                {
                    availableGb ??= Math.Max(0, value);
                }
                else if (reading.Name.Contains("Total", StringComparison.OrdinalIgnoreCase))
                {
                    totalGb ??= Math.Max(0, value);
                }
            }
        }

        if (totalGb is null && usedGb is not null && availableGb is not null)
        {
            totalGb = usedGb + availableGb;
        }

        if (usedGb is null && totalGb is not null && availableGb is not null)
        {
            usedGb = Math.Max(0, totalGb.Value - availableGb.Value);
        }

        if (reportedLoad is null && usedGb is not null && totalGb is > 0)
        {
            reportedLoad = ClampPercent(usedGb.Value / totalGb.Value * 100);
        }

        if (usedGb is null && reportedLoad is not null && totalGb is not null)
        {
            usedGb = totalGb.Value * reportedLoad.Value / 100;
        }

        memoryUsedGb = usedGb;
        memoryTotalGb = totalGb;
        return reportedLoad;
    }

    private static bool IsCpuTemperatureName(string name) =>
        name.Contains("Core", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("CPU", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Temperature", StringComparison.OrdinalIgnoreCase);

    private static bool IsPhysicalMemoryName(string name) =>
        !name.Contains("Virtual", StringComparison.OrdinalIgnoreCase) &&
        !name.Contains("Page", StringComparison.OrdinalIgnoreCase);

    private static bool IsMemoryName(string name) =>
        name.Contains("Memory", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("RAM", StringComparison.OrdinalIgnoreCase);

    private static bool TryGetFinite(double? candidate, out double value)
    {
        if (candidate is { } actual && double.IsFinite(actual))
        {
            value = actual;
            return true;
        }

        value = 0;
        return false;
    }

    private static double ClampPercent(double value) => Math.Clamp(value, 0, 100);
}
