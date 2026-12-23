using HardwareMonitorWidget.Domain;
using HardwareMonitorWidget.Models;

namespace HardwareMonitorWidget.Tests;

public sealed class ThresholdEvaluatorTests
{
    [Theory]
    [InlineData(0, AlertLevel.Normal)]
    [InlineData(49.9, AlertLevel.Normal)]
    [InlineData(50, AlertLevel.Warning)]
    [InlineData(79.9, AlertLevel.Warning)]
    [InlineData(80, AlertLevel.Critical)]
    [InlineData(100, AlertLevel.Critical)]
    public void ForHigherIsWorse_UsesInclusiveThresholds(double value, AlertLevel expected)
    {
        Assert.Equal(expected, ThresholdEvaluator.ForHigherIsWorse(value, warning: 50, critical: 80));
    }

    [Theory]
    [InlineData(100, AlertLevel.Normal)]
    [InlineData(10.1, AlertLevel.Normal)]
    [InlineData(10, AlertLevel.Warning)]
    [InlineData(5.1, AlertLevel.Warning)]
    [InlineData(5, AlertLevel.Critical)]
    [InlineData(0, AlertLevel.Critical)]
    public void ForLowerIsWorse_UsesInclusiveThresholds(double value, AlertLevel expected)
    {
        Assert.Equal(expected, ThresholdEvaluator.ForLowerIsWorse(value, warning: 10, critical: 5));
    }
}
