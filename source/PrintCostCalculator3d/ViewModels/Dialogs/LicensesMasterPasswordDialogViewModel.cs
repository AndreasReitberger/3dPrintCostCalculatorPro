using PrintCostCalculator3d.Utilities;
using System;
using System.Security;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public class LicensesMasterPasswordDialogViewModel : ViewModelBase
    {
        #region Properties
        SecureString _password = new();
        public SecureString Password
        {
            get => _password;
            set
            {
                if (value == _password)
                    return;

                _password = value;
                ValidatePassword();
                OnPropertyChanged();
            }
        }

        bool _isPasswordEmpty;
        public bool IsPasswordEmpty
        {
            get => _isPasswordEmpty;
            set
            {
                if (value == _isPasswordEmpty)
                    return;

                _isPasswordEmpty = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor
        public LicensesMasterPasswordDialogViewModel(
            Action<LicensesMasterPasswordDialogViewModel> okCommand,
            Action<LicensesMasterPasswordDialogViewModel> cancelHandler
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
            IsPasswordEmpty = Password == null || Password.Length == 0;
        }
        #endregion
    }
}
