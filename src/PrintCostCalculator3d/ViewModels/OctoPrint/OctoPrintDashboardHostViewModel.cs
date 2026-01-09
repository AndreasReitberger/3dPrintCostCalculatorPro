using AndreasReitberger.API.OctoPrint;
using AndreasReitberger.API.OctoPrint.Enum;
using AndreasReitberger.API.OctoPrint.Models;
using Dragablz;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Controls;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Resources.Localization;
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
    public partial class OctoPrintDashboardHostViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator? _dialogCoordinator;
        readonly DispatcherTimer _dispatcherTimer = new();
        #endregion

        #region Properties
        [ObservableProperty]
        public partial bool IsEdit { get; set; }

        [ObservableProperty]
        public partial bool IsStartup { get; set; } = true;

        [ObservableProperty]
        public partial int PingCounter { get; set; } = 0;

        #region ModulState

        [ObservableProperty]
        public partial bool IsFirstStart { get; set; } = true;

        partial void OnIsFirstStartChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_FirstStart, value);
            }
        }

        [ObservableProperty]
        public partial bool IsInitialView { get; set; } = true;

        [ObservableProperty]
        public partial bool ShowNote { get; set; } = true;

        partial void OnShowNoteChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_ShowNote, value);
            }
        }

        [ObservableProperty]
        public partial bool IsConnecting { get; set; } = false;

        [ObservableProperty]
        public partial bool IsOnline { get; set; } = false;

        #endregion

        #region Server

        [ObservableProperty]
        public partial string Server { get; set; } = string.Empty;

        [ObservableProperty]
        public partial ObservableCollection<OctoPrintClient> Servers { get; set; } = [];

        [ObservableProperty]
        public partial OctoPrintClient? Instance { get; set; }

        #endregion

        #region AdvancedInfo

        [ObservableProperty]
        public partial bool ShowConnectionInfos { get; set; } = true;

        [ObservableProperty]
        public partial bool ShowCurrentConnectionInfos { get; set; } = true;

        [ObservableProperty]
        public partial bool SaveConnectionSettings { get; set; } = true;

        partial void OnSaveConnectionSettingsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_SaveSettingsOnServer, value);
            }
        }

        [ObservableProperty]
        public partial bool AutoconnectOnStartup { get; set; } = true;

        partial void OnAutoconnectOnStartupChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_AutoConnectOnStartup, value);
            }
        }
        [ObservableProperty]
        public partial bool IsConnectingPrinter { get; set; } = false;

        [ObservableProperty]
        public partial int UpdateInterval { get; set; } = GlobalStaticConfiguration.OctoPrint_DefaultUpdateInterval;

        [ObservableProperty]
        public partial OctoPrintVersionInfo? VersionInfo { get; set; }

        [ObservableProperty]
        public partial OctoPrintConnectionStates ConnectionState { get; set; } = OctoPrintConnectionStates.Offline;

        #region Connection

        [ObservableProperty]
        public partial OctoPrintConnectionSettings? ConnectionSettings { get; set; }

        [ObservableProperty]
        public partial ObservableCollection<string> Ports { get; set; } = [];

        [ObservableProperty]
        public partial string? SelectedSerialPort { get; set; }

        [ObservableProperty]
        public partial ObservableCollection<OctoPrintConnectionSettingsPrinterProfile> PrinterProfiles { get; set; } = [];

        [ObservableProperty]
        public partial OctoPrintConnectionSettingsPrinterProfile? SelectedPrinterProfile { get; set; }

        [ObservableProperty]
        public partial ObservableCollection<long> Baudrates { get; set; } = [];

        [ObservableProperty]
        public partial long SelectedBaudrate { get; set; } = 9600;
        #endregion

        #endregion

        #region Printers

        [ObservableProperty]
        public partial ObservableCollection<OctoPrintPrinter> Printers { get; set; } = [];

        #endregion

        #region Tabs
        public IInterTabClient InterTabClient { get; }
        public ObservableCollection<DragablzTabItem> TabItems { get; private set; }

        int _tabId;

        [ObservableProperty]
        public partial int SelectedTabIndex { get; set; }

        #endregion

        #region Expander

        [ObservableProperty]
        public partial bool ExpandProfileView { get; set; }

        partial void OnExpandProfileViewChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_ExpandView, value);
            }
            if (_canProfileWidthChange)
                ResizeProfile(false);
        }

        bool _canProfileWidthChange = true;
        double _tempProfileWidth;

        [ObservableProperty]
        public partial GridLength ProfileWidth { get; set; }

        partial void OnProfileWidthChanged(GridLength value)
        {
            if (!IsLoading && Math.Abs(value.Value - GlobalStaticConfiguration.OctoPrint_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix) // Do not save the size when collapsed
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_ProfileWidth, value.Value);
            }
            if (_canProfileWidthChange)
                ResizeProfile(true);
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
                TabItems = [];
                if (TabItems.Count > 0)
                {
                    if (TabItems[TabItems.Count - 1].View is OctoPrintControlPanelView initView)
                    {
                        Task.Run(initView.OnViewVisibleAsync);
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
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        async void DispatcherTimer_Tick(object? sender, EventArgs e)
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
                            MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this, Strings.DialogConnectionFailedHeadline,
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
            if (server is not null)
            {
                Instance = server;
            }
        }
        #endregion

        public async Task AddTab(string? host = null)
        {
            try
            {
                _tabId++;

                CustomDialog _dialog = new() { Title = Strings.Printers };
                OctoPrintPrinterProfileSelectionDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    DragablzTabItem? item = TabItems?.FirstOrDefault(i => i.Header == instance.Printer);
                    if (item == null)
                    {
                        TabItems?.Add(new DragablzTabItem(instance.SelectedPrinter.Id, new OctoPrintControlPanelView(instance.SelectedPrinter.Id, Instance), _tabId));
                        if (TabItems?[TabItems.Count - 1].View is OctoPrintControlPanelView initView)
                        {
                            await initView.OnViewVisibleAsync();
                        }

                        SelectedTabIndex = TabItems.Count - 1;
                    }
                    else
                    {
                        SelectedTabIndex = TabItems?.IndexOf(item) ?? 0;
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
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
                    [
                        ApplicationSettingsKey.OctoPrint_Servers,

                        ApplicationSettingsKey.OctoPrint_ShowNote,
                        ApplicationSettingsKey.OctoPrint_FirstStart,

                        ApplicationSettingsKey.OctoPrint_ExpandView,
                        ApplicationSettingsKey.OctoPrint_ProfileWidth,

                        ApplicationSettingsKey.OctoPrint_AutoConnectOnStartup,
                        ApplicationSettingsKey.OctoPrint_SaveSettingsOnServer,

                        ApplicationSettingsKey.OctoPrint_UpdateInterval,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            Servers = DatabaseHandler.GetSettingsObject<ObservableCollection<OctoPrintClient>>(settings, ApplicationSettingsKey.OctoPrint_Servers, []);

                            ShowNote = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_ShowNote);
                            IsFirstStart = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_FirstStart);

                            ExpandProfileView = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_ExpandView);
                            _tempProfileWidth = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.OctoPrint_ProfileWidth);
                            ProfileWidth = ExpandProfileView ?
                                new GridLength(_tempProfileWidth) :
                                new GridLength(GlobalStaticConfiguration.GcodeMultiParser_WidthCollapsed);

                            AutoconnectOnStartup = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_AutoConnectOnStartup, true);
                            SaveConnectionSettings = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_SaveSettingsOnServer, true);

                            UpdateInterval = DatabaseHandler.GetSettingsObject<int>(settings, ApplicationSettingsKey.OctoPrint_UpdateInterval, GlobalStaticConfiguration.OctoPrint_DefaultUpdateInterval);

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
                        ObservableCollection<OctoPrintPrinter> printers = await Instance.GetAllPrinterProfilesAsync();
                        OctoPrintVersionInfo versionInfo = await Instance.GetVersionInfoAsync();
                        OctoPrintConnectionSettings connectionSettings = await Instance.GetConnectionSettingsAsync();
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
                            if (ConnectionSettings is not null)
                            {
                                if (ConnectionSettings.Options is not null)
                                {
                                    Ports = new ObservableCollection<string>(ConnectionSettings.Options.Ports);
                                    Baudrates = new ObservableCollection<long>(ConnectionSettings.Options.Baudrates);
                                    PrinterProfiles = new ObservableCollection<OctoPrintConnectionSettingsPrinterProfile>(ConnectionSettings.Options.PrinterProfiles);
                                }
                                if (ConnectionSettings.Current is not null)
                                {
                                    SelectedSerialPort = ConnectionSettings.Current.Port ?? ConnectionSettings.Options.PortPreference.ToString();
                                    SelectedBaudrate = ConnectionSettings.Current.Baudrate != 0 ? ConnectionSettings.Current.Baudrate : Convert.ToInt64(ConnectionSettings.Options.BaudratePreference);
                                    SelectedPrinterProfile = PrinterProfiles.FirstOrDefault(pp =>
                                        pp.Id == (string.IsNullOrEmpty(ConnectionSettings.Current.PrinterProfile) ? ConnectionSettings.Options.PrinterProfilePreference : ConnectionSettings.Current.PrinterProfile));
                                    if (SelectedPrinterProfile is not null)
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
