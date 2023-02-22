using AndreasReitberger.Models;
using PrintCostCalculator3d.Models.Settings;
using System;


namespace PrintCostCalculator3d.Models.Events
{
    public class LicenseStateChangedEventArgs : EventArgs
    {
        public bool IsLicenseValid { get; set; } = false;
    }
}
