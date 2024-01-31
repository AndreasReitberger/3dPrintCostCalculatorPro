using AndreasReitberger.API.OctoPrint;
using AndreasReitberger.API.OctoPrint.Enum;
using AndreasReitberger.API.OctoPrint.Models;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Applications;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.Views;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels
{
    public class OctoPrintControlPanelViewModel : ViewModelBase
    {
        #region Variables
        IDialogCoordinator _dialogCoordinator;
        readonly DispatcherTimer _dispatcherTimer = new();
        #endregion

        #region Properties

        #region ModulState

        bool _isDownloading = false;
        public bool IsDownloading
        {
            get => _isDownloading;
            set
            {
                if (_isDownloading == value)
                    return;
                _isDownloading = value;
                OnPropertyChanged();
            }
        }

        bool _EnableEnhancedControl = false;
        public bool EnableEnhancedControl
        {
            get => _EnableEnhancedControl;
            set
            {
                if (_EnableEnhancedControl == value)
                    return;
                _EnableEnhancedControl = value;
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
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_FirstStart, value);
                }
                _isFirstStart = value;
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
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_Panel_ExpandView, value);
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

                if (!IsLoading && Math.Abs(value.Value - GlobalStaticConfiguration.OctoPrint_Panel_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix) // Do not save the size when collapsed
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_Panel_ProfileWidth, value.Value);
                }
                _profileWidth = value;
                if (_canProfileWidthChange)
                    ResizeProfile(true);
                OnPropertyChanged();
            }
        }

        #endregion

        #region Printer
        OctoPrintPrinter _printerProfile;
        public OctoPrintPrinter PrinterProfile
        {
            get => _printerProfile;
            set
            {
                if (_printerProfile == value) return;
                _printerProfile = value;
                OnPropertyChanged();
            }
        }

        string _printer;
        public string Printer
        {
            get => _printer;
            set
            {
                if (_printer == value) return;
                _printer = value;
                OnPropertyChanged();
            }
        }

        bool _hasHeatedBed;
        public bool HasHeatedBed
        {
            get => _hasHeatedBed;
            set
            {
                if (_hasHeatedBed == value) return;
                _hasHeatedBed = value;
                OnPropertyChanged();
            }
        }

        bool _hasHeatedChamber;
        public bool HasHeatedChamber
        {
            get => _hasHeatedChamber;
            set
            {
                if (_hasHeatedChamber == value) return;
                _hasHeatedChamber = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Ui

        bool _ShowCurrentPrintInfos = true;
        public bool ShowCurrentPrintInfos
        {
            get => _ShowCurrentPrintInfos;
            set
            {
                if (_ShowCurrentPrintInfos == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_ShowCurrentPrintInfos, value);
                }
                _ShowCurrentPrintInfos = value;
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
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_ShowCurrentConnectionInfos, value);
                }
                _ShowCurrentConnectionInfos = value;
                OnPropertyChanged();
            }
        }

        bool _ShowWebCam = true;
        public bool ShowWebCam
        {
            get => _ShowWebCam;
            set
            {
                if (_ShowWebCam == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_ShowWebCam, value);
                }
                _ShowWebCam = value;
                OnPropertyChanged();
            }
        }

        bool _isLoadingFiles = false;
        public bool IsLoadingFiles
        {
            get => _isLoadingFiles;
            set
            {
                if (_isLoadingFiles == value)
                    return;
                _isLoadingFiles = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Server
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

        bool _isOnline = true;
        public bool IsOnline
        {
            get => _isOnline;
        }

        OctoPrintFileLocation _location;
        public OctoPrintFileLocation Location
        {
            get => _location;
            set
            {
                if (_location == value) return;
                _location = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<OctoPrintFileLocation> _locations = new();
        public ObservableCollection<OctoPrintFileLocation> Locations
        {
            get => _locations;
            set
            {
                if (_locations == value)
                {
                    return;
                }

                _locations = value;
                OnPropertyChanged();
            }
        }

        int _updateInterval = GlobalStaticConfiguration.OctoPrint_DefaultUpdateInterval;
        public int UpdateInterval
        {
            get => _updateInterval;
            set
            {
                if (_updateInterval == value)
                {
                    return;
                }

                _updateInterval = value;
                OnPropertyChanged();

            }
        }
        #endregion

        #region Control
        double _distanceMovement = 10;
        public double DistanceMovement
        {
            get => _distanceMovement;
            set
            {
                if (_distanceMovement != value)
                {
                    _distanceMovement = value;
                    OnPropertyChanged();
                }
            }
        }

        bool _hasDoubleExtruder = false;
        public bool HasDoubleExtruder
        {
            get => _hasDoubleExtruder;
            set
            {
                if (_hasDoubleExtruder != value)
                {
                    _hasDoubleExtruder = value;
                    OnPropertyChanged();
                }
            }
        }

        int _setExtruderTemp = 0;
        public int SetExtruderTemp
        {
            get => _setExtruderTemp;
            set
            {
                if (_setExtruderTemp != value)
                {
                    _setExtruderTemp = value;
                    OnPropertyChanged();
                }
            }
        }

        int _setExtruderTemp2 = 0;
        public int SetExtruderTemp2
        {
            get => _setExtruderTemp2;
            set
            {
                if (_setExtruderTemp2 != value)
                {
                    _setExtruderTemp2 = value;
                    OnPropertyChanged();
                }
            }
        }

        OctoPrintPrinterStateTemperatureInfo _extruder1 = new() { Actual = 0 };
        public OctoPrintPrinterStateTemperatureInfo Extruder1
        {
            get => _extruder1;
            set
            {
                if (_extruder1 == value) return;
                _extruder1 = value;
                OnPropertyChanged();
            }
        }

        OctoPrintPrinterStateTemperatureInfo _extruder2 = new() { Actual = 0 };
        public OctoPrintPrinterStateTemperatureInfo Extruder2
        {
            get => _extruder2;
            set
            {
                if (_extruder2 == value) return;
                _extruder2 = value;
                OnPropertyChanged();
            }
        }

        OctoPrintPrinterStateTemperatureInfo _heatbed = new() { Actual = 0 };
        public OctoPrintPrinterStateTemperatureInfo Heatbed
        {
            get => _heatbed;
            set
            {
                if (_heatbed == value) return;
                _heatbed = value;
                OnPropertyChanged();
            }
        }

        OctoPrintPrinterStateTemperatureInfo _heatedChamber = new() { Actual = 0 };
        public OctoPrintPrinterStateTemperatureInfo HeatedChamber
        {
            get => _heatedChamber;
            set
            {
                if (_heatedChamber == value) return;
                _heatedChamber = value;
                OnPropertyChanged();
            }
        }

        int _setHeatbedTemp = 0;
        public int SetHeatbedTemp
        {
            get => _setHeatbedTemp;
            set
            {
                if (_setHeatbedTemp != value)
                {
                    _setHeatbedTemp = value;
                    OnPropertyChanged();
                }
            }
        }

        int _setHeatedChamberTemp = 0;
        public int SetHeatedChamberTemp
        {
            get => _setHeatedChamberTemp;
            set
            {
                if (_setHeatedChamberTemp != value)
                {
                    _setHeatedChamberTemp = value;
                    OnPropertyChanged();
                }
            }
        }

        int _setFanSpeed = 0;
        public int SetFanSpeed
        {
            get => _setFanSpeed;
            set
            {
                if (_setFanSpeed != value)
                {
                    _setFanSpeed = value;
                    OnPropertyChanged();
                }
            }
        }

        long _speedMultiplier = 100;
        public long SpeedMultiplier
        {
            get => _speedMultiplier;
            set
            {
                if (_speedMultiplier != value)
                {
                    _speedMultiplier = value;
                    OnPropertyChanged();
                }
            }
        }

        int _setSpeedMultiplier = 0;
        public int SetSpeedMultiplier
        {
            get => _setSpeedMultiplier;
            set
            {
                if (_setSpeedMultiplier != value)
                {
                    _setSpeedMultiplier = value;
                    OnPropertyChanged();
                }
            }
        }

        long _flowMultiplier = 100;
        public long FlowMultiplier
        {
            get => _flowMultiplier;
            set
            {
                if (_flowMultiplier != value)
                {
                    _flowMultiplier = value;
                    OnPropertyChanged();
                }
            }
        }

        int _setFlowMultiplier = 0;
        public int SetFlowMultiplier
        {
            get => _setFlowMultiplier;
            set
            {
                if (_setFlowMultiplier != value)
                {
                    _setFlowMultiplier = value;
                    OnPropertyChanged();
                }
            }
        }
        #endregion

        #region PrinterProfile

        OctoPrintPrinterProfiles _selectedPrinterProfile;
        public OctoPrintPrinterProfiles SelectedPrinterProfile
        {
            get => _selectedPrinterProfile;
            set
            {
                if (_selectedPrinterProfile != value)
                {
                    _selectedPrinterProfile = value;
                    OnPropertyChanged();
                }
            }
        }

        #endregion

        #region Folders
        bool _currentPathIsEmpty = false;
        public bool CurrentPathIsEmpty
        {
            get => _currentPathIsEmpty;
            set
            {
                if (value == _currentPathIsEmpty) return;
                _currentPathIsEmpty = value;
                OnPropertyChanged();
            }
        }

        string _currentPath = string.Empty;
        public string CurrentPath
        {
            get => _currentPath;
            set
            {
                if (value == _currentPath) return;
                _currentPath = value;
                OnPropertyChanged();
            }
        }

        Stack<string> _subfolders = new();
        public Stack<string> SubFolders
        {
            get => _subfolders;
            set
            {
                if (_subfolders == value)
                {
                    return;
                }

                _subfolders = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Models 
        ObservableCollection<OctoPrintModel> _models = new();
        public ObservableCollection<OctoPrintModel> Models
        {
            get => _models;
            set
            {
                if (_models != value)
                {
                    _models = value;
                    OnPropertyChanged();
                }
            }
        }

        OctoPrintModelViewInfo _modelView;
        public OctoPrintModelViewInfo ModelView
        {
            get => _modelView;
            set
            {
                if (_modelView != value)
                {
                    _modelView = value;

                    OnPropertyChanged();
                }
            }
        }

        public ICollectionView ModelViews
        {
            get => _ModelViews;
            set
            {
                if (_ModelViews != value)
                {
                    _ModelViews = value;
                    //CurrentPathIsEmpty = _ModelViews.Cast<OctoPrintModelViewInfo>().Count() == 0;
                    OnPropertyChanged();
                }
            }
        }
        ICollectionView _ModelViews;

        OctoPrintModelViewInfo _selectedModelView;
        public OctoPrintModelViewInfo SelectedModelView
        {
            get => _selectedModelView;
            set
            {
                if (_selectedModelView != value)
                {
                    _selectedModelView = value;
                    OnPropertyChanged();
                }
            }
        }

        IList _selectedModelsView = new ArrayList();
        public IList SelectedModelsView
        {
            get => _selectedModelsView;
            set
            {
                if (Equals(value, _selectedModelsView))
                    return;

                _selectedModelsView = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region CurrentStateObjects
        bool _isPrinting = false;
        public bool IsPrinting
        {
            get => _isPrinting;
            set
            {
                if (_isPrinting != value)
                {
                    _isPrinting = value;
                    OnPropertyChanged();
                }
            }
        }

        bool _isPaused = false;
        public bool IsPaused
        {
            get => _isPaused;
            set
            {
                if (_isPaused != value)
                {
                    _isPaused = value;
                    OnPropertyChanged();
                }
            }
        }

        OctoPrintJobInfo _currentJobInfo = new() { };
        public OctoPrintJobInfo CurrentJobInfo
        {
            get => _currentJobInfo;
            set
            {
                if (_currentJobInfo == value) return;

                _currentJobInfo = value;
                OnPropertyChanged();

            }
        }

        OctoPrintPrinterState _currentPrinterState;
        public OctoPrintPrinterState CurrentPrinterState
        {
            get => _currentPrinterState;
            set
            {
                if (_currentPrinterState == value) return;

                _currentPrinterState = value;
                OnPropertyChanged();

            }
        }

        OctoPrintToolState _currentToolState;
        public OctoPrintToolState CurrentToolState
        {
            get => _currentToolState;
            set
            {
                if (_currentToolState == value) return;

                _currentToolState = value;
                OnPropertyChanged();

            }
        }
        #endregion

        #region Search
        string _searchModel = string.Empty;
        public string SearchModel
        {
            get => _searchModel;
            set
            {
                if (_searchModel != value)
                {
                    _searchModel = value;

                    ModelViews.Refresh();

                    ICollectionView view = CollectionViewSource.GetDefaultView(ModelViews);
                    IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
                    view.Filter = o =>
                    {
                        PrinterViewInfo p = o as PrinterViewInfo;
                        return p.Name.Contains(_searchModel);
                    };
                    OnPropertyChanged();
                }
            }
        }
        #endregion

        #endregion

        #region Constructor, LoadSettings

        public OctoPrintControlPanelViewModel(IDialogCoordinator dialog, string printer, OctoPrintClient Server)
        {
            _dialogCoordinator = dialog;
            Printer = printer;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            Instance = Server;

            _dispatcherTimer.Tick += DispatcherTimer_Tick;
            _dispatcherTimer.Interval = new TimeSpan(0, 0, 0, UpdateInterval);

            Models.CollectionChanged += Models_CollectionChanged;
            CreateModelViewInfos();

            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
        }

        void Models_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            CreateModelViewInfos();
        }
        #endregion

        #region Methods

        #region Expander
        void ResizeProfile(bool dueToChangedSize)
        {
            _canProfileWidthChange = false;

            if (dueToChangedSize)
            {
                ExpandProfileView = Math.Abs(ProfileWidth.Value - GlobalStaticConfiguration.OctoPrint_Panel_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix;
            }
            else
            {
                if (ExpandProfileView)
                {
                    ProfileWidth = Math.Abs(_tempProfileWidth - GlobalStaticConfiguration.OctoPrint_Panel_WidthCollapsed) < GlobalStaticConfiguration.FloatPointFix ?
                        new GridLength(GlobalStaticConfiguration.OctoPrint_Panel_DefaultWidthExpanded) :
                        new GridLength(_tempProfileWidth);
                }
                else
                {
                    _tempProfileWidth = ProfileWidth.Value;
                    ProfileWidth = new GridLength(GlobalStaticConfiguration.OctoPrint_Panel_WidthCollapsed);
                }
            }

            _canProfileWidthChange = true;
        }
        #endregion

        void CreateModelViewInfos()
        {
            Canvas file = new();
            _ = file.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.File });
            Canvas folder = new();
            _ = folder.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.Folder });
            ModelViews = new CollectionViewSource
            {
                Source = Models.Select(m => new OctoPrintModelViewInfo()
                {
                    Name = m.Name,
                    Model = m,
                    Type = m.Type,
                    Icon = m.Type == "folder" ? folder : file,
                    GroupName = m.Location,
                }).ToList()
            }.View;
            ModelViews.SortDescriptions.Add(new SortDescription(nameof(OctoPrintModelViewInfo.Type), ListSortDirection.Ascending));
            ModelViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(OctoPrintModelViewInfo.GroupName)));
            FilterModelView();
        }

        void FilterModelView()
        {
            ModelViews.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(ModelViews);
            IEqualityComparer<string> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                OctoPrintModelViewInfo modelInfo = o as OctoPrintModelViewInfo;
                List<string> elements = modelInfo.Model.Path.Split(new string[] { "/" }, StringSplitOptions.RemoveEmptyEntries).ToList(); //modelInfo.Model.Path.Split('/').ToList();

                if (elements.Count == 0)
                {
                    return modelInfo.Model.Location == Location.Location;
                }
                else
                {
                    string[] fileTypes = GlobalStaticConfiguration.Gcode_ValidFileTypes;
                    if (fileTypes.Any(filetype => elements[elements.Count - 1].EndsWith(filetype)))
                    {
                        //Remove filename
                        elements.RemoveAt(elements.Count - 1);
                    }
                    //Remove folder name
                    if (elements.Count > 0 && modelInfo.Model.Type == "folder")
                    {
                        elements.RemoveAt(elements.Count - 1);
                    }

                    StringBuilder sb = new();
                    for (int i = 0; i < elements.Count; i++)
                    {
                        _ = sb.Append(elements[i]);
                        if (i < elements.Count - 1)
                        {
                            _ = sb.Append("/");
                        }
                    }
                    return modelInfo.Model.Location == "sdcard" ?
                        modelInfo.Model.Location == Location.Location :
                        modelInfo.Model.Location == Location.Location && CurrentPath == sb.ToString();
                }
            };
            CurrentPathIsEmpty = _ModelViews.Cast<OctoPrintModelViewInfo>().Count() == 0;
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
                        ApplicationSettingsKey.OctoPrint_ShowNote,
                        ApplicationSettingsKey.OctoPrint_FirstStart,

                        ApplicationSettingsKey.OctoPrint_Panel_ExpandView,
                        ApplicationSettingsKey.OctoPrint_Panel_ProfileWidth,

                        ApplicationSettingsKey.OctoPrint_ShowCurrentConnectionInfos,
                        ApplicationSettingsKey.OctoPrint_ShowCurrentPrintInfos,
                        ApplicationSettingsKey.OctoPrint_ShowWebCam,

                        ApplicationSettingsKey.OctoPrint_UpdateInterval,

                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            // General
                            ShowNote = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_ShowNote);
                            IsFirstStart = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_FirstStart);

                            // View
                            ExpandProfileView = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_Panel_ExpandView);
                            _tempProfileWidth = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.OctoPrint_Panel_ProfileWidth);
                            ProfileWidth = ExpandProfileView ?
                                new GridLength(_tempProfileWidth) :
                                new GridLength(GlobalStaticConfiguration.GcodeMultiParser_WidthCollapsed);

                            // OctoPrint
                            ShowCurrentConnectionInfos = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_ShowCurrentConnectionInfos, true);
                            ShowCurrentPrintInfos = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_ShowCurrentPrintInfos, true);
                            ShowWebCam = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_ShowWebCam, false);

                            UpdateInterval = DatabaseHandler.Instance.GetSettingsObject<int>(settings, ApplicationSettingsKey.OctoPrint_UpdateInterval, GlobalStaticConfiguration.OctoPrint_DefaultUpdateInterval);

                            Locations = new ObservableCollection<OctoPrintFileLocation>(OctoPrintFileLocation.GetList());
                            Location = Locations.FirstOrDefault();

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(OctoPrintControlPanelViewModel));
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

        #region Drag and Drop
        public ICommand OnDropFilesCommand => new RelayCommand(async (p) => await OnDropFilesAction(p));
        async Task OnDropFilesAction(object p)
        {
            try
            {
                DragEventArgs args = p as DragEventArgs;
                if (p != null)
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
            if (Instance.IsReady)
            {
                //var res = await RepetierServerPro.sendEmergencyStop();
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
            if (Instance.IsReady)
            {
                bool res = await Instance.SetFeedRateAsync(SetSpeedMultiplier);
                if (res)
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
            if (Instance.IsReady)
            {
                bool res = await Instance.SetFlowRateAsync(SetFlowMultiplier);
                if (res)
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => FlowMultiplier = SetFlowMultiplier);
                }
            }
            else
            {
                await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRepetierServerProNotConfiguredHeadline,
                    Strings.DialogRepetierServerProNotConfiguredContent
                    );
            }

        }

        public ICommand SetExtruderTempCommand => new RelayCommand(async (p) => await SetExtruderTempAction());
        async Task SetExtruderTempAction()
        {
            if (Instance.IsReady)
            {
                _ = HasDoubleExtruder
                    ? await Instance.SetToolTemperatureAsync(SetExtruderTemp, SetExtruderTemp2)
                    : await Instance.SetToolTemperatureAsync(SetExtruderTemp);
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
            if (Instance.IsReady)
            {
                _ = await Instance.SetBedTemperatureAsync(SetHeatbedTemp);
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
            if (Instance.IsReady)
            {
                _ = await Instance.SetChamberTemperatureAsync(SetHeatedChamberTemp);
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
            if (Instance.IsReady)
            {
                //var res = await RepetierServerPro.setFanSpeedAsync(CurrentFan, SetFanSpeed);
            }
            else
            {
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRepetierServerProNotConfiguredHeadline,
                    Strings.DialogRepetierServerProNotConfiguredContent
                    );
            }

        }
        #endregion

        #region Template Commands
        public ICommand DeleteModelFromTemplateCommand => new RelayCommand(async (p) => await DeleteModelFromTemplateAction(p));
        async Task DeleteModelFromTemplateAction(object obj)
        {
            try
            {
                OctoPrintModelViewInfo modelInfo = obj as OctoPrintModelViewInfo;
                if (modelInfo.Model == null)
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
                    _ = await Instance.DeleteFileAsync(modelInfo.Model.File);
                    ObservableCollection<OctoPrintModel> models = await Instance.GetAllFilesAsync(Location.Location);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Models = models;
                        CreateModelViewInfos();
                    });
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand PrintModelFromTemplateCommand => new RelayCommand(async (p) => await PrintModelFromTemplateAction(p));
        async Task PrintModelFromTemplateAction(object obj)
        {
            try
            {
                OctoPrintModelViewInfo modelInfo = obj as OctoPrintModelViewInfo;
                if (modelInfo.Model == null)
                {
                    return;
                }
                MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogRepetierPrintModelHeadline,
                            string.Format(Strings.DialogRepetierPrintModelFormatedContent, modelInfo.Model.Name),
                            MessageDialogStyle.AffirmativeAndNegative
                            );
                if (result == MessageDialogResult.Affirmative)
                {
                    _ = await Instance.SelectFileAsync(modelInfo.Model.File, true);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand EnterOctoPrintFolderFromTemplateCommand => new RelayCommand((p) => EnterOctoPrintFolderFromTemplateAction(p));
        void EnterOctoPrintFolderFromTemplateAction(object obj)
        {
            EnterOctoPrintFolderAction(obj);
        }

        public ICommand PrintModelCommand => new RelayCommand(async (p) => await PrintModelAction());
        async Task PrintModelAction()
        {
            try
            {
                OctoPrintModel model = SelectedModelView.Model;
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
                    _ = await Instance.SelectFileAsync(model.File, true);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand PrintSelectedModelAtOctoPrintCommand => new RelayCommand(async (p) => await PrintSelectedModelAtOctoPrintAction());
        async Task PrintSelectedModelAtOctoPrintAction()
        {
            try
            {
                OctoPrintJobInfoFile file = CurrentJobInfo.Job.File;
                if (file != null)
                {
                    OctoPrintFile model = await Instance.GetFileAsync(file.Origin, file.Path);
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
                        _ = await Instance.SelectFileAsync(model, true);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand DownloadGcodeFileFromTemplateCommand => new RelayCommand(async (p) => await DownloadGcodeFileFromTemplateAction(p));
        async Task DownloadGcodeFileFromTemplateAction(object parameter)
        {
            try
            {
                if (parameter is OctoPrintModelViewInfo info)
                {
                    OctoPrintFile file = info.Model.File;
                    if (file != null)
                    {
                        OctoPrintFileChildRefs refs = file.Refs;
                        if (refs == null)
                        {
                            return;
                        }

                        if (refs.Download != null)
                        {
                            string filename = Path.GetFileName(refs.Download.LocalPath);

                            System.Windows.Forms.SaveFileDialog dialog = new();
                            dialog.FileName = filename;
                            dialog.Filter = StaticStrings.FilterGCodeFile;
                            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                            {
                                string targetUri = refs.Download.OriginalString;
                                await DispatchManager.UpdateUIThreadSaveAsync(() => IsDownloading = true);
                                byte[] fileArray = await Instance.DownloadFileFromUriAsync(targetUri, 100000);
                                if (fileArray != null)
                                {
                                    try
                                    {
                                        File.WriteAllBytes(dialog.FileName, fileArray);
                                        var result = await _dialogCoordinator.ShowMessageAsync(this,
                                           Strings.DialogDownloadSucceededHeadline,
                                           string.Format(Strings.DialogDownloadSucceededFormatContent, targetUri),
                                           MessageDialogStyle.AffirmativeAndNegative,
                                           new MetroDialogSettings()
                                           {
                                               AffirmativeButtonText = Strings.OpenFolder,
                                               NegativeButtonText = Strings.Close,
                                           });
                                        if (result == MessageDialogResult.Affirmative)
                                        {
                                            FileInfo fileInfo = new(dialog.FileName);
                                            FileManager.OpenFileOrParentFolder(fileInfo?.Directory.FullName, openFolder: true);
                                        }
                                    }
                                    catch (Exception exc)
                                    {
                                        LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                                        EventManager.Instance.LogError(exc);
                                    }
                                }
                                else
                                {
                                    await _dialogCoordinator.ShowMessageAsync(this,
                                        Strings.DialogDownloadFailedHeadline,
                                        string.Format(Strings.DialogDownloadFailedFormatContent, targetUri),
                                        MessageDialogStyle.Affirmative,
                                        new MetroDialogSettings()
                                        {
                                            AffirmativeButtonText = Strings.OK,
                                        });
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
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsDownloading = false);
        }

        #endregion

        // Delete if not needed
        public ICommand ConnectCommand => new RelayCommand(async (p) => await ConnectAction());
        async Task ConnectAction()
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

        public ICommand OpenServerAddressInBrowserCommand => new RelayCommand(async (p) => await OpenServerAddressInBrowserAction());
        async Task OpenServerAddressInBrowserAction()
        {
            if (Instance.IsReady)
            {
                try
                {
                    ConfirmExternalUriHelper.OpenExternalUri(Instance.FullWebAddress);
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

        #region File Commands
        public ICommand RefreshModelListCommand => new RelayCommand(async (p) => await RefreshModelListAction());
        async Task RefreshModelListAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingFiles = true);
                if (Instance.IsReady)
                {
                    if (Instance.IsOnline)
                    {
                        Models = await Instance.GetAllFilesAsync(Location.Location);
                        CreateModelViewInfos();
                    }
                    else
                    {
                        _ = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogOctoPrintServerOfflineHeadline,
                            Strings.DialogOctoPrintServerOfflineContent
                            );
                    }
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingFiles = false);
                }
                else
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOctoPrintServerNotConfiguredHeadline,
                        Strings.DialogOctoPrintServerNotConfiguredContent
                        );
                }
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingFiles = false);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingFiles = false);
            }
        }

        public ICommand SelectedLocationChangedCommand => new RelayCommand(async (p) => await SelectedLocationChangedAction());
        async Task SelectedLocationChangedAction()
        {
            try
            {
                if (Instance.IsReady)
                {
                    if (Instance.IsOnline)
                    {
                        // fetch files and folders from the server
                        ObservableCollection<OctoPrintModel> models = await Instance.GetAllFilesAsync(Location.Location);
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            Models = models;
                            CreateModelViewInfos();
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
        }

        public ICommand EnterOctoPrintFolderCommand => new RelayCommand((p) => EnterOctoPrintFolderAction(p));
        void EnterOctoPrintFolderAction(object item)
        {
            try
            {
                if (item is OctoPrintModelViewInfo info)
                {
                    switch (info.Type)
                    {
                        case "folder":
                            SubFolders.Push(info.Name);
                            CurrentPath = OctoPrintClient.ConvertStackToPath(SubFolders, "/");
                            //Models = await OctoPrint.retrieveAllFilesAsModelAsCollection(Location.Location, CurrentPath = convertStackToPath(SubFolders, "/"));
                            CreateModelViewInfos();
                            break;

                        case "gcode":
                            break;
                        default:
                            return;
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }

        }

        public ICommand GoBackFolderCommand => new RelayCommand((p) => GoBackFolderAction());
        void GoBackFolderAction()
        {
            if (string.IsNullOrEmpty(CurrentPath)) return;
            try
            {
                string p = SubFolders.Pop();
                CurrentPath = OctoPrintClient.ConvertStackToPath(SubFolders, "/");
                CreateModelViewInfos();
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand CreateNewFolderCommand => new RelayCommand(async (p) => await CreateNewFolderAction());
        async Task CreateNewFolderAction()
        {
            try
            {
                string res = await _dialogCoordinator.ShowInputAsync(this, Strings.DialogEnterNewFolderNameHeadline, Strings.DialogEnterNewFolderNameContent);
                if (!string.IsNullOrEmpty(res))
                {
                    _ = await Instance.CreateNewFolderAsync(Location.Location, CurrentPath, res);
                    await RefreshModelListAction();
                }
                else
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this, Strings.DialogFolderNameCannotBeEmptyHeadline, Strings.DialogFolderNameCannotBeEmptyContent);
                }

            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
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
                    foreach (OctoPrintModelViewInfo ModelViewInfos in SelectedModelsView)
                    {

                        OctoPrintModel model = ModelViewInfos.Model;
                        _ = await Instance.DeleteFileAsync(model.File);
                    }
                    ObservableCollection<OctoPrintModel> models = await Instance.GetAllFilesAsync(Location.Location);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Models = models;
                        CreateModelViewInfos();
                    });
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #endregion

        #region Enhanced Control Commands
        public ICommand HomeAxisCommand => new RelayCommand(async (p) => await HomeAxisAction(p));
        async Task HomeAxisAction(object parameter)
        {
            try
            {
                string axis = parameter as string;
                if (!string.IsNullOrEmpty(axis))
                {
                    switch (axis)
                    {
                        case "X":
                        case "x":
                            bool homeX = await Instance.HomePrinterAsync(true, false, false);
                            break;
                        case "Y":
                        case "y":
                            bool homeY = await Instance.HomePrinterAsync(false, true, false);
                            break;
                        case "Z":
                        case "z":
                            bool homeZ = await Instance.HomePrinterAsync(false, false, true);
                            break;
                        case "All":
                            bool homeAll = await Instance.HomePrinterAsync(true, true, true);
                            break;
                        default:
                            throw new ArgumentOutOfRangeException(axis);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        public ICommand MovePrinterCommand => new RelayCommand(async (p) => await MovePrinterAction(p));
        async Task MovePrinterAction(object parameter)
        {
            try
            {
                string direction = parameter as string;
                double speed = 1000;
                if (!string.IsNullOrEmpty(direction))
                {
                    switch (direction)
                    {
                        case "Left":
                            _ = await OctoPrintClient.Instance.JogPrinterAsync(speed, -DistanceMovement, double.PositiveInfinity, double.PositiveInfinity, false);
                            break;
                        case "Right":
                            _ = await OctoPrintClient.Instance.JogPrinterAsync(speed, DistanceMovement, double.PositiveInfinity, double.PositiveInfinity, false);
                            break;
                        case "Forward":
                            _ = await OctoPrintClient.Instance.JogPrinterAsync(speed, double.PositiveInfinity, DistanceMovement, double.PositiveInfinity, false);
                            break;
                        case "Backward":
                            _ = await OctoPrintClient.Instance.JogPrinterAsync(speed, double.PositiveInfinity, -DistanceMovement, double.PositiveInfinity, false);
                            break;
                        case "Up":
                            _ = await OctoPrintClient.Instance.JogPrinterAsync(speed, double.PositiveInfinity, double.PositiveInfinity, DistanceMovement, false);
                            break;
                        case "Down":
                            _ = await OctoPrintClient.Instance.JogPrinterAsync(speed, double.PositiveInfinity, double.PositiveInfinity, -DistanceMovement, false);
                            break;
                        case "Extrude":
                            _ = await OctoPrintClient.Instance.ExtrudeSelectedToolAsync(speed, DistanceMovement);
                            break;
                        case "Retract":
                            _ = await OctoPrintClient.Instance.RetractSelectedToolAsync(speed, DistanceMovement);
                            break;
                        default:
                            throw new ArgumentOutOfRangeException(direction);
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

        #region CurrentPrint Commands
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
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogExceptionHeadline,
                        string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                        );
            }
        }

        public ICommand PauseResumePrintCommand => new RelayCommand(async (p) => await PauseResumePrintAction());
        async Task PauseResumePrintAction()
        {
            try
            {
                if (IsPrinting)
                {
                    if (IsPaused)
                    {
                        MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                                    Strings.DialogResumePrintHeadline,
                                    Strings.DialogResumePrintContent,
                                    MessageDialogStyle.AffirmativeAndNegative
                                    );
                        if (result == MessageDialogResult.Affirmative)
                        {
                            _ = await Instance.ResumeJobAsync();

                        }
                    }
                    else
                    {
                        MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                                    Strings.DialogPausePrintHeadline,
                                    Strings.DialogPausePrintContent,
                                    MessageDialogStyle.AffirmativeAndNegative
                                    );
                        if (result == MessageDialogResult.Affirmative)
                        {
                            _ = await Instance.PauseJobAsync();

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

        public ICommand CancelPrintCommand => new RelayCommand(async (p) => await CancelPrintAction());
        async Task CancelPrintAction()
        {
            try
            {
                if (IsPrinting)
                {
                    MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                                Strings.DialogCancelPrintHeadline,
                                Strings.DialogCancelPrintConent,
                                MessageDialogStyle.AffirmativeAndNegative
                                );
                    if (result == MessageDialogResult.Affirmative)
                    {
                        _ = await Instance.CancelJobAsync();
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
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
                OctoPrintUploadModelDialogViewModel newDialogViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await RefreshModelListAction();

                }, async instance =>
                {

                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await RefreshModelListAction();
                },
                _dialogCoordinator,
                Location,
                CurrentPath,
                gcodes.Count > 0 ? gcodes : null
                );

                _dialog.Content = new OctoPrintUploadModelDialogView()
                {
                    DataContext = newDialogViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);

            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand SelectedFileChangedCommand => new RelayCommand(async (p) => await SelectedFileChangedAction(p));
        async Task SelectedFileChangedAction(object args)
        {
            try
            {
                if (SelectedModelView == null)
                {
                    return;
                }
                OctoPrintModel model = SelectedModelView.Model;
                if (!model.IsFolder)
                {
                    if (model.File != null)
                    {
                        _ = await Instance.SelectFileAsync(model.File, false);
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
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }

        async void DispatcherTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                CurrentJobInfo = await Instance.GetJobInfoAsync();
                if (CurrentJobInfo != null)
                {
                    if (!string.IsNullOrEmpty(CurrentJobInfo.State))
                    {
                        IsPrinting = (OctoPrintConnectionStates)Enum.Parse(typeof(OctoPrintConnectionStates), CurrentJobInfo.State) == OctoPrintConnectionStates.Printing;
                    }
                    if (IsPrinting)
                    {
                        IsPaused = !((OctoPrintConnectionStates)Enum.Parse(typeof(OctoPrintConnectionStates), CurrentJobInfo.State) == OctoPrintConnectionStates.Printing);
                    }
                }
                CurrentPrinterState = await Instance.GetCurrentPrinterStateAsync(true, 2);
                if (CurrentPrinterState != null)
                {
                    if (CurrentPrinterState.Temperature == null)
                    {
                        return;
                    }

                    Heatbed = CurrentPrinterState.Temperature.Bed;
                    SetHeatbedTemp = Convert.ToInt32(Heatbed.Target);

                    Extruder1 = CurrentPrinterState.Temperature.Tool0;
                    SetExtruderTemp = Convert.ToInt32(Extruder1.Target);

                    HeatedChamber = CurrentPrinterState.Temperature.Chamber ?? new OctoPrintPrinterStateTemperatureInfo() { Actual = 0, Target = 0 };
                    SetHeatedChamberTemp = Convert.ToInt32(HeatedChamber.Target);

                    HasDoubleExtruder = CurrentPrinterState.Temperature.Tool1 != null;
                    if (HasDoubleExtruder)
                    {
                        Extruder2 = CurrentPrinterState.Temperature.Tool1;
                        SetExtruderTemp2 = Convert.ToInt32(Extruder2.Target);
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

        async Task InitServer()
        {
            try
            {
                if (!Instance.IsReady)
                    return;
                await Instance.CheckOnlineAsync();
                if (Instance.IsOnline)
                {
                    _dispatcherTimer.Interval = new TimeSpan(0, 0, 0, UpdateInterval);
                    if (_dispatcherTimer.IsEnabled)
                    {

                        return;
                    }
                    _dispatcherTimer.Start();

                    PrinterProfile = await Instance.GetPrinterProfileAsync(Printer);
                    if (PrinterProfile != null)
                    {
                        HasHeatedBed = PrinterProfile.HasHeatedBed;
                        HasHeatedChamber = PrinterProfile.HasHeatedChamber;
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

        public void OnClose()
        {
            _dispatcherTimer?.Stop();
        }
        #endregion

        #region LifeCycle

        public async Task OnViewVisibleAsync()
        {
            await Task.Run(async () =>
            {
                await LoadDatabaseSettingsAction();
                await InitServer();
                await DispatchManager.UpdateUIThreadSaveAsync(async () =>
                {
                    OnPropertyChanged(nameof(IsLicenseValid));
                    if (ShowNote)
                    {
                        MessageDialogResult note = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogRemoteControlPrintersHeadline,
                            string.Format(Strings.DialogRemoteControlPrintersFormatContent, Strings.OctoPrint),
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
