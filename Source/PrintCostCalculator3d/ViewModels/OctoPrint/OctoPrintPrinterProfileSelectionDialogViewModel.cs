using AndreasReitberger;
using AndreasReitberger.Models;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    class OctoPrintPrinterProfileSelectionDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        OctoPrintServer OctoPrintServer;

        bool _isReady = false;
        public bool IsReady
        {
            get => _isReady;
            set
            {
                if (_isReady == value) return;
                _isReady = value;
                OnPropertyChanged();
            }
        }

        bool _isOnline = false;
        public bool IsOnline
        {
            get => _isOnline;
            set
            {
                if (_isOnline == value) return;
                _isOnline = value;
                OnPropertyChanged();
            }
        }

        OctoPrintPrinter _selectedPrinter;
        public OctoPrintPrinter SelectedPrinter
        {
            get => _selectedPrinter;
            set
            {
                if (_selectedPrinter != value)
                {
                    _selectedPrinter = value;
                    OnPropertyChanged();
                }
            }
        }

        ObservableCollection<OctoPrintPrinter> _printers = new ObservableCollection<OctoPrintPrinter>();
        public ObservableCollection<OctoPrintPrinter> Printers
        {
            get => _printers;
            set
            {
                if (_printers != value)
                {
                    _printers = value;
                    OnPropertyChanged();
                }
            }
        }

        string _printer;
        public string Printer
        {
            get => _printer;
            set
            {
                if (_printer != value)
                {
                    _printer = value;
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

        bool _IsLoadingPrinters = false;
        public bool IsLoadingPrinters
        {
            get => _IsLoadingPrinters;
            set
            {
                if (_IsLoadingPrinters == value)
                    return;
                _IsLoadingPrinters = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor
        public OctoPrintPrinterProfileSelectionDialogViewModel(
            Action<OctoPrintPrinterProfileSelectionDialogViewModel> saveCommand, 
            Action<OctoPrintPrinterProfileSelectionDialogViewModel> cancelHandler, 
            OctoPrintServer instance)
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            //LoadSettings();
            initOctoPrint(instance);
        }
        public OctoPrintPrinterProfileSelectionDialogViewModel(
            Action<OctoPrintPrinterProfileSelectionDialogViewModel> saveCommand, 
            Action<OctoPrintPrinterProfileSelectionDialogViewModel> cancelHandler, 
            OctoPrintServer instance, IDialogCoordinator dialogCoordinator)
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            //LoadSettings();
            initOctoPrint(instance);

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

        #region Methods
        async void initOctoPrint(OctoPrintServer instance)
        {
            try
            {
                OctoPrintServer = instance;
                IsReady = OctoPrintServer.IsReady;
                await OctoPrintServer.CheckOnlineAsync();
                IsOnline = OctoPrintServer.IsOnline;

                if (IsReady && IsOnline && LoadPrinterListCommand.CanExecute(null))
                    LoadPrinterListCommand.Execute(null);
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }
        #endregion

        #region iCommands & Actions
        public ICommand SelectedPrinterChangedCommand
        {
            get => new RelayCommand(p => SelectedPrinterChangedAction(p));
        }
        void SelectedPrinterChangedAction(object p)
        {
            OctoPrintPrinter printer = p as OctoPrintPrinter;
            if (printer != null)
            {
                Printer = printer.Id;
            }
        }
        public ICommand LoadPrinterListCommand
        {
            get => new RelayCommand(async(p) => await LoadPrinterListAction());
        }
        async Task LoadPrinterListAction()
        {
            try
            {
                IsLoadingPrinters = true;
                if (OctoPrintServer == null || !OctoPrintServer.IsReady)
                    return;
                await OctoPrintServer.CheckOnlineAsync();
                if (OctoPrintServer.IsOnline)
                {
                    try
                    {
                        Printers = await OctoPrintServer.GetAllPrinterProfilesAsync();
                        if (Printers.Count > 0)
                            SelectedPrinter = Printers[0];
                    }
                    catch (Exception exc)
                    {
                        ErrorMessage = exc.Message;
                        logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                    }
                }
                else
                {
                    await this._dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOctoPrintServerOfflineHeadline,
                        Strings.DialogOctoPrintServerOfflineContent
                        );
                }
                IsLoadingPrinters = false;
            }
            catch (Exception exc)
            {
                ErrorMessage = exc.Message;
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                IsLoadingPrinters = false;
            }
        }

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion
    }
}
