#if !OpenSource
#endif
using System;

namespace PrintCostCalculator3d.Models.Settings
{
    public class LicenseInfoSerializable
    {
        public Guid ID { get; set; }
        public string License { get; set; }

        public bool IsValid { get; set; }
        public DateTime LastLicenseCheck { get; set; }

        public LicenseInfoSerializable()
        {

        }

        public LicenseInfoSerializable(Guid id, string license, bool valid, DateTime LastCheck)
        {
            ID = id;
            License = license;
            IsValid = valid;
            LastLicenseCheck = LastCheck;
        }
    }
}