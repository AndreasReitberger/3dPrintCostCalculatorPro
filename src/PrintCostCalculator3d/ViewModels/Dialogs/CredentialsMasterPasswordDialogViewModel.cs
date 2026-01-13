using System.Security;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class CredentialsMasterPasswordDialogViewModel : ViewModelBase
    {
        #region Properties
        [ObservableProperty]
        public partial SecureString Password { get; set; } = new();

        partial void OnPasswordChanged(SecureString value) => ValidatePassword();

        [ObservableProperty]
        public partial bool IsPasswordEmpty { get; set; }
        #endregion

        #region Ctor
        public CredentialsMasterPasswordDialogViewModel(
            Action<CredentialsMasterPasswordDialogViewModel> okCommand,
            Action<CredentialsMasterPasswordDialogViewModel> cancelHandler
            )
        {
            OkCommand = new RelayCommand(() => okCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));
        }
        #endregion

        #region Commands
        public RelayCommand OkCommand { get; }

        public RelayCommand CancelCommand { get; }

        #endregion

        #region Methods
        void ValidatePassword()
        {
            IsPasswordEmpty = (Password == null || Password.Length == 0);
        }
        #endregion
    }
}
