using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Windows.Data;

namespace PrintCostCalculator3d.Converters
{
    public class EnumDescriptionConverter : IValueConverter
    {
        string GetEnumDescription(Enum enumObj)
        {
            FieldInfo? fieldInfo = enumObj.GetType().GetField(enumObj.ToString());
            return fieldInfo?.GetCustomAttribute<DescriptionAttribute>()?.Description ?? enumObj.ToString();
        }

        object IValueConverter.Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is Enum myEnum ? GetEnumDescription(myEnum) : string.Empty;
        }

        object IValueConverter.ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return string.Empty;
        }
    }
}
