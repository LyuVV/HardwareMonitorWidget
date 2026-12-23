using System.Windows.Data;
using System.Windows.Media;
using HardwareMonitorWidget.Converters;
using HardwareMonitorWidget.Models;

namespace HardwareMonitorWidget.Tests;

public sealed class AlertLevelToBrushConverterTests
{
    [Theory]
    [InlineData(AlertLevel.Critical, "AlertCriticalBrush")]
    [InlineData(AlertLevel.Warning, "AlertWarningBrush")]
    [InlineData(AlertLevel.Normal, "AlertNormalBrush")]
    [InlineData((AlertLevel)99, "AlertNormalBrush")]
    public void Convert_ResolvesBrushForAlertLevel(AlertLevel level, string expectedKey)
    {
        var expectedBrush = new SolidColorBrush(Colors.Teal);
        string? resolvedKey = null;
        var converter = new AlertLevelToBrushConverter(key =>
        {
            resolvedKey = key as string;
            return expectedBrush;
        });

        object result = converter.Convert(level, typeof(Brush), parameter: null!, culture: null!);

        Assert.Equal(expectedKey, resolvedKey);
        Assert.Same(expectedBrush, result);
    }

    [Fact]
    public void Convert_WhenResourceIsMissing_ReturnsWhiteFallback()
    {
        var converter = new AlertLevelToBrushConverter(_ => null);

        object result = converter.Convert(AlertLevel.Critical, typeof(Brush), parameter: null!, culture: null!);

        Assert.Same(Brushes.White, result);
    }

    [Fact]
    public void Convert_WhenResourceIsNotABrush_ReturnsWhiteFallback()
    {
        var converter = new AlertLevelToBrushConverter(_ => "not a brush");

        object result = converter.Convert(AlertLevel.Warning, typeof(Brush), parameter: null!, culture: null!);

        Assert.Same(Brushes.White, result);
    }

    [Fact]
    public void ConvertBack_DoesNothing()
    {
        var converter = new AlertLevelToBrushConverter(_ => Brushes.Red);

        object result = converter.ConvertBack(Brushes.Red, typeof(AlertLevel), parameter: null!, culture: null!);

        Assert.Same(Binding.DoNothing, result);
    }

    [Fact]
    public void Constructor_WithNullResolver_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new AlertLevelToBrushConverter(null!));
    }

    [Fact]
    public void DefaultConstructor_WithoutApplication_ReturnsWhiteFallback()
    {
        var converter = new AlertLevelToBrushConverter();

        object result = converter.Convert(AlertLevel.Normal, typeof(Brush), parameter: null!, culture: null!);

        Assert.Same(Brushes.White, result);
    }
}
