#if AppCenter
namespace PrintCostCalculator3d.Models.AppCenter
{
    public static class AppCenterKeyManager
    {
        public static string WindowsKey()
        {
            SecretAppSetting lic = SecretAppSettingReader.ReadSection<SecretAppSetting>(GlobalStaticConfiguration.App_Secret);
            return lic?.AppCenterKeyWindows;
        }
    }
}
#endif