#if !OpenSource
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
        public partial Guid Id { get; set; } = Guid.Empty;

        [ObservableProperty]
        public partial string UniqueIdentifier { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string Name { get; set; } = "License";

        [ObservableProperty]
        public partial string Text { get; set; } = string.Empty;

        [ObservableProperty]
        public partial SecureString License { get; set; } = new();

        partial void OnLicenseChanged(SecureString value)
        {
            if (!IsLoading)
            {
                HasCredentialInfoChanged();
                ValidatePassword();
            }
        }

        [ObservableProperty]
        public partial bool CredentialInfoChanged { get; set; }

        [ObservableProperty]
        public partial bool PasswordIsEmpty { get; set; }

        [ObservableProperty]
        public partial bool LicenseFormatIsValid { get; set; }

        [ObservableProperty]
        public partial bool IsEdited { get; set; }

        #endregion

        #region Constructor
        public NewLicenseDialogViewModel(Action<NewLicenseDialogViewModel> saveCommand, Action<NewLicenseDialogViewModel> cancelHandler, bool isEdited = false)
        {
            IsLoading = true;
            Id = LicenseManager.GetCurrentGUID();
            UniqueIdentifier = LicenseManager.GenerateUUID();

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));

            IsEdited = isEdited;

            _credentialInfo = new CredentialInfo();
            IsLoading = false;
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region ICommands & Actions
        public RelayCommand SaveCommand { get; }

        public RelayCommand CancelCommand { get; }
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
            Text = !LicenseFormatIsValid ? Strings.LicenseFormatInvalid : Strings.LicenseFormatValid;
        }
        #endregion
    }
}
#endif