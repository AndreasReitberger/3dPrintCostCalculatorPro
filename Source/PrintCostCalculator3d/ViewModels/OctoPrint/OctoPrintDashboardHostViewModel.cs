using AndreasReitberger;
using AndreasReitberger.Enum;
using AndreasReitberger.Models;
using Dragablz;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Controls;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.Views;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace PrintCostCalculator3d.ViewModels
{
    class OctoPrintDashboardHostViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        readonly DispatcherTimer _dispatcherTimer = new DispatcherTimer();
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
        
        bool _isStartup = true;
        public bool IsStartup
        {
            get => _isStartup;
            set
            {
                if (value == _isStartup)
                    return;

                _isStartup = value;
                OnPropertyChanged();
            }
        }

        int _pingCounter = 0;
        public int pingCounter
        {
            get => _pingCounter;
            set
            {
                if (_pingCounter == value) return;
                _pingCounter = value;
                OnPropertyChanged();
            }
        }

        #region ModulState
        bool _isLocked = false;
        public bool IsLocked
        {
            get => _isLocked;
            set
            {
                if (_isLocked == value)
                    return;
                _isLocked = value;
                OnPropertyChanged();
            }
        }

        bool _isBeta = true;
        public bool IsBeta
        {
            get => _isBeta;
            set
            {
                if (_isBeta == value)
                    return;
                _isBeta = value;
                OnPropertyChanged();
            }
        }

        bool _isFirstStart = true;
        public bool IsFirstStart
        {
            get => _isFirstStart;
            set
            {
                if (_isFirstStart == value)
                    return;
                if (!IsLoading)
                    SettingsManager.Current.OctoPrint_FirstStart = value;
                _isFirstStart = value;
                OnPropertyChanged();
            }
        }

        bool _isInitialView = true;
        public bool IsInitialView
        {
            get => _isInitialView;
            set
            {
                if (_isInitialView == value)
                    return;
                _isInitialView = value;
                OnPropertyChanged();
            }
        }

        bool _ShowNote = true;
        public bool ShowNote
        {
            get => _ShowNote;
            set
            {
                if (_ShowNote == value)
                    return;
                if (!IsLoading)
                    SettingsManager.Current.OctoPrint_ShowNote = value;
                _ShowNote = value;
                OnPropertyChanged();
            }
        }
        bool _isConnecting = false;
        public bool IsConnecting
        {
            get => _isConnecting;
            set
            {
                if (_isConnecting == value)
                    return;

                _isConnecting = value;
                OnPropertyChanged();
            }
        }

        bool _isOnline = false;
        public bool IsOnline
        {
            get => _isOnline;
            set
            {
                if (_isOnline == value)
                    return;

                _isOnline = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Server
        string _server;
        public string Server
        {
            get => _server;
            set
            {
                if (_server == value) return;
                _server = value;
                OnPropertyChanged();
            }
        }

        OctoPrintServer _current;
        public OctoPrintServer OctoPrint
        {
            get => _current;
            set
            {
                if (_current != value)
                {
                    _current = value;
                    OnPropertyChanged();
                }
            }
        }
        #endregion

        #region AdvancedInfo

        bool _showConnectionInfos = true;
        public bool ShowConnectionInfos
        {
            get => _showConnectionInfos;
            set
            {
                if (_showConnectionInfos == value) return;

                _showConnectionInfos = value;
                OnPropertyChanged();
                
            }
        }

        bool _showCurrentConnectionInfos = true;
        public bool ShowCurrentConnectionInfos
        {
            get => _showCurrentConnectionInfos;
            set
            {
                if (_showCurrentConnectionInfos == value) return;

                _showCurrentConnectionInfos = value;
                OnPropertyChanged();
                
            }
        }

        bool _saveConnectionSettings = true;
        public bool SaveConnectionSettings
        {
            get => _saveConnectionSettings;
            set
            {
                if (_saveConnectionSettings == value) return;
                if(!IsLoading)
                    SettingsManager.Current.OctoPrint_SaveSettingsOnServer = value;

                _saveConnectionSettings = value;
                OnPropertyChanged();
                
            }
        }

        bool _autoconnectOnStartup = true;
        public bool AutoconnectOnStartup
        {
            get => _autoconnectOnStartup;
            set
            {
                if (_autoconnectOnStartup == value) return;
                if(!IsLoading)
                    SettingsManager.Current.OctoPrint_AutoConnectOnStartup = value;

                _autoconnectOnStartup = value;
                OnPropertyChanged();
                
            }
        }

        bool _isConnectingPrinter = false;
        public bool IsConnectingPrinter
        {
            get => _isConnectingPrinter;
            set
            {
                if (_isConnectingPrinter == value) return;

                _isConnectingPrinter = value;
                OnPropertyChanged();
                
            }
        }

        int _updateInterval = GlobalStaticConfiguration.OctoPrint_DefaultUpdateInterval;
        public int UpdateInterval
        {
            get => _updateInterval;
            set
            {
                if (_updateInterval == value) return;

                _updateInterval = value;
                OnPropertyChanged();
                
            }
        }

        OctoPrintVersionInfo _versionInfo;
        public OctoPrintVersionInfo VersionInfo
        {
            get => _versionInfo;
            set
            {
                if (_versionInfo == value) return;
                
                _versionInfo = value;
                OnPropertyChanged();
                
            }
        }

        OctoPrintConnectionStates _connectionState = OctoPrintConnectionStates.Offline;
        public OctoPrintConnectionStates ConnectionState
        {
            get => _connectionState;
            set
            {
                if (_connectionState == value) return;

                _connectionState = value;
                OnPropertyChanged();

            }
        }
        #region Connection

        OctoPrintConnectionSettings _connectionSettings;
        public OctoPrintConnectionSettings ConnectionSettings
        {
            get => _connectionSettings;
            set
            {
                if (_connectionSettings == value) return;

                _connectionSettings = value;
                OnPropertyChanged();
                
            }
        }

        ObservableCollection<string> _ports = new ObservableCollection<string>();
        public ObservableCollection<string> Ports
        {
            get => _ports;
            set
            {
                if (_ports == value) return;

                _ports = value;
                OnPropertyChanged();

            }
        }

        string _selectedSerialPort;
        public string SelectedSerialPort
        {
            get => _selectedSerialPort;
            set
            {
                if (_selectedSerialPort == value) return;

                _selectedSerialPort = value;
                OnPropertyChanged();
                
            }
        }

        ObservableCollection<OctoPrintConnectionSettingsPrinterProfile> _printerProfiles = new ObservableCollection<OctoPrintConnectionSettingsPrinterProfile>();
        public ObservableCollection<OctoPrintConnectionSettingsPrinterProfile> PrinterProfiles
        {
            get => _printerProfiles;
            set
            {
                if (_printerProfiles == value) return;

                _printerProfiles = value;
                OnPropertyChanged();
                
            }
        }

        OctoPrintConnectionSettingsPrinterProfile _selectedPrinterProfile;
        public OctoPrintConnectionSettingsPrinterProfile SelectedPrinterProfile
        {
            get => _selectedPrinterProfile;
            set
            {
                if (_selectedPrinterProfile == value) return;

                _selectedPrinterProfile = value;
                OnPropertyChanged();
                
            }
        }

        ObservableCollection<long> _baudrates = new ObservableCollection<long>();
        public ObservableCollection<long> Baudrates
        {
            get => _baudrates;
            set
            {
                if (_baudrates == value) return;

                _baudrates = value;
                OnPropertyChanged();

            }
        }

        long _selectedBaudrate;
        public long SelectedBaudrate
        {
            get => _selectedBaudrate;
            set
            {
                if (_selectedBaudrate == value) return;

                _selectedBaudrate = value;
                OnPropertyChanged();
                
            }
        }


        #endregion

        #endregion

        #region Printers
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
        #endregion

        #region Tabs
        public IInterTabClient InterTabClient { get; }
        public ObservableCollection<DragablzTabItem> TabItems { get; }

        int _tabId;

        int _selectedTabIndex;
        public int SelectedTabIndex
        {
            get => _selectedTabIndex;
            set
            {
                if (value == _selectedTabIndex)
                    return;

                _selectedTabIndex = value;
                //Gcode = Gcodes[SelectedTabIndex];
                OnPropertyChanged();
            }
        }
        #endregion

        #region Expander
        bool _expandProfileView;
        public bool ExpandProfileView
        {
            get => _expandProfileView;
            set
            {
                if (value == _expandProfileView)
                    return;

                if (!IsLoading)
                    SettingsManager.Current.OctoPrint_ExpandView = value;

                _expandProfileView = value;


                if (_canProfileWidthChange)
                    ResizeProfile(false);

                OnPropertyChanged();
            }
        }

        bool _canProfileWidthChange = true;
        double _tempProfileWidth;

        GridLength _profileWidth;
        public GridLength ProfileWidth
        {
            get => _profileWidth;
            set
            {
                if (value == _profileWidth)
                    return;

                if (!IsLoading && Math.Abs(value.Value - GlobalStaticConfiguration.OctoPrint_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix) // Do not save the size when collapsed
                    SettingsManager.Current.OctoPrint_ProfileWidth = value.Value;

                _profileWidth = value;

                if (_canProfileWidthChange)
                    ResizeProfile(true);

                OnPropertyChanged();
            }
        }

        #endregion

        #endregion

        #region Constructor, LoadSettings
        public OctoPrintDashboardHostViewModel(IDialogCoordinator dialogCoordinator)
        {
            try
            {
                IsLoading = true;
                LoadSettings();
                IsLoading = false;

                IsLicenseValid = LicenseManager.LicensesIsValid;
                LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

                _dispatcherTimer.Tick += _dispatcherTimer_Tick;
                _dispatcherTimer.Interval = new TimeSpan(0, 0, 0, UpdateInterval);

                _dialogCoordinator = dialogCoordinator;
                InterTabClient = new DragablzInterTabClient(ApplicationName.OctoPrintDashboard);

                TabItems = new ObservableCollection<DragablzTabItem>();
                if (TabItems.Count > 0)
                {
                    OctoPrintControlPanelView initView = TabItems[TabItems.Count - 1].View as OctoPrintControlPanelView;
                    if (initView != null)
                    {
                        _ = Application.Current.Dispatcher.Invoke(async () => await initView.OnViewVisibleAsync());
                    }
                }
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }
        
        public OctoPrintDashboardHostViewModel(IDialogCoordinator dialogCoordinator, string Server)
        {
            try
            {
                this.Server = Server;
                IsLoading = true;
                LoadSettings();
                IsLoading = false;

                IsLicenseValid = LicenseManager.LicensesIsValid;
                LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

                _dispatcherTimer.Tick += _dispatcherTimer_Tick;
                _dispatcherTimer.Interval = new TimeSpan(0, 0, 0, UpdateInterval);

                this._dialogCoordinator = dialogCoordinator;
                InterTabClient = new DragablzInterTabClient(ApplicationName.OctoPrintDashboard);

                TabItems = new ObservableCollection<DragablzTabItem>
                {
                    //new DragablzTabItem(Strings.NewTab, new RepetierServerProControlPanelView(_tabId), _tabId)
                    //new DragablzTabItem(Strings.NewTab, new RepetierServerProControlPanelView(), _tabId)
                };
                if (TabItems.Count > 0)
                {
                    OctoPrintControlPanelView initView = TabItems[TabItems.Count - 1].View as OctoPrintControlPanelView;
                    if (initView != null)
                        Task.Run(async() => await initView.OnViewVisibleAsync());
                }
                // Register some events
                //Messenger.Default.Register<RepetierServerProMessage>(this, RepetierMessageReceived);
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        void LoadSettings()
        {
            ShowNote = SettingsManager.Current.OctoPrint_ShowNote;
            IsFirstStart = SettingsManager.Current.OctoPrint_FirstStart;

            //ProfileWidth = new GridLength(SettingsManager.Current.OctoPrint_ProfileWidth);
            ProfileWidth = ExpandProfileView ? new GridLength(SettingsManager.Current.OctoPrint_ProfileWidth) : new GridLength(GlobalStaticConfiguration.OctoPrint_WidthCollapsed);
            _tempProfileWidth = SettingsManager.Current.OctoPrint_ProfileWidth;
            ExpandProfileView = SettingsManager.Current.OctoPrint_ExpandView;

            AutoconnectOnStartup = SettingsManager.Current.OctoPrint_AutoConnectOnStartup;
            SaveConnectionSettings = SettingsManager.Current.OctoPrint_SaveSettingsOnServer;

            UpdateInterval = SettingsManager.Current.OctoPrint_UpdateInterval;
            //WebSocketInterval = SettingsManager.Current.RepetierServerPro_Interval;
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        async void _dispatcherTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                if (IsConnectingPrinter)
                {
                    ConnectionSettings = await OctoPrint.GetConnectionSettingsAsync();
                    ConnectionState = (OctoPrintConnectionStates)Enum.Parse(typeof(OctoPrintConnectionStates), ConnectionSettings.Current.State);
                    if(ConnectionState != OctoPrintConnectionStates.Connecting)
                    {
                        IsConnectingPrinter = false;
                        _dispatcherTimer.Stop();

                        if (ConnectionState == OctoPrintConnectionStates.Closed || ConnectionState == OctoPrintConnectionStates.Offline)
                        {
                            var res = await _dialogCoordinator.ShowMessageAsync(this, Strings.DialogConnectionFailedHeadline,
                                string.Format(Strings.DialogConnectionFailedFormatContent, SelectedPrinterProfile.Name));
                        }
                        else if (ConnectionState == OctoPrintConnectionStates.Operational)
                        {

                        }                        
                    }
                }
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        #endregion

        #region Methods

        #region Expander
        void ResizeProfile(bool dueToChangedSize)
        {
            _canProfileWidthChange = false;

            if (dueToChangedSize)
            {
                ExpandProfileView = Math.Abs(ProfileWidth.Value - GlobalStaticConfiguration.OctoPrint_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix;
            }
            else
            {
                if (ExpandProfileView)
                {
                    ProfileWidth = Math.Abs(_tempProfileWidth - GlobalStaticConfiguration.OctoPrint_WidthCollapsed) < GlobalStaticConfiguration.FloatPointFix ? 
                        new GridLength(GlobalStaticConfiguration.OctoPrint_DefaultWidthExpanded) : 
                        new GridLength(_tempProfileWidth);
                }
                else
                {
                    _tempProfileWidth = ProfileWidth.Value;
                    ProfileWidth = new GridLength(GlobalStaticConfiguration.OctoPrint_WidthCollapsed);
                }
            }

            _canProfileWidthChange = true;
        }
        #endregion

        #region OctoPrintServer
        void InitOctoPrint(string Printer = "")
        {
            OctoPrintServer server = SettingsManager.Current.OctoPrintServers.FirstOrDefault(s => s.ServerAddress == Server);
            if (server != null)
            {
                OctoPrint = server;
            }
        }
        #endregion

        public async Task OnViewVisible()
        {
            try
            {
                InitOctoPrint();
                OnPropertyChanged(nameof(IsLicenseValid));
                await RefreshAction();
            }
            catch(Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        public void OnViewHide()
        {

        }

        public async void AddTab(string host = null)
        {
            try
            {
                _tabId++;

                CustomDialog _dialog = new() { Title = Strings.Printers };
                OctoPrintPrinterProfileSelectionDialogViewModel newViewModel = new OctoPrintPrinterProfileSelectionDialogViewModel(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    DragablzTabItem item = TabItems.FirstOrDefault(i => i.Header == instance.Printer);
                    if (item == null)
                    {
                        TabItems.Add(new DragablzTabItem(instance.SelectedPrinter.Id, new OctoPrintControlPanelView(instance.SelectedPrinter.Id, OctoPrint), _tabId));
                        OctoPrintControlPanelView initView = TabItems[TabItems.Count - 1].View as OctoPrintControlPanelView;
                        if (initView != null)
                        {
                            await initView.OnViewVisibleAsync();
                        }

                        SelectedTabIndex = TabItems.Count - 1;
                    }
                    else
                        SelectedTabIndex = TabItems.IndexOf(item);



                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , OctoPrint
                , _dialogCoordinator
                );

                _dialog.Content = new OctoPrintPrinterProfileSelectionDialogView()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        public void OnClose()
        {
            _dispatcherTimer.Stop();
        }
        #endregion

        #region Events

        #endregion

        #region iCommands & Actions

        public ICommand GoProCommand
        {
            get => new RelayCommand(async(p) => await GoProAction());
        }
        async Task GoProAction()
        {
            try
            {
                string uri = GlobalStaticConfiguration.goProUri;
                if (!string.IsNullOrEmpty(uri))
                {
                    var res = await this._dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogGoProHeadline,
                        Strings.DialogGoProContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        Process.Start(uri);
                        logger.Info(string.Format(Strings.EventOpenUri, uri));
                    }
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ICommand RefreshCommand
        {
            get { return new RelayCommand(async (p) => await RefreshAction()); }
        }
        async Task RefreshAction()
        {
            try
            {
                IsConnecting = true;
                if (OctoPrint == null) return;
                if (OctoPrint.IsReady)
                {
                    await OctoPrint.CheckOnlineAsync();
                    IsOnline = OctoPrint.IsOnline;
                    if (OctoPrint.IsOnline)
                    {
                        Printers = await OctoPrint.GetAllPrinterProfilesAsync();
                        if (Printers.Count > 0)
                        {
                            //SelectedPrinter = Printers[0];
                            //await RefreshModelListAction();
                        }

                        VersionInfo = await OctoPrint.GetVersionInfoAsync();
                        ConnectionSettings = await OctoPrint.GetConnectionSettingsAsync();
                        if (ConnectionSettings != null)
                        {
                            if (ConnectionSettings.Options != null)
                            {
                                Ports = new ObservableCollection<string>(ConnectionSettings.Options.Ports);
                                Baudrates = new ObservableCollection<long>(ConnectionSettings.Options.Baudrates);
                                PrinterProfiles = new ObservableCollection<OctoPrintConnectionSettingsPrinterProfile>(ConnectionSettings.Options.PrinterProfiles);
                            }
                            if (ConnectionSettings.Current != null)
                            {
                                SelectedSerialPort = ConnectionSettings.Current.Port ?? ConnectionSettings.Options.PortPreference.ToString();
                                SelectedBaudrate = ConnectionSettings.Current.Baudrate != 0 ? ConnectionSettings.Current.Baudrate : Convert.ToInt64(ConnectionSettings.Options.BaudratePreference);
                                SelectedPrinterProfile = PrinterProfiles.FirstOrDefault(pp =>
                                    pp.Id == (string.IsNullOrEmpty(ConnectionSettings.Current.PrinterProfile) ? ConnectionSettings.Options.PrinterProfilePreference : ConnectionSettings.Current.PrinterProfile));
                                if (SelectedPrinterProfile != null)
                                {
                                    if (IsInitialView)
                                    {
                                        DragablzTabItem item = TabItems.FirstOrDefault(i => i.Header == SelectedPrinterProfile.Id);
                                        if (item == null)
                                        {
                                            TabItems.Add(new DragablzTabItem(SelectedPrinterProfile.Id, new OctoPrintControlPanelView(SelectedPrinterProfile.Id, OctoPrint), _tabId));
                                            OctoPrintControlPanelView initView = TabItems[TabItems.Count - 1].View as OctoPrintControlPanelView;
                                            if (initView != null)
                                                await initView.OnViewVisibleAsync();

                                            SelectedTabIndex = TabItems.Count - 1;
                                        }
                                        else
                                            SelectedTabIndex = TabItems.IndexOf(item);

                                        IsInitialView = false;
                                    }
                                }
                                ConnectionState = (OctoPrintConnectionStates)Enum.Parse(typeof(OctoPrintConnectionStates), ConnectionSettings.Current.State);

                                if (AutoconnectOnStartup && IsStartup && (
                                    ConnectionState == OctoPrintConnectionStates.Closed ||
                                    ConnectionState == OctoPrintConnectionStates.Offline))
                                {
                                    var res = await OctoPrint.ConnectPrinterAsync(
                                        SelectedSerialPort ?? ConnectionSettings.Options.PortPreference.ToString(),
                                        SelectedBaudrate != 0 ? SelectedBaudrate : Convert.ToInt64(ConnectionSettings.Options.BaudratePreference), SelectedPrinterProfile.Id, true, true);
                                    if (res)
                                    {
                                        IsConnectingPrinter = true;
                                        _dispatcherTimer.Start();
                                        //ConnectionSettings = await OctoPrint.retrieveConnectionSettings();
                                        //ConnectionState = (OctoPrintConnectionStates)Enum.Parse(typeof(OctoPrintConnectionStates), ConnectionSettings.Current.State);
                                    }
                                    IsStartup = false;
                                }
                                //AutoconnectOnStartup = ConnectionSettings.Current.
                            }

                        }
                    }
                    else
                    {
                        await this._dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogOctoPrintServerOfflineHeadline,
                            Strings.DialogOctoPrintServerOfflineContent
                            );
                    }
                }
                else
                {
                    await this._dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOctoPrintServerNotConfiguredHeadline,
                        Strings.DialogOctoPrintServerNotConfiguredContent
                        );
                }
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
            IsConnecting = false;
        }

        #region GoToSettings
        public ICommand OpenSettingsCommand
        {
            get { return new RelayCommand(p => OpenSettingsAction()); }
        }

        static void OpenSettingsAction()
        {
            EventSystem.RedirectToSettings(SettingsViewName.OctoPrint);
        }
        #endregion

        public ICommand ConnectCommand
        {
            get { return new RelayCommand(async (p) => await ConnectAction()); }
        }
        async Task ConnectAction()
        {
            try
            {
                if (OctoPrint.IsReady)
                {

                    await OctoPrint.CheckOnlineAsync();
                    if (OctoPrint.IsOnline)
                    {
                        await OnViewVisible();
                    }
                    else
                    {
                        await this._dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogOctoPrintServerOfflineHeadline,
                            Strings.DialogOctoPrintServerOfflineContent
                            );
                    }
                }
                else
                {
                    await this._dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOctoPrintServerNotConfiguredHeadline,
                        Strings.DialogOctoPrintServerNotConfiguredContent
                        );
                }
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        public ICommand ConnectPrinterCommand
        {
            get { return new RelayCommand(async (p) => await ConnectPrinterAction()); }
        }
        async Task ConnectPrinterAction()
        {
            try
            {
                if (OctoPrint.IsReady)
                {
                    await OctoPrint.CheckOnlineAsync();
                    if (OctoPrint.IsOnline)
                    {

                        if (ConnectionState == OctoPrintConnectionStates.Operational)
                        {
                            var res = await OctoPrint.DisconnectPrinterAsync();
                            if (res)
                                ConnectionState = OctoPrintConnectionStates.Closed;
                        }
                        else if (ConnectionState == OctoPrintConnectionStates.Printing)
                        {

                        }
                        else if (ConnectionState != OctoPrintConnectionStates.Connecting)
                        {
                            var res = await OctoPrint.ConnectPrinterAsync(SelectedSerialPort, SelectedBaudrate, SelectedPrinterProfile.Id, SaveConnectionSettings, AutoconnectOnStartup);
                            if (res)
                            {
                                IsConnectingPrinter = true;
                                _dispatcherTimer.Start();
                            }
                        }
                    }
                    else
                    {
                        await this._dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogOctoPrintServerOfflineHeadline,
                            Strings.DialogOctoPrintServerOfflineContent
                            );
                    }
                }
                else
                {
                    await this._dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOctoPrintServerNotConfiguredHeadline,
                        Strings.DialogOctoPrintServerNotConfiguredContent
                        );
                }
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }


        public ICommand AddTabCommand
        {
            get { return new RelayCommand(async (p) => await AddTabAction()); }
        }

        async Task AddTabAction()
        {
            try
            {
                _tabId++;

                var _dialog = new CustomDialog() { Title = Strings.Printers };
                var newViewModel = new OctoPrintPrinterProfileSelectionDialogViewModel(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    DragablzTabItem item = TabItems.FirstOrDefault(i => i.Header == instance.Printer);
                    if (item == null)
                    {
                        TabItems.Add(new DragablzTabItem(instance.SelectedPrinter.Id, new OctoPrintControlPanelView(instance.SelectedPrinter.Id, OctoPrint), _tabId));
                        OctoPrintControlPanelView initView = TabItems[TabItems.Count - 1].View as OctoPrintControlPanelView;
                        if (initView != null)
                            await initView.OnViewVisibleAsync();

                        SelectedTabIndex = TabItems.Count - 1;
                    }
                    else
                        SelectedTabIndex = TabItems.IndexOf(item);

                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , OctoPrint
                , _dialogCoordinator
                );

                _dialog.Content = new OctoPrintPrinterProfileSelectionDialogView()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        public ItemActionCallback CloseItemCommand => CloseItemAction;

        static void CloseItemAction(ItemActionCallbackArgs<TabablzControl> args)
        {
            try
            {
                ((args.DragablzItem.Content as DragablzTabItem)?.View as OctoPrintControlPanelView)?.CloseTab();
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion
    }
}
