using MahApps.Metro.Controls.Dialogs;

namespace PrintCostCalculator3d.ViewModels
{
    class SettingsPrivacyPolicyViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Constructor, Load Settings
        public SettingsPrivacyPolicyViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
        }
        #endregion

        #region Methods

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
