using AndreasReitberger.API.OctoPrint.Enum;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Data;

namespace PrintCostCalculator3d.Converters
{
    public sealed class OctoPrintConnectionStateToVisibilityCollapsedReverseConverter : IValueConverter
    {
        #region Properties
        public OctoPrintConnectionStates[] VisibilityState { get; set; } = [OctoPrintConnectionStates.Operational, OctoPrintConnectionStates.Printing];
        #endregion
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (VisibilityState.Length == 0)
                VisibilityState = [OctoPrintConnectionStates.Operational, OctoPrintConnectionStates.Printing];

            return value is OctoPrintConnectionStates state && VisibilityState.Any(st => st == state) ? Visibility.Collapsed : Visibility.Visible;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
