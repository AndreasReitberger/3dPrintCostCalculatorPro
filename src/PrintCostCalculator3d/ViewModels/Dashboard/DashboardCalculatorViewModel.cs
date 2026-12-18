using AndreasReitberger.Parser.Gcode;
using AndreasReitberger.Parser.Gcode.Slicer;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using MahApps.Metro.Controls;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Documentation;
using PrintCostCalculator3d.Models.Events;
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Models.Messaging;
using PrintCostCalculator3d.Models.Syncfusion;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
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
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels.Dashboard
{
    public partial class DashboardCalculatorViewModel : ViewModelBase
    {
        #region Variables
        const int MaxConcurrentGcodeParses = 4;
        CancellationTokenSource? cts;
        readonly SharedCalculatorInstance SharedCalculatorInstance = SharedCalculatorInstance.Instance;

        #endregion

        #region Properties

        #region FileActions

        [ObservableProperty]
        public partial List<string> FileActions { get; set; } =
        [
            Strings.SelectFromList,
            Strings.ManualPrintJobInformation,
            Strings.BulkFileInput,
        ];
        #endregion

        #region ModulState
        [ObservableProperty]
        public partial DashboardTabContentType TabContentType { get; set; } = DashboardTabContentType.Calculator;

        [ObservableProperty]
        public partial bool ShowSelectedFiles { get; set; } = false;

        [ObservableProperty]
        public partial bool IsShowingCalculationResult { get; set; } = false;

        [ObservableProperty]
        public partial bool NewCalculationWhenCalculate { get; set; } = false;
        partial void OnNewCalculationWhenCalculateChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_NewCalculationWhenCalculate, value);
            }
        }

        [ObservableProperty]
        public partial bool ShowOctoPrintFunctions { get; set; } = true;
        partial void OnShowOctoPrintFunctionsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_ShowFunctions, value);
            }
        }
        #endregion

        #region Expander

        [ObservableProperty]
        public partial bool ExpandGcodeMultiParserView { get; set; }
        partial void OnExpandGcodeMultiParserViewChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeMultiParse_ExpandView, value);
            }
            if (_canGcodeMultiParseWidthChange)
            {
                ResizeGcodeMultiParse(false);
            }
        }

        bool _canGcodeMultiParseWidthChange = true;
        double _tempGcodeMultiParseWidth;

        [ObservableProperty]
        public partial GridLength GcodeMultiParserWidth { get; set; }
        partial void OnGcodeMultiParserWidthChanged(GridLength value)
        {
            if (!IsLoading && Math.Abs(value.Value - GlobalStaticConfiguration.GcodeMultiParser_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix)
            {
                // Do not save the size when collapsed
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeMultiParse_ProfileWidth, value.Value);
            }
            if (_canGcodeMultiParseWidthChange)
                ResizeGcodeMultiParse(true);
        }

        #endregion

        #region Defaults
        [ObservableProperty]
        public new partial ObservableCollection<Printer3d> DefaultPrinters { get; set; } = [];
        partial void OnDefaultPrintersChanged(ObservableCollection<Printer3d> value)
        {
            if (PrinterViews
                .OfType<PrinterViewInfo>()?
                .Where(printerview => value.Contains(printerview.Printer))?
                .ToList() is List<PrinterViewInfo> list)
            {
                SelectedPrintersView = new ArrayList(list);
            }
            else SelectedPrintersView = new ArrayList();
        }

        [ObservableProperty]
        public new partial ObservableCollection<Material3d> DefaultMaterials { get; set; } = [];
        partial void OnDefaultMaterialsChanged(ObservableCollection<Material3d> value)
        {
            if (MaterialViews
                .OfType<MaterialViewInfo>()?
                .Where(materialview => value.Contains(materialview.Material))?
                .ToList() is List<MaterialViewInfo> list)
            {
                SelectedMaterialsView = new ArrayList(list);
            }
            else SelectedMaterialsView = new ArrayList();
        }

        [ObservableProperty]
        public partial ObservableCollection<Workstep> DefaultWorksteps { get; set; } = [];
        partial void OnDefaultWorkstepsChanged(ObservableCollection<Workstep> value)
        {
            if (WorkstepViews
                .OfType<WorkstepViewInfo>()?
                .Where(workstepview => workstepview.Workstep is not null && value.Contains(workstepview.Workstep))?
                .ToList() is List<WorkstepViewInfo> list)
            {
                SelectedWorkstepsView = new ArrayList(list);
            }
            else SelectedWorkstepsView = new ArrayList();
        }

        #endregion

        #region Calculation
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CanBeSaved))]
        public partial Calculation3d? Calculation { get; set; }
        partial void OnCalculationChanged(Calculation3d? value) => SharedCalculatorInstance.Calculation = value;

        public bool CanBeSaved => Calculation is not null;

        [ObservableProperty]
        public partial int SelectedMainTab { get; set; } = 0;

        [ObservableProperty]
        public partial bool IsWorking { get; set; } = false;

        [ObservableProperty]
        public partial bool IsSendingGcode { get; set; } = false;

        [ObservableProperty]
        public partial bool AllCalcsSelected { get; set; } = false;

        #endregion

        #region Profiles

        [ObservableProperty]
        public partial Calculation3dProfile? CalculationProfile { get; set; }

        #endregion

        #region Customers

        [ObservableProperty]
        public partial Customer3d? SelectedCustomer { get; set; }

        #endregion

        #region CalculationViews

        [ObservableProperty]
        public partial ICollectionView? CalculationViews { get; set; }

        [ObservableProperty]
        public partial CalculationViewInfo? SelectedCalculationView { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(DeleteSelectedCalculationsCommand))]
        public partial IList SelectedCalculationsView { get; set; } = new ArrayList();

        #endregion

        #region PrinterViews

        [ObservableProperty]
        public partial ICollectionView? PrinterViews { get; set; }

        [ObservableProperty]
        public partial PrinterViewInfo? SelectedPrinterView { get; set; }

        [ObservableProperty]
        public partial IList SelectedPrintersView { get; set; } = new ArrayList();
        #endregion

        #region MaterialViews
        [ObservableProperty]
        public partial ICollectionView? MaterialViews { get; set; }

        [ObservableProperty]
        public partial MaterialViewInfo? SelectedMaterialView { get; set; }

        [ObservableProperty]
        public partial IList SelectedMaterialsView { get; set; } = new ArrayList();

        #endregion

        #region WorkstepViews

        [ObservableProperty]
        public partial ICollectionView? WorkstepViews { get; set; }

        [ObservableProperty]
        public partial WorkstepViewInfo? SelectedWorkstepView { get; set; }

        [ObservableProperty]
        public partial IList SelectedWorkstepsView { get; set; } = new ArrayList();

        #endregion

        #region Calculation

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(TotalPrice))]
        [NotifyPropertyChangedFor(nameof(TotalPrintTime))]
        public new partial ObservableCollection<Calculation3d> Calculations { get; set; } = [];
        partial void OnCalculationsChanged(ObservableCollection<Calculation3d> value) => SharedCalculatorInstance.SharedCalculations = value;

        public double TotalPrice => Calculations?.Sum(calc => calc.TotalCosts) ?? 0;

        public double TotalPrintTime => Calculations?.Sum(calc => calc.TotalPrintTime) ?? 0;

        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial Material3d? Material { get; set; }

        [ObservableProperty]
        public partial double Margin { get; set; } = 30;
        partial void OnMarginChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Margin, value);
            }
        }

        [ObservableProperty]
        public partial bool ApplyEnhancedMarginSettings { get; set; } = false;
        partial void OnApplyEnhancedMarginSettingsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ApplyEnhancedMarginSettings, value);
            }
        }

        [ObservableProperty]
        public partial bool ExcludeWorkstepsFromMarginCalculation { get; set; } = false;
        partial void OnExcludeWorkstepsFromMarginCalculationChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ExcludeWorkstepsFromMarginCalculation, value);
            }
        }

        [ObservableProperty]
        public partial bool ExcludeHandlingFeeFromMarginCalculation { get; set; } = true;
        partial void OnExcludeHandlingFeeFromMarginCalculationChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ExcludeHandlingFeeFromMarginCalculation, value);
            }
        }

        [ObservableProperty]
        public partial bool ExcludePrinterCostsFromMarginCalculation { get; set; } = false;
        partial void OnExcludePrinterCostsFromMarginCalculationChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ExcludePrinterCostsFromMarginCalculation, value);
            }
        }

        [ObservableProperty]
        public partial bool ExcludeMaterialCostsFromMarginCalculation { get; set; } = false;
        partial void OnExcludeMaterialCostsFromMarginCalculationChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ExcludeMaterialCostsFromMarginCalculation, value);
            }
        }

        [ObservableProperty]
        public partial bool ApplyHandlingFeePerFile { get; set; } = false;
        partial void OnApplyHandlingFeePerFileChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ApplyHandlingFeePerFile, value);
            }
        }

        [ObservableProperty]
        public partial double FailRate { get; set; } = 5;
        partial void OnFailRateChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_FailRate, value);
            }
        }

        [ObservableProperty]
        public partial int Pieces { get; set; } = 1;

        [ObservableProperty]
        public partial double Duration { get; set; } = 0;

        [ObservableProperty]
        public partial double ConsumedMaterial { get; set; } = 0;

        [ObservableProperty]
        public partial double Volume { get; set; } = 0;

        #endregion

        #region Procedure additions

        #region Filament

        [ObservableProperty]
        public partial bool ApplyNozzleWearCosts { get; set; } = false;
        partial void OnApplyNozzleWearCostsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_ApplyNozzleWearCosts, value);
            }
        }

        [ObservableProperty]
        public partial double NozzleReplacementCosts { get; set; } = 0;
        partial void OnNozzleReplacementCostsChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_NozzleReplacementCosts, value);
            }
            NozzleWearCostsPerPrintJob = NozzleReplacementCosts > 0 ? NozzleReplacementCosts * (NozzleWearFactorPerPrintJob / 100) : 0;
        }

        [ObservableProperty]
        public partial double NozzleWearFactorPerPrintJob { get; set; } = 0;
        partial void OnNozzleWearFactorPerPrintJobChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_NozzleWearFactorPerPrintJob, value);
            }
            NozzleWearCostsPerPrintJob = NozzleReplacementCosts > 0 ? NozzleReplacementCosts * (NozzleWearFactorPerPrintJob / 100) : 0;
        }

        [ObservableProperty]
        public partial double NozzleWearCostsPerPrintJob { get; set; } = 0;

        [ObservableProperty]
        public partial bool ApplyPrintSheetWearCosts { get; set; } = false;
        partial void OnApplyPrintSheetWearCostsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_ApplyPrintSheetWearCosts, value);
            }
        }

        [ObservableProperty]
        public partial double PrintSheetReplacementCosts { get; set; } = 0;
        partial void OnPrintSheetReplacementCostsChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_PrintSheetReplacementCosts, value);
            }
            PrintSheetWearCostsPerPrintJob = PrintSheetReplacementCosts > 0 ? PrintSheetReplacementCosts * (PrintSheetWearFactorPerPrintJob / 100) : 0;
        }

        [ObservableProperty]
        public partial double PrintSheetWearFactorPerPrintJob { get; set; } = 0;
        partial void OnPrintSheetWearFactorPerPrintJobChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_PrintSheetWearFactorPerPrintJob, value);
            }
            PrintSheetWearCostsPerPrintJob = PrintSheetReplacementCosts > 0 ? PrintSheetReplacementCosts * (PrintSheetWearFactorPerPrintJob / 100) : 0;
        }

        [ObservableProperty]
        public partial double PrintSheetWearCostsPerPrintJob { get; set; } = 0;

        [ObservableProperty]
        public partial bool ApplyMultiMaterialCosts { get; set; } = false;
        partial void OnApplyMultiMaterialCostsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_ApplyMultiMaterialCosts, value);
            }
        }

        [ObservableProperty]
        public partial double MultiMaterialChangeCosts { get; set; } = 0;
        partial void OnMultiMaterialChangeCostsChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_MultiMaterialChangeCosts, value);
            }
        }

        [ObservableProperty]
        public partial double MultiMaterialChangesPerPrint { get; set; } = 0;
        partial void OnMultiMaterialChangesPerPrintChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_MultiMaterialChangesPerPrint, value);
            }
        }

        [ObservableProperty]
        public partial bool MultiMaterialAllSelectetMaterialsAreUsed { get; set; } = false;
        partial void OnMultiMaterialAllSelectetMaterialsAreUsedChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_MultiMaterialAllSelectetMaterialsAreUsed, value);
            }
        }

        [ObservableProperty]
        public partial bool ApplyFilamentDryingCosts { get; set; } = false;
        partial void OnApplyFilamentDryingCostsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_ApplyFilamentDryingCosts, value);
            }
        }

        [ObservableProperty]
        public partial double FilamentDryerReplacementCosts { get; set; } = 0;
        partial void OnFilamentDryerReplacementCostsChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_FilamentDryerReplacementCosts, value);
            }
            FilamentDryerWearCostsPerPrintJob = FilamentDryerReplacementCosts > 0 ? FilamentDryerReplacementCosts * (FilamentDryerWearFactorPerPrintJob / 100) : 0;
        }

        [ObservableProperty]
        public partial double FilamentDryerWearFactorPerPrintJob { get; set; } = 0;
        partial void OnFilamentDryerWearFactorPerPrintJobChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_FilamentDryerWearFactorPerPrintJob, value);
            }
            FilamentDryerWearCostsPerPrintJob = FilamentDryerReplacementCosts > 0 ? FilamentDryerReplacementCosts * (FilamentDryerWearFactorPerPrintJob / 100) : 0;
        }

        [ObservableProperty]
        public partial double FilamentDryerWearCostsPerPrintJob { get; set; } = 0;

        [ObservableProperty]
        public partial double FilamentDryerEnergyCosts { get; set; } = 0;
        partial void OnFilamentDryerEnergyCostsChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_FilamentDryerEnergyCosts, value);
            }
            FilamentDryerEnergyCostsPerPrintJob = FilamentDryerEnergyCosts * FilamentDryerEnergyConsumption * FilamentDryerDuration;
        }

        [ObservableProperty]
        public partial double FilamentDryerDuration { get; set; } = 0;
        partial void OnFilamentDryerDurationChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_FilamentDryerDuration, value);
            }
            FilamentDryerEnergyCostsPerPrintJob = FilamentDryerEnergyCosts * FilamentDryerEnergyConsumption * FilamentDryerDuration;
        }

        [ObservableProperty]
        public partial double FilamentDryerEnergyConsumption { get; set; } = 0;
        partial void OnFilamentDryerEnergyConsumptionChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Filament_FilamentDryerEnergyConsumption, value);
            }
            FilamentDryerEnergyCostsPerPrintJob = FilamentDryerEnergyCosts * FilamentDryerEnergyConsumption * FilamentDryerDuration;
        }

        [ObservableProperty]
        public partial double FilamentDryerEnergyCostsPerPrintJob { get; set; } = 0;
        #endregion

        #region Resin

        [ObservableProperty]
        public partial bool ApplyResinGlovesCosts { get; set; } = false;
        partial void OnApplyResinGlovesCostsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_ApplyGlovesCosts, value);
            }
        }

        [ObservableProperty]
        public partial double GlovesPerPrintJob { get; set; } = 2;
        partial void OnGlovesPerPrintJobChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_GlovesPerPrintJob, value);
            }
        }

        [ObservableProperty]
        public partial double GlovesInPackage { get; set; } = 100d;
        partial void OnGlovesInPackageChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_GlovesInPackage, value);
            }
            CostPerGlove = GlovesPackagePrice > 0 ? GlovesPackagePrice / GlovesInPackage : 0;
        }

        [ObservableProperty]
        public partial double GlovesPackagePrice { get; set; } = 0;
        partial void OnGlovesPackagePriceChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_GlovesPackagePrice, value);
            }
            CostPerGlove = GlovesPackagePrice > 0 ? GlovesPackagePrice / GlovesInPackage : 0;
        }

        [ObservableProperty]
        public partial double CostPerGlove { get; set; } = 0;

        [ObservableProperty]
        public partial bool ApplyResinFilterCosts { get; set; } = false;
        partial void OnApplyResinFilterCostsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_ApplyFilterCosts, value);
            }
        }

        [ObservableProperty]
        public partial double FiltersPerPrintJob { get; set; } = 0.25f;
        partial void OnFiltersPerPrintJobChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_FiltersPerPrintJob, value);
            }
        }

        [ObservableProperty]
        public partial double FiltersInPackage { get; set; } = 150d;
        partial void OnFiltersInPackageChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_FiltersInPackage, value);
            }
            CostPerFilter = GlovesPackagePrice > 0 ? FiltersPackagePrice / FiltersInPackage : 0;
        }

        [ObservableProperty]
        public partial double FiltersPackagePrice { get; set; } = 0;
        partial void OnFiltersPackagePriceChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_FiltersPackagePrice, value);
            }
            CostPerFilter = FiltersPackagePrice > 0 ? FiltersPackagePrice / FiltersInPackage : 0;
        }

        [ObservableProperty]
        public partial double CostPerFilter { get; set; } = 0;

        [ObservableProperty]
        public partial bool ApplyResinWashingCosts { get; set; } = false;
        partial void OnApplyResinWashingCostsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_ApplyWashingCosts, value);
            }
        }

        [ObservableProperty]
        public partial double IsopropanolContainerContent { get; set; } = 5;
        partial void OnIsopropanolContainerContentChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_IsopropanolContainerContent, value);
            }
            CostPerLiterIsopropanol = IsopropanolContainerContent > 0 ? IsopropanolContainerPrice / IsopropanolContainerContent : 0;
        }

        [ObservableProperty]
        public partial double IsopropanolContainerPrice { get; set; } = 35;
        partial void OnIsopropanolContainerPriceChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_IsopropanolContainerPrice, value);
            }
            CostPerLiterIsopropanol = IsopropanolContainerContent > 0 ? IsopropanolContainerPrice / IsopropanolContainerContent : 0;
        }

        [ObservableProperty]
        public partial double CostPerLiterIsopropanol { get; set; } = 0;

        [ObservableProperty]
        public partial double IsopropanolPerPrintJob { get; set; } = 0.25f;
        partial void OnIsopropanolPerPrintJobChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_IsopropanolPerPrintJob, value);
            }
        }

        [ObservableProperty]
        public partial bool ApplyResinCuringCosts { get; set; } = false;
        partial void OnApplyResinCuringCostsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_ApplyCuringCosts, value);
            }
        }

        [ObservableProperty]
        public partial double CuringCostsPerHour { get; set; } = 1;
        partial void OnCuringCostsPerHourChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_CuringCostsPerHour, value);
            }
        }

        [ObservableProperty]
        public partial double CuringDurationInMintues { get; set; } = 5;
        partial void OnCuringDurationInMintuesChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_CuringCostsPerHour, value);
            }
        }

        [ObservableProperty]
        public partial double CostsForCuring { get; set; } = 0;

        [ObservableProperty]
        public partial bool ApplyResinTankWearCosts { get; set; } = false;
        partial void OnApplyResinTankWearCostsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_ApplyResinTankWearCosts, value);
            }
        }

        [ObservableProperty]
        public partial double ResinTankReplacementCosts { get; set; } = 0;
        partial void OnResinTankReplacementCostsChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_ResinTankReplacementCosts, value);
            }
            ResinTankWearCostsPerPrintJob = ResinTankReplacementCosts > 0 ? ResinTankReplacementCosts * (ResinTankWearFactorPerPrintJob / 100) : 0;
        }

        [ObservableProperty]
        public partial double ResinTankWearFactorPerPrintJob { get; set; } = 0;
        partial void OnResinTankWearFactorPerPrintJobChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_Resin_ResinTankWearFactorPerPrintJob, value);
            }
            ResinTankWearCostsPerPrintJob = ResinTankReplacementCosts > 0 ? ResinTankReplacementCosts * (ResinTankWearFactorPerPrintJob / 100) : 0;
        }

        [ObservableProperty]
        public partial double ResinTankWearCostsPerPrintJob { get; set; } = 0;

        #endregion

        #region Powder

        [ObservableProperty]
        public partial bool ApplySLSRefreshing { get; set; } = false;
        partial void OnApplySLSRefreshingChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_SLS_ApplyRefreshing, value);
            }
        }

        [ObservableProperty]
        public partial double PowderInBuildArea { get; set; } = 0;

        [ObservableProperty]
        public partial double PowderRefreshRate { get; set; } = 30;

        [ObservableProperty]
        public partial double RefreshedPowder { get; set; } = 0;

        #endregion

        #endregion

        #region Gcode
        [ObservableProperty]
        public partial Gcode? Gcode { get; set; }

        [ObservableProperty]
        public partial ObservableCollection<Gcode> Gcodes { get; set; } = [];

        [ObservableProperty]
        public partial File3d? SingleFile { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(DeleteSelectedFilesCommand))]
        public partial IList SelectedFiles { get; set; } = new ArrayList();

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(DeleteSelectedGCodeFilesCommand))]
        public partial IList SelectedGcodeFiles { get; set; } = new ArrayList();
        partial void OnSelectedGcodeFilesChanged(IList value)
        {
            TotalFileCount = (value?.Count + SelectedStlFiles?.Count) ?? 0;
        }

        [ObservableProperty]
        public partial ObservableCollection<Gcode> GcodesQueue { get; set; } = [];

        #endregion

        #region Stl

        [ObservableProperty]
        public partial Stl? StlFile { get; set; }

        [ObservableProperty]
        public partial ObservableCollection<Stl> StlFiles { get; set; } = [];

        [ObservableProperty]
        public partial IList SelectedStlFiles { get; set; } = new ArrayList();

        partial void OnSelectedStlFilesChanged(IList value)
        {
            TotalFileCount = (SelectedGcodeFiles?.Count + SelectedStlFiles?.Count) ?? 0;
        }

        #endregion

        #region TotalFiles

        [ObservableProperty]
        public partial int TotalFileCount { get; set; } = 0;

        #endregion

        #endregion

        #region Settings 

        [ObservableProperty]
        public partial bool ListViewItemTemplate { get; set; } = true;
        partial void OnListViewItemTemplateChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ListViewItemTemplate, value);
            }
        }

        [ObservableProperty]
        public partial bool ShowCalculationResultPopup { get; set; } = true;
        partial void OnShowCalculationResultPopupChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_OpenCalculationResultView, value);
            }
        }

        [ObservableProperty]
        public partial bool ApplyEnergyCosts { get; set; } = false;
        partial void OnApplyEnergyCostsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ApplyEnergyCosts, value);
            }
        }

        [ObservableProperty]
        public partial bool ApplyProcedureSpecificAdditions { get; set; } = false;
        partial void OnApplyProcedureSpecificAdditionsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ApplyProcedureSpecificAdditions, value);
            }
        }

        [ObservableProperty]
        public partial Printer3dType Type { get; set; } = Printer3dType.FDM;

        [ObservableProperty]
        public partial Material3dFamily Procedure { get; set; } = Material3dFamily.Filament;
        partial void OnProcedureChanged(Material3dFamily value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_LastProcedure, value);
            }
        }

        [ObservableProperty]
        public partial IList ProceduresList { get; set; } = new ArrayList();

        [ObservableProperty]
        public partial int ProcedureTabIndex { get; set; } = 0;

        [ObservableProperty]
        public partial int SelectedInfoTab { get; set; } = 0;
        partial void OnSelectedInfoTabChanged(int value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_SelectedInfoTab, value);
            }
        }

        [ObservableProperty]
        public partial bool ApplyCustomAdditions { get; set; } = false;
        partial void OnApplyCustomAdditionsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ApplyCustomAdditions, value);
            }
        }

        [ObservableProperty]
        public new partial ObservableCollection<CustomAddition> CustomAdditions { get; set; } = [];
        partial void OnCustomAdditionsChanged(ObservableCollection<CustomAddition> value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_CustomAdditions, value);
            }
        }

        [ObservableProperty]
        public partial CustomAddition? CustomAddition { get; set; }

        [ObservableProperty]
        public partial IList SelectedCustomAdditions { get; set; } = new ArrayList();

        [ObservableProperty]
        public partial double PowerLevel { get; set; } = 75;
        partial void OnPowerLevelChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_PowerLevel, value);
            }
        }

        [ObservableProperty]
        public partial double EnergyCosts { get; set; } = 0;
        partial void OnEnergyCostsChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_EnergyCosts, value);
            }
        }

        [ObservableProperty]
        public partial double HandlingFee { get; set; } = 5;
        partial void OnHandlingFeeChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_HandlingFee, value);
            }
        }

        [ObservableProperty]
        public partial bool ApplyTaxRate { get; set; } = false;
        partial void OnApplyTaxRateChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ApplyTaxRate, value);
            }
        }

        [ObservableProperty]
        public partial double TaxRate { get; set; } = 19;
        partial void OnTaxRateChanged(double value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_TaxRate, value);
            }
        }

        [ObservableProperty]
        public partial bool ShowGcodeInfos { get; set; } = false;
        partial void OnShowGcodeInfosChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ShowGcodeInfos, value);
            }
        }

        [ObservableProperty]
        public partial bool ShowGcodeGrid { get; set; } = false;
        partial void OnShowGcodeGridChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ShowGcodeGrid, value);
            }
        }

        [ObservableProperty]
        public partial bool ApplyCustomer { get; set; } = false;
        partial void OnApplyCustomerChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ApplyCustomer, value);
            }
        }

        #endregion


        #region Constructor
        public DashboardCalculatorViewModel(IDialogCoordinator dialog, DashboardTabContentType TabName) : base(dialog)
        {
            TabContentType = TabName;

            DialogCoordinator = dialog;
            RegisterMessages();

#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif

            SharedCalculatorInstance.OnCalculationsChanged += SharedCalculatorInstance_OnCalculationsChanged;
            SharedCalculatorInstance.OnSelectedCalculationChanged += SharedCalculatorInstance_OnSelectedCalculationChanged;

            SharedCalculatorInstance.OnGcodesChanged += SharedCalculatorInstance_OnGcodesChanged;
            SharedCalculatorInstance.OnSelectedGcodeChanged += SharedCalculatorInstance_OnSelectedGcodeChanged;

            Printers.CollectionChanged += Printers_CollectionChanged;
            Materials.CollectionChanged += Materials_CollectionChanged;
            Worksteps.CollectionChanged += Worksteps_CollectionChanged;

            Calculations = SharedCalculatorInstance.SharedCalculations;
            Calculations.CollectionChanged += Calculations_CollectionChanged;

            Gcode = SharedCalculatorInstance.Gcode;
            Gcodes = [.. SharedCalculatorInstance.GcodeFiles];
            Gcodes.CollectionChanged += Gcodes_CollectionChanged;
            //StlFiles.CollectionChanged += StlFiles_CollectionChanged;

#if WINDOWS7_0_OR_GREATER
            CreatePrinterViewInfos();
            CreateMaterialViewInfos();
            CreateWorkstepViewInfos();
#endif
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
            if (msg is not null)
            {

            }
        }
        async Task CalculationReceivedAsync(Calculation3d msg)
        {
            if (msg is not null)
            {
                await LoadCalculation(msg);
            }
        }
        async Task GcodeParseActionAsync(GcodesParseMessage msg)
        {
            if (msg is null)
                return;

            cts?.Cancel();
            CancellationTokenSource parseCts = new();
            cts = parseCts;
            CancellationToken cancellationToken = parseCts.Token;

            try
            {
                bool preferSlicerCommentRead = DatabaseHandler.Instance.GetSettingsObject(
                    ApplicationSettingsKey.GcodeParser_PreferValuesInCommentsFromKnownSlicers, true);

                foreach (List<string> files in msg.GcodeFiles)
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    List<(Gcode QueueItem, IProgress<int> Progress)> jobs = [];
                    foreach (string file in files)
                    {
                        Gcode queueItem = new(file);
                        Progress<int> progress = new(percent =>
                            Application.Current.Dispatcher.BeginInvoke(new Action(() => queueItem.Progress = percent)));
                        jobs.Add((queueItem, progress));
                    }

                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        foreach ((Gcode queueItem, _) in jobs)
                            GcodesQueue.Add(queueItem);
                    });

                    int nextJobIndex = -1;
                    Task[] workers = Enumerable.Range(0, Math.Min(MaxConcurrentGcodeParses, jobs.Count))
                        .Select(_ => Task.Run(async () =>
                        {
                            while (!cancellationToken.IsCancellationRequested)
                            {
                                int jobIndex = Interlocked.Increment(ref nextJobIndex);
                                if (jobIndex >= jobs.Count)
                                    return;

                                (Gcode queueItem, IProgress<int> progress) = jobs[jobIndex];
                                await ParseGcodeFileAsync(
                                    queueItem, progress, msg.SlicerConfig, preferSlicerCommentRead, cancellationToken);
                            }
                        }, cancellationToken))
                        .ToArray();

                    try
                    {
                        await Task.WhenAll(workers);
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                    }
                    finally
                    {
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            foreach ((Gcode queueItem, _) in jobs)
                                _ = GcodesQueue.Remove(queueItem);
                        });
                    }
                }
            }
            finally
            {
                if (ReferenceEquals(cts, parseCts))
                    cts = null;
                parseCts.Dispose();
            }
        }

        async Task ParseGcodeFileAsync(
            Gcode queueItem,
            IProgress<int> progress,
            SlicerPrinterConfiguration? slicerConfig,
            bool preferSlicerCommentRead,
            CancellationToken cancellationToken)
        {
            try
            {
                Gcode parsedGcode = await GcodeParser.Instance.FromGcodeAsync(
                    queueItem, progress, cancellationToken, preferSlicerCommentRead, slicerConfig);

                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    Files.Add(new File3d()
                    {
                        FileName = parsedGcode.FileName,
                        Name = parsedGcode.FileName,
                        FilePath = parsedGcode.FilePath,
                        PrintTime = parsedGcode.PrintTime,
                        Volume = parsedGcode.ExtrudedFilamentVolume,
                    });
                    Gcodes.Add(parsedGcode);
                });

                LogHelper.LogInfoThreadSave(
                    logger,
                    string.Format(Strings.EventGcodeFileParseSucceededFormated, parsedGcode.FileName, parsedGcode.ParsingDuration.ToString()));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            finally
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => _ = GcodesQueue.Remove(queueItem));
            }
        }
        void CalculationsChangedAction(CalculationsChangedMessage msg)
        {
            if (msg is not null)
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
                        Calculation3d? calculation = Calculations.FirstOrDefault(calc => calc.Id == msg.Calculation.Id);
                        if (calculation is not null)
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
                if (msg is not null)
                {
                    if (msg.CalculationId == Guid.Empty)
                    {
                        return;
                    }
                    Calculation3d? calc = Calculations.FirstOrDefault(c => c.Id == msg.CalculationId);
                    if (calc is null)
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
                            LoadCalculationIntoCalculatorFromTemplate(calc);
                            break;
                        case CalculationMessagingAction.Show:
                            await ShowCalculationResult(calc);
                            break;
                        case CalculationMessagingAction.Save:
                            await SaveCalculationFromTemplate(calc);
                            break;
                        case CalculationMessagingAction.Invalidate:
                            break;
                        case CalculationMessagingAction.Export:
                            await ExportCalculation(calc);
                            break;
                        case CalculationMessagingAction.ExportExcel:
                            await ExportCalculationToExcel();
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
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        void CustomAdditions_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(CustomAdditions));
            DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_CustomAdditions, CustomAdditions);
        }

        void StlFiles_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(StlFiles));
        }

        void Gcodes_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(Gcodes));
        }

        void Calculations_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(Calculations));
            OnPropertyChanged(nameof(TotalPrice));
            OnPropertyChanged(nameof(TotalPrintTime));
            CreateCalculationViewInfos();
            try
            {
                if (e is not null)
                {
                    switch (e.Action)
                    {
                        case NotifyCollectionChangedAction.Add:
                            foreach (object? calc in e?.NewItems)
                            {
                                Calculation3d newItem = (Calculation3d)calc;
                                if (newItem == null)
                                    continue;
                                SharedCalculatorInstance.AddCalculation(newItem);
                                //WeakReferenceMessenger.Default.Send(new CalculationsChangedMessage() { Calculation = newItem, Action = MessagingAction.Add });
                            }

                            break;
                        case NotifyCollectionChangedAction.Remove:
                            foreach (object? calc in e?.OldItems)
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
                            SharedCalculatorInstance.SharedCalculations.Clear();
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

        void Worksteps_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            CreateWorkstepViewInfos();
            //SettingsManager.Save();
        }

        void Materials_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            CreateMaterialViewInfos();
            //SettingsManager.Save();
        }
        void Printers_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            CreatePrinterViewInfos();
            //SettingsManager.Save();
        }

        #region SharedInstance
        void SharedCalculatorInstance_OnSelectedCalculationChanged(object? sender, CalculationChangedEventArgs e)
        {
            if (e is not null)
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

        void SharedCalculatorInstance_OnCalculationsChanged(object? sender, CalculationsChangedEventArgs e)
        {
            if (e is not null)
            {
                switch (e.Action)
                {
                    case NotifyCollectionChangedAction.Add:
                        if (e.NewItems is not null)
                        {
                            foreach (Calculation3d calc in e.NewItems)
                            {
                                // Check if item has not been added already
                                Calculation3d? item = Calculations.FirstOrDefault(c => c.Id == calc.Id);
                                if (item is not null) continue;
                                Calculations.Add(calc);
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Remove:
                        if (e.OldItems is not null)
                        {
                            foreach (Calculation3d calc in e.OldItems)
                            {
                                Calculation3d? item = Calculations.FirstOrDefault(c => c.Id == calc.Id);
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

        void SharedCalculatorInstance_OnSelectedGcodeChanged(object? sender, GcodeChangedEventArgs e)
        {
            if (e is not null)
            {
                Gcode = e.NewGcode;
            }
        }

        void SharedCalculatorInstance_OnGcodesChanged(object? sender, GcodesChangedEventArgs e)
        {
            if (e is not null)
            {
                switch (e.Action)
                {
                    case NotifyCollectionChangedAction.Add:
                        if (e.NewItems is not null)
                        {
                            foreach (Gcode gc in e.NewItems)
                            {
                                // Check if item has not been added already
                                Gcode? item = Gcodes.FirstOrDefault(c => c.Id == gc.Id);
                                if (item is not null) continue;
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
                        if (e.OldItems is not null)
                        {
                            foreach (Gcode gc in e.OldItems)
                            {
                                Gcode? item = Gcodes.FirstOrDefault(c => c.Id == gc.Id);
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


        #region HostView

        //public ICommand OpenDocumentationCommand => new RelayCommand((p) => OpenDocumentationAction(p));
        [RelayCommand]
        void OpenDocumentation(object parameter)
        {
            string? modul = parameter as string;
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

        //public ICommand ClearFormCommand => new RelayCommand((p) => ClearFormAction());
        [RelayCommand]
        void ClearForm()
        {
            try
            {
                DispatchManager.UpdateUIThreadSave(() =>
                {
                    Name = string.Empty;
                    SelectedPrintersView = DefaultPrinters.Count == 0 ? [] : new ArrayList(PrinterViews.OfType<PrinterViewInfo>()
                                    .Where(printerview => DefaultPrinters.Contains(printerview.Printer))
                                    .ToList());
                    SelectedMaterialsView = DefaultMaterials.Count == 0 ? [] : new ArrayList(MaterialViews.OfType<MaterialViewInfo>()
                                    .Where(materialview => DefaultMaterials.Contains(materialview.Material))
                                    .ToList());
                    SelectedWorkstepsView = DefaultWorksteps.Count == 0 ? [] : new ArrayList(WorkstepViews.OfType<WorkstepViewInfo>()
                                    .Where(workstepview => DefaultWorksteps.Contains(workstepview.Workstep))
                                    .ToList());
                    Files = [];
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
        [SupportedOSPlatform("windows")]
        void CreatePrinterViewInfos()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                ObservableCollection<Printer3d> selection = [.. SelectedPrintersView.OfType<PrinterViewInfo>().ToList().Select(p => p.Printer).ToList()];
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

        [SupportedOSPlatform("windows")]
        void CreateCalculationViewInfos()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                ObservableCollection<Calculation3d> selection = [.. SelectedCalculationsView.OfType<CalculationViewInfo>().ToList().Select(calc => calc.Calculation).ToList()];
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
        [SupportedOSPlatform("windows")]
        void CreateMaterialViewInfos()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                ObservableCollection<Material3d> selection = [.. SelectedMaterialsView.OfType<MaterialViewInfo>().ToList().Select(mat => mat.Material).ToList()];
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
        [SupportedOSPlatform("windows")]
        void CreateWorkstepViewInfos()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                ObservableCollection<Workstep> selection = [.. SelectedWorkstepsView.OfType<WorkstepViewInfo>().ToList().Select(ws => ws.Workstep).ToList()];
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
                if (calculation is not null)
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
                                    CalculationProcedureParameter? ratio = attr.Parameters.FirstOrDefault(para => para.Type == ProcedureParameter.MinPowderNeeded);
                                    if (ratio is not null)
                                    {
                                        PowderInBuildArea = ratio.Value;
                                        ApplySLSRefreshing = true;
                                    }
                                    else
                                        ApplySLSRefreshing = false;
                                    break;
                                case ProcedureAttribute.NozzleWear:
                                    CalculationProcedureParameter? nozzleWearCosts = attr.Parameters.FirstOrDefault(para => para.Type == ProcedureParameter.NozzleWearCosts);
                                    if (nozzleWearCosts is not null)
                                    {
                                        ApplyNozzleWearCosts = true;
                                    }
                                    else
                                        ApplyNozzleWearCosts = false;
                                    break;
                                case ProcedureAttribute.PrintSheetWear:
                                    CalculationProcedureParameter? printSheetWearCosts = attr.Parameters.FirstOrDefault(para => para.Type == ProcedureParameter.PrintSheetWearCosts);
                                    if (printSheetWearCosts is not null)
                                    {
                                        ApplyPrintSheetWearCosts = true;
                                    }
                                    else
                                        ApplyPrintSheetWearCosts = false;
                                    break;
                                case ProcedureAttribute.ResinTankWear:
                                    CalculationProcedureParameter? resinTankWearCosts = attr.Parameters.FirstOrDefault(para => para.Type == ProcedureParameter.ResinTankWearCosts);
                                    if (resinTankWearCosts is not null)
                                    {
                                        ApplyResinTankWearCosts = true;
                                    }
                                    else
                                        ApplyResinTankWearCosts = false;
                                    break;
                                case ProcedureAttribute.CuringCosts:
                                    CalculationProcedureParameter? curingCosts = attr.Parameters.FirstOrDefault(para => para.Type == ProcedureParameter.CuringCosts);
                                    if (curingCosts is not null)
                                    {
                                        ApplyResinCuringCosts = true;
                                    }
                                    else
                                        ApplyResinCuringCosts = false;
                                    break;
                                case ProcedureAttribute.GlovesCosts:
                                    CalculationProcedureParameter? gloveCosts = attr.Parameters.FirstOrDefault(para => para.Type == ProcedureParameter.GloveCosts);
                                    if (gloveCosts is not null)
                                    {
                                        ApplyResinGlovesCosts = true;
                                    }
                                    else
                                        ApplyResinGlovesCosts = false;
                                    break;
                                case ProcedureAttribute.WashingCosts:
                                    CalculationProcedureParameter? washingCost = attr.Parameters.FirstOrDefault(para => para.Type == ProcedureParameter.WashingCosts);
                                    if (washingCost is not null)
                                    {
                                        ApplyResinWashingCosts = true;
                                    }
                                    else
                                        ApplyResinWashingCosts = false;
                                    break;
                                case ProcedureAttribute.FilterCosts:
                                    CalculationProcedureParameter? filterCosts = attr.Parameters.FirstOrDefault(para => para.Type == ProcedureParameter.FilterCosts);
                                    if (filterCosts is not null)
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

                    CalculationAttribute? margin = Calculation?.Rates.FirstOrDefault(rate => rate.Type == CalculationAttributeType.Margin);
                    if (margin is not null)
                        Margin = margin.Value;
                    //CalculationAttribute handling = Calculation.FixCosts.FirstOrDefault(rate => rate.Type == CalculationAttributeType.FixCost && rate.Attribute == "HandlingFee");
                    CalculationAttribute? handling = Calculation?.Rates.FirstOrDefault(rate => rate.Type == CalculationAttributeType.FixCost && rate.Attribute == "HandlingFee");
                    if (handling is not null)
                        HandlingFee = handling.Value;

                    CalculationAttribute? tax = Calculation?.Rates.FirstOrDefault(rate => rate.Type == CalculationAttributeType.Tax);
                    if (tax is not null)
                    {
                        ApplyTaxRate = !tax.SkipForCalculation;
                        TaxRate = tax.Value;
                    }
                    bool updatePrinterViews = false;
                    foreach (Printer3d p in Calculation?.Printers)
                    {
                        if (!Printers.Contains(p))
                        {
                            Printers.Add(p);
                            updatePrinterViews = true;
                        }
                    }
                    if (updatePrinterViews)
                        CreatePrinterViewInfos();

                    SelectedPrintersView = new ArrayList(PrinterViews?.OfType<PrinterViewInfo>()
                        .Where(printerview => Calculation?.Printers.Contains(printerview.Printer) is true)
                        .ToList() ?? []);

                    bool updateMaterialViews = false;
                    foreach (Material3d m in Calculation?.Materials)
                    {
                        if (!Materials.Contains(m))
                        {
                            Materials.Add(m);
                            updateMaterialViews = true;
                        }
                    }
                    if (updateMaterialViews)
                        CreateMaterialViewInfos();

                    SelectedMaterialsView = new ArrayList(MaterialViews?.OfType<MaterialViewInfo>()
                        .Where(materialview => Calculation?.Materials.Contains(materialview.Material) is true)
                        .ToList() ?? []);

                    bool updateWorkstepViews = false;
                    foreach (Workstep w in Calculation?.WorkSteps)
                    {
                        if (!Worksteps.Contains(w))
                        {
                            Worksteps.Add(w);
                            updateWorkstepViews = true;
                        }
                    }
                    if (updateWorkstepViews)
                        CreateWorkstepViewInfos();

                    SelectedWorkstepsView = new ArrayList(WorkstepViews?.OfType<WorkstepViewInfo>()
                        .Where(workstepview => Calculation?.WorkSteps.Contains(workstepview.Workstep) is true)
                        .ToList() ?? []);
                    bool updateWorksteps = false;
                    foreach (Workstep ws in Worksteps)
                    {
                        WorkstepDuration? workstepDuration = Calculation?.WorkStepDurations?.FirstOrDefault(wsd => wsd.WorkstepId == ws.Id);
                        if (workstepDuration is not null)
                        {
                            ws.Duration = workstepDuration.Duration;
                            updateWorksteps = true;
                        }
                    }
#if WINDOWS7_0_OR_GREATER
                    if (updateWorksteps)
                        CreateWorkstepViewInfos();
#endif
                    Files = [.. Calculation?.Files ?? []];

                    SelectedInfoTab = 0;
                    OnPropertyChanged(nameof(Calculation));
                    OnPropertyChanged(nameof(CanBeSaved));
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventCalculationLoadedFormated, Calculation?.Name, calculation.Name));
                    if (ShowCalculationResultPopup)
                    {
                        if (Calculation?.IsCalculated is false)
                            Calculation?.CalculateCosts();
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
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogLoadCalculationFailedHeadline,
                    Strings.DialogLoadCalculationFailedContent
                );
            }
        }

        #endregion

        public void OnClose()
        {
            cts?.Cancel();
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
                await LoadDatabaseSettings();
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
