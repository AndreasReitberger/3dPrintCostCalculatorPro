using AndreasReitberger.API.OctoPrint;
using AndreasReitberger.API.OctoPrint.Enum;
using AndreasReitberger.API.OctoPrint.Models;
using Dragablz;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Controls;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.Views;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels
{
    class OctoPrintDashboardHostViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        readonly DispatcherTimer _dispatcherTimer = new();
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
        public int PingCounter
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

        bool _isFirstStart = true;
        public bool IsFirstStart
        {
            get => _isFirstStart;
            set
            {
                if (_isFirstStart == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_FirstStart, value);
                }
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
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_ShowNote, value);
                }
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

        ObservableCollection<OctoPrintClient> _servers = new();
        public ObservableCollection<OctoPrintClient> Servers
        {
            get => _servers;
            set
            {
                if (_servers == value) return;
                _servers = value;
                OnPropertyChanged();
            }
        }

        OctoPrintClient _instance;
        public OctoPrintClient Instance
        {
            get => _instance;
            set
            {
                if (_instance != value)
                {
                    _instance = value;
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
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_SaveSettingsOnServer, value);
                }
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
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_AutoConnectOnStartup, value);
                }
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

        ObservableCollection<string> _ports = new();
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

        ObservableCollection<OctoPrintConnectionSettingsPrinterProfile> _printerProfiles = new();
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

        ObservableCollection<long> _baudrates = new();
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
        ObservableCollection<OctoPrintPrinter> _printers = new();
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
        public ObservableCollection<DragablzTabItem> TabItems { get; private set; }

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
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_ExpandView, value);
                }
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
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_ProfileWidth, value.Value);
                }
                _profileWidth = value;
                if (_canProfileWidthChange)
                    ResizeProfile(true);

                OnPropertyChanged();
            }
        }

        #endregion

        #endregion

        #region Constructor, LoadSettings
        public OctoPrintDashboardHostViewModel(IDialogCoordinator dialogCoordinator, string server)
        {
            try
            {
                _dialogCoordinator = dialogCoordinator;
                Server = server;

                IsLicenseValid = LicenseManager.LicensesIsValid;
                LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

                _dispatcherTimer.Tick += DispatcherTimer_Tick;
                _dispatcherTimer.Interval = new TimeSpan(0, 0, 0, UpdateInterval);

                InterTabClient = new DragablzInterTabClient(ApplicationName.OctoPrintDashboard);
                InitTabs();
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        void InitTabs()
        {
            try
            {
                TabItems = new ObservableCollection<DragablzTabItem>();
                if (TabItems.Count > 0)
                {
                    if (TabItems[TabItems.Count - 1].View is OctoPrintControlPanelView initView)
                    {
                        Task.Run(async () => await initView.OnViewVisibleAsync());
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        async void DispatcherTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                if (IsConnectingPrinter)
                {
                    ConnectionSettings = await Instance.GetConnectionSettingsAsync();
                    ConnectionState = (OctoPrintConnectionStates)Enum.Parse(typeof(OctoPrintConnectionStates), ConnectionSettings.Current.State);
                    if (ConnectionState != OctoPrintConnectionStates.Connecting)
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
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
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
        void InitServer(string Printer = "")
        {
            OctoPrintClient server = Servers?.FirstOrDefault(s => s.ServerAddress == Server);
            if (server != null)
            {
                Instance = server;
            }
        }
        #endregion

        public async Task AddTab(string host = null)
        {
            try
            {
                _tabId++;

                CustomDialog _dialog = new() { Title = Strings.Printers };
                OctoPrintPrinterProfileSelectionDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    DragablzTabItem item = TabItems.FirstOrDefault(i => i.Header == instance.Printer);
                    if (item == null)
                    {
                        TabItems.Add(new DragablzTabItem(instance.SelectedPrinter.Id, new OctoPrintControlPanelView(instance.SelectedPrinter.Id, Instance), _tabId));
                        if (TabItems[TabItems.Count - 1].View is OctoPrintControlPanelView initView)
                        {
                            await initView.OnViewVisibleAsync();
                        }

                        SelectedTabIndex = TabItems.Count - 1;
                    }
                    else
                    {
                        SelectedTabIndex = TabItems.IndexOf(item);
                    }
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , Instance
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
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #region Events

        #endregion

        #region Commands & Actions

        #region Database

        public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        async Task LoadDatabaseSettingsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.OctoPrint_Servers,

                        ApplicationSettingsKey.OctoPrint_ShowNote,
                        ApplicationSettingsKey.OctoPrint_FirstStart,

                        ApplicationSettingsKey.OctoPrint_ExpandView,
                        ApplicationSettingsKey.OctoPrint_ProfileWidth,

                        ApplicationSettingsKey.OctoPrint_AutoConnectOnStartup,
                        ApplicationSettingsKey.OctoPrint_SaveSettingsOnServer,

                        ApplicationSettingsKey.OctoPrint_UpdateInterval,

                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            Servers = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<OctoPrintClient>>(settings, ApplicationSettingsKey.OctoPrint_Servers, new());

                            ShowNote = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_ShowNote);
                            IsFirstStart = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_FirstStart);

                            ExpandProfileView = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_ExpandView);
                            _tempProfileWidth = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.OctoPrint_ProfileWidth);
                            ProfileWidth = ExpandProfileView ?
                                new GridLength(_tempProfileWidth) :
                                new GridLength(GlobalStaticConfiguration.GcodeMultiParser_WidthCollapsed);

                            AutoconnectOnStartup = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_AutoConnectOnStartup, true);
                            SaveConnectionSettings = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_SaveSettingsOnServer, true);

                            UpdateInterval = DatabaseHandler.Instance.GetSettingsObject<int>(settings, ApplicationSettingsKey.OctoPrint_UpdateInterval, GlobalStaticConfiguration.OctoPrint_DefaultUpdateInterval);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(OctoPrintDashboardHostViewModel));
                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                            EventManager.Instance.LogError(exc);
                        }
                    });
                });

            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }
        #endregion

        #region Pro Version
        public ICommand GoProCommand => new RelayCommand(async (p) => await GoProAction());
        async Task GoProAction()
        {
            try
            {
                string uri = GlobalStaticConfiguration.GoProUri;
                await ConfirmExternalUriHelper.OpenExternalUriAsync(uri, this, _dialogCoordinator);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        public ICommand RefreshCommand => new RelayCommand(async (p) => await RefreshAction());
        async Task RefreshAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsConnecting = true);
                if (Instance == null) return;
                if (Instance.IsReady)
                {
                    await Instance.CheckOnlineAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsOnline = Instance.IsOnline);
                    if (Instance.IsOnline)
                    {
                        var printers = await Instance.GetAllPrinterProfilesAsync();
                        var versionInfo = await Instance.GetVersionInfoAsync();
                        var connectionSettings = await Instance.GetConnectionSettingsAsync();
                        await DispatchManager.UpdateUIThreadSaveAsync(async () =>
                        {
                            Printers = printers;
                            if (Printers.Count > 0)
                            {
                                //SelectedPrinter = Printers[0];
                                //await RefreshModelListAction();
                            }

                            VersionInfo = versionInfo;
                            ConnectionSettings = connectionSettings;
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
                                                TabItems.Add(new DragablzTabItem(SelectedPrinterProfile.Id, new OctoPrintControlPanelView(SelectedPrinterProfile.Id, Instance), _tabId));
                                                if (TabItems[TabItems.Count - 1].View is OctoPrintControlPanelView initView)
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
                                        bool res = await Instance.ConnectPrinterAsync(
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
                        });
                    }
                    else
                    {
                        _ = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogOctoPrintServerOfflineHeadline,
                            Strings.DialogOctoPrintServerOfflineContent
                            );
                    }
                }
                else
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOctoPrintServerNotConfiguredHeadline,
                        Strings.DialogOctoPrintServerNotConfiguredContent
                        );
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsConnecting = false);
        }

        #region GoToSettings
        public ICommand OpenSettingsCommand => new RelayCommand(p => OpenSettingsAction());

        static void OpenSettingsAction()
        {
            EventSystem.RedirectToSettings(SettingsViewName.OctoPrint);
        }
        #endregion

        public ICommand ConnectCommand => new RelayCommand(async (p) => await ConnectAction());
        async Task ConnectAction()
        {
            try
            {
                if (Instance.IsReady)
                {
                    await Instance.CheckOnlineAsync();
                    if (Instance.IsOnline)
                    {
                        await OnViewVisibleAsync();
                    }
                    else
                    {
                        _ = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogOctoPrintServerOfflineHeadline,
                            Strings.DialogOctoPrintServerOfflineContent
                            );
                    }
                }
                else
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOctoPrintServerNotConfiguredHeadline,
                        Strings.DialogOctoPrintServerNotConfiguredContent
                        );
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand ConnectPrinterCommand => new RelayCommand(async (p) => await ConnectPrinterAction());
        async Task ConnectPrinterAction()
        {
            try
            {
                if (Instance.IsReady)
                {
                    await Instance.CheckOnlineAsync();
                    if (Instance.IsOnline)
                    {
                        if (ConnectionState == OctoPrintConnectionStates.Operational)
                        {
                            bool res = await Instance.DisconnectPrinterAsync();
                            if (res)
                            {
                                ConnectionState = OctoPrintConnectionStates.Closed;
                            }
                        }
                        else if (ConnectionState == OctoPrintConnectionStates.Printing)
                        {

                        }
                        else if (ConnectionState != OctoPrintConnectionStates.Connecting)
                        {
                            bool res = await Instance.ConnectPrinterAsync(SelectedSerialPort, SelectedBaudrate, SelectedPrinterProfile.Id, SaveConnectionSettings, AutoconnectOnStartup);
                            if (res)
                            {
                                IsConnectingPrinter = true;
                                _dispatcherTimer.Start();
                            }
                        }
                    }
                    else
                    {
                        _ = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogOctoPrintServerOfflineHeadline,
                            Strings.DialogOctoPrintServerOfflineContent
                            );
                    }
                }
                else
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOctoPrintServerNotConfiguredHeadline,
                        Strings.DialogOctoPrintServerNotConfiguredContent
                        );
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand AddTabCommand => new RelayCommand(async (p) => await AddTabAction());
        async Task AddTabAction()
        {
            try
            {
                _tabId++;
                CustomDialog _dialog = new() { Title = Strings.Printers };
                OctoPrintPrinterProfileSelectionDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    DragablzTabItem item = TabItems.FirstOrDefault(i => i.Header == instance.Printer);
                    if (item == null)
                    {
                        TabItems.Add(new DragablzTabItem(instance.SelectedPrinter.Id, new OctoPrintControlPanelView(instance.SelectedPrinter.Id, Instance), _tabId));
                        if (TabItems[TabItems.Count - 1].View is OctoPrintControlPanelView initView)
                        {
                            await initView.OnViewVisibleAsync();
                        }
                        SelectedTabIndex = TabItems.Count - 1;
                    }
                    else
                    {
                        SelectedTabIndex = TabItems.IndexOf(item);
                    }
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , Instance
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
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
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
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion

        #region LifeCycle

        public async Task OnViewVisibleAsync()
        {
            await Task.Run(async () =>
            {
                await LoadDatabaseSettingsAction();
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    InitServer();
                    OnPropertyChanged(nameof(IsLicenseValid));
                });
                await RefreshAction();
            });
        }
        public void OnClose()
        {
            _dispatcherTimer?.Stop();
        }
        public void OnViewHide()
        {
            _dispatcherTimer?.Stop();
        }
        #endregion
    }
}
