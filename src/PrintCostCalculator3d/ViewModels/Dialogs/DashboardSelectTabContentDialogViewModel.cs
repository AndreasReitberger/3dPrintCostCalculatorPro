using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using System.Collections.ObjectModel;
using System.Linq;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class DashboardSelectTabContentDialogViewModel : ViewModelBase
    {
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
            ) : base(dialogCoordinator)
        {
            DialogCoordinator = dialogCoordinator;

            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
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
