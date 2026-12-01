using AndreasReitberger.API.Repetier.Models;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Resources.Localization;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class RepetierMessageDialogViewModel : ViewModelBase
    {
        #region Properties

        [ObservableProperty]
        public partial RepetierMessage? Message { get; set; }

        #endregion

        #region Constructor
        public RepetierMessageDialogViewModel(Action<RepetierMessageDialogViewModel> saveCommand,
            Action<RepetierMessageDialogViewModel> cancelHandler, RepetierMessage message, IDialogCoordinator? dialogCoordinator = null) : base(dialogCoordinator)
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));

            DialogCoordinator = dialogCoordinator ?? MahApps.Metro.Controls.Dialogs.DialogCoordinator.Instance;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            try
            {
                Message = message;
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region iCommands & Actions
        public RelayCommand SaveCommand { get; }

        public RelayCommand CancelCommand { get; }
        #endregion
    }

}
