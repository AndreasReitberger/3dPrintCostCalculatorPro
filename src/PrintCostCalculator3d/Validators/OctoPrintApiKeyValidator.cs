using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Controls;
using PrintCostCalculator3d.Utilities;

namespace PrintCostCalculator3d.Validators
{
    public class OctoPrintApiKeyValidator : ValidationRule
    {
        public override ValidationResult Validate(object value, CultureInfo cultureInfo)
        {
            if (value is not null && (Regex.IsMatch((string)value, RegexHelper.OctoPrintApiKey)))
                return ValidationResult.ValidResult;

            return new ValidationResult(false, Resources.Localization.Strings.EnterValidRepetierApiKey);
        }
    }
}
