using AndreasReitberger.Core.Utilities;
using System.Security;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class CredentialsSetMasterPasswordDialogViewModel : ViewModelBase
    {
        #region Properties

        [ObservableProperty]
        public partial SecureString Password { get; set; } = new();
        partial void OnPasswordChanged(SecureString value) => ValidatePassword();

        [ObservableProperty]
        public partial SecureString PasswordRepeat { get; set; } = new();
        partial void OnPasswordRepeatChanged(SecureString value) => ValidatePassword();

        [ObservableProperty]
        public partial bool IsPasswordEmpty { get; set; } = true;

        [ObservableProperty]
        public partial bool IsRepeatPasswordsEqual { get; set; }

        #endregion

        #region Constructor
        public CredentialsSetMasterPasswordDialogViewModel(
            Action<CredentialsSetMasterPasswordDialogViewModel> saveCommand,
            Action<CredentialsSetMasterPasswordDialogViewModel> cancelHandler
            )
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));
        }
        #endregion

        #region Commands
        public RelayCommand SaveCommand { get; }

        public RelayCommand CancelCommand { get; }
        #endregion

        #region Methods
        void ValidatePassword()
        {
            IsPasswordEmpty = ((Password == null || Password.Length == 0) || (PasswordRepeat == null || PasswordRepeat.Length == 0));
            IsRepeatPasswordsEqual = !IsPasswordEmpty && SecureStringHelper.ConvertToString(Password).Equals(SecureStringHelper.ConvertToString(PasswordRepeat));
        }
        #endregion
    }
}
