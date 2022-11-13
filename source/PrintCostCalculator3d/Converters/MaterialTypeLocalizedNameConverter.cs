using AndreasReitberger.Print3d.Enums;
using AndreasReitberger.Print3d.Models.MaterialAdditions;
using PrintCostCalculator3d.Resources.Localization;
using System;
using System.Globalization;
using System.Windows.Data;

namespace PrintCostCalculator3d.Converters
{
    public sealed class MaterialTypeLocalizedNameConverter : IValueConverter
    {
        /* Translate the name of the accent */
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is Material3dType type)
            {
                string str;
                Material3dFamily family = type.Family;
                str = family switch
                {
                    Material3dFamily.Filament => $"{Strings.Filament} ({type.Material})",
                    Material3dFamily.Resin => $"{Strings.Resin} ({type.Material})",
                    Material3dFamily.Powder => $"{Strings.Powder} ({type.Material})",
                    Material3dFamily.Misc => $"{Strings.Misc} ({type.Material})",
                    _ => type.ToString(),
                };
                return str;
            }
            else
                return value?.ToString();
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
