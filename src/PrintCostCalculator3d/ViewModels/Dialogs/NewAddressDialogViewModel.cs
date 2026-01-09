using AndreasReitberger.Print3d.SQLite.CustomerAdditions;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Resources.Localization;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class NewAddressDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        [ObservableProperty]
        public partial bool IsEdit { get; set; }

        [ObservableProperty]
        public partial Guid Id { get; set; } = Guid.NewGuid();

        #region Address

        [ObservableProperty]
        public partial string Supplement { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string Street { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string Zip { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string City { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string CountryCode { get; set; } = string.Empty;

        #endregion

        #endregion

        #region Constructor, LoadSettings
        public NewAddressDialogViewModel(
            Action<NewAddressDialogViewModel> saveCommand,
            Action<NewAddressDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            Address? address = null
            )
        {
            SaveCommand = new RelayCommand(() => saveCommand(this), SaveCommand_CanExecute);
            CancelCommand = new RelayCommand(() => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsEdit = address is not null;
            try
            {
                Id = address?.Id ?? Guid.NewGuid();
                if (IsEdit)
                {
                    LoadItem(address);
                }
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

        #region Methods
        void LoadItem(Address address)
        {
            // Load Id if material is not null
            Supplement = address.Supplement;
            Street = address.Street;
            Zip = address.Zip;
            City = address.City;
            CountryCode = address.CountryCode;
        }
        #endregion

        #region Commands & Actions
        public ICommand SaveCommand { get; set; }
        bool SaveCommand_CanExecute()
        {
            // Do nothing if no Pro license was found
            //var t = !string.IsNullOrEmpty(Name) && (IsCompany || !string.IsNullOrEmpty(LastName));
            return !string.IsNullOrEmpty(Street) && !string.IsNullOrEmpty(Zip) && !string.IsNullOrEmpty(City);
        }
        public ICommand CancelCommand { get; }
        #endregion

        #region LifeCycle
        async Task OnDialogVisibleAsync()
        {
            Address address = await DatabaseHandler.Instance.GetAddressWithChildrenAsync(Id);
            await DispatchManager.UpdateUIThreadSaveAsync(() =>
            {
                LoadItem(address);
            });
        }
        #endregion
    }
}
