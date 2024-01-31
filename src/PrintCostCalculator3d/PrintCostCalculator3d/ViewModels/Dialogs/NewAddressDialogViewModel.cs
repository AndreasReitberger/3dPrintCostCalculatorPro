using AndreasReitberger.Print3d.SQLite.CustomerAdditions;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public class NewAddressDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        bool _isEdit;
        public bool IsEdit
        {
            get => _isEdit;
            set
            {
                if (value == _isEdit)
                    return;

                _isEdit = value;
                OnPropertyChanged();
            }
        }

        Guid _id = Guid.NewGuid();
        public Guid Id
        {
            get => _id;
            set
            {
                if (_id == value) return;
                _id = value;
                OnPropertyChanged();

            }
        }

        #region Address

        string _supplement = string.Empty;
        public string Supplement
        {
            get => _supplement;
            set
            {
                if (_supplement == value) return;
                _supplement = value;
                OnPropertyChanged();
            }
        }

        string _street = string.Empty;
        public string Street
        {
            get => _street;
            set
            {
                if (_street == value) return;
                _street = value;
                OnPropertyChanged();
            }
        }

        string _zip = string.Empty;
        public string Zip
        {
            get => _zip;
            set
            {
                if (_zip == value) return;
                _zip = value;
                OnPropertyChanged();
            }
        }

        string _city = string.Empty;
        public string City
        {
            get => _city;
            set
            {
                if (_city == value) return;
                _city = value;
                OnPropertyChanged();
            }
        }

        string _countryCode = string.Empty;
        public string CountryCode
        {
            get => _countryCode;
            set
            {
                if (_countryCode == value) return;
                _countryCode = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #endregion

        #region Constructor, LoadSettings
        public NewAddressDialogViewModel(
            Action<NewAddressDialogViewModel> saveCommand,
            Action<NewAddressDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            Address address = null
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this), p => SaveCommand_CanExecute());
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsLoading = true;
            LoadSettings();
            IsLoading = false;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsEdit = address != null;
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

        void LoadSettings()
        {

        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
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
