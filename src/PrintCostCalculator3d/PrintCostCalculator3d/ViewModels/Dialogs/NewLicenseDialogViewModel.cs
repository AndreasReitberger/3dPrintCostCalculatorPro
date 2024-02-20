using AndreasReitberger.Core.Utilities;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
using System.Security;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public class NewLicenseDialogViewModel : ViewModelBase
    {
        #region Properties
        Guid _id = Guid.Empty;
        public Guid Id
        {
            get => _id;
            set
            {
                if (_id == value)
                    return;

                _id = value;
                OnPropertyChanged();
            }
        }
        string uniqueIdentifier = string.Empty;
        public string UniqueIdentifier
        {
            get => uniqueIdentifier;
            set
            {
                if (uniqueIdentifier == value)
                    return;

                uniqueIdentifier = value;
                OnPropertyChanged();
            }
        }

        string _name = "License";
        public string Name
        {
            get => _name;
        }

        string _text = string.Empty;
        public string Text
        {
            get => _text;
            set
            {
                if (value == _text)
                    return;

                _text = value;
                OnPropertyChanged();
            }
        }

        SecureString _license = new();
        public SecureString License
        {
            get => _license;
            set
            {
                if (value == _license)
                    return;

                _license = value;

                if (!IsLoading)
                {
                    HasCredentialInfoChanged();
                    ValidatePassword();
                }

                OnPropertyChanged();
            }
        }

        readonly CredentialInfo _credentialInfo;

        bool _credentialInfoChanged;
        public bool CredentialInfoChanged
        {
            get => _credentialInfoChanged;
            set
            {
                if (value == _credentialInfoChanged)
                    return;

                _credentialInfoChanged = value;
                OnPropertyChanged();
            }
        }

        bool _passwordIsEmpty;
        public bool PasswordIsEmpty
        {
            get => _passwordIsEmpty;
            set
            {
                if (value == _passwordIsEmpty)
                    return;

                _passwordIsEmpty = value;
                OnPropertyChanged();
            }
        }

        bool _licenseFormatIsValid;
        public bool LicenseFormatIsValid
        {
            get => _licenseFormatIsValid;
            set
            {
                if (value == _licenseFormatIsValid)
                    return;

                _licenseFormatIsValid = value;
                OnPropertyChanged();
            }
        }

        bool _isEdited;
        public bool IsEdited
        {
            get => _isEdited;
            set
            {
                if (value == _isEdited)
                    return;

                _isEdited = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor
        public NewLicenseDialogViewModel(Action<NewLicenseDialogViewModel> saveCommand, Action<NewLicenseDialogViewModel> cancelHandler, bool isEdited = false)
        {
            IsLoading = true;
            Id = LicenseManager.GetCurrentGUID();
            UniqueIdentifier = LicenseManager.GenerateUUID();

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            _isEdited = isEdited;

            _credentialInfo = new CredentialInfo();
            IsLoading = false;
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region ICommands & Actions
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion

        #region Methods
        public void HasCredentialInfoChanged()
        {
            CredentialInfoChanged = (_credentialInfo.Name != Name) || (SecureStringHelper.ConvertToString(_credentialInfo.Password) != SecureStringHelper.ConvertToString(License));
        }

        void ValidatePassword()
        {
            PasswordIsEmpty = License == null || License.Length == 0;
            LicenseFormatIsValid = LicenseManager.FormatCheck.IsMatch(SecureStringHelper.ConvertToString(License))
                || LicenseManager.FormatCheckEnvato.IsMatch(SecureStringHelper.ConvertToString(License));
            Text = !_licenseFormatIsValid ? Strings.LicenseFormatInvalid : Strings.LicenseFormatValid;
        }
        #endregion
    }
}
