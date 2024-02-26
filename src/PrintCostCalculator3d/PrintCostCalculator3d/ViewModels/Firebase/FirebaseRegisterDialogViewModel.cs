using AndreasReitberger.Core.Utilities;
using MahApps.Metro.Controls.Dialogs;
using System.Security;
using System.Text.RegularExpressions;
using System.Windows.Input;
using RegexHelper = PrintCostCalculator3d.Utilities.RegexHelper;

namespace PrintCostCalculator3d.ViewModels.Firebase
{
    public partial class FirebaseRegisterDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        int minimumPasswordLength = 8;
        #endregion

        #region Properties

        [ObservableProperty]
        string name = string.Empty;

        [ObservableProperty]
        string email = string.Empty;
        partial void OnEmailChanged(string value) => ValidateEmail();

        [ObservableProperty]
        SecureString password = new();
        partial void OnPasswordChanged(SecureString value) => ValidatePassword();

        [ObservableProperty]
        SecureString passwordRepeat = new();
        partial void OnPasswordRepeatChanged(SecureString value) => ValidatePassword();

        [ObservableProperty]
        bool isPasswordEmpty = true;

        [ObservableProperty]
        bool isRepeatPasswordsEqual = false;

        [ObservableProperty]
        bool isPasswordMinimumLengthReached = false;

        [ObservableProperty]
        bool isEmailValid = false;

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
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region iCommands & Actions
        bool SaveCommand_CanExecute() => !IsPasswordEmpty && IsRepeatPasswordsEqual && IsPasswordMinimumLengthReached && !string.IsNullOrEmpty(Name) && IsEmailValid;
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion

        #region Methods
        void ValidatePassword()
        {
            IsPasswordEmpty = ((Password == null || Password.Length == 0) || (PasswordRepeat == null || PasswordRepeat.Length == 0));
            IsPasswordMinimumLengthReached = Password?.Length >= minimumPasswordLength;
            IsRepeatPasswordsEqual = !IsPasswordEmpty && SecureStringHelper.ConvertToString(Password).Equals(SecureStringHelper.ConvertToString(PasswordRepeat));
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
