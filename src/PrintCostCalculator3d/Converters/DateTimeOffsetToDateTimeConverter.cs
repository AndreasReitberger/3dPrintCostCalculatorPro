using System.Globalization;
using System.Windows.Data;

namespace PrintCostCalculator3d.Converters
{

    public sealed class DateTimeOffsetToDateTimeConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            try
            {
                if (value is DateTimeOffset offset)
                {
                    return offset.Date;
                }
                else return default;
            }
            catch (Exception)
            {
                return TimeSpan.Zero;
            }
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            try
            {
                if (value is DateTime date)
                {
                    return new DateTimeOffset(date);
                }
                else return default;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
