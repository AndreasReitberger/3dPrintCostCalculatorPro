using MahApps.Metro.Controls.Dialogs;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class SelectSupplierViewModel : ViewModelBase
    {

        #region Properties

        [ObservableProperty]
        public partial ObservableCollection<Supplier> Suppliers { get; set; } = [];

        [ObservableProperty]
        public partial Supplier? SelectedSupplier { get; set; }

        [ObservableProperty]
        public partial IList SelectedSuppliers { get; set; } = new ArrayList();

        #endregion

        #region Constructor
        public SelectSupplierViewModel(
            Action<SelectSupplierViewModel> saveCommand,
            Action<SelectSupplierViewModel> cancelHandler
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
        public SelectSupplierViewModel(
            Action<SelectSupplierViewModel> saveCommand,
            Action<SelectSupplierViewModel> cancelHandler,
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
            List<Supplier> suppliers = await DatabaseHandler.Instance.GetSuppliersWithChildrenAsync();
            await DispatchManager.UpdateUIThreadSaveAsync(() =>
            {
                Suppliers = new(suppliers ?? []);
            });
        }
        #endregion
    }
}
