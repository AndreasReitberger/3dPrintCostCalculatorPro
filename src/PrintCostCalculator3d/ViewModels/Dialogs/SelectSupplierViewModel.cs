using MahApps.Metro.Controls.Dialogs;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class SelectSupplierViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator? _dialogCoordinator;
        #endregion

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

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            Task.Run(OnDialogVisibleAsync);
        }
        public SelectSupplierViewModel(
            Action<SelectSupplierViewModel> saveCommand,
            Action<SelectSupplierViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator
            )
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));

            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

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
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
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
