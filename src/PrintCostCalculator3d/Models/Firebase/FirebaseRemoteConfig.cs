using CommunityToolkit.Mvvm.ComponentModel;

namespace PrintCostCalculator3d.Models.Firebase
{
    public partial class FirebaseRemoteConfig : ObservableObject
    {
        #region Properties
        [ObservableProperty]
        public partial bool AllowMauiMigration { get; set; } = false;

        [ObservableProperty]
        public partial string LicenseServerUri { get; set; } = "https://ar3dp.de";

        #endregion

        #region Overrides
        public override string ToString()
        {
            return JsonConvertHelper.ToSettingsString(this);
        }
        #endregion
    }
}
