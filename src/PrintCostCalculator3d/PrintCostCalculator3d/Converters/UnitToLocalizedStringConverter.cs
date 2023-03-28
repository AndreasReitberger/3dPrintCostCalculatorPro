using PrintCostCalculator3d.Resources.Localization;
using System.Globalization;
using System.Windows.Data;

namespace PrintCostCalculator3d.Converters
{
    public sealed class UnitToLocalizedStringConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not Unit unit)
            {
                return "-/-";
            }

            string tabName = unit switch
            {
                Unit.Gram => Strings.Gram,
                Unit.Kilogram => Strings.Kilogram,
                Unit.MetricTons => Strings.Ton,
                Unit.Liters => Strings.Liter,
                Unit.Mililiters => Strings.Milliliter,
                _ => unit.ToString(),
            };
            return tabName;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
