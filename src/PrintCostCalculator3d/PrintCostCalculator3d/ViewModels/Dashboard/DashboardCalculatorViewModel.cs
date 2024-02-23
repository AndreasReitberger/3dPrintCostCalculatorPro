using AndreasReitberger.Parser.Gcode;
using CommunityToolkit.Mvvm.Messaging;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using MahApps.Metro.SimpleChildWindow;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Documentation;
using PrintCostCalculator3d.Models.Events;
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Models.Messaging;
using PrintCostCalculator3d.Models.Syncfusion;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.ViewModels.Dialogs;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels.Dashboard
{
    public class DashboardCalculatorViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        CancellationTokenSource cts;
        readonly SharedCalculatorInstance SharedCalculatorInstance = SharedCalculatorInstance.Instance;

        #endregion

        #region Properties

        #region FileActions

        List<string> fileActions = new()
        {
            Strings.SelectFromList,
            Strings.ManualPrintJobInformation,
            Strings.BulkFileInput,
        };
        public List<string> FileActions
        {
            get => fileActions;
            set
            {
                if (fileActions == value) return;
                fileActions = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region ModulState
        public DashboardTabContentType TabContentType { get; set; }

        bool _showSelectedFiles = false;
        public bool ShowSelectedFiles
        {
            get => _showSelectedFiles;
            set
            {
                if (_showSelectedFiles == value) return;
                _showSelectedFiles = value;
                OnPropertyChanged();
            }
        }

        bool _isShowingCalculationResult = false;
        public bool IsShowingCalculationResult
        {
            get => _isShowingCalculationResult;
            set
            {
                if (_isShowingCalculationResult == value) return;
                _isShowingCalculationResult = value;
                OnPropertyChanged();
            }
        }

        bool _newCalculationWhenCalculate = false;
        public bool NewCalculationWhenCalculate
        {
            get => _newCalculationWhenCalculate;
            set
            {
                if (_newCalculationWhenCalculate == value) return;
                _newCalculationWhenCalculate = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_NewCalculationWhenCalculate, value);
                }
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
        #endregion

        #region Expander
        bool _expandGcodeMultiParserView;
        public bool ExpandGcodeMultiParserView
        {
            get => _expandGcodeMultiParserView;
            set
            {
                if (value == _expandGcodeMultiParserView)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeMultiParse_ExpandView, value);
                }
                _expandGcodeMultiParserView = value;
                if (_canGcodeMultiParseWidthChange)
                {
                    ResizeGcodeMultiParse(false);
                }
                OnPropertyChanged();
            }
        }

        bool _canGcodeMultiParseWidthChange = true;
        double _tempGcodeMultiParseWidth;

        GridLength _gcodeMultiParserWidth;
        public GridLength GcodeMultiParserWidth
        {
            get => _gcodeMultiParserWidth;
            set
            {
                if (value == _gcodeMultiParserWidth)
                    return;

                if (!IsLoading && Math.Abs(value.Value - GlobalStaticConfiguration.GcodeMultiParser_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix)
                {
                    // Do not save the size when collapsed
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeMultiParse_ProfileWidth, value.Value);
                }
                _gcodeMultiParserWidth = value;
                if (_canGcodeMultiParseWidthChange)
                    ResizeGcodeMultiParse(true);

                OnPropertyChanged();
            }
        }
        #endregion

        #region Defaults
        ObservableCollection<Printer3d> _defaultPrinters = new();
        public ObservableCollection<Printer3d> DefaultPrinters
        {
            get => _defaultPrinters;
            set
            {
                if (_defaultPrinters == value) return;
                _defaultPrinters = value;

                SelectedPrintersView = new ArrayList(PrinterViews.OfType<PrinterViewInfo>()
                                .Where(printerview => DefaultPrinters.Contains(printerview.Printer))
                                ?.ToList());
                OnPropertyChanged();
            }
        }

        ObservableCollection<Material3d> _defaultMaterials = new();
        public ObservableCollection<Material3d> DefaultMaterials
        {
            get => _defaultMaterials;
            set
            {
                if (_defaultMaterials == value) return;
                _defaultMaterials = value;

                SelectedMaterialsView = new ArrayList(MaterialViews.OfType<MaterialViewInfo>()
                                .Where(materialview => DefaultMaterials.Contains(materialview.Material))
                                ?.ToList());
                OnPropertyChanged();
            }
        }

        ObservableCollection<Workstep> _defaultWorksteps = new();
        public ObservableCollection<Workstep> DefaultWorksteps
        {
            get => _defaultWorksteps;
            set
            {
                if (_defaultWorksteps == value) return;
                _defaultWorksteps = value;

                SelectedWorkstepsView = new ArrayList(WorkstepViews.OfType<WorkstepViewInfo>()
                                .Where(workstepview => DefaultWorksteps.Contains(workstepview.Workstep))
                                ?.ToList());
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

        public bool CanBeSaved
        {
            get => Calculation != null;
        }

        int _selectedMainTab = 0;
        public int SelectedMainTab
        {
            get => _selectedMainTab;
            set
            {
                if (_selectedMainTab == value)
                    return;
                _selectedMainTab = value;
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

        #region Profiles

        Calculation3dProfile _calculationProfile;
        public Calculation3dProfile CalculationProfile
        {
            get => _calculationProfile;
            set
            {
                if (_calculationProfile == value) return;
                _calculationProfile = value;
                OnPropertyChanged();
            }
        }
        /*
        ObservableCollection<Calculation3dProfile> _calculationProfiles = new();
        public new ObservableCollection<Calculation3dProfile> CalculationProfiles
        {
            get => _calculationProfiles;
            set
            {
                if (_calculationProfiles == value)
                    return;
                _calculationProfiles = value;
                //Task.Run(async () => await SaveCalculationProfilesAction());
                OnPropertyChanged();
            }
        }
        */
        #endregion

        #region Customers
        Customer3d _selectedCustomer;
        public Customer3d SelectedCustomer
        {
            get => _selectedCustomer;
            set
            {
                if (_selectedCustomer == value)
                    return;
                _selectedCustomer = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<Customer3d> _customers = new();
        public ObservableCollection<Customer3d> Customers
        {
            get => _customers;
            set
            {
                if (_customers == value)
                    return;
                _customers = value;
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

        #region PrinterViews
        public ICollectionView PrinterViews
        {
            get => _PrinterViews;
            set
            {
                if (_PrinterViews != value)
                {
                    _PrinterViews = value;
                    OnPropertyChanged(nameof(PrinterViews));
                }
            }
        }
        ICollectionView _PrinterViews;

        PrinterViewInfo _selectedPrinterView;
        public PrinterViewInfo SelectedPrinterView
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

        #region MaterialViews
        public ICollectionView MaterialViews
        {
            get => _MaterialViews;
            set
            {
                if (_MaterialViews == value) return;
                _MaterialViews = value;
                OnPropertyChanged();

            }
        }
        ICollectionView _MaterialViews;

        MaterialViewInfo _selectedMaterialView;
        public MaterialViewInfo SelectedMaterialView
        {
            get => _selectedMaterialView;
            set
            {
                if (_selectedMaterialView == value) return;
                _selectedMaterialView = value;
                OnPropertyChanged(nameof(SelectedMaterialView));

            }
        }

        IList _selectedMaterialsView = new ArrayList();
        public IList SelectedMaterialsView
        {
            get => _selectedMaterialsView;
            set
            {
                if (Equals(_selectedMaterialsView, value)) return;
                _selectedMaterialsView = value;
                OnPropertyChanged();

            }
        }

        #endregion

        #region WorkstepViews
        public ICollectionView WorkstepViews
        {
            get => _WorkstepViews;
            set
            {
                if (_WorkstepViews == value) return;
                _WorkstepViews = value;
                OnPropertyChanged();

            }
        }
        ICollectionView _WorkstepViews;

        WorkstepViewInfo _selectedWorkstepView;
        public WorkstepViewInfo SelectedWorkstepView
        {
            get => _selectedWorkstepView;
            set
            {
                if (_selectedWorkstepView == value) return;
                _selectedWorkstepView = value;
                OnPropertyChanged();

            }
        }

        IList _selectedWorkstepsView = new ArrayList();
        public IList SelectedWorkstepsView
        {
            get => _selectedWorkstepsView;
            set
            {
                if (Equals(_selectedWorkstepsView, value)) return;
                _selectedWorkstepsView = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Calculation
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
        }

        ObservableCollection<Material3d> _materials = new();
        public ObservableCollection<Material3d> Materials
        {
            get => _materials;
            set
            {
                if (_materials == value) return;
                _materials = value;
                OnPropertyChanged();

            }
        }

        ObservableCollection<Printer3d> _printers = new();
        public ObservableCollection<Printer3d> Printers
        {
            get => _printers;
            set
            {
                if (_printers == value) return;
                _printers = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<Workstep> _worksteps = new();
        public ObservableCollection<Workstep> Worksteps
        {
            get => _worksteps;
            set
            {
                if (_worksteps == value) return;
                _worksteps = value;
                OnPropertyChanged();
            }
        }

        string _name;
        public string Name
        {
            get => _name;
            set
            {
                if (_name != value)
                {
                    _name = value;
                    OnPropertyChanged();
                }
            }
        }

        Material3d _material;
        public Material3d Material
        {
            get => _material;
            set
            {
                if (_material == value) return;
                _material = value;
                OnPropertyChanged();
            }
        }

        double _margin = 30;
        public double Margin
        {
            get => _margin;
            set
            {
                if (_margin == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Margin, value);
                }
                _margin = value;
                OnPropertyChanged();
            }
        }

        public bool _applyEnhancedMarginSettings = false;
        public bool ApplyEnhancedMarginSettings
        {
            get => _applyEnhancedMarginSettings;
            set
            {
                if (_applyEnhancedMarginSettings == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ApplyEnhancedMarginSettings, value);
                }
                _applyEnhancedMarginSettings = value;
                OnPropertyChanged();
            }
        }

        public bool _excludeWorkstepsFromMarginCalculation = false;
        public bool ExcludeWorkstepsFromMarginCalculation
        {
            get => _excludeWorkstepsFromMarginCalculation;
            set
            {
                if (_excludeWorkstepsFromMarginCalculation == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ExcludeWorkstepsFromMarginCalculation, value);
                }
                _excludeWorkstepsFromMarginCalculation = value;
                OnPropertyChanged();
            }
        }

        public bool _excludeHandlingFeeFromMarginCalculation = true;
        public bool ExcludeHandlingFeeFromMarginCalculation
        {
            get => _excludeHandlingFeeFromMarginCalculation;
            set
            {
                if (_excludeHandlingFeeFromMarginCalculation == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ExcludeHandlingFeeFromMarginCalculation, value);
                }
                _excludeHandlingFeeFromMarginCalculation = value;
                OnPropertyChanged();
            }
        }

        public bool _excludePrinterCostsFromMarginCalculation = false;
        public bool ExcludePrinterCostsFromMarginCalculation
        {
            get => _excludePrinterCostsFromMarginCalculation;
            set
            {
                if (_excludePrinterCostsFromMarginCalculation == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ExcludePrinterCostsFromMarginCalculation, value);
                }
                _excludePrinterCostsFromMarginCalculation = value;
                OnPropertyChanged();
            }
        }

        public bool _excludeMaterialCostsFromMarginCalculation = false;
        public bool ExcludeMaterialCostsFromMarginCalculation
        {
            get => _excludeMaterialCostsFromMarginCalculation;
            set
            {
                if (_excludeMaterialCostsFromMarginCalculation == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ExcludeMaterialCostsFromMarginCalculation, value);
                }
                _excludeMaterialCostsFromMarginCalculation = value;
                OnPropertyChanged();
            }
        }

        public bool _applyHandlingFeePerFile = false;
        public bool ApplyHandlingFeePerFile
        {
            get => _applyHandlingFeePerFile;
            set
            {
                if (_applyHandlingFeePerFile == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ApplyHandlingFeePerFile, value);
                }
                _applyHandlingFeePerFile = value;
                OnPropertyChanged();
            }
        }

        double _failRate = 5;
        public double FailRate
        {
            get => _failRate;
            set
            {
                if (_failRate == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_FailRate, value);
                }
                _failRate = value;
                OnPropertyChanged();
            }
        }

        int _pieces = 1;
        public int Pieces
        {
            get => _pieces;
            set
            {
                if (_pieces != value)
                {
                    _pieces = value;
                    OnPropertyChanged();
                }
            }
        }

        double _duration = 0;
        public double Duration
        {
            get => _duration;
            set
            {
                if (_duration != value)
                {
                    _duration = value;
                    OnPropertyChanged();
                }
            }
        }

        double _consumedMaterial = 0;
        public double ConsumedMaterial
        {
            get => _consumedMaterial;
            set
            {
                if (_consumedMaterial != value)
                {
                    _consumedMaterial = value;
                    OnPropertyChanged();
                }
            }
        }

        double _volume = 0;
        public double Volume
        {
            get => _volume;
            set
            {
                if (_volume != value)
                {
                    _volume = value;
                    OnPropertyChanged();
                }
            }
        }

        #endregion

        #region Procedure additions

        #region Filament
        bool _applyNozzleWearCosts = false;
        public bool ApplyNozzleWearCosts
        {
            get => _applyNozzleWearCosts;
            set
            {
                if (_applyNozzleWearCosts == value) return;
                _applyNozzleWearCosts = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_ApplyNozzleWearCosts, value);
                }
                OnPropertyChanged();
            }
        }

        double _nozzleReplacementCosts = 0;
        public double NozzleReplacementCosts
        {
            get => _nozzleReplacementCosts;
            set
            {
                if (_nozzleReplacementCosts == value) return;
                _nozzleReplacementCosts = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_NozzleReplacementCosts, value);
                }
                NozzleWearCostsPerPrintJob = NozzleReplacementCosts > 0 ? NozzleReplacementCosts * (NozzleWearFactorPerPrintJob / 100) : 0;
                OnPropertyChanged();
            }
        }

        double _nozzleWearFactorPerPrintJob = 0;
        public double NozzleWearFactorPerPrintJob
        {
            get => _nozzleWearFactorPerPrintJob;
            set
            {
                if (_nozzleWearFactorPerPrintJob == value) return;
                _nozzleWearFactorPerPrintJob = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_NozzleWearFactorPerPrintJob, value);
                }
                NozzleWearCostsPerPrintJob = NozzleReplacementCosts > 0 ? NozzleReplacementCosts * (NozzleWearFactorPerPrintJob / 100) : 0;
                OnPropertyChanged();
            }
        }

        double _nozzleWearCostsPerPrintJob = 0;
        public double NozzleWearCostsPerPrintJob
        {
            get => _nozzleWearCostsPerPrintJob;
            set
            {
                if (_nozzleWearCostsPerPrintJob == value) return;
                _nozzleWearCostsPerPrintJob = value;
                OnPropertyChanged();
            }
        }

        bool _applyPrintSheetWearCosts = false;
        public bool ApplyPrintSheetWearCosts
        {
            get => _applyPrintSheetWearCosts;
            set
            {
                if (_applyPrintSheetWearCosts == value) return;
                _applyPrintSheetWearCosts = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_ApplyPrintSheetWearCosts, value);
                }
                OnPropertyChanged();
            }
        }

        double _printSheetReplacementCosts = 0;
        public double PrintSheetReplacementCosts
        {
            get => _printSheetReplacementCosts;
            set
            {
                if (_printSheetReplacementCosts == value) return;
                _printSheetReplacementCosts = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_PrintSheetReplacementCosts, value);
                }
                PrintSheetWearCostsPerPrintJob = PrintSheetReplacementCosts > 0 ? PrintSheetReplacementCosts * (PrintSheetWearFactorPerPrintJob / 100) : 0;
                OnPropertyChanged();
            }
        }

        double _printSheetWearFactorPerPrintJob = 0;
        public double PrintSheetWearFactorPerPrintJob
        {
            get => _printSheetWearFactorPerPrintJob;
            set
            {
                if (_printSheetWearFactorPerPrintJob == value) return;
                _printSheetWearFactorPerPrintJob = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_PrintSheetWearFactorPerPrintJob, value);
                }
                PrintSheetWearCostsPerPrintJob = PrintSheetReplacementCosts > 0 ? PrintSheetReplacementCosts * (PrintSheetWearFactorPerPrintJob / 100) : 0;
                OnPropertyChanged();
            }
        }

        double _printSheetWearCostsPerPrintJob = 0;
        public double PrintSheetWearCostsPerPrintJob
        {
            get => _printSheetWearCostsPerPrintJob;
            set
            {
                if (_printSheetWearCostsPerPrintJob == value) return;
                _printSheetWearCostsPerPrintJob = value;
                OnPropertyChanged();
            }
        }

        bool _applyMultiMaterialCosts = false;
        public bool ApplyMultiMaterialCosts
        {
            get => _applyMultiMaterialCosts;
            set
            {
                if (_applyMultiMaterialCosts == value) return;
                _applyMultiMaterialCosts = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_ApplyMultiMaterialCosts, value);
                }
                OnPropertyChanged();
            }
        }

        double _multiMaterialChangeCosts = 0;
        public double MultiMaterialChangeCosts
        {
            get => _multiMaterialChangeCosts;
            set
            {
                if (_multiMaterialChangeCosts == value) return;
                _multiMaterialChangeCosts = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_MultiMaterialChangeCosts, value);
                }
                OnPropertyChanged();
            }
        }

        double _multiMaterialChangesPerPrint = 0;
        public double MultiMaterialChangesPerPrint
        {
            get => _multiMaterialChangesPerPrint;
            set
            {
                if (_multiMaterialChangesPerPrint == value) return;
                _multiMaterialChangesPerPrint = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_MultiMaterialChangesPerPrint, value);
                }
                OnPropertyChanged();
            }
        }

        bool _multiMaterialAllSelectetMaterialsAreUsed = false;
        public bool MultiMaterialAllSelectetMaterialsAreUsed
        {
            get => _multiMaterialAllSelectetMaterialsAreUsed;
            set
            {
                if (_multiMaterialAllSelectetMaterialsAreUsed == value) return;
                _multiMaterialAllSelectetMaterialsAreUsed = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_MultiMaterialAllSelectetMaterialsAreUsed, value);
                }
                OnPropertyChanged();
            }
        }
        #endregion

        #region Resin

        bool _applyResinGlovesCosts = false;
        public bool ApplyResinGlovesCosts
        {
            get => _applyResinGlovesCosts;
            set
            {
                if (_applyResinGlovesCosts == value) return;
                _applyResinGlovesCosts = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_ApplyGlovesCosts, value);
                }
                OnPropertyChanged();
            }
        }

        double _glovesPerPrintjob = 2;
        public double GlovesPerPrintJob
        {
            get => _glovesPerPrintjob;
            set
            {
                if (_glovesPerPrintjob == value) return;
                _glovesPerPrintjob = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_GlovesPerPrintJob, value);
                }
                OnPropertyChanged();
            }
        }

        double _glovesInPackage = 100d;
        public double GlovesInPackage
        {
            get => _glovesInPackage;
            set
            {
                if (_glovesInPackage == value) return;
                _glovesInPackage = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_GlovesInPackage, value);
                }
                CostPerGlove = GlovesPackagePrice > 0 ? GlovesPackagePrice / GlovesInPackage : 0;
                OnPropertyChanged();
            }
        }

        double _glovesPackagePrice = 0;
        public double GlovesPackagePrice
        {
            get => _glovesPackagePrice;
            set
            {
                if (_glovesPackagePrice == value) return;
                _glovesPackagePrice = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_GlovesPackagePrice, value);
                }
                CostPerGlove = GlovesPackagePrice > 0 ? GlovesPackagePrice / GlovesInPackage : 0;
                OnPropertyChanged();
            }
        }

        double _costPerGlove = 0;
        public double CostPerGlove
        {
            get => _costPerGlove;
            set
            {
                if (_costPerGlove == value) return;
                _costPerGlove = value;
                OnPropertyChanged();
            }
        }

        bool _applyResinFilterCosts = false;
        public bool ApplyResinFilterCosts
        {
            get => _applyResinFilterCosts;
            set
            {
                if (_applyResinFilterCosts == value) return;
                _applyResinFilterCosts = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_ApplyFilterCosts, value);
                }
                OnPropertyChanged();
            }
        }

        double _filtersPerPrintjob = 0.25f;
        public double FiltersPerPrintJob
        {
            get => _filtersPerPrintjob;
            set
            {
                if (_filtersPerPrintjob == value) return;
                _filtersPerPrintjob = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_FiltersPerPrintJob, value);
                }
                OnPropertyChanged();
            }
        }

        double _filtersInPackage = 150d;
        public double FiltersInPackage
        {
            get => _filtersInPackage;
            set
            {
                if (_filtersInPackage == value) return;
                _filtersInPackage = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_FiltersInPackage, value);
                }
                CostPerFilter = GlovesPackagePrice > 0 ? FiltersPackagePrice / FiltersInPackage : 0;
                OnPropertyChanged();
            }
        }

        double _filtersPackagePrice = 0;
        public double FiltersPackagePrice
        {
            get => _filtersPackagePrice;
            set
            {
                if (_filtersPackagePrice == value) return;
                _filtersPackagePrice = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_FiltersPackagePrice, value);
                }
                CostPerFilter = FiltersPackagePrice > 0 ? FiltersPackagePrice / FiltersInPackage : 0;
                OnPropertyChanged();
            }
        }

        double _costPerFilter = 0;
        public double CostPerFilter
        {
            get => _costPerFilter;
            set
            {
                if (_costPerFilter == value) return;
                _costPerFilter = value;
                OnPropertyChanged();
            }
        }

        bool _applyResinWashingCosts = false;
        public bool ApplyResinWashingCosts
        {
            get => _applyResinWashingCosts;
            set
            {
                if (_applyResinWashingCosts == value) return;
                _applyResinWashingCosts = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_ApplyWashingCosts, value);
                }
                OnPropertyChanged();
            }
        }

        double _isopropanolContainerContent = 5;
        public double IsopropanolContainerContent
        {
            get => _isopropanolContainerContent;
            set
            {
                if (_isopropanolContainerContent == value) return;
                _isopropanolContainerContent = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_IsopropanolContainerContent, value);
                }
                CostPerLiterIsopropanol = IsopropanolContainerContent > 0 ? IsopropanolContainerPrice / IsopropanolContainerContent : 0;
                OnPropertyChanged();
            }
        }

        double _isopropanolContainerPrice = 35;
        public double IsopropanolContainerPrice
        {
            get => _isopropanolContainerPrice;
            set
            {
                if (_isopropanolContainerPrice == value) return;
                _isopropanolContainerPrice = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_IsopropanolContainerPrice, value);
                }
                CostPerLiterIsopropanol = IsopropanolContainerContent > 0 ? IsopropanolContainerPrice / IsopropanolContainerContent : 0;
                OnPropertyChanged();
            }
        }

        double _costPerLiterIsopropanol = 0;
        public double CostPerLiterIsopropanol
        {
            get => _costPerLiterIsopropanol;
            set
            {
                if (_costPerLiterIsopropanol == value) return;
                _costPerLiterIsopropanol = value;
                OnPropertyChanged();
            }
        }

        double _isopropanolPerPrintJob = 0.25f;
        public double IsopropanolPerPrintJob
        {
            get => _isopropanolPerPrintJob;
            set
            {
                if (_isopropanolPerPrintJob == value) return;
                _isopropanolPerPrintJob = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_IsopropanolPerPrintJob, value);
                }
                OnPropertyChanged();
            }
        }

        bool _applyResinCuringCosts = false;
        public bool ApplyResinCuringCosts
        {
            get => _applyResinCuringCosts;
            set
            {
                if (_applyResinCuringCosts == value) return;
                _applyResinCuringCosts = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_ApplyCuringCosts, value);
                }
                OnPropertyChanged();
            }
        }

        double _curingCostsPerHour = 1;
        public double CuringCostsPerHour
        {
            get => _curingCostsPerHour;
            set
            {
                if (_curingCostsPerHour == value) return;
                _curingCostsPerHour = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_CuringCostsPerHour, value);
                }
                OnPropertyChanged();
            }
        }

        double _curingDurationInMintues = 5;
        public double CuringDurationInMintues
        {
            get => _curingDurationInMintues;
            set
            {
                if (_curingDurationInMintues == value) return;
                _curingDurationInMintues = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_CuringCostsPerHour, value);
                }
                OnPropertyChanged();
            }
        }

        double _costsForCuring = 0;
        public double CostsForCuring
        {
            get => _costsForCuring;
            set
            {
                if (_costsForCuring == value) return;
                _costsForCuring = value;
                OnPropertyChanged();
            }
        }
        bool _applyResinTankWearCosts = false;
        public bool ApplyResinTankWearCosts
        {
            get => _applyResinTankWearCosts;
            set
            {
                if (_applyResinTankWearCosts == value) return;
                _applyResinTankWearCosts = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_ApplyResinTankWearCosts, value);
                }
                OnPropertyChanged();
            }
        }

        double _resinTankReplacementCosts = 0;
        public double ResinTankReplacementCosts
        {
            get => _resinTankReplacementCosts;
            set
            {
                if (_resinTankReplacementCosts == value) return;
                _resinTankReplacementCosts = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_ResinTankReplacementCosts, value);
                }
                ResinTankWearCostsPerPrintJob = ResinTankReplacementCosts > 0 ? ResinTankReplacementCosts * (ResinTankWearFactorPerPrintJob / 100) : 0;
                OnPropertyChanged();
            }
        }

        double _resinTankWearFactorPerPrintJob = 0;
        public double ResinTankWearFactorPerPrintJob
        {
            get => _resinTankWearFactorPerPrintJob;
            set
            {
                if (_resinTankWearFactorPerPrintJob == value) return;
                _resinTankWearFactorPerPrintJob = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_ResinTankWearFactorPerPrintJob, value);
                }
                ResinTankWearCostsPerPrintJob = ResinTankReplacementCosts > 0 ? ResinTankReplacementCosts * (ResinTankWearFactorPerPrintJob / 100) : 0;
                OnPropertyChanged();
            }
        }

        double _resinTankWearCostsPerPrintJob = 0;
        public double ResinTankWearCostsPerPrintJob
        {
            get => _resinTankWearCostsPerPrintJob;
            set
            {
                if (_resinTankWearCostsPerPrintJob == value) return;
                _resinTankWearCostsPerPrintJob = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #region Powder

        bool _applySLSRefreshing = false;
        public bool ApplySLSRefreshing
        {
            get => _applySLSRefreshing;
            set
            {
                if (_applySLSRefreshing == value) return;
                _applySLSRefreshing = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_SLS_ApplyRefreshing, value);
                }
                OnPropertyChanged();
            }
        }

        double _powderInBuildArea = 0;
        public double PowderInBuildArea
        {
            get => _powderInBuildArea;
            set
            {
                if (_powderInBuildArea == value) return;
                _powderInBuildArea = value;
                OnPropertyChanged();

            }
        }

        double _powderRefreshRate = 30;
        public double PowderRefreshRate
        {
            get => _powderRefreshRate;
            set
            {
                if (_powderRefreshRate == value) return;
                _powderRefreshRate = value;
                OnPropertyChanged();

            }
        }

        double _refreshedPowder = 0;
        public double RefreshedPowder
        {
            get => _refreshedPowder;
            set
            {
                if (_refreshedPowder == value) return;
                _refreshedPowder = value;
                OnPropertyChanged();

            }
        }
        #endregion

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
                OnPropertyChanged();
            }
        }

        ObservableCollection<Gcode> _gcodes = new();
        public ObservableCollection<Gcode> Gcodes
        {
            get => _gcodes;
            set
            {
                if (_gcodes != value)
                {
                    _gcodes = value;
                    OnPropertyChanged();
                }
            }
        }

        File3d _file;
        public File3d SingleFile
        {
            get => _file;
            set
            {
                if (_file == value) return;
                _file = value;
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

        IList _selectedFiles = new ArrayList();
        public IList SelectedFiles
        {
            get => _selectedFiles;
            set
            {
                if (Equals(value, _selectedFiles))
                    return;

                _selectedFiles = value;
                OnPropertyChanged();
            }
        }

        IList _selectedGcodeFiles = new ArrayList();
        public IList SelectedGcodeFiles
        {
            get => _selectedGcodeFiles;
            set
            {
                TotalFileCount = SelectedGcodeFiles.Count + SelectedStlFiles.Count;
                if (Equals(value, _selectedGcodeFiles))
                    return;
                _selectedGcodeFiles = value;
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

        #endregion

        #region Stl
        Stl _stlFile;
        public Stl StlFile
        {
            get => _stlFile;
            set
            {
                if (_stlFile != value)
                {
                    _stlFile = value;
                    OnPropertyChanged();
                }
            }
        }

        ObservableCollection<Stl> _stlFiles = new();
        public ObservableCollection<Stl> StlFiles
        {
            get => _stlFiles;
            set
            {
                if (_stlFiles != value)
                {
                    _stlFiles = value;
                    OnPropertyChanged();
                }
            }
        }

        IList _selectedStlFiles = new ArrayList();
        public IList SelectedStlFiles
        {
            get => _selectedStlFiles;
            set
            {
                TotalFileCount = SelectedGcodeFiles.Count + SelectedStlFiles.Count;
                if (Equals(value, _selectedStlFiles))
                    return;

                _selectedStlFiles = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region TotalFiles
        int _totalFilesCount = 0;
        public int TotalFileCount
        {
            get => _totalFilesCount;
            set
            {
                if (_totalFilesCount == value) return;
                _totalFilesCount = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #endregion

        #region Settings 
        bool _listViewItemTemplate = true;
        public bool ListViewItemTemplate
        {
            get => _listViewItemTemplate;
            set
            {
                if (_listViewItemTemplate == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ListViewItemTemplate, value);
                }
                _listViewItemTemplate = value;
                OnPropertyChanged();
            }
        }

        bool _showCalculationResult = true;
        public bool ShowCalculationResultPopup
        {
            get => _showCalculationResult;
            set
            {
                if (_showCalculationResult == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_OpenCalculationResultView, value);
                }
                _showCalculationResult = value;
                OnPropertyChanged();

            }
        }

        bool _applyEnergyCosts = false;
        public bool ApplyEnergyCosts
        {
            get => _applyEnergyCosts;
            set
            {
                if (_applyEnergyCosts == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ApplyEnergyCosts, value);
                }
                _applyEnergyCosts = value;
                OnPropertyChanged();

            }
        }

        bool _applyProcedureSpecificAdditions = false;
        public bool ApplyProcedureSpecificAdditions
        {
            get => _applyProcedureSpecificAdditions;
            set
            {
                if (_applyProcedureSpecificAdditions == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ApplyProcedureSpecificAdditions, value);
                }
                _applyProcedureSpecificAdditions = value;
                OnPropertyChanged();
            }
        }

        Printer3dType _type = Printer3dType.FDM;
        public Printer3dType Type
        {
            get => _type;
            set
            {
                if (_type == value) return;
                _type = value;
                OnPropertyChanged();
            }
        }

        Material3dFamily _procedure = Material3dFamily.Filament;
        public Material3dFamily Procedure
        {
            get => _procedure;
            set
            {
                if (_procedure == value) return;
                _procedure = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_LastProcedure, value);
                }
                OnPropertyChanged();
            }
        }

        IList _proceduresList = new ArrayList();
        public IList ProceduresList
        {
            get => _proceduresList;
            set
            {
                if (_proceduresList.Equals(value)) return;
                _proceduresList = value;
                OnPropertyChanged();
            }
        }

        int _procedureTabIndex = 0;
        public int ProcedureTabIndex
        {
            get => _procedureTabIndex;
            set
            {
                if (_procedureTabIndex == value)
                    return;
                _procedureTabIndex = value;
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

        bool _applyCustomAdditions = false;
        public bool ApplyCustomAdditions
        {
            get => _applyCustomAdditions;
            set
            {
                if (_applyCustomAdditions == value) return;
                _applyCustomAdditions = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ApplyCustomAdditions, value);
                }
                OnPropertyChanged();
            }
        }

        ObservableCollection<CustomAddition> _customAdditions = new();
        public ObservableCollection<CustomAddition> CustomAdditions
        {
            get => _customAdditions;
            set
            {
                if (_customAdditions == value) return;
                _customAdditions = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_CustomAdditions, value);
                }
                OnPropertyChanged();
            }
        }

        CustomAddition _customAddition;
        public CustomAddition CustomAddition
        {
            get => _customAddition;
            set
            {
                if (_customAddition == value) return;
                _customAddition = value;
                OnPropertyChanged();
            }
        }

        IList _selectedCustomAdditions = new ArrayList();
        public IList SelectedCustomAdditions
        {
            get => _selectedCustomAdditions;
            set
            {
                if (Equals(value, _selectedCustomAdditions)) return;

                _selectedCustomAdditions = value;
                OnPropertyChanged();
            }
        }

        public double _powerLevel = 75;
        public double PowerLevel
        {
            get => _powerLevel;
            set
            {
                if (_powerLevel == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_PowerLevel, value);
                }
                _powerLevel = value;
                OnPropertyChanged();
            }
        }

        public double _energyCosts = 0;
        public double EnergyCosts
        {
            get => _energyCosts;
            set
            {
                if (_energyCosts == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_EnergyCosts, value);
                }
                _energyCosts = value;
                OnPropertyChanged();
            }
        }

        double _handlingFee = 5;
        public double HandlingFee
        {
            get => _handlingFee;
            set
            {
                if (_handlingFee == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_HandlingFee, value);
                }
                _handlingFee = value;
                OnPropertyChanged();
            }
        }

        public bool _applyTaxRate = false;
        public bool ApplyTaxRate
        {
            get => _applyTaxRate;
            set
            {
                if (_applyTaxRate == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ApplyTaxRate, value);
                }
                _applyTaxRate = value;
                OnPropertyChanged();
            }
        }

        public double _taxRate = 19;
        public double Taxrate
        {
            get => _taxRate;
            set
            {
                if (_taxRate == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_TaxRate, value);
                }
                _taxRate = value;
                OnPropertyChanged();
            }
        }

        bool _showGcodeInfos = false;
        public bool ShowGcodeInfos
        {
            get => _showGcodeInfos;
            set
            {
                if (_showGcodeInfos == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ShowGcodeInfos, value);
                }
                _showGcodeInfos = value;
                OnPropertyChanged();
            }
        }

        bool _showGcodeGrid = false;
        public bool ShowGcodeGrid
        {
            get => _showGcodeGrid;
            set
            {
                if (_showGcodeGrid == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ShowGcodeGrid, value);
                }
                _showGcodeGrid = value;
                OnPropertyChanged();
            }
        }

        bool _applyCustomer = false;
        public bool ApplyCustomer
        {
            get => _applyCustomer;
            set
            {
                if (_applyCustomer == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ApplyCustomer, value);
                }
                _applyCustomer = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Search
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
                        string[] patterns = _searchPrinter.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                        if (patterns.Length == 1 || patterns.Length == 0)
                            return p.Name.ToLower().Contains(_searchPrinter.ToLower());
                        else
                        {
                            return patterns.Any(p.Name.ToLower().Contains) || patterns.Any(p.Printer.Manufacturer.Name.ToLower().Contains);
                        }
                    };
                    OnPropertyChanged(nameof(SearchPrinter));
                }
            }
        }

        string _searchOffer = string.Empty;
        public string SearchOffer
        {
            get => _searchOffer;
            set
            {
                if (_searchOffer != value)
                {
                    _searchOffer = value;

                    CalculationViews.Refresh();

                    ICollectionView view = CollectionViewSource.GetDefaultView(CalculationViews);
                    IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
                    view.Filter = o =>
                    {
                        CalculationViewInfo p = o as CalculationViewInfo;
                        string[] patterns = _searchOffer.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                        if (patterns.Length == 1 || patterns.Length == 0)
                            return p.Name.ToLower().Contains(_searchOffer.ToLower());
                        else
                        {
                            return patterns.Any(p.Name.ToLower().Contains) || patterns.Any(p.Calculation.Name.ToLower().Contains);
                        }
                    };
                    OnPropertyChanged();
                }
            }
        }

        string _searchMaterial = string.Empty;
        public string SearchMaterial
        {
            get => _searchMaterial;
            set
            {
                if (_searchMaterial != value)
                {
                    _searchMaterial = value;

                    MaterialViews.Refresh();

                    ICollectionView view = CollectionViewSource.GetDefaultView(MaterialViews);
                    IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
                    view.Filter = o =>
                    {
                        MaterialViewInfo m = o as MaterialViewInfo;
                        string[] patterns = _searchMaterial.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                        if (patterns.Length == 1 || patterns.Length == 0)
                            return m.Name.ToLower().Contains(_searchMaterial.ToLower()) || m.Material.SKU.ToLower().Contains(_searchMaterial.ToLower());
                        else
                        {
                            return patterns.Any(m.Name.ToLower().Contains) || patterns.Any(m.Material.SKU.ToLower().Contains);
                        }
                    };

                    OnPropertyChanged(nameof(SearchMaterial));
                }
            }
        }

        string _searchWorksteps = string.Empty;
        public string SearchWorksteps
        {
            get => _searchWorksteps;
            set
            {
                if (_searchWorksteps != value)
                {
                    _searchWorksteps = value;

                    WorkstepViews.Refresh();

                    ICollectionView view = CollectionViewSource.GetDefaultView(WorkstepViews);
                    IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
                    view.Filter = o =>
                    {
                        WorkstepViewInfo m = o as WorkstepViewInfo;
                        string[] patterns = _searchWorksteps.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                        if (patterns.Length == 1 || patterns.Length == 0)
                            return m.Name.ToLower().Contains(_searchWorksteps.ToLower());
                        else
                        {
                            return patterns.Any(m.Name.ToLower().Contains) || patterns.Any(m.Workstep.Category.Name.ToLower().Contains);
                        }
                    };

                    OnPropertyChanged(nameof(SearchWorksteps));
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

        #region EnumCollections

        #region CalculationTypes
        ObservableCollection<CustomAdditionCalculationType> _calculationTypes = new(
            Enum.GetValues(typeof(CustomAdditionCalculationType)).Cast<CustomAdditionCalculationType>().ToList()
            );
        public ObservableCollection<CustomAdditionCalculationType> CalculationTypes
        {
            get => _calculationTypes;
            set
            {
                if (_calculationTypes == value) return;

                _calculationTypes = value;
                OnPropertyChanged();

            }
        }

        #endregion

        #region PrinterTypes
        ObservableCollection<Printer3dType> _printerTypes = new(
            Enum.GetValues(typeof(Printer3dType)).Cast<Printer3dType>().ToList()
            );
        public ObservableCollection<Printer3dType> PrinterTypes
        {
            get => _printerTypes;
            set
            {
                if (_printerTypes == value) return;

                _printerTypes = value;
                OnPropertyChanged();

            }
        }

        #endregion

        #region Procedures
        ObservableCollection<Material3dFamily> _procedures = new(
            Enum.GetValues(typeof(Material3dFamily)).Cast<Material3dFamily>().ToList()
            );
        public ObservableCollection<Material3dFamily> Procedures
        {
            get => _procedures;
            set
            {
                if (_procedures == value) return;
                _procedures = value;
                OnPropertyChanged();

            }
        }

        #endregion

        #region Units
        ObservableCollection<Unit> _units = new(Enum.GetValues(typeof(Unit)).Cast<Unit>().ToList());
        public ObservableCollection<Unit> Units
        {
            get => _units;
            set
            {
                if (_units == value) return;
                _units = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #endregion

        #region Constructor
        public DashboardCalculatorViewModel(IDialogCoordinator dialog, DashboardTabContentType TabName)
        {
            TabContentType = TabName;

            _dialogCoordinator = dialog;
            RegisterMessages();

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            SharedCalculatorInstance.OnCalculationsChanged += SharedCalculatorInstance_OnCalculationsChanged;
            SharedCalculatorInstance.OnSelectedCalculationChanged += SharedCalculatorInstance_OnSelectedCalculationChanged;

            SharedCalculatorInstance.OnGcodesChanged += SharedCalculatorInstance_OnGcodesChanged;
            SharedCalculatorInstance.OnSelectedGcodeChanged += SharedCalculatorInstance_OnSelectedGcodeChanged;

            Printers.CollectionChanged += Printers_CollectionChanged;
            Materials.CollectionChanged += Materials_CollectionChanged;
            Worksteps.CollectionChanged += Worksteps_CollectionChanged;

            Calculations = SharedCalculatorInstance.Calculations;
            Calculations.CollectionChanged += Calculations_CollectionChanged;

            Gcode = SharedCalculatorInstance.Gcode;
            Gcodes = new ObservableCollection<Gcode>(SharedCalculatorInstance.Gcodes);
            Gcodes.CollectionChanged += Gcodes_CollectionChanged;
            //StlFiles.CollectionChanged += StlFiles_CollectionChanged;

            CreatePrinterViewInfos();
            CreateMaterialViewInfos();
            CreateWorkstepViewInfos();

            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
        }

        void RegisterMessages()
        {
            //WeakReferenceMessenger.Default.Register<GcodesChangedMessage>(this, GcodesChangedAction);
            WeakReferenceMessenger.Default.Register<DashboardCalculatorViewModel, SettingsChangedEventArgs>(this, static (r, m) => r.SettingsChangedAction(m));
            WeakReferenceMessenger.Default.Register<DashboardCalculatorViewModel, Calculation3d>(this, static async (r, m) => await r.CalculationReceivedAsync(m));
            WeakReferenceMessenger.Default.Register<DashboardCalculatorViewModel, CalculationsChangedMessage>(this, static (r, m) => r.CalculationsChangedAction(m));
            WeakReferenceMessenger.Default.Register<DashboardCalculatorViewModel, GcodesParseMessage>(this, static async (r, m) => await r.GcodeParseActionAsync(m));
            WeakReferenceMessenger.Default.Register<DashboardCalculatorViewModel, CalculationActionMessage>(this, static async (r, m) => await r.CalculationActionAsync(m));
        }
        #endregion

        #region Messages
        void SettingsChangedAction(SettingsChangedEventArgs msg)
        {
            if (msg != null)
            {

            }
        }
        async Task CalculationReceivedAsync(Calculation3d msg)
        {
            if (msg != null)
            {
                await LoadCalculation(msg);
            }
        }
        async Task GcodeParseActionAsync(GcodesParseMessage msg)
        {
            if (msg != null)
            {
                cts = new CancellationTokenSource();
                foreach (List<string> files in msg.GcodeFiles)
                {
                    List<Task> tasks = new();
                    foreach (string file in files)
                    {
                        Gcode gc = new(file);
                        GcodesQueue.Add(gc);
                        tasks.Add(Task.Run(async () =>
                        {
                            try
                            {
                                Progress<int> prog = new(percent =>
                                {
                                    gc.Progress = percent;
                                });

                                bool preferSlicerCommentRead = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.GcodeParser_PreferValuesInCommentsFromKnownSlicers, true);
                                gc = await GcodeParser.Instance.FromGcodeAsync(
                                    gc, prog, cts.Token, preferSlicerCommentRead, msg.SlicerConfig);

                                Application.Current.Dispatcher.Invoke(() =>
                                {
                                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventGcodeFileParseSucceededFormated, gc.FileName, gc.ParsingDuration.ToString()));
                                    Files.Add(new File3d()
                                    {
                                        FileName = gc.FileName,
                                        Name = gc.FileName,
                                        FilePath = gc.FilePath,
                                        PrintTime = gc.PrintTime,
                                        Volume = gc.ExtrudedFilamentVolume,
                                    });
                                    Gcodes.Add(gc);
                                    _ = GcodesQueue.Remove(gc);
                                });

                            }
                            catch (Exception exc)
                            {
                                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                                EventManager.Instance.LogError(exc);
                            }
                        }));
                    }
                    await Task.WhenAll(tasks);
                }

            }
        }
        void CalculationsChangedAction(CalculationsChangedMessage msg)
        {
            if (msg != null)
            {
                if (msg.Calculation == null)
                {
                    return;
                }

                switch (msg.Action)
                {
                    case MessagingAction.Add:
                        if (!Calculations.Contains(msg.Calculation))
                        {
                            Calculations.Add(msg.Calculation);
                        }

                        break;
                    case MessagingAction.Remove:
                        Calculation3d calculation = Calculations.FirstOrDefault(calc => calc.Id == msg.Calculation.Id);
                        if (calculation != null)
                        {
                            _ = Calculations.Remove(calculation);
                        }
                        break;
                    case MessagingAction.Invalidate:
                        CreateCalculationViewInfos();
                        break;
                    case MessagingAction.SetSelected:
                        break;
                    case MessagingAction.ClearHelixView:
                        break;
                    default:
                        break;
                }
            }
        }
        async Task CalculationActionAsync(CalculationActionMessage msg)
        {
            try
            {
                if (msg != null)
                {
                    if (msg.CalculationId == Guid.Empty)
                    {
                        return;
                    }
                    Calculation3d calc = Calculations.FirstOrDefault(c => c.Id == msg.CalculationId);
                    if (calc == null)
                    {
                        return;
                    }
                    if (!calc.IsCalculated)
                    {
                        calc.CalculateCosts();
                    }
                    switch (msg.Action)
                    {
                        case CalculationMessagingAction.Add:
                            break;
                        case CalculationMessagingAction.Remove:
                            break;
                        case CalculationMessagingAction.SetSelected:
                            Calculation = calc;
                            break;
                        case CalculationMessagingAction.LoadIntoCalculator:
                            LoadCalculationIntoCalculatorFromTemplateAction(calc);
                            break;
                        case CalculationMessagingAction.Show:
                            await ShowCalculationResult(calc);
                            break;
                        case CalculationMessagingAction.Save:
                            await SaveCalculationFromTemplateAction(calc);
                            break;
                        case CalculationMessagingAction.Invalidate:
                            break;
                        case CalculationMessagingAction.Export:
                            await ExportCalculationAction(calc);
                            break;
                        case CalculationMessagingAction.ExportExcel:
                            await ExportCalculationToExcelAction();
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
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        void CustomAdditions_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(CustomAdditions));
            DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_CustomAdditions, CustomAdditions);
        }

        void StlFiles_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(StlFiles));
        }

        void Gcodes_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(Gcodes));
        }

        void Calculations_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(Calculations));
            OnPropertyChanged(nameof(TotalPrice));
            OnPropertyChanged(nameof(TotalPrintTime));
            CreateCalculationViewInfos();
            try
            {
                if (e != null)
                {
                    switch (e.Action)
                    {
                        case NotifyCollectionChangedAction.Add:
                            foreach (var calc in e.NewItems)
                            {
                                Calculation3d newItem = (Calculation3d)calc;
                                if (newItem == null)
                                    continue;
                                SharedCalculatorInstance.AddCalculation(newItem);
                                //WeakReferenceMessenger.Default.Send(new CalculationsChangedMessage() { Calculation = newItem, Action = MessagingAction.Add });
                            }

                            break;
                        case NotifyCollectionChangedAction.Remove:
                            foreach (var calc in e.OldItems)
                            {
                                Calculation3d newItem = (Calculation3d)calc;
                                if (newItem == null)
                                    continue;
                                SharedCalculatorInstance.RemoveCalculation(newItem);
                                //WeakReferenceMessenger.Default.Send(new CalculationsChangedMessage() { Calculation = newItem, Action = MessagingAction.Remove });
                            }
                            break;
                        case NotifyCollectionChangedAction.Replace:
                            break;
                        case NotifyCollectionChangedAction.Move:
                            break;
                        case NotifyCollectionChangedAction.Reset:
                            SharedCalculatorInstance.Calculations.Clear();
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

        void Worksteps_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            CreateWorkstepViewInfos();
            //SettingsManager.Save();
        }

        void Materials_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            CreateMaterialViewInfos();
            //SettingsManager.Save();
        }
        void Printers_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            CreatePrinterViewInfos();
            //SettingsManager.Save();
        }

        #region SharedInstance
        void SharedCalculatorInstance_OnSelectedCalculationChanged(object sender, CalculationChangedEventArgs e)
        {
            if (e != null)
            {
                Calculation = e.NewCalculation;
                /*
                Task.Run(async() =>
                {
                    // Update the files from the database on Calculation change
                    for (int j = 0; j < Calculation.Files?.Count; j++)
                    {
                        File3d file = await DatabaseHandler.Instance.GetFileWithChildrenAsync(Calculation.Files[j].Id);
                        DispatchManager.UpdateUIThreadSave(() => Calculation.Files[j] = file);
                    }
                });
                */
            }
        }

        void SharedCalculatorInstance_OnCalculationsChanged(object sender, CalculationsChangedEventArgs e)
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
            }
        }

        void SharedCalculatorInstance_OnSelectedGcodeChanged(object sender, GcodeChangedEventArgs e)
        {
            if (e != null)
            {
                Gcode = e.NewGcode;
            }
        }

        void SharedCalculatorInstance_OnGcodesChanged(object sender, GcodesChangedEventArgs e)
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
                                Files.Add(new File3d()
                                {
                                    Id = gc.Id,
                                    FileName = gc.FileName,
                                    Name = gc.FileName,
                                    FilePath = gc.FilePath,
                                    PrintTime = gc.PrintTime,
                                    Volume = gc.ExtrudedFilamentVolume,
                                });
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
        #endregion

        #endregion

        #region Command & Actions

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
                    LoadCustomersAction(),
                    LoadCalculationProfilesAction(),
                    LoadPrintersAction(),
                    LoadMaterialsAction(),
                    LoadWorkstepsAction(),
                    LoadCustomAdditionsAction(),
                    LoadCalculationsAction(),
                };
                await Task.WhenAll(tasks);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.General_NewCalculationWhenCalculate,
                        ApplicationSettingsKey.General_OpenCalculationResultView,

                        ApplicationSettingsKey.GcodeMultiParse_ExpandView,
                        ApplicationSettingsKey.GcodeMultiParse_ProfileWidth,

                        ApplicationSettingsKey.Calculation_DefaultMaterialsLib,
                        ApplicationSettingsKey.Calculation_DefaultPrintersLib,
                        ApplicationSettingsKey.Calculation_DefaultWorkstepsLib,

                        ApplicationSettingsKey.Calculation_ApplyCustomer,
                        ApplicationSettingsKey.Calculation_SelectedInfoTab,
                        ApplicationSettingsKey.Calculation_ShowGcodeInfos,
                        ApplicationSettingsKey.Calculation_ShowGcodeGrid,
                        ApplicationSettingsKey.Calculation_Margin,
                        ApplicationSettingsKey.Calculation_FailRate,
                        ApplicationSettingsKey.Calculation_ListViewItemTemplate,

                        ApplicationSettingsKey.Calculation_ApplyEnergyCosts,
                        ApplicationSettingsKey.Calculation_EnergyCosts,
                        ApplicationSettingsKey.Calculation_PowerLevel,
                        ApplicationSettingsKey.Calculation_HandlingFee,

                        ApplicationSettingsKey.Calculation_ApplyTaxRate,
                        ApplicationSettingsKey.Calculation_TaxRate,

                        ApplicationSettingsKey.Calculation_ApplyEnhancedMarginSettings,
                        ApplicationSettingsKey.Calculation_ExcludeWorkstepsFromMarginCalculation,
                        ApplicationSettingsKey.Calculation_ExcludeHandlingFeeFromMarginCalculation,
                        ApplicationSettingsKey.Calculation_ExcludePrinterCostsFromMarginCalculation,
                        ApplicationSettingsKey.Calculation_ExcludeMaterialCostsFromMarginCalculation,
                        ApplicationSettingsKey.Calculation_ApplyHandlingFeePerFile,

                        ApplicationSettingsKey.Calculation_ApplyProcedureSpecificAdditions,
                        ApplicationSettingsKey.Calculation_LastProcedure,

                        ApplicationSettingsKey.Calculation_SLS_ApplyRefreshing,

                        ApplicationSettingsKey.Calculation_Resin_ApplyGlovesCosts,
                        ApplicationSettingsKey.Calculation_Resin_GlovesPerPrintJob,
                        ApplicationSettingsKey.Calculation_Resin_GlovesInPackage,
                        ApplicationSettingsKey.Calculation_Resin_GlovesPackagePrice,

                        ApplicationSettingsKey.Calculation_Resin_ApplyFilterCosts,
                        ApplicationSettingsKey.Calculation_Resin_FiltersPerPrintJob,
                        ApplicationSettingsKey.Calculation_Resin_FiltersInPackage,
                        ApplicationSettingsKey.Calculation_Resin_FiltersPackagePrice,

                        ApplicationSettingsKey.Calculation_Resin_ApplyWashingCosts,
                        ApplicationSettingsKey.Calculation_Resin_IsopropanolContainerContent,
                        ApplicationSettingsKey.Calculation_Resin_IsopropanolContainerPrice,
                        ApplicationSettingsKey.Calculation_Resin_IsopropanolPerPrintJob,

                        ApplicationSettingsKey.Calculation_Resin_ApplyCuringCosts,
                        ApplicationSettingsKey.Calculation_Resin_CuringCostsPerHour,
                        ApplicationSettingsKey.Calculation_Resin_CuringDurationInMinutes,

                        ApplicationSettingsKey.Calculation_Resin_ApplyResinTankWearCosts,
                        ApplicationSettingsKey.Calculation_Resin_ResinTankReplacementCosts,
                        ApplicationSettingsKey.Calculation_Resin_ResinTankWearFactorPerPrintJob,

                        ApplicationSettingsKey.Calculation_Filament_ApplyNozzleWearCosts,
                        ApplicationSettingsKey.Calculation_Filament_NozzleReplacementCosts,
                        ApplicationSettingsKey.Calculation_Filament_NozzleWearFactorPerPrintJob,

                        ApplicationSettingsKey.Calculation_Filament_ApplyPrintSheetWearCosts,
                        ApplicationSettingsKey.Calculation_Filament_PrintSheetReplacementCosts,
                        ApplicationSettingsKey.Calculation_Filament_PrintSheetWearFactorPerPrintJob,

                        ApplicationSettingsKey.Calculation_Filament_ApplyMultiMaterialCosts,
                        ApplicationSettingsKey.Calculation_Filament_MultiMaterialChangeCosts,
                        ApplicationSettingsKey.Calculation_Filament_MultiMaterialChangesPerPrint,
                        ApplicationSettingsKey.Calculation_Filament_MultiMaterialAllSelectetMaterialsAreUsed,

                        ApplicationSettingsKey.Calculation_ApplyCustomAdditions,
                        //ApplicationSettingsKey.Calculation_CustomAdditions,

                        ApplicationSettingsKey.OctoPrint_ShowFunctions,

                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            // General
                            NewCalculationWhenCalculate = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.General_NewCalculationWhenCalculate);
                            ShowCalculationResultPopup = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.General_OpenCalculationResultView);

                            // View
                            ExpandGcodeMultiParserView = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.GcodeMultiParse_ExpandView);
                            _tempGcodeMultiParseWidth = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.GcodeMultiParse_ProfileWidth);
                            GcodeMultiParserWidth = ExpandGcodeMultiParserView ?
                                new GridLength(_tempGcodeMultiParseWidth) :
                                new GridLength(GlobalStaticConfiguration.GcodeMultiParser_WidthCollapsed);

                            // Defaults
                            if (IsInitialVisit)
                            {
                                DefaultMaterials = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<Material3d>>(settings, ApplicationSettingsKey.Calculation_DefaultMaterialsLib, new());
                                DefaultPrinters = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<Printer3d>>(settings, ApplicationSettingsKey.Calculation_DefaultPrintersLib, new());
                                DefaultWorksteps = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<Workstep>>(settings, ApplicationSettingsKey.Calculation_DefaultWorkstepsLib, new());
                            }
                            // Calculation
                            ApplyCustomer = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ApplyCustomer);
                            SelectedInfoTab = DatabaseHandler.Instance.GetSettingsObject<int>(settings, ApplicationSettingsKey.Calculation_SelectedInfoTab, 0);
                            ShowGcodeInfos = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ShowGcodeInfos);
                            ShowGcodeGrid = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ShowGcodeGrid);
                            Margin = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Margin, 50);
                            FailRate = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_FailRate, 5);
                            ListViewItemTemplate = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ListViewItemTemplate);

                            ApplyEnergyCosts = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ApplyEnergyCosts);
                            EnergyCosts = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_EnergyCosts, 0.3);
                            PowerLevel = DatabaseHandler.Instance.GetSettingsObject<int>(settings, ApplicationSettingsKey.Calculation_PowerLevel, 75);
                            HandlingFee = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_HandlingFee, 5);

                            ApplyTaxRate = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ApplyTaxRate);
                            Taxrate = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_TaxRate, 19);

                            ApplyEnhancedMarginSettings = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ApplyEnhancedMarginSettings);
                            ExcludeWorkstepsFromMarginCalculation = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ExcludeWorkstepsFromMarginCalculation);
                            ExcludeHandlingFeeFromMarginCalculation = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ExcludeHandlingFeeFromMarginCalculation, true);
                            ExcludePrinterCostsFromMarginCalculation = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ExcludePrinterCostsFromMarginCalculation);
                            ExcludeMaterialCostsFromMarginCalculation = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ExcludeMaterialCostsFromMarginCalculation);
                            ApplyHandlingFeePerFile = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ApplyHandlingFeePerFile, false);

                            ApplyProcedureSpecificAdditions = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ApplyProcedureSpecificAdditions);
                            Procedure = DatabaseHandler.Instance.GetSettingsObject<Material3dFamily>(settings, ApplicationSettingsKey.Calculation_LastProcedure);

                            ApplySLSRefreshing = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_SLS_ApplyRefreshing);

                            ApplyResinGlovesCosts = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_Resin_ApplyGlovesCosts);
                            GlovesPerPrintJob = DatabaseHandler.Instance.GetSettingsObject<int>(settings, ApplicationSettingsKey.Calculation_Resin_GlovesPerPrintJob, 2);
                            GlovesInPackage = DatabaseHandler.Instance.GetSettingsObject<int>(settings, ApplicationSettingsKey.Calculation_Resin_GlovesInPackage, 50);
                            GlovesPackagePrice = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Resin_GlovesPackagePrice, 20);

                            ApplyResinFilterCosts = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_Resin_ApplyFilterCosts);
                            FiltersPerPrintJob = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Resin_FiltersPerPrintJob, 1);
                            FiltersInPackage = DatabaseHandler.Instance.GetSettingsObject<int>(settings, ApplicationSettingsKey.Calculation_Resin_FiltersInPackage, 100);
                            FiltersPackagePrice = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Resin_FiltersPackagePrice, 10);

                            ApplyResinWashingCosts = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_Resin_ApplyWashingCosts);
                            IsopropanolContainerContent = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Resin_IsopropanolContainerContent, 5);
                            IsopropanolContainerPrice = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Resin_IsopropanolContainerPrice, 50);
                            IsopropanolPerPrintJob = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Resin_IsopropanolPerPrintJob, 0.25);

                            ApplyResinCuringCosts = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_Resin_ApplyCuringCosts);
                            CuringCostsPerHour = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Resin_CuringCostsPerHour, 5);
                            CuringDurationInMintues = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Resin_CuringDurationInMinutes, 10);

                            ApplyResinTankWearCosts = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_Resin_ApplyResinTankWearCosts);
                            ResinTankReplacementCosts = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Resin_ResinTankReplacementCosts, 50);
                            ResinTankWearFactorPerPrintJob = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Resin_ResinTankWearFactorPerPrintJob, 1);

                            ApplyNozzleWearCosts = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_Filament_ApplyNozzleWearCosts);
                            NozzleReplacementCosts = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Filament_NozzleReplacementCosts, 20);
                            NozzleWearFactorPerPrintJob = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Filament_NozzleWearFactorPerPrintJob, 1);

                            ApplyPrintSheetWearCosts = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_Filament_ApplyPrintSheetWearCosts);
                            PrintSheetReplacementCosts = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Filament_PrintSheetReplacementCosts, 40);
                            PrintSheetWearFactorPerPrintJob = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Filament_PrintSheetWearFactorPerPrintJob, 1);

                            ApplyMultiMaterialCosts = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_Filament_ApplyMultiMaterialCosts, false);
                            MultiMaterialChangeCosts = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Filament_MultiMaterialChangeCosts, 1);
                            MultiMaterialChangesPerPrint = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Filament_MultiMaterialChangesPerPrint, 0);
                            MultiMaterialAllSelectetMaterialsAreUsed = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_Filament_MultiMaterialAllSelectetMaterialsAreUsed, true);

                            ApplyCustomAdditions = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ApplyCustomAdditions, false);
                            //CustomAdditions = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<CustomAddition>>(settings, ApplicationSettingsKey.Calculation_CustomAdditions, new());
                            CustomAdditions.CollectionChanged += CustomAdditions_CollectionChanged;

                            // OctoPrint
                            ShowOctoPrintFunctions = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_ShowFunctions, true);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(DashboardCalculatorViewModel));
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

        public ICommand LoadPrintersCommand => new RelayCommand(async (p) => await LoadPrintersAction());
        async Task LoadPrintersAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingPrinters)
                    return;
#if PERFORMANCECHECK
                string name = nameof(LoadPrintersAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingPrinters = true);
                    List<Printer3d> printers = await DatabaseHandler.Instance.GetPrintersWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Printers = new ObservableCollection<Printer3d>(printers) ?? new();
                        CreatePrinterViewInfos();
                        IsLoadingPrinters = false;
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

        public ICommand LoadMaterialsCommand => new RelayCommand(async (p) => await LoadMaterialsAction());
        async Task LoadMaterialsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingMaterials)
                    return;
#if PERFORMANCECHECK
                string name = nameof(LoadMaterialsAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingMaterials = true);
                    List<Material3d> materials = await DatabaseHandler.Instance.GetMaterialsWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Materials = new ObservableCollection<Material3d>(materials) ?? new();
                        CreateMaterialViewInfos();
                        IsLoadingMaterials = false;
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

        public ICommand LoadCustomersCommand => new RelayCommand(async (p) => await LoadCustomersAction());
        async Task LoadCustomersAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
#if PERFORMANCECHECK
                string name = nameof(LoadCustomersAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                await Task.Run(async () =>
                {
                    List<Customer3d> customers = await DatabaseHandler.Instance.GetCustomersWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Customers = new ObservableCollection<Customer3d>(customers) ?? new();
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

        public new ICommand LoadCustomAdditionsCommand => new RelayCommand(async (p) => await LoadCustomAdditionsAction());
        async Task LoadCustomAdditionsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
#if PERFORMANCECHECK
                string name = nameof(LoadCustomAdditionsAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                await Task.Run(async () =>
                {
                    List<CustomAddition> customAdditions = await DatabaseHandler.Instance.GetCustomAdditionsWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        CustomAdditions = new ObservableCollection<CustomAddition>(customAdditions) ?? new();
                        CustomAdditions.CollectionChanged += CustomAdditions_CollectionChanged;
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

        public ICommand LoadWorkstepsCommand => new RelayCommand(async (p) => await LoadWorkstepsAction());
        async Task LoadWorkstepsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingWorksteps)
                    return;
#if PERFORMANCECHECK
                string name = nameof(LoadWorkstepsAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingWorksteps = true);
                    List<Workstep> worksteps = await DatabaseHandler.Instance.GetWorkstepsWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Worksteps = new ObservableCollection<Workstep>(worksteps) ?? new();
                        CreateWorkstepViewInfos();
                        IsLoadingWorksteps = false;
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

        public new ICommand LoadCalculationsCommand => new RelayCommand(async (p) => await LoadCalculationsAction());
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
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Calculations = new ObservableCollection<Calculation3d>(calculations) ?? new();
                        CreateCalculationViewInfos();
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

        public new ICommand LoadCalculationProfilesCommand => new RelayCommand(async (p) => await LoadCalculationProfilesAction());
        async Task LoadCalculationProfilesAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
#if PERFORMANCECHECK
                string name = nameof(LoadCalculationProfilesAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                await Task.Run(async () =>
                {
                    List<Calculation3dProfile> profiles = await DatabaseHandler.Instance.GetCalculationProfilesWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        CalculationProfiles = new ObservableCollection<Calculation3dProfile>(profiles) ?? new();
                        if (CalculationProfile == null)
                        {
                            CalculationProfile = CalculationProfiles?.FirstOrDefault();
                        }
                        //CreateViewInfos();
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

        public ICommand SaveAsCalculationProfileCommand => new RelayCommand(async (p) => await SaveAsCalculationProfileAction(p));
        async Task SaveAsCalculationProfileAction(object parameter)
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                Calculation3dProfile newProfile = null;
                if (parameter is Calculation3dProfile profile)
                {
                    MessageDialogResult overwrite = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOverwriteExistingProfileHeadline,
                        string.Format(Strings.DialogOverwriteExistingProfileFormatContent, profile.Name),
                        MessageDialogStyle.AffirmativeAndNegativeAndSingleAuxiliary,
                        new MetroDialogSettings()
                        {
                            AffirmativeButtonText = Strings.Overwrite,
                            FirstAuxiliaryButtonText = Strings.NoSaveAsNew,
                            NegativeButtonText = Strings.Cancel
                        }
                        );
                    if (overwrite == MessageDialogResult.Affirmative)
                    {
                        newProfile = profile;

                        if (SelectedCustomer is not null && newProfile?.Customers?.Contains(SelectedCustomer) == false)
                        {
                            newProfile.Customers.Add(SelectedCustomer);
                        }
                        newProfile.ApplyEnergyCost = ApplyEnergyCosts;
                        newProfile.EnergyCostsPerkWh = EnergyCosts;
                        newProfile.PowerLevel = PowerLevel;

                        newProfile.ApplyTaxRate = ApplyTaxRate;
                        newProfile.TaxRate = Taxrate;

                        newProfile.FailRate = FailRate;
                        newProfile.MarginRate = Margin;
                        newProfile.HandlingsFee = HandlingFee;

                        newProfile.ApplyNozzleWearCosts = ApplyNozzleWearCosts;
                        newProfile.NozzleReplacementCosts = NozzleReplacementCosts;
                        newProfile.NozzleWearFactorPerPrintJob = NozzleWearFactorPerPrintJob;
                        newProfile.NozzleWearCostsPerPrintJob = NozzleWearCostsPerPrintJob;

                        newProfile.ApplyPrintSheetWearCosts = ApplyPrintSheetWearCosts;
                        newProfile.PrintSheetReplacementCosts = PrintSheetReplacementCosts;
                        newProfile.PrintSheetWearFactorPerPrintJob = PrintSheetWearFactorPerPrintJob;
                        newProfile.PrintSheetWearCostsPerPrintJob = PrintSheetWearCostsPerPrintJob;

                        newProfile.ApplyMultiMaterialCosts = ApplyMultiMaterialCosts;
                        newProfile.MultiMaterialChangeCosts = MultiMaterialChangeCosts;
                        newProfile.MultiMaterialAllSelectetMaterialsAreUsed = MultiMaterialAllSelectetMaterialsAreUsed;
                        newProfile.MultiMaterialChangesPerPrint = MultiMaterialChangesPerPrint;

                        newProfile.ApplyResinGlovesCosts = ApplyResinGlovesCosts;
                        newProfile.GlovesPerPrintJob = GlovesPerPrintJob;
                        newProfile.GlovesInPackage = GlovesInPackage;
                        newProfile.GlovesPackagePrice = GlovesPackagePrice;

                        newProfile.ApplyResinFilterCosts = ApplyResinFilterCosts;
                        newProfile.FiltersPerPrintJob = FiltersPerPrintJob;
                        newProfile.FiltersInPackage = FiltersInPackage;
                        newProfile.FiltersPackagePrice = FiltersPackagePrice;

                        newProfile.ApplyResinWashingCosts = ApplyResinWashingCosts;
                        newProfile.IsopropanolContainerContent = IsopropanolContainerContent;
                        newProfile.IsopropanolContainerPrice = IsopropanolContainerPrice;
                        newProfile.IsopropanolPerPrintJob = IsopropanolPerPrintJob;

                        newProfile.ApplyResinCuringCosts = ApplyResinCuringCosts;
                        newProfile.CuringCostsPerHour = CuringCostsPerHour;
                        newProfile.CuringDurationInMintues = CuringDurationInMintues;

                        newProfile.ApplyResinTankWearCosts = ApplyResinTankWearCosts;
                        newProfile.ResinTankReplacementCosts = ResinTankReplacementCosts;
                        newProfile.ResinTankWearFactorPerPrintJob = ResinTankWearFactorPerPrintJob;
                        newProfile.ResinTankWearCostsPerPrintJob = ResinTankWearCostsPerPrintJob;

                        newProfile.ApplySLSRefreshing = ApplySLSRefreshing;
                        newProfile.PowderInBuildArea = PowderInBuildArea;
                    }
                    else if (overwrite == MessageDialogResult.FirstAuxiliary)
                    {

                    }
                    else
                    {
                        return;
                    }
                }

                // New profile
                if (newProfile == null)
                {
                    string name = await _dialogCoordinator.ShowInputAsync(this,
                        Strings.DialogInputValueHeadline,
                        string.Format(Strings.DialogInputValueFormatContent, Strings.Name),
                        new MetroDialogSettings()
                        {
                            DefaultText = SelectedCustomer?.FullName,
                        }
                        );
                    if (string.IsNullOrEmpty(name))
                    {
                        LogHelper.LogErrorThreadSave(logger, string.Format(
                            Strings.EventExceptionOccurredFormated,
                            nameof(SaveAsCalculationProfileAction),
                            string.Format(Strings.EventEnteredValueWasInvalidFormated), name));
                        EventManager.Instance.LogError(new Exception(string.Format(
                            Strings.EventExceptionOccurredFormated,
                            nameof(SaveAsCalculationProfileAction),
                            string.Format(Strings.EventEnteredValueWasInvalidFormated), name)));
                        return;
                    }
                    newProfile = new()
                    {
                        Name = name,
                        //Customers = new() { SelectedCustomer },

                        ApplyEnergyCost = ApplyEnergyCosts,
                        EnergyCostsPerkWh = EnergyCosts,
                        PowerLevel = PowerLevel,

                        ApplyTaxRate = ApplyTaxRate,
                        TaxRate = Taxrate,

                        FailRate = FailRate,
                        MarginRate = Margin,
                        HandlingsFee = HandlingFee,

                        ApplyNozzleWearCosts = ApplyNozzleWearCosts,
                        NozzleReplacementCosts = NozzleReplacementCosts,
                        NozzleWearFactorPerPrintJob = NozzleWearFactorPerPrintJob,
                        NozzleWearCostsPerPrintJob = NozzleWearCostsPerPrintJob,

                        ApplyPrintSheetWearCosts = ApplyPrintSheetWearCosts,
                        PrintSheetReplacementCosts = PrintSheetReplacementCosts,
                        PrintSheetWearFactorPerPrintJob = PrintSheetWearFactorPerPrintJob,
                        PrintSheetWearCostsPerPrintJob = PrintSheetWearCostsPerPrintJob,

                        ApplyMultiMaterialCosts = ApplyMultiMaterialCosts,
                        MultiMaterialChangeCosts = MultiMaterialChangeCosts,
                        MultiMaterialAllSelectetMaterialsAreUsed = MultiMaterialAllSelectetMaterialsAreUsed,
                        MultiMaterialChangesPerPrint = MultiMaterialChangesPerPrint,

                        ApplyResinGlovesCosts = ApplyResinGlovesCosts,
                        GlovesPerPrintJob = GlovesPerPrintJob,
                        GlovesInPackage = GlovesInPackage,
                        GlovesPackagePrice = GlovesPackagePrice,

                        ApplyResinFilterCosts = ApplyResinFilterCosts,
                        FiltersPerPrintJob = FiltersPerPrintJob,
                        FiltersInPackage = FiltersInPackage,
                        FiltersPackagePrice = FiltersPackagePrice,

                        ApplyResinWashingCosts = ApplyResinWashingCosts,
                        IsopropanolContainerContent = IsopropanolContainerContent,
                        IsopropanolContainerPrice = IsopropanolContainerPrice,
                        IsopropanolPerPrintJob = IsopropanolPerPrintJob,

                        ApplyResinCuringCosts = ApplyResinCuringCosts,
                        CuringCostsPerHour = CuringCostsPerHour,
                        CuringDurationInMintues = CuringDurationInMintues,

                        ApplyResinTankWearCosts = ApplyResinTankWearCosts,
                        ResinTankReplacementCosts = ResinTankReplacementCosts,
                        ResinTankWearFactorPerPrintJob = ResinTankWearFactorPerPrintJob,
                        ResinTankWearCostsPerPrintJob = ResinTankWearCostsPerPrintJob,

                        ApplySLSRefreshing = ApplySLSRefreshing,
                        PowderInBuildArea = PowderInBuildArea,
                    };
                    if (SelectedCustomer != null)
                    {
                        newProfile.Customers = new() { SelectedCustomer };
                    }
                }
                await DatabaseHandler.Instance.SetCalculationProfileWithChildrenAsync(newProfile);
                await LoadCalculationProfilesAction();
                await DispatchManager.UpdateUIThreadSaveAsync(() => CalculationProfile = CalculationProfiles?.FirstOrDefault(profile => profile?.Id == newProfile?.Id) ?? new());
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

        public ICommand DeleteCalculationProfileCommand => new RelayCommand(async (p) => await DeleteCalculationProfileAction(p));
        async Task DeleteCalculationProfileAction(object parameter)
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (parameter is Calculation3dProfile profile)
                {
                    MessageDialogResult delete = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteHeadline,
                        string.Format(Strings.DialogDeleteContent, profile.Name),
                        MessageDialogStyle.AffirmativeAndNegative,
                        new MetroDialogSettings()
                        {
                            AffirmativeButtonText = Strings.Delete,
                            NegativeButtonText = Strings.Cancel
                        }
                        );
                    if (delete == MessageDialogResult.Affirmative)
                    {
                        await DatabaseHandler.Instance.DeleteCalculationProfileAsync(profile);
                    }
                    else
                    {
                        return;
                    }
                }
                await LoadCalculationProfilesAction();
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

        public ICommand LoadFromCalculationProfileCommand => new RelayCommand(async (p) => await LoadFromCalculationProfileAction(p), p => LoadFromCalculationProfileCommand_CanExecute());
        bool LoadFromCalculationProfileCommand_CanExecute() => CalculationProfiles?.Count > 0;

        async Task LoadFromCalculationProfileAction(object parameter)
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (parameter is Calculation3dProfile profile)
                {
                    MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogLoadCalculationPresetsFromProfileHeadline,
                        string.Format(Strings.DialogLoadCalculationPresetsFromProfileFormatContent, profile.Name),
                        MessageDialogStyle.AffirmativeAndNegative,
                        new MetroDialogSettings()
                        {
                            AffirmativeButtonText = Strings.Load,
                            NegativeButtonText = Strings.Cancel,
                        });
                    if (result == MessageDialogResult.Affirmative)
                    {
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            // Load from the profile
                            ApplyEnergyCosts = profile.ApplyEnergyCost;
                            EnergyCosts = profile.EnergyCostsPerkWh;
                            PowerLevel = profile.PowerLevel;

                            ApplyTaxRate = profile.ApplyTaxRate;
                            Taxrate = profile.TaxRate;

                            FailRate = profile.FailRate;
                            Margin = profile.MarginRate;
                            HandlingFee = profile.HandlingsFee;

                            ApplyNozzleWearCosts = profile.ApplyNozzleWearCosts;
                            NozzleReplacementCosts = profile.NozzleReplacementCosts;
                            NozzleWearFactorPerPrintJob = profile.NozzleWearFactorPerPrintJob;
                            NozzleWearCostsPerPrintJob = profile.NozzleWearCostsPerPrintJob;

                            ApplyPrintSheetWearCosts = profile.ApplyPrintSheetWearCosts;
                            PrintSheetReplacementCosts = profile.PrintSheetReplacementCosts;
                            PrintSheetWearFactorPerPrintJob = profile.PrintSheetWearFactorPerPrintJob;
                            PrintSheetWearCostsPerPrintJob = profile.PrintSheetWearCostsPerPrintJob;

                            ApplyMultiMaterialCosts = profile.ApplyMultiMaterialCosts;
                            MultiMaterialChangeCosts = profile.MultiMaterialChangeCosts;
                            MultiMaterialAllSelectetMaterialsAreUsed = profile.MultiMaterialAllSelectetMaterialsAreUsed;
                            MultiMaterialChangesPerPrint = profile.MultiMaterialChangesPerPrint;

                            ApplyResinGlovesCosts = profile.ApplyResinGlovesCosts;
                            GlovesPerPrintJob = profile.GlovesPerPrintJob;
                            GlovesInPackage = profile.GlovesInPackage;
                            GlovesPackagePrice = profile.GlovesPackagePrice;

                            ApplyResinFilterCosts = profile.ApplyResinFilterCosts;
                            FiltersPerPrintJob = profile.FiltersPerPrintJob;
                            FiltersInPackage = profile.FiltersInPackage;
                            FiltersPackagePrice = profile.FiltersPackagePrice;

                            ApplyResinWashingCosts = profile.ApplyResinWashingCosts;
                            IsopropanolContainerContent = profile.IsopropanolContainerContent;
                            IsopropanolContainerPrice = profile.IsopropanolContainerPrice;
                            IsopropanolPerPrintJob = profile.IsopropanolPerPrintJob;

                            ApplyResinCuringCosts = profile.ApplyResinCuringCosts;
                            CuringCostsPerHour = profile.CuringCostsPerHour;
                            CuringDurationInMintues = profile.CuringDurationInMintues;

                            ApplyResinTankWearCosts = profile.ApplyResinTankWearCosts;
                            ResinTankReplacementCosts = profile.ResinTankReplacementCosts;
                            ResinTankWearFactorPerPrintJob = profile.ResinTankWearFactorPerPrintJob;
                            ResinTankWearCostsPerPrintJob = profile.ResinTankWearCostsPerPrintJob;

                            ApplySLSRefreshing = profile.ApplySLSRefreshing;
                            PowderInBuildArea = profile.PowderInBuildArea;
                        });
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        public ICommand EditCalculationProfileCommand => new RelayCommand(async (p) => await EditCalculationProfileAction(p), p => EditCalculationProfileCommand_CanExecute());
        bool EditCalculationProfileCommand_CanExecute() => CalculationProfiles?.Count > 0;
        async Task EditCalculationProfileAction(object parameter)
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (parameter is Calculation3dProfile profile)
                {
                    string name = await _dialogCoordinator.ShowInputAsync(this,
                        Strings.DialogInputValueHeadline,
                        string.Format(Strings.DialogInputValueFormatContent, Strings.Name),
                        new MetroDialogSettings()
                        {
                            DefaultText = profile.Name,
                        });
                    if (!string.IsNullOrEmpty(name) && name != profile.Name)
                    {
                        profile.Name = name;
                        await DatabaseHandler.Instance.SetCalculationProfileWithChildrenAsync(profile);
                        await LoadCalculationProfilesAction();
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
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        #endregion

        #region HostView

        public ICommand OpenDocumentationCommand => new RelayCommand((p) => OpenDocumentationAction(p));
        void OpenDocumentationAction(object parameter)
        {
            string modul = parameter as string;
            if (string.IsNullOrEmpty(modul))
            {
                return;
            }
            switch (modul)
            {
                case "GcodeParser":
                    DocumentationManager.OpenDocumentation(DocumentationIdentifier.GcodeParser);
                    break;

                default:
                    DocumentationManager.OpenDocumentation(DocumentationIdentifier.Default);
                    break;
            }
        }

        public ICommand GoProCommand => new RelayCommand(async (p) => await GoProAction());
        async Task GoProAction()
        {
            try
            {
                string uri = GlobalStaticConfiguration.GoProUri;
                await ConfirmExternalUriHelper.OpenExternalUriAsync(uri, this, _dialogCoordinator, title: Strings.DialogGoProHeadline, content: Strings.DialogGoProContent);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand ClearFormCommand => new RelayCommand((p) => ClearFormAction());
        void ClearFormAction()
        {
            try
            {
                DispatchManager.UpdateUIThreadSave(() =>
                {
                    Name = string.Empty;
                    SelectedPrintersView = DefaultPrinters.Count == 0 ? new ArrayList() : new ArrayList(PrinterViews.OfType<PrinterViewInfo>()
                                    .Where(printerview => DefaultPrinters.Contains(printerview.Printer))
                                    .ToList());
                    SelectedMaterialsView = DefaultMaterials.Count == 0 ? new ArrayList() : new ArrayList(MaterialViews.OfType<MaterialViewInfo>()
                                    .Where(materialview => DefaultMaterials.Contains(materialview.Material))
                                    .ToList());
                    SelectedWorkstepsView = DefaultWorksteps.Count == 0 ? new ArrayList() : new ArrayList(WorkstepViews.OfType<WorkstepViewInfo>()
                                    .Where(workstepview => DefaultWorksteps.Contains(workstepview.Workstep))
                                    .ToList());
                    Files = new ObservableCollection<File3d>();
                    Volume = 0;
                    Duration = 0;
                    Pieces = 1;
                    Gcode = null;
                    Calculation = null;
                    OnPropertyChanged(nameof(CanBeSaved));
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #region Calculation
        public ICommand SendGCodeFilesCommand => new RelayCommand((p) => SendGCodeFilesAction(p));
        void SendGCodeFilesAction(object parameter)
        {
            try
            {
                List<Gcode> failedGcodes = new();
                string printServer = parameter as string;
                if (string.IsNullOrEmpty(printServer)) return;

                //Message to Host to send files

            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand CalculateCommand => new RelayCommand(async (p) => await CalculateAction());
        async Task CalculateAction()
        {
            try
            {
                Calculation3d calculation = Calculations?.FirstOrDefault(calc => calc.Id == Calculation?.Id);
                if (calculation == null || NewCalculationWhenCalculate)
                {
                    calculation = new()
                    {
                        Id = Guid.NewGuid(),
                    };
                }

                ObservableCollection<Printer3d> printers = SelectedPrintersView != null ?
                                new ObservableCollection<Printer3d>(SelectedPrintersView.OfType<PrinterViewInfo>().ToList().Select(p => p.Printer).ToList()) :
                                new ObservableCollection<Printer3d>();
                ObservableCollection<Material3d> materials = SelectedMaterialsView != null ?
                                new ObservableCollection<Material3d>(SelectedMaterialsView.OfType<MaterialViewInfo>().ToList().Select(p => p.Material).ToList()) :
                                new ObservableCollection<Material3d>();

                calculation.Name = Name;
                calculation.Customer = SelectedCustomer;
                calculation.FailRate = FailRate;
                calculation.PowerLevel = PowerLevel;
                calculation.EnergyCostsPerkWh = Convert.ToDouble(EnergyCosts);
                calculation.ApplyEnergyCost = ApplyEnergyCosts;
                calculation.Printers = printers?.ToList();
                calculation.Materials = materials?.ToList();
                calculation.WorkSteps = SelectedWorkstepsView != null ?
                                new List<Workstep>(SelectedWorkstepsView.OfType<WorkstepViewInfo>().ToList().Select(p => p.Workstep).ToList()) :
                                new List<Workstep>();

                calculation.WorkStepDurations = calculation.WorkSteps?.Count > 0 ?
                    new List<WorkstepDuration>(calculation?.WorkSteps
                        ?.Where(ws => ws?.CalculationType == CalculationType.PerHour)
                        ?.Select(ws => new WorkstepDuration() { Duration = ws.Duration, WorkstepId = ws.Id })) :
                        new List<WorkstepDuration>();

                calculation.CustomAdditions = SelectedCustomAdditions != null && ApplyCustomAdditions ?
                                new List<CustomAddition>(SelectedCustomAdditions.OfType<CustomAddition>().ToList()) :
                                new List<CustomAddition>();
                calculation.Rates = new List<CalculationAttribute>()
                {
                    new() { Attribute = "TaxRate", Type = CalculationAttributeType.Tax, Value = Taxrate, IsPercentageValue = true, SkipForCalculation = !ApplyTaxRate},
                    new() { Attribute = "Margin", Type = CalculationAttributeType.Margin, Value = Margin, IsPercentageValue = true},
                    new() {
                        Attribute = "HandlingFee",
                        Type = CalculationAttributeType.FixCost,
                        Value = HandlingFee,
                        SkipForMargin = ExcludeHandlingFeeFromMarginCalculation,
                        ApplyPerFile = ApplyHandlingFeePerFile,
                    },
                };
                calculation.Files = Files?.ToList() ?? new();

                calculation.ProcedureAttributes = new ObservableCollection<CalculationProcedureAttribute>();
                calculation.ApplyProcedureSpecificAdditions = ApplyProcedureSpecificAdditions;
                if (calculation.ApplyProcedureSpecificAdditions)
                {
                    calculation.Procedure = Procedure;
                    List<CalculationProcedureParameter> parameters = new();
                    List<CalculationProcedureParameterAddition> additionalInfo = new();
                    //case Material3dFamily.Filament:
                    if (ApplyNozzleWearCosts)
                    {
                        if (NozzleWearFactorPerPrintJob > 0 && NozzleReplacementCosts > 0)
                        {
                            // Needed if the calculation is reloaded later
                            additionalInfo = new() {
                                new("replacementcosts", NozzleReplacementCosts),
                                new("wearfactor", NozzleWearFactorPerPrintJob)
                            };

                            //List<CalculationProcedureParameter> paramters = new List<CalculationProcedureParameter>();
                            parameters = new List<CalculationProcedureParameter>
                            {
                                new CalculationProcedureParameter()
                                {
                                    Type = ProcedureParameter.NozzleWearCosts,
                                    Value = NozzleWearCostsPerPrintJob,
                                    //AdditionalInformation = additionalInfo,
                                    Additions = additionalInfo,
                                }
                            };

                            calculation.ProcedureAttributes.Add(
                                new CalculationProcedureAttribute()
                                {
                                    Attribute = ProcedureAttribute.NozzleWear,
                                    Family = Material3dFamily.Filament,
                                    Parameters = parameters,
                                    Level = CalculationLevel.Printer,
                                    PerFile = true,
                                    PerPiece = true,
                                });
                        }
                    }
                    if (ApplyPrintSheetWearCosts)
                    {
                        if (PrintSheetWearFactorPerPrintJob > 0 && PrintSheetReplacementCosts > 0)
                        {
                            // Needed if the calculation is reloaded later
                            additionalInfo = new()
                            {
                                new("replacementcosts", PrintSheetReplacementCosts),
                                new("wearfactor", PrintSheetWearFactorPerPrintJob),
                            };

                            //List<CalculationProcedureParameter> paramters = new List<CalculationProcedureParameter>();
                            parameters = new List<CalculationProcedureParameter>
                            {
                                new CalculationProcedureParameter()
                                {
                                    Type = ProcedureParameter.PrintSheetWearCosts,
                                    Value = PrintSheetWearCostsPerPrintJob,
                                    //AdditionalInformation = additionalInfo,
                                    Additions = additionalInfo,
                                }
                            };

                            calculation.ProcedureAttributes.Add(
                                new CalculationProcedureAttribute()
                                {
                                    Attribute = ProcedureAttribute.PrintSheetWear,
                                    Family = Material3dFamily.Filament,
                                    Parameters = parameters,
                                    Level = CalculationLevel.Printer,
                                    PerFile = true,
                                    PerPiece = true,
                                });
                        }
                    }
                    if (ApplyMultiMaterialCosts)
                    {
                        if (MultiMaterialChangesPerPrint > 0 && MultiMaterialChangeCosts > 0)
                        {
                            // Needed if the calculation is reloaded later
                            additionalInfo = new()
                            {
                                new("materialchanges", MultiMaterialChangesPerPrint),
                                new("materialchangecosts", MultiMaterialChangeCosts),
                            };

                            //List<CalculationProcedureParameter> paramters = new List<CalculationProcedureParameter>();
                            parameters = new List<CalculationProcedureParameter>
                            {
                                new CalculationProcedureParameter()
                                {
                                    Type = ProcedureParameter.MultiMaterialChangeCosts,
                                    Value = MultiMaterialChangeCosts * MultiMaterialChangesPerPrint,
                                    Additions = additionalInfo,
                                }
                            };

                            calculation.ProcedureAttributes.Add(
                                new CalculationProcedureAttribute()
                                {
                                    Attribute = ProcedureAttribute.MultiMaterial,
                                    Family = Material3dFamily.Filament,
                                    Parameters = parameters,
                                    Level = CalculationLevel.Printer,
                                    PerFile = false,
                                    PerPiece = false,
                                }
                            );
                        }

                        parameters = new List<CalculationProcedureParameter>
                        {
                            new CalculationProcedureParameter()
                            {
                                Type = ProcedureParameter.MultiMaterialCalculation,
                                Value = MultiMaterialAllSelectetMaterialsAreUsed ? 1 : 0,
                                Additions = new(),
                            }
                        };

                        calculation.ProcedureAttributes.Add(
                            new CalculationProcedureAttribute()
                            {
                                Attribute = ProcedureAttribute.MultiMaterial,
                                Family = Material3dFamily.Filament,
                                Parameters = parameters,
                                Level = CalculationLevel.Calculation,
                                PerFile = false,
                                PerPiece = false,
                            }
                        );
                    }
                    //case Material3dFamily.Resin:
                    if (ApplyResinGlovesCosts)
                    {
                        if (CostPerGlove > 0 && GlovesPerPrintJob > 0)
                        {
                            // Needed if the calculation is reloaded later
                            additionalInfo = new()
                            {
                                new("amount", GlovesInPackage),
                                new("price", GlovesPackagePrice),
                                new("perjob", GlovesPerPrintJob),
                            };

                            parameters = new List<CalculationProcedureParameter>
                            {
                                new CalculationProcedureParameter()
                                {
                                    Type = ProcedureParameter.GloveCosts,
                                    Value = GlovesPerPrintJob * CostPerGlove,
                                    //AdditionalInformation = additionalInfo,
                                    Additions = additionalInfo,
                                }
                            };
                            calculation.ProcedureAttributes.Add(
                                new CalculationProcedureAttribute()
                                {
                                    Attribute = ProcedureAttribute.GlovesCosts,
                                    Family = Material3dFamily.Resin,
                                    Parameters = parameters,
                                    Level = CalculationLevel.Printer,
                                    PerFile = false,
                                    PerPiece = false,
                                });
                        }
                    }
                    if (ApplyResinWashingCosts)
                    {
                        if (CostPerLiterIsopropanol > 0 && IsopropanolPerPrintJob > 0)
                        {
                            // Needed if the calculation is reloaded later
                            additionalInfo = new()
                            {
                                new("amount", IsopropanolContainerContent),
                                new("price", IsopropanolContainerPrice),
                                new("perjob", IsopropanolPerPrintJob),
                            };

                            parameters = new List<CalculationProcedureParameter>
                            {
                                new CalculationProcedureParameter()
                                {
                                    Type = ProcedureParameter.WashingCosts,
                                    Value = CostPerLiterIsopropanol * IsopropanolPerPrintJob,
                                    //AdditionalInformation = additionalInfo,
                                    Additions = additionalInfo,
                                }
                            };
                            calculation.ProcedureAttributes.Add(
                                new CalculationProcedureAttribute()
                                {
                                    Attribute = ProcedureAttribute.WashingCosts,
                                    Family = Material3dFamily.Resin,
                                    Parameters = parameters,
                                    Level = CalculationLevel.Printer,
                                    PerFile = false,
                                    PerPiece = false,
                                });
                        }
                    }
                    if (ApplyResinFilterCosts)
                    {
                        if (CostPerFilter > 0 && FiltersPerPrintJob > 0)
                        {
                            // Needed if the calculation is reloaded later
                            additionalInfo = new()
                            {
                                new("amount", FiltersInPackage),
                                new("price", FiltersPackagePrice),
                                new("perjob", FiltersPerPrintJob),
                            };

                            parameters = new List<CalculationProcedureParameter>
                            {
                                new CalculationProcedureParameter()
                                {
                                    Type = ProcedureParameter.FilterCosts,
                                    Value = CostPerFilter * FiltersPerPrintJob,
                                    //AdditionalInformation = additionalInfo,
                                    Additions = additionalInfo,
                                }
                            };
                            calculation.ProcedureAttributes.Add(
                                new CalculationProcedureAttribute()
                                {
                                    Attribute = ProcedureAttribute.FilterCosts,
                                    Family = Material3dFamily.Resin,
                                    Parameters = parameters,
                                    Level = CalculationLevel.Printer,
                                    PerFile = false,
                                    PerPiece = false,
                                });
                        }
                    }
                    if (ApplyResinTankWearCosts)
                    {
                        if (ResinTankWearFactorPerPrintJob > 0 && ResinTankReplacementCosts > 0)
                        {
                            // Needed if the calculation is reloaded later
                            additionalInfo = new() {
                                new("replacementcosts", ResinTankReplacementCosts),
                                new("wearfactor", ResinTankWearFactorPerPrintJob)
                            };
                            parameters = new List<CalculationProcedureParameter>
                            {
                                new CalculationProcedureParameter()
                                {
                                    Type = ProcedureParameter.ResinTankWearCosts,
                                    Value = ResinTankWearCostsPerPrintJob,
                                    Additions = additionalInfo,
                                }
                            };
                            calculation.ProcedureAttributes.Add(
                                new CalculationProcedureAttribute()
                                {
                                    Attribute = ProcedureAttribute.ResinTankWear,
                                    Family = Material3dFamily.Resin,
                                    Parameters = parameters,
                                    Level = CalculationLevel.Printer,
                                    PerFile = false,
                                    PerPiece = false,
                                });
                        }
                    }

                    //case Material3dFamily.Powder:
                    if (ApplySLSRefreshing)
                    {
                        if (PowderInBuildArea > 0)
                        {
                            // Needed if the calculation is reloaded later
                            additionalInfo = new();

                            //List<CalculationProcedureParameter> paramters = new List<CalculationProcedureParameter>();
                            parameters = new List<CalculationProcedureParameter>
                            {
                                new CalculationProcedureParameter()
                                {
                                    Type = ProcedureParameter.MinPowderNeeded,
                                    Value = PowderInBuildArea,
                                    //AdditionalInformation = additionalInfo,
                                    Additions = additionalInfo,
                                }
                            };
                            calculation.ProcedureAttributes.Add(
                                new CalculationProcedureAttribute()
                                {
                                    Attribute = ProcedureAttribute.MaterialRefreshingRatio,
                                    Family = Material3dFamily.Powder,
                                    Parameters = parameters,
                                    Level = CalculationLevel.Material,
                                    PerFile = true,
                                    PerPiece = true,
                                });
                        }
                    }
                    //case Material3dFamily.Misc:
                }

                calculation.ApplyEnhancedMarginSettings = ApplyEnhancedMarginSettings;
                calculation.ExcludeWorkstepsFromMarginCalculation = ExcludeWorkstepsFromMarginCalculation;
                calculation.ExcludePrinterCostsFromMarginCalculation = ExcludePrinterCostsFromMarginCalculation;
                calculation.ExcludeMaterialCostsFromMarginCalculation = ExcludeMaterialCostsFromMarginCalculation;

                //calculation.DifferFileCosts = true;
                calculation.CalculateCosts();
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    Calculation = calculation;
                    OnPropertyChanged(nameof(Calculation));
                    OnPropertyChanged(nameof(TotalPrice));
                    OnPropertyChanged(nameof(TotalPrintTime));
                    OnPropertyChanged(nameof(CanBeSaved));

                    if (!Calculations?.Contains(Calculation) is false)
                    {
                        Calculations?.Add(Calculation);
                    }
                    else
                    {
                        //OnPropertyChanged(nameof(Calculation));
                        SharedCalculatorInstance.Calculations = Calculations;
                        SharedCalculatorInstance.InvokeUpdate();
                    }
                    SelectedInfoTab = 0;
                });
                // Add or update the calculation to the database
                await DatabaseHandler.Instance.SetCalculationWithChildrenAsync(Calculation);
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventCalculationDoneFormated, calculation.Name));
                await ShowCalculationResult(calculation);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand NewCalculationCommand => new RelayCommand((p) => NewCalculationAction());
        void NewCalculationAction()
        {
            try
            {
                DispatchManager.UpdateUIThreadSave(() =>
                {
                    Calculation = null;
                    ClearFormAction();
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand SelectedCalculationChangedCommand => new RelayCommand(async (p) => await SelectedCalculationChangedAction(p));
        async Task SelectedCalculationChangedAction(object p)
        {
            try
            {
                if (Calculation is not null)
                {
                    await LoadCalculation(Calculation);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand ShowCalculationCommand => new RelayCommand(async (p) => await ShowCalculationResult(p as Calculation3d));
        async Task ShowCalculationResult(Calculation3d calc)

        {
            try
            {
                if (calc == null || IsShowingCalculationResult)
                {
                    return;
                }

                await DispatchManager.UpdateUIThreadSaveAsync(() => IsShowingCalculationResult = true);
                CustomDialog _dialog = new()
                {
                    Title = Strings.CalculationResult,
                    //Style = Application.Current.Resources["FullWidthCustomDialogStyle"] as Style
                };
                CalculationResultsDialogViewModel calcResultViewModel = new(async instance =>
                {

                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsShowingCalculationResult = false);

                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    DispatchManager.UpdateUIThreadSave(() => IsShowingCalculationResult = false);
                }
                , calc
                , _dialogCoordinator
                );

                _dialog.Content = new CalculationResultDialogView()
                {
                    DataContext = calcResultViewModel
                };
                calcResultViewModel.chart = (_dialog.Content as CalculationResultDialogView)?.costbreakdownChart;
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #endregion

        #region File Commands
        public ICommand SaveCalculationCommand => new RelayCommand(async (p) => await SaveCalculationAction());
        async Task SaveCalculationAction()
        {
            try
            {
                if (Calculation != null)
                {
                    System.Windows.Forms.SaveFileDialog saveFileDialog = new()
                    {
                        Filter = StaticStrings.FilterCalculationFileLibrary,
                    };
                    if (saveFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        try
                        {
                            bool result = Calculator3dExporter.EncryptAndSerialize(saveFileDialog.FileName, Calculation);
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventCalculationSavedFormated, Calculation.Name, saveFileDialog.FileName));
                            if (result)
                            {
                                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
                                    string.Format(Strings.DialogExportToFileSucceededForamtedContent, saveFileDialog.FileName),
                                    MessageDialogStyle.AffirmativeAndNegative, new MetroDialogSettings()
                                    {
                                        AffirmativeButtonText = Strings.OpenFolder,
                                        NegativeButtonText = Strings.Close
                                    });
                                if (res == MessageDialogResult.Affirmative)
                                {
                                    string folder = Path.GetDirectoryName(saveFileDialog.FileName);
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
                else
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogRunCalculationFirstHeadline,
                        Strings.DialogRunCalculationFirstContent
                        );
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand LoadCalculationCommand => new RelayCommand(async (p) => await LoadCalculationAction());
        async Task LoadCalculationAction()
        {
            try
            {
                System.Windows.Forms.OpenFileDialog openFileDialog = new()
                {
                    // Allow to also load all calculations for awhile
                    Filter = StaticStrings.FilterCalculationFileAll,
                };

                if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    try
                    {
                        Calculation3d temp = new();
                        string fileExtension = Path.GetExtension(openFileDialog.FileName);
                        switch (fileExtension)
                        {
                            // Old calculation format
                            case ".3dc":
                                throw new NotSupportedException(string.Format(Strings.FormatNotSupportedAnyMore, fileExtension));
                            case ".3dcx":
                                temp = Calculator3dExporter.DecryptAndDeserialize(openFileDialog.FileName);
                                break;
                            default:
                                break;
                        }
                        await LoadCalculation(temp);
                    }
                    catch (Exception exc)
                    {
                        LogHelper.LogErrorThreadSave(logger, exc.Message);
                        EventManager.Instance.LogError(exc);
                        _ = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogLoadCalculationFailedHeadline,
                            Strings.DialogLoadCalculationFailedContent
                        );
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand SelectedGcodeChangedCommand => new RelayCommand((p) => SelectedGcodeChangedAction(p));
        void SelectedGcodeChangedAction(object p)
        {
            try
            {
                Gcode gcode = Gcode;
                // Update 2D/3D viewers
                WeakReferenceMessenger.Default.Send(new GcodesChangedMessage() { Gcode = gcode, Action = MessagingAction.SetSelected });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand AddCustomAdditionCommand => new RelayCommand(async (p) => await AddCustomAdditionAction());
        async Task AddCustomAdditionAction()
        {
            try
            {
                CustomDialog _dialog = new()
                {
                    Title = Strings.NewCustomAddition
                };
                NewCustomAdditionDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    CustomAddition customAddition = InstanceConverter.GetCustomAdditionFromInstance(instance);
                    await DatabaseHandler.Instance.SetCustomAdditionWithChildrenAsync(customAddition);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        CustomAdditions.Add(new CustomAddition()
                        {
                            Name = instance.Name,
                            Order = instance.Order,
                            Percentage = instance.Percentage,
                            CalculationType = instance.CalculationType,
                        });
                    });
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, CustomAdditions[CustomAdditions.Count - 1].Name));
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    _dialogCoordinator
                );
                _dialog.Content = new NewCustomAdditionDialogView()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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

                                    bool result = true;//await readFileInformation(file);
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
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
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
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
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
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                SliceStlDialogViewModel newSlicerDialogViewModel = new(async instance =>
                {
                    _ = _childWindow.Close();
                    if (instance.SlicerName.ExecutionType == SlicerExecutionType.CLI)
                    {
                        ObservableCollection<string> files = instance.FilesForImport;
                        if (files?.Count > 0)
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
            }
        }
        public ICommand OpenStlFileLocationCommand => new RelayCommand(async (p) => await OpenStlFileLocationAction());
        async Task OpenStlFileLocationAction()
        {
            try
            {
                if (SelectedStlFiles?.Count == 0)
                {
                    return;
                }
                else if (SelectedStlFiles?.Count == 1)
                {
                    string path = Path.GetDirectoryName(StlFile.StlFilePath);
                    FileManager.OpenFileOrParentFolder(path);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventOpenFolderFormated, path));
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
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventOpenFolderFormated, path));
                        }
                        OnPropertyChanged(nameof(StlFiles));
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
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
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventOpenFolderFormated, path));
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
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventOpenFolderFormated, path));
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
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (System.Windows.Media.Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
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
            }
        }

        public ICommand OpenGCodeViewerNewWindowCommand => new RelayCommand((p) => OpenGCodeViewerNewWindowAction());
        void OpenGCodeViewerNewWindowAction()
        {
            try
            {
                WeakReferenceMessenger.Default.Send(new NotificationMessage(SelectedGcodeFiles, "ShowGcodeEditor"));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand DeleteSelectedGCodeFilesCommand => new RelayCommand(async (p) => await DeleteSelectedGCodeFilesAction(), p => DeleteSelectedGCodeFilesCommand_CanExecute());
        bool DeleteSelectedGCodeFilesCommand_CanExecute() => SelectedGcodeFiles?.Count > 0;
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
                        for (int i = 0; i < collection?.Count; i++)
                        {
                            if (collection[i] is not Gcode file)
                            {
                                continue;
                            }
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, file.FileName));
                            WeakReferenceMessenger.Default.Send(new GcodesChangedMessage() { Gcode = file, Action = MessagingAction.Remove });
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

        public ICommand DeleteSelectedFilesCommand => new RelayCommand(async (p) => await DeleteSelectedFilesAction(), p => DeleteSelectedFilesCommand_CanExecute());
        bool DeleteSelectedFilesCommand_CanExecute() => SelectedFiles?.Count > 0;
        async Task DeleteSelectedFilesAction()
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
                        IList collection = new ArrayList(SelectedFiles);
                        for (int i = 0; i < collection.Count; i++)
                        {
                            if (collection[i] is not File3d file)
                            {
                                continue;
                            }
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, file.FileName));
                            await DispatchManager.UpdateUIThreadSaveAsync(() => _ = Files.Remove(file));
                        }
                        OnPropertyChanged(nameof(Files));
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

        public ICommand DeleteSelectedFileCommand => new RelayCommand(async (p) => await DeleteSelectedFileAction(p));
        async Task DeleteSelectedFileAction(object parameter)
        {
            try
            {
                if (parameter is File3d file)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                    string.Format(Strings.DialogDeleteSelectionFormatedHeadline, Strings.File),
                    string.Format(Strings.DialogDeleteSelectionFormatedContent, file.FileName),
                    MessageDialogStyle.AffirmativeAndNegative
                    );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        try
                        {
                            if (Files.Remove(file))
                                OnPropertyChanged(nameof(Files));
                        }
                        catch (Exception exc)
                        {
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

        public ICommand EditSelectedFileCommand => new RelayCommand(async (p) => await EditSelectedFileAction(p));
        async Task EditSelectedFileAction(object parameter)
        {
            try
            {
                if (parameter is File3d file)
                {
                    CustomDialog _dialog = new() { Title = Strings.ManualPrintJobInformation };
                    NewManualPrintJobInfoDialogViewModel newViewModel = new(async instance =>
                    {
                        await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                        // Either use the volume or the weight
                        double volume = -1;
                        ModelWeight weight = null;
                        if (instance.UseVolumeForCalculation)
                        {
                            volume = instance.Volume;
                        }
                        else
                        {
                            weight = new ModelWeight()
                            {
                                Weight = instance.Weight,
                                Unit = instance.Unit
                            };
                            // Needs to be saved first
                            await DatabaseHandler.Instance.SetModalWeightAsync(weight);
                        }

                        file.Name = instance.Name;
                        file.FileName = instance.Name;
                        file.PrintTime = instance.Duration;
                        file.Volume = volume;
                        file.Weight = weight;
                        file.Quantity = instance.Quantity;
                        // Save changes back to the database
                        await DatabaseHandler.Instance.SetFileWithChildrenAsync(file);
                        if (Calculation is not null)
                            await DatabaseHandler.Instance.SetCalculationWithChildrenAsync(Calculation);
                    }, instance =>
                    {
                        _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    }
                    , _dialogCoordinator
                    , file
                    );
                    _dialog.Content = new NewManualPrintJobInfoDialog()
                    {
                        DataContext = newViewModel
                    };
                    await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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
                //if (SettingsManager.Current.ExporterExcel_WriteToTemplate)
                if (DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.ExporterExcel_WriteToTemplate, false))
                {
                    CustomDialog _dialog = new() { Title = Strings.Export };
                    ExportCalculationDialogViewModel exportCalculationsViewModel = new(async instance =>
                    {
                        await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                        bool result = false;
                        foreach (ExporterTemplate template in instance.Templates)
                        {
                            ExcelHandler.WriteCalculationsToExporterTemplate(calculations, instance.ExportPath, template, CultureInfo.CurrentCulture, instance.ExportAsPdf);
                            if (!result)
                                break;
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
                        FileInfo info = new(filePath);
                        try
                        {
                            bool result = ExcelHandler.ExportCaclulations(calculations, filePath, CultureInfo.CurrentCulture, false);
                            if (result)
                            {
                                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
                                    string.Format(Strings.DialogExportToFileSucceededForamtedContent, info.Name),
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

        public ICommand ExportCalculationCommand => new RelayCommand(async (p) => await ExportCalculationAction(p));
        async Task ExportCalculationAction(object calc)
        {
            try
            {
                if (calc is not Calculation3d currentCalculation)
                {
                    return;
                }
                if (DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.ExporterExcel_WriteToTemplate, false))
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
                                FileManager.OpenFileOrParentFolder(instance.ExportPath, openFolder: true);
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
                //
                else
                {
                    string filePath = FileManager.SaveFile(StaticStrings.FilterExcelFile, file: Strings.Calculations);
                    if (!string.IsNullOrEmpty(filePath))
                    {
                        FileInfo info = new(filePath);
                        try
                        {
                            ObservableCollection<Calculation3d> calculations = new();
                            calculations.Add(currentCalculation);
                            bool result = ExcelHandler.ExportCaclulations(calculations, filePath, CultureInfo.CurrentCulture, false);
                            if (result)
                            {
                                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
                                    string.Format(Strings.DialogExportToFileSucceededForamtedContent, info.Name),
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

        public ICommand SaveCalculationFromTemplateCommand => new RelayCommand(async (p) => await SaveCalculationFromTemplateAction(p));
        async Task SaveCalculationFromTemplateAction(object calc)
        {
            try
            {
                if (calc is not Calculation3d currentCalculation)
                {
                    return;
                }
                string filePath = FileManager.SaveFile(StaticStrings.FilterCalculationFileLibrary, file: Strings.Calculations);
                if (!string.IsNullOrEmpty(filePath))
                {
                    try
                    {
                        bool result = Calculator3dExporter.EncryptAndSerialize(filePath, Calculation);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventCalculationSavedFormated, Calculation.Name, filePath));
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
                if (calc is not Calculation3d currentCalculation)
                {
                    return;
                }
                DispatchManager.UpdateUIThreadSave(() => Calculation = currentCalculation);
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

        #endregion

        #region Gcode
        public ICommand SendGCodeFileCommand => new RelayCommand(async (p) => await SendGCodeFileAction(p));
        async Task SendGCodeFileAction(object parameter)
        {
            try
            {
                if (Gcode == null)
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                                    Strings.DialogNoFileSelectedHeadline,
                                    Strings.DialogNoFileSelectedContent,
                                    MessageDialogStyle.Affirmative);
                    return;
                }

                if (Gcode.IsOctoPrintGcodeAnalysis)
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                                    Strings.DialogGcodeCannotBeSentHeadline,
                                    string.Format(Strings.DialogGcodeCannotBeSentFormatContent, Gcode.FileName)
                                    , MessageDialogStyle.Affirmative);
                    return;
                }

                string printServer = parameter as string;
                if (string.IsNullOrEmpty(printServer))
                {
                    return;
                }

                IsSendingGcode = true;

                // Use WeakReferenceMessenger for this


                IsSendingGcode = false;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                IsSendingGcode = false;
            }
        }

        public ICommand DeleteSelectedGcodeFileCommand => new RelayCommand((p) => DeleteSelectedGcodeFileAction(p));
        void DeleteSelectedGcodeFileAction(object p)
        {
            try
            {
                if (p is Gcode gcode)
                {
                    if (Gcode == gcode)
                    {
                        // Clear 2D/3D views on deletion
                        WeakReferenceMessenger.Default.Send(new GcodesChangedMessage() { Gcode = gcode, Action = MessagingAction.ClearHelixView });
                    }
                    WeakReferenceMessenger.Default.Send(new GcodesChangedMessage() { Gcode = gcode, Action = MessagingAction.Remove });
                    _ = Gcodes.Remove(gcode);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, gcode.FileName));
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand AddPrintInformationManuallyCommand => new RelayCommand(async (p) => await AddPrintInformationManuallyAction());
        async Task AddPrintInformationManuallyAction()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.ManualPrintJobInformation };
                NewManualPrintJobInfoDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    // Either use the volume or the weight
                    double volume = -1;
                    ModelWeight weight = null;
                    if (instance.UseVolumeForCalculation)
                    {
                        volume = instance.Volume;
                    }
                    else
                    {
                        weight = new ModelWeight()
                        {
                            Weight = instance.Weight,
                            Unit = instance.Unit
                        };
                        await DatabaseHandler.Instance.SetModalWeightAsync(weight);
                    }
                    File3d file = new()
                    {
                        Name = instance.Name,
                        FileName = instance.Name,
                        PrintTime = instance.Duration,
                        Volume = volume,
                        Weight = weight,
                        Quantity = instance.Quantity,
                    };
                    await DispatchManager.UpdateUIThreadSaveAsync(() => Files?.Add(file));
                    if (Files?.Count > 0)
                    {
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, Files[^1]?.Name));
                    }
                    await DatabaseHandler.Instance.SetFileWithChildrenAsync(file);
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , _dialogCoordinator
                );

                _dialog.Content = new NewManualPrintJobInfoDialog()
                {
                    DataContext = newViewModel
                };

                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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

        public ICommand FileInfoDropDownCommand => new RelayCommand(async (p) => await FileInfoDropDownAction(p));
        async Task FileInfoDropDownAction(object parameter)
        {
            try
            {
                if (parameter is string target)
                {
                    if (target == Strings.BulkFileInput)
                    {
                        await AddBulkPrintInformationAction();
                    }
                    else if (target == Strings.ManualPrintJobInformation)
                    {
                        await AddPrintInformationManuallyAction();
                    }
                    else if (target == Strings.SelectFromList)
                    {
                        await SelectGcodeFromListAction();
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

        public ICommand AddBulkPrintInformationCommand => new RelayCommand(async (p) => await AddBulkPrintInformationAction());
        async Task AddBulkPrintInformationAction()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.BulkFileInput };
                BulkFileInfoInputDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        foreach (File3d file in instance?.Files)
                        {
                            Files.Add(file);
                        }
                    });
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , _dialogCoordinator
                );
                _dialog.Content = new BulkFileInfoInputDialogView()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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

        public ICommand SelectGcodeFromListCommand => new RelayCommand(async (p) => await SelectGcodeFromListAction());
        async Task SelectGcodeFromListAction()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.SelectFiles };
                SelectGcodesDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    foreach (Gcode file in instance.SelectedGcodeFiles)
                    {
                        try
                        {
                            File3d existingFile = Files?.FirstOrDefault(f => f?.Id == file?.Id);
                            if (existingFile != null)
                            {
                                existingFile.Quantity += 1;
                            }
                            else
                            {
                                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                                {
                                    Files?.Add(new File3d()
                                    {
                                        Id = file.Id,
                                        FileName = file.FileName,
                                        Name = file.FileName,
                                        FilePath = file.FilePath,
                                        PrintTime = file.PrintTime,
                                        Volume = file.ExtrudedFilamentVolume,
                                    });
                                });
                            }
                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                            EventManager.Instance.LogError(exc);
                            continue;
                        }
                    }
                    foreach (Stl file in instance.SelectedStlFiles)
                    {
                        try
                        {
                            string? printTime = null;
                            bool retry = false;
                            // If the file already exists, just update the quantity
                            File3d existingFile = Files?.FirstOrDefault(f => f?.Id == file?.Id);
                            if (existingFile != null)
                            {
                                existingFile.Quantity += 1;
                            }
                            else
                            {
                                do
                                {
                                    printTime = await _dialogCoordinator.ShowInputAsync(this,
                                        Strings.DialogAddPrintTimeToFileHeadline,
                                        string.Format(Strings.DialogAddPrintTimeToFileFormatContent, file.FileName),
                                        new MetroDialogSettings()
                                        {
                                            AffirmativeButtonText = Strings.OK
                                        });
                                    if (double.TryParse(printTime, out double pt))
                                    {
                                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                                        {
                                            Files.Add(new File3d()
                                            {
                                                Id = file.Id,
                                                FileName = file.FileName,
                                                Name = file.FileName,
                                                FilePath = file.StlFilePath,
                                                PrintTime = pt,
                                                Volume = file.Volume,
                                            });
                                        });
                                        retry = false;
                                    }
                                    else
                                    {
                                        retry = true;
                                        //printTime = null;
                                    }
                                }
                                while (retry && printTime != null);
                            }
                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                            EventManager.Instance.LogError(exc);
                            continue;
                        }
                    }
                    foreach (File3d file in instance.SelectedFiles)
                    {
                        try
                        {
                            // If the file already exists, just update the quantity
                            File3d existingFile = Files?.FirstOrDefault(f => f?.Id == file?.Id);
                            if (existingFile != null)
                            {
                                existingFile.Quantity += 1;
                            }
                            else
                            {
                                // It's needed to copy the file here, otherwise it will be unlinked from the previous calculation
                                File3d newFile = file.Clone() as File3d;
                                newFile.Id = Guid.NewGuid();
                                newFile.CalculationId = Guid.Empty;
                                newFile.Quantity = 1;
                                await DispatchManager.UpdateUIThreadSaveAsync(() => Files.Add(newFile));
                            }
                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                            EventManager.Instance.LogError(exc);
                            continue;
                        }
                    }
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    _dialogCoordinator
                );
                _dialog.Content = new SelectGcodesDialogView()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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

        #region Template Commands

        #region Printer
        public ICommand EditPrinterCommand => new RelayCommand(async (p) => await EditPrinterAction(p));
        async Task EditPrinterAction(object parameter)
        {
            try
            {
                if (parameter is not Printer3d selectedPrinter)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.EditPrinter };
                NewPrinterDialogViewModel newPrinterViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);

                    Printer3d printer = InstanceConverter.GetPrinterFromInstance(instance);
                    await DatabaseHandler.Instance.SetPrinterWithChildrenAsync(printer);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, SelectedPrinterView?.Printer?.Name, printer?.Name));

                    // Refresh
                    await Task.Run(async () => await LoadPrintersAction());
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                selectedPrinter
                );

                _dialog.Content = new NewPrinterDialog()
                {
                    DataContext = newPrinterViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand DeletePrinterCommand => new RelayCommand(async (p) => await DeletePrinterAction(p));
        async Task DeletePrinterAction(object parameter)
        {
            try
            {
                if (parameter is Printer3d printer)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeletePrinterHeadline, Strings.DialogDeletePrinterContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        await DatabaseHandler.Instance.DeletePrinterAsync(printer);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, printer.Name));

                        // Refresh
                        await Task.Run(async () => await LoadPrintersAction());
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand DuplicatePrinterCommand => new RelayCommand(async (p) => await DuplicatePrinterAction(p));
        async Task DuplicatePrinterAction(object parameter)
        {
            try
            {
                if (parameter is Printer3d printer)
                {
                    IEnumerable<Printer3d> duplicates = Printers.Where(prt => prt.Model.StartsWith(prt.Model.Split('_')[0]));

                    Printer3d newPrinter = (Printer3d)printer.Clone();
                    newPrinter.Id = Guid.NewGuid();
                    newPrinter.Model = string.Format("{0}_{1}", newPrinter.Model.Split('_')[0], duplicates.Count());

                    await DatabaseHandler.Instance.SetPrinterWithChildrenAsync(printer);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, newPrinter.Name));

                    // Refresh
                    await Task.Run(async () => await LoadPrintersAction());
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand MaintainPrinterCommand => new RelayCommand(async (p) => await MaintainPrinterAction(p));
        async Task MaintainPrinterAction(object parameter)
        {
            try
            {
                if (parameter is not Printer3d selectedPrinter)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.MaintainPrinter };
                MaintainPrinterDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Maintenance3d maintenanceRecord = InstanceConverter.GetPrinterMaintenanceFromInstance(instance);
                    if (maintenanceRecord != null)
                    {
                        selectedPrinter.Maintenances.Add(maintenanceRecord);
                        await DatabaseHandler.Instance.SetPrinterWithChildrenAsync(selectedPrinter);
                    }
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, maintenanceRecord?.Description));
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                selectedPrinter
                );

                _dialog.Content = new MaintainPrinterDialogView()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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

        #region Material
        public ICommand DuplicateMaterialCommand => new RelayCommand(async (p) => await DuplicateMaterialAction(p));
        async Task DuplicateMaterialAction(object parameter)
        {
            try
            {
                if (parameter is Material3d material)
                {
                    IEnumerable<Material3d> duplicates = Materials.Where(mat => mat.Name.StartsWith(material.Name.Split('_')[0]));

                    Material3d newMaterial = (Material3d)material.Clone();
                    newMaterial.Id = Guid.NewGuid();
                    newMaterial.Name = string.Format("{0}_{1}", newMaterial.Name.Split('_')[0], duplicates.Count());

                    await DatabaseHandler.Instance.SetMaterialWithChildrenAsync(newMaterial);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, newMaterial.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadMaterialsAction());
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand EditMaterialCommand => new RelayCommand(async (p) => await EditMaterialAction(p));
        async Task EditMaterialAction(object parameter)
        {
            try
            {
                if (parameter is not Material3d selectedMaterial)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.EditMaterial };
                NewMaterialDialogViewModel newMaterialViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Material3d material = InstanceConverter.GetMaterialFromInstance(instance);

                    await DatabaseHandler.Instance.SetMaterialWithChildrenAsync(material);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, selectedMaterial?.Name, material?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadMaterialsAction());
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    _dialogCoordinator,
                    selectedMaterial
                );

                _dialog.Content = new NewMaterialDialog()
                {
                    DataContext = newMaterialViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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

        public ICommand DeleteMaterialCommand => new RelayCommand(async (p) => await DeleteMaterialAction(p));
        async Task DeleteMaterialAction(object parameter)
        {
            try
            {
                if (parameter is Material3d material)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteMaterialHeadline, Strings.DialogDeleteMaterialContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        await DatabaseHandler.Instance.DeleteMaterialAsync(material);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, material.Name));

                        // Refresh list
                        await Task.Run(async () => await LoadMaterialsAction());
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand ReorderMaterialCommand => new RelayCommand(async (p) => await ReorderMaterialAction(p));
        async Task ReorderMaterialAction(object parameter)
        {
            try
            {
                string uri = parameter as string;
                await ConfirmExternalUriHelper.OpenExternalUriAsync(uri, this, _dialogCoordinator);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #region Calculation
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
                        // Clear also the form if it is the selected calculation
                        if (calc.Equals(Calculation))
                        {
                            ClearFormAction();
                        }

                        await DatabaseHandler.Instance.DeleteCalculationAsync(calc);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, calc.Name));

                        // Refresh list
                        await Task.Run(async () => await LoadCalculationsAction());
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
                if (Calculations?.Count == 0) return;
                if (AllCalcsSelected)
                {
                    SelectedCalculationsView = new ArrayList();
                }
                else
                {
                    SelectedCalculationsView = new ArrayList(CalculationViews.OfType<CalculationViewInfo>()
                                .ToList());
                }
                AllCalcsSelected = !AllCalcsSelected;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand DeleteSelectedCalculationsCommand => new RelayCommand(async (p) => await DeleteSelectedCalculationsAction(), p => DeleteSelectedCalculationsCommand_CanExecute());
        bool DeleteSelectedCalculationsCommand_CanExecute()
        {
            return SelectedCalculationsView != null;
        }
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
                        await DatabaseHandler.Instance.DeleteCalculationAsync(obj.Calculation);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, obj.Calculation.Name));
                    }
                    OnPropertyChanged(nameof(Calculations));
                    // Refresh customers
                    await Task.Run(async () => await LoadCalculationsAction());
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #endregion

        #region Workstep
        public ICommand EditWorkstepCommand => new RelayCommand(async (p) => await EditWorkstepAction(p));
        async Task EditWorkstepAction(object workstep)
        {
            try
            {
                if (workstep is not Workstep selectedWorkstep)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.EditWorkstep };
                NewWorkstepDialogViewModel newWorkstepViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Workstep workstep = InstanceConverter.GetWorkstepFromInstance(instance);

                    await DatabaseHandler.Instance.SetWorkstepWithChildrenAsync(workstep);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, selectedWorkstep?.Name, workstep?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadWorkstepsAction());
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                selectedWorkstep
                );

                _dialog.Content = new NewWorkstepDialog()
                {
                    DataContext = newWorkstepViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand DeleteWorkstepCommand => new RelayCommand(async (p) => await DeleteWorkstepAction(p));
        async Task DeleteWorkstepAction(object p)
        {
            if (p is Workstep workstep)
            {
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogDeleteWorkstepHeadline, Strings.DialogDeleteWorkstepContent,
                    MessageDialogStyle.AffirmativeAndNegative
                    );
                if (res == MessageDialogResult.Affirmative)
                {
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, workstep.Name));
                    await DatabaseHandler.Instance.DeleteWorkstepAsync(workstep);

                    // Refresh list
                    await Task.Run(async () => await LoadWorkstepsAction());
                }
            }
        }

        public ICommand DuplicateWorkstepCommand => new RelayCommand(async (p) => await DuplicateWorkstepAction(p));
        async Task DuplicateWorkstepAction(object p)
        {
            try
            {
                if (p is Workstep workstep)
                {
                    IEnumerable<Workstep> duplicates = Worksteps.Where(ws => ws.Name.StartsWith(workstep.Name.Split('_')[0]));

                    Workstep newWorkstep = (Workstep)workstep.Clone();
                    newWorkstep.Id = Guid.NewGuid();
                    newWorkstep.Name = string.Format("{0}_{1}", newWorkstep.Name.Split('_')[0], duplicates.Count());
                    await DatabaseHandler.Instance.SetWorkstepWithChildrenAsync(newWorkstep);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, newWorkstep.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadWorkstepsAction());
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

        #endregion

        #region Methods

        #region Expander
        void ResizeGcodeMultiParse(bool dueToChangedSize)
        {
            _canGcodeMultiParseWidthChange = false;
            if (dueToChangedSize)
            {
                ExpandGcodeMultiParserView = Math.Abs(GcodeMultiParserWidth.Value - GlobalStaticConfiguration.GcodeMultiParser_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix;
            }
            else
            {
                if (ExpandGcodeMultiParserView)
                {
                    GcodeMultiParserWidth = Math.Abs(_tempGcodeMultiParseWidth - GlobalStaticConfiguration.GcodeMultiParser_WidthCollapsed) < GlobalStaticConfiguration.FloatPointFix ?
                        new GridLength(GlobalStaticConfiguration.GcodeMultiParser_DefaultWidthExpanded) :
                        new GridLength(_tempGcodeMultiParseWidth);
                }
                else
                {
                    _tempGcodeMultiParseWidth = GcodeMultiParserWidth.Value;
                    GcodeMultiParserWidth = new GridLength(GlobalStaticConfiguration.GcodeMultiParser_WidthCollapsed);
                }
            }
            _canGcodeMultiParseWidthChange = true;
        }
        #endregion

        #region Views
        void CreatePrinterViewInfos()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                ObservableCollection<Printer3d> selection = new(SelectedPrintersView.OfType<PrinterViewInfo>().ToList().Select(p => p.Printer).ToList());
                Canvas c = new();
                _ = c.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.Printer3d });
                PrinterViews = new CollectionViewSource
                {
                    Source = Printers.Select(p => new PrinterViewInfo()
                    {
                        Name = p.Name,
                        Printer = p,
                        Icon = c,
                        Group = (Printer3dType)Enum.Parse(typeof(Printer3dType), p.Type.ToString()),
                    }).ToList()
                }.View;
                PrinterViews.SortDescriptions.Add(new SortDescription(nameof(PrinterViewInfo.Group), ListSortDirection.Ascending));
                PrinterViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(PrinterViewInfo.Group)));
                // Restore selection
                SelectedPrintersView = new ArrayList(PrinterViews.OfType<PrinterViewInfo>()
                    .Where(printerview => selection.Contains(printerview.Printer))
                    .ToList());
            });
        }
        void CreateCalculationViewInfos()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                ObservableCollection<Calculation3d> selection = new(SelectedCalculationsView.OfType<CalculationViewInfo>().ToList().Select(calc => calc.Calculation).ToList());
                Canvas c = new();
                _ = c.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.Calculator });
                CalculationViews = new CollectionViewSource
                {
                    Source = Calculations.Select(calc => new CalculationViewInfo()
                    {
                        Name = calc.Files.Count > 0 ? calc.Files[0].Name : "",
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
        }
        void CreateMaterialViewInfos()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                ObservableCollection<Material3d> selection = new(SelectedMaterialsView.OfType<MaterialViewInfo>().ToList().Select(mat => mat.Material).ToList());
                Canvas c = new();
                _ = c.Children.Add(new PackIconModern { Kind = PackIconModernKind.Box });
                MaterialViews = new CollectionViewSource
                {
                    Source = Materials.Select(p => new MaterialViewInfo()
                    {
                        Name = p.Name,
                        Material = p,
                        Icon = c,
                        Group = (Material3dTypes)Enum.Parse(typeof(Material3dTypes), p.MaterialFamily.ToString()),
                    }).ToList()
                }.View;
                MaterialViews.SortDescriptions.Add(new SortDescription(nameof(MaterialViewInfo.Group), ListSortDirection.Ascending));
                MaterialViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(MaterialViewInfo.Group)));
                // Restore selection
                SelectedMaterialsView = new ArrayList(MaterialViews.OfType<MaterialViewInfo>()
                    .Where(view => selection.Contains(view.Material))
                    .ToList());
            });
        }
        void CreateWorkstepViewInfos()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                ObservableCollection<Workstep> selection = new(SelectedWorkstepsView.OfType<WorkstepViewInfo>().ToList().Select(ws => ws.Workstep).ToList());
                Canvas c = new();
                _ = c.Children.Add(new PackIconModern { Kind = PackIconModernKind.Clock });
                WorkstepViews = new CollectionViewSource
                {
                    Source = Worksteps.Select(p => new WorkstepViewInfo()
                    {
                        Name = p.Name,
                        Workstep = p,
                        Icon = c,
                        Group = (WorkstepType)Enum.Parse(typeof(WorkstepType), p.Type.ToString()),
                    }).ToList()
                }.View;
                WorkstepViews.SortDescriptions.Add(new SortDescription(nameof(WorkstepViewInfo.Group), ListSortDirection.Ascending));
                WorkstepViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(WorkstepViewInfo.Group)));
                // Restore selection
                SelectedWorkstepsView = new ArrayList(WorkstepViews.OfType<WorkstepViewInfo>()
                    .Where(view => selection.Contains(view.Workstep))
                    .ToList());
            });
        }
        #endregion

        #region Calculation
        async Task LoadCalculation(Calculation3d calculation)
        {
            try
            {
                if (calculation != null)
                {
                    Calculation = calculation;
                    Name = Calculation.Name;
                    if (!Calculations.Contains(Calculation))
                        Calculations.Add(Calculation);

                    FailRate = Calculation.FailRate;
                    EnergyCosts = Calculation.EnergyCostsPerkWh;

                    SelectedCustomer = Calculation.Customer;

                    ApplyProcedureSpecificAdditions = Calculation.ApplyProcedureSpecificAdditions;
                    if (Calculation.Procedure != Material3dFamily.Misc)
                    {
                        Procedure = Calculation.Procedure;
                    }
                    if (Calculation.ProcedureAttributes.Count > 0)
                    {
                        foreach (CalculationProcedureAttribute attr in Calculation.ProcedureAttributes)
                        {
                            switch (attr.Attribute)
                            {
                                case ProcedureAttribute.NozzleTemperature:
                                    break;
                                case ProcedureAttribute.HeatedBedTemperature:
                                    break;
                                case ProcedureAttribute.MaterialRefreshingRatio:
                                    CalculationProcedureParameter ratio = attr.Parameters.FirstOrDefault(para => para.Type == ProcedureParameter.MinPowderNeeded);
                                    if (ratio != null)
                                    {
                                        PowderInBuildArea = ratio.Value;
                                        ApplySLSRefreshing = true;
                                    }
                                    else
                                        ApplySLSRefreshing = false;
                                    break;
                                case ProcedureAttribute.NozzleWear:
                                    CalculationProcedureParameter nozzleWearCosts = attr.Parameters.FirstOrDefault(para => para.Type == ProcedureParameter.NozzleWearCosts);
                                    if (nozzleWearCosts != null)
                                    {
                                        ApplyNozzleWearCosts = true;
                                    }
                                    else
                                        ApplyNozzleWearCosts = false;
                                    break;
                                case ProcedureAttribute.PrintSheetWear:
                                    CalculationProcedureParameter printSheetWearCosts = attr.Parameters.FirstOrDefault(para => para.Type == ProcedureParameter.PrintSheetWearCosts);
                                    if (printSheetWearCosts != null)
                                    {
                                        ApplyPrintSheetWearCosts = true;
                                    }
                                    else
                                        ApplyPrintSheetWearCosts = false;
                                    break;
                                case ProcedureAttribute.ResinTankWear:
                                    CalculationProcedureParameter resinTankWearCosts = attr.Parameters.FirstOrDefault(para => para.Type == ProcedureParameter.ResinTankWearCosts);
                                    if (resinTankWearCosts != null)
                                    {
                                        ApplyResinTankWearCosts = true;
                                    }
                                    else
                                        ApplyResinTankWearCosts = false;
                                    break;
                                case ProcedureAttribute.CuringCosts:
                                    CalculationProcedureParameter curingCosts = attr.Parameters.FirstOrDefault(para => para.Type == ProcedureParameter.CuringCosts);
                                    if (curingCosts != null)
                                    {
                                        ApplyResinCuringCosts = true;
                                    }
                                    else
                                        ApplyResinCuringCosts = false;
                                    break;
                                case ProcedureAttribute.GlovesCosts:
                                    CalculationProcedureParameter gloveCosts = attr.Parameters.FirstOrDefault(para => para.Type == ProcedureParameter.GloveCosts);
                                    if (gloveCosts != null)
                                    {
                                        ApplyResinGlovesCosts = true;
                                    }
                                    else
                                        ApplyResinGlovesCosts = false;
                                    break;
                                case ProcedureAttribute.WashingCosts:
                                    CalculationProcedureParameter washingCost = attr.Parameters.FirstOrDefault(para => para.Type == ProcedureParameter.WashingCosts);
                                    if (washingCost != null)
                                    {
                                        ApplyResinWashingCosts = true;
                                    }
                                    else
                                        ApplyResinWashingCosts = false;
                                    break;
                                case ProcedureAttribute.FilterCosts:
                                    CalculationProcedureParameter filterCosts = attr.Parameters.FirstOrDefault(para => para.Type == ProcedureParameter.FilterCosts);
                                    if (filterCosts != null)
                                    {
                                        ApplyResinFilterCosts = true;
                                    }
                                    else
                                        ApplyResinFilterCosts = false;
                                    break;
                                case ProcedureAttribute.Granulation:
                                    break;
                                case ProcedureAttribute.TensileStrength:
                                    break;
                                case ProcedureAttribute.ElongationAtBreak:
                                    break;
                                case ProcedureAttribute.ImpactResistance:
                                    break;
                                case ProcedureAttribute.ShoreHardness:
                                    break;
                                case ProcedureAttribute.MeltingPoint:
                                    break;
                                default:
                                    break;
                            }
                        }
                    }

                    CalculationAttribute margin = Calculation.Rates.FirstOrDefault(rate => rate.Type == CalculationAttributeType.Margin);
                    if (margin != null)
                        Margin = margin.Value;
                    //CalculationAttribute handling = Calculation.FixCosts.FirstOrDefault(rate => rate.Type == CalculationAttributeType.FixCost && rate.Attribute == "HandlingFee");
                    CalculationAttribute handling = Calculation.Rates.FirstOrDefault(rate => rate.Type == CalculationAttributeType.FixCost && rate.Attribute == "HandlingFee");
                    if (handling != null)
                        HandlingFee = handling.Value;

                    CalculationAttribute tax = Calculation.Rates.FirstOrDefault(rate => rate.Type == CalculationAttributeType.Tax);
                    if (tax != null)
                    {
                        ApplyTaxRate = !tax.SkipForCalculation;
                        Taxrate = tax.Value;
                    }

                    SelectedPrintersView = new ArrayList(PrinterViews.OfType<PrinterViewInfo>()
                        .Where(printerview => Calculation.Printers.Contains(printerview.Printer))
                        .ToList());

                    SelectedMaterialsView = new ArrayList(MaterialViews.OfType<MaterialViewInfo>()
                        .Where(materialview => Calculation.Materials.Contains(materialview.Material))
                        .ToList());

                    SelectedWorkstepsView = new ArrayList(WorkstepViews.OfType<WorkstepViewInfo>()
                        .Where(workstepview => Calculation.WorkSteps.Contains(workstepview.Workstep))
                        .ToList());
                    bool updateWorksteps = false;
                    foreach (Workstep ws in Worksteps)
                    {
                        WorkstepDuration workstepDuration = Calculation.WorkStepDurations?.FirstOrDefault(wsd => wsd.WorkstepId == ws.Id);
                        if (workstepDuration != null)
                        {
                            ws.Duration = workstepDuration.Duration;
                            updateWorksteps = true;
                        }
                    }
                    if (updateWorksteps)
                        CreateWorkstepViewInfos();
                    Files = new(Calculation.Files);

                    SelectedInfoTab = 0;
                    OnPropertyChanged(nameof(Calculation));
                    OnPropertyChanged(nameof(CanBeSaved));
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventCalculationLoadedFormated, Calculation.Name, calculation.Name));
                    if (ShowCalculationResultPopup)
                    {
                        if (!Calculation.IsCalculated)
                            Calculation.CalculateCosts();
                        await ShowCalculationResult(Calculation);
                    }
                }
                else
                {
                    LogHelper.LogWarningFormatThreadSave(logger, string.Format(Strings.EventCalculationLoadFailedFormated, calculation.Name));
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, exc.Message);
                EventManager.Instance.LogError(exc);
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogLoadCalculationFailedHeadline,
                    Strings.DialogLoadCalculationFailedContent
                );
            }
        }

        #endregion

        public void OnClose()
        {

        }
        #endregion

        #region LifeCycle
        public async Task OnViewVisibleAsync()
        {
#if PERFORMANCECHECK
            string name = nameof(OnViewVisibleAsync);
            Stopwatch watch = new();
            StopWatchHelper.Start(ref watch, name, logger);
#endif
            await Task.Run(async () =>
            {
                await LoadDatabaseSettingsAction();
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    OnPropertyChanged(nameof(IsLicenseValid));
                    IsInitialVisit = false;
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
