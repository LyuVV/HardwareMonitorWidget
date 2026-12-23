using HardwareMonitorWidget.Domain;
using HardwareMonitorWidget.Models;

namespace HardwareMonitorWidget.Tests;

public sealed class HardwareMetricsCalculatorTests
{
    [Fact]
    public void Calculate_WithNoReadings_ReturnsZeroLoadsAndNoTemperatures()
    {
        HardwareMetrics metrics = HardwareMetricsCalculator.Calculate([]);

        Assert.Equal(0, metrics.CpuLoadPercent);
        Assert.Null(metrics.CpuTemperatureCelsius);
        Assert.Equal(0, metrics.GpuLoadPercent);
        Assert.Null(metrics.GpuTemperatureCelsius);
        Assert.Null(metrics.MemoryUsedPercent);
        Assert.Null(metrics.MemoryUsedGb);
        Assert.Null(metrics.MemoryTotalGb);
    }

    [Fact]
    public void Calculate_CpuLoad_PrefersCpuTotalAndIgnoresOtherHardware()
    {
        SensorReading[] readings =
        [
            Load(HardwareCategory.Gpu, "GPU Core", 99),
            Load(HardwareCategory.Cpu, "Core #1 Total", 25),
            Load(HardwareCategory.Cpu, "CPU Total", 12.5),
        ];

        HardwareMetrics metrics = HardwareMetricsCalculator.Calculate(readings);

        Assert.Equal(12.5, metrics.CpuLoadPercent);
    }

    [Fact]
    public void Calculate_CpuLoad_FallsBackToAnyTotalLoad()
    {
        SensorReading[] readings = [Load(HardwareCategory.Cpu, "Package Total", 31.2)];

        Assert.Equal(31.2, HardwareMetricsCalculator.Calculate(readings).CpuLoadPercent);
    }

    [Fact]
    public void Calculate_CpuLoad_IgnoresInvalidValuesAndClampsRange()
    {
        SensorReading[] invalid =
        [
            Load(HardwareCategory.Cpu, "CPU Total", double.NaN),
            Load(HardwareCategory.Cpu, "CPU Total", double.PositiveInfinity),
        ];
        Assert.Equal(0, HardwareMetricsCalculator.Calculate(invalid).CpuLoadPercent);

        SensorReading[] high = [Load(HardwareCategory.Cpu, "CPU Total", 150)];
        Assert.Equal(100, HardwareMetricsCalculator.Calculate(high).CpuLoadPercent);
    }

    [Fact]
    public void Calculate_CpuTemperature_ReturnsHighestMatchingSensor()
    {
        SensorReading[] readings =
        [
            Temperature(HardwareCategory.Cpu, "CPU Package", 61),
            Temperature(HardwareCategory.Cpu, "Core #2", 74),
            Temperature(HardwareCategory.Cpu, "VR Vdd", 110),
            Temperature(HardwareCategory.Cpu, "Core #1", -5),
            Temperature(HardwareCategory.Gpu, "GPU Core", 55),
            Temperature(HardwareCategory.Cpu, "Core #3", double.NaN),
        ];

        Assert.Equal(74, HardwareMetricsCalculator.Calculate(readings).CpuTemperatureCelsius);
    }

    [Fact]
    public void Calculate_GpuLoad_PrefersSensorsNamedGpu()
    {
        SensorReading[] readings =
        [
            Load(HardwareCategory.Gpu, "D3D 3D", 90),
            Load(HardwareCategory.Gpu, "GPU Core", 30),
            Load(HardwareCategory.Gpu, "GPU Memory", 20),
        ];

        Assert.Equal(30, HardwareMetricsCalculator.Calculate(readings).GpuLoadPercent);
    }

    [Fact]
    public void Calculate_GpuLoad_FallsBackToAnyGpuLoadAndClamps()
    {
        SensorReading[] readings = [Load(HardwareCategory.Gpu, "D3D 3D", 40)];
        Assert.Equal(40, HardwareMetricsCalculator.Calculate(readings).GpuLoadPercent);

        SensorReading[] negative = [Load(HardwareCategory.Gpu, "D3D 3D", -10)];
        Assert.Equal(0, HardwareMetricsCalculator.Calculate(negative).GpuLoadPercent);
    }

    [Fact]
    public void Calculate_GpuTemperature_PrefersCoreAndExcludesHotSpotWhenPossible()
    {
        SensorReading[] readings =
        [
            Temperature(HardwareCategory.Gpu, "GPU Core", 65),
            Temperature(HardwareCategory.Gpu, "GPU Hot Spot", 91),
            Temperature(HardwareCategory.Gpu, "GPU Memory", 80),
        ];

        Assert.Equal(65, HardwareMetricsCalculator.Calculate(readings).GpuTemperatureCelsius);
    }

    [Fact]
    public void Calculate_GpuTemperature_FallsBackToHotSpotOrMemory()
    {
        SensorReading[] readings = [Temperature(HardwareCategory.Gpu, "GPU Hot Spot", 91)];
        Assert.Equal(91, HardwareMetricsCalculator.Calculate(readings).GpuTemperatureCelsius);
    }

    [Fact]
    public void Calculate_Memory_UsesReportedLoadAndPhysicalData()
    {
        SensorReading[] readings =
        [
            Load(HardwareCategory.Memory, "Memory", 42.5),
            Data("Memory Used", 8),
            Data("Memory Available", 24),
            Data("Virtual Memory Used", 20),
            Data("Page File Available", 4),
        ];

        HardwareMetrics metrics = HardwareMetricsCalculator.Calculate(readings);

        Assert.Equal(42.5, metrics.MemoryUsedPercent);
        Assert.Equal(8, metrics.MemoryUsedGb);
        Assert.Equal(32, metrics.MemoryTotalGb);
    }

    [Fact]
    public void Calculate_Memory_ComputesPercentFromUsedAndAvailable()
    {
        SensorReading[] readings =
        [
            Data("Memory Used", 8),
            Data("Memory Available", 8),
        ];

        HardwareMetrics metrics = HardwareMetricsCalculator.Calculate(readings);

        Assert.Equal(50, metrics.MemoryUsedPercent);
        Assert.Equal(8, metrics.MemoryUsedGb);
        Assert.Equal(16, metrics.MemoryTotalGb);
    }

    [Fact]
    public void Calculate_Memory_ComputesPercentFromTotalAndUsed()
    {
        SensorReading[] readings =
        [
            Data("Memory Used", 8),
            Data("Memory Total", 32),
        ];

        HardwareMetrics metrics = HardwareMetricsCalculator.Calculate(readings);

        Assert.Equal(25, metrics.MemoryUsedPercent);
        Assert.Equal(8, metrics.MemoryUsedGb);
        Assert.Equal(32, metrics.MemoryTotalGb);
    }

    [Fact]
    public void Calculate_Memory_ComputesUsedFromTotalAndLoad()
    {
        SensorReading[] readings =
        [
            Load(HardwareCategory.Memory, "Memory", 25),
            Data("Memory Total", 32),
        ];

        HardwareMetrics metrics = HardwareMetricsCalculator.Calculate(readings);

        Assert.Equal(25, metrics.MemoryUsedPercent);
        Assert.Equal(8, metrics.MemoryUsedGb);
        Assert.Equal(32, metrics.MemoryTotalGb);
    }

    [Fact]
    public void Calculate_Memory_IgnoresVirtualSensorsOnly()
    {
        SensorReading[] readings =
        [
            Load(HardwareCategory.Memory, "Virtual Memory", 90),
            Data("Virtual Memory Used", 20),
            Data("Page File Available", 4),
        ];

        HardwareMetrics metrics = HardwareMetricsCalculator.Calculate(readings);

        Assert.Null(metrics.MemoryUsedPercent);
        Assert.Null(metrics.MemoryUsedGb);
        Assert.Null(metrics.MemoryTotalGb);
    }

    [Fact]
    public void Calculate_Memory_UsesPhysicalMemoryHardwareInsteadOfVirtualMemoryHardware()
    {
        SensorReading[] readings =
        [
            new(HardwareCategory.VirtualMemory, SensorCategory.Data, "Memory Used", 44.342735),
            new(HardwareCategory.VirtualMemory, SensorCategory.Data, "Memory Available", 14.581921),
            new(HardwareCategory.VirtualMemory, SensorCategory.Load, "Memory", 75.25328),
            new(HardwareCategory.Memory, SensorCategory.Data, "Memory Used", 27.662182),
            new(HardwareCategory.Memory, SensorCategory.Data, "Memory Available", 4.262474),
            new(HardwareCategory.Memory, SensorCategory.Load, "Memory", 86.64833),
        ];

        HardwareMetrics metrics = HardwareMetricsCalculator.Calculate(readings);

        Assert.Equal(86.64833, metrics.MemoryUsedPercent);
        Assert.Equal(27.662182, metrics.MemoryUsedGb);
        Assert.Equal(31.924656, metrics.MemoryTotalGb!.Value, precision: 6);
    }

    [Fact]
    public void Calculate_Memory_HandlesReportedLoadWithTotalAndAvailable()
    {
        SensorReading[] readings =
        [
            Load(HardwareCategory.Memory, "Memory", 25),
            Data("Memory Total", 32),
            Data("Memory Available", 24),
        ];

        HardwareMetrics metrics = HardwareMetricsCalculator.Calculate(readings);

        Assert.Equal(25, metrics.MemoryUsedPercent);
        Assert.Equal(8, metrics.MemoryUsedGb);
        Assert.Equal(32, metrics.MemoryTotalGb);
    }

    [Fact]
    public void Calculate_ThrowsForNullReadings()
    {
        Assert.Throws<ArgumentNullException>(() => HardwareMetricsCalculator.Calculate(null!));
    }

    private static SensorReading Load(HardwareCategory hardware, string name, double? value) =>
        new(hardware, SensorCategory.Load, name, value);

    private static SensorReading Temperature(HardwareCategory hardware, string name, double? value) =>
        new(hardware, SensorCategory.Temperature, name, value);

    private static SensorReading Data(string name, double? value) =>
        new(HardwareCategory.Memory, SensorCategory.Data, name, value);
}
