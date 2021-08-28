using AndreasReitberger;
using AndreasReitberger.Models;
using Dragablz;
using GalaSoft.MvvmLight.Messaging;
using MahApps.Metro.Controls.Dialogs;
using Newtonsoft.Json;
using PrintCostCalculator3d.Controls;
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
                    SettingsManager.Current.RepetierServerPro_FirstStart = value;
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

        bool _ShowNote = true;
        public bool ShowNote
        {
            get => _ShowNote;
            set
            {
                if (_ShowNote == value)
                    return;
                if (!IsLoading)
                    SettingsManager.Current.RepetierServerPro_ShowNote = value;
                _ShowNote = value;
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
                    SettingsManager.Current.RepetierServerPro_ShowCurrentConnectionInfos = value;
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
                /*
                if ((_sessionId == null && value != null) || (_sessionId != null && value != null && _sessionId.Session != value.Session))
                    MessagingCenter.Send(value, Messages.OnSessionIdChanged.ToString());
                */
                _sessionId = value;
                OnPropertyChanged();
            }
        }

        /* Moved to Library
        WebSocket _ws;
        public WebSocket WebSocket
        {
            get => _ws;
            set
            {
                if (_ws != value)
                {
                    _ws = value;
                    OnPropertyChanged();
                }
            }
        }
        */

        int _websocketInterval;
        public int WebSocketInterval
        {
            get => _websocketInterval;
            set
            {
                if (value == _websocketInterval)
                    return;

                if (!IsLoading)
                    SettingsManager.Current.RepetierServerPro_Interval = value;

                _websocketInterval = value;
                if(_dispatcherTimer != null)
                    _dispatcherTimer.Interval = new TimeSpan(0, 0, 0, _websocketInterval);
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
        int _updateInterval = 2;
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

        int _port;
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

        string _lastPrinterSlug;
        public string LastPrinterSlug
        {
            get => _lastPrinterSlug;
            set
            {
                if (_lastPrinterSlug == value) return;
                _lastPrinterSlug = value;
                OnPropertyChanged();
            }
        }

        bool _ssl;
        public bool SSL
        {
            get => _ssl;
            set
            {
                if (_ssl == value) return;
                _ssl = value;
                OnPropertyChanged();
            }
        }

        RepetierServerPro _server = RepetierServerPro.Instance;
        public RepetierServerPro Server
        {
            get => _server;
            set
            {
                if (_server == value) return;
                _server = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Properties

        #region ConnectionSettings

        object _connectionSettings;
        public object ConnectionSettings
        {
            get => _connectionSettings;
            set
            {
                if (_connectionSettings == value) return;
                _connectionSettings = value;
                Messenger.Default.Send(value, Messages.OnConnectionSettingsChanged.ToString());
                OnPropertyChanged();
            }
        }

        #endregion

        #region PrintServerSettings
        RepetierPrinterConfig _serverSettings;
        public RepetierPrinterConfig ServerSettings
        {
            get => _serverSettings;
            set
            {
                if (_serverSettings == value) return;
                _serverSettings = value;
                Messenger.Default.Send(value, Messages.OnPrintServerSettingsChanged.ToString());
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
                Messenger.Default.Send(value, Messages.OnMessagesChanged.ToString());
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
                Messenger.Default.Send(value, Messages.OnWebCallsChanged.ToString());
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
                Messenger.Default.Send(value, Messages.OnFilesChanged.ToString());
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
                Messenger.Default.Send(_currentJobInfo, Messages.OnCurrentJobInfoChanged.ToString());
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
                Messenger.Default.Send(value, Messages.OnPrinterStateChanged.ToString());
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
                    SettingsManager.Current.RepetierServerPro_LastPrinterSlug = value;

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
                    SettingsManager.Current.Repetier_ExpandView = value;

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
                    SettingsManager.Current.Repetier_ProfileWidth = value.Value;

                _profileWidth = value;
                
                if (_canProfileWidthChange)
                    ResizeProfile(true);
                    
                OnPropertyChanged();
            }
        }

        #endregion

        #endregion

        #region Constructor, LoadSettings
        public RepetierDashboardHostViewModel(IDialogCoordinator dialogCoordinator)
        {
            try
            {
                IsLoading = true;
                LoadSettings();
                IsLoading = false;

                IsLicenseValid = LicenseManager.LicensesIsValid;
                LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

                Server = new RepetierServerPro(Address, API, Port, SSL);
                RepetierServerPro.Instance = Server;
                Server.Error += Server_Error;
                Server.WebSocketDataReceived += Server_WebSocketDataReceived;

                _dispatcherTimer.Tick += _dispatcherTimer_Tick;
                _dispatcherTimer.Interval = new TimeSpan(0, 0, 0, WebSocketInterval);

                _dialogCoordinator = dialogCoordinator;
                InterTabClient = new DragablzInterTabClient(ApplicationName.RepetierServerProDashboard);

                TabItems = new ObservableCollection<DragablzTabItem>();
                if(TabItems.Count >0)
                {
                    if (TabItems[TabItems.Count - 1].View is RepetierServerProControlPanelView initView)
                    {
                        _ = Task.Run(async () => await initView.OnViewVisibleAsync());
                    }
                }
                RegisterMessages();
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        void LoadSettings()
        {
            UpdateInterval = SettingsManager.Current.RepetierServerPro_Interval;
            Address = SettingsManager.Current.RepetierServerPro_Ip;
            LastPrinterSlug = SettingsManager.Current.RepetierServerPro_LastPrinterSlug;
            Port = SettingsManager.Current.RepetierServerPro_Port;
            API = SettingsManager.Current.RepetierServerPro_API;
            SSL = SettingsManager.Current.RepetierServerPro_EnableSecureConnection;

            ShowNote = SettingsManager.Current.RepetierServerPro_ShowNote;
            ShowCurrentConnectionInfos = SettingsManager.Current.RepetierServerPro_ShowCurrentConnectionInfos;
            IsFirstStart = SettingsManager.Current.RepetierServerPro_FirstStart;
            DefaultPrinter = SettingsManager.Current.RepetierServerPro_LastPrinterSlug;

            ProfileWidth = ExpandProfileView ? new GridLength(SettingsManager.Current.Repetier_ProfileWidth) : new GridLength(GlobalStaticConfiguration.Repetier_WidthCollapsed);
            _tempProfileWidth = SettingsManager.Current.Repetier_ProfileWidth;
            ExpandProfileView = SettingsManager.Current.Repetier_ExpandView;

            WebSocketInterval = SettingsManager.Current.RepetierServerPro_Interval;
        }
        
        void RegisterMessages()
        {
            #region Timer
            Messenger.Default.Register<object>(this, Messages.OnRestartTimer.ToString(), async (value) => {
                await OnRestartTimer(value);
            });

            Messenger.Default.Register<object>(this, Messages.OnTimerStopped.ToString(), (value) => {
                OnTimerStopped(value);
            });

            #endregion

            Messenger.Default.Register<RepetierServerPro>(this, Messages.OnCheckServerConnection.ToString(), async (value) => {
                await OnCheckServerConnection(value);
            });

            Messenger.Default.Register<Tuple<RepetierServerPro, string>>(this, Messages.OnServerSettingsChanged.ToString(), (value) => {
                OnServerSettingsChanged(value);
            });

            Messenger.Default.Register<object>(this, Messages.OnRefreshSettings.ToString(), (value) => {
                OnRefreshSettings(value);
            });

            Messenger.Default.Register<RepetierDashboardHostViewModel>(this, Messages.OnRefreshData.ToString(), async (value) => {
                await OnRefreshData(value);
            });


            Messenger.Default.Register<Tuple<RepetierServerPro, string>>(this, Messages.OnRefreshPrinterState.ToString(), async (value) => {
                await OnRefreshPrinterState(value);
            });
            Messenger.Default.Register<Tuple<RepetierServerPro, string>>(this, Messages.OnRefreshMessages.ToString(), async (value) => {
                await OnRefreshMessages(value);
            });
            Messenger.Default.Register<Tuple<RepetierServerPro, string>>(this, Messages.OnRefreshWebCalls.ToString(), async (value) => {
                await OnRefreshWebCalls(value);
            });
            Messenger.Default.Register<Tuple<RepetierServerPro, string>>(this, Messages.OnRefreshCurrentJobInfo.ToString(), async (value) => {
                await OnRefreshCurrentJobInfo(value);
            });
            Messenger.Default.Register<Tuple<RepetierServerPro, string>>(this, Messages.OnRefreshFiles.ToString(), async (value) => {
                await OnRefreshFiles(value);
            });
            Messenger.Default.Register<Tuple<RepetierServerPro, string>>(this, Messages.OnRefreshPrintServerSettings.ToString(), async (value) => {
                await OnRefreshPrintServerSettings(value);
            });
            Messenger.Default.Register<RepetierServerPro>(this, Messages.OnRefreshConnectionSettings.ToString(), async (value) => {
                await OnRefreshConnectionSettings(value);
            });
            // Repetier Server
            #region WebSocket
            Messenger.Default.Register<RepetierServerPro>(this, Messages.OnWebSocketReconnect.ToString(), (value) => {
                OnWebSocketReconnect(value);
            });
            #endregion

            Messenger.Default.Register<RepetierServerPro>(this, Messages.OnRefreshExternalCommands.ToString(), async (value) => {
                await OnRefreshExternalCommands(value);
            });
        }

        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        void Server_Error(object sender, EventArgs e)
        {
            logger.ErrorFormat(Strings.EventExceptionOccurredFormated, "RepetierServerPanel", e.ToString());
        }

        void Server_MessagesChanged(object sender, RepetierMessagesChangedEventArgs e)
        {
            // Update messages
            Messenger.Default.Send(new Tuple<RepetierServerPro, string>(Server, e.Printer), Messages.OnRefreshMessages.ToString());
        }

        void Server_JobsChanged(object sender, RepetierJobsChangedEventArgs e)
        {
            // Update jobstates
            Messenger.Default.Send(new Tuple<RepetierServerPro, string>(Server, e.Printer), Messages.OnRefreshMessages.ToString());
        }
        void Server_JobFinished(object sender, RepetierJobFinishedEventArgs e)
        {
            
        }
        void Server_SessionChanged(object sender, RepetierEventSessionChangedEventArgs e)
        {
            if (e != null)
                SessionId = e.Sesson;
        }

        void Server_WebSocketDataReceived(object sender, RepetierEventArgs e)
        {
            try
            {
                IsListeningToWebsocket = Server.IsListeningToWebsocket;
                PingCounter = Server.PingCounter;
                if (e.Message == null)
                    return;
                string message = e.Message;
                if (message.ToLower().Contains("session"))
                {
                    SessionId = JsonConvert.DeserializeObject<EventSession>(message);
                }

                if (SettingsManager.Current.RepetierServerPro_EnableLogging)
                {
                    logger.DebugFormat(Strings.EventWebSocketMessageReceivedFormated, message);
                }

                Debug.WriteLine(string.Format("WebSocket: {0}", e.Message));
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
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
                Server.CancelCurrentRequests();
                StopTimer();
                FetchPrinterDataViaTimer = false;
                // Make sure the timer stops
                await Task.Delay(250);

                if (!FetchPrinterDataViaTimer)
                {
                    FetchPrinterDataViaTimer = true;
                    await Task.Delay(150);
                    //StartTimer(UpdateInterval);
                    Messenger.Default.Send(Server, Messages.OnTimerStarted.ToString());
                }

                /*
                if (!FetchPrinterDataViaTimer)
                {
                    FetchPrinterDataViaTimer = true;
                    Server.ConnectWebSocket();
                    //_dispatcherTimer.Start();
                    Messenger.Default.Send(Server, Messages.OnTimerStarted.ToString());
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
                Server.CancelCurrentRequests();
                Server.DisconnectWebSocket();

                Messenger.Default.Send(Server, Messages.OnCheckServerConnection.ToString());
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

                await Server.CheckOnlineAsync();
                //await CheckConnectionAction();
                
                Debug.WriteLine(string.Format("Message: Completed => {0}", nameof(OnCheckServerConnection)));
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }

        void OnServerSettingsChanged(Tuple<RepetierServerPro, string> instance)
        {
            try
            {
                Debug.WriteLine(string.Format("Message: Started => {0}", nameof(OnServerSettingsChanged)));

                Messenger.Default.Send(instance, Messages.OnRefreshData.ToString());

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
                Debug.WriteLine(string.Format("Message: Started => {0}", nameof(OnSettingsChanged)));

                //Reload settings
                LoadSettings();

                var tempServer = new RepetierServerPro(
                    Address, API, Port, SSL);

                if (Server.CheckIfConfigurationHasChanged(tempServer))
                {
                    Server = tempServer; //RepetierServerPro.Instance = RepetierServerPro.Instance = tempServer;
                    // Update instance
                    RepetierServerPro.Instance = Server;
                    Messenger.Default.Send(tempServer, Messages.OnServerSettingsChanged.ToString());
                }
                Debug.WriteLine(string.Format("Message: Completed => {0}", nameof(OnSettingsChanged)));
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
                Debug.WriteLine(string.Format("Message: Started => {0}", nameof(OnRefreshData)));

                await RefreshDashboardAction();
                
                Debug.WriteLine(string.Format("Message: Completed => {0}", nameof(OnRefreshData)));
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
                Debug.WriteLine(string.Format("Message: Started => {0}", nameof(OnRefreshSettings)));
                //Reload settings
                LoadSettings();
                Debug.WriteLine(string.Format("Message: Completed => {0}", nameof(OnRefreshSettings)));
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }
        async Task OnRefreshFiles(Tuple<RepetierServerPro, string> instance)
        {
            try
            {
                Debug.WriteLine(string.Format("Message: Started => {0}", nameof(OnRefreshFiles)));
                string PrinterName = instance.Item2;
                if (Server.IsReady)
                {
                    await Server.CheckOnlineAsync();
                    if (Server.IsOnline)
                    {
                        Files = await Server.GetModelsAsync();
                        ModelGroups = await Server.GetModelGroupsAsync();
                    }
                }
                
                Debug.WriteLine(string.Format("Message: Completed => {0}", nameof(OnRefreshFiles)));
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }
        async Task OnRefreshExternalCommands(RepetierServerPro instance)
        {
            try
            {
                Debug.WriteLine(string.Format("Message: Started => {0}", nameof(OnRefreshFiles)));

                if (Server.IsReady)
                {
                    await Server.CheckOnlineAsync();
                    if (Server.IsOnline)
                    {
                        ExternalCommands = await Server.GetExternalCommandsAsync();
                        /*
                        var cmds = await Server.GetExternalCommandListAsync();
                        if (cmds != null)
                            ExternalCommands = new ObservableCollection<ExternalCommand>(cmds);
                        */
                    }
                }

                Debug.WriteLine(string.Format("Message: Completed => {0}", nameof(OnRefreshFiles)));
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }
        async Task OnRefreshPrintServerSettings(Tuple<RepetierServerPro, string> instance)
        {
            try
            {
                Debug.WriteLine(string.Format("Message: Started => {0}", nameof(OnRefreshPrintServerSettings)));
                string PrinterName = instance.Item2;
                await Server.SetPrinterActiveAsync(PrinterName);
                if (Server.IsReady)
                {
                    await Server.CheckOnlineAsync();
                    if (Server.IsOnline)
                    {
                        ServerSettings = await Server.GetPrinterConfigAsync();
                    }
                }
 
                Debug.WriteLine(string.Format("Message: Completed => {0}", nameof(OnRefreshPrintServerSettings)));
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }
        async Task OnRefreshConnectionSettings(RepetierServerPro instance)
        {
            try
            {
                Debug.WriteLine(string.Format("Message: Started => {0}", nameof(OnRefreshConnectionSettings)));

                if (Server.IsReady)
                {
                    await Server.CheckOnlineAsync();
                    if (Server.IsOnline)
                    {
                        //ConnectionSettings = await Server.retrieveConnectionSettings();
                    }
                }

                Debug.WriteLine(string.Format("Message: Completed => {0}", nameof(OnRefreshConnectionSettings)));
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
            }
        }
        async Task OnRefreshMessages(Tuple<RepetierServerPro, string> instance)
        {
            try
            {
                Debug.WriteLine(string.Format("Message: Started => {0}", nameof(OnRefreshMessages)));
                if (instance == null) return;
                string PrinterName = instance.Item2;

                RepetierMessages = await Server.GetMessagesAsync();

                Debug.WriteLine(string.Format("Message: Completed => {0}", nameof(OnRefreshMessages)));
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }
        async Task OnRefreshWebCalls(Tuple<RepetierServerPro, string> instance)
        {
            try
            {
                Debug.WriteLine(string.Format("Message: Started => {0}", nameof(OnRefreshWebCalls)));
                if (instance == null) return;
                string PrinterName = instance.Item2;
                WebCalls = await Server.GetWebCallActionsAsync();
                Debug.WriteLine(string.Format("Message: Completed => {0}", nameof(OnRefreshWebCalls)));
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }
        async Task OnRefreshPrinterState(Tuple<RepetierServerPro, string> instance)
        {
            try
            {
                //Debug.WriteLine(string.Format("Message: Started => {0}", nameof(OnRefreshPrinterState)));
                if (instance == null) return;
                string PrinterName = instance.Item2;
                var state = await Server.GetStateObjectAsync();
                if(state != null)
                    CurrentPrinterState = state.Printer;

                //Debug.WriteLine(string.Format("Message: Completed => {0}", nameof(OnRefreshPrinterState)));
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }

        async Task OnRefreshCurrentJobInfo(Tuple<RepetierServerPro, string> instance)
        {
            try
            {
                if (instance == null)
                {
                    return;
                }
                string PrinterName = instance.Item2;

                CurrentJobInfo = await Server.GetCurrentPrintInfoAsync();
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
                Server.ConnectWebSocket();
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
            }
        }

        #endregion

        #region Events
        async void _dispatcherTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                if (SettingsManager.Current.RepetierServerPro_EnableLogging)
                {
                    logger.WarnFormat(Strings.EventWebSocketClosedFormated, PingCounter);
                }

                await Task.Run(async () =>
                {
                    await Server.CheckOnlineAsync();
                    if (Server.IsOnline)
                    {
                        FetchPrinterDataViaTimer = true;
                        List<Task> tasks = new();

                        foreach(DragablzTabItem tab in TabItems)
                        {
                            tasks.Add(OnRefreshPrinterState(new Tuple<RepetierServerPro, string>(Server, tab.Header)));
                            tasks.Add(OnRefreshCurrentJobInfo(new Tuple<RepetierServerPro, string>(Server, tab.Header)));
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
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        #endregion

        #region Commands
        public ICommand RefreshDashboardCommand
        {
            get { return new RelayCommand(async (p) => await RefreshDashboardAction(), (p) => RefreshDashboardCommand_CanExecute()); }
        }
        bool RefreshDashboardCommand_CanExecute()
        {
            // Do nothing if no Pro license was found
            return IsLicenseValid;
        }
        async Task RefreshDashboardAction()
        {
            //IsRefreshing = true;
            IsConnecting = true;
            try
            {
                if (!Server.IsReady) return;
                await Server.CheckOnlineAsync();
                IsOnline = Server.IsOnline;
                if (IsOnline)
                {
                    Printers = await Server.GetPrintersAsync();
                    ExternalCommands = await Server.GetExternalCommandsAsync();

                    // Load last used printer as default
                    if (!string.IsNullOrEmpty(DefaultPrinter))
                    {
                        RepetierPrinter defaultPrinter = Printers.FirstOrDefault(printer => printer.Slug == DefaultPrinter);
                        if (defaultPrinter != null)
                        {
                            DragablzTabItem item = TabItems.FirstOrDefault(i => i.Header == defaultPrinter.Name);
                            if (item == null)
                            {
                                TabItems.Add(new DragablzTabItem(defaultPrinter.Name, new RepetierServerProControlPanelView(defaultPrinter.Slug), _tabId));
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
                        }
                    }
                    /* Causes slow loading */
                    if (!Server.IsListeningToWebsocket)
                    {
                        Server.ConnectWebSocket();
                    }
                }

            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
            IsConnecting = false;
        }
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
            Server = RepetierServerPro.Instance;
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

        public async Task OnViewVisible()
        {
            try
            {
                if (Server.CheckIfConfigurationHasChanged(RepetierServerPro.Instance))
                {
                    Server = RepetierServerPro.Instance;
                    Server.Error += Server_Error;
                    Server.WebSocketDataReceived += Server_WebSocketDataReceived;
                }
                
                OnPropertyChanged(nameof(IsLicenseValid));
                if (IsLicenseValid)
                    await RefreshDashboardAction();
                    //Messenger.Default.Send(this, Messages.OnRefreshData.ToString());
                //RefreshDashboardAction();
                
            }
            catch(Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        public void OnViewHide()
        {
            try
            {
                if (!CloseWebSocketWhenLeaving)
                    return;
                _dispatcherTimer.Stop();
                /*
                if (WebSocket != null)
                {
                    if (WebSocket.ReadyState == WebSocketState.Open)
                        WebSocket.CloseAsync();
                }
                */
            }
            catch(Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }
        public async void AddTab(string host = null)
        {
            try
            {
                _tabId++;
                _ = host;

                CustomDialog _dialog = new() { Title = Strings.Printers };
                ChooseRepetierPrinterViewModel chooseRepetierPrinterViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    DragablzTabItem item = TabItems.FirstOrDefault(i => i.Header == instance.SelectedPrinter.Name);
                    if (item == null)
                    {
                        TabItems.Add(new DragablzTabItem(instance.SelectedPrinter.Name, new RepetierServerProControlPanelView(instance.SelectedPrinter.Slug), _tabId));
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
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , Server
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
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }
        #endregion

        #region iCommands & Actions

        public ICommand GoProCommand
        {
            get => new RelayCommand(p => GoProAction());
        }
        async void GoProAction()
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

        #region GoToSettings
        public ICommand OpenSettingsCommand
        {
            get { return new RelayCommand(p => OpenSettingsAction()); }
        }

        static void OpenSettingsAction()
        {
            EventSystem.RedirectToSettings(SettingsViewName.Repetier);
        }
        #endregion

        public ICommand ConnectCommand
        {
            get { return new RelayCommand(async(p) => await ConnectAction()); }
        }
        async Task ConnectAction()
        {
            try
            {
                if (Server.IsReady)
                {

                    await Server.CheckOnlineAsync();
                    if (Server.IsOnline)
                    {
                        await OnViewVisible();
                    }
                    else
                    {
                        await this._dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogRepetierServerProOfflineHeadline,
                            Strings.DialogRepetierServerProOfflineContent
                            );
                    }
                }
                else
                {
                    await this._dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogRepetierServerProNotConfiguredHeadline,
                        Strings.DialogRepetierServerProNotConfiguredContent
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
            get { return new RelayCommand(p => AddTabAction()); }
        }

        async void AddTabAction()
        {
            try
            {
                _tabId++;

                CustomDialog _dialog = new() { Title = Strings.Printers };
                ChooseRepetierPrinterViewModel chooseRepetierPrinterViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    DragablzTabItem item = TabItems.FirstOrDefault(i => i.Header == instance.SelectedPrinter.Name);
                    if (item == null)
                    {
                        TabItems.Add(new DragablzTabItem(instance.SelectedPrinter.Name, new RepetierServerProControlPanelView(instance.SelectedPrinter.Slug), _tabId));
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
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , Server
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
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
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
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion
    }
}
