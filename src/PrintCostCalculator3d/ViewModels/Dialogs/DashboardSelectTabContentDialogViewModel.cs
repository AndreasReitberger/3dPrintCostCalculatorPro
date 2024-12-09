using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class DashboardSelectTabContentDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        [ObservableProperty]
        ObservableCollection<string> tabContents = [];

        [ObservableProperty]
        DashboardTabContentType tabContent;

        #endregion

        #region EnumCollections

        #region ContentTypes

        [ObservableProperty]
        ObservableCollection<DashboardTabContentType> contentTypes = new(
            Enum.GetValues(typeof(DashboardTabContentType)).Cast<DashboardTabContentType>().ToList()
            );

        #endregion

        #endregion

        #region Constructor
        public DashboardSelectTabContentDialogViewModel(
            Action<DashboardSelectTabContentDialogViewModel> saveCommand,
            Action<DashboardSelectTabContentDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator
            )
        {
            _dialogCoordinator = dialogCoordinator;

            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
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
