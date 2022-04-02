using AndreasReitberger;
using AndreasReitberger.Models;
using Dragablz;
using GalaSoft.MvvmLight.Messaging;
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
                if(_dispatcherTimer != null)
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

        ObservableCollection<RepetierServerPro> _servers = new();
        public ObservableCollection<RepetierServerPro> Servers
        {
            get => _servers;
            set
            {
                if (_servers == value) return;
                _servers = value;
                OnPropertyChanged();
            }
        }

        RepetierServerPro _instance = RepetierServerPro.Instance;
        public RepetierServerPro Instance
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

        /*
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

        int _port = GlobalStaticConfiguration.RepetierServerPro_DefaultPort;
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
        */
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
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        void InitTabs()
        {
            try
            {
                TabItems = new ObservableCollection<DragablzTabItem>();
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
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        void InitServer()
        {
            try
            {

                RepetierServerPro server = Servers?.FirstOrDefault(s => s.ServerAddress == Server);
                if (server != null)
                {
                    Instance = server;
                    Instance.Error += Server_Error;
                    Instance.WebSocketDataReceived += Server_WebSocketDataReceived;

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
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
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
            Messenger.Default.Send(new Tuple<RepetierServerPro, string>(Instance, e.Printer), Messages.OnRefreshMessages.ToString());
        }

        void Server_JobsChanged(object sender, RepetierJobsChangedEventArgs e)
        {
            // Update jobstates
            Messenger.Default.Send(new Tuple<RepetierServerPro, string>(Instance, e.Printer), Messages.OnRefreshMessages.ToString());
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
                IsListeningToWebsocket = Instance.IsListeningToWebsocket;
                PingCounter = Instance.PingCounter;
                if (e.Message == null)
                    return;
                string message = e.Message;
                if (message.ToLower().Contains("session"))
                {
                    SessionId = JsonConvert.DeserializeObject<EventSession>(message);
                }
                if (DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.RepetierServerPro_EnableLogging, true));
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

        async void DispatcherTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                if (EnableLogging)
                {
                    logger.WarnFormat(Strings.EventWebSocketClosedFormated, PingCounter);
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
                            tasks.Add(OnRefreshPrinterState(new Tuple<RepetierServerPro, string>(Instance, tab.Header)));
                            tasks.Add(OnRefreshCurrentJobInfo(new Tuple<RepetierServerPro, string>(Instance, tab.Header)));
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
                    Messenger.Default.Send(Instance, Messages.OnTimerStarted.ToString());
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
                Instance.CancelCurrentRequests();
                Instance.DisconnectWebSocket();

                Messenger.Default.Send(Instance, Messages.OnCheckServerConnection.ToString());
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
        async Task OnRefreshFiles(Tuple<RepetierServerPro, string> instance)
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
        async Task OnRefreshExternalCommands(RepetierServerPro instance)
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
        async Task OnRefreshPrintServerSettings(Tuple<RepetierServerPro, string> instance)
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
        async Task OnRefreshConnectionSettings(RepetierServerPro instance)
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
        async Task OnRefreshMessages(Tuple<RepetierServerPro, string> instance)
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
        async Task OnRefreshWebCalls(Tuple<RepetierServerPro, string> instance)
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
        async Task OnRefreshPrinterState(Tuple<RepetierServerPro, string> instance)
        {
            try
            {
                if (instance == null) return;
                string PrinterName = instance.Item2;
                var state = await Instance.GetStateObjectAsync();
                if(state != null)
                    CurrentPrinterState = state.Printer;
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
                IsBusy = true;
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

                            Servers = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<RepetierServerPro>>(settings, ApplicationSettingsKey.RepetierServerPro_Servers, new());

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
                            logger.InfoFormat(Strings.EventPageRefreshedFormated, nameof(RepetierDashboardHostViewModel));
                        }
                        catch (Exception exc)
                        {
                            logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        }
                    });
                });

            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            IsBusy = false;
        }
        #endregion

        public ICommand RefreshDashboardCommand => new RelayCommand(async(p) => await Task.Run(async() => await RefreshAction()), (p) => RefreshCommand_CanExecute());
        bool RefreshCommand_CanExecute()
        {
            // Do nothing if no Pro license was found
            return IsLicenseValid;
        }
        async Task RefreshAction()
        {
            //IsRefreshing = true;
            IsConnecting = true;
            IsBusy = true;
            try
            {
                if (!Instance.IsReady) return;
                await Instance.CheckOnlineAsync();
                IsOnline = Instance.IsOnline;
                if (IsOnline)
                {
                    Printers = await Instance.GetPrintersAsync();
                    ExternalCommands = await Instance.GetExternalCommandsAsync();

                    // Load last used printer as default
                    if (!string.IsNullOrEmpty(DefaultPrinter))
                    {
                        RepetierPrinter defaultPrinter = Printers.FirstOrDefault(printer => printer.Slug == DefaultPrinter);
                        if (defaultPrinter != null)
                        {
                            await Application.Current.Dispatcher.InvokeAsync(async() =>
                            {
                                DragablzTabItem item = TabItems.FirstOrDefault(i => i.Header == defaultPrinter.Name);
                                if (item == null)
                                {
                                    TabItems.Add(new DragablzTabItem(defaultPrinter.Name, new RepetierServerProControlPanelView(defaultPrinter.Slug, Instance), _tabId));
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
                            });
                        }
                    }
                    /* Causes slow loading */
                    if (!Instance.IsListeningToWebsocket)
                    {
                        Instance.ConnectWebSocket();
                    }
                }
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
            IsConnecting = false;
            IsBusy = false;
        }

        #region Pro Version
        public ICommand GoProCommand => new RelayCommand(async (p) => await GoProAction());
        async Task GoProAction()
        {
            try
            {
                string uri = GlobalStaticConfiguration.goProUri;
                await ConfirmExternalUriHelper.OpenExternalUriAsync(uri, this, _dialogCoordinator);
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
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
                IsBusy = true;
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
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
            IsBusy = false;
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
            Instance = RepetierServerPro.Instance;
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
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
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
                //Messenger.Default.Send(this, Messages.OnRefreshData.ToString());
                //RefreshDashboardAction();

            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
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
