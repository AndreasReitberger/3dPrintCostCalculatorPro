namespace PrintCostCalculator3d.Utilities
{
    public class SecretAppSetting
    {
        public string SyncfusionApiKey { get; set; }
        public string FirebaseUri { get; set; }
        public string FirebaseSecret { get; set; }
        public string FirebaseApiKey { get; set; }
        public string FirebaseAuthDomain { get; set; }
#if AppCenter
        public string AppCenterKeyWindows { get; set; }
#endif
    }
}
