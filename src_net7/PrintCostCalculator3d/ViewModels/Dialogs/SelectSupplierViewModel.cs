using AndreasReitberger.Print3d.SQLite;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    class SelectSupplierViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        ObservableCollection<Supplier> _suppliers = new();
        public ObservableCollection<Supplier> Suppliers
        {
            get => _suppliers;
            set
            {
                if (value == _suppliers)
                    return;

                _suppliers = value;
                OnPropertyChanged();
            }
        }

        Supplier _SelectedSupplier;
        public Supplier SelectedSupplier
        {
            get => _SelectedSupplier;
            set
            {
                if (value == _SelectedSupplier)
                    return;

                _SelectedSupplier = value;
                OnPropertyChanged();
            }
        }

        IList _SelectedSuppliers = new ArrayList();
        public IList SelectedSuppliers
        {
            get => _SelectedSuppliers;
            set
            {
                if (value == _SelectedSuppliers)
                    return;

                _SelectedSuppliers = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor
        public SelectSupplierViewModel(
            Action<SelectSupplierViewModel> saveCommand,
            Action<SelectSupplierViewModel> cancelHandler
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            Task.Run(async () => await OnDialogVisibleAsync());
        }
        public SelectSupplierViewModel(
            Action<SelectSupplierViewModel> saveCommand,
            Action<SelectSupplierViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            Task.Run(async () => await OnDialogVisibleAsync());
        }


        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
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
                Suppliers = new(suppliers ?? new());
            });
        }
        #endregion
    }
}
