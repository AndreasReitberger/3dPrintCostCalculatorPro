using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System.Windows.Input;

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

        #region iCommands & Actions
        public ICommand BrowseFileCommand => new RelayCommand(p => BrowseFileAction());

        void BrowseFileAction()
        {
            var openFileDialog = new System.Windows.Forms.OpenFileDialog
            {
                Filter = StaticStrings.FilterGCodeFile
            };

            if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {

            }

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
