using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using HardwareMonitorWidget.Models;

namespace HardwareMonitorWidget.Converters;

[ExcludeFromCodeCoverage]
public sealed class AlertLevelToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        string resourceKey = value switch
        {
            AlertLevel.Critical => "AlertCriticalBrush",
            AlertLevel.Warning => "AlertWarningBrush",
            _ => "AlertNormalBrush",
        };

        return Application.Current?.TryFindResource(resourceKey) as Brush ?? Brushes.White;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
