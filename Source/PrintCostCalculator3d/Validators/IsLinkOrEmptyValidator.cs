using PrintCostCalculator3d.Resources.Localization;
using System;
using System.Globalization;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Validators
{
    public class IsLinkOrEmptyValidator : ValidationRule
    {
        public override ValidationResult Validate(object value, CultureInfo cultureInfo)
        {
            if(string.IsNullOrEmpty((string)value))
                return ValidationResult.ValidResult;
            bool result = Uri.TryCreate((string)value, UriKind.Absolute, out Uri uriResult)
                && (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps);

            return  result ? ValidationResult.ValidResult : new ValidationResult(false, Strings.EnterValidUri);
        }
    }
}
