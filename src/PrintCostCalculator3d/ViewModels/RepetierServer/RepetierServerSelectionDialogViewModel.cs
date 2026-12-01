using AndreasReitberger.API.Repetier;
using MahApps.Metro.Controls.Dialogs;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class RepetierServerSelectionDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        [ObservableProperty]
        public partial RepetierClient? SelectedServer { get; set; }

        [ObservableProperty]
        public partial ObservableCollection<RepetierClient> Servers { get; set; } = [];

        [ObservableProperty]
        public partial string ErrorMessage { get; set; } = string.Empty;

        #endregion

        #region Constructor

        public RepetierServerSelectionDialogViewModel(
            Action<RepetierServerSelectionDialogViewModel> saveCommand,
            Action<RepetierServerSelectionDialogViewModel> cancelHandler,
            ObservableCollection<RepetierClient> ServerList,
            IDialogCoordinator dialogCoordinator
            )
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));

            _dialogCoordinator = dialogCoordinator;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            Servers = ServerList;
            SelectedServer = Servers?.FirstOrDefault();
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region Commands & Actions

        public RelayCommand SaveCommand { get; }

        public RelayCommand CancelCommand { get; }
        #endregion
    }
}
