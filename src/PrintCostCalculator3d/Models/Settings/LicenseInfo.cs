
using System;
using System.Security;


namespace PrintCostCalculator3d.Models.Settings
{
    public class LicenseInfo
    {
        public Guid ID { get; set; }
        public string UUID { get; set; }
        public bool IsLicenseActive { get; set; }
        public DateTime LastLicenseCheck { get; set; }

        public SecureString License { get; set; } = new SecureString();
        public bool IsLicenseKeyValid { get => ValidateLicenseKeyProvided(); }

        public LicenseInfo()
        {
            ID = Guid.NewGuid();
        }

        public LicenseInfo(Guid id)
        {
            ID = id;
        }

        public LicenseInfo(Guid id, SecureString license)
        {
            ID = id;
            License = license;
        }

        public LicenseInfo(Guid id, SecureString license, bool valid, DateTime lastCheck)
        {
            ID = id;
            License = license;
            IsLicenseActive = valid;
            LastLicenseCheck = lastCheck;
        }

        #region Methods
        public bool ValidateLicenseKeyProvided()
        {
            return License?.Length > 0;
        }
        #endregion
    }
}