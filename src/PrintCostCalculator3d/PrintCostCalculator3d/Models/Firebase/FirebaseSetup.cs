using PrintCostCalculator3d.Utilities;

namespace PrintCostCalculator3d.Models
{
    internal static class FirebaseSetup
    {
        #region Variable
        public static string AuthKey()
        {
#if NET7_0_OR_GREATER
            var lic = SecretAppSettingReader.ReadSection<SecretAppSetting>(GlobalStaticConfiguration.App_Secret);
            return lic.FirebaseSecret;
#else
            return "";
#endif
        }
        public static string BaseUri()
        {
#if NET7_0_OR_GREATER
            var lic = SecretAppSettingReader.ReadSection<SecretAppSetting>(GlobalStaticConfiguration.App_Secret);
            return lic.FirebaseUri;
#else
            return "";
#endif
        }
        #endregion
    }
}
