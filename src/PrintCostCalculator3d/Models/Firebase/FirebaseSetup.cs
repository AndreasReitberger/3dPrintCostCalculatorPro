using PrintCostCalculator3d.Utilities;

namespace PrintCostCalculator3d.Models
{
    internal static class FirebaseSetup
    {
        #region Variable
        public static string AuthKey()
        {
            SecretAppSetting lic = SecretAppSettingReader.ReadSection<SecretAppSetting>(GlobalStaticConfiguration.App_Secret);
            return lic.FirebaseSecret;
        }
        public static string AuthDomain()
        {
            SecretAppSetting lic = SecretAppSettingReader.ReadSection<SecretAppSetting>(GlobalStaticConfiguration.App_Secret);
            return lic.FirebaseAuthDomain;
        }

        public static string ApiKey()
        {
            SecretAppSetting lic = SecretAppSettingReader.ReadSection<SecretAppSetting>(GlobalStaticConfiguration.App_Secret);
            return lic.FirebaseApiKey;
        }
        public static string BaseUri()
        {
            SecretAppSetting lic = SecretAppSettingReader.ReadSection<SecretAppSetting>(GlobalStaticConfiguration.App_Secret);
            return lic.FirebaseUri;
        }
        #endregion
    }
}
