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
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string Email { get; set; } = string.Empty;
        partial void OnEmailChanged(string value) => ValidateEmail();

        [ObservableProperty]
        public partial SecureString Password { get; set; } = new();
        partial void OnPasswordChanged(SecureString value) => ValidatePassword();

        [ObservableProperty]
        public partial SecureString PasswordRepeat { get; set; } = new();
        partial void OnPasswordRepeatChanged(SecureString value) => ValidatePassword();

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        public partial bool IsPasswordEmpty { get; set; } = true;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        public partial bool IsRepeatPasswordsEqual { get; set; } = false;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        public partial bool IsPasswordMinimumLengthReached { get; set; } = false;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        public partial bool IsEmailValid { get; set; } = false;

        #endregion

        #region Constructor
        public FirebaseRegisterDialogViewModel(
            Action<FirebaseRegisterDialogViewModel> saveCommand,
            Action<FirebaseRegisterDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator)
        {
            SaveCommand = new RelayCommand(() => saveCommand(this), SaveCommand_CanExecute);
            CancelCommand = new RelayCommand(() => cancelHandler(this));

            _dialogCoordinator = dialogCoordinator;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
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
        public RelayCommand SaveCommand { get; }

        public RelayCommand CancelCommand { get; }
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
