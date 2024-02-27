using AndreasReitberger.API.Repetier;
using AndreasReitberger.API.Repetier.Models;
using CommunityToolkit.Mvvm.Messaging;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Messaging;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Views;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class RepetierControlPanelViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        readonly DispatcherTimer _dispatcherTimer = new();
        #endregion

        #region Properties

        #region ModulState
        [ObservableProperty]
        bool isFirstStart = true;
        partial void OnIsFirstStartChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_FirstStart, value);
            }
        }
        [ObservableProperty]
        bool printerIsOnline = true;

        [ObservableProperty]
        bool showNote = true;
        partial void OnShowNoteChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ShowNote, value);
            }
        }
        [ObservableProperty]
        double progress = 0;

        [ObservableProperty]
        double remainingPrintTime = 0;

        [ObservableProperty]
        EventSession? sessionId;

        #endregion

        #region Expander

        [ObservableProperty]
        bool expandProfileView;
        partial void OnExpandProfileViewChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_Panel_ExpandView, value);
            }
            if (_canProfileWidthChange)
                ResizeProfile(false);
        }

        bool _canProfileWidthChange = true;
        double _tempProfileWidth;

        [ObservableProperty]
        GridLength profileWidth;
        partial void OnProfileWidthChanged(GridLength value)
        {
            if (!IsLoading && Math.Abs(value.Value - GlobalStaticConfiguration.RepetierServerPro_Panel_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix) // Do not save the size when collapsed
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_Panel_ProfileWidth, value.Value);
            }
            if (_canProfileWidthChange)
                ResizeProfile(true);
        }

        #endregion

        #region Server
        [ObservableProperty]
        RepetierClient? server;

        [ObservableProperty]
        bool isOnline = true;

        #endregion

        #region PrintServerSettings
        [ObservableProperty]
        RepetierPrinterState? printersState;

        [ObservableProperty]
        RepetierPrinterConfig? serverSettings;

        [ObservableProperty]
        bool hasWebCams = false;

        [ObservableProperty]
        ObservableCollection<RepetierPrinterConfigWebcam> webCams = [];

        [ObservableProperty]
        RepetierPrinterConfigWebcam? selectedWebCam;

        [ObservableProperty]
        byte[] thumb = [];

        #region PrinterSetup

        [ObservableProperty]
        int currentExtruder = 0;
        partial void OnCurrentExtruderChanged(int value) => SetSelectedExtruder(value);

        [ObservableProperty]
        RepetierPrinterHeaterComponent? selectedExtruder;

        [ObservableProperty]
        ObservableCollection<RepetierPrinterHeaterComponent> extruders = [];

        [ObservableProperty]
        int currentHeatedBed = 0;
        partial void OnCurrentHeatedBedChanged(int value) => SetSelectedHeatedBed(value);

        [ObservableProperty]
        RepetierPrinterHeaterComponent? selectedHeatedBed;

        [ObservableProperty]
        ObservableCollection<RepetierPrinterHeaterComponent> heatedBeds = [];

        [ObservableProperty]
        int currentHeatedChamber = 0;
        partial void OnCurrentHeatedChamberChanged(int value) => SetSelectedHeatedChamber(value);

        [ObservableProperty]
        RepetierPrinterHeaterComponent? selectedHeatedChamber;

        [ObservableProperty]
        ObservableCollection<RepetierPrinterHeaterComponent> heatedChambers = [];

        [ObservableProperty]
        int currentFan = 0;
        partial void OnCurrentFanChanged(int value) => SetSelectedFan(value);

        [ObservableProperty]
        RepetierPrinterFan? selectedFan;

        [ObservableProperty]
        ObservableCollection<RepetierPrinterFan> fans = [];

        #endregion

        #region Directions

        [ObservableProperty]
        bool hasXHome = false;

        [ObservableProperty]
        bool hasYHome = false;

        [ObservableProperty]
        bool hasZHome = false;

        [ObservableProperty]
        long x = 0;

        [ObservableProperty]
        long y = 0;

        [ObservableProperty]
        long z = 0;

        #endregion

        #region States
        [ObservableProperty]
        bool powerOn = false;

        [ObservableProperty]
        bool rec = false;

        [ObservableProperty]
        bool volumetric = false;

        [ObservableProperty]
        bool sdCardMounted = false;

        #endregion

        #region CurrentStateObjects

        [ObservableProperty]
        bool isPrinting = false;

        [ObservableProperty]
        bool isPaused = false;

        [ObservableProperty]
        RepetierCurrentPrintInfo currentJobInfo = new() { Active = false, Jobid = 0 };

        [ObservableProperty]
        RepetierPrinterState? currentPrinterState;

        [ObservableProperty]
        int fanSpeed = 0;

        #endregion

        #region Printer Control

        [ObservableProperty]
        int selectedStepSize = 1;

        [ObservableProperty]
        ObservableCollection<string> steps =
        [
            "0.1",
            "1",
            "10",
            "100",
        ];

        [ObservableProperty]
        double distanceMovement = 10;

        [ObservableProperty]
        bool hasDoubleExtruder = false;

        [ObservableProperty]
        bool hasHeatedChamber = false;

        [ObservableProperty]
        bool hasHeatedBed = false;

        [ObservableProperty]
        long setExtruderTemp = 0;

        [ObservableProperty]
        long setExtruderTemp2 = 0;

        [ObservableProperty]
        long heatbedTemp = 0;

        [ObservableProperty]
        long setHeatbedTemp = 0;

        [ObservableProperty]
        long heatedChamberTemp = 0;

        [ObservableProperty]
        long setHeatedChamberTemp = 0;

        [ObservableProperty]
        bool isFanRunning = false;

        [ObservableProperty]
        int setFanSpeed = 0;
        partial void OnSetFanSpeedChanged(int value)
        {
            if (SetFanCommand.CanExecute(null))
                SetFanCommand.Execute(null);
        }

        [ObservableProperty]
        long speedMultiplier = 100;

        [ObservableProperty]
        int setSpeedMultiplier = 100;

        [ObservableProperty]
        long flowMultiplier = 100;

        [ObservableProperty]
        int setFlowMultiplier = 100;

        #endregion

        #region Files

        [ObservableProperty]
        bool isLoadingFiles = false;

        [ObservableProperty]
        new ObservableCollection<RepetierModel> files = [];

        [ObservableProperty]
        ObservableCollection<string> modelGroups = [];

        #endregion

        #region Folders
        [ObservableProperty]
        bool currentPathIsEmpty = false;

        [ObservableProperty]
        string currentPath = string.Empty;

        #endregion

        #region Messages
        [ObservableProperty]
        RepetierMessage? selectedMessage;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasMessages))]
        ObservableCollection<RepetierMessage> repetierMessages = [];

        public bool HasMessages => RepetierMessages?.Count > 0;

        #endregion

        #region External Commands

        [ObservableProperty]
        ObservableCollection<ExternalCommand> externalCommands = [];
        #endregion

        #region Misc
        [ObservableProperty]
        long numberOfExtruders = 0;

        [ObservableProperty]
        long activeExtruder = 0;

        [ObservableProperty]
        long layer = 0;

        [ObservableProperty]
        long lights = 0;

        [ObservableProperty]
        long debugLevel = 0;

        #endregion

        #endregion

        #region Ui
        [ObservableProperty]
        string printer = string.Empty;

        [ObservableProperty]
        bool showCurrentPrintInfos = true;
        partial void OnShowCurrentPrintInfosChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ShowCurrentPrintInfos, value);
            }
        }

        [ObservableProperty]
        bool showCurrentConnectionInfos = true;
        partial void OnShowCurrentConnectionInfosChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ShowCurrentConnectionInfos, value);
            }
        }

        [ObservableProperty]
        bool showWebCam = true;
        partial void OnShowWebCamChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ShowWebCam, value);
            }
        }
        #endregion

        #region Printers
        [ObservableProperty]
        bool isPrinterOnline = true;

        [ObservableProperty]
        new ObservableCollection<RepetierPrinter> printers = [];

        [ObservableProperty]
        RepetierPrinterViewInfo? printerView;

        [ObservableProperty]
        ICollectionView? printerViews;

        [ObservableProperty]
        RepetierPrinterViewInfo? selectedPrinterView;

        [ObservableProperty]
        IList selectedPrintersView = new ArrayList();

        #endregion

        #region ModelViews 

        [ObservableProperty]
        RepetierModelViewInfo? modelView;

        [ObservableProperty]
        ICollectionView? modelViews;

        [ObservableProperty]
        RepetierModelViewInfo? selectedModelView;

        [ObservableProperty]
        IList selectedModelsView = new ArrayList();

        #endregion

        #region Search

        [ObservableProperty]
        string searchModel = string.Empty;
        partial void OnSearchModelChanged(string value)
        {
            ModelViews?.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(ModelViews);
            IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                if (o is not RepetierModelViewInfo p) return false;
                return p.Name.Contains(value);
            };
        }

        [ObservableProperty]
        string searchPrinter = string.Empty;
        partial void OnSearchPrinterChanged(string value)
        {
            PrinterViews?.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(PrinterViews);
            IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                if (o is not PrinterViewInfo p) return false;
                return p.Name.Contains(value);
            };
        }
        #endregion

        #endregion

        #region Constructor
        public RepetierControlPanelViewModel(IDialogCoordinator dialog, string printer, RepetierClient server)
        {
            _dialogCoordinator = dialog;
            Printer = printer;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            Server = server;

            _dispatcherTimer.Tick += DispatcherTimer_Tick;
            _dispatcherTimer.Interval = new TimeSpan(0, 0, 0, 2);

            RepetierMessages.CollectionChanged += Messages_CollectionChanged;

            Files.CollectionChanged += Models_CollectionChanged;
            CreateModelViewInfos();

            Printers.CollectionChanged += Printers_CollectionChanged;
            CreatePrinterViewInfos();

            RegisterMessages();
            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, this.GetType().Name));
        }

        void RegisterMessages()
        {
            // Notification on changes
            WeakReferenceMessenger.Default.Register<RepetierControlPanelViewModel, RepetierCurrentPrintInfo, string>(this, Messages.OnCurrentJobInfoChanged.ToString(),
                static (r, m) => r.OnCurrentJobInfoChangedMsg(m));


            WeakReferenceMessenger.Default.Register<RepetierControlPanelViewModel, ObservableCollection<RepetierModel>, string>(this, Messages.OnFilesChanged.ToString(),
                static (r, m) => r.OnFilesChangedMsg(m));

            WeakReferenceMessenger.Default.Register<RepetierControlPanelViewModel, RepetierPrinterConfig, string>(this, Messages.OnPrintServerSettingsChanged.ToString(),
            static (r, m) => r.OnPrintServerSettingsChanged(m));

            WeakReferenceMessenger.Default.Register<RepetierControlPanelViewModel, RepetierPrinterState, string>(this, Messages.OnPrinterStateChanged.ToString(),
                static (r, m) => r.OnPrinterStateChanged(m));

            WeakReferenceMessenger.Default.Register<RepetierControlPanelViewModel, ObservableCollection<RepetierMessage>, string>(this, Messages.OnMessagesChanged.ToString(),
                static (r, m) => r.OnMessagesChanged(m));

            WeakReferenceMessenger.Default.Register<RepetierControlPanelViewModel, EventSession, string>(this, Messages.OnSessionIdChanged.ToString(),
            static (r, m) => r.OnSessionIdChangedMsg(m));

            // Actions
            WeakReferenceMessenger.Default.Register<RepetierControlPanelViewModel, RepetierClient, string>(this, Messages.OnRefreshData.ToString(),
            static async (r, m) => await r.OnRefreshData(m));

            WeakReferenceMessenger.Default.Register<RepetierControlPanelViewModel, RepetierClient, string>(this, Messages.OnRefreshSettings.ToString(),
            static (r, m) => r.OnRefreshSettings(m));
        }

        void Messages_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(RepetierMessages));
            OnPropertyChanged(nameof(HasMessages));
        }

        void Printers_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            CreatePrinterViewInfos();
        }

        void Models_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            CreateModelViewInfos();
        }
        #endregion

        #region Messages

        // Timer

        void OnRefreshSettings(object instance)
        {
            try
            {
                //LoadSettings();
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
            }
        }
        async Task OnRefreshData(RepetierClient instance)
        {
            try
            {
                Debug.WriteLine(string.Format("Message: Started => {0} (ViewModel {1})", nameof(OnRefreshData), nameof(RepetierControlPanelViewModel)));
                Server = RepetierClient.Instance;
                await RefreshDashboardAction();
                Debug.WriteLine(string.Format("Message: Completed => {0} (ViewModel {1})", nameof(OnRefreshData), nameof(RepetierControlPanelViewModel)));
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }

        void OnCurrentJobInfoChangedMsg(RepetierCurrentPrintInfo? instance)
        {
            try
            {
                //Debug.WriteLine(string.Format("Message: Started => {0} (ViewModel {1})", nameof(OnCurrentJobInfoChanged), nameof(RepetierServerProControlPanelViewModel)));
                if (instance is not null)
                {
                    // Get job infos from the printer 
                    CurrentJobInfo = instance;
                    if (CurrentJobInfo == null)
                    {
                        IsPrinterOnline = false;
                        IsPrinting = false;
                        IsPaused = false;
                        Progress = 0;
                        RemainingPrintTime = 0;
                    }
                    else
                    {
                        IsPrinting = CurrentJobInfo.Jobid > 0;
                        IsPrinterOnline = CurrentJobInfo.Online > 0;


                        Progress = CurrentJobInfo.Done;
                        RemainingPrintTime = CurrentJobInfo.RemainingPrintTime ?? 0;
                        IsPaused = CurrentJobInfo.Paused;
                    }
                    OnPropertyChanged(nameof(IsPrinting));
                }
                //Debug.WriteLine(string.Format("Message: Completed => {0} (ViewModel {1})", nameof(OnCurrentJobInfoChanged), nameof(RepetierServerProControlPanelViewModel)));
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }
        void OnPrinterStateChanged(RepetierPrinterState? stateObject)
        {
            try
            {
                if (stateObject == null) return;
                //Debug.WriteLine(string.Format("Message: Started => {0} (ViewModel {1})", nameof(OnPrinterStateChanged), nameof(RepetierServerProControlPanelViewModel)));

                PrintersState = stateObject;
                if (PrintersState is not null)
                {
                    Extruders = new ObservableCollection<RepetierPrinterHeaterComponent>(PrintersState.Extruder);
                    HeatedBeds = new ObservableCollection<RepetierPrinterHeaterComponent>(PrintersState.HeatedBeds);
                    HeatedChambers = new ObservableCollection<RepetierPrinterHeaterComponent>(PrintersState.HeatedChambers);
                    Fans = new ObservableCollection<RepetierPrinterFan>(PrintersState.Fans);
                    //HasFan = Fans is not null && Fans.Count > 0;

                    FlowMultiplier = PrintersState.FlowMultiply;
                    SpeedMultiplier = PrintersState.SpeedMultiply;

                    HasXHome = PrintersState.HasXHome;
                    HasYHome = PrintersState.HasYHome;
                    HasZHome = PrintersState.HasZHome;

                    X = PrintersState.X;
                    Y = PrintersState.Y;
                    Z = PrintersState.Z;

                    PowerOn = PrintersState.PowerOn;
                    Lights = PrintersState.Lights;
                    Layer = PrintersState.Layer;

                    ActiveExtruder = PrintersState.ActiveExtruder;
                    NumberOfExtruders = PrintersState.NumExtruder;

                    DebugLevel = PrintersState.DebugLevel;
                    SdCardMounted = PrintersState.SdcardMounted;
                    Rec = PrintersState.Rec;


                    SetSelectedExtruder(CurrentExtruder);
                    HasDoubleExtruder = Extruders is not null && Extruders.Count > 1;

                    SetSelectedHeatedBed(CurrentHeatedBed);
                    HasHeatedBed = HeatedBeds is not null && HeatedBeds.Count > 0;


                    SetSelectedHeatedChamber(CurrentHeatedChamber);
                    HasHeatedChamber = HeatedChambers is not null && HeatedChambers.Count > 0;

                    SetSelectedFan(CurrentFan);
                }
                //Debug.WriteLine(string.Format("Message: Completed => {0} (ViewModel {1})", nameof(OnPrinterStateChanged), nameof(RepetierServerProControlPanelViewModel)));
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }
        void OnMessagesChanged(ObservableCollection<RepetierMessage> messages)
        {
            try
            {
                if (messages == null) return;
                // Only the messages for this printer
                RepetierMessages = new ObservableCollection<RepetierMessage>(messages.Where(message => message.Slug == Printer));
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }

        void OnFilesChangedMsg(ObservableCollection<RepetierModel> files)
        {
            try
            {
                if (files == null) return;
                Files = files;
                CreateModelViewInfos();
                CurrentPathIsEmpty = Files.Count == 0;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format("Messaging: Exception => {0}", exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        void OnPrintServerSettingsChanged(RepetierPrinterConfig settings)
        {
            try
            {
                if (settings == null) return;
                ServerSettings = settings;
                if (ServerSettings is not null)
                {

                    //SelectedWebCam = config.Webcam;
                    WebCams = new ObservableCollection<RepetierPrinterConfigWebcam>(ServerSettings.Webcams);
                    //WebCams.CollectionChanged += WebCams_CollectionChanged;
                    if (WebCams.Count > 0)
                        SelectedWebCam = WebCams[0];
                    HasWebCams = WebCams is not null && WebCams.Count > 0;
                    if (!HasWebCams)
                        ShowWebCam = false;
                    else
                    {
                        // Get the webcam uri
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format("Messaging: Exception => {0}", exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        void OnSessionIdChangedMsg(EventSession instance)
        {
            try
            {
                SessionId = instance;
                if (SessionId is not null && Server is not null)
                {
                    Server.SessionId = SessionId.Session;
                    RepetierClient.Instance = Server;
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format("Messaging: Exception => {0}", exc.Message));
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
                ExpandProfileView = Math.Abs(ProfileWidth.Value - GlobalStaticConfiguration.RepetierServerPro_Panel_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix;
            }
            else
            {
                if (ExpandProfileView)
                {
                    ProfileWidth = Math.Abs(_tempProfileWidth - GlobalStaticConfiguration.RepetierServerPro_Panel_WidthCollapsed) < GlobalStaticConfiguration.FloatPointFix ?
                        new GridLength(GlobalStaticConfiguration.RepetierServerPro_Panel_DefaultWidthExpanded) :
                        new GridLength(_tempProfileWidth);
                }
                else
                {
                    _tempProfileWidth = ProfileWidth.Value;
                    ProfileWidth = new GridLength(GlobalStaticConfiguration.RepetierServerPro_Panel_WidthCollapsed);
                }
            }

            _canProfileWidthChange = true;
        }
        #endregion

        void CreateModelViewInfos()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                Canvas c = new();
                _ = c.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.File });
                ModelViews = new CollectionViewSource
                {
                    Source = Files.Select(m => new RepetierModelViewInfo()
                    {
                        Name = m.Name,
                        Model = m,
                        Icon = c,
                        GroupName = m.Group,
                    }).ToList()
                }.View;
                ModelViews.SortDescriptions.Add(new SortDescription(nameof(RepetierModelViewInfo.GroupName), ListSortDirection.Ascending));
                ModelViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(RepetierModelViewInfo.GroupName)));
            });
        }
        void CreatePrinterViewInfos()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                Canvas c = new();
                _ = c.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.Printer3d });
                PrinterViews = new CollectionViewSource
                {
                    Source = Printers.Select(p => new RepetierPrinterViewInfo()
                    {
                        Name = p.Name,
                        Printer = p,
                        Icon = c,
                        Group = RepetierPrinterViewManager.Group.Misc,
                    }).ToList()
                }.View;
                PrinterViews.SortDescriptions.Add(new SortDescription(nameof(RepetierPrinterViewInfo.Group), ListSortDirection.Ascending));
                PrinterViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(RepetierPrinterViewInfo.Group)));
            });
        }

        async Task OnRefreshPrinterState()
        {
            try
            {
                RepetierPrinterState state = await Server.GetStateForPrinterAsync(Printer);
                if (state is not null)
                {
                    OnPrinterStateChanged(state);
                }
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }

        async Task OnRefreshCurrentJobInfo()
        {
            try
            {
                RepetierCurrentPrintInfo printInfo = await Server.GetCurrentPrintInfoForPrinterAsync(Printer);
                OnCurrentJobInfoChangedMsg(printInfo);
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }

        async Task OnRefreshMessages()
        {
            try
            {
                OnMessagesChanged(await Server.GetMessagesAsync(Printer));
            }
            catch (Exception exc)
            {
                Debug.WriteLine(string.Format("Messaging: Exception => {0}", exc.Message));
                return;
            }
        }
        #endregion

        #region Command & Actions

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
                        ApplicationSettingsKey.RepetierServerPro_ShowNote,
                        ApplicationSettingsKey.RepetierServerPro_FirstStart,

                        ApplicationSettingsKey.RepetierServerPro_Panel_ExpandView,
                        ApplicationSettingsKey.RepetierServerPro_Panel_ProfileWidth,

                        ApplicationSettingsKey.RepetierServerPro_ShowCurrentConnectionInfos,
                        ApplicationSettingsKey.RepetierServerPro_ShowCurrentPrintInfos,
                        ApplicationSettingsKey.RepetierServerPro_ShowWebCam,

                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            // General
                            ShowNote = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_ShowNote);
                            IsFirstStart = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_FirstStart);

                            // View
                            ExpandProfileView = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_Panel_ExpandView);
                            _tempProfileWidth = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.RepetierServerPro_Panel_ProfileWidth);
                            ProfileWidth = ExpandProfileView ?
                                new GridLength(_tempProfileWidth) :
                                new GridLength(GlobalStaticConfiguration.GcodeMultiParser_WidthCollapsed);

                            // Server
                            ShowCurrentConnectionInfos = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_ShowCurrentConnectionInfos, true);
                            ShowCurrentPrintInfos = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_ShowCurrentPrintInfos, true);
                            ShowWebCam = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_ShowWebCam, false);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(RepetierControlPanelViewModel));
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

        #region HostView
        public ICommand RefreshDashboardCommand => new RelayCommand(async (p) => await Task.Run(async () => await RefreshDashboardAction()));
        async Task RefreshDashboardAction()
        {
            await DispatchManager.UpdateUIThreadSaveAsync(() =>
            {
                IsBusyCounter++;
                IsRefreshing = true;
            });
            try
            {
                Task[] tasks = new Task[]
                {
                    FetchSettingsAction(),
                    FetchCurrentPrintInfoAction(),
                    FetchPrinterStateAction(),
                    RefreshMessagesAction(),
                    RefreshModelListAction(),
                };
                await Task.WhenAll(tasks);

            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() =>
            {
                IsRefreshing = false;
                IsBusyCounter--;
            });
        }

        public ICommand RefreshSettingsCommand => new RelayCommand(async (p) => await FetchSettingsAction());
        async Task FetchSettingsAction()
        {
            try
            {
                if (Server.IsReady)
                {
                    await Server.CheckOnlineAsync();
                    if (Server.IsOnline)
                    {
                        RepetierPrinterConfig serverSettings = await Server.GetPrinterConfigAsync(Printer);
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            try
                            {
                                ServerSettings = serverSettings;
                                OnPrintServerSettingsChanged(ServerSettings);
                            }
                            catch (Exception exc)
                            {
                                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                                EventManager.Instance.LogError(exc);
                            }
                        });
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand FetchCurrentPrintInfoCommand => new RelayCommand(async (p) => await FetchCurrentPrintInfoAction());
        async Task FetchCurrentPrintInfoAction()
        {
            try
            {
                if (Server.IsReady)
                {
                    await Server.CheckOnlineAsync();
                    if (Server.IsOnline)
                    {
                        RepetierCurrentPrintInfo printInfo = await Server.GetCurrentPrintInfoForPrinterAsync(Printer);
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            try
                            {
                                OnCurrentJobInfoChangedMsg(CurrentJobInfo);
                            }
                            catch (Exception exc)
                            {
                                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                                EventManager.Instance.LogError(exc);
                            }
                        });
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand FetchPrinterStateCommand => new RelayCommand(async (p) => await FetchPrinterStateAction());
        async Task FetchPrinterStateAction()
        {
            try
            {
                if (Server.IsReady)
                {
                    await Server.CheckOnlineAsync();
                    if (Server.IsOnline)
                    {
                        RepetierPrinterStateRespone state = await Server.GetStateObjectForPrinterAsync(Printer);
                        if (state is not null)
                        {
                            await DispatchManager.UpdateUIThreadSaveAsync(() =>
                            {
                                try
                                {
                                    OnPrinterStateChanged(state.Printer);
                                }
                                catch (Exception exc)
                                {
                                    LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                                    EventManager.Instance.LogError(exc);
                                }
                            });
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
        public ICommand RefreshMessagesCommand => new RelayCommand(async (p) => await FetchPrinterStateAction());
        async Task RefreshMessagesAction()
        {
            try
            {
                if (Server.IsReady)
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsRefreshing = true);
                    await Server.CheckOnlineAsync();
                    if (Server.IsOnline)
                    {
                        ObservableCollection<RepetierMessage> repetierMessages = await Server.GetMessagesAsync(Printer);
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            try
                            {
                                OnMessagesChanged(repetierMessages);
                            }
                            catch (Exception exc)
                            {
                                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                                EventManager.Instance.LogError(exc);
                            }
                        });
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsRefreshing = false);
        }
        public ICommand RefreshModelListCommand => new RelayCommand(async (p) => await Task.Run(async () => await RefreshModelListAction()));
        async Task RefreshModelListAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    IsBusyCounter++;
                    IsLoadingFiles = true;
                });
                if (Server.IsReady)
                {
                    await Server.CheckOnlineAsync();
                    if (Server.IsOnline)
                    {
                        ObservableCollection<RepetierModel> files = await Server.GetModelsAsync(Printer);
                        ObservableCollection<string> modelGroups = await Server.GetModelGroupsAsync();
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            Files = files;
                            ModelGroups = modelGroups;
                            CreateModelViewInfos();
                        });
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
            await DispatchManager.UpdateUIThreadSaveAsync(() =>
            {
                IsLoadingFiles = false;
                IsBusyCounter--;
            });
        }
        #endregion

        #region Drag and Drop
        public ICommand OnDropFilesCommand => new RelayCommand(async (p) => await OnDropFilesAction(p));
        async Task OnDropFilesAction(object p)
        {
            try
            {
                DragEventArgs args = p as DragEventArgs;
                if (p is not null)
                {
                    if (args.Data.GetDataPresent(DataFormats.FileDrop))
                    {
                        string[] files = (string[])args.Data.GetData(DataFormats.FileDrop);
                        List<string> collection = files.Where(file => GlobalStaticConfiguration.Gcode_ValidFileTypes.Contains(Path.GetExtension(file).ToLower())).ToList();
                        if (files.Count() > 0)
                        {
                            foreach (string file in files)
                            {
                                try
                                {
                                    await OpenAndSendGcodeFileAction(collection);
                                }
                                catch (Exception exc)
                                {
                                    LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                                    EventManager.Instance.LogError(exc);
                                }
                            }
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

        #region Printer Control Commands
        public ICommand EmergencyStopPrintCommand => new RelayCommand(async (p) => await EmergencyStopPrintAction());
        async Task EmergencyStopPrintAction()
        {
            if (Server.IsReady)
            {
                _ = await Server.SendEmergencyStop();
            }
            else
            {
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRepetierServerProNotConfiguredHeadline,
                    Strings.DialogRepetierServerProNotConfiguredContent
                    );
            }

        }

        public ICommand SetSpeedCommand => new RelayCommand(async (p) => await SetSpeedAction());
        async Task SetSpeedAction()
        {
            if (Server.IsReady)
            {
                if (SpeedMultiplier == SetSpeedMultiplier)
                {
                    return;
                }

                bool result = await Server.SetSpeedMultiplierAsync(SetSpeedMultiplier);
                if (result)
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => SpeedMultiplier = SetSpeedMultiplier);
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

        public ICommand SetFlowCommand => new RelayCommand(async (p) => await SetFlowAction());
        async Task SetFlowAction()
        {
            if (Server.IsReady)
            {
                if (FlowMultiplier == SetFlowMultiplier)
                {
                    return;
                }

                bool result = await Server.SetFlowMultiplierAsync(SetFlowMultiplier);
                if (result)
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => FlowMultiplier = SetFlowMultiplier);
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

        public ICommand SetExtruderTempCommand => new RelayCommand(async (p) => await SetExtruderTempAction(p));
        async Task SetExtruderTempAction(object parameter)
        {
            if (Server.IsReady)
            {
                string extruder = parameter as string;
                _ = int.TryParse(extruder, out int extruderNumber);
                if (extruderNumber >= 0)
                {
                    if (extruderNumber == 0)
                    {
                        if (SetExtruderTemp == SelectedExtruder.TempSet)
                        {
                            return;
                        }
                        _ = await Server.SetExtruderTemperatureAsync(extruderNumber, Convert.ToInt32(SetExtruderTemp));
                    }
                    else if (extruderNumber == 1)
                    {
                        if (SetExtruderTemp2 == SelectedExtruder.TempSet)
                        {
                            return;
                        }
                        _ = await Server.SetExtruderTemperatureAsync(extruderNumber, Convert.ToInt32(SetExtruderTemp2));
                    }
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

        public ICommand SetHeatbedTempCommand => new RelayCommand(async (p) => await SetHeatbedTempAction());
        async Task SetHeatbedTempAction()
        {
            if (Server.IsReady)
            {
                int heatbedBedNumber = 0;
                if (heatbedBedNumber >= 0)
                {
                    if (SetHeatbedTemp == SelectedHeatedBed.TempSet)
                    {
                        return;
                    }

                    bool res = await Server.SetBedTemperatureAsync(heatbedBedNumber, Convert.ToInt32(SetHeatbedTemp));
                    if (res)
                    {
                        await DispatchManager.UpdateUIThreadSaveAsync(() => HeatbedTemp = SetHeatbedTemp);
                    }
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

        public ICommand SetHeatedChamberTempCommand => new RelayCommand(async (p) => await SetHeatedChamberTempAction());
        async Task SetHeatedChamberTempAction()
        {
            if (Server.IsReady)
            {
                int heatbedChamberNumber = 0;
                if (heatbedChamberNumber >= 0)
                {
                    if (SetHeatedChamberTemp == SelectedHeatedChamber.TempSet)
                    {
                        return;
                    }

                    bool res = await Server.SetChamberTemperatureAsync(heatbedChamberNumber, Convert.ToInt32(SetHeatedChamberTemp));
                    if (res)
                    {
                        await DispatchManager.UpdateUIThreadSaveAsync(() => HeatedChamberTemp = SetHeatedChamberTemp);
                    }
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

        public ICommand SetFanCommand => new RelayCommand(async (p) => await SetFanAction());
        async Task SetFanAction()
        {
            if (Server.IsReady)
            {
                //int newValue = Convert.ToInt32(SetFanSpeed);
                int fanNumber = 0;
                if (fanNumber >= 0)
                {
                    if (SelectedFan.Speed == SetFanSpeed)
                    {
                        return;
                    }

                    bool result = await Server.SetFanSpeedAsync(fanNumber, SetFanSpeed, true);
                    if (result)
                    {
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            FanSpeed = SetFanSpeed;
                            IsFanRunning = FanSpeed > 0;
                        });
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
        }
        #endregion

        #region Template Commands
        public ICommand DeleteModelFromTemplateCommand => new RelayCommand(async (p) => await DeleteModelFromTemplateAction(p));
        async Task DeleteModelFromTemplateAction(object obj)
        {
            if (obj is not RepetierModel model)
            {
                return;
            }
            MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogRepetierDeleteModelsHeadline,
                        Strings.DialogRepetierDeleteModelsContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
            if (result == MessageDialogResult.Affirmative)
            {
                _ = await Server.DeleteModelFromServerAsync(model);
                await RefreshModelListAction();
            }
        }

        public ICommand PrintModelFromTemplateCommand => new RelayCommand(async (p) => await PrintModelFromTemplateAction(p));
        async Task PrintModelFromTemplateAction(object obj)
        {
            if (obj is not RepetierModel model)
            {
                return;
            }
            MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogRepetierPrintModelHeadline,
                        string.Format(Strings.DialogRepetierPrintModelFormatedContent, model.Name),
                        MessageDialogStyle.AffirmativeAndNegative
                        );
            if (result == MessageDialogResult.Affirmative)
            {
                _ = await Server.CopyModelToPrintQueueAsync(model);
            }
        }

        public ICommand PrintModelCommand => new RelayCommand(async (p) => await PrintModelAction());
        async Task PrintModelAction()
        {
            RepetierModel model = SelectedModelView.Model;
            if (model == null)
            {
                return;
            }

            MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogRepetierPrintModelHeadline,
                        string.Format(Strings.DialogRepetierPrintModelFormatedContent, model.Name),
                        MessageDialogStyle.AffirmativeAndNegative
                        );
            if (result == MessageDialogResult.Affirmative)
            {
                _ = await Server.CopyModelToPrintQueueAsync(model);
            }
        }

        public ICommand OpenMessageFromTemplateCommand => new RelayCommand(async (p) => await OpenMessageFromTemplateAction(p));
        async Task OpenMessageFromTemplateAction(object obj)
        {
            try
            {
                if (obj is not RepetierMessage message)
                {
                    return;
                }

                CustomDialog _dialog = new() { Title = Strings.Message };
                RepetierMessageDialogViewModel newRepetierServerMessageDialogViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    bool deleted = await Server.RemoveMessageAsync(message);
                    if (deleted)
                    {
                        await RefreshMessagesAction();
                    }
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                message
                );
                _dialog.Content = new RepetierServerMessageDialogView()
                {
                    DataContext = newRepetierServerMessageDialogViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand DeleteMessageFromTemplateCommand => new RelayCommand(async (p) => await DeleteMessageFromTemplateAction(p));
        async Task DeleteMessageFromTemplateAction(object obj)
        {
            if (obj is not RepetierMessage message)
            {
                return;
            }

            MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogRepetierDeleteMessageHeadline,
                        Strings.DialogRepetierDeleteMessageContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
            if (result == MessageDialogResult.Affirmative)
            {
                bool deleted = await Server.RemoveMessageAsync(message);
                //Refresh models list
                if (deleted)
                {
                    await RefreshMessagesAction();
                }
            }
        }

        #endregion

        public ICommand OpenWebCamCommand => new RelayCommand(async (p) => await OpenWebCamAction());
        async Task OpenWebCamAction()
        {
            try
            {
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogDownloadWebCamVersionHeadline,
                    Strings.DialogDownloadWebCamVersionContent,
                    MessageDialogStyle.AffirmativeAndNegative,
                    new MetroDialogSettings()
                    {
                        AffirmativeButtonText = Strings.Download,
                        NegativeButtonText = Strings.Cancel
                    }
                    );
                if (res == MessageDialogResult.Affirmative)
                {
                    ConfirmExternalUriHelper.OpenExternalUri(GlobalStaticConfiguration.downloadWebCamVersionUri);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand ConnectCommand => new RelayCommand(async (p) => await ConnectAction());
        async Task ConnectAction()
        {
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
            try
            {
                if (Server.IsReady)
                {
                    await Server.CheckOnlineAsync();
                    if (Server.IsOnline)
                    {
                        await Server.SetPrinterActiveAsync(Printer);
                        if (_dispatcherTimer.IsEnabled)
                        {
                            return;
                        }
                        _dispatcherTimer.Start();
                        //OnViewVisible();
                        await RefreshDashboardAction();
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

        public ICommand OpenRepetierServerProCommand => new RelayCommand(async (p) => await OpenRepetierServerProAction());
        async Task OpenRepetierServerProAction()
        {
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
            try
            {
                if (Server.IsReady)
                {
                    try
                    {
                        ConfirmExternalUriHelper.OpenExternalUri(Server.FullWebAddress);
                    }
                    catch (Exception)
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

        public ICommand DeleteSelectedModelsCommand => new RelayCommand(async (p) => await DeleteSelectedModelsAction());
        async Task DeleteSelectedModelsAction()
        {
            try
            {
                MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogRepetierDeleteModelsHeadline,
                            Strings.DialogRepetierDeleteModelsContent,
                            MessageDialogStyle.AffirmativeAndNegative
                            );
                if (result == MessageDialogResult.Affirmative)
                {
                    foreach (RepetierModelViewInfo ModelViewInfos in SelectedModelsView)
                    {

                        RepetierModel model = ModelViewInfos.Model;
                        _ = await Server.DeleteModelFromServerAsync(model);
                    }
                    await RefreshModelListAction();
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        public ICommand RefreshPrinterListCommand => new RelayCommand(async (p) => await RefreshPrinterListAction());
        async Task RefreshPrinterListAction()
        {
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
            try
            {
                if (Server.IsReady)
                {
                    if (Server.IsOnline)
                    {
                        ObservableCollection<RepetierPrinter> printers = await Server.GetPrintersAsync();
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            Printers = printers;
                            CreatePrinterViewInfos();
                        });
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

        public ICommand OpenAndSendGcodeFileCommand => new RelayCommand(async (p) => await OpenAndSendGcodeFileAction(p));
        async Task OpenAndSendGcodeFileAction(object parameter)
        {
            try
            {
                ObservableCollection<_File> gcodes = new();
                if (parameter is List<string> files && files.Count() > 0)
                {
                    gcodes = new ObservableCollection<_File>(files.Select(f => new _File()
                    {
                        FileName = Path.GetFileName(f),
                        FilePath = f,
                    }).ToList());
                }

                CustomDialog _dialog = new() { Title = Strings.UploadFiles };
                RepetierUploadModelDialogViewModel newRepetierServerUploadModelDialogViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await RefreshModelListAction();

                }, async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await RefreshModelListAction();
                },
                _dialogCoordinator,
                Printer,
                gcodes.Count > 0 ? gcodes : null
                );
                _dialog.Content = new RepetierServerUploadModelDialogView()
                {
                    DataContext = newRepetierServerUploadModelDialogViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand SelectedPrinterChangedCommand => new RelayCommand(async (p) => await SelectedPrinterChangedAction(p));
        async Task SelectedPrinterChangedAction(object p)
        {
            try
            {
                if (p is RepetierPrinterViewInfo printer)
                {
                    _dispatcherTimer.Stop();
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_LastPrinterSlug, printer.Printer.Slug);
                    await OnViewVisibleAsync();
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #region External Commands
        public ICommand RestartRepetierServerProCommand => new RelayCommand(async (p) => await RestartRepetierServerProAction());
        async Task RestartRepetierServerProAction()
        {
            try
            {
                MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogRepetierServerRestartHeadline,
                            Strings.DialogRepetierServerRestartContent,
                            MessageDialogStyle.AffirmativeAndNegative
                            );
                if (result == MessageDialogResult.Affirmative)
                {
                    ExternalCommand restart = ExternalCommands.FirstOrDefault(command => command.Name == "Reboot Server");
                    if (restart is not null)
                    {
                        _ = await Server.RunExternalCommandAsync(restart);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        public ICommand ShutdownRepetierServerProCommand => new RelayCommand(async (p) => await ShutdownRepetierServerProAction());
        async Task ShutdownRepetierServerProAction()
        {
            try
            {
                MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogRepetierServerShutdownHeadline,
                            Strings.DialogRepetierServerShutdownContent,
                            MessageDialogStyle.AffirmativeAndNegative
                            );
                if (result == MessageDialogResult.Affirmative)
                {
                    ExternalCommand shutdown = ExternalCommands.FirstOrDefault(command => command.Name == "Shutdown Server");
                    if (shutdown is not null)
                    {
                        _ = await Server.RunExternalCommandAsync(shutdown);
                        await Server.CheckOnlineAsync();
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

        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        async void DispatcherTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                Task[] tasks = new Task[]
                {
                    OnRefreshPrinterState(),
                    OnRefreshCurrentJobInfo(),
                };
                await Task.WhenAll(tasks);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #endregion

        #region Methods
        void SetSelectedExtruder(int extruder)
        {
            try
            {
                if (Extruders.Count > 0 && extruder < Extruders.Count)
                {
                    SelectedExtruder = Extruders[extruder];
                    switch (extruder)
                    {
                        case 0:
                            if (SetExtruderTemp != SelectedExtruder.TempSet)
                                SetExtruderTemp = SelectedExtruder.TempSet;
                            break;
                        case 1:
                            if (SetExtruderTemp2 != SelectedExtruder.TempSet)
                                SetExtruderTemp2 = SelectedExtruder.TempSet;
                            break;
                        default:
                            break;
                    }
                }
                else if (Extruders.Count == 0)
                    SelectedExtruder = new RepetierPrinterHeaterComponent() { TempRead = 0, TempSet = 0 };
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        void SetSelectedHeatedBed(int bed)
        {
            try
            {
                if (HeatedBeds.Count > 0 && bed < HeatedBeds.Count)
                {
                    SelectedHeatedBed = HeatedBeds[bed];
                    switch (bed)
                    {
                        case 0:
                            if (SetHeatbedTemp != SelectedHeatedBed.TempSet)
                                SetHeatbedTemp = SelectedHeatedBed.TempSet;
                            break;
                        default:
                            break;
                    }
                }
                else if (HeatedBeds.Count == 0)
                    SelectedHeatedBed = new RepetierPrinterHeaterComponent() { TempRead = 0, TempSet = 0 };
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        void SetSelectedHeatedChamber(int chamber)
        {
            try
            {
                if (HeatedChambers.Count > 0 && chamber < HeatedChambers.Count)
                {
                    SelectedHeatedChamber = HeatedChambers[chamber];
                    switch (chamber)
                    {
                        case 0:
                            if (SetHeatedChamberTemp != SelectedHeatedChamber.TempSet)
                                SetHeatedChamberTemp = SelectedHeatedChamber.TempSet;
                            break;
                        default:
                            break;
                    }
                }
                else if (HeatedChambers.Count == 0)
                    SelectedHeatedChamber = new RepetierPrinterHeaterComponent() { TempRead = 0, TempSet = 0 };
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        void SetSelectedFan(int fan)
        {
            try
            {
                if (Fans.Count > 0 && fan < Fans.Count)
                {
                    SelectedFan = Fans[fan];
                    switch (fan)
                    {
                        case 0:
                            if (SetFanSpeed != SelectedFan.Speed)
                                SetFanSpeed = SelectedFan.Speed;
                            break;
                        default:
                            break;
                    }
                }
                else if (Fans.Count == 0)
                    SelectedFan = new RepetierPrinterFan() { Voltage = 0 };
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public void OnClose()
        {
            _dispatcherTimer?.Stop();
        }
        #endregion

        #region LifeCycle

        /*
        public async Task OnViewVisibleAsync()
        {
            try
            {
                if (Server.CheckIfConfigurationHasChanged(RepetierServerPro.Instance))
                    Server = RepetierServerPro.Instance;


                OnPropertyChanged(nameof(IsLicenseValid));
                await ConnectAction();

                if (ShowNote)
                {
                    MessageDialogResult note = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogRemoteControlPrintersHeadline,
                        string.Format(Strings.DialogRemoteControlPrintersFormatContent, Strings.RepetierServerPro),
                        MessageDialogStyle.AffirmativeAndNegative, new MetroDialogSettings()
                        {
                            AffirmativeButtonText = Strings.Understood,
                            NegativeButtonText = Strings.UnderstoodAndDontShowAgain
                        }
                        );
                    if (note == MessageDialogResult.Negative)
                        ShowNote = false;
                }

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
                //await InitServer();
                await ConnectAction();
                await DispatchManager.UpdateUIThreadSaveAsync(async () =>
                {
                    OnPropertyChanged(nameof(IsLicenseValid));
                    if (ShowNote)
                    {
                        MessageDialogResult note = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogRemoteControlPrintersHeadline,
                        string.Format(Strings.DialogRemoteControlPrintersFormatContent, Strings.RepetierServerPro),
                        MessageDialogStyle.AffirmativeAndNegative, new MetroDialogSettings()
                        {
                            AffirmativeButtonText = Strings.Understood,
                            NegativeButtonText = Strings.UnderstoodAndDontShowAgain
                        }
                        );
                        if (note == MessageDialogResult.Negative)
                        {
                            ShowNote = false;
                        }
                    }
                });
            });
        }

        public void OnViewHide()
        {
            _dispatcherTimer?.Stop();
        }
        #endregion
    }
}
