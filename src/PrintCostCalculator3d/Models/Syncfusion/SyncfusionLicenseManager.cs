using PrintCostCalculator3d.Utilities;

namespace PrintCostCalculator3d.Models.Syncfusion
{
    public class SyncfusionLicenseManager
    {
        #region Properties
        public static string LicenseKey()
        {
            SecretAppSetting lic = SecretAppSettingReader.ReadSection<SecretAppSetting>(GlobalStaticConfiguration.App_Secret);
            return lic.SyncfusionApiKey;
        }
        #endregion
    }
}
