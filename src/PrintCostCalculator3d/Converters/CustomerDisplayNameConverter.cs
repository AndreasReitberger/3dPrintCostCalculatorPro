using System;
using System.Globalization;
using System.Windows.Data;

namespace PrintCostCalculator3d.Converters;

public sealed class CustomerDisplayNameConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not Customer3d customer)
            return string.Empty;

        var name = customer.Name?.Trim();
        var lastName = customer.LastName?.Trim();
        if (string.IsNullOrEmpty(name))
            return string.IsNullOrEmpty(lastName) ? customer.CustomerId?.Trim() ?? string.Empty : lastName;

        return customer.IsCompany || string.IsNullOrEmpty(lastName) ? name : $"{lastName}, {name}";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
