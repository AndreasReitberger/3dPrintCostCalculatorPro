using AndreasReitberger.API.Repetier;
using AndreasReitberger.API.Repetier.Models;
using CommunityToolkit.Mvvm.Input;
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
        readonly DispatcherTimer _dispatcherTimer = new();
        #endregion

        #region Properties

        #region ModulState
        [ObservableProperty]
        public partial bool IsFirstStart { get; set; } = true;

        partial void OnIsFirstStartChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_FirstStart, value);
            }
        }
        [ObservableProperty]
        public partial bool PrinterIsOnline { get; set; } = true;

        [ObservableProperty]
        public partial bool ShowNote { get; set; } = true;

        partial void OnShowNoteChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ShowNote, value);
            }
        }
        [ObservableProperty]
        public partial double Progress { get; set; } = 0;

        [ObservableProperty]
        public partial double RemainingPrintTime { get; set; } = 0;

        [ObservableProperty]
        public partial EventSession? SessionId { get; set; }

        #endregion

        #region Expander

        [ObservableProperty]
        public partial bool ExpandProfileView { get; set; }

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
        public partial GridLength ProfileWidth { get; set; }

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
        public partial RepetierClient? Server { get; set; }

        [ObservableProperty]
        public partial bool IsOnline { get; set; } = true;

        #endregion

        #region PrintServerSettings
        [ObservableProperty]
        public partial RepetierPrinterState? PrintersState { get; set; }

        [ObservableProperty]
        public partial RepetierPrinterConfig? ServerSettings { get; set; }

        [ObservableProperty]
        public partial bool HasWebCams { get; set; } = false;

        [ObservableProperty]
        public partial ObservableCollection<RepetierPrinterConfigWebcam> WebCams { get; set; } = [];

        [ObservableProperty]
        public partial RepetierPrinterConfigWebcam? SelectedWebCam { get; set; }

        [ObservableProperty]
        public partial byte[] Thumb { get; set; } = [];

        #region PrinterSetup

        [ObservableProperty]
        public partial int CurrentExtruder { get; set; } = 0;

        partial void OnCurrentExtruderChanged(int value) => SetSelectedExtruder(value);

        [ObservableProperty]
        public partial RepetierPrinterHeaterComponent? SelectedExtruder { get; set; }

        [ObservableProperty]
        public partial ObservableCollection<RepetierPrinterHeaterComponent> Extruders { get; set; } = [];

        [ObservableProperty]
        public partial int CurrentHeatedBed { get; set; } = 0;

        partial void OnCurrentHeatedBedChanged(int value) => SetSelectedHeatedBed(value);

        [ObservableProperty]
        public partial RepetierPrinterHeaterComponent? SelectedHeatedBed { get; set; }

        [ObservableProperty]
        public partial ObservableCollection<RepetierPrinterHeaterComponent> HeatedBeds { get; set; } = [];

        [ObservableProperty]
        public partial int CurrentHeatedChamber { get; set; } = 0;

        partial void OnCurrentHeatedChamberChanged(int value) => SetSelectedHeatedChamber(value);

        [ObservableProperty]
        public partial RepetierPrinterHeaterComponent? SelectedHeatedChamber { get; set; }

        [ObservableProperty]
        public partial ObservableCollection<RepetierPrinterHeaterComponent> HeatedChambers { get; set; } = [];

        [ObservableProperty]
        public partial int CurrentFan { get; set; } = 0;

        partial void OnCurrentFanChanged(int value) => SetSelectedFan(value);

        [ObservableProperty]
        public partial RepetierPrinterFan? SelectedFan { get; set; }

        [ObservableProperty]
        public partial ObservableCollection<RepetierPrinterFan> Fans { get; set; } = [];

        #endregion

        #region Directions

        [ObservableProperty]
        public partial bool HasXHome { get; set; } = false;

        [ObservableProperty]
        public partial bool HasYHome { get; set; } = false;

        [ObservableProperty]
        public partial bool HasZHome { get; set; } = false;

        [ObservableProperty]
        public partial long X { get; set; } = 0;

        [ObservableProperty]
        public partial long Y { get; set; } = 0;

        [ObservableProperty]
        public partial long Z { get; set; } = 0;

        #endregion

        #region States
        [ObservableProperty]
        public partial bool PowerOn { get; set; } = false;

        [ObservableProperty]
        public partial bool Rec { get; set; } = false;

        [ObservableProperty]
        public partial bool Volumetric { get; set; } = false;

        [ObservableProperty]
        public partial bool SdCardMounted { get; set; } = false;

        #endregion

        #region CurrentStateObjects

        [ObservableProperty]
        public partial bool IsPrinting { get; set; } = false;

        [ObservableProperty]
        public partial bool IsPaused { get; set; } = false;

        [ObservableProperty]
        public partial RepetierCurrentPrintInfo CurrentJobInfo { get; set; } = new() { Active = false, Jobid = 0 };

        [ObservableProperty]
        public partial RepetierPrinterState? CurrentPrinterState { get; set; }

        [ObservableProperty]
        public partial int FanSpeed { get; set; } = 0;

        #endregion

        #region Printer Control

        [ObservableProperty]
        public partial int SelectedStepSize { get; set; } = 1;

        [ObservableProperty]
        public partial ObservableCollection<string> Steps { get; set; } =
        [
            "0.1",
            "1",
            "10",
            "100",
        ];

        [ObservableProperty]
        public partial double DistanceMovement { get; set; } = 10;

        [ObservableProperty]
        public partial bool HasDoubleExtruder { get; set; } = false;

        [ObservableProperty]
        public partial bool HasHeatedChamber { get; set; } = false;

        [ObservableProperty]
        public partial bool HasHeatedBed { get; set; } = false;

        [ObservableProperty]
        public partial long SetExtruderTemp { get; set; } = 0;

        [ObservableProperty]
        public partial long SetExtruderTemp2 { get; set; } = 0;

        [ObservableProperty]
        public partial long HeatbedTemp { get; set; } = 0;

        [ObservableProperty]
        public partial long SetHeatbedTemp { get; set; } = 0;

        [ObservableProperty]
        public partial long HeatedChamberTemp { get; set; } = 0;

        [ObservableProperty]
        public partial long SetHeatedChamberTemp { get; set; } = 0;

        [ObservableProperty]
        public partial bool IsFanRunning { get; set; } = false;

        [ObservableProperty]
        public partial int SetFanSpeed { get; set; } = 0;

        partial void OnSetFanSpeedChanged(int value)
        {
            if (SetFanCommand.CanExecute(null))
                SetFanCommand.Execute(null);
        }

        [ObservableProperty]
        public partial long SpeedMultiplier { get; set; } = 100;

        [ObservableProperty]
        public partial int SetSpeedMultiplier { get; set; } = 100;

        [ObservableProperty]
        public partial long FlowMultiplier { get; set; } = 100;

        [ObservableProperty]
        public partial int SetFlowMultiplier { get; set; } = 100;

        #endregion

        #region Files

        [ObservableProperty]
        public partial bool IsLoadingFiles { get; set; } = false;

        [ObservableProperty]
        public new partial ObservableCollection<RepetierModel> Files { get; set; } = [];

        [ObservableProperty]
        public partial ObservableCollection<string> ModelGroups { get; set; } = [];

        #endregion

        #region Folders
        [ObservableProperty]
        public partial bool CurrentPathIsEmpty { get; set; } = false;

        [ObservableProperty]
        public partial string CurrentPath { get; set; } = string.Empty;

        #endregion

        #region Messages
        [ObservableProperty]
        public partial RepetierMessage? SelectedMessage { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasMessages))]
        public partial ObservableCollection<RepetierMessage> RepetierMessages { get; set; } = [];

        public bool HasMessages => RepetierMessages?.Count > 0;

        #endregion

        #region External Commands

        [ObservableProperty]
        public partial ObservableCollection<ExternalCommand> ExternalCommands { get; set; } = [];
        #endregion

        #region Misc
        [ObservableProperty]
        public partial long NumberOfExtruders { get; set; } = 0;

        [ObservableProperty]
        public partial long ActiveExtruder { get; set; } = 0;

        [ObservableProperty]
        public partial long Layer { get; set; } = 0;

        [ObservableProperty]
        public partial long Lights { get; set; } = 0;

        [ObservableProperty]
        public partial long DebugLevel { get; set; } = 0;

        #endregion

        #endregion

        #region Ui
        [ObservableProperty]
        public partial string Printer { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool ShowCurrentPrintInfos { get; set; } = true;

        partial void OnShowCurrentPrintInfosChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ShowCurrentPrintInfos, value);
            }
        }

        [ObservableProperty]
        public partial bool ShowCurrentConnectionInfos { get; set; } = true;

        partial void OnShowCurrentConnectionInfosChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ShowCurrentConnectionInfos, value);
            }
        }

        [ObservableProperty]
        public partial bool ShowWebCam { get; set; } = true;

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
        public partial bool IsPrinterOnline { get; set; } = true;

        [ObservableProperty]
        public new partial ObservableCollection<RepetierPrinter> Printers { get; set; } = [];

        [ObservableProperty]
        public partial RepetierPrinterViewInfo? PrinterView { get; set; }

        [ObservableProperty]
        public partial ICollectionView? PrinterViews { get; set; }

        [ObservableProperty]
        public partial RepetierPrinterViewInfo? SelectedPrinterView { get; set; }

        [ObservableProperty]
        public partial IList SelectedPrintersView { get; set; } = new ArrayList();

        #endregion

        #region ModelViews 

        [ObservableProperty]
        public partial RepetierModelViewInfo? ModelView { get; set; }

        [ObservableProperty]
        public partial ICollectionView? ModelViews { get; set; }

        [ObservableProperty]
        public partial RepetierModelViewInfo? SelectedModelView { get; set; }

        [ObservableProperty]
        public partial IList SelectedModelsView { get; set; } = new ArrayList();

        #endregion

        #region Search

        [ObservableProperty]
        public partial string SearchModel { get; set; } = string.Empty;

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
        public partial string SearchPrinter { get; set; } = string.Empty;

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
        public RepetierControlPanelViewModel(IDialogCoordinator dialog, string printer, RepetierClient server) : base(dialog)
        {
            DialogCoordinator = dialog;
            Printer = printer;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            Server = server;

            _dispatcherTimer.Tick += DispatcherTimer_Tick;
            _dispatcherTimer.Interval = new TimeSpan(0, 0, 0, 2);

            RepetierMessages.CollectionChanged += Messages_CollectionChanged;

            Files.CollectionChanged += Models_CollectionChanged;
            CreateModelViewInfos();

            Printers.CollectionChanged += Printers_CollectionChanged;
            CreatePrinterViewInfos();

            RegisterMessages();
            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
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

        void Messages_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(RepetierMessages));
            OnPropertyChanged(nameof(HasMessages));
        }

        void Printers_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            CreatePrinterViewInfos();
        }

        void Models_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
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
                await RefreshDashboard();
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

        //public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettings());
        [RelayCommand]
        async Task LoadDatabaseSettings()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
                    [
                        ApplicationSettingsKey.RepetierServerPro_ShowNote,
                        ApplicationSettingsKey.RepetierServerPro_FirstStart,

                        ApplicationSettingsKey.RepetierServerPro_Panel_ExpandView,
                        ApplicationSettingsKey.RepetierServerPro_Panel_ProfileWidth,

                        ApplicationSettingsKey.RepetierServerPro_ShowCurrentConnectionInfos,
                        ApplicationSettingsKey.RepetierServerPro_ShowCurrentPrintInfos,
                        ApplicationSettingsKey.RepetierServerPro_ShowWebCam,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            // General
                            ShowNote = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_ShowNote);
                            IsFirstStart = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_FirstStart);

                            // View
                            ExpandProfileView = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_Panel_ExpandView);
                            _tempProfileWidth = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.RepetierServerPro_Panel_ProfileWidth);
                            ProfileWidth = ExpandProfileView ?
                                new GridLength(_tempProfileWidth) :
                                new GridLength(GlobalStaticConfiguration.GcodeMultiParser_WidthCollapsed);

                            // Server
                            ShowCurrentConnectionInfos = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_ShowCurrentConnectionInfos, true);
                            ShowCurrentPrintInfos = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_ShowCurrentPrintInfos, true);
                            ShowWebCam = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_ShowWebCam, false);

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
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }
        #endregion

        #region HostView
        //public ICommand RefreshDashboardCommand => new RelayCommand(async (p) => await Task.Run(async () => await RefreshDashboard()));
        [RelayCommand]
        async Task RefreshDashboard()
        {
            await DispatchManager.UpdateUIThreadSaveAsync(() =>
            {
                IsBusyCounter++;
                IsRefreshing = true;
            });
            try
            {
                Task[] tasks =
                [
                    FetchSettings(),
                    FetchCurrentPrintInfo(),
                    FetchPrinterState(),
                    RefreshMessages(),
                    RefreshModelList(),
                ];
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

        //public ICommand RefreshSettingsCommand => new RelayCommand(async (p) => await FetchSettings());
        [RelayCommand]
        async Task FetchSettings()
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

        //public ICommand FetchCurrentPrintInfoCommand => new RelayCommand(async (p) => await FetchCurrentPrintInfo());
        [RelayCommand]
        async Task FetchCurrentPrintInfo()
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

        //public ICommand FetchPrinterStateCommand => new RelayCommand(async (p) => await FetchPrinterState());
        [RelayCommand]
        async Task FetchPrinterState()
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

        //public ICommand RefreshMessagesCommand => new RelayCommand(async (p) => await FetchPrinterState());
        [RelayCommand]
        async Task RefreshMessages()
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

        //public ICommand RefreshModelListCommand => new RelayCommand(async (p) => await Task.Run(async () => await RefreshModelList()));
        async Task RefreshModelList()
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
                        _ = await DialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogRepetierServerProOfflineHeadline,
                            Strings.DialogRepetierServerProOfflineContent
                            );
                    }
                }
                else
                {
                    _ = await DialogCoordinator.ShowMessageAsync(this,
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
        //public ICommand OnDropFilesCommand => new RelayCommand(async (p) => await OnDropFilesAction(p));
        async Task OnDropFiles(object p)
        {
            try
            {
                DragEventArgs? args = p as DragEventArgs;
                if (p is not null)
                {
                    if (args.Data.GetDataPresent(DataFormats.FileDrop))
                    {
                        string[] files = (string[])args.Data.GetData(DataFormats.FileDrop);
                        List<string> collection = [.. files.Where(file => GlobalStaticConfiguration.Gcode_ValidFileTypes.Contains(Path.GetExtension(file).ToLower()))];
                        if (files.Length > 0)
                        {
                            foreach (string file in files)
                            {
                                try
                                {
                                    await OpenAndSendGcodeFile(collection);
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
        //public ICommand EmergencyStopPrintCommand => new RelayCommand(async (p) => await EmergencyStopPrint());
        async Task EmergencyStopPrint()
        {
            if (Server.IsReady)
            {
                _ = await Server.SendEmergencyStop();
            }
            else
            {
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRepetierServerProNotConfiguredHeadline,
                    Strings.DialogRepetierServerProNotConfiguredContent
                    );
            }

        }

        //public ICommand SetSpeedCommand => new RelayCommand(async (p) => await SetSpeed());
        [RelayCommand]
        async Task SetSpeed()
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
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRepetierServerProNotConfiguredHeadline,
                    Strings.DialogRepetierServerProNotConfiguredContent
                    );
            }
        }

        //public ICommand SetFlowCommand => new RelayCommand(async (p) => await SetFlow());
        [RelayCommand]
        async Task SetFlow()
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
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRepetierServerProNotConfiguredHeadline,
                    Strings.DialogRepetierServerProNotConfiguredContent
                    );
            }

        }

        //public ICommand SetExtruderTempCommand => new RelayCommand(async (p) => await SetExtruderTempAction(p));
        [RelayCommand]
        async Task SetExtruderTemperature(object parameter)
        {
            if (Server.IsReady)
            {
                string? extruder = parameter as string;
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
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRepetierServerProNotConfiguredHeadline,
                    Strings.DialogRepetierServerProNotConfiguredContent
                    );
            }

        }

        //public ICommand SetHeatbedTempCommand => new RelayCommand(async (p) => await SetHeatbedTemperature());
        [RelayCommand]
        async Task SetHeatbedTemperature()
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
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRepetierServerProNotConfiguredHeadline,
                    Strings.DialogRepetierServerProNotConfiguredContent
                    );
            }

        }

        //public ICommand SetHeatedChamberTempCommand => new RelayCommand(async (p) => await SetHeatedChamberTemperature());
        [RelayCommand]
        async Task SetHeatedChamberTemperature()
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
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRepetierServerProNotConfiguredHeadline,
                    Strings.DialogRepetierServerProNotConfiguredContent
                    );
            }

        }

        //public ICommand SetFanCommand => new RelayCommand(async (p) => await SetFan());
        [RelayCommand]
        async Task SetFan()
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
                    _ = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogRepetierServerProNotConfiguredHeadline,
                        Strings.DialogRepetierServerProNotConfiguredContent
                        );
                }

            }
        }
        #endregion

        #region Template Commands
        //public ICommand DeleteModelFromTemplateCommand => new RelayCommand(async (p) => await DeleteModelFromTemplateAction(p));
        [RelayCommand]
        async Task DeleteModelFromTemplate(object obj)
        {
            if (obj is not RepetierModel model)
            {
                return;
            }
            MessageDialogResult result = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogRepetierDeleteModelsHeadline,
                        Strings.DialogRepetierDeleteModelsContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
            if (result == MessageDialogResult.Affirmative)
            {
                _ = await Server.DeleteModelFromServerAsync(model);
                await RefreshModelList();
            }
        }

        //public ICommand PrintModelFromTemplateCommand => new RelayCommand(async (p) => await PrintModelFromTemplateAction(p));
        [RelayCommand]
        async Task PrintModelFromTemplate(object obj)
        {
            if (obj is not RepetierModel model)
            {
                return;
            }
            MessageDialogResult result = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogRepetierPrintModelHeadline,
                        string.Format(Strings.DialogRepetierPrintModelFormatedContent, model.Name),
                        MessageDialogStyle.AffirmativeAndNegative
                        );
            if (result == MessageDialogResult.Affirmative)
            {
                _ = await Server.CopyModelToPrintQueueAsync(model);
            }
        }

        //public ICommand PrintModelCommand => new RelayCommand(async (p) => await PrintModel());
        [RelayCommand]
        async Task PrintModel()
        {
            RepetierModel? model = SelectedModelView?.Model;
            if (model == null)
            {
                return;
            }
            MessageDialogResult result = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogRepetierPrintModelHeadline,
                        string.Format(Strings.DialogRepetierPrintModelFormatedContent, model.Name),
                        MessageDialogStyle.AffirmativeAndNegative
                        );
            if (result == MessageDialogResult.Affirmative)
            {
                _ = await Server.CopyModelToPrintQueueAsync(model);
            }
        }

        //public ICommand OpenMessageFromTemplateCommand => new RelayCommand(async (p) => await OpenMessageFromTemplateAction(p));
        [RelayCommand]
        async Task OpenMessageFromTemplate(object obj)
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
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    bool deleted = await Server.RemoveMessageAsync(message);
                    if (deleted)
                    {
                        await RefreshMessages();
                    }
                }, instance =>
                {
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                message
                );
                _dialog.Content = new RepetierServerMessageDialogView()
                {
                    DataContext = newRepetierServerMessageDialogViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DeleteMessageFromTemplateCommand => new RelayCommand(async (p) => await DeleteMessageFromTemplateAction(p));
        [RelayCommand]
        async Task DeleteMessageFromTemplate(object obj)
        {
            if (obj is not RepetierMessage message)
            {
                return;
            }

            MessageDialogResult result = await DialogCoordinator.ShowMessageAsync(this,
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
                    await RefreshMessages();
                }
            }
        }

        #endregion

        //public ICommand OpenWebCamCommand => new RelayCommand(async (p) => await OpenWebCam());
        [RelayCommand]
        async Task OpenWebCam()
        {
            try
            {
                MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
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

        //public ICommand ConnectCommand => new RelayCommand(async (p) => await Connect());
        [RelayCommand]
        async Task Connect()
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
                        await RefreshDashboard();
                    }
                    else
                    {
                        _ = await DialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogRepetierServerProOfflineHeadline,
                            Strings.DialogRepetierServerProOfflineContent
                            );
                    }
                }
                else
                {
                    _ = await DialogCoordinator.ShowMessageAsync(this,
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

        //public ICommand OpenRepetierServerProCommand => new RelayCommand(async (p) => await OpenRepetierServerPro());
        [RelayCommand]
        async Task OpenRepetierServerPro()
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
                        _ = await DialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogRepetierServerProOfflineHeadline,
                            Strings.DialogRepetierServerProOfflineContent
                            );
                    }
                }
                else
                {
                    _ = await DialogCoordinator.ShowMessageAsync(this,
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

        //public ICommand DeleteSelectedModelsCommand => new RelayCommand(async (p) => await DeleteSelectedModels());
        [RelayCommand]
        async Task DeleteSelectedModels()
        {
            try
            {
                MessageDialogResult result = await DialogCoordinator.ShowMessageAsync(this,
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
                    await RefreshModelList();
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand RefreshPrinterListCommand => new RelayCommand(async (p) => await RefreshPrinterList());
        [RelayCommand]
        async Task RefreshPrinterList()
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
                        _ = await DialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogRepetierServerProOfflineHeadline,
                            Strings.DialogRepetierServerProOfflineContent
                            );
                    }
                }
                else
                {
                    _ = await DialogCoordinator.ShowMessageAsync(this,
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

        //public ICommand OpenAndSendGcodeFileCommand => new RelayCommand(async (p) => await OpenAndSendGcodeFileAction(p));
        [RelayCommand]
        async Task OpenAndSendGcodeFile(object parameter)
        {
            try
            {
                ObservableCollection<_File> gcodes = [];
                if (parameter is List<string> files && files.Count > 0)
                {
                    gcodes = new ObservableCollection<_File>([.. files.Select(f => new _File()
                    {
                        FileName = Path.GetFileName(f),
                        FilePath = f,
                    })]);
                }

                CustomDialog _dialog = new() { Title = Strings.UploadFiles };
                RepetierUploadModelDialogViewModel newRepetierServerUploadModelDialogViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await RefreshModelList();

                }, async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await RefreshModelList();
                },
                DialogCoordinator,
                Printer,
                gcodes.Count > 0 ? gcodes : null
                );
                _dialog.Content = new RepetierServerUploadModelDialogView()
                {
                    DataContext = newRepetierServerUploadModelDialogViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand SelectedPrinterChangedCommand => new RelayCommand(async (p) => await SelectedPrinterChangedAction(p));
        [RelayCommand]
        async Task SelectedPrinterChanged(object p)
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
        //public ICommand RestartRepetierServerProCommand => new RelayCommand(async (p) => await RestartRepetierServerPro());
        [RelayCommand]
        async Task RestartRepetierServerPro()
        {
            try
            {
                MessageDialogResult result = await DialogCoordinator.ShowMessageAsync(this,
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

        //public ICommand ShutdownRepetierServerProCommand => new RelayCommand(async (p) => await ShutdownRepetierServerPro());
        [RelayCommand]
        async Task ShutdownRepetierServerPro()
        {
            try
            {
                MessageDialogResult result = await DialogCoordinator.ShowMessageAsync(this,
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
        async void DispatcherTimer_Tick(object? sender, EventArgs e)
        {
            try
            {
                Task[] tasks =
                [
                    OnRefreshPrinterState(),
                    OnRefreshCurrentJobInfo(),
                ];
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
                    MessageDialogResult note = await DialogCoordinator.ShowMessageAsync(this,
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
                await LoadDatabaseSettings();
                //await InitServer();
                await Connect();
                await DispatchManager.UpdateUIThreadSaveAsync(async () =>
                {
                    OnPropertyChanged(nameof(IsLicenseValid));
                    if (ShowNote)
                    {
                        MessageDialogResult note = await DialogCoordinator.ShowMessageAsync(this,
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
