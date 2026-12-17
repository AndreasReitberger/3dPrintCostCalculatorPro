using AndreasReitberger.Print3d.SQLite.CustomerAdditions;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Data;

namespace PrintCostCalculator3d.Converters
{
    public sealed class CustomerAddressFieldConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not IList<Address> addresses || addresses.Count == 0 || addresses[0] is not Address address)
            {
                return string.Empty;
            }

            return (parameter as string) switch
            {
                nameof(Address.Street) => address.Street,
                nameof(Address.Zip) => address.Zip,
                nameof(Address.City) => address.City,
                nameof(Address.CountryCode) => address.CountryCode,
                _ => throw new ArgumentException("Unsupported customer address field.", nameof(parameter)),
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
