using AndreasReitberger.Core.Utilities;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Utilities;
using System;
using System.Security;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public class NewCredentialDialogViewModel : ViewModelBase
    {
        #region Properties
        Guid _id;
        public Guid Id
        {
            get => _id;
            set
            {
                if (_id == value)
                    return;

                _id = value;
                OnPropertyChanged();
            }
        }

        string _name;
        public string Name
        {
            get => _name;
            set
            {
                if (_name == value)
                    return;

                _name = value;

                if (!IsLoading)
                    HasCredentialInfoChanged();

                OnPropertyChanged();
            }
        }

        string _username;
        public string Username
        {
            get => _username;
            set
            {
                if (_username == value)
                    return;

                _username = value;

                if (!IsLoading)
                    HasCredentialInfoChanged();

                OnPropertyChanged();
            }
        }

        SecureString _password = new();
        public SecureString Password
        {
            get => _password;
            set
            {
                if (value == _password)
                    return;

                _password = value;

                if (!IsLoading)
                {
                    HasCredentialInfoChanged();
                    ValidatePassword();
                }

                OnPropertyChanged();
            }
        }

        readonly CredentialInfo _credentialInfo;

        bool _credentialInfoChanged;
        public bool CredentialInfoChanged
        {
            get => _credentialInfoChanged;
            set
            {
                if (value == _credentialInfoChanged)
                    return;

                _credentialInfoChanged = value;
                OnPropertyChanged();
            }
        }

        bool _passwordIsEmpty;
        public bool PasswordIsEmpty
        {
            get => _passwordIsEmpty;
            set
            {
                if (value == _passwordIsEmpty)
                    return;

                _passwordIsEmpty = value;
                OnPropertyChanged();
            }
        }

        bool _isEdited;
        public bool IsEdited
        {
            get => _isEdited;
            set
            {
                if (value == _isEdited)
                    return;

                _isEdited = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor
        public NewCredentialDialogViewModel(
            Action<NewCredentialDialogViewModel> saveCommand,
            Action<NewCredentialDialogViewModel> cancelHandler,
            bool isEdited = false,
            CredentialInfo credentialInfo = null
            )
        {
            IsLoading = true;

            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            _isEdited = isEdited;

            _credentialInfo = credentialInfo ?? new CredentialInfo();

            Id = _credentialInfo.ID;
            Name = _credentialInfo.Name;
            Username = _credentialInfo.Username;
            Password = _credentialInfo.Password;

            IsLoading = false;
        }
        #endregion

        #region Methods
        public void HasCredentialInfoChanged()
        {
            CredentialInfoChanged = (_credentialInfo.Name != Name) 
                || (_credentialInfo.Username != Username) 
                || (SecureStringHelper.ConvertToString(_credentialInfo.Password) != SecureStringHelper.ConvertToString(Password)
                );
        }

        void ValidatePassword()
        {
            PasswordIsEmpty = (Password == null || Password.Length == 0);
        }
        #endregion

        #region Commands
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion
    }
}
