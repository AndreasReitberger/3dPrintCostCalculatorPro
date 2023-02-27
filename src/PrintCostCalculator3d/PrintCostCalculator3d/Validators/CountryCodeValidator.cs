using PrintCostCalculator3d.Resources.Localization;
using System.Globalization;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Validators
{
    public class CountryCodeValidator : ValidationRule
    {
        public override ValidationResult Validate(object value, CultureInfo cultureInfo)
        {
            if (value is not string countryCode)
            {
                return new ValidationResult(false, Strings.ValueCannotBeEmpty);
            }
            else if (countryCode?.Length != 2)
            {
                return new ValidationResult(false, string.Format(Strings.StringValueInvalidLengthFormat, 2));
            }
            return ValidationResult.ValidResult;
        }
    }
}
