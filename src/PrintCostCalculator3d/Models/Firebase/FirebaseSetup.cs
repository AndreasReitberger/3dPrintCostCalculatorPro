using PrintCostCalculator3d.Utilities;

namespace PrintCostCalculator3d.Models
{
    internal static class FirebaseSetup
    {
        #region Variable
        public static string AuthKey()
        {
            var lic = SecretAppSettingReader.ReadSection<SecretAppSetting>(GlobalStaticConfiguration.App_Secret);
            return lic.FirebaseSecret;
        }
        public static string AuthDomain()
        {
            var lic = SecretAppSettingReader.ReadSection<SecretAppSetting>(GlobalStaticConfiguration.App_Secret);
            return lic.FirebaseAuthDomain;
        }

        public static string ApiKey()
        {
            var lic = SecretAppSettingReader.ReadSection<SecretAppSetting>(GlobalStaticConfiguration.App_Secret);
            return lic.FirebaseApiKey;
        }
        public static string BaseUri()
        {
            var lic = SecretAppSettingReader.ReadSection<SecretAppSetting>(GlobalStaticConfiguration.App_Secret);
            return lic.FirebaseUri;
        }
        #endregion
    }
}
