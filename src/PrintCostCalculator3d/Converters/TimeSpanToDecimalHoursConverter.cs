using System.Globalization;
using System.Windows.Data;

namespace PrintCostCalculator3d.Converters
{
    public sealed class TimeSpanToDecimalHoursConverter : IValueConverter
    {
        /* Translate the name of the accent */
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            TimeSpan? ts = (TimeSpan)value;
            if (ts == null)
                return 0;
            return ts?.TotalHours ?? 0;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            try
            {
                TimeSpan ts = TimeSpan.FromHours(System.Convert.ToDouble(value));
                return ts;
            }
            catch (Exception)
            {
                return TimeSpan.Zero;
            }
        }
    }
}
