using AndreasReitberger;
using AndreasReitberger.API.OctoPrint;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    class OctoPrintServerSelectionDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        OctoPrintClient _selectedServer;
        public OctoPrintClient SelectedServer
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

        ObservableCollection<OctoPrintClient> _servers = new();
        public ObservableCollection<OctoPrintClient> Servers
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
            ObservableCollection<OctoPrintClient> ServerList,
            IDialogCoordinator dialogCoordinator
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            Servers = ServerList;
            SelectedServer = Servers?.FirstOrDefault();            
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region Commands & Actions
        public ICommand SelectedServerChangedCommand => new RelayCommand(p => SelectedServerChangedAction(p));
        void SelectedServerChangedAction(object p)
        {
            if(p is OctoPrintClient server)
            {

            }
        }

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion
    }
}
