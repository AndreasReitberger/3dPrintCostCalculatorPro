using AndreasReitberger.API.Print3dServer.Core.Enums;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Data;

namespace PrintCostCalculator3d.Converters
{
    public sealed class PrintStateToVisibilityCollapsedReverseConverter : IValueConverter
    {
        #region Properties
        public Print3dJobState[] VisibilityState { get; set; } = [];
        #endregion
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (VisibilityState == null || VisibilityState.Length == 0)
                VisibilityState = [Print3dJobState.Operational, Print3dJobState.Printing];

            return value is Print3dJobState state && VisibilityState.Any(st => st == state) ? Visibility.Collapsed : Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
