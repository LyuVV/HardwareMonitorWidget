using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using HardwareMonitorWidget.Models;

namespace HardwareMonitorWidget.Converters;

public sealed class AlertLevelToBrushConverter : IValueConverter
{
    private readonly Func<object, object?> _resolveResource;

    public AlertLevelToBrushConverter()
        : this(key => Application.Current?.TryFindResource(key))
    {
    }

    public AlertLevelToBrushConverter(Func<object, object?> resolveResource)
    {
        _resolveResource = resolveResource ?? throw new ArgumentNullException(nameof(resolveResource));
    }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        string resourceKey = value switch
        {
            AlertLevel.Critical => "AlertCriticalBrush",
            AlertLevel.Warning => "AlertWarningBrush",
            _ => "AlertNormalBrush",
        };

        return _resolveResource(resourceKey) as Brush ?? Brushes.White;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
