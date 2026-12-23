using AndreasReitberger.Print3d.Core.Enums;
using PrintCostCalculator3d.Resources.Localization;
using System;
using System.Globalization;
using System.Windows.Data;

namespace PrintCostCalculator3d.Converters
{
    public sealed class MaterialFamilyLocalizedNameConverter : IValueConverter
    {
        /* Translate the name of the accent */
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is Material3dFamily family)
            {
                string str = family switch
                {
                    Material3dFamily.Filament => Strings.Filament,
                    Material3dFamily.Resin => Strings.Resin,
                    Material3dFamily.Powder => Strings.Powder,
                    Material3dFamily.Misc => Strings.Misc,
                    _ => family.ToString(),
                };
                return str;
            }
            else
                return value?.ToString();
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
