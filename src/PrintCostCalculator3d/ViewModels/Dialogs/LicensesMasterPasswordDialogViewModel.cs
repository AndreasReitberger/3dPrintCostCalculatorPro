using System.Security;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class LicensesMasterPasswordDialogViewModel : ViewModelBase
    {
        #region Properties

        [ObservableProperty]
        public partial SecureString Password { get; set; } = new();
        partial void OnPasswordChanged(SecureString value) => ValidatePassword();

        [ObservableProperty]
        public partial bool IsPasswordEmpty { get; set; }

        #endregion

        #region Constructor
        public LicensesMasterPasswordDialogViewModel(
            Action<LicensesMasterPasswordDialogViewModel> okCommand,
            Action<LicensesMasterPasswordDialogViewModel> cancelHandler
            )
        {
            OkCommand = new RelayCommand(() => okCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));
        }
        #endregion

        #region Commands
        public ICommand OkCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion

        #region Methods
        void ValidatePassword()
        {
            IsPasswordEmpty = Password == null || Password.Length == 0;
        }
        #endregion
    }
}
