using System;
using System.Globalization;
using System.Windows.Data;

namespace PrintCostCalculator3d.Converters;

public sealed class RecordColumnCountConverter : IValueConverter
{
    // Keep the four metrics in complete rows, including in narrow dashboard pickers.
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value switch
        {
            double width when width >= 640 => 4,
            double width when width is > 0 and < 280 => 1,
            _ => 2
        };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
