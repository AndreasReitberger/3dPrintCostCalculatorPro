using AndreasReitberger;
using AndreasReitberger.API.Repetier;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public class RepetierServerProNewServerDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        bool _isEdit;
        public bool IsEdit
        {
            get => _isEdit;
            set
            {
                if (value == _isEdit)
                    return;

                _isEdit = value;
                OnPropertyChanged();
            }
        }

        Guid _id = Guid.NewGuid();
        public Guid Id
        {
            get => _id;
            set
            {
                if (_id == value) return;
                _id = value;
                OnPropertyChanged();

            }
        }

        string _serverName;
        public string ServerName
        {
            get => _serverName;
            set
            {
                if (_serverName == value) return;
                _serverName = value;
                OnPropertyChanged();
            }
        }

        string _address;
        public string Address
        {
            get => _address;
            set
            {
                if (_address == value) return;
                _address = value;
                OnPropertyChanged();
            }
        }

        int _port = GlobalStaticConfiguration.RepetierServerPro_DefaultPort;
        public int Port
        {
            get => _port;
            set
            {
                if (_port == value) return;
                _port = value;
                OnPropertyChanged();
            }
        }

        string _api;
        public string API
        {
            get => _api;
            set
            {
                if (_api == value) return;
                _api = value;
                OnPropertyChanged();

            }
        }

        string _printerSlug;
        public string PrinterSlug
        {
            get => _printerSlug;
            set
            {
                if (_printerSlug == value) return;
                _printerSlug = value;
                OnPropertyChanged();

            }
        }

        bool _ssl = false;
        public bool SSL
        {
            get => _ssl;
            set
            {
                if (_ssl == value)
                    return;
                _ssl = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor
        public RepetierServerProNewServerDialogViewModel(
            Action<RepetierServerProNewServerDialogViewModel> saveCommand,
            Action<RepetierServerProNewServerDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            RepetierClient server = null
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsLoading = true;
            LoadSettings();
            IsLoading = false;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsEdit = server != null;
            try
            {
                LoadItem(server ?? new RepetierClient() { Port = GlobalStaticConfiguration.RepetierServerPro_DefaultPort });
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        void LoadSettings()
        {

        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region Methods
        void LoadItem(RepetierClient server)
        {
            // Load Id if material is not null
            if (server != null && server.Id != Guid.Empty)
            {
                Id = server.Id;
            }
            ServerName = server.ServerName;
            Address = server.ServerAddress;
            API = server.ApiKey;
            SSL = server.IsSecure;
            Port = server.Port;
        }
        #endregion

        #region Commands & Actions
        public ICommand CheckServerIsOnlineCommand => new RelayCommand((p) => CheckServerIsOnlineAction());
        [Obsolete("Not used")]
        void CheckServerIsOnlineAction()
        {
            try
            {

            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion
    }
}
