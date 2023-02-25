using PrintCostCalculator3d.Utilities;

namespace PrintCostCalculator3d.Models
{
    internal static class FirebaseSetup
    {
        #region Variablse
        public static string AuthKey()
        {        
            var lic = SecretAppSettingReader.ReadSection<SecretAppSetting>(GlobalStaticConfiguration.App_Secret);
            return lic.FirebaseSecret;            
        }
        public static string BaseUri()
        {
            var lic = SecretAppSettingReader.ReadSection<SecretAppSetting>(GlobalStaticConfiguration.App_Secret);
            return lic.FirebaseUri;            
        }
        #endregion
    }
}
