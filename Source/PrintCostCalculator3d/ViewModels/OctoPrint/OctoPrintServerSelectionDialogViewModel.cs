using AndreasReitberger;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    class OctoPrintServerSelectionDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        OctoPrintServer _selectedServer;
        public OctoPrintServer SelectedServer
        {
            get => _selectedServer;
            set
            {
                if (_selectedServer != value)
                {
                    _selectedServer = value;
                    OnPropertyChanged();
                }
            }
        }

        ObservableCollection<OctoPrintServer> _servers = new ObservableCollection<OctoPrintServer>();
        public ObservableCollection<OctoPrintServer> Servers
        {
            get => _servers;
            set
            {
                if (_servers != value)
                {
                    _servers = value;
                    OnPropertyChanged();
                }
            }
        }

        string _errorMessage;
        public string ErrorMessage
        {
            get => _errorMessage;
            set
            {
                if (_errorMessage == value) return;
                
                _errorMessage = value;
                OnPropertyChanged();
                
            }
        }
        #endregion

        #region Constructor
        public OctoPrintServerSelectionDialogViewModel(
            Action<OctoPrintServerSelectionDialogViewModel> saveCommand, 
            Action<OctoPrintServerSelectionDialogViewModel> cancelHandler, 
            ObservableCollection<OctoPrintServer> ServerList)
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            Servers = ServerList;
            if (Servers.Count > 0)
                SelectedServer = Servers[0];
        }
        public OctoPrintServerSelectionDialogViewModel(
            Action<OctoPrintServerSelectionDialogViewModel> saveCommand,
            Action<OctoPrintServerSelectionDialogViewModel> cancelHandler,
            ObservableCollection<OctoPrintServer> ServerList, IDialogCoordinator dialogCoordinator)
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            Servers = ServerList;
            if (Servers.Count > 0)
                SelectedServer = Servers[0];
            this._dialogCoordinator = dialogCoordinator;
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

        #region iCommands & Actions
        public ICommand SelectedServerChangedCommand
        {
            get => new RelayCommand(p => SelectedServerChangedAction(p));
        }
        void SelectedServerChangedAction(object p)
        {
            OctoPrintServer server = p as OctoPrintServer;
        }

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion
    }
}
