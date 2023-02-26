using PrintCostCalculator3d.Utilities;

namespace PrintCostCalculator3d.Models
{
    internal static class FirebaseSetup
    {
        #region Variablse
        public static string AuthKey()
        {
#if NET7_0_OR_GREATER
            var lic = SecretAppSettingReader.ReadSection<SecretAppSetting>(GlobalStaticConfiguration.App_Secret);
            return lic.FirebaseSecret;
#else
            return "VYtufjvl7JrSJB9wKO9NZ3R5AzA3Kf5fiXXODreq";
#endif
        }
        public static string BaseUri()
        {
#if NET7_0_OR_GREATER
            var lic = SecretAppSettingReader.ReadSection<SecretAppSetting>(GlobalStaticConfiguration.App_Secret);
            return lic.FirebaseUri;
#else
            return "https://d-print-cost-calculator-app.firebaseio.com";
#endif
        }
        #endregion
    }
}
