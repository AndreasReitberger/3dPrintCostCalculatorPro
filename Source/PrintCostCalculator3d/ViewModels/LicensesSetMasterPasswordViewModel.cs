using AndreasReitberger.Utilities;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public class LicensesSetMasterPasswordViewModel : ViewModelBase
    {
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }

        SecureString _password = new SecureString();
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

        SecureString _passwordRepeat = new SecureString();
        public SecureString PasswordRepeat
        {
            get => _passwordRepeat;
            set
            {
                if (value == _passwordRepeat)
                    return;

                _passwordRepeat = value;

                ValidatePassword();

                OnPropertyChanged();
            }
        }

        bool _isPasswordEmpty = true;
        public bool IsPasswordIsEmpty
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

        bool _isRepeatPasswordsEqual;
        public bool IsRepeatPasswordsEqual
        {
            get => _isRepeatPasswordsEqual;
            set
            {
                if (value == _isRepeatPasswordsEqual)
                    return;

                _isRepeatPasswordsEqual = value;
                OnPropertyChanged();
            }
        }

        void ValidatePassword()
        {
            IsPasswordIsEmpty = ((Password == null || Password.Length == 0) || (PasswordRepeat == null || PasswordRepeat.Length == 0));

            IsRepeatPasswordsEqual = !IsPasswordIsEmpty && SecureStringHelper.ConvertToString(Password).Equals(SecureStringHelper.ConvertToString(PasswordRepeat));
        }

        public LicensesSetMasterPasswordViewModel(Action<LicensesSetMasterPasswordViewModel> saveCommand, Action<LicensesSetMasterPasswordViewModel> cancelHandler)
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
        }
    }
}
