using AndreasReitberger;
using AndreasReitberger.Models;
using Dragablz;
using CommunityToolkit.Mvvm.Messaging;
using MahApps.Metro.Controls.Dialogs;
using Newtonsoft.Json;
using PrintCostCalculator3d.Controls;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Messaging;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.Views;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using AndreasReitberger.API.Repetier;
using AndreasReitberger.API.Repetier.Models;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels
{
    class RepetierDashboardHostViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        readonly DispatcherTimer _dispatcherTimer = new();
        CancellationTokenSource cancellationTimer;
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
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_FirstStart, value);
                }
                _isFirstStart = value;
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

        bool _showNote = true;
        public bool ShowNote
        {
            get => _showNote;
            set
            {
                if (_showNote == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ShowNote, value);
                }
                _showNote = value;
                OnPropertyChanged();
            }
        }

        bool _enableLogging = true;
        public bool EnableLogging
        {
            get => _enableLogging;
            set
            {
                if (_enableLogging == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_EnableLogging, value);
                }
                _enableLogging = value;
                OnPropertyChanged();
            }
        }

        bool _ShowCurrentConnectionInfos = true;
        public bool ShowCurrentConnectionInfos
        {
            get => _ShowCurrentConnectionInfos;
            set
            {
                if (_ShowCurrentConnectionInfos == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ShowCurrentConnectionInfos, value);
                }
                _ShowCurrentConnectionInfos = value;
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

        #region WebSocket
        EventSession _sessionId;
        public EventSession SessionId
        {
            get => _sessionId;
            set
            {
                if (_sessionId == value) return;
                _sessionId = value;
                OnPropertyChanged();
            }
        }

        int _websocketInterval;
        public int WebSocketInterval
        {
            get => _websocketInterval;
            set
            {
                if (value == _websocketInterval)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_UpdateInterval, value);
                }
                _websocketInterval = value;
                if (_dispatcherTimer != null)
                {
                    _dispatcherTimer.Interval = new TimeSpan(0, 0, 0, _websocketInterval);
                }
                OnPropertyChanged();
            }
        }

        bool _isListeningToWebSocket = false;
        public bool IsListeningToWebsocket
        {
            get => _isListeningToWebSocket;
            set
            {
                if (_isListeningToWebSocket == value)
                    return;
                _isListeningToWebSocket = value;
                OnPropertyChanged();
            }
        }

        bool _closeWebSocketWhenLeaving = false;
        public bool CloseWebSocketWhenLeaving
        {
            get => _closeWebSocketWhenLeaving;
            set
            {
                if (_closeWebSocketWhenLeaving == value)
                    return;
                _closeWebSocketWhenLeaving = value;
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

        Guid _lastUsedServerId;
        public Guid LastUsedServerId
        {
            get => _lastUsedServerId;
            set
            {
                if (_lastUsedServerId == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_LastUsedServerId, value);
                }
                _lastUsedServerId = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<RepetierClient> _servers = new();
        public ObservableCollection<RepetierClient> Servers
        {
            get => _servers;
            set
            {
                if (_servers == value) return;
                _servers = value;
                OnPropertyChanged();
            }
        }

        RepetierClient _instance = RepetierClient.Instance;
        public RepetierClient Instance
        {
            get => _instance;
            set
            {
                if (_instance == value) return;
                _instance = value;
                OnPropertyChanged();
            }
        }

        int _updateInterval = GlobalStaticConfiguration.RepetierServerPro_DefaultUpdateInterval;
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

        #endregion

        #region Properties

        #region PrintServerSettings
        RepetierPrinterConfig _serverSettings;
        public RepetierPrinterConfig ServerSettings
        {
            get => _serverSettings;
            set
            {
                if (_serverSettings == value) return;
                _serverSettings = value;
                WeakReferenceMessenger.Default.Send(value, Messages.OnPrintServerSettingsChanged.ToString());
                OnPropertyChanged();
            }
        }

        #endregion

        #region Messages
        ObservableCollection<RepetierMessage> _messages = new();
        public ObservableCollection<RepetierMessage> RepetierMessages
        {
            get => _messages;
            set
            {
                if (_messages == value) return;
                _messages = value;
                WeakReferenceMessenger.Default.Send(value, Messages.OnMessagesChanged.ToString());
                OnPropertyChanged();
            }
        }
        #endregion

        #region WebCalls
        ObservableCollection<RepetierWebCallAction> _webCalls = new();
        public ObservableCollection<RepetierWebCallAction> WebCalls
        {
            get => _webCalls;
            set
            {
                if (_webCalls == value) return;
                _webCalls = value;
                WeakReferenceMessenger.Default.Send(value, Messages.OnWebCallsChanged.ToString());
                OnPropertyChanged();
            }
        }
        #endregion

        #region Files

        ObservableCollection<RepetierModel> _files = new();
        public ObservableCollection<RepetierModel> Files
        {
            get => _files;
            set
            {
                if (_files == value) return;
                _files = value;
                WeakReferenceMessenger.Default.Send(value, Messages.OnFilesChanged.ToString());
                OnPropertyChanged();
            }
        }

        ObservableCollection<string> _modelGroups = new();
        public ObservableCollection<string> ModelGroups
        {
            get => _modelGroups;
            set
            {
                if (_modelGroups == value) return;
                _modelGroups = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region JobInfo, PrinterState
        bool _fetchPrinterDataViaTimer = false;
        public bool FetchPrinterDataViaTimer
        {
            get => _fetchPrinterDataViaTimer;
            set
            {
                if (_fetchPrinterDataViaTimer == value) return;
                _fetchPrinterDataViaTimer = value;
                OnPropertyChanged();
            }
        }

        RepetierCurrentPrintInfo _currentJobInfo;
        public RepetierCurrentPrintInfo CurrentJobInfo
        {
            get => _currentJobInfo;
            set
            {
                if (_currentJobInfo == value) return;
                // Notify other views           
                _currentJobInfo = value;
                WeakReferenceMessenger.Default.Send(_currentJobInfo, Messages.OnCurrentJobInfoChanged.ToString());
                OnPropertyChanged();

            }
        }

        RepetierPrinterState _currentPrinterState;
        public RepetierPrinterState CurrentPrinterState
        {
            get => _currentPrinterState;
            set
            {
                if (_currentPrinterState == value) return;
                // Notify other views
                WeakReferenceMessenger.Default.Send(value, Messages.OnPrinterStateChanged.ToString());
                _currentPrinterState = value;
                OnPropertyChanged();

            }
        }
        #endregion

        #region External Commands
        ObservableCollection<ExternalCommand> _externalCommands = new();
        public ObservableCollection<ExternalCommand> ExternalCommands
        {
            get => _externalCommands;
            set
            {
                if (_externalCommands == value) return;

                _externalCommands = value;
                OnPropertyChanged();

            }
        }
        #endregion

        #endregion

        #region Printers
        string _defaultPrinter;
        public string DefaultPrinter
        {
            get => _defaultPrinter;
            set
            {
                if (value == _defaultPrinter)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_LastPrinterSlug, value);
                }
                _defaultPrinter = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<RepetierPrinter> _printers = new();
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
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ExpandView, value);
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

                if (!IsLoading && Math.Abs(value.Value - GlobalStaticConfiguration.Repetier_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix) // Do not save the size when collapsed
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ProfileWidth, value.Value);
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
        public RepetierDashboardHostViewModel(IDialogCoordinator dialogCoordinator, string server)
        {
            try
            {
                _dialogCoordinator = dialogCoordinator;
                Server = server;

                IsLicenseValid = LicenseManager.LicensesIsValid;
                LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

                InitServer();

                InterTabClient = new DragablzInterTabClient(ApplicationName.RepetierServerProDashboard);
                InitTabs();

                RegisterMessages();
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
                    if (TabItems[TabItems.Count - 1].View is RepetierServerProControlPanelView initView)
                    {
                        _ = Task.Run(async () => await initView.OnViewVisibleAsync());
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        void InitServer()
        {
            try
            {

                RepetierClient server = Servers?.FirstOrDefault(s => s.ServerName == Server);
                if (server != null)
                {
                    Instance = server;
                    Instance.Error += Server_Error;
                    Instance.WebSocketDataReceived += Server_WebSocketDataReceived;
                    LastUsedServerId = Instance.Id;

                    _dispatcherTimer.Tick += DispatcherTimer_Tick;
                    _dispatcherTimer.Interval = new TimeSpan(0, 0, 0, WebSocketInterval);
                }
                /*
                Instance = new RepetierServerPro(Address, API, Port, SSL);
                RepetierServerPro.Instance = Instance;
                Instance.Error += Server_Error;
                Instance.WebSocketDataReceived += Server_WebSocketDataReceived;

                _dispatcherTimer.Tick += DispatcherTimer_Tick;
                _dispatcherTimer.Interval = new TimeSpan(0, 0, 0, WebSocketInterval);
                */
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        void RegisterMessages()
        {
            #region Timer
            WeakReferenceMessenger.Default.Register<RepetierDashboardHostViewModel, object, string>(this, Messages.OnRestartTimer.ToString(),
                static async (r, m) => await r.OnRestartTimer(m));

            WeakReferenceMessenger.Default.Register<RepetierDashboardHostViewModel, object, string>(this, Messages.OnTimerStopped.ToString(),
                static (r, m) => r.OnTimerStopped(m));

            #endregion

            WeakReferenceMessenger.Default.Register<RepetierDashboardHostViewModel, RepetierClient, string>(this, Messages.OnCheckServerConnection.ToString(),
                static async (r, m) => await r.OnCheckServerConnection(m));

            WeakReferenceMessenger.Default.Register<RepetierDashboardHostViewModel, Tuple<RepetierClient, string>, string>(this, Messages.OnServerSettingsChanged.ToString(),
                static (r, m) => r.OnServerSettingsChanged(m));

            WeakReferenceMessenger.Default.Register<RepetierDashboardHostViewModel, object, string>(this, Messages.OnRefreshSettings.ToString(),
                static (r, m) => r.OnRefreshSettings(m));

            WeakReferenceMessenger.Default.Register<RepetierDashboardHostViewModel, RepetierDashboardHostViewModel, string>(this, Messages.OnRefreshData.ToString(),
                static async (r, m) => await r.OnRefreshData(m));


            WeakReferenceMessenger.Default.Register<RepetierDashboardHostViewModel, Tuple<RepetierClient, string>, string>(this, Messages.OnRefreshPrinterState.ToString(),
                static async (r, m) => await r.OnRefreshPrinterState(m));

            WeakReferenceMessenger.Default.Register<RepetierDashboardHostViewModel, Tuple<RepetierClient, string>, string>(this, Messages.OnRefreshMessages.ToString(),
                static async (r, m) => await r.OnRefreshMessages(m));

            WeakReferenceMessenger.Default.Register<RepetierDashboardHostViewModel, Tuple<RepetierClient, string>, string>(this, Messages.OnRefreshWebCalls.ToString(),
                static async (r, m) => await r.OnRefreshWebCalls(m));

            WeakReferenceMessenger.Default.Register<RepetierDashboardHostViewModel, Tuple<RepetierClient, string>, string>(this, Messages.OnRefreshCurrentJobInfo.ToString(),
                static async (r, m) => await r.OnRefreshCurrentJobInfo(m));

            WeakReferenceMessenger.Default.Register<RepetierDashboardHostViewModel, Tuple<RepetierClient, string>, string>(this, Messages.OnRefreshFiles.ToString(),
                static async (r, m) => await r.OnRefreshFiles(m));

            WeakReferenceMessenger.Default.Register<RepetierDashboardHostViewModel, Tuple<RepetierClient, string>, string>(this, Messages.OnRefreshPrintServerSettings.ToString(),
                static async (r, m) => await r.OnRefreshPrintServerSettings(m));

            WeakReferenceMessenger.Default.Register<RepetierDashboardHostViewModel, RepetierClient, string>(this, Messages.OnRefreshConnectionSettings.ToString(),
               static async (r, m) => await r.OnRefreshConnectionSettings(m));

            // Repetier Server
            #region WebSocket
            WeakReferenceMessenger.Default.Register<RepetierDashboardHostViewModel, RepetierClient, string>(this, Messages.OnWebSocketReconnect.ToString(),
            static (r, m) => r.OnWebSocketReconnect(m));

            #endregion

            WeakReferenceMessenger.Default.Register<RepetierDashboardHostViewModel, RepetierClient, string>(this, Messages.OnRefreshExternalCommands.ToString(),
               static async (r, m) => await r.OnRefreshExternalCommands(m));
        }

        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        void Server_Error(object sender, EventArgs e)
        {
            LogHelper.LogErrorFormatThreadSave(logger, Strings.EventExceptionOccurredFormated, "RepetierServerPanel", e.ToString());
        }

        void Server_MessagesChanged(object sender, RepetierMessagesChangedEventArgs e)
        {
            // Update messages
            WeakReferenceMessenger.Default.Send(new Tuple<RepetierClient, string>(Instance, e.Printer), Messages.OnRefreshMessages.ToString());
        }

        void Server_JobsChanged(object sender, RepetierJobsChangedEventArgs e)
        {
            // Update jobstates
            WeakReferenceMessenger.Default.Send(new Tuple<RepetierClient, string>(Instance, e.Printer), Messages.OnRefreshMessages.ToString());
        }
        void Server_JobFinished(object sender, RepetierJobFinishedEventArgs e)
        {

        }
        void Server_SessionChanged(object sender, RepetierEventSessionChangedEventArgs e)
        {
            if (e != null)
                SessionId = e.Sesson;
        }

        void Server_WebSocketDataReceived(object? sender, RepetierWebsocketEventArgs e)
        {
            try
            {
                IsListeningToWebsocket = Instance.IsListeningToWebsocket;
                PingCounter = Instance.PingCounter;
                if (e.Message == null)
                    return;
                string message = e.Message;
                if (message.ToLower().Contains("session"))
                {
                    SessionId = JsonConvert.DeserializeObject<EventSession>(message);
                }
                if (DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.RepetierServerPro_EnableLogging, true))
                {
                    LogHelper.LogInfoFormatThreadSave(logger, Strings.EventWebSocketMessageReceivedFormated, message);
                }
                Debug.WriteLine(string.Format("WebSocket: {0}", e.Message));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        async void DispatcherTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                if (EnableLogging)
                {
                    LogHelper.LogWarningFormatThreadSave(logger, Strings.EventWebSocketClosedFormated, PingCounter);
                }
                await Task.Run(async () =>
                {
                    await Instance.CheckOnlineAsync();
                    if (Instance.IsOnline)
                    {
                        FetchPrinterDataViaTimer = true;
                        List<Task> tasks = new();
                        foreach (DragablzTabItem tab in TabItems)
                        {
                            tasks.Add(OnRefreshPrinterState(new Tuple<RepetierClient, string>(Instance, tab.Header)));
                            tasks.Add(OnRefreshCurrentJobInfo(new Tuple<RepetierClient, string>(Instance, tab.Header)));
                        }
                        await Task.WhenAll(tasks);
                    }
                    else
                    {
                        _dispatcherTimer.Stop();
                    }
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #region Messages
        async Task OnRestartTimer(object instance)
        {
            try
            {
                _ = instance;
                cancellationTimer = new CancellationTokenSource();
                Instance.CancelCurrentRequests();
                StopTimer();
                FetchPrinterDataViaTimer = false;
                // Make sure the timer stops
                await Task.Delay(250);

                if (!FetchPrinterDataViaTimer)
                {
                    FetchPrinterDataViaTimer = true;
                    await Task.Delay(150);
                    //StartTimer(UpdateInterval);
                    WeakReferenceMessenger.Default.Send(Instance, Messages.OnTimerStarted.ToString());
                }

                /*
                if (!FetchPrinterDataViaTimer)
                {
                    FetchPrinterDataViaTimer = true;
                    Server.ConnectWebSocket();
                    //_dispatcherTimer.Start();
                    WeakReferenceMessenger.Default.Send(Server, Messages.OnTimerStarted.ToString());
                }
                */
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }

        void OnTimerStopped(object instance)
        {
            try
            {
                Debug.WriteLine(string.Format("Message: Started => {0}", nameof(OnTimerStopped)));

                //TimerActive = false;
                Instance.CancelCurrentRequests();
                Instance.DisconnectWebSocket();

                WeakReferenceMessenger.Default.Send(Instance, Messages.OnCheckServerConnection.ToString());
                Debug.WriteLine(string.Format("Message: Completed => {0}", nameof(OnTimerStopped)));
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }
        async Task OnCheckServerConnection(object instance)
        {
            try
            {
                Debug.WriteLine(string.Format("Message: Started => {0}", nameof(OnCheckServerConnection)));

                await Instance.CheckOnlineAsync();
                //await CheckConnectionAction();

                Debug.WriteLine(string.Format("Message: Completed => {0}", nameof(OnCheckServerConnection)));
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }

        void OnServerSettingsChanged(Tuple<RepetierClient, string> instance)
        {
            try
            {
                Debug.WriteLine(string.Format("Message: Started => {0}", nameof(OnServerSettingsChanged)));

                WeakReferenceMessenger.Default.Send(instance, Messages.OnRefreshData.ToString());

                Debug.WriteLine(string.Format("Message: Completed => {0}", nameof(OnServerSettingsChanged)));
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }
        void OnSettingsChanged(object instance)
        {
            try
            {

            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }
        async Task OnRefreshData(RepetierDashboardHostViewModel instance)
        {
            try
            {
                await RefreshAction();
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }
        void OnRefreshSettings(object instance)
        {
            try
            {

            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }
        async Task OnRefreshFiles(Tuple<RepetierClient, string> instance)
        {
            try
            {
                string PrinterName = instance.Item2;
                if (Instance.IsReady)
                {
                    await Instance.CheckOnlineAsync();
                    if (Instance.IsOnline)
                    {
                        Files = await Instance.GetModelsAsync();
                        ModelGroups = await Instance.GetModelGroupsAsync();
                    }
                }
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }
        async Task OnRefreshExternalCommands(RepetierClient instance)
        {
            try
            {
                if (Instance.IsReady)
                {
                    await Instance.CheckOnlineAsync();
                    if (Instance.IsOnline)
                    {
                        ExternalCommands = await Instance.GetExternalCommandsAsync();
                    }
                }
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }
        async Task OnRefreshPrintServerSettings(Tuple<RepetierClient, string> instance)
        {
            try
            {
                string PrinterName = instance.Item2;
                await Instance.SetPrinterActiveAsync(PrinterName);
                if (Instance.IsReady)
                {
                    await Instance.CheckOnlineAsync();
                    if (Instance.IsOnline)
                    {
                        ServerSettings = await Instance.GetPrinterConfigAsync();
                    }
                }
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }
        async Task OnRefreshConnectionSettings(RepetierClient instance)
        {
            try
            {
                if (Instance.IsReady)
                {
                    await Instance.CheckOnlineAsync();
                    if (Instance.IsOnline)
                    {
                        //ConnectionSettings = await Server.retrieveConnectionSettings();
                    }
                }
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
            }
        }
        async Task OnRefreshMessages(Tuple<RepetierClient, string> instance)
        {
            try
            {
                if (instance == null) return;
                string PrinterName = instance.Item2;

                RepetierMessages = await Instance.GetMessagesAsync();
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }
        async Task OnRefreshWebCalls(Tuple<RepetierClient, string> instance)
        {
            try
            {
                if (instance == null) return;
                string PrinterName = instance.Item2;
                WebCalls = await Instance.GetWebCallActionsAsync();
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }
        async Task OnRefreshPrinterState(Tuple<RepetierClient, string> instance)
        {
            try
            {
                if (instance == null) return;
                string PrinterName = instance.Item2;
                var state = await Instance.GetStateObjectAsync();
                if (state != null)
                    CurrentPrinterState = state.Printer;
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }

        async Task OnRefreshCurrentJobInfo(Tuple<RepetierClient, string> instance)
        {
            try
            {
                if (instance == null)
                {
                    return;
                }
                string PrinterName = instance.Item2;
                CurrentJobInfo = await Instance.GetCurrentPrintInfoAsync();
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }

        //Repetier Server
        void OnWebSocketReconnect(object instance)
        {
            try
            {
                _ = instance;
                Instance.ConnectWebSocket();
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
            }
        }

        #endregion

        #region Commands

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
                        ApplicationSettingsKey.RepetierServerPro_Servers,

                        ApplicationSettingsKey.RepetierServerPro_ShowNote,
                        ApplicationSettingsKey.RepetierServerPro_FirstStart,

                        ApplicationSettingsKey.RepetierServerPro_ExpandView,
                        ApplicationSettingsKey.RepetierServerPro_ProfileWidth,

                        ApplicationSettingsKey.RepetierServerPro_LastPrinterSlug,
                        ApplicationSettingsKey.RepetierServerPro_ShowCurrentConnectionInfos,

                        ApplicationSettingsKey.RepetierServerPro_UpdateInterval,

                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            Servers = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<RepetierClient>>(settings, ApplicationSettingsKey.RepetierServerPro_Servers, new());

                            ShowNote = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_ShowNote);
                            IsFirstStart = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_FirstStart);

                            ExpandProfileView = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_ExpandView);
                            _tempProfileWidth = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.RepetierServerPro_ProfileWidth);
                            ProfileWidth = ExpandProfileView ?
                                new GridLength(_tempProfileWidth) :
                                new GridLength(GlobalStaticConfiguration.GcodeMultiParser_WidthCollapsed);

                            DefaultPrinter = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.RepetierServerPro_LastPrinterSlug);
                            ShowCurrentConnectionInfos = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_ShowCurrentConnectionInfos, true);

                            UpdateInterval = WebSocketInterval = DatabaseHandler.Instance.GetSettingsObject<int>(settings, ApplicationSettingsKey.RepetierServerPro_UpdateInterval, GlobalStaticConfiguration.RepetierServerPro_DefaultUpdateInterval);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(RepetierDashboardHostViewModel));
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

        public ICommand RefreshDashboardCommand => new RelayCommand(async (p) => await Task.Run(async () => await RefreshAction()), (p) => RefreshCommand_CanExecute());
        bool RefreshCommand_CanExecute()
        {
            // Do nothing if no Pro license was found
            return IsLicenseValid;
        }
        async Task RefreshAction()
        {
            //IsRefreshing = true;
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsConnecting = true);
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
            try
            {
                if (!Instance.IsReady) return;
                await Instance.CheckOnlineAsync();
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsOnline = Instance.IsOnline);
                if (IsOnline)
                {
                    var printers = await Instance.GetPrintersAsync();
                    var externalCommands = await Instance.GetExternalCommandsAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(async () =>
                    {
                        Printers = printers;
                        ExternalCommands = externalCommands;
                        if (!string.IsNullOrEmpty(DefaultPrinter))
                        {
                            RepetierPrinter? defaultPrinter = Printers.FirstOrDefault(printer => printer.Slug == DefaultPrinter);
                            if (defaultPrinter != null)
                            {
                                SelectedTabIndex = await AddTabByNameAsync(defaultPrinter.Slug);
                            }
                        }
                        /* Causes slow loading */
                        if (!Instance.IsListeningToWebsocket)
                        {
                            Instance.ConnectWebSocket();
                        }
                    });
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsConnecting = false);
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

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

        #region GoToSettings
        public ICommand OpenSettingsCommand => new RelayCommand(p => OpenSettingsAction());

        static void OpenSettingsAction()
        {
            EventSystem.RedirectToSettings(SettingsViewName.Repetier);
        }
        #endregion

        public ICommand ConnectCommand => new RelayCommand(async (p) => await Task.Run(async () => await ConnectAction()));
        async Task ConnectAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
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
                            Strings.DialogRepetierServerProOfflineHeadline,
                            Strings.DialogRepetierServerProOfflineContent
                            );
                    }
                }
                else
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogRepetierServerProNotConfiguredHeadline,
                        Strings.DialogRepetierServerProNotConfiguredContent
                        );
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        public ICommand AddTabCommand => new RelayCommand(async (p) => await AddTabAction());
        async Task AddTabAction()
        {
            try
            {
                _tabId++;

                CustomDialog _dialog = new() { Title = Strings.Printers };
                RepetierPrinterSelectionDialogViewModel chooseRepetierPrinterViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(async () =>
                    {
                        SelectedTabIndex = await AddTabByNameAsync(instance.SelectedPrinter.Slug);
                    });
                    /*
                    DragablzTabItem item = TabItems.FirstOrDefault(i => i.Header == instance.SelectedPrinter.Name);
                    if (item == null)
                    {
                        TabItems.Add(new DragablzTabItem(instance.SelectedPrinter.Name, new RepetierServerProControlPanelView(instance.SelectedPrinter.Slug, Instance), _tabId));
                        if (TabItems[TabItems.Count - 1].View is RepetierServerProControlPanelView initView)
                        {
                            await Task.Run(async () => await initView.OnViewVisibleAsync());
                        }
                        SelectedTabIndex = TabItems.Count - 1;
                    }
                    else
                    {
                        SelectedTabIndex = TabItems.IndexOf(item);
                    }
                    */
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , Instance
                , _dialogCoordinator
                );

                _dialog.Content = new ChooseRepetierPrinterDialogView()
                {
                    DataContext = chooseRepetierPrinterViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        async Task<int> AddTabByNameAsync(string name)
        {
            DragablzTabItem item = TabItems.FirstOrDefault(i => i.Header == name);
            if (item == null)
            {
                TabItems.Add(new DragablzTabItem(name, new RepetierServerProControlPanelView(name, Instance), _tabId));
                if (TabItems[TabItems.Count - 1].View is RepetierServerProControlPanelView initView)
                {
                    await Task.Run(async () => await initView.OnViewVisibleAsync());
                }
                return TabItems.Count - 1;
            }
            else
            {
                return TabItems.IndexOf(item);
            }
        }

        public ItemActionCallback CloseItemCommand => CloseItemAction;
        static void CloseItemAction(ItemActionCallbackArgs<TabablzControl> args)
        {
            try
            {
                ((args.DragablzItem.Content as DragablzTabItem)?.View as RepetierServerProControlPanelView)?.CloseTab();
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

        #region Methods

        #region Expander
        void ResizeProfile(bool dueToChangedSize)
        {
            _canProfileWidthChange = false;

            if (dueToChangedSize)
            {
                ExpandProfileView = Math.Abs(ProfileWidth.Value - GlobalStaticConfiguration.Repetier_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix;
            }
            else
            {
                if (ExpandProfileView)
                {
                    ProfileWidth = Math.Abs(_tempProfileWidth - GlobalStaticConfiguration.Repetier_WidthCollapsed) < GlobalStaticConfiguration.FloatPointFix ? new GridLength(GlobalStaticConfiguration.Repetier_DefaultWidthExpanded) : new GridLength(_tempProfileWidth);
                }
                else
                {
                    _tempProfileWidth = ProfileWidth.Value;
                    ProfileWidth = new GridLength(GlobalStaticConfiguration.Repetier_WidthCollapsed);
                }
            }

            _canProfileWidthChange = true;
        }
        #endregion

        #region RepetierServer
        void InitRepetierServerPro(string Printer = "")
        {
            Instance = RepetierClient.Instance;
        }
        #endregion

        #region Timer
        void StopTimer()
        {
            try
            {
                if (cancellationTimer == null)
                    return;
                Interlocked.Exchange(ref this.cancellationTimer, new CancellationTokenSource()).Cancel();
            }
            catch (Exception exc)
            {
                // Log error
                Debug.WriteLine(string.Format("Exception => {0}", exc.Message));
                //FetchPrinterDataViaTimer = false;
            }
        }
        #endregion

        public async Task AddTab(string host = null)
        {
            try
            {
                _tabId++;
                _ = host;

                CustomDialog _dialog = new() { Title = Strings.Printers };
                RepetierPrinterSelectionDialogViewModel chooseRepetierPrinterViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    //SelectedTabIndex = await AddTabByNameAsync(instance.SelectedPrinter.Slug);
                    await Application.Current.Dispatcher.InvokeAsync(async () =>
                    {
                        SelectedTabIndex = await AddTabByNameAsync(instance.SelectedPrinter.Slug);
                    });
                    /*
                    DragablzTabItem item = TabItems.FirstOrDefault(i => i.Header == instance.SelectedPrinter.Name);
                    if (item == null)
                    {
                        TabItems.Add(new DragablzTabItem(instance.SelectedPrinter.Name, new RepetierServerProControlPanelView(instance.SelectedPrinter.Slug, Instance), _tabId));
                        if (TabItems[TabItems.Count - 1].View is RepetierServerProControlPanelView initView)
                        {
                            await initView.OnViewVisibleAsync();
                        }
                        SelectedTabIndex = TabItems.Count - 1;
                    }
                    else
                    {
                        SelectedTabIndex = TabItems.IndexOf(item);
                    }
                    */
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , Instance
                , _dialogCoordinator
                );

                _dialog.Content = new ChooseRepetierPrinterDialogView()
                {
                    DataContext = chooseRepetierPrinterViewModel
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

        #region LifeCycle
        /*
        public async Task OnViewVisibleAsync()
        {
            try
            {
                if (Instance.CheckIfConfigurationHasChanged(RepetierServerPro.Instance))
                {
                    Instance = RepetierServerPro.Instance;
                    Instance.Error += Server_Error;
                    Instance.WebSocketDataReceived += Server_WebSocketDataReceived;
                }

                OnPropertyChanged(nameof(IsLicenseValid));
                if (IsLicenseValid)
                    await RefreshAction();
                //WeakReferenceMessenger.Default.Send(this, Messages.OnRefreshData.ToString());
                //RefreshDashboardAction();

            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

       */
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
            if (!CloseWebSocketWhenLeaving)
                return;
            _dispatcherTimer?.Stop();
        }

        #endregion
    }
}
