using AndreasReitberger.Print3d.SQLite.CustomerAdditions;
using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class NewCustomerDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        [ObservableProperty]
        public partial bool IsEdit { get; set; }

        [ObservableProperty]
        public partial Guid Id { get; set; } = Guid.NewGuid();

        #region Customer

        [ObservableProperty]
        public partial string CustomerId { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string Salutation { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool IsCompany { get; set; } = false;

        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string LastName { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string VAT { get; set; } = string.Empty;

        [ObservableProperty]
        public partial ContactPerson? ContactPerson { get; set; }

        [ObservableProperty]
        public partial List<Address> Addresses { get; set; } = [];

        [ObservableProperty]
        public partial List<Email> EmailAddresses { get; set; } = [];

        [ObservableProperty]
        public partial List<PhoneNumber> PhoneNumbers { get; set; } = [];

        #endregion

        #region Input

        [ObservableProperty]
        public partial string PhoneNumber { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string Email { get; set; } = string.Empty;

        [ObservableProperty]
        public partial Address? Address { get; set; }

        #endregion

        #endregion

        #region Constructor, LoadSettings
        public NewCustomerDialogViewModel(
            Action<NewCustomerDialogViewModel> saveCommand,
            Action<NewCustomerDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            Customer3d? customer = null
            )
        {
            SaveCommand = new RelayCommand(() => saveCommand(this), SaveCommand_CanExecute);
            CancelCommand = new RelayCommand(() => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsEdit = customer is not null;
            try
            {
                Id = customer?.Id ?? Guid.NewGuid();
                //LoadItem(customer ?? new Printer3d());
                if (IsEdit)
                {
                    LoadItem(customer);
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
        void LoadItem(Customer3d customer)
        {
            // Load Id if material is not null
            CustomerId = customer.CustomerId;
            IsCompany = customer.IsCompany;
            Salutation = customer.Salutation;
            Name = customer.Name;
            LastName = customer.LastName;
            VAT = customer.VAT;
            ContactPerson = customer.ContactPerson;
            Addresses = customer.Addresses;
            EmailAddresses = customer.EmailAddresses;
            PhoneNumbers = customer.PhoneNumbers;
        }
        #endregion

        #region Commands & Actions
        public ICommand SaveCommand { get; set; }
        bool SaveCommand_CanExecute()
        {
            // Do nothing if no Pro license was found
            //var t = !string.IsNullOrEmpty(Name) && (IsCompany || !string.IsNullOrEmpty(LastName));
            return !string.IsNullOrEmpty(Name) && (IsCompany || !string.IsNullOrEmpty(LastName));
        }
        public ICommand CancelCommand { get; }

        #region Dialogs
        //public ICommand AddNewAddressCommand => new RelayCommand(async (p) => await AddNewAddress());
        [RelayCommand]
        async Task AddNewAddress()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewAddress };
                NewAddressDialogViewModel dialogViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Address address = InstanceConverter.GetAddressFromInstance(instance);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Addresses.Add(address);
                        OnPropertyChanged(nameof(Addresses));
                    });
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator
                );

                _dialog.Content = new NewAddressDialog()
                {
                    DataContext = dialogViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
        }
        #endregion

        #endregion

        #region LifeCycle
        async Task OnDialogVisibleAsync()
        {
            Customer3d customer = await DatabaseHandler.Instance.GetCustomerWithChildrenAsync(Id);
            await DispatchManager.UpdateUIThreadSaveAsync(() =>
            {
                LoadItem(customer);
            });
        }
        #endregion
    }
}
