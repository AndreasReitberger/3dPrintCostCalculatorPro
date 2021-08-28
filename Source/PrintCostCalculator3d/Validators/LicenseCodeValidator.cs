using System.Globalization;
using System.Security;
using System.Text.RegularExpressions;
using System.Windows.Controls;
using AndreasReitberger.Utilities;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Utilities;

namespace PrintCostCalculator3d.Validators
{
    public class LicenseCodeValidator : ValidationRule
    {
        SharedLicenseManager LicenseManager = SharedLicenseManager.Instance;

        public override ValidationResult Validate(object value, CultureInfo cultureInfo)
        {
            string license = SecureStringHelper.ConvertToString((SecureString)value);
            if (!string.IsNullOrEmpty(license) && (Regex.IsMatch((string)license, LicenseManager.FormatCheck.ToString())))
                return ValidationResult.ValidResult;

            return new ValidationResult(false, Resources.Localization.Strings.EnterValidRepetierApiKey);
        }
    }
}
