using AndreasReitberger.Core.Utilities;
using System.Security;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class CredentialsSetMasterPasswordDialogViewModel : ViewModelBase
    {
        #region Properties

        [ObservableProperty]
        SecureString password = new();
        partial void OnPasswordChanged(SecureString value) => ValidatePassword();

        [ObservableProperty]
        SecureString passwordRepeat = new();
        partial void OnPasswordRepeatChanged(SecureString value) => ValidatePassword();

        [ObservableProperty]
        bool isPasswordEmpty = true;

        [ObservableProperty]
        bool isRepeatPasswordsEqual;

        #endregion

        #region Constructor
        public CredentialsSetMasterPasswordDialogViewModel(
            Action<CredentialsSetMasterPasswordDialogViewModel> saveCommand,
            Action<CredentialsSetMasterPasswordDialogViewModel> cancelHandler
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
        }
        #endregion

        #region Commands
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion

        #region Methods
        void ValidatePassword()
        {
            IsPasswordIsEmpty = ((Password == null || Password.Length == 0) || (PasswordRepeat == null || PasswordRepeat.Length == 0));
            IsRepeatPasswordsEqual = !IsPasswordIsEmpty && SecureStringHelper.ConvertToString(Password).Equals(SecureStringHelper.ConvertToString(PasswordRepeat));
        }
        #endregion
    }
}
