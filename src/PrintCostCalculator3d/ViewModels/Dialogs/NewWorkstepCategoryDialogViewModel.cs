using PrintCostCalculator3d.Resources.Localization;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class NewWorkstepCategoryDialogViewModel : ViewModelBase
    {
        #region Properties
        [ObservableProperty]
        string name = string.Empty;

        #endregion

        #region Constructor
        public NewWorkstepCategoryDialogViewModel(
            Action<NewWorkstepCategoryDialogViewModel> saveCommand,
            Action<NewWorkstepCategoryDialogViewModel> cancelHandler
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, this.GetType().Name));
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region ICommands & Actions
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion
    }
}
