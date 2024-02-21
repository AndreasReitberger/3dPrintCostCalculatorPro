using AndreasReitberger.API.Repetier;
using AndreasReitberger.API.Repetier.Models;
using CommunityToolkit.Mvvm.Messaging;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Messaging;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.Views;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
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
    public class RepetierControlPanelViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        readonly DispatcherTimer _dispatcherTimer = new();
        #endregion

        #region Properties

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

        bool _printerIsOnline = true;
        public bool PrinterIsOnline
        {
            get => _printerIsOnline;
            set
            {
                if (_printerIsOnline == value)
                    return;
                _printerIsOnline = value;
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
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ShowNote, value);
                }
                _ShowNote = value;
                OnPropertyChanged();
            }
        }

        double _progress = 0;
        public double Progress
        {
            get => _progress;
            set
            {
                if (_progress != value)
                {
                    _progress = value;
                    OnPropertyChanged();
                }
            }
        }

        double _remainingPrintTime = 0;
        public double RemainingPrintTime
        {
            get => _remainingPrintTime;
            set
            {
                if (_remainingPrintTime != value)
                {
                    _remainingPrintTime = value;
                    OnPropertyChanged();
                }
            }
        }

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
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_Panel_ExpandView, value);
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

                if (!IsLoading && Math.Abs(value.Value - GlobalStaticConfiguration.RepetierServerPro_Panel_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix) // Do not save the size when collapsed
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_Panel_ProfileWidth, value.Value);
                }
                _profileWidth = value;
                if (_canProfileWidthChange)
                    ResizeProfile(true);
                OnPropertyChanged();
            }
        }

        #endregion

        #region Server
        RepetierClient _server; // = RepetierServerPro.Instance;
        public RepetierClient Server
        {
            get => _server;
            set
            {
                if (_server == value) return;
                _server = value;
                OnPropertyChanged();
            }
        }

        bool _isOnline = true;
        public bool IsOnline
        {
            get => _isOnline;
        }
        #endregion

        #region PrintServerSettings
        RepetierPrinterState _printersState;
        public RepetierPrinterState PrintersState
        {
            get => _printersState;
            set
            {
                if (_printersState == value) return;
                _printersState = value;
                OnPropertyChanged();

            }
        }

        RepetierPrinterConfig _serverSettings;
        public RepetierPrinterConfig ServerSettings
        {
            get => _serverSettings;
            set
            {
                if (_serverSettings == value) return;
                _serverSettings = value;
                OnPropertyChanged();
            }
        }

        bool _hasWebCams = false;
        public bool HasWebCams
        {
            get => _hasWebCams;
            set
            {
                if (_hasWebCams == value) return;
                _hasWebCams = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<RepetierPrinterConfigWebcam> _WebCams = new();
        public ObservableCollection<RepetierPrinterConfigWebcam> WebCams
        {
            get => _WebCams;
            set
            {
                if (_WebCams == value)
                    return;
                _WebCams = value;
                OnPropertyChanged();
            }
        }

        RepetierPrinterConfigWebcam _selectedWebCam;
        public RepetierPrinterConfigWebcam SelectedWebCam
        {
            get => _selectedWebCam;
            set
            {
                if (_selectedWebCam == value)
                    return;
                _selectedWebCam = value;
                OnPropertyChanged();
            }
        }

        byte[] _thumb;
        public byte[] Thumbnail
        {
            get => _thumb;
            set
            {
                if (_thumb == value)
                    return;
                _thumb = value;
                OnPropertyChanged();
            }
        }

        #region PrinterSetup
        int _currentExtruder = 0;
        public int CurrentExtruder
        {
            get => _currentExtruder;
            set
            {
                if (_currentExtruder == value) return;
                _currentExtruder = value;

                SetSelectedExtruder(value);
                OnPropertyChanged();

            }
        }

        RepetierPrinterHeaterComponent _selectedExtruder;
        public RepetierPrinterHeaterComponent SelectedExtruder
        {
            get => _selectedExtruder;
            set
            {
                if (_selectedExtruder == value) return;
                _selectedExtruder = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<RepetierPrinterHeaterComponent> _extruders = new();
        public ObservableCollection<RepetierPrinterHeaterComponent> Extruders
        {
            get => _extruders;
            set
            {
                if (_extruders == value) return;
                _extruders = value;
                OnPropertyChanged();
            }
        }

        int _currentHeatedBed = 0;
        public int CurrentHeatedBed
        {
            get => _currentHeatedBed;
            set
            {
                if (_currentHeatedBed == value) return;
                _currentHeatedBed = value;
                SetSelectedHeatedBed(value);
                OnPropertyChanged();
            }
        }

        RepetierPrinterHeaterComponent _selectedHeatedbed;
        public RepetierPrinterHeaterComponent SelectedHeatedBed
        {
            get => _selectedHeatedbed;
            set
            {
                if (_selectedHeatedbed == value) return;
                _selectedHeatedbed = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<RepetierPrinterHeaterComponent> _heatbeds = new();
        public ObservableCollection<RepetierPrinterHeaterComponent> HeatedBeds
        {
            get => _heatbeds;
            set
            {
                if (_heatbeds == value) return;
                _heatbeds = value;
                OnPropertyChanged();

            }
        }

        int _currentHeatedChamber = 0;
        public int CurrentHeatedChamber
        {
            get => _currentHeatedChamber;
            set
            {
                if (_currentHeatedChamber == value) return;
                _currentHeatedChamber = value;
                SetSelectedHeatedChamber(value);
                OnPropertyChanged();

            }
        }

        RepetierPrinterHeaterComponent _selectedHeatedChamber;
        public RepetierPrinterHeaterComponent SelectedHeatedChamber
        {
            get => _selectedHeatedChamber;
            set
            {
                if (_selectedHeatedChamber == value) return;
                _selectedHeatedChamber = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<RepetierPrinterHeaterComponent> _heatchambers = new();
        public ObservableCollection<RepetierPrinterHeaterComponent> HeatedChambers
        {
            get => _heatchambers;
            set
            {
                if (_heatchambers == value) return;
                _heatchambers = value;
                OnPropertyChanged();

            }
        }

        int _currentFan = 0;
        public int CurrentFan
        {
            get => _currentFan;
            set
            {
                if (_currentFan == value) return;
                _currentFan = value;
                SetSelectedFan(value);
                OnPropertyChanged();

            }
        }

        RepetierPrinterFan _selectedFan;
        public RepetierPrinterFan SelectedFan
        {
            get => _selectedFan;
            set
            {
                if (_selectedFan == value) return;
                _selectedFan = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<RepetierPrinterFan> _fans = new();
        public ObservableCollection<RepetierPrinterFan> Fans
        {
            get => _fans;
            set
            {
                if (_fans == value) return;
                _fans = value;
                OnPropertyChanged();

            }
        }
        #endregion

        #region Directions
        bool _hasXHome = false;
        public bool HasXHome
        {
            get => _hasXHome;
            set
            {
                if (_hasXHome != value)
                {
                    _hasXHome = value;
                    OnPropertyChanged();
                }
            }
        }

        bool _hasYHome = false;
        public bool HasYHome
        {
            get => _hasYHome;
            set
            {
                if (_hasYHome != value)
                {
                    _hasYHome = value;
                    OnPropertyChanged();
                }
            }
        }


        bool _hasZHome = false;
        public bool HasZHome
        {
            get => _hasZHome;
            set
            {
                if (_hasZHome != value)
                {
                    _hasZHome = value;
                    OnPropertyChanged();
                }
            }
        }

        long _x = 0;
        public long X
        {
            get => _x;
            set
            {
                if (_x != value)
                {
                    _x = value;
                    OnPropertyChanged();
                }
            }
        }

        long _y = 0;
        public long Y
        {
            get => _y;
            set
            {
                if (_y != value)
                {
                    _y = value;
                    OnPropertyChanged();
                }
            }
        }

        long _z = 0;
        public long Z
        {
            get => _z;
            set
            {
                if (_z != value)
                {
                    _z = value;
                    OnPropertyChanged();
                }
            }
        }
        #endregion

        #region States
        bool _powerOn = false;
        public bool PowerOn
        {
            get => _powerOn;
            set
            {
                if (_powerOn != value)
                {
                    _powerOn = value;
                    OnPropertyChanged();
                }
            }
        }

        bool _rec = false;
        public bool Rec
        {
            get => _rec;
            set
            {
                if (_rec != value)
                {
                    _rec = value;
                    OnPropertyChanged();
                }
            }
        }

        bool _volumetric = false;
        public bool Volumetric
        {
            get => _volumetric;
            set
            {
                if (_volumetric != value)
                {
                    _volumetric = value;
                    OnPropertyChanged();
                }
            }
        }

        bool _sdCardMounted = false;
        public bool SdCardMounted
        {
            get => _sdCardMounted;
            set
            {
                if (_sdCardMounted != value)
                {
                    _sdCardMounted = value;
                    OnPropertyChanged();
                }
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
                if (_isPrinting == value) return;
                _isPrinting = value;
                OnPropertyChanged();

            }
        }

        bool _isPaused = false;
        public bool IsPaused
        {
            get => _isPaused;
            set
            {
                if (_isPaused == value) return;

                _isPaused = value;
                OnPropertyChanged();

            }
        }

        RepetierCurrentPrintInfo _currentJobInfo = new() { Active = false, Jobid = 0 };
        public RepetierCurrentPrintInfo CurrentJobInfo
        {
            get => _currentJobInfo;
            set
            {
                if (_currentJobInfo == value)
                {
                    return;
                }
                _currentJobInfo = value;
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

                _currentPrinterState = value;
                OnPropertyChanged();

            }
        }

        int _FanSpeed = 0;
        public int FanSpeed
        {
            get => _FanSpeed;
            set
            {
                if (_FanSpeed == value) return;

                _FanSpeed = value;
                OnPropertyChanged();

            }
        }
        #endregion

        #region Printer Control
        int _SelectedStepSize = 1;
        public int SelectedStepSize
        {
            get => _SelectedStepSize;
            set
            {
                if (_SelectedStepSize == value) return;
                _SelectedStepSize = value;
                OnPropertyChanged();

            }
        }

        ObservableCollection<string> _steps = new()
        {
            "0.1",
            "1",
            "10",
            "100",
        };
        public ObservableCollection<string> Steps
        {
            get => _steps;
            set
            {
                if (_steps == value) return;
                _steps = value;
                OnPropertyChanged();

            }
        }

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
                if (_hasDoubleExtruder == value) return;

                _hasDoubleExtruder = value;
                OnPropertyChanged();

            }
        }

        bool _hasHeatedChamber = false;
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

        bool _hasHeatedBed = false;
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

        long _setExtruderTemp = 0;
        public long SetExtruderTemp
        {
            get => _setExtruderTemp;
            set
            {
                if (_setExtruderTemp == value) return;
                _setExtruderTemp = value;
                OnPropertyChanged();

            }
        }

        long _setExtruderTemp2 = 0;
        public long SetExtruderTemp2
        {
            get => _setExtruderTemp2;
            set
            {
                if (_setExtruderTemp2 == value) return;
                _setExtruderTemp2 = value;
                OnPropertyChanged();

            }
        }

        long _HeatbedTemp = 0;
        public long HeatbedTemp
        {
            get => _HeatbedTemp;
            set
            {
                if (_HeatbedTemp == value) return;
                _HeatbedTemp = value;
                OnPropertyChanged();

            }
        }

        long _setHeatbedTemp = 0;
        public long SetHeatbedTemp
        {
            get => _setHeatbedTemp;
            set
            {
                if (_setHeatbedTemp == value) return;
                _setHeatbedTemp = value;
                OnPropertyChanged();

            }
        }

        long _HeatedChamberTemp = 0;
        public long HeatedChamberTemp
        {
            get => _HeatedChamberTemp;
            set
            {
                if (_HeatedChamberTemp == value) return;
                _HeatedChamberTemp = value;
                OnPropertyChanged();

            }
        }
        long _setHeatedChamberTemp = 0;
        public long SetHeatedChamberTemp
        {
            get => _setHeatedChamberTemp;
            set
            {
                if (_setHeatedChamberTemp == value) return;
                _setHeatedChamberTemp = value;
                OnPropertyChanged();

            }
        }

        bool _isFanRunning = false;
        public bool IsFanRunning
        {
            get => _isFanRunning;
            set
            {
                if (_isFanRunning == value) return;
                _isFanRunning = value;
                OnPropertyChanged();

            }
        }

        int _setFanSpeed = 0;
        public int SetFanSpeed
        {
            get => _setFanSpeed;
            set
            {
                if (_setFanSpeed == value) return;

                _setFanSpeed = value;
                if (SetFanCommand.CanExecute(null))
                    SetFanCommand.Execute(null);
                OnPropertyChanged();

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

        int _setSpeedMultiplier = 100;
        public int SetSpeedMultiplier
        {
            get => _setSpeedMultiplier;
            set
            {
                if (_setSpeedMultiplier == value) return;
                _setSpeedMultiplier = value;
                OnPropertyChanged();

            }
        }

        long _flowMultiplier = 100;
        public long FlowMultiplier
        {
            get => _flowMultiplier;
            set
            {
                if (_flowMultiplier == value) return;
                _flowMultiplier = value;
                OnPropertyChanged();

            }
        }

        int _setFlowMultiplier = 100;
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

        #region Files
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

        ObservableCollection<RepetierModel> _files = new();
        public ObservableCollection<RepetierModel> Files
        {
            get => _files;
            set
            {
                if (_files == value) return;
                _files = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<string> _modelGroups = new();
        public ObservableCollection<string> ModelGroups
        {
            get => _modelGroups;
            set
            {
                if (_modelGroups == value)
                    return;
                _modelGroups = value;
                OnPropertyChanged();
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
        #endregion

        #region Messages
        RepetierMessage _selectedMessage;
        public RepetierMessage SelectedMessage
        {
            get => _selectedMessage;
            set
            {
                if (_selectedMessage == value)
                    return;
                _selectedMessage = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<RepetierMessage> _messages = new();
        public ObservableCollection<RepetierMessage> RepetierMessages
        {
            get => _messages;
            set
            {
                if (_messages == value) return;
                _messages = value;
                OnPropertyChanged();
            }
        }

        public bool HasMessages
        {
            get => RepetierMessages.Count > 0;
        }
        #endregion

        #region External Commands
        ObservableCollection<ExternalCommand> _externalCommands = new();
        public ObservableCollection<ExternalCommand> ExternalCommands
        {
            get => _externalCommands;
            set
            {
                if (_externalCommands != value)
                {
                    _externalCommands = value;
                    OnPropertyChanged();
                }
            }
        }
        #endregion

        #region Misc
        long _numberOfExtruders = 0;
        public long NumberOfExtruders
        {
            get => _numberOfExtruders;
            set
            {
                if (_numberOfExtruders != value)
                {
                    _numberOfExtruders = value;
                    OnPropertyChanged();
                }
            }
        }

        long _activeExtruder = 0;
        public long ActiveExtruder
        {
            get => _activeExtruder;
            set
            {
                if (_activeExtruder != value)
                {
                    _activeExtruder = value;
                    OnPropertyChanged();
                }
            }
        }

        long _layer = 0;
        public long Layer
        {
            get => _layer;
            set
            {
                if (_layer != value)
                {
                    _layer = value;
                    OnPropertyChanged();
                }
            }
        }

        long _lights = 0;
        public long Lights
        {
            get => _lights;
            set
            {
                if (_lights != value)
                {
                    _lights = value;
                    OnPropertyChanged();
                }
            }
        }

        long _debugLevel = 0;
        public long DebugLevel
        {
            get => _debugLevel;
            set
            {
                if (_debugLevel != value)
                {
                    _debugLevel = value;
                    OnPropertyChanged();
                }
            }
        }
        #endregion

        #endregion

        #region Ui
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
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ShowCurrentPrintInfos, value);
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
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ShowCurrentConnectionInfos, value);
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
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ShowWebCam, value);
                }
                _ShowWebCam = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #region Printers
        bool _isPrinterOnline = true;
        public bool IsPrinterOnline
        {
            get => _isPrinterOnline;
            set
            {
                if (_isPrinterOnline == value) return;
                _isPrinterOnline = value;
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

        RepetierPrinterViewInfo _printerView;
        public RepetierPrinterViewInfo PrinterView
        {
            get => _printerView;
            set
            {
                if (_printerView != value)
                {
                    _printerView = value;
                    OnPropertyChanged();
                }
            }
        }

        public ICollectionView PrinterViews
        {
            get => _PrinterViews;
            set
            {
                if (_PrinterViews != value)
                {
                    _PrinterViews = value;
                    OnPropertyChanged();
                }
            }
        }
        ICollectionView _PrinterViews;

        RepetierPrinterViewInfo _selectedPrinterView;
        public RepetierPrinterViewInfo SelectedPrinterView
        {
            get => _selectedPrinterView;
            set
            {
                if (_selectedPrinterView != value)
                {
                    _selectedPrinterView = value;
                    OnPropertyChanged();
                }
            }
        }

        IList _selectedPrintersView = new ArrayList();
        public IList SelectedPrintersView
        {
            get => _selectedPrintersView;
            set
            {
                if (Equals(value, _selectedPrintersView))
                    return;

                _selectedPrintersView = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region ModelViews 

        RepetierModelViewInfo _modelView;
        public RepetierModelViewInfo ModelView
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
                    OnPropertyChanged();
                }
            }
        }
        ICollectionView _ModelViews;

        RepetierModelViewInfo _selectedModelView;
        public RepetierModelViewInfo SelectedModelView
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
                    OnPropertyChanged(nameof(_searchModel));
                }
            }
        }
        string _searchPrinter = string.Empty;
        public string SearchPrinter
        {
            get => _searchPrinter;
            set
            {
                if (_searchPrinter != value)
                {
                    _searchPrinter = value;

                    PrinterViews.Refresh();

                    ICollectionView view = CollectionViewSource.GetDefaultView(PrinterViews);
                    IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
                    view.Filter = o =>
                    {
                        PrinterViewInfo p = o as PrinterViewInfo;
                        return p.Name.Contains(_searchPrinter);
                    };
                    OnPropertyChanged(nameof(_searchPrinter));
                }
            }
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
                static (r, m) => r.OnCurrentJobInfoChanged(m));


            WeakReferenceMessenger.Default.Register<RepetierControlPanelViewModel, ObservableCollection<RepetierModel>, string>(this, Messages.OnFilesChanged.ToString(),
                static (r, m) => r.OnFilesChanged(m));

            WeakReferenceMessenger.Default.Register<RepetierControlPanelViewModel, RepetierPrinterConfig, string>(this, Messages.OnPrintServerSettingsChanged.ToString(),
            static (r, m) => r.OnPrintServerSettingsChanged(m));

            WeakReferenceMessenger.Default.Register<RepetierControlPanelViewModel, RepetierPrinterState, string>(this, Messages.OnPrinterStateChanged.ToString(),
                static (r, m) => r.OnPrinterStateChanged(m));

            WeakReferenceMessenger.Default.Register<RepetierControlPanelViewModel, ObservableCollection<RepetierMessage>, string>(this, Messages.OnMessagesChanged.ToString(),
                static (r, m) => r.OnMessagesChanged(m));

            WeakReferenceMessenger.Default.Register<RepetierControlPanelViewModel, EventSession, string>(this, Messages.OnSessionIdChanged.ToString(),
            static (r, m) => r.OnSessionIdChanged(m));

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

        void OnCurrentJobInfoChanged(RepetierCurrentPrintInfo instance)
        {
            try
            {
                //Debug.WriteLine(string.Format("Message: Started => {0} (ViewModel {1})", nameof(OnCurrentJobInfoChanged), nameof(RepetierServerProControlPanelViewModel)));
                if (instance != null)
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
        void OnPrinterStateChanged(RepetierPrinterState stateObject)
        {
            try
            {
                if (stateObject == null) return;
                //Debug.WriteLine(string.Format("Message: Started => {0} (ViewModel {1})", nameof(OnPrinterStateChanged), nameof(RepetierServerProControlPanelViewModel)));

                PrintersState = stateObject;
                if (PrintersState != null)
                {
                    Extruders = new ObservableCollection<RepetierPrinterHeaterComponent>(PrintersState.Extruder);
                    HeatedBeds = new ObservableCollection<RepetierPrinterHeaterComponent>(PrintersState.HeatedBeds);
                    HeatedChambers = new ObservableCollection<RepetierPrinterHeaterComponent>(PrintersState.HeatedChambers);
                    Fans = new ObservableCollection<RepetierPrinterFan>(PrintersState.Fans);
                    //HasFan = Fans != null && Fans.Count > 0;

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
                    HasDoubleExtruder = Extruders != null && Extruders.Count > 1;

                    SetSelectedHeatedBed(CurrentHeatedBed);
                    HasHeatedBed = HeatedBeds != null && HeatedBeds.Count > 0;


                    SetSelectedHeatedChamber(CurrentHeatedChamber);
                    HasHeatedChamber = HeatedChambers != null && HeatedChambers.Count > 0;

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

        void OnFilesChanged(ObservableCollection<RepetierModel> files)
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
                if (ServerSettings != null)
                {

                    //SelectedWebCam = config.Webcam;
                    WebCams = new ObservableCollection<RepetierPrinterConfigWebcam>(ServerSettings.Webcams);
                    //WebCams.CollectionChanged += WebCams_CollectionChanged;
                    if (WebCams.Count > 0)
                        SelectedWebCam = WebCams[0];
                    HasWebCams = WebCams != null && WebCams.Count > 0;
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

        void OnSessionIdChanged(EventSession instance)
        {
            try
            {
                SessionId = instance;
                if (SessionId != null)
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
                if (state != null)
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
                OnCurrentJobInfoChanged(printInfo);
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
                                OnCurrentJobInfoChanged(CurrentJobInfo);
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
                        if (state != null)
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
                    if (restart != null)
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
                    if (shutdown != null)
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
