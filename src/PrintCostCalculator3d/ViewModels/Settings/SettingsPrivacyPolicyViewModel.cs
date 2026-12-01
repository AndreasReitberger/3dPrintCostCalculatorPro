using MahApps.Metro.Controls.Dialogs;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsPrivacyPolicyViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator? _dialogCoordinator;
        #endregion

        #region Constructor, Load Settings
        public SettingsPrivacyPolicyViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            //LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
        }
        #endregion

        #region Methods
        public void OnViewVisible()
        {

        }

        public void OnViewHide()
        {

        }
        #endregion
    }
}
