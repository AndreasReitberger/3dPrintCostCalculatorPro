using CommunityToolkit.Mvvm.ComponentModel;

namespace PrintCostCalculator3d.Models.Firebase
{
    public partial class FirebaseRemoteConfig : ObservableObject
    {
        #region Properties
        [ObservableProperty]
        bool allowMauiMigration = false;

        [ObservableProperty]
        string licenseServerUri = "https://ar3dp.de";

        #endregion

        #region Overrides
        public override string ToString()
        {
            return JsonConvertHelper.ToSettingsString(this);
        }
        #endregion
    }
}
