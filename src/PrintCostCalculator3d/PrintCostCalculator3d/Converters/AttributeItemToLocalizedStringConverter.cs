using PrintCostCalculator3d.Resources.Localization;
using System.Globalization;
using System.Windows.Data;

namespace PrintCostCalculator3d.Converters
{
    public sealed class AttributeItemToLocalizedStringConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not CalculationAttributeItem type)
            {
                return "n.a.";
            }

            string tabName = type switch
            {
                CalculationAttributeItem.Tax => Strings.Tax,
                CalculationAttributeItem.Margin => Strings.Margin,
                CalculationAttributeItem.PowderRefresh => Strings.Refresh,
                CalculationAttributeItem.Default => Strings.Default,
                CalculationAttributeItem.FailRate => Strings.Failrate,
                CalculationAttributeItem.File => Strings.File,
                _ => type.ToString(),
            };
            return tabName;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
