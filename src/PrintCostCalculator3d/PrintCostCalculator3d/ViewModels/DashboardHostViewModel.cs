using AndreasReitberger.API.OctoPrint;
using AndreasReitberger.API.OctoPrint.Models;
using AndreasReitberger.API.Repetier;
using AndreasReitberger.Parser.Gcode;
using AndreasReitberger.Parser.Gcode.Slicer;
using CommunityToolkit.Mvvm.Messaging;
using Dragablz;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using MahApps.Metro.SimpleChildWindow;
using PrintCostCalculator3d.Controls;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Events;
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Models.Messaging;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Models.Syncfusion;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.ViewModels.Dialogs;
using PrintCostCalculator3d.Views;
using PrintCostCalculator3d.Views.Dashboard;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels
{
    class DashboardHostViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        CancellationTokenSource cts;
        readonly SharedCalculatorInstance SharedCalculatorInstance = SharedCalculatorInstance.Instance;
        static readonly object Lock = new();
        #endregion

        #region Fields
        public Grid mainDropGrid;
        #endregion

        #region Properties

        #region ModulState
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

        bool _isDragging = false;
        public bool IsDragging
        {
            get => _isDragging;
            set
            {
                if (_isDragging == value)
                    return;

                _isDragging = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Tabs
        public IInterTabClient InterTabClient { get; }
        public IInterLayoutClient InterLayoutClient { get; }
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
                OnPropertyChanged();
            }
        }

        int _selectedInfoTab = 0;
        public int SelectedInfoTab
        {
            get => _selectedInfoTab;
            set
            {
                if (_selectedInfoTab == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_SelectedInfoTab, value);
                }

                _selectedInfoTab = value;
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
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.AdvancedViewer_ExpandView, value);
                }
                _expandProfileView = value;
                if (_canProfileWidthChange)
                {
                    ResizeProfile(false);
                }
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

                if (!IsLoading && Math.Abs(value.Value - GlobalStaticConfiguration.CalculationView_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix)
                {
                    // Do not save the size when collapsed
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.AdvancedViewer_ProfileWidth, value.Value);
                }

                _profileWidth = value;

                if (_canProfileWidthChange)
                    ResizeProfile(true);

                OnPropertyChanged();
            }
        }

        #endregion

        #region Gcode
        Gcode _gcode;
        public Gcode Gcode
        {
            get => _gcode;
            set
            {
                if (_gcode == value) return;
                _gcode = value;
                if (_gcode != SharedCalculatorInstance.Gcode)
                    SharedCalculatorInstance.Gcode = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<Gcode> _gcodes = new();
        public ObservableCollection<Gcode> Gcodes
        {
            get => _gcodes;
            set
            {
                if (_gcodes == value) return;
                _gcodes = value;
                SharedCalculatorInstance.Gcodes = _gcodes;
                OnPropertyChanged();
            }
        }

        IList _selectedGcodeFiles = new ArrayList();
        public IList SelectedGcodeFiles
        {
            get => _selectedGcodeFiles;
            set
            {
                if (Equals(value, _selectedGcodeFiles))
                    return;
                _selectedGcodeFiles = value;
                OnPropertyChanged();
            }
        }

        bool _isSendingGcode = false;
        public bool IsSendingGcode
        {
            get => _isSendingGcode;
            set
            {
                if (_isSendingGcode == value)
                    return;
                _isSendingGcode = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Stl
        Stl _stlFile;
        public Stl StlFile
        {
            get => _stlFile;
            set
            {
                if (_stlFile == value) return;
                _stlFile = value;
                if (_stlFile != SharedCalculatorInstance.StlFile)
                    SharedCalculatorInstance.StlFile = value;
                OnPropertyChanged();

            }
        }

        ObservableCollection<Stl> _stlFiles = new();
        public ObservableCollection<Stl> StlFiles
        {
            get => _stlFiles;
            set
            {
                if (_stlFiles == value) return;
                _stlFiles = value;
                SharedCalculatorInstance.StlFiles = _stlFiles;
                OnPropertyChanged();
            }
        }

        IList _selectedStlFiles = new ArrayList();
        public IList SelectedStlFiles
        {
            get => _selectedStlFiles;
            set
            {
                //TotalFileCount = SelectedGcodeFiles.Count + SelectedStlFiles.Count;
                if (Equals(value, _selectedStlFiles))
                    return;

                _selectedStlFiles = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region GcodeParser
        int _progress = 0;
        public int Progress
        {
            get => _progress;
            set
            {
                if (_progress == value)
                    return;
                _progress = value;
                OnPropertyChanged();
            }
        }

        int _progressLayerModel = 0;
        public int ProgressLayerModel
        {
            get => _progressLayerModel;
            set
            {
                if (_progressLayerModel == value)
                    return;
                _progressLayerModel = value;
                OnPropertyChanged();
            }
        }

        bool _isWorking = false;
        public bool IsWorking
        {
            get => _isWorking;
            set
            {
                if (_isWorking == value)
                    return;
                _isWorking = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<Gcode> _gcodesQueue = new();
        public ObservableCollection<Gcode> GcodesQueue
        {
            get => _gcodesQueue;
            set
            {
                if (_gcodesQueue == value) return;
                _gcodesQueue = value;
                OnPropertyChanged();

            }
        }

        ObservableCollection<File3d> _files = new();
        public ObservableCollection<File3d> Files
        {
            get => _files;
            set
            {
                if (_files != value)
                {
                    _files = value;
                    OnPropertyChanged();
                }
            }
        }

        bool _preferValuesInCommentsFromKnownSlicers = true;
        public bool PreferValuesInCommentsFromKnownSlicers
        {
            get => _preferValuesInCommentsFromKnownSlicers;
            set
            {
                if (value == _preferValuesInCommentsFromKnownSlicers)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeParser_PreferValuesInCommentsFromKnownSlicers, value);
                }
                _preferValuesInCommentsFromKnownSlicers = value;
                OnPropertyChanged();
            }
        }

        SlicerPrinterConfiguration _printerConfig;
        public SlicerPrinterConfiguration PrinterConfig
        {
            get => _printerConfig;
            set
            {
                if (value == _printerConfig)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeParser_PrinterConfig, value);
                }
                _printerConfig = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<SlicerPrinterConfiguration> _printerConfigs;
        public ObservableCollection<SlicerPrinterConfiguration> PrinterConfigs
        {
            get => _printerConfigs;
            set
            {
                if (value == _printerConfigs)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeParser_PrinterConfigs, value);
                }
                _printerConfigs = value;
                OnPropertyChanged();
            }
        }

        float _aMax_xy = 1000;
        public float AMax_xy
        {
            get => _aMax_xy;
            set
            {
                if (value == _aMax_xy)
                    return;
                _aMax_xy = value;
                OnPropertyChanged();
            }
        }

        float _aMax_z = 1000;
        public float AMax_z
        {
            get => _aMax_z;
            set
            {
                if (value == _aMax_z)
                    return;
                _aMax_z = value;
                OnPropertyChanged();
            }
        }

        float _aMax_e = 5000;
        public float AMax_e
        {
            get => _aMax_e;
            set
            {
                if (value == _aMax_e)
                    return;
                _aMax_e = value;
                OnPropertyChanged();
            }
        }

        float _aMax_eExtrude = 1250;
        public float AMax_eExtrude
        {
            get => _aMax_eExtrude;
            set
            {
                if (value == _aMax_eExtrude)
                    return;
                _aMax_eExtrude = value;
                OnPropertyChanged();
            }
        }

        float _aMax_eRetract = 1250;
        public float AMax_eRetract
        {
            get => _aMax_eRetract;
            set
            {
                if (value == _aMax_eRetract)
                    return;
                _aMax_eRetract = value;
                OnPropertyChanged();
            }
        }

        float _printDurationCorrection = 1;
        public float PrintDurationCorrection
        {
            get => _printDurationCorrection;
            set
            {
                if (value == _printDurationCorrection)
                    return;
                _printDurationCorrection = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Calculation
        Calculation3d _calculation;
        public Calculation3d Calculation
        {
            get => _calculation;
            set
            {
                if (_calculation == value) return;
                _calculation = value;
                if (_calculation != SharedCalculatorInstance.Calculation)
                    SharedCalculatorInstance.Calculation = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<Calculation3d> _calculations = new();
        public ObservableCollection<Calculation3d> Calculations
        {
            get => _calculations;
            set
            {
                if (_calculations == value) return;
                _calculations = value;
                SharedCalculatorInstance.Calculations = _calculations;
                OnPropertyChanged();

            }
        }

        double? _totalPrice = 0;
        public double? TotalPrice
        {
            get => _totalPrice;
            set
            {
                if (_totalPrice == value) return;
                _totalPrice = value;
                OnPropertyChanged();
            }
        }
        /*
        public double TotalPrice
        {
            get
            {
                return Calculations.Sum(calc => calc.TotalCosts);
            }
        }
        
        public double TotalPrintTime
        {
            get
            {
                return Calculations.Sum(calc => calc.TotalPrintTime);
            }
        }*/
        double? _totalPrintTime = 0;
        public double? TotalPrintTime
        {
            get => _totalPrintTime;
            set
            {
                if (_totalPrintTime == value) return;
                _totalPrintTime = value;
                OnPropertyChanged();
            }
        }

        bool _allCalcsSelected = false;
        public bool AllCalcsSelected
        {
            get => _allCalcsSelected;
            set
            {
                if (_allCalcsSelected == value)
                    return;
                _allCalcsSelected = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region CalculationViews
        public ICollectionView CalculationViews
        {
            get => _CalculationViews;
            set
            {
                if (_CalculationViews != value)
                {
                    _CalculationViews = value;
                    OnPropertyChanged();
                }
            }
        }
        ICollectionView _CalculationViews;

        CalculationViewInfo _selectedCalculationView;
        public CalculationViewInfo SelectedCalculationView
        {
            get => _selectedCalculationView;
            set
            {
                if (_selectedCalculationView != value)
                {
                    _selectedCalculationView = value;
                    OnPropertyChanged();
                }
            }
        }

        IList _selectedCalculationsView = new ArrayList();
        public IList SelectedCalculationsView
        {
            get => _selectedCalculationsView;
            set
            {
                if (Equals(value, _selectedCalculationsView))
                    return;

                _selectedCalculationsView = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Exporter

        bool _writeToTemplate;
        public bool WriteToTemplate
        {
            get => _writeToTemplate;
            set
            {
                if (value == _writeToTemplate)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.ExporterExcel_WriteToTemplate, value);
                }
                _writeToTemplate = value;
                OnPropertyChanged();
            }
        }

        bool _addCompanyInfo = false;
        public bool AddCompanyInfo
        {
            get => _addCompanyInfo;
            set
            {
                if (_addCompanyInfo == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddCompanyInfo, value);
                }
                _addCompanyInfo = value;
                OnPropertyChanged();
            }
        }

        bool _addLogo = false;
        public bool AddLogo
        {
            get => _addLogo;
            set
            {
                if (_addLogo == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddLogo, value);
                }
                _addLogo = value;
                OnPropertyChanged();
            }
        }

        bool _addVatId = false;
        public bool AddVatId
        {
            get => _addVatId;
            set
            {
                if (_addVatId == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddVatId, value);
                }
                _addVatId = value;
                OnPropertyChanged();
            }
        }

        bool _addPhoneNumber = false;
        public bool AddPhoneNumber
        {
            get => _addPhoneNumber;
            set
            {
                if (_addPhoneNumber == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddPhoneNumber, value);
                }
                _addPhoneNumber = value;
                OnPropertyChanged();
            }
        }

        bool _addFaxNumber = false;
        public bool AddFaxNumber
        {
            get => _addFaxNumber;
            set
            {
                if (_addFaxNumber == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddFaxNumber, value);
                }
                _addFaxNumber = value;
                OnPropertyChanged();
            }
        }

        bool _addEmail = false;
        public bool AddEmail
        {
            get => _addEmail;
            set
            {
                if (_addEmail == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddEmail, value);
                }
                _addEmail = value;
                OnPropertyChanged();
            }
        }

        bool _addWebsite = false;
        public bool AddWebsite
        {
            get => _addWebsite;
            set
            {
                if (_addWebsite == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddWebsite, value);
                }
                _addWebsite = value;
                OnPropertyChanged();
            }
        }

        bool _addCustomer = false;
        public bool AddCustomer
        {
            get => _addCustomer;
            set
            {
                if (_addCustomer == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddCustomer, value);
                }
                _addCustomer = value;
                OnPropertyChanged();
            }
        }

        bool _addDate = false;
        public bool AddDate
        {
            get => _addDate;
            set
            {
                if (_addDate == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddDate, value);
                }
                _addDate = value;
                OnPropertyChanged();
            }
        }

        bool _addDetailedCostBreakdown = false;
        public bool AddDetailedCostBreakdown
        {
            get => _addDetailedCostBreakdown;
            set
            {
                if (_addDetailedCostBreakdown == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddDetailedCostBreakdown, value);
                }
                _addDetailedCostBreakdown = value;
                OnPropertyChanged();
            }
        }

        bool _addFileList = false;
        public bool AddFileList
        {
            get => _addFileList;
            set
            {
                if (_addFileList == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddFileList, value);
                }
                _addFileList = value;
                OnPropertyChanged();
            }
        }

        bool _addAttributionLineToExportedFile = true;
        public bool AddAttributionLineToExportedFile
        {
            get => _addAttributionLineToExportedFile;
            set
            {
                if (_addAttributionLineToExportedFile == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddAttributionLine, value);
                }
                _addAttributionLineToExportedFile = value;
                OnPropertyChanged();
            }
        }

        bool _showMarginOnCustomerExports = false;
        public bool ShowMarginOnCustomerExports
        {
            get => _showMarginOnCustomerExports;
            set
            {
                if (_showMarginOnCustomerExports == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_ShowMarginOnCustomerExports, value);
                }
                _showMarginOnCustomerExports = value;
                OnPropertyChanged();
            }
        }

        bool _addChart = false;
        public bool AddChart
        {
            get => _addChart;
            set
            {
                if (_addChart == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddChart, value);
                }
                _addChart = value;
                OnPropertyChanged();
            }
        }
        DateTime _date = DateTime.Now;
        public DateTime Date
        {
            get => _date;
            set
            {
                if (value == _date)
                    return;
                _date = value;
                OnPropertyChanged();
            }
        }

        #region CompanyInfos
        string _companyName = string.Empty;
        public string CompanyName
        {
            get => _companyName;
            set
            {
                if (value == _companyName)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Name, value);
                }
                _companyName = value;
                OnPropertyChanged();
            }
        }

        string _companyAddress = string.Empty;
        public string CompanyAddress
        {
            get => _companyAddress;
            set
            {
                if (value == _companyAddress)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Address, value);
                }
                _companyAddress = value;
                OnPropertyChanged();
            }
        }

        string _companyCity = string.Empty;
        public string CompanyCity
        {
            get => _companyCity;
            set
            {
                if (value == _companyCity)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_City, value);
                }
                _companyCity = value;
                OnPropertyChanged();
            }
        }

        string _companyZipCode = string.Empty;
        public string CompanyZipCode
        {
            get => _companyZipCode;
            set
            {
                if (value == _companyZipCode)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_ZipCode, value);
                }
                _companyZipCode = value;
                OnPropertyChanged();
            }
        }

        string _companyCountry = string.Empty;
        public string CompanyCountry
        {
            get => _companyCountry;
            set
            {
                if (value == _companyCountry)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Country, value);
                }
                _companyCountry = value;
                OnPropertyChanged();
            }
        }

        string _companyVatId = string.Empty;
        public string CompanyVatId
        {
            get => _companyVatId;
            set
            {
                if (value == _companyVatId)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_VatId, value);
                }
                _companyVatId = value;
                OnPropertyChanged();
            }
        }
        string _companyPhoneNumber = string.Empty;
        public string CompanyPhoneNumber
        {
            get => _companyPhoneNumber;
            set
            {
                if (value == _companyPhoneNumber)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Phone, value);
                }
                _companyPhoneNumber = value;
                OnPropertyChanged();
            }
        }

        string _companyFaxNumber = string.Empty;
        public string CompanyFaxNumber
        {
            get => _companyFaxNumber;
            set
            {
                if (value == _companyFaxNumber)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Fax, value);
                }
                _companyFaxNumber = value;
                OnPropertyChanged();
            }
        }

        string _companyWebsite = string.Empty;
        public string CompanyWebsite
        {
            get => _companyWebsite;
            set
            {
                if (value == _companyWebsite)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Website, value);
                }
                _companyWebsite = value;
                OnPropertyChanged();
            }
        }

        string _companyEmail = string.Empty;
        public string CompanyEmail
        {
            get => _companyEmail;
            set
            {
                if (value == _companyEmail)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Email, value);
                }
                _companyEmail = value;
                OnPropertyChanged();
            }
        }

        string _companyLogoPath = string.Empty;
        public string CompanyLogoPath
        {
            get => _companyLogoPath;
            set
            {
                if (value == _companyLogoPath)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_LogoPath, value);
                }
                _companyLogoPath = value;
                OnPropertyChanged();
            }
        }

        byte[] _companyLogo = new byte[0];
        public byte[] CompanyLogo
        {
            get => _companyLogo;
            set
            {
                if (value == _companyLogo)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Logo, value);
                }
                _companyLogo = value;
                OnPropertyChanged();
            }
        }

        int _companyLogoWidth = 250;
        public int CompanyLogoWidth
        {
            get => _companyLogoWidth;
            set
            {
                if (value == _companyLogoWidth)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_LogoWidth, value);
                }
                _companyLogoWidth = value;
                OnPropertyChanged();
            }
        }
        #endregion
        #endregion

        #endregion

        #region PrintServer
        public bool CanBeSaved
        {
            get => Calculation != null;
        }
        public bool CanSendGcode
        {
            get => (Gcode != null) && ((RepetierServerPro != null && RepetierServerPro.IsReady) || (OctoPrint != null && OctoPrint.IsReady));
        }

        #region OctoPrint
        bool _octoPrintValid = false;
        public bool OctoPrintValid
        {
            get => _octoPrintValid;
            set
            {
                if (_octoPrintValid == value)
                    return;
                _octoPrintValid = value;
                OnPropertyChanged();
            }
        }

        bool _showOctoPrintFunctions = true;
        public bool ShowOctoPrintFunctions
        {
            get => _showOctoPrintFunctions;
            set
            {
                if (_showOctoPrintFunctions == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_ShowFunctions, value);
                }

                _showOctoPrintFunctions = value;
                OnPropertyChanged();
            }
        }

        OctoPrintClient _octoPrint;
        public OctoPrintClient OctoPrint
        {
            get => _octoPrint;
            set
            {
                if (_octoPrint != value)
                {
                    _octoPrint = value;
                    OnPropertyChanged();
                }
            }
        }

        #endregion

        #region RepetierServerPro

        string _repetierServerCurrentPrinter = "";
        public string RepetierServerCurrentPrinter
        {
            get => _repetierServerCurrentPrinter;
            set
            {
                if (_repetierServerCurrentPrinter == value)
                    return;
                _repetierServerCurrentPrinter = value;
                OnPropertyChanged();
            }
        }

        bool _repetierServerProValid = false;
        public bool RepetierServerProValid
        {
            get => _repetierServerProValid;
            set
            {
                if (_repetierServerProValid == value)
                    return;
                _repetierServerProValid = value;
                OnPropertyChanged();
            }
        }

        bool _showRepetierServerProFunctions = true;
        public bool ShowRepetierServerProFunctions
        {
            get => _showRepetierServerProFunctions;
            set
            {
                if (_showRepetierServerProFunctions == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.RepetierServerPro_ShowFunctions, value);
                }

                _showRepetierServerProFunctions = value;
                OnPropertyChanged();
            }
        }

        RepetierClient _repetierServerPro;
        public RepetierClient RepetierServerPro
        {
            get => _repetierServerPro;
            set
            {
                if (_repetierServerPro != value)
                {
                    _repetierServerPro = value;
                    OnPropertyChanged();
                }
            }
        }
        #endregion

        #endregion

        #region Session
        ObservableCollection<DashboardTabContentType> _tabs = new();
        public ObservableCollection<DashboardTabContentType> Tabs
        {
            get => _tabs;
            set
            {
                if (_tabs == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Dashboard_Tabs, value);
                }
                _tabs = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Search
        string _searchCalculation = string.Empty;
        public string SearchCalculation
        {
            get => _searchCalculation;
            set
            {
                if (_searchCalculation != value)
                {
                    _searchCalculation = value;

                    CalculationViews.Refresh();

                    ICollectionView view = CollectionViewSource.GetDefaultView(CalculationViews);
                    IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
                    view.Filter = o =>
                    {
                        CalculationViewInfo p = o as CalculationViewInfo;
                        string[] patterns = _searchCalculation.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                        if (patterns.Length == 1 || patterns.Length == 0)
                            return p.Name.ToLower().Contains(_searchCalculation.ToLower());
                        else
                        {
                            return patterns.Any(p.Name.ToLower().Contains) || patterns.Any(p.Calculation.Name.ToLower().Contains);
                        }
                    };
                    OnPropertyChanged();
                }
            }
        }

        string _searchStlFiles = string.Empty;
        public string SearchStlFiles
        {
            get => _searchStlFiles;
            set
            {
                if (_searchStlFiles != value)
                {
                    _searchStlFiles = value;

                    ICollectionView view = CollectionViewSource.GetDefaultView(StlFiles);
                    IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
                    view.Filter = o =>
                    {
                        Stl m = o as Stl;
                        return m.FileName.Contains(_searchStlFiles) || m.StlFilePath.Contains(_searchStlFiles) || Regex.IsMatch(m.FileName, _searchGCodeFiles, RegexOptions.IgnoreCase);
                    };

                    OnPropertyChanged();
                }
            }
        }

        string _searchGCodeFiles = string.Empty;
        public string SearchGCodeFiles
        {
            get => _searchGCodeFiles;
            set
            {
                if (_searchGCodeFiles != value)
                {
                    _searchGCodeFiles = value;

                    ICollectionView view = CollectionViewSource.GetDefaultView(Gcodes);
                    IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
                    view.Filter = o =>
                    {
                        Gcode gc = o as Gcode;
                        return gc.FileName.Contains(_searchGCodeFiles) || gc.FilePath.Contains(_searchGCodeFiles) || Regex.IsMatch(gc.FileName, _searchGCodeFiles, RegexOptions.IgnoreCase);
                    };
                    OnPropertyChanged();
                }
            }
        }
        #endregion

        #region Settings
        bool _reloadCalculationsOnStartup = true;
        public bool ReloadCalculationsOnStartup
        {
            get => _reloadCalculationsOnStartup;
            set
            {
                if (_reloadCalculationsOnStartup == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ReloadCalculationsOnStartup, value);
                }

                _reloadCalculationsOnStartup = value;
                OnPropertyChanged();
            }
        }

        bool _setLoadedCalculationAsSelected = true;
        public bool SetLoadedCalculationAsSelected
        {
            get => _setLoadedCalculationAsSelected;
            set
            {
                if (_setLoadedCalculationAsSelected == value) return;
                _setLoadedCalculationAsSelected = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_SetLoadedCalculationAsSelected, value);
                }
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor, LoadSettings
        public DashboardHostViewModel(IDialogCoordinator dialogCoordinator)
        {
            try
            {
                IsLicenseValid = LicenseManager.LicensesIsValid;
                LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

                SharedCalculatorInstance.AutoBackupOnChange = true;
                SharedCalculatorInstance.BackupPath = Path.Combine(SettingsManager.GetSettingsLocation(), "calculations.xml");

                //SharedCalculatorInstance.OnCalculationsChanged += SharedCalculatorInstance_OnCalculationsChanged;
                //SharedCalculatorInstance.OnSelectedCalculationChanged += SharedCalculatorInstance_OnSelectedCalculationChanged;

                SharedCalculatorInstance.OnGcodesChanged += SharedCalculatorInstance_OnGcodesChanged;
                SharedCalculatorInstance.OnSelectedGcodeChanged += SharedCalculatorInstance_OnSelectedGcodeChanged;

                SharedCalculatorInstance.OnStlsChanged += SharedCalculatorInstance_OnStlsChanged;
                SharedCalculatorInstance.OnSelectedStlChanged += SharedCalculatorInstance_OnSelectedStlChanged;

                //LoadDefaults();
                RegisterMessages();
                SubscribeEvents();

                _dialogCoordinator = dialogCoordinator;
                InterTabClient = new DragablzInterTabClient(ApplicationName.Dashboard);
                InterLayoutClient = new DragablzInterLayoutClient(ApplicationName.Dashboard);
                //InterLayoutClient = new DefaultInterLayoutClient();

                if (Tabs == null || Tabs.Count == 0)
                {
                    TabItems = new ObservableCollection<DragablzTabItem>
                    {
                        new DragablzTabItem(Strings.Calculator, new DashboardCalculatorView(DashboardTabContentType.Calculator), _tabId),
                        new DragablzTabItem(Strings.STLViewer, new DashboardStlViewerView(DashboardTabContentType.StlViewer), _tabId),
                        new DragablzTabItem(Strings.GcodeViewer, new DashboardGcodeViewerView(DashboardTabContentType.GcodeViewer), _tabId),
                    };
                }
                else
                {
                    TabItems = new ObservableCollection<DragablzTabItem>();
                    foreach (var type in Tabs)
                    {
                        switch (type)
                        {
                            case DashboardTabContentType.Calculator:
                                TabItems.Add(
                                    new DragablzTabItem(Strings.Calculator, new DashboardCalculatorView(DashboardTabContentType.Calculator), _tabId)
                                    );
                                break;
                            case DashboardTabContentType.StlViewer:
                                TabItems.Add(
                                    new DragablzTabItem(Strings.STLViewer, new DashboardStlViewerView(DashboardTabContentType.StlViewer), _tabId)
                                    );
                                break;
                            case DashboardTabContentType.GcodeViewer:
                                TabItems.Add(
                                    new DragablzTabItem(Strings.GcodeViewer, new DashboardGcodeViewerView(DashboardTabContentType.GcodeViewer), _tabId)
                                    );
                                break;
                            case DashboardTabContentType.GcodeEditor:
                                TabItems.Add(
                                    new DragablzTabItem(Strings.GcodeCodeLineEditor, new DashboardGcodeEditorView(DashboardTabContentType.GcodeEditor), _tabId)
                                    );
                                break;
                            default:
                                break;
                        }
                    }
                }
                Tabs.CollectionChanged += Tabs_CollectionChanged;
                TabItems.CollectionChanged += TabItems_CollectionChanged;
                if (TabItems.Count > 0)
                {
                    RefreshTabs();
                }

                InitRepetierServerPro();
                InitOctoPrint();

                //Calculation = SharedCalculatorInstance.Calculation;
                //Calculations.CollectionChanged += Calculations_CollectionChanged;

                Gcode = SharedCalculatorInstance.Gcode;
                Gcodes.CollectionChanged += Gcodes_CollectionChanged;

                StlFile = SharedCalculatorInstance.StlFile;
                StlFiles.CollectionChanged += StlFiles_CollectionChanged;

                /*
                if (ReloadCalculationsOnStartup)
                {
                    try
                    {
                        string filePath = Path.Combine(SettingsManager.GetSettingsLocation(), "calculations.xml");
                        SharedCalculatorInstance.LoadLastSessionCalculations(filePath);
                    }
                    catch (Exception exc)
                    {
                        LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        EventManager.Instance.LogError(exc);
                    }
                }
                */
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        void TabItems_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (IsLoading) return;
            try
            {
                Tabs.Clear();
                foreach (var tab in TabItems)
                {
                    switch (tab.View)
                    {
                        case DashboardCalculatorView c1:
                            Tabs.Add(DashboardTabContentType.Calculator);
                            break;
                        case DashboardGcodeEditorView c2:
                            Tabs.Add(DashboardTabContentType.GcodeEditor);
                            break;
                        case DashboardGcodeViewerView c3:
                            Tabs.Add(DashboardTabContentType.GcodeViewer);
                            break;
                        case DashboardStlViewerView c4:
                            Tabs.Add(DashboardTabContentType.StlViewer);
                            break;
                        default:
                            break;
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        void Tabs_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Dashboard_Tabs, Tabs);
        }

        void RegisterMessages()
        {
            WeakReferenceMessenger.Default.Register<DashboardHostViewModel, GcodesChangedMessage>(this, static (r, m) => r.GcodesChangedAction(m));
            WeakReferenceMessenger.Default.Register<DashboardHostViewModel, CalculationsChangedMessage>(this, static (r, m) => r.CalculationsChangedAction(m));
            WeakReferenceMessenger.Default.Register<DashboardHostViewModel, SettingsChangedEventArgs>(this, static (r, m) => r.SettingsChangedAction(m));
        }

        void SubscribeEvents()
        {
            DatabaseHandler.Instance.CalculationsChanged += Instance_CalculationsChanged;
        }

        private void Instance_CalculationsChanged(object sender, AndreasReitberger.Models.Database.Events.CalculationChangedDatabaseEventArgs e)
        {
            if (!IsLoading)
            {
                _ = Task.Run(async () => await LoadCalculationsAction());
            }
        }
        #endregion

        #region Messages
        void SettingsChangedAction(SettingsChangedEventArgs msg)
        {
            if (msg != null)
            {

            }
        }
        void GcodesChangedAction(GcodesChangedMessage msg)
        {
            if (msg != null)
            {
                if (msg.Gcode == null) return;
                switch (msg.Action)
                {
                    case MessagingAction.Add:

                        break;
                    case MessagingAction.Remove:
                        var gcode = Gcodes.FirstOrDefault(gc => gc.Id == msg.Gcode.Id);
                        if (gcode != null)
                        {
                            Gcodes.Remove(gcode);
                        }
                        break;
                    case MessagingAction.Invalidate:
                        break;
                    default:
                        break;
                }
            }
        }
        void CalculationsChangedAction(CalculationsChangedMessage msg)
        {
            if (msg != null)
            {
                if (msg.Calculation == null) return;
                switch (msg.Action)
                {
                    case MessagingAction.Add:
                        if (!Calculations.Contains(msg.Calculation))
                            Calculations.Add(msg.Calculation);
                        break;
                    case MessagingAction.Remove:
                        var calculation = Calculations.FirstOrDefault(calc => calc.Id == msg.Calculation.Id);
                        if (calculation != null)
                        {
                            Calculations.Remove(calculation);
                        }
                        break;
                    case MessagingAction.Invalidate:
                        CreateCalculationViewInfos();
                        break;
                    default:
                        break;
                }
            }
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            DispatchManager.UpdateUIThreadSave(() => IsLicenseValid = e.IsLicenseValid);
        }

        void OnProgressUpdateAction(int progress)
        {
            DispatchManager.UpdateUIThreadSave(() => Progress = progress);
        }

        void Gcodes_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(Gcodes));
            try
            {
                if (e != null)
                {
                    switch (e.Action)
                    {
                        case NotifyCollectionChangedAction.Add:
                            foreach (var item in e?.NewItems)
                            {
                                Gcode newItem = (Gcode)item;
                                if (newItem == null)
                                    continue;
                                SharedCalculatorInstance.AddGcode(newItem);
                                //WeakReferenceMessenger.Default.Send(new GcodesChangedMessage() { Gcode = newItem, Action = MessagingAction.Add });
                            }

                            break;
                        case NotifyCollectionChangedAction.Remove:
                            foreach (var item in e?.OldItems)
                            {
                                Gcode newItem = (Gcode)item;
                                if (newItem == null)
                                    continue;
                                SharedCalculatorInstance.RemoveGcode(newItem);
                                //WeakReferenceMessenger.Default.Send(new GcodesChangedMessage() { Gcode = newItem, Action = MessagingAction.Remove });
                            }
                            break;
                        case NotifyCollectionChangedAction.Replace:
                            break;
                        case NotifyCollectionChangedAction.Move:
                            break;
                        case NotifyCollectionChangedAction.Reset:
                            SharedCalculatorInstance.Gcodes.Clear();
                            break;
                        default:
                            break;
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        void StlFiles_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(StlFiles));
            try
            {
                if (e != null)
                {
                    switch (e.Action)
                    {
                        case NotifyCollectionChangedAction.Add:
                            foreach (var item in e?.NewItems)
                            {
                                Stl newItem = (Stl)item;
                                if (newItem == null)
                                    continue;
                                SharedCalculatorInstance.AddStl(newItem);
                                //WeakReferenceMessenger.Default.Send(new GcodesChangedMessage() { Gcode = newItem, Action = MessagingAction.Add });
                            }

                            break;
                        case NotifyCollectionChangedAction.Remove:
                            foreach (var item in e?.OldItems)
                            {
                                Stl newItem = (Stl)item;
                                if (newItem == null)
                                    continue;
                                SharedCalculatorInstance.RemoveStl(newItem);
                                //WeakReferenceMessenger.Default.Send(new GcodesChangedMessage() { Gcode = newItem, Action = MessagingAction.Remove });
                            }
                            break;
                        case NotifyCollectionChangedAction.Replace:
                            break;
                        case NotifyCollectionChangedAction.Move:
                            break;
                        case NotifyCollectionChangedAction.Reset:
                            SharedCalculatorInstance.StlFiles.Clear();
                            break;
                        default:
                            break;
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #region SharedInstance

        void SharedCalculatorInstance_OnSelectedCalculationChanged(object sender, Models.Events.CalculationChangedEventArgs e)
        {
            if (e != null)
            {
                DispatchManager.UpdateUIThreadSave(() => Calculation = e.NewCalculation);
            }
        }
        void SharedCalculatorInstance_OnCalculationsChanged(object sender, Models.Events.CalculationsChangedEventArgs e)
        {
            if (e != null)
            {
                switch (e.Action)
                {
                    case NotifyCollectionChangedAction.Add:
                        if (e.NewItems != null)
                        {
                            foreach (Calculation3d calc in e.NewItems)
                            {
                                // Check if item has not been added already
                                var item = Calculations.FirstOrDefault(c => c.Id == calc.Id);
                                if (item != null) continue;
                                Calculations.Add(calc);
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Remove:
                        if (e.OldItems != null)
                        {
                            foreach (Calculation3d calc in e.OldItems)
                            {
                                var item = Calculations.FirstOrDefault(c => c.Id == calc.Id);
                                if (item == null) continue;
                                Calculations.Remove(item);
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Replace:
                        break;
                    case NotifyCollectionChangedAction.Move:
                        break;
                    case NotifyCollectionChangedAction.Reset:
                        Calculations.Clear();
                        break;
                    default:
                        break;
                }

                // Update labels
                TotalPrice = Calculations?.Sum(calc => calc.TotalCosts);
                TotalPrintTime = Calculations?.Sum(calc => calc.TotalPrintTime);
            }
        }

        void SharedCalculatorInstance_OnSelectedGcodeChanged(object sender, Models.Events.GcodeChangedEventArgs e)
        {
            if (e != null)
            {
                DispatchManager.UpdateUIThreadSave(() => Gcode = e.NewGcode);
            }
        }
        void SharedCalculatorInstance_OnGcodesChanged(object sender, Models.Events.GcodesChangedEventArgs e)
        {
            if (e != null)
            {
                switch (e.Action)
                {
                    case NotifyCollectionChangedAction.Add:
                        if (e.NewItems != null)
                        {
                            foreach (Gcode gc in e.NewItems)
                            {
                                // Check if item has not been added already
                                var item = Gcodes.FirstOrDefault(c => c.Id == gc.Id);
                                if (item != null) continue;
                                Gcodes.Add(gc);
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Remove:
                        if (e.OldItems != null)
                        {
                            foreach (Gcode gc in e.OldItems)
                            {
                                var item = Gcodes.FirstOrDefault(c => c.Id == gc.Id);
                                if (item == null) continue;
                                Gcodes.Remove(item);
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Replace:
                        break;
                    case NotifyCollectionChangedAction.Move:
                        break;
                    case NotifyCollectionChangedAction.Reset:
                        Gcodes.Clear();
                        break;
                    default:
                        break;
                }
            }
        }

        void SharedCalculatorInstance_OnSelectedStlChanged(object sender, StlChangedEventArgs e)
        {
            if (e != null)
            {
                DispatchManager.UpdateUIThreadSave(() => StlFile = e.NewStl);
            }
        }
        void SharedCalculatorInstance_OnStlsChanged(object sender, StlsChangedEventArgs e)
        {
            if (e != null)
            {
                switch (e.Action)
                {
                    case NotifyCollectionChangedAction.Add:
                        if (e.NewItems != null)
                        {
                            foreach (Stl file in e.NewItems)
                            {
                                // Check if item has not been added already
                                var item = StlFiles.FirstOrDefault(c => c.Id == file.Id);
                                if (item != null) continue;
                                StlFiles.Add(file);
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Remove:
                        if (e.OldItems != null)
                        {
                            foreach (Stl file in e.OldItems)
                            {
                                var item = StlFiles.FirstOrDefault(f => f.Id == file.Id);
                                if (item == null) continue;
                                StlFiles.Remove(item);
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Replace:
                        break;
                    case NotifyCollectionChangedAction.Move:
                        break;
                    case NotifyCollectionChangedAction.Reset:
                        StlFiles.Clear();
                        break;
                    default:
                        break;
                }
            }
        }

        #endregion

        #endregion

        #region Commands

        #region Database
        public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        async Task LoadDatabaseSettingsAction()
        {
            try
            {
#if PERFORMANCECHECK
                string name = nameof(LoadDatabaseSettingsAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                List<Task> tasks = new()
                {
                    LoadCalculationsAction(),
                };
                await Task.WhenAll(tasks);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.Dashboard_Tabs,
                        ApplicationSettingsKey.Calculation_SelectedInfoTab,

                        ApplicationSettingsKey.General_SetLoadedCalculationAsSelected,
                        ApplicationSettingsKey.Calculation_ReloadCalculationsOnStartup,

                        ApplicationSettingsKey.AdvancedViewer_ExpandView,
                        ApplicationSettingsKey.AdvancedViewer_ProfileWidth,

                        ApplicationSettingsKey.GcodeParser_PrinterConfigs,
                        ApplicationSettingsKey.GcodeParser_PrinterConfig,
                        ApplicationSettingsKey.GcodeParser_PreferValuesInCommentsFromKnownSlicers,

                        ApplicationSettingsKey.General_SetLoadedCalculationAsSelected,
                        ApplicationSettingsKey.Calculation_ReloadCalculationsOnStartup,

                        ApplicationSettingsKey.OctoPrint_ShowFunctions,
                        ApplicationSettingsKey.RepetierServerPro_ShowFunctions,

                        ApplicationSettingsKey.ExporterExcel_WriteToTemplate,
                        ApplicationSettingsKey.Exporter_AddCompanyInfo,
                        ApplicationSettingsKey.Exporter_AddLogo,
                        ApplicationSettingsKey.Exporter_AddVatId,
                        ApplicationSettingsKey.Exporter_AddPhoneNumber,
                        ApplicationSettingsKey.Exporter_AddFaxNumber,
                        ApplicationSettingsKey.Exporter_AddEmail,
                        ApplicationSettingsKey.Exporter_AddWebsite,
                        ApplicationSettingsKey.Exporter_AddCustomer,
                        ApplicationSettingsKey.Exporter_AddDate,
                        ApplicationSettingsKey.Exporter_AddDetailedCostBreakdown,
                        ApplicationSettingsKey.Exporter_AddFileList,
                        ApplicationSettingsKey.Exporter_AddAttributionLine,
                        ApplicationSettingsKey.Exporter_ShowMarginOnCustomerExports,
                        ApplicationSettingsKey.Exporter_AddChart,

                        ApplicationSettingsKey.Company_Name,
                        ApplicationSettingsKey.Company_Address,
                        ApplicationSettingsKey.Company_City,
                        ApplicationSettingsKey.Company_ZipCode,
                        ApplicationSettingsKey.Company_Country,
                        ApplicationSettingsKey.Company_VatId,
                        ApplicationSettingsKey.Company_Phone,
                        ApplicationSettingsKey.Company_Fax,
                        ApplicationSettingsKey.Company_Website,
                        ApplicationSettingsKey.Company_Email,
                        ApplicationSettingsKey.Company_LogoPath,
                        ApplicationSettingsKey.Company_Logo,
                        ApplicationSettingsKey.Company_LogoWidth,

                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            // General
                            Tabs = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<DashboardTabContentType>>(settings, ApplicationSettingsKey.Dashboard_Tabs, new());
                            SelectedInfoTab = DatabaseHandler.Instance.GetSettingsObject<int>(settings, ApplicationSettingsKey.Calculation_SelectedInfoTab);

                            SetLoadedCalculationAsSelected = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.General_SetLoadedCalculationAsSelected);
                            ReloadCalculationsOnStartup = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ReloadCalculationsOnStartup);

                            PrinterConfigs = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<SlicerPrinterConfiguration>>(settings, ApplicationSettingsKey.GcodeParser_PrinterConfigs, new());
                            PrinterConfig = DatabaseHandler.Instance.GetSettingsObject<SlicerPrinterConfiguration>(settings, ApplicationSettingsKey.GcodeParser_PrinterConfig);
                            PreferValuesInCommentsFromKnownSlicers = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.GcodeParser_PreferValuesInCommentsFromKnownSlicers, true);

                            // View
                            ExpandProfileView = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.AdvancedViewer_ExpandView);
                            _tempProfileWidth = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.AdvancedViewer_ProfileWidth);
                            ProfileWidth = ExpandProfileView ?
                                new GridLength(_tempProfileWidth) :
                                new GridLength(GlobalStaticConfiguration.GcodeMultiParser_WidthCollapsed);

                            // OctoPrint
                            ShowOctoPrintFunctions = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_ShowFunctions, true);
                            // RepetierServer
                            ShowRepetierServerProFunctions = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.RepetierServerPro_ShowFunctions, true);

                            // Exporter
                            WriteToTemplate = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.ExporterExcel_WriteToTemplate, false);
                            AddCompanyInfo = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddCompanyInfo, false);
                            AddLogo = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddLogo, false);
                            AddVatId = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddVatId, false);
                            AddPhoneNumber = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddPhoneNumber, false);
                            AddFaxNumber = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddFaxNumber, false);
                            AddEmail = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddEmail, false);
                            AddWebsite = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddWebsite, false);
                            AddCustomer = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddCustomer, false);
                            AddDate = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddDate, false);
                            AddDetailedCostBreakdown = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddDetailedCostBreakdown, true);
                            AddFileList = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddFileList, true);
                            AddAttributionLineToExportedFile = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddAttributionLine, true);
                            ShowMarginOnCustomerExports = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_ShowMarginOnCustomerExports, false);
                            AddChart = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddChart, true);

                            CompanyName = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Name);
                            CompanyAddress = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Address);
                            CompanyCity = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_City);
                            CompanyZipCode = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_ZipCode);
                            CompanyCountry = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Country);
                            CompanyVatId = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_VatId);
                            CompanyPhoneNumber = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Phone);
                            CompanyFaxNumber = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Fax);
                            CompanyWebsite = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Website);
                            CompanyEmail = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Email);
                            CompanyLogoPath = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_LogoPath);
                            CompanyLogo = DatabaseHandler.Instance.GetSettingsObject<byte[]>(settings, ApplicationSettingsKey.Company_Logo, new byte[0]);
                            CompanyLogoWidth = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Company_LogoWidth, 250);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(DashboardHostViewModel));
                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                            EventManager.Instance.LogError(exc);
                        }
                    });
                });
#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif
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

        public ICommand LoadCalculationsCommand => new RelayCommand(async (p) => await LoadCalculationsAction());
        async Task LoadCalculationsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingCalculations)
                    return;
#if PERFORMANCECHECK
                string name = nameof(LoadCalculationsAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingCalculations = true);
                    List<Calculation3d> calculations = await DatabaseHandler.Instance.GetCalculationsWithChildrenAsync();
                    //var addresses = await DatabaseHandler.Instance.GetAddressesAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Calculations = new ObservableCollection<Calculation3d>(calculations) ?? new();
                        CreateCalculationViewInfos();

                        TotalPrice = Calculations?.Sum(calc => calc.TotalCosts);
                        TotalPrintTime = Calculations?.Sum(calc => calc.TotalPrintTime);
                        IsLoadingCalculations = false;
                    });
                });
#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif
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

        #region ProVersion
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

        #region FileHandling
        public ICommand ReadStlGcodeFileCommand => new RelayCommand(async (p) => await ReadStlGcodeFileAction());
        async Task ReadStlGcodeFileAction()
        {
            try
            {
#if PERFORMANCECHECK
                string name = nameof(ReadStlGcodeFileAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                System.Windows.Forms.OpenFileDialog openFileDialog = new()
                {
                    Filter = StaticStrings.FilterGCodeSTLCalculationFile,
                };
                if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    string filename = openFileDialog.FileName;
                    bool res = await ReadFileInformation(filename);
                    if (res)
                    {
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventFileLoadedForamated, filename));
                    }
                    else
                    {
                        LogHelper.LogWarningThreadSave(logger, string.Format(Strings.EventCouldNotReadFileInformation, filename));
                    }
                }

#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand OnDropStlFileCommand => new RelayCommand(async (p) => await OnDropStlFileAction(p));
        async Task OnDropStlFileAction(object p)
        {
            try
            {
#if PERFORMANCECHECK
                string name = nameof(OnDropStlFileAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                if (p is DragEventArgs args)
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsDragging = false);
                    if (args.Data.GetDataPresent(DataFormats.FileDrop))
                    {
                        string[] files = (string[])args.Data.GetData(DataFormats.FileDrop);
                        if (files.Length > 0)
                        {
                            foreach (string file in files)
                            {
                                try
                                {
                                    _ = await ReadFileInformation(file);
                                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventFileLoadedForamated, file));
                                }
                                catch (Exception exc)
                                {
                                    LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                                    EventManager.Instance.LogError(exc);
                                }

                            }
                            _ = await _dialogCoordinator.ShowMessageAsync(this,
                                Strings.DialogFileLoadedHeadline,
                                Strings.DialogFileLoadedContent
                                );
                        }
                    }
                    args.Handled = true;
                }
#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand OnDragOverCommand => new RelayCommand((p) => OnDragOverAction(p));
        void OnDragOverAction(object p)
        {
            try
            {
                if (p is DragEventArgs args)
                {
                    if (mainDropGrid == null) return;
                    Point ptTargetClient = args.GetPosition(mainDropGrid);

                    if (ptTargetClient.X >= 0 && ptTargetClient.X <= mainDropGrid.ActualWidth
                        && ptTargetClient.Y >= 0 && ptTargetClient.Y <= mainDropGrid.ActualHeight)
                    {
                        args.Handled = true;
                        args.Effects = DragDropEffects.Move;
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand OnDragEnterCommand => new RelayCommand((p) => OnDragEnterAction(p));
        void OnDragEnterAction(object p)
        {
            try
            {
                if (p is DragEventArgs args)
                {
                    IsDragging = true;
                    args.Effects = DragDropEffects.Move;
                    args.Handled = true;
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        public ICommand OnDragLeaveCommand => new RelayCommand((p) => OnDragLeaveAction(p));
        void OnDragLeaveAction(object p)
        {
            try
            {
                if (p is DragEventArgs args)
                {
                    IsDragging = false;
                    args.Effects = DragDropEffects.None;
                    args.Handled = true;
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand ParseMultipleGcodesCommand => new RelayCommand(async (p) => await ParseMultipleGcodesAction());
        async Task ParseMultipleGcodesAction()
        {
            try
            {
#if PERFORMANCECHECK
                string name = nameof(ParseMultipleGcodesAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                if (PrinterConfig == null)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogSlicerPrinterConfigIsMissingHeadline,
                        Strings.DialogSlicerPrinterConfigIsMissingContent,
                        MessageDialogStyle.AffirmativeAndNegative,
                        new MetroDialogSettings()
                        {
                            AffirmativeButtonText = Strings.GoToSettings,
                            NegativeButtonText = Strings.Cancel,
                        });
                    if (res == MessageDialogResult.Affirmative)
                    {
                        EventSystem.RedirectToSettings(SettingsViewName.Gcode);
                    }
                    return;
                }
                else
                {
                    ObservableCollection<Gcode> _files = new();
                    System.Windows.Forms.OpenFileDialog openFileDialog = new()
                    {
                        Filter = StaticStrings.FilterGCodeFile,
                        Multiselect = true,
                    };
                    cts = new CancellationTokenSource();
                    if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        // Split lists in small sizes
                        Progress<int> overallProg = new(percent => OnProgressUpdateAction(percent));
                        List<List<string>> filesList = CollectionHelper.Split(openFileDialog.FileNames.ToList(), 4).ToList();
                        await ParseGcodeFiles(filesList, overallProg);
                    }
                }
#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand CancelGcodeAnalyseCommand => new RelayCommand((p) => CancelGcodeAnalyseAction());
        void CancelGcodeAnalyseAction()
        {
            try
            {
                cts?.Cancel();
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

        #region Settings
        public ICommand ShowQuickSettingsCommand => new RelayCommand(async (p) => await ShowQuickSettingsAction());
        async Task ShowQuickSettingsAction()
        {
            try
            {
                ChildWindow _childWindow = new()
                {
                    Title = Strings.Settings,
                    AllowMove = true,
                    ShowCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                QuickSettingsDialogViewModel viewModel = new(instance =>
                {
                    _ = _childWindow.Close();
                    WeakReferenceMessenger.Default.Send(new SettingsChangedEventArgs());
                    //LoadSettings();
                }, instance =>
                {
                    _childWindow.Close();
                    WeakReferenceMessenger.Default.Send(new SettingsChangedEventArgs());
                    //LoadSettings();
                },
                    _dialogCoordinator
                );
                _childWindow.Content = new QuickSettingsDialogView()
                {
                    DataContext = viewModel
                };
                await ChildWindowManager.ShowChildWindowAsync(Application.Current.MainWindow, _childWindow);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #region TabControl
        public ICommand AddTabCommand => new RelayCommand(async (p) => await AddTabAction());

        async Task AddTabAction()
        {
            try
            {
#if PERFORMANCECHECK
                string name = nameof(AddTabAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                _tabId++;
                CustomDialog _dialog = new() { Title = Strings.NewTab };
                DashboardSelectTabContentDialogViewModel viewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    DragablzTabItem? item = TabItems?.FirstOrDefault(i => i.Header == instance.TabContent.ToString());
                    if (item == null)
                    {
                        UserControl view = null;
                        switch (instance.TabContent)
                        {
                            case DashboardTabContentType.Calculator:
                                view = new DashboardCalculatorView(instance.TabContent);
                                if (view != null)
                                {
                                    await ((DashboardCalculatorView)view).OnViewVisibleAsync();
                                }
                                break;
                            case DashboardTabContentType.StlViewer:
                                view = new DashboardStlViewerView(instance.TabContent);
                                if (view != null)
                                {
                                    await ((DashboardStlViewerView)view).OnViewVisibleAsync();
                                }
                                break;
                            case DashboardTabContentType.GcodeViewer:
                                view = new DashboardGcodeViewerView(instance.TabContent);
                                if (view != null)
                                {
                                    ((DashboardGcodeViewerView)view).OnViewVisible();
                                }
                                break;
                            case DashboardTabContentType.GcodeEditor:
                                view = new DashboardGcodeEditorView(instance.TabContent);
                                if (view != null)
                                {
                                    await ((DashboardGcodeEditorView)view).OnViewVisibleAsync();
                                }
                                break;
                            default:
                                view = new DashboardCalculatorView(instance.TabContent);
                                if (view != null)
                                {
                                    await ((DashboardCalculatorView)view).OnViewVisibleAsync();
                                }
                                break;
                        }
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            if (view != null)
                            {
                                TabItems.Add(new DragablzTabItem(GetLocalizedTabName(instance.TabContent), view, _tabId));
                            }
                            SelectedTabIndex = TabItems.Count - 1;
                        });
                    }
                    else
                    {
                        await DispatchManager.UpdateUIThreadSaveAsync(() => SelectedTabIndex = TabItems.IndexOf(item));
                    }
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , _dialogCoordinator
                );

                _dialog.Content = new DashboardSelectTabDialogView()
                {
                    DataContext = viewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif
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
                ((args.DragablzItem.Content as DragablzTabItem)?.View as RepetierServerProControlPanelView)?.CloseTab();
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #endregion

        #region PrintServer
        public ICommand SendGCodeFilesCommand => new RelayCommand(async (p) => await SendGCodeFilesAction(p));
        async Task SendGCodeFilesAction(object parameter)
        {
            try
            {
#if PERFORMANCECHECK
                string name = nameof(SendGCodeFilesAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                List<Gcode> failedGcodes = new();
                ObservableCollection<_File> gcodes = new(
                    SelectedGcodeFiles
                    .Cast<Gcode>()
                    .Select(file => new _File()
                    {
                        FileName = file.FileName,
                        FilePath = file.FilePath,
                    })
                    );
                string printServer = parameter as string;
                if (string.IsNullOrEmpty(printServer))
                {
                    return;
                }
                switch (printServer)
                {
                    case "OctoPrint":
                        await OctoPrint.CheckOnlineAsync();
                        if (OctoPrint.IsOnline)
                        {
                            CustomDialog _dialog = new() { Title = Strings.UploadFiles };
                            OctoPrintUploadModelDialogViewModel newDialogViewModel = new(async instance =>
                            {
                                await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                            }, instance =>
                            {
                                _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                            },
                            _dialogCoordinator,
                            null,
                            "",
                            gcodes.Count > 0 ? gcodes : null
                            );

                            _dialog.Content = new OctoPrintUploadModelDialogView()
                            {
                                DataContext = newDialogViewModel
                            };
                            await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
                        }
                        break;
                    case "RepetierServerPro":
                        //RepetierServerPro.IsOnline = await RepetierServerPro.CheckOnlineAsync();
                        await RepetierServerPro.CheckOnlineAsync();
                        if (RepetierServerPro.IsOnline)
                        {

                            CustomDialog _dialog = new() { Title = Strings.UploadFiles };
                            RepetierUploadModelDialogViewModel newViewModel = new(async instance =>
                            {
                                await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);

                            }, instance =>
                            {
                                _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                            },
                            _dialogCoordinator,
                            "",
                            gcodes.Count > 0 ? gcodes : null
                            );

                            _dialog.Content = new RepetierServerUploadModelDialogView()
                            {
                                DataContext = newViewModel
                            };
                            await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
                        }
                        break;
                    default:
                        LogHelper.LogErrorFormatThreadSave(logger, Strings.EventUnknownPrintServerFormated, printServer);
                        break;
                }
                if (failedGcodes.Count == 0)
                {
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventGcodeSentToRepetierServerPro, Gcode.FilePath, RepetierServerPro.ToString()));
                }
                else
                {
                    StringBuilder sb = new();
                    for (int i = 0; i < failedGcodes.Count; i++)
                    {
                        _ = sb.Append(failedGcodes[i].FileName);
                        if (i < failedGcodes.Count - 1)
                        {
                            _ = sb.Append("; ");
                        }
                    }
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogGcodeFileSentFailedHeadline,
                        string.Format(Strings.DialogGcodeFileSentFailedFormatedContent, sb.ToString())
                        , MessageDialogStyle.Affirmative);
                }
#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #region OctoPrint
        public ICommand LoadGcodeAnalysisFromOctoPrintCommand => new RelayCommand(async (p) => await LoadGcodeAnalysisFromOctoPrintAction());
        async Task LoadGcodeAnalysisFromOctoPrintAction()
        {
            try
            {
#if PERFORMANCECHECK
                string name = nameof(LoadGcodeAnalysisFromOctoPrintAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                CustomDialog _dialog = new() { Title = Strings.SelectGcodeFiles };
                OctoPrintSelectGcodeFromServerDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Stack<OctoPrintFile> files = new(instance.SelectedModelsView.OfType<Models.Applications.OctoPrintModelViewInfo>().Select(info => info.Model.File).ToList());
                    while (files.Count > 0)
                    {
                        OctoPrintFile octoFile = files.Pop();
                        if (octoFile.Children != null && octoFile.Children.Count > 0)
                        {
                            foreach (OctoPrintFile file in octoFile.Children)
                            {
                                files.Push(file);
                            }
                        }
                        else
                        {
                            await DispatchManager.UpdateUIThreadSaveAsync(() =>
                             {
                                 Gcode = GcodeParser.Instance.FromOctoPrintFile(octoFile);
                                 Gcodes.Add(Gcode);
                                 Files.Add(new File3d()
                                 {
                                     Name = Gcode.FileName,
                                     FileName = Gcode.FileName,
                                     FilePath = Gcode.FilePath,
                                     PrintTime = Gcode.PrintTime,
                                     Volume = Gcode.ExtrudedFilamentVolume,
                                     Weight = new ModelWeight(-1, Unit.Gram),
                                 });
                             });
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, Gcode.FileName));
                        }
                    }
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , _dialogCoordinator
                );
                _dialog.Content = new OctoPrintSelectGcodeFromServerDialogView()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }

        }
        #endregion

        #endregion

        #region Helix
        Stl CreateStlModel(string StlFilePath)
        {
            try
            {
#if PERFORMANCECHECK
                string name = nameof(CreateStlModel);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                Stl stl = new(StlFilePath);
#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, name, logger);
                watch = null;
#endif
                return stl;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorFormatThreadSave(logger, Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
                return new Stl();
            }
        }
        #endregion

        #region Expander

        #region Stl
        public ICommand SliceSelectedStlFilesCommand => new RelayCommand(async (p) => await SliceSelectedStlFilesAction());
        async Task SliceSelectedStlFilesAction()
        {
            try
            {
                ObservableCollection<Stl> _files = new(SelectedStlFiles.Cast<Stl>().ToList());

                CustomDialog _dialog = new() { Title = Strings.PrepareSlicing };
                _dialog.Style = Application.Current.FindResource("FullWidthDialogStyle") as Style;

                SliceStlDialogViewModel newSlicerDialogViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    if (instance.SlicerName.ExecutionType == SlicerExecutionType.CLI)
                    {
                        ObservableCollection<string> files = instance.FilesForImport;
                        if (files.Count > 0)
                        {
                            MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                                 Strings.DialogFilesToImportHeadline,
                                 string.Format(Strings.DialogFilesToImportFormatedContent, files.Count)
                                 );
                            if (res == MessageDialogResult.Affirmative)
                            {
                                foreach (string file in files)
                                {
                                    //var result = await readFileInformation(file);
                                }
                            }
                        }
                    }
                    else
                    {
                        MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogImportedSlicedGcodeFilesHeadline,
                            Strings.DialogImportedSlicedGcodeFilesContent,
                            MessageDialogStyle.AffirmativeAndNegative);
                        if (res == MessageDialogResult.Affirmative)
                        {
                            System.Windows.Forms.OpenFileDialog openFileDialog = new()
                            {
                                Filter = StaticStrings.FilterGCodeFile,
                            };

                            if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                            {
                                foreach (string file in openFileDialog.FileNames)
                                {

                                    bool result = await ReadFileInformation(file);
                                    if (result)
                                    {
                                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventFileLoadedForamated, file));
                                    }
                                    else
                                    {
                                        LogHelper.LogWarningThreadSave(logger, string.Format(Strings.EventCouldNotReadFileInformation, file));
                                    }
                                }
                            }
                        }
                    }
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                _files
                );

                _dialog.Content = new SliceStlFilesDialog()
                {
                    DataContext = newSlicerDialogViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand SliceSelectedStlFilesChildWindowCommand => new RelayCommand(async (p) => await SliceSelectedStlFilesChildWindowAction());
        async Task SliceSelectedStlFilesChildWindowAction()
        {
            try
            {
                ObservableCollection<Stl> _files = new(SelectedStlFiles.Cast<Stl>().ToList());

                ChildWindow _childWindow = new()
                {
                    Title = Strings.PrepareSlicing,
                    AllowMove = true,
                    ShowCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (System.Windows.Media.Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                SliceStlDialogViewModel newSlicerDialogViewModel = new(async instance =>
                {
                    _ = _childWindow.Close();
                    if (instance.SlicerName.ExecutionType == SlicerExecutionType.CLI)
                    {
                        ObservableCollection<string> files = instance.FilesForImport;
                        if (files.Count > 0)
                        {
                            MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                                 Strings.DialogFilesToImportHeadline,
                                 string.Format(Strings.DialogFilesToImportFormatedContent, files.Count),
                                 MessageDialogStyle.AffirmativeAndNegative
                                 );
                            if (res == MessageDialogResult.Affirmative)
                            {
                                foreach (string file in files)
                                {
                                    //var result = await readFileInformation(file);
                                }
                            }
                        }
                    }
                    else
                    {
                        MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogImportedSlicedGcodeFilesHeadline,
                            Strings.DialogImportedSlicedGcodeFilesContent,
                            MessageDialogStyle.AffirmativeAndNegative);
                        if (res == MessageDialogResult.Affirmative)
                        {
                            System.Windows.Forms.OpenFileDialog openFileDialog = new()
                            {
                                Filter = StaticStrings.FilterGCodeFile,
                            };

                            if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                            {
                                foreach (string file in openFileDialog.FileNames)
                                {
                                    bool result = true; //await readFileInformation(file);
                                    if (result)
                                    {
                                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventFileLoadedForamated, file));
                                    }
                                    else
                                    {
                                        LogHelper.LogWarningThreadSave(logger, string.Format(Strings.EventCouldNotReadFileInformation, file));
                                    }
                                }

                            }
                        }
                    }
                }, instance =>
                {
                    _ = _childWindow.Close();
                },
                    _dialogCoordinator,
                    _files
                );

                _childWindow.Content = new SliceStlFilesDialog()
                {
                    DataContext = newSlicerDialogViewModel,
                    Width = Application.Current.MainWindow.ActualWidth * 0.8,
                    Height = Application.Current.MainWindow.ActualHeight * 0.8,
                };
                await ChildWindowManager.ShowChildWindowAsync(Application.Current.MainWindow, _childWindow);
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

        public ICommand OpenStlFileLocationCommand => new RelayCommand(async (p) => await OpenStlFileLocationAction());
        async Task OpenStlFileLocationAction()
        {
            try
            {
                if (SelectedStlFiles?.Count == 0)
                    return;

                else if (SelectedStlFiles?.Count == 1)
                {
                    string path = Path.GetDirectoryName(StlFile.StlFilePath);
                    FileManager.OpenFileOrParentFolder(path);
                    LogHelper.LogInfoFormatThreadSave(logger, Strings.EventOpenFolderFormated, path);
                }
                else
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOpenMultipleFileLocationsHeadline,
                        Strings.DialogOpenMultipleFileLocationsContent
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        foreach (Stl file in SelectedStlFiles)
                        {
                            string path = Path.GetDirectoryName(file.StlFilePath);
                            FileManager.OpenFileOrParentFolder(path);
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventOpenFolderFormated, path);
                        }
                        OnPropertyChanged(nameof(StlFiles));
                    }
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

        public ICommand DeleteSelectedStlFilesCommand => new RelayCommand(async (p) => await DeleteSelectedStlFilesAction());
        async Task DeleteSelectedStlFilesAction()
        {
            try
            {
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRemoveSelectedFilesFromListHeadline,
                    Strings.DialogRemoveSelectedFilesFromListContent,
                    MessageDialogStyle.AffirmativeAndNegative
                    );
                if (res == MessageDialogResult.Affirmative)
                {
                    try
                    {
                        IList collection = new ArrayList(SelectedStlFiles);
                        for (int i = 0; i < collection.Count; i++)
                        {
                            if (collection[i] is not Stl file)
                            {
                                continue;
                            }
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, file.FileName));
                            await DispatchManager.UpdateUIThreadSaveAsync(() => _ = StlFiles.Remove(file));
                        }
                    }
                    catch (Exception exc)
                    {
                        LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        EventManager.Instance.LogError(exc);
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

        #region Gcode
        public ICommand OpenGCodeFileLocationCommand => new RelayCommand(async (p) => await OpenGCodeFileLocationAction());
        async Task OpenGCodeFileLocationAction()
        {
            try
            {
                if (SelectedGcodeFiles?.Count == 0)
                {
                    return;
                }
                else if (SelectedGcodeFiles?.Count == 1)
                {
                    string path = Path.GetDirectoryName(Gcode.FilePath);
                    FileManager.OpenFileOrParentFolder(path);
                    LogHelper.LogInfoFormatThreadSave(logger, Strings.EventOpenFolderFormated, path);
                }
                else
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOpenMultipleFileLocationsHeadline,
                        Strings.DialogOpenMultipleFileLocationsContent
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        foreach (Gcode file in SelectedGcodeFiles)
                        {
                            string path = Path.GetDirectoryName(file.FilePath);
                            FileManager.OpenFileOrParentFolder(path);
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventOpenFolderFormated, path);
                        }
                    }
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

        public ICommand OpenGCodeViewerCommand => new RelayCommand(async (p) => await OpenGCodeViewerAction());
        async Task OpenGCodeViewerAction()
        {
            try
            {
                ChildWindow _childWindow = new()
                {
                    Title = Strings.GCodeInfo,
                    AllowMove = true,
                    ShowCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                GcodeEditorDialogViewModel newGcodeViewDialogViewModel = new(instance =>
                {
                    _ = _childWindow.Close();

                }, instance =>
                {
                    _ = _childWindow.Close();
                },
                    _dialogCoordinator,
                    Gcode
                );
                _childWindow.Content = new GcodeEditorDialogView()
                {
                    DataContext = newGcodeViewDialogViewModel
                };
                await ChildWindowManager.ShowChildWindowAsync(Application.Current.MainWindow, _childWindow);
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

        public ICommand OpenGCodeViewerNewWindowCommand => new RelayCommand(async (p) => await OpenGCodeViewerNewWindowAction());
        async Task OpenGCodeViewerNewWindowAction()
        {
            try
            {
                // If the editor is not open as tab, add it first
                if (!IsTabAvailable(DashboardTabContentType.GcodeEditor))
                {
                    UserControl view = new DashboardGcodeEditorView(DashboardTabContentType.GcodeEditor);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        if (view != null)
                        {
                            TabItems.Add(new DragablzTabItem(GetLocalizedTabName(DashboardTabContentType.GcodeEditor), view, _tabId));
                        }
                        SelectedTabIndex = TabItems.Count - 1;
                    });
                }
                if (SelectedGcodeFiles != null && SelectedGcodeFiles?.Count > 0)
                {
                    WeakReferenceMessenger.Default.Send(new GcodesEditActionMessage()
                    {
                        GcodeFiles = SelectedGcodeFiles.Cast<Gcode>().ToList(),
                    });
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

        public ICommand DeleteSelectedGCodeFilesCommand => new RelayCommand(async (p) => await DeleteSelectedGCodeFilesAction());
        async Task DeleteSelectedGCodeFilesAction()
        {
            try
            {
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRemoveSelectedFilesFromListHeadline,
                    Strings.DialogRemoveSelectedFilesFromListContent,
                    MessageDialogStyle.AffirmativeAndNegative
                    );
                if (res == MessageDialogResult.Affirmative)
                {
                    try
                    {
                        IList collection = new ArrayList(SelectedGcodeFiles);
                        for (int i = 0; i < collection.Count; i++)
                        {
                            if (collection[i] is not Gcode file)
                            {
                                continue;
                            }

                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, file.FileName));
                            await DispatchManager.UpdateUIThreadSaveAsync(() => _ = Gcodes.Remove(file));
                        }
                        OnPropertyChanged(nameof(Gcodes));
                    }
                    catch (Exception exc)
                    {
                        LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        EventManager.Instance.LogError(exc);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand AddSelectedGcodesToCalculationCommand => new RelayCommand(async (p) => await AddSelectedGcodesToCalculationAction());
        async Task AddSelectedGcodesToCalculationAction()
        {
            try
            {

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
        #endregion

        #endregion

        #region Template Commands

        #region Calculation
        public ICommand ShowCalculationCommand => new RelayCommand((p) => ShowCalculationResult(p as Calculation3d));
        void ShowCalculationResult(Calculation3d calc)
        {
            try
            {
                if (calc == null)
                    return;
                WeakReferenceMessenger.Default.Send(new CalculationActionMessage()
                {
                    CalculationId = calc.Id,
                    Action = CalculationMessagingAction.Show,
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand DeleteCalculationFromTemplateCommand => new RelayCommand(async (p) => await DeleteCalculationFromTemplateAction(p));
        async Task DeleteCalculationFromTemplateAction(object p)
        {
            try
            {
                if (p is Calculation3d calc)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteCalculationHeadline,
                        Strings.DialogDeleteCalculationContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        await DatabaseHandler.Instance.DeleteCalculationAsync(calc);
                        await LoadCalculationsAction();
                        //_ = Calculations.Remove(calc);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, calc.Name));
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand SelectAllCalculationsCommand => new RelayCommand((p) => SelectAllCalculationsAction());
        void SelectAllCalculationsAction()
        {
            try
            {
                if (Calculations?.Count == 0)
                {
                    return;
                }
                DispatchManager.UpdateUIThreadSave(() =>
                {
                    SelectedCalculationsView = AllCalcsSelected
                        ? new ArrayList()
                        : new ArrayList(CalculationViews.OfType<CalculationViewInfo>()
                                    .ToList());
                    AllCalcsSelected = !AllCalcsSelected;
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand DeleteSelectedCalculationsCommand => new RelayCommand(async (p) => await DeleteSelectedCalculationsAction());
        async Task DeleteSelectedCalculationsAction()
        {
            try
            {
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                       Strings.DialogDeleteSelectedCalculationsHeadline, Strings.DialogDeleteSelectedCalculationsContent,
                       MessageDialogStyle.AffirmativeAndNegative
                       );
                if (res == MessageDialogResult.Affirmative)
                {
                    IList collection = new ArrayList(SelectedCalculationsView);
                    for (int i = 0; i < collection.Count; i++)
                    {
                        if (collection[i] is not CalculationViewInfo obj)
                        {
                            continue;
                        }

                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, obj.Name));
                        _ = await DatabaseHandler.Instance.DeleteCalculationAsync(obj.Calculation);
                        //_ = Calculations.Remove(obj.Calculation);
                    }
                    await LoadCalculationsAction();
                    OnPropertyChanged(nameof(Calculations));
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand ExportCalculationsCommand => new RelayCommand(async (p) => await ExportCalculationsAction());
        async Task ExportCalculationsAction()
        {
            try
            {
                ObservableCollection<Calculation3d> calculations = SelectedCalculationsView != null ?
                    new ObservableCollection<Calculation3d>(SelectedCalculationsView.OfType<CalculationViewInfo>().ToList().Select(i => i.Calculation).ToList()) :
                    new ObservableCollection<Calculation3d>();
                if (calculations.Count == 0) return;

                //If write to template is set
                if (WriteToTemplate)
                {
                    CustomDialog _dialog = new() { Title = Strings.Export };
                    ExportCalculationDialogViewModel exportCalculationsViewModel = new(async instance =>
                    {
                        await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                        bool result = false;
                        foreach (ExporterTemplate template in instance.Templates)
                        {
                            _ = ExcelHandler.WriteCalculationsToExporterTemplate(calculations, instance.ExportPath, template, CultureInfo.CurrentCulture, instance.ExportAsPdf);
                            if (!result)
                            {
                                break;
                            }
                        }
                        if (result)
                        {
                            MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
                                    string.Format(Strings.DialogExportToFileSucceededForamtedContent, instance.ExportPath),
                                    MessageDialogStyle.AffirmativeAndNegative, new MetroDialogSettings()
                                    {
                                        AffirmativeButtonText = Strings.OpenFolder,
                                        NegativeButtonText = Strings.Close
                                    });
                            if (res == MessageDialogResult.Affirmative)
                            {
                                string folder = Path.GetDirectoryName(instance.ExportPath);
                                FileManager.OpenFileOrParentFolder(folder, openFolder: true);
                            }
                        }
                    }, instance =>
                    {
                        _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    }
                    , Calculations
                    , ExporterTarget.List
                    , _dialogCoordinator
                    );

                    _dialog.Content = new ExportCalculationsDialogView()
                    {
                        DataContext = exportCalculationsViewModel
                    };
                    await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
                }
                //
                else
                {
                    string filePath = FileManager.SaveFile(StaticStrings.FilterExcelFile, file: Strings.Calculations);
                    if (!string.IsNullOrEmpty(filePath))
                    {
                        try
                        {
                            bool result = ExcelHandler.ExportCaclulations(calculations, filePath, CultureInfo.CurrentCulture, false);
                            if (result)
                            {
                                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
                                    string.Format(Strings.DialogExportToFileSucceededForamtedContent, filePath),
                                    MessageDialogStyle.AffirmativeAndNegativeAndSingleAuxiliary,
                                    new MetroDialogSettings()
                                    {
                                        AffirmativeButtonText = Strings.OpenFile,
                                        FirstAuxiliaryButtonText = Strings.OpenFolder,
                                        NegativeButtonText = Strings.Close
                                    });
                                if (res == MessageDialogResult.Affirmative)
                                {
                                    FileManager.OpenFileOrParentFolder(filePath);
                                }
                                else if (res == MessageDialogResult.FirstAuxiliary)
                                {
                                    string folder = Path.GetDirectoryName(filePath);
                                    FileManager.OpenFileOrParentFolder(folder, openFolder: true);
                                }
                            }
                        }
                        catch (Exception exc)
                        {
                            _ = await _dialogCoordinator.ShowMessageAsync(this,
                                Strings.DialogSaveCalculationFailedHeadline,
                                Strings.DialogSaveCalculationFailedContent
                                );
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                            EventManager.Instance.LogError(exc);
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

        public ICommand ExportCalculationCommand => new RelayCommand(async (p) => await ExportCalculationAction(p));
        async Task ExportCalculationAction(object calc)
        {
            try
            {
                if (calc is not Calculation3d currentCalculation) return;
                if (WriteToTemplate)
                {
                    CustomDialog _dialog = new() { Title = Strings.Export };
                    ExportCalculationDialogViewModel exportCalculationsViewModel = new(async instance =>
                    {
                        await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                        bool result = false;
                        foreach (ExporterTemplate template in instance.SelectedTemplates)
                        {
                            result = ExcelHandler.WriteCalculationToExporterTemplate(currentCalculation, instance.ExportPath, template, CultureInfo.CurrentCulture, instance.ExportAsPdf);
                            if (!result)
                            {
                                break;
                            }
                        }
                        if (result)
                        {
                            MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
                                    string.Format(Strings.DialogExportToFileSucceededForamtedContent, instance.ExportPath),
                                    MessageDialogStyle.AffirmativeAndNegative, new MetroDialogSettings()
                                    {
                                        AffirmativeButtonText = Strings.OpenFolder,
                                        NegativeButtonText = Strings.Close
                                    });
                            if (res == MessageDialogResult.Affirmative)
                            {
                                string folder = instance.ExportPath;
                                FileManager.OpenFileOrParentFolder(folder, openFolder: true);
                            }
                        }
                    }, instance =>
                    {
                        _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    }
                    , Calculations
                    , ExporterTarget.Single
                    , _dialogCoordinator
                    );
                    _dialog.Content = new ExportCalculationsDialogView()
                    {
                        DataContext = exportCalculationsViewModel
                    };
                    await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
                }
                else
                {
                    string fileName = currentCalculation.Name;
                    if (currentCalculation.Customer != null)
                    {
                        fileName += $"_{currentCalculation.Customer?.FullName}";
                    }
                    string filePath = FileManager.SaveFile(filter: StaticStrings.FilterExcelFile, file: StringHelper.ReplaceInvalidChars(fileName));
                    if (!string.IsNullOrEmpty(filePath))
                    {
                        try
                        {
                            ObservableCollection<Calculation3d> calculations = new()
                            {
                                currentCalculation
                            };
                            bool result = ExcelHandler.ExportCaclulations(calculations, filePath, CultureInfo.CurrentCulture, false);
                            if (result)
                            {
                                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
                                    string.Format(Strings.DialogExportToFileSucceededForamtedContent, filePath),
                                    MessageDialogStyle.AffirmativeAndNegativeAndSingleAuxiliary, new MetroDialogSettings()
                                    {
                                        AffirmativeButtonText = Strings.OpenFile,
                                        FirstAuxiliaryButtonText = Strings.OpenFolder,
                                        NegativeButtonText = Strings.Close
                                    });
                                if (res == MessageDialogResult.Affirmative)
                                {
                                    FileManager.OpenFileOrParentFolder(filePath);
                                }
                                else if (res == MessageDialogResult.FirstAuxiliary)
                                {
                                    string folder = Path.GetDirectoryName(filePath);
                                    FileManager.OpenFileOrParentFolder(folder, openFolder: true);
                                }
                            }
                        }
                        catch (Exception exc)
                        {
                            _ = await _dialogCoordinator.ShowMessageAsync(this,
                                Strings.DialogSaveCalculationFailedHeadline,
                                Strings.DialogSaveCalculationFailedContent
                                );
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                            EventManager.Instance.LogError(exc);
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

        public ICommand ExportCalculationAsPdfCommand => new RelayCommand(async (p) => await ExportCalculationAsPdfAction(p));
        async Task ExportCalculationAsPdfAction(object paramter)
        {
            try
            {
                if (paramter is not Calculation3d currentCalculation) return;

                // Ensure that the settings are loaded
                await LoadDatabaseSettingsAction();

                //string currencyCulture = await DatabaseHandler.Instance.GetSettingsObjectAsync(ApplicationSettingsKey.General_OverwriteCultureCode, "en-US");
                //CultureInfo currentCulture = CultureInfo.CurrentCulture; //new CultureInfo(currencyCulture);

                string filePath = string.Empty;
                string fileName = currentCalculation?.Name;
                if (currentCalculation.Customer != null)
                {
                    fileName += $"_{currentCalculation.Customer?.FullName}";
                }
                filePath = FileManager.SaveFile(StaticStrings.FilterPdfFile, file: fileName);
                if (!string.IsNullOrEmpty(filePath))
                {
                    CalculationExporterSettings settings = new()
                    {
                        Type = PdfExportType.Default,
                        AddCompanyInfo = AddCompanyInfo,
                        AddLogo = AddLogo,
                        AddVatId = AddVatId,
                        AddPhoneNumber = AddPhoneNumber,
                        AddFaxNumber = AddFaxNumber,
                        AddEmail = AddEmail,
                        AddWebsite = AddWebsite,
                        AddCustomer = AddCustomer,
                        AddDate = AddDate,
                        AddDetailedCostBreakdown = AddDetailedCostBreakdown,
                        AddFileList = AddFileList,
                        AddChart = false,
                        AddAttribution = AddAttributionLineToExportedFile,
                        ShowMarginOnCustomerExports = ShowMarginOnCustomerExports,

                        CompanyName = CompanyName,
                        CompanyAddress = CompanyAddress,
                        CompanyZip = CompanyZipCode,
                        CompanyCity = CompanyCity,
                        CompanyFax = CompanyFaxNumber,
                        CompanyPhone = CompanyPhoneNumber,
                        CompanyMail = CompanyEmail,
                        CompanyWebsite = CompanyWebsite,
                        Logo = CompanyLogo,
                        LogoWidth = CompanyLogoWidth,

                        Date = Date,
                    };
                    PdfHandler.ExportToPdf(currentCalculation, filePath, settings, null, CultureInfo.CurrentCulture);
                    if (File.Exists(filePath))
                    {
                        MessageDialogResult openFile = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogExportToFileSucceededHeadline,
                            string.Format(Strings.DialogExportToFileSucceededForamtedContent, filePath),
                            MessageDialogStyle.AffirmativeAndNegativeAndSingleAuxiliary, new MetroDialogSettings()
                            {
                                AffirmativeButtonText = Strings.OpenFile,
                                FirstAuxiliaryButtonText = Strings.OpenFolder,
                                NegativeButtonText = Strings.Close,
                            });
                        if (openFile == MessageDialogResult.Affirmative)
                        {
                            FileManager.OpenFileOrParentFolder(filePath);
                        }
                        else if (openFile == MessageDialogResult.FirstAuxiliary)
                        {
                            FileManager.OpenFileOrParentFolder(filePath, true);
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

        public ICommand ExportCalculationAsPdfCustomerCommand => new RelayCommand(async (p) => await ExportCalculationAsPdfCustomerAction(p));
        async Task ExportCalculationAsPdfCustomerAction(object paramter)
        {
            try
            {
                if (paramter is not Calculation3d currentCalculation) return;

                // Ensure that the settings are loaded
                await LoadDatabaseSettingsAction();

                string currencyCulture = await DatabaseHandler.Instance.GetSettingsObjectAsync(ApplicationSettingsKey.General_OverwriteCultureCode, "en-US");
                CultureInfo currentCulture = new CultureInfo(currencyCulture);
                string filePath = string.Empty;
                string fileName = currentCalculation?.Name;
                if (currentCalculation.Customer != null)
                {
                    fileName += $"_{currentCalculation.Customer?.FullName}";
                }
                filePath = FileManager.SaveFile(StaticStrings.FilterPdfFile, file: $"{Strings.Customer}_{fileName}");
                if (!string.IsNullOrEmpty(filePath))
                {
                    CalculationExporterSettings settingsCustomer = new()
                    {
                        Type = PdfExportType.Customer,
                        AddCompanyInfo = AddCompanyInfo,
                        AddLogo = AddLogo,
                        AddVatId = AddVatId,
                        AddPhoneNumber = AddPhoneNumber,
                        AddFaxNumber = AddFaxNumber,
                        AddEmail = AddEmail,
                        AddWebsite = AddWebsite,
                        AddCustomer = AddCustomer,
                        AddDate = AddDate,
                        AddDetailedCostBreakdown = AddDetailedCostBreakdown,
                        AddFileList = AddFileList,
                        AddChart = false,
                        AddAttribution = AddAttributionLineToExportedFile,
                        ShowMarginOnCustomerExports = ShowMarginOnCustomerExports,

                        CompanyName = CompanyName,
                        CompanyAddress = CompanyAddress,
                        CompanyZip = CompanyZipCode,
                        CompanyCity = CompanyCity,
                        CompanyFax = CompanyFaxNumber,
                        CompanyPhone = CompanyPhoneNumber,
                        CompanyMail = CompanyEmail,
                        CompanyWebsite = CompanyWebsite,
                        Logo = CompanyLogo,
                        LogoWidth = CompanyLogoWidth,

                        Date = Date,
                    };
                    PdfHandler.ExportToPdf(currentCalculation, filePath, settingsCustomer, null, currentCulture);
                    if (File.Exists(filePath))
                    {
                        MessageDialogResult openFile = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogExportToFileSucceededHeadline,
                            string.Format(Strings.DialogExportToFileSucceededForamtedContent, filePath),
                            MessageDialogStyle.AffirmativeAndNegativeAndSingleAuxiliary, new MetroDialogSettings()
                            {
                                AffirmativeButtonText = Strings.OpenFile,
                                FirstAuxiliaryButtonText = Strings.OpenFolder,
                                NegativeButtonText = Strings.Close,
                            });
                        if (openFile == MessageDialogResult.Affirmative)
                        {
                            FileManager.OpenFileOrParentFolder(filePath);
                        }
                        else if (openFile == MessageDialogResult.FirstAuxiliary)
                        {
                            FileManager.OpenFileOrParentFolder(filePath, true);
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

        public ICommand SaveCalculationFromTemplateCommand => new RelayCommand((p) => SaveCalculationFromTemplateAction(p));
        void SaveCalculationFromTemplateAction(object calc)
        {
            try
            {
                if (calc is not Calculation3d currentCalculation) return;
                WeakReferenceMessenger.Default.Send(new CalculationActionMessage()
                {
                    CalculationId = currentCalculation.Id,
                    Action = CalculationMessagingAction.Save,
                });

            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand LoadCalculationIntoCalculatorFromTemplateCommand => new RelayCommand((p) => LoadCalculationIntoCalculatorFromTemplateAction(p));
        void LoadCalculationIntoCalculatorFromTemplateAction(object calc)
        {
            try
            {
                if (calc is not Calculation3d currentCalculation) return;
                WeakReferenceMessenger.Default.Send(new CalculationActionMessage()
                {
                    CalculationId = currentCalculation.Id,
                    Action = CalculationMessagingAction.LoadIntoCalculator,
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand ExportCalculationToExcelCommand => new RelayCommand(async (p) => await ExportCalculationToExcelAction());
        async Task ExportCalculationToExcelAction()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.Export };
                ExportCalculationDialogViewModel exportCalculationsViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    foreach (ExporterTemplate template in instance.SelectedTemplates)
                    {
                        _ = ExcelHandler.WriteCalculationToExporterTemplate(SelectedCalculationView.Calculation, instance.ExportPath, template, CultureInfo.CurrentCulture, instance.ExportAsPdf);
                    }
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , Calculations
                , ExporterTarget.Single
                , _dialogCoordinator
                );

                _dialog.Content = new ExportCalculationsDialogView()
                {
                    DataContext = exportCalculationsViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand SelectedCalculationsChangedCommand => new RelayCommand((p) => SelectedCalculationsChangedAction(p));
        void SelectedCalculationsChangedAction(object p)
        {
            if (p is CalculationViewInfo calc)
            {
                _ = calc;
            }
        }
        #endregion

        #endregion

        #endregion

        #region Methods

        #region Tabs
        string GetLocalizedTabName(DashboardTabContentType tab)
        {
            string localizedTabName = string.Empty;
            switch (tab)
            {
                case DashboardTabContentType.Calculator:
                    localizedTabName = Strings.Calculator;
                    break;
                case DashboardTabContentType.StlViewer:
                    localizedTabName = Strings.STLViewer;
                    break;
                case DashboardTabContentType.GcodeViewer:
                    localizedTabName = Strings.GcodeViewer;
                    break;
                case DashboardTabContentType.GcodeEditor:
                    localizedTabName = Strings.GcodeCodeLineEditor;
                    break;
                default:
                    tab.ToString();
                    break;
            }
            return localizedTabName;
        }
        #endregion

        #region Expander
        void ResizeProfile(bool dueToChangedSize)
        {
            _canProfileWidthChange = false;

            if (dueToChangedSize)
            {
                ExpandProfileView = Math.Abs(ProfileWidth.Value - GlobalStaticConfiguration.CalculationView_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix;
            }
            else
            {
                if (ExpandProfileView)
                {
                    ProfileWidth = Math.Abs(_tempProfileWidth - GlobalStaticConfiguration.CalculationView_WidthCollapsed) < GlobalStaticConfiguration.FloatPointFix ?
                        new GridLength(GlobalStaticConfiguration.CalculationView_DefaultWidthExpanded) :
                        new GridLength(_tempProfileWidth);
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

        #region Printserver
        void InitRepetierServerPro()
        {
            try
            {
                RepetierServerPro = RepetierClient.Instance ?? new();
                RepetierServerProValid = RepetierServerPro.IsReady;
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventRepetierServerProInit, RepetierServerPro.ToString()));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        void InitOctoPrint()
        {
            try
            {
                OctoPrint = OctoPrintClient.Instance ?? new();
                OctoPrintValid = OctoPrint.IsReady;
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventOctoPrintServerInit, OctoPrint.ToString()));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #region GcodeParser
        async Task ParseGcodeFiles(List<List<string>> filesList, IProgress<int> overallProg)
        {

#if PERFORMANCECHECK
            string name = nameof(ParseGcodeFiles);
            Stopwatch watch = new();
            StopWatchHelper.Start(ref watch, name, logger);
#endif
            //await GcodeChannelWorker.ProcessGcodesAsync(filesList, overallProg);
            int bufferSize = 100;
            Channel<Gcode> channel = Channel.CreateBounded<Gcode>(bufferSize);

            ChannelReader<Gcode> reader = channel.Reader;
            ChannelWriter<Gcode> writer = channel.Writer;

            Task listener = Task.Run(() => ListenToGcodeChannel(channel.Reader));
            await DispatchManager.UpdateUIThreadSaveAsync(() =>
            {
                Progress = 0;
                IsWorking = true;
            });

            cts = new CancellationTokenSource();
            try
            {
                int filesCount = filesList.SelectMany(list => list).Distinct().Count();
                int filesDone = 0;
                Dictionary<int, int> overallProgress = new();
                for (int i = 0; i < filesCount; i++)
                {
                    overallProgress.Add(i, 0);
                }

                foreach (List<string> files in filesList)
                {
                    List<Task> tasks = new();
                    for (int i = 0; i < files.Count; i++)
                    {
                        string file = files[i];
                        Gcode gc = new(file)
                        {
                            ProcessOrder = i,
                        };
                        await DispatchManager.UpdateUIThreadSaveAsync(() => GcodesQueue.Add(gc));
                        tasks.Add(Task.Run(async () =>
                        {
                            try
                            {
                                Progress<int> prog = new(percent =>
                                {
                                    gc.Progress = percent;
                                    if (overallProgress.ContainsKey(gc.ProcessOrder))
                                    {
                                        lock (Lock)
                                        {
                                            overallProgress[gc.ProcessOrder] = percent;
                                            int completeProgress = overallProgress.Sum(pair => pair.Value) / filesCount;
                                            overallProg.Report(completeProgress);
                                        }
                                    }
                                });

                                gc = await GcodeParser.Instance.FromGcodeAsync(
                                    gc, filesCount == 1 ? overallProg : prog, cts.Token, PreferValuesInCommentsFromKnownSlicers, PrinterConfig);

                                if (cts.Token.IsCancellationRequested)
                                {
                                    return;
                                }
                                if (gc != null)
                                {
                                    await writer.WriteAsync(gc);
                                    filesDone++;
                                }
                            }
                            catch (Exception exc)
                            {
                                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                                EventManager.Instance.LogError(exc);
                            }
                        }));
                    }
                    await Task.WhenAll(tasks);
                    await DispatchManager.UpdateUIThreadSaveAsync(() => GcodesQueue.Clear());
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsWorking = false);
#if PERFORMANCECHECK
            StopWatchHelper.Stop(ref watch, name, logger);
            watch = null;
#endif
        }
        async Task ListenToGcodeChannel(ChannelReader<Gcode> reader)
        {
            //because async methods use a state machine to handle awaits
            //it is safe to await in an infinte loop. Thank you C# compiler gods!
            while (await reader.WaitToReadAsync())//if this returns false the channel is completed
            {
                //as a note, if there are multiple readers but only one message, only one reader
                //wakes up. This prevents inefficent races. 
                while (reader.TryRead(out Gcode parsedGcoce))//yes, yes I know about 'out var messageString'...
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventGcodeFileParseSucceededFormated, parsedGcoce.FileName, parsedGcoce.ParsingDuration.ToString()));
                        Gcodes.Add(parsedGcoce);
                        _ = GcodesQueue.Remove(parsedGcoce);
                    });
                }
            }
        }
        async Task<bool> ReadFileInformation(string filePath)
        {
            try
            {
#if PERFORMANCECHECK
                string methodName = nameof(ReadFileInformation);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, methodName, logger);
#endif
                string ext = Path.GetExtension(filePath).ToLower();
                string name = Path.GetFileName(filePath);
                switch (ext)
                {
                    case ".gcode":
                        if (PrinterConfig == null)
                        {
                            MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                                Strings.DialogSlicerPrinterConfigIsMissingHeadline,
                                Strings.DialogSlicerPrinterConfigIsMissingContent,
                                MessageDialogStyle.AffirmativeAndNegative,
                                new MetroDialogSettings()
                                {
                                    AffirmativeButtonText = Strings.GoToSettings,
                                    NegativeButtonText = Strings.Cancel,
                                });
                            if (res == MessageDialogResult.Affirmative)
                            {
                                EventSystem.RedirectToSettings(SettingsViewName.Gcode);
                            }
                            return false;
                        }
                        else
                        {
                            List<List<string>> filesList = CollectionHelper.Split(
                                new List<string>() { filePath }
                                , 4).ToList();
                            Progress<int> overallProg = new(OnProgressUpdateAction);
                            await ParseGcodeFiles(filesList, overallProg);
                        }
                        break;
                    case ".stl":
                        Stl Stl = CreateStlModel(filePath);
                        if (Stl != null)
                        {
                            Stl.Volume = StlFileHelper.CalculateVolume(filePath);
                            StlFiles.Add(Stl);
                            StlFile = Stl;
                        }
                        break;
                    case ".3dcx":
                        Calculation3d calc = Calculator3dExporter.DecryptAndDeserialize(filePath);
                        if (calc != null)
                        {
                            Calculation3d item = Calculations?.FirstOrDefault(c => c.Id == calc.Id);
                            if (item == null)
                            {
                                Calculations?.Add(calc);
                            }
                            else
                            {
                                item = calc;
                            }
                            // Set as selected
                            if (SetLoadedCalculationAsSelected)
                            {
                                Calculation = calc;
                            }
                        }
                        break;
                    case ".3dc":
                    default:
                        _ = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogFileTypeNotSupportedHeadline,
                            string.Format(Strings.DialogFileTypeNotSupportedFormatedContent, ext, name));
                        return false;
                        //break;
                }
                return true;

#if PERFORMANCECHECK
                StopWatchHelper.Stop(ref watch, methodName, logger);
                watch = null;
#endif
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                return false;
            }
        }
        #endregion

        #region Calculations

        void CreateCalculationViewInfos()
        {
#if PERFORMANCECHECK
            string name = $"{nameof(DashboardHostViewModel)}.{nameof(CreateCalculationViewInfos)}";
            Stopwatch watch = new();
            StopWatchHelper.Start(ref watch, name, logger);
#endif
            DispatchManager.UpdateUIThreadSave(() =>
            //Application.Current.Dispatcher.Invoke(() =>
            {
                ObservableCollection<Calculation3d> selection = new(SelectedCalculationsView.OfType<CalculationViewInfo>().ToList().Select(calc => calc.Calculation).ToList());
                Canvas c = new();
                _ = c.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.Calculator });
                CalculationViews = new CollectionViewSource
                {
                    Source = Calculations?.Select(calc => new CalculationViewInfo()
                    {
                        Name = calc.Name,
                        Calculation = calc,
                        Icon = c,
                        Group = CalculationViewManager.Group.MISC,
                    }).ToList()
                }.View;
                CalculationViews.SortDescriptions.Add(new SortDescription(nameof(CalculationViewInfo.Group), ListSortDirection.Ascending));
                CalculationViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(CalculationViewInfo.Group)));
                // Restore selection
                SelectedCalculationsView = new ArrayList(CalculationViews.OfType<CalculationViewInfo>()
                    .Where(view => selection.Contains(view.Calculation))
                    .ToList());
            });
#if PERFORMANCECHECK
            StopWatchHelper.Stop(ref watch, name, logger);
            watch = null;
#endif
        }
        #endregion

        #region Tabs
        bool IsTabAvailable(DashboardTabContentType tab)
        {
            string header = GetLocalizedTabName(tab);
            DragablzTabItem? exists = TabItems?.FirstOrDefault(availableTab => availableTab.Header == header);
            return exists != null;
        }

        void RefreshTabs()
        {
#if PERFORMANCECHECK
            string name = $"{nameof(DashboardHostViewModel)}.{nameof(RefreshTabs)}";
            Stopwatch watch = new();
            StopWatchHelper.Start(ref watch, name, logger);
#endif
            foreach (DragablzTabItem tab in TabItems)
            {
                switch (tab.View)
                {
                    case DashboardCalculatorView c1:
                        Task.Run(async () => await c1.OnViewVisibleAsync());
                        break;
                    case DashboardGcodeEditorView c2:
                        Task.Run(async () => await c2.OnViewVisibleAsync());
                        break;
                    case DashboardGcodeViewerView c3:
                        c3.OnViewVisible();
                        break;
                    case DashboardStlViewerView c4:
                        //c4.OnViewVisibleAsync();
                        Task.Run(async () => await c4.OnViewVisibleAsync());
                        break;
                    default:
                        break;
                }
            }
#if PERFORMANCECHECK
            StopWatchHelper.Stop(ref watch, name, logger);
            watch = null;
#endif
        }
        #endregion

        //public async void AddTab(string host = null)
        public async Task AddTab(string host = null)
        {
            try
            {
                _tabId++;
                CustomDialog _dialog = new() { Title = Strings.Printers };
                DashboardSelectTabContentDialogViewModel viewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    DragablzTabItem item = TabItems.FirstOrDefault(i => i.Header == instance.TabContent.ToString());
                    if (item == null)
                    {
                        UserControl view = null;
                        view = instance.TabContent switch
                        {
                            DashboardTabContentType.Calculator => new DashboardCalculatorView(instance.TabContent),
                            DashboardTabContentType.StlViewer => new DashboardStlViewerView(instance.TabContent),
                            DashboardTabContentType.GcodeViewer => new DashboardGcodeViewerView(instance.TabContent),
                            DashboardTabContentType.GcodeEditor => new DashboardGcodeEditorView(instance.TabContent),
                            _ => new DashboardCalculatorView(instance.TabContent),
                        };
                        if (view != null)
                        {
                            TabItems.Add(new DragablzTabItem(GetLocalizedTabName(instance.TabContent), view, _tabId));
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
                , _dialogCoordinator
                );

                _dialog.Content = new DashboardSelectTabDialogView()
                {
                    DataContext = viewModel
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
        public async Task OnViewVisibleAsync()
        {
#if PERFORMANCECHECK
            string name = $"{nameof(DashboardHostViewModel)}.{nameof(OnViewVisibleAsync)}";
            Stopwatch watch = new();
            StopWatchHelper.Start(ref watch, name, logger);
#endif
            await Task.Run(async () =>
            {
                await LoadDatabaseSettingsAction();
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    RefreshTabs();
                    OnPropertyChanged(nameof(IsLicenseValid));
                    //LoadDefaults();
                    InitRepetierServerPro();
                    InitOctoPrint();
                });
            });
#if PERFORMANCECHECK
            StopWatchHelper.Stop(ref watch, name, logger);
            watch = null;
#endif
        }

        public void OnViewHide()
        {

        }
        #endregion
    }
}
