using AndreasReitberger.API.OctoPrint;
using MahApps.Metro.Controls.Dialogs;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class OctoPrintServerSelectionDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        [ObservableProperty]
        OctoPrintClient? selectedServer;

        [ObservableProperty]
        ObservableCollection<OctoPrintClient> servers = [];

        [ObservableProperty]
        string errorMessage = string.Empty;

        #endregion

        #region Constructor

        public OctoPrintServerSelectionDialogViewModel(
            Action<OctoPrintServerSelectionDialogViewModel> saveCommand,
            Action<OctoPrintServerSelectionDialogViewModel> cancelHandler,
            ObservableCollection<OctoPrintClient> ServerList,
            IDialogCoordinator dialogCoordinator
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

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

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion
    }
}
