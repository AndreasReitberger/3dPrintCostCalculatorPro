using AndreasReitberger;
using AndreasReitberger.Models;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public class ChooseRepetierPrinterViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        RepetierServerPro RepetierServerPro;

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

        string _ip;
        public string Ip
        {
            get => _ip;
            set
            {
                if (_ip == value)
                    return;
                _ip = value;
                OnPropertyChanged();
            }
        }
        int _port = 3443;
        public int Port
        {
            get => _port;
            set
            {
                if (_port == value)
                    return;
                _port = value;
                OnPropertyChanged();
            }
        }

        string _api;
        public string Api
        {
            get => _api;
            set
            {
                if (_api == value)
                    return;
                _api = value;
                OnPropertyChanged();
            }
        }

        bool _SecureConnection = false;
        public bool SecureConnection
        {
            get => _SecureConnection;
            set
            {
                if (_SecureConnection == value)
                    return;
                _SecureConnection = value;
                OnPropertyChanged();
            }
        }

        RepetierPrinter _selectedPrinter;
        public RepetierPrinter SelectedPrinter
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

        ObservableCollection<RepetierPrinter> _printers = new ObservableCollection<RepetierPrinter>();
        public ObservableCollection<RepetierPrinter> Printers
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
        #endregion

        #region Constructor
        public ChooseRepetierPrinterViewModel(Action<ChooseRepetierPrinterViewModel> saveCommand, Action<ChooseRepetierPrinterViewModel> cancelHandler, RepetierServerPro instance)
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsLoading = true;
            LoadSettings();
            IsLoading = false;
            initRepetierServerPro(instance);
        }
        public ChooseRepetierPrinterViewModel(Action<ChooseRepetierPrinterViewModel> saveCommand, Action<ChooseRepetierPrinterViewModel> cancelHandler, RepetierServerPro instance, IDialogCoordinator dialogCoordinator)
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsLoading = true;
            LoadSettings();
            IsLoading = false;
            initRepetierServerPro(instance);

            this._dialogCoordinator = dialogCoordinator;
        }
        void LoadSettings()
        {
            Printer = SettingsManager.Current.RepetierServerPro_LastPrinterSlug;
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
        async void initRepetierServerPro(RepetierServerPro instance)
        {
            RepetierServerPro = instance;
            IsReady = RepetierServerPro.IsReady;
            await RepetierServerPro.CheckOnlineAsync();
            IsOnline = RepetierServerPro.IsOnline;

            if (IsReady && IsOnline && LoadPrinterListCommand.CanExecute(null))
                LoadPrinterListCommand.Execute(null);
        }
        #endregion

        #region iCommands & Actions
        public ICommand SelectedPrinterChangedCommand
        {
            get => new RelayCommand((p) => SelectedPrinterChangedAction(p));
        }
        void SelectedPrinterChangedAction(object p)
        {
            RepetierPrinterInfo printer = p as RepetierPrinterInfo;
            if (printer != null)
            {
                Printer = printer.Slug;
            }
        }
        public ICommand LoadPrinterListCommand
        {
            get => new RelayCommand(async (p) => await LoadPrinterListAction());
        }
        async Task LoadPrinterListAction()
        {
            try
            {
                if (RepetierServerPro == null || !RepetierServerPro.IsReady)
                    return;
                await RepetierServerPro.CheckOnlineAsync();
                if (RepetierServerPro.IsOnline)
                {

                    Printers = await RepetierServerPro.GetPrintersAsync();
                    if(Printers != null && Printers.Count > 0)
                    {
                        SelectedPrinter = Printers.FirstOrDefault(printer => printer.Slug == Printer);
                        Printer = SelectedPrinter.Slug;
                    }
                }
                else
                {
                    await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogRepetierServerProOfflineHeadline,
                        Strings.DialogRepetierServerProOfflineContent
                        );
                }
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
