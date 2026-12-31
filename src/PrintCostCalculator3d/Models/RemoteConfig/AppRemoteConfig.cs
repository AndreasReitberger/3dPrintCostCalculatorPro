using CommunityToolkit.Mvvm.ComponentModel;

namespace PrintCostCalculator3d.Models.RemoteConfig
{
    public partial class AppRemoteConfig : ObservableObject
    {
        #region Properties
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
