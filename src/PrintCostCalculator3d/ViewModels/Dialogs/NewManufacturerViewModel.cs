using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Views.Dialogs;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class NewManufacturerViewModel : ViewModelBase
    {

        #region Properties
        [ObservableProperty]
        public partial bool IsEdit { get; set; }

        [ObservableProperty]
        public partial Guid Id { get; set; } = Guid.NewGuid();

        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string DebitorNumber { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string CountryCode { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string ShopUri { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool IsActive { get; set; } = true;

        #endregion

        #region Constructors
        public NewManufacturerViewModel(
            Action<NewManufacturerViewModel> saveCommand,
            Action<NewManufacturerViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            Manufacturer? manufacturer = null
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
            IsEdit = manufacturer is not null;
            try
            {
                LoadItem(manufacturer ?? new Manufacturer() { IsActive = true });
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

        #region Commands & Actions

        //public ICommand LoadFromSupplierCommand => new RelayCommand(async (p) => await LoadFromSupplier());
        [RelayCommand]
        async Task LoadFromSupplier()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.Suppliers };
                SelectSupplierViewModel newViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Name = instance.SelectedSupplier.Name;
                        DebitorNumber = instance.SelectedSupplier.DebitorNumber;
                        IsActive = instance.SelectedSupplier.IsActive;
                        ShopUri = instance.SelectedSupplier.Website;
                    });

                }, instance =>
                {
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                DialogCoordinator
                );
                _dialog.Content = new SelectSupplierDialog()
                {
                    DataContext = newViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
        }
        public RelayCommand SaveCommand { get; }

        public RelayCommand CancelCommand { get; }
        #endregion

        #region Methods
        void LoadItem(Manufacturer manufacturer)
        {
            // Load Id if material is not null
            if (manufacturer is not null && manufacturer.Id != Guid.Empty)
                Id = manufacturer.Id;

            Name = manufacturer.Name;
            DebitorNumber = manufacturer.DebitorNumber;
            IsActive = manufacturer.IsActive;
            ShopUri = manufacturer.Website;
            CountryCode = manufacturer.CountryCode;
        }
        #endregion
    }
}
