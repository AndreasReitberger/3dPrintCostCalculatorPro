using PrintCostCalculator3d.Resources.Localization;
using System.Globalization;
using System.Windows.Data;

namespace PrintCostCalculator3d.Converters
{
    public sealed class AttributeTypeToLocalizedStringConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not CalculationAttributeType type)
            {
                return "-/-";
            }

            string tabName = type switch
            {
                CalculationAttributeType.Tax => Strings.Tax,
                CalculationAttributeType.Machine => Strings.Machine,
                CalculationAttributeType.Margin => Strings.Margin,
                CalculationAttributeType.FixCost => Strings.FixCost,
                CalculationAttributeType.All => Strings.All,
                CalculationAttributeType.AdditionalItem => Strings.Additional,
                CalculationAttributeType.CustomAddition => Strings.CustomAddition,
                CalculationAttributeType.Energy => Strings.Energy,
                CalculationAttributeType.Workstep => Strings.Workstep,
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
