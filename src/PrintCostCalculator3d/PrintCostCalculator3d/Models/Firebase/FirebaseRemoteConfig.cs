using CommunityToolkit.Mvvm.ComponentModel;

namespace PrintCostCalculator3d.Models.Firebase
{
    public partial class FirebaseRemoteConfig : ObservableObject
    {
        #region Properties
        [ObservableProperty]
        bool allowMauiMigration = false;

        #endregion

        #region Overrides
        public override string ToString()
        {
            return JsonConvertHelper.ToSettingsString(this);
        }
        #endregion
    }
}
