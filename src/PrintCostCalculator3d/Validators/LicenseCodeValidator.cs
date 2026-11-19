#if !OpenSource
using AndreasReitberger.Core.Utilities;
using PrintCostCalculator3d.Models.Settings;
using System.Globalization;
using System.Security;
using System.Text.RegularExpressions;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Validators
{
    public class LicenseCodeValidator : ValidationRule
    {
        SharedLicenseManager LicenseManager = SharedLicenseManager.Instance;

        public override ValidationResult Validate(object value, CultureInfo cultureInfo)
        {
            string license = SecureStringHelper.ConvertToString((SecureString)value);
            return !string.IsNullOrEmpty(license) && Regex.IsMatch(license, LicenseManager.FormatCheck.ToString())
                ? ValidationResult.ValidResult
                : new ValidationResult(false, Resources.Localization.Strings.EnterValidRepetierApiKey);
        }
    }
}
#endif