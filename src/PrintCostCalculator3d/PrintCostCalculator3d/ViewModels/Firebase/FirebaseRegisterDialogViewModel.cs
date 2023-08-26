using AndreasReitberger.Core.Utilities;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Firebase;
using PrintCostCalculator3d.Utilities;
using System.Security;
using System.Text.RegularExpressions;
using System.Windows.Input;
using RegexHelper = PrintCostCalculator3d.Utilities.RegexHelper;

namespace PrintCostCalculator3d.ViewModels.Firebase
{
    public class FirebaseRegisterDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        int minimumPasswordLength = 8;
        #endregion

        #region Properties

        string name = string.Empty;
        public string Name
        {
            get => name;
            set
            {
                if (name == value) return;
                name = value;
                OnPropertyChanged();
            }
        }

        string email = string.Empty;
        public string Email
        {
            get => email;
            set
            {
                if (email == value) return;
                email = value;
                ValidateEmail();
                OnPropertyChanged();
            }
        }

        SecureString password;
        public SecureString Password
        {
            get => password;
            set
            {
                if (password == value) return;
                password = value;
                ValidatePassword();
                OnPropertyChanged();
            }
        }

        SecureString passwordRepeat;
        public SecureString PasswordRepeat
        {
            get => passwordRepeat;
            set
            {
                if (passwordRepeat == value) return;
                passwordRepeat = value;
                ValidatePassword();
                OnPropertyChanged();
            }
        }

        bool isPasswordEmpty = true;
        public bool IsPasswordIsEmpty
        {
            get => isPasswordEmpty;
            set
            {
                if (value == isPasswordEmpty)
                    return;

                isPasswordEmpty = value;
                OnPropertyChanged();
            }
        }

        bool isRepeatPasswordsEqual;
        public bool IsRepeatPasswordsEqual
        {
            get => isRepeatPasswordsEqual;
            set
            {
                if (value == isRepeatPasswordsEqual)
                    return;

                isRepeatPasswordsEqual = value;
                OnPropertyChanged();
            }
        }

        bool isPasswordMinimumLengthReached;
        public bool IsPasswordMinimumLengthReached
        {
            get => isPasswordMinimumLengthReached;
            set
            {
                if (value == isPasswordMinimumLengthReached)
                    return;

                isPasswordMinimumLengthReached = value;
                OnPropertyChanged();
            }
        }

        bool isEmailValid;
        public bool IsEmailValid
        {
            get => isEmailValid;
            set
            {
                if (value == isEmailValid)
                    return;

                isEmailValid = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor
        public FirebaseRegisterDialogViewModel(
            Action<FirebaseRegisterDialogViewModel> saveCommand,
            Action<FirebaseRegisterDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator)
        {
            SaveCommand = new RelayCommand(p => saveCommand(this), p => SaveCommand_CanExecute());
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region iCommands & Actions
        bool SaveCommand_CanExecute() => !IsPasswordIsEmpty && IsRepeatPasswordsEqual && IsPasswordMinimumLengthReached && !string.IsNullOrEmpty(Name) && IsEmailValid;
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion

        #region Methods
        void ValidatePassword()
        {
            IsPasswordIsEmpty = ((Password == null || Password.Length == 0) || (PasswordRepeat == null || PasswordRepeat.Length == 0));
            IsPasswordMinimumLengthReached = Password?.Length >= minimumPasswordLength;
            IsRepeatPasswordsEqual = !IsPasswordIsEmpty && SecureStringHelper.ConvertToString(Password).Equals(SecureStringHelper.ConvertToString(PasswordRepeat));
        }

        void ValidateEmail()
        {
            if (!string.IsNullOrEmpty(Email))
            {
                IsEmailValid = Regex.IsMatch(Email, RegexHelper.Email);
            }
            else IsEmailValid = false;
        }
        #endregion
    }
}
