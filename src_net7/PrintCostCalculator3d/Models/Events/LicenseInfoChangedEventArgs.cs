using AndreasReitberger.Models;
using PrintCostCalculator3d.Models.Settings;
using System;


namespace PrintCostCalculator3d.Models.Events
{
    public class LicenseInfoChangedEventArgs : EventArgs
    {
        public LicenseInfo Info { get; set; }
        public bool IsLicenseValid { get; set; } = false;
    }
}
