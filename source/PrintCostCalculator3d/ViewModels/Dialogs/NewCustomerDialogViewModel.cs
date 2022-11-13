using AndreasReitberger.Print3d.Models;
using AndreasReitberger.Print3d.Models.CustomerAdditions;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.Views.Dialogs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public class NewCustomerDialogViewModel : ViewModelBase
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

        #region Customer

        string _customerId = string.Empty;
        public string CustomerId
        {
            get => _customerId;
            set
            {
                if (_customerId == value) return;
                _customerId = value;
                OnPropertyChanged();              
            }
        }

        string _salutation = string.Empty;
        public string Salutation
        {
            get => _salutation;
            set
            {
                if (_salutation == value) return;
                _salutation = value;
                OnPropertyChanged();              
            }
        }

        bool _isCompany = false;
        public bool IsCompany
        {
            get => _isCompany;
            set
            {
                if (_isCompany == value) return;
                _isCompany = value;
                OnPropertyChanged();
                
            }
        }

        string _name;
        public string Name
        {
            get => _name;
            set
            {
                if (_name == value) return;
                _name = value;
                OnPropertyChanged();
            }
        }

        string _lastName;
        public string LastName
        {
            get => _lastName;
            set
            {
                if (_lastName == value) return;
                _lastName = value;
                OnPropertyChanged();
            }
        }

        string _vat;
        public string VAT
        {
            get => _vat;
            set
            {
                if (_vat == value) return;
                _vat = value;
                OnPropertyChanged();
            }
        }

        ContactPerson _contactPerson;
        public ContactPerson ContactPerson
        {
            get => _contactPerson;
            set
            {
                if (_contactPerson == value) return;        
                _contactPerson = value;
                OnPropertyChanged();
                
            }
        }

        List<Address> _addresses = new();
        public List<Address> Addresses
        {
            get => _addresses;
            set
            {
                if (_addresses == value) return;
                _addresses = value;
                OnPropertyChanged();           
            }
        }

        List<Email> _emailAddresses = new();
        public List<Email> EmailAddresses
        {
            get { return _emailAddresses; }
            set
            {             
                if (_emailAddresses == value) return;
                _emailAddresses = value;
                OnPropertyChanged();
            }
        }

        List<PhoneNumber> _phoneNumbers = new();
        public List<PhoneNumber> PhoneNumbers
        {
            get => _phoneNumbers;
            set
            {
                if (_phoneNumbers == value) return;       
                _phoneNumbers = value;
                OnPropertyChanged();                
            }
        }

        #endregion

        #region Input
    
        string _phoneNumber = string.Empty;
        public string PhoneNumber
        {
            get => _phoneNumber;
            set
            {
                if (_phoneNumber == value) return;
                _phoneNumber = value;
                OnPropertyChanged();
            }
        }
    
        string _email = string.Empty;
        public string Email
        {
            get => _email;
            set
            {
                if (_email == value) return;
                _email = value;
                OnPropertyChanged();
            }
        }

        Address _address;
        public Address Address
        {
            get => _address;
            set
            {
                if (_address == value) return;
                _address = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #endregion

        #region Constructor, LoadSettings
        public NewCustomerDialogViewModel(
            Action<NewCustomerDialogViewModel> saveCommand, 
            Action<NewCustomerDialogViewModel> cancelHandler, 
            IDialogCoordinator dialogCoordinator, 
            Customer3d customer = null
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

            IsEdit = customer != null;
            try 
            {
                Id = customer?.Id ?? Guid.NewGuid();
                //LoadItem(customer ?? new Printer3d());
                if(IsEdit)
                {
                    LoadItem(customer);
                }
                logger.Info(string.Format(Strings.EventViewInitFormated, this.GetType().Name));
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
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
        public ICommand AddNewAddressCommand => new RelayCommand(async (p) => await AddNewAddressAction());
        async Task AddNewAddressAction()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewAddress };
                NewAddressDialogViewModel dialogViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Address address = InstanceConverter.GetAddressFromInstance(instance);
                    //address.CustomerId = Id;
                    DispatchManager.UpdateUIThreadSave(() => 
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
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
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
