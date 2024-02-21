using AndreasReitberger.Core.Utilities;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using System.Security;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class NewLicenseDialogViewModel : ViewModelBase
    {
        #region Variables

        readonly CredentialInfo _credentialInfo;
        #endregion

        #region Properties
        [ObservableProperty]
        Guid id = Guid.Empty;

        [ObservableProperty]
        string uniqueIdentifier = string.Empty;

        [ObservableProperty]
        string name = "License";

        [ObservableProperty]
        string text = string.Empty;

        [ObservableProperty]
        SecureString license = new();
        partial void OnLicenseChanged(SecureString value)
        {
            if (!IsLoading)
            {
                HasCredentialInfoChanged();
                ValidatePassword();
            }
        }

        [ObservableProperty]
        bool credentialInfoChanged;

        [ObservableProperty]
        bool passwordIsEmpty;

        [ObservableProperty]
        bool licenseFormatIsValid;

        [ObservableProperty]
        bool isEdited;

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

            IsEdited = isEdited;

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
