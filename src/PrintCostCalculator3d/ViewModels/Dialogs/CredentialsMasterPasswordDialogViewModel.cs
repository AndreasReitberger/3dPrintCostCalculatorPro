using System.Security;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class CredentialsMasterPasswordDialogViewModel : ViewModelBase
    {
        #region Properties
        [ObservableProperty]
        SecureString password = new();
        partial void OnPasswordChanged(SecureString value) => ValidatePassword();

        [ObservableProperty]
        bool isPasswordEmpty;
        #endregion

        #region Ctor
        public CredentialsMasterPasswordDialogViewModel(
            Action<CredentialsMasterPasswordDialogViewModel> okCommand,
            Action<CredentialsMasterPasswordDialogViewModel> cancelHandler
            )
        {
            OkCommand = new RelayCommand(p => okCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
        }
        #endregion

        #region Commands
        public ICommand OkCommand { get; }

        public ICommand CancelCommand { get; }

        #endregion

        #region Methods
        void ValidatePassword()
        {
            IsPasswordEmpty = (Password == null || Password.Length == 0);
        }
        #endregion
    }
}
