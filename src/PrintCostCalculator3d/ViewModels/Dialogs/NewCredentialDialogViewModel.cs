using AndreasReitberger.Core.Utilities;
using PrintCostCalculator3d.Models.Settings;
using System.Security;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class NewCredentialDialogViewModel : ViewModelBase
    {
        #region Variables

        readonly CredentialInfo _credentialInfo;
        #endregion

        #region Properties
        [ObservableProperty]
        public partial Guid Id { get; set; }

        [ObservableProperty]
        public partial string Name { get; set; }
        partial void OnNameChanged(string value)
        {
            if (!IsLoading)
                HasCredentialInfoChanged();
        }

        [ObservableProperty]
        public partial string Username { get; set; }
        partial void OnUsernameChanged(string value)
        {
            if (!IsLoading)
                HasCredentialInfoChanged();
        }

        [ObservableProperty]
        public partial SecureString Password { get; set; } = new();
        partial void OnPasswordChanged(SecureString value)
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
        public partial bool IsEdited { get; set; }

        #endregion

        #region Constructor
        public NewCredentialDialogViewModel(
            Action<NewCredentialDialogViewModel> saveCommand,
            Action<NewCredentialDialogViewModel> cancelHandler,
            bool isEdited = false,
            CredentialInfo? credentialInfo = null
            )
        {
            IsLoading = true;

            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));

            IsEdited = isEdited;

            _credentialInfo = credentialInfo ?? new CredentialInfo();

            Id = _credentialInfo.ID;
            Name = _credentialInfo.Name;
            Username = _credentialInfo.Username;
            Password = _credentialInfo.Password;

            IsLoading = false;
        }
        #endregion

        #region Methods
        public void HasCredentialInfoChanged()
        {
            CredentialInfoChanged = (_credentialInfo.Name != Name)
                || (_credentialInfo.Username != Username)
                || (SecureStringHelper.ConvertToString(_credentialInfo.Password) != SecureStringHelper.ConvertToString(Password)
                );
        }

        void ValidatePassword()
        {
            PasswordIsEmpty = (Password == null || Password.Length == 0);
        }
        #endregion

        #region Commands
        public RelayCommand SaveCommand { get; }

        public RelayCommand CancelCommand { get; }
        #endregion
    }
}
