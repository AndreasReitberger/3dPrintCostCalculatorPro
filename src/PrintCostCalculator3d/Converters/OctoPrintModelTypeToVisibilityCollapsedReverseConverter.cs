using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace PrintCostCalculator3d.Converters
{
    public class OctoPrintModelTypeToVisibilityCollapsedReverseConverter : IValueConverter
    {
        #region Properties
        public string Type { get; set; } = string.Empty;
        #endregion

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is string type && type == Type ? Visibility.Collapsed : Visibility.Visible;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
