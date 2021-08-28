using AndreasReitberger;
using AndreasReitberger.Enum;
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
    class SettingsRepetierServerViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        RepetierServerPro RepetierServerPro;

        string _testfile = string.Empty;
        public string testfile
        {
            get => _testfile;
            set
            {
                _testfile = value;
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
                if(_printers != value)
                {
                    _printers = value;
                    OnPropertyChanged();
                }
            }
        }

        public string Ip
        {
            get { return SettingsManager.Current.RepetierServerPro_Ip; }
            set
            {
                if (SettingsManager.Current.RepetierServerPro_Ip != value)
                {
                    SettingsManager.Current.RepetierServerPro_Ip = value;
                    OnPropertyChanged();
                }
            }
        }
        public int Port
        {
            get { return SettingsManager.Current.RepetierServerPro_Port; }
            set
            {
                if (SettingsManager.Current.RepetierServerPro_Port != value)
                {
                    SettingsManager.Current.RepetierServerPro_Port = value;
                    OnPropertyChanged();
                }
            }
        }

        public string PrinterSlug
        {
            get { return SettingsManager.Current.RepetierServerPro_LastPrinterSlug; }
            set
            {
                if (SettingsManager.Current.RepetierServerPro_LastPrinterSlug != value)
                {
                    SettingsManager.Current.RepetierServerPro_LastPrinterSlug = value;
                    OnPropertyChanged();
                }
            }
        }

        string _api = string.Empty;
        public string API
        {
            get { return SettingsManager.Current.RepetierServerPro_API; }
            set
            {
                if (SettingsManager.Current.RepetierServerPro_API != value)
                {
                    SettingsManager.Current.RepetierServerPro_API = value;
                    OnPropertyChanged();
                }
            }
        }

        bool _EnableLogging = true;
        public bool EnableLogging
        {
            get => _EnableLogging;
            set
            {
                if (_EnableLogging == value)
                    return;
                _EnableLogging = value;
                if (!IsLoading)
                    SettingsManager.Current.RepetierServerPro_EnableLogging = value;
                OnPropertyChanged();
            }
        }

        bool _EnableSecureConnection = false;
        public bool EnableSecureConnection
        {
            get => _EnableSecureConnection;
            set
            {
                if (_EnableSecureConnection == value)
                    return;
                _EnableSecureConnection = value;
                if (!IsLoading)
                    SettingsManager.Current.RepetierServerPro_EnableSecureConnection = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor, Load Settings
        public SettingsRepetierServerViewModel(IDialogCoordinator instance)
        {
            IsLoading = true;

            _dialogCoordinator = instance;
            LoadSettings();
            initRepetierServerPro();
            IsLoading = false;
        }
        void LoadSettings()
        {
            EnableSecureConnection = SettingsManager.Current.RepetierServerPro_EnableSecureConnection;
            EnableLogging = SettingsManager.Current.RepetierServerPro_EnableLogging;
        }
        #endregion

        #region Methods
        void initRepetierServerPro()
        {
            RepetierServerPro = new RepetierServerPro(Ip, API, Port, EnableSecureConnection);
        }
        #endregion

        #region iCommands & Actions
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }

        public ICommand BrowseFileCommand
        {
            get { return new RelayCommand(p => BrowseFileAction()); }
        }

        void BrowseFileAction()
        {
            var openFileDialog = new System.Windows.Forms.OpenFileDialog
            {
                Filter = StaticStrings.FilterGCodeFile
            };

            if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                testfile = openFileDialog.FileName;
        }


        public ICommand SendTestFileCommand
        {
            get { return new RelayCommand(p => SendTestFileAction()); }
        }

        async void SendTestFileAction()
        {           
            if(string.IsNullOrEmpty(testfile))
            {
                await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogGcodeFileSentSuccessfullyHeadline,
                    string.Format(Strings.DialogGcodeFileSentSuccessfullyFormatedContent, testfile)
                    );
                return;
            }
            initRepetierServerPro();
            var res = await RepetierServerPro.SendGcodeAsync(PrinterSlug, testfile);
            if ( res == RepetierErrorCodes.SUCCESS)
            {
                await _dialogCoordinator.ShowMessageAsync(this, 
                    Strings.DialogGcodeFileSentSuccessfullyHeadline, 
                    string.Format(Strings.DialogGcodeFileSentSuccessfullyFormatedContent, testfile)
                    , MessageDialogStyle.Affirmative);
            }
            else
            {
                await _dialogCoordinator.ShowMessageAsync(this, 
                    Strings.DialogGcodeFileSentFailedHeadline, 
                    string.Format(Strings.DialogGcodeFileSentFailedFormatedContent, testfile)
                    , MessageDialogStyle.Affirmative);
            }
        }

        public ICommand SelectedPrinterChangedCommand
        {
            get => new RelayCommand((p) => SelectedPrinterChangedAction(p));
        }
        void SelectedPrinterChangedAction(object p)
        {
            if (p is RepetierPrinter printer)
            {
                PrinterSlug = printer.Slug;
            }
        }
        public ICommand LoadPrinterListCommand
        {
            get => new RelayCommand(async(p) => await LoadPrinterListAction(p));
        }
        async Task LoadPrinterListAction(object p)
        {
            try
            {
                initRepetierServerPro();
                await RepetierServerPro.CheckOnlineAsync();
                if (RepetierServerPro.IsOnline)
                {

                    //var printers = await RepetierServerPro.GetPrinterInfoResponeAsync();
                    Printers = await RepetierServerPro.GetPrintersAsync();
                    
                    if (Printers != null && Printers.Count > 0)
                    {

                        SelectedPrinter = Printers[0];
                        PrinterSlug = SelectedPrinter.Slug;
                    }
                    
                }
                else
                {
                    await this._dialogCoordinator.ShowMessageAsync(this,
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
        #endregion

        #region Methods
        public void OnViewVisible()
        {

        }

        public void OnViewHide()
        {

        }
        #endregion
    }
}
