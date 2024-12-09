using PrintCostCalculator3d.Resources.Localization;
using System.Globalization;
using System.Windows.Data;

namespace PrintCostCalculator3d.Converters
{
    public sealed class AttributeTargetToLocalizedStringConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not CalculationAttributeTarget type)
            {
                return "n.a.";
            }

            string tabName = type switch
            {
                CalculationAttributeTarget.Project => Strings.Project,
                CalculationAttributeTarget.File => Strings.File,
                CalculationAttributeTarget.Fee => Strings.HandlingFee,
                CalculationAttributeTarget.Material => Strings.Material,
                CalculationAttributeTarget.PrintTime => Strings.PrintTime,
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
