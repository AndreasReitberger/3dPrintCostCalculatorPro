using PrintCostCalculator3d.Models.Settings;


namespace PrintCostCalculator3d.Models.Events
{
    public class LicenseInfoChangedEventArgs : EventArgs
    {
        public LicenseInfo? Info { get; set; }
        public bool IsLicenseValid { get; set; } =

#if !OpenSource
            false;
#else
            true;
#endif
    }
}