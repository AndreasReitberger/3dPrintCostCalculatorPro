using MahApps.Metro.Controls.Dialogs;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class SelectManufacturerViewModel : ViewModelBase
    {

        #region Properties


        [ObservableProperty]
        public partial Manufacturer? SelectedManufacturer { get; set; }

        [ObservableProperty]
        public partial IList SelectedManufacturers { get; set; } = new ArrayList();

        #endregion

        #region Constructor, LoadSettings
        public SelectManufacturerViewModel(
            Action<SelectManufacturerViewModel> saveCommand,
            Action<SelectManufacturerViewModel> cancelHandler
            )
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            Task.Run(OnDialogVisibleAsync);
        }
        public SelectManufacturerViewModel(
            Action<SelectManufacturerViewModel> saveCommand,
            Action<SelectManufacturerViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator
            ) : base(dialogCoordinator)
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));

            DialogCoordinator = dialogCoordinator;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            Task.Run(OnDialogVisibleAsync);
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

        #region LifeCycle
        async Task OnDialogVisibleAsync()
        {
            List<Manufacturer> manufacturers = await DatabaseHandler.Instance.GetManufacturersWithChildrenAsync();
            await DispatchManager.UpdateUIThreadSaveAsync(() =>
            {
                Manufacturers = new(manufacturers ?? []);
            });
        }
        #endregion
    }
}
