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
        public partial ObservableCollection<string> TabContents { get; set; } = [];

        [ObservableProperty]
        public partial DashboardTabContentType TabContent { get; set; }

        #endregion

        #region EnumCollections

        #region ContentTypes

        [ObservableProperty]
        public partial ObservableCollection<DashboardTabContentType> ContentTypes { get; set; } = new(
            [.. Enum.GetValues<DashboardTabContentType>().Cast<DashboardTabContentType>()]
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

            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));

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
