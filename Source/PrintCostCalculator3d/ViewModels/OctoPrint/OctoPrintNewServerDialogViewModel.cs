using AndreasReitberger;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public class OctoPrintNewServerDialogViewModel : ViewModelBase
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

        int _port = 80;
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
        public OctoPrintNewServerDialogViewModel(Action<OctoPrintNewServerDialogViewModel> saveCommand, Action<OctoPrintNewServerDialogViewModel> cancelHandler, OctoPrintServer server = null)
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            IsLoading = true;
            LoadSettings();
            IsLoading = false;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsEdit = server != null;
            try
            {
                LoadItem(server ?? new OctoPrintServer());
                logger.Info(string.Format(Strings.EventViewInitFormated, this.GetType().Name));
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public OctoPrintNewServerDialogViewModel(
            Action<OctoPrintNewServerDialogViewModel> saveCommand, 
            Action<OctoPrintNewServerDialogViewModel> cancelHandler, IDialogCoordinator dialogCoordinator, OctoPrintServer server = null)
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            this._dialogCoordinator = dialogCoordinator;

            IsLoading = true;
            LoadSettings();
            IsLoading = false;

            IsEdit = server != null;
            try
            {
                LoadItem(server ?? new OctoPrintServer());
                logger.Info(string.Format(Strings.EventViewInitFormated, this.GetType().Name));
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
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
        void LoadItem(OctoPrintServer server)
        {
            // Load Id if material is not null
            if (server != null && server.Id != Guid.Empty)
                Id = server.Id;

            Address = server.ServerAddress;
            API = server.API;
            SSL = server.IsSecure;
            Port = server.Port;
        }
        #endregion

        #region iCommands & Actions
        public ICommand CheckServerIsOnlineCommand
        {
            get => new RelayCommand((p) => CheckServerIsOnlineAction());
        }
        void CheckServerIsOnlineAction()
        {
            try
            {

            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion
    }
}
