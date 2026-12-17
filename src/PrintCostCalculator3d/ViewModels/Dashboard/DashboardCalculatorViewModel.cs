using AndreasReitberger.Parser.Gcode;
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
using System.Windows.Media;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels.Dashboard
{
    public partial class DashboardCalculatorViewModel : ViewModelBase
    {
        #region Variables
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

        #region Search
        [ObservableProperty]
        public partial string SearchPrinter { get; set; } = string.Empty;
        partial void OnSearchPrinterChanged(string value)
        {
            PrinterViews?.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(PrinterViews);
            IEqualityComparer<string> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                if (o is not PrinterViewInfo p) return false;
                string[] patterns = value.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                if (patterns.Length == 1 || patterns.Length == 0)
                    return p.Name.ToLower().Contains(value.ToLower());
                else
                {
                    return patterns.Any(p.Name.ToLower().Contains) ||
                        patterns.Any(pattern => p.Printer?.Manufacturer?.Name?.ToLower().Contains(pattern) == true);
                }
            };
        }

        [ObservableProperty]
        public partial string SearchOffer { get; set; } = string.Empty;
        partial void OnSearchOfferChanged(string value)
        {
            CalculationViews?.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(CalculationViews);
            IEqualityComparer<string> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                if (o is not CalculationViewInfo p) return false;
                string[] patterns = value.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                if (patterns.Length == 1 || patterns.Length == 0)
                    return p.Name.ToLower().Contains(value.ToLower());
                else
                {
                    return patterns.Any(p.Name.ToLower().Contains) ||
                        patterns.Any(pattern => p.Calculation?.Name?.ToLower().Contains(pattern) == true);
                }
            };
        }

        [ObservableProperty]
        public partial string SearchMaterial { get; set; } = string.Empty;
        partial void OnSearchMaterialChanged(string value)
        {
            MaterialViews?.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(MaterialViews);
            IEqualityComparer<string> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                if (o is not MaterialViewInfo p) return false;
                string[] patterns = value.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                if (patterns.Length == 1 || patterns.Length == 0)
                    return p.Name.ToLower().Contains(value.ToLower()) ||
                        p.Material?.SKU?.ToLower().Contains(value.ToLower()) == true;
                else
                {
                    return patterns.Any(p.Name.ToLower().Contains) ||
                        patterns.Any(pattern => p.Material?.SKU?.ToLower().Contains(pattern) == true);
                }
            };
        }

        [ObservableProperty]
        public partial string SearchWorksteps { get; set; } = string.Empty;
        partial void OnSearchWorkstepsChanged(string value)
        {
            WorkstepViews?.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(WorkstepViews);
            IEqualityComparer<string> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                if (o is not WorkstepViewInfo p) return false;
                string[] patterns = value.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                if (patterns.Length == 1 || patterns.Length == 0)
                    return p.Name.ToLower().Contains(value.ToLower());
                else
                {
                    return patterns.Any(p.Name.ToLower().Contains) ||
                        patterns.Any(pattern => p.Workstep?.Category?.Name?.ToLower().Contains(pattern) == true);
                }
            };
        }

        [ObservableProperty]
        public partial string SearchStlFiles { get; set; } = string.Empty;
        partial void OnSearchStlFilesChanged(string value)
        {
            ICollectionView view = CollectionViewSource.GetDefaultView(StlFiles);
            IEqualityComparer<string> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                if (o is not Stl p) return false;
                return p.FileName.Contains(value) || p.StlFilePath.Contains(value) || Regex.IsMatch(p.FileName, value, RegexOptions.IgnoreCase);
            };
        }

        [ObservableProperty]
        public partial string SearchGCodeFiles { get; set; } = string.Empty;
        partial void OnSearchGCodeFilesChanged(string value)
        {
            ICollectionView view = CollectionViewSource.GetDefaultView(Gcodes);
            IEqualityComparer<string> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                if (o is not Gcode p) return false;
                return p.FileName.Contains(value) || p.FilePath.Contains(value) || Regex.IsMatch(p.FileName, value, RegexOptions.IgnoreCase);
            };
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
            if (msg is not null)
            {
                cts = new CancellationTokenSource();
                foreach (List<string> files in msg.GcodeFiles)
                {
                    List<Task> tasks = [];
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

        #region Database

        //public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettings());
        [RelayCommand]
        async Task LoadDatabaseSettings()
        {
            try
            {
#if PERFORMANCECHECK
                string name = nameof(LoadDatabaseSettingsAction);
                Stopwatch watch = new();
                StopWatchHelper.Start(ref watch, name, logger);
#endif
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                List<Task> tasks =
                [
                    LoadCustomersView(),
                    LoadCalculationProfilesView(),
                    LoadPrintersView(),
                    LoadMaterialsView(),
                    LoadWorkstepsView(),
                    LoadCustomAdditionsView(),
                    LoadCalculationsView(),
                ];
                await Task.WhenAll(tasks);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
                    [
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

                        ApplicationSettingsKey.Calculation_Filament_ApplyFilamentDryingCosts,
                        ApplicationSettingsKey.Calculation_Filament_FilamentDryerReplacementCosts,
                        ApplicationSettingsKey.Calculation_Filament_FilamentDryerWearFactorPerPrintJob,
                        ApplicationSettingsKey.Calculation_Filament_FilamentDryerEnergyCosts,
                        ApplicationSettingsKey.Calculation_Filament_FilamentDryerDuration,
                        ApplicationSettingsKey.Calculation_Filament_FilamentDryerEnergyConsumption,

                        ApplicationSettingsKey.Calculation_ApplyCustomAdditions,
                        //ApplicationSettingsKey.Calculation_CustomAdditions,

                        ApplicationSettingsKey.OctoPrint_ShowFunctions,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            // General
                            NewCalculationWhenCalculate = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.General_NewCalculationWhenCalculate);
                            ShowCalculationResultPopup = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.General_OpenCalculationResultView);

                            // View
                            ExpandGcodeMultiParserView = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.GcodeMultiParse_ExpandView);
                            _tempGcodeMultiParseWidth = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.GcodeMultiParse_ProfileWidth);
                            GcodeMultiParserWidth = ExpandGcodeMultiParserView ?
                                new GridLength(_tempGcodeMultiParseWidth) :
                                new GridLength(GlobalStaticConfiguration.GcodeMultiParser_WidthCollapsed);

                            // Defaults
                            if (IsInitialVisit)
                            {
                                DefaultMaterials = DatabaseHandler.GetSettingsObject<ObservableCollection<Material3d>>(settings, ApplicationSettingsKey.Calculation_DefaultMaterialsLib, []);
                                DefaultPrinters = DatabaseHandler.GetSettingsObject<ObservableCollection<Printer3d>>(settings, ApplicationSettingsKey.Calculation_DefaultPrintersLib, []);
                                DefaultWorksteps = DatabaseHandler.GetSettingsObject<ObservableCollection<Workstep>>(settings, ApplicationSettingsKey.Calculation_DefaultWorkstepsLib, []);
                            }
                            // Calculation
                            ApplyCustomer = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ApplyCustomer);
                            SelectedInfoTab = DatabaseHandler.GetSettingsObject<int>(settings, ApplicationSettingsKey.Calculation_SelectedInfoTab, 0);
                            ShowGcodeInfos = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ShowGcodeInfos);
                            ShowGcodeGrid = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ShowGcodeGrid);
                            Margin = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Margin, 50);
                            FailRate = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_FailRate, 5);
                            ListViewItemTemplate = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ListViewItemTemplate);

                            ApplyEnergyCosts = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ApplyEnergyCosts);
                            EnergyCosts = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_EnergyCosts, 0.3);
                            PowerLevel = DatabaseHandler.GetSettingsObject<int>(settings, ApplicationSettingsKey.Calculation_PowerLevel, 75);
                            HandlingFee = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_HandlingFee, 5);

                            ApplyTaxRate = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ApplyTaxRate);
                            TaxRate = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_TaxRate, 19);

                            ApplyEnhancedMarginSettings = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ApplyEnhancedMarginSettings);
                            ExcludeWorkstepsFromMarginCalculation = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ExcludeWorkstepsFromMarginCalculation);
                            ExcludeHandlingFeeFromMarginCalculation = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ExcludeHandlingFeeFromMarginCalculation, true);
                            ExcludePrinterCostsFromMarginCalculation = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ExcludePrinterCostsFromMarginCalculation);
                            ExcludeMaterialCostsFromMarginCalculation = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ExcludeMaterialCostsFromMarginCalculation);
                            ApplyHandlingFeePerFile = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ApplyHandlingFeePerFile, false);

                            ApplyProcedureSpecificAdditions = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ApplyProcedureSpecificAdditions);
                            Procedure = DatabaseHandler.GetSettingsObject<Material3dFamily>(settings, ApplicationSettingsKey.Calculation_LastProcedure);

                            ApplySLSRefreshing = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_SLS_ApplyRefreshing);

                            ApplyResinGlovesCosts = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_Resin_ApplyGlovesCosts);
                            GlovesPerPrintJob = DatabaseHandler.GetSettingsObject<int>(settings, ApplicationSettingsKey.Calculation_Resin_GlovesPerPrintJob, 2);
                            GlovesInPackage = DatabaseHandler.GetSettingsObject<int>(settings, ApplicationSettingsKey.Calculation_Resin_GlovesInPackage, 50);
                            GlovesPackagePrice = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Resin_GlovesPackagePrice, 20);

                            ApplyResinFilterCosts = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_Resin_ApplyFilterCosts);
                            FiltersPerPrintJob = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Resin_FiltersPerPrintJob, 1);
                            FiltersInPackage = DatabaseHandler.GetSettingsObject<int>(settings, ApplicationSettingsKey.Calculation_Resin_FiltersInPackage, 100);
                            FiltersPackagePrice = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Resin_FiltersPackagePrice, 10);

                            ApplyResinWashingCosts = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_Resin_ApplyWashingCosts);
                            IsopropanolContainerContent = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Resin_IsopropanolContainerContent, 5);
                            IsopropanolContainerPrice = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Resin_IsopropanolContainerPrice, 50);
                            IsopropanolPerPrintJob = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Resin_IsopropanolPerPrintJob, 0.25);

                            ApplyResinCuringCosts = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_Resin_ApplyCuringCosts);
                            CuringCostsPerHour = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Resin_CuringCostsPerHour, 5);
                            CuringDurationInMintues = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Resin_CuringDurationInMinutes, 10);

                            ApplyResinTankWearCosts = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_Resin_ApplyResinTankWearCosts);
                            ResinTankReplacementCosts = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Resin_ResinTankReplacementCosts, 50);
                            ResinTankWearFactorPerPrintJob = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Resin_ResinTankWearFactorPerPrintJob, 1);

                            ApplyNozzleWearCosts = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_Filament_ApplyNozzleWearCosts);
                            NozzleReplacementCosts = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Filament_NozzleReplacementCosts, 20);
                            NozzleWearFactorPerPrintJob = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Filament_NozzleWearFactorPerPrintJob, 1);

                            ApplyPrintSheetWearCosts = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_Filament_ApplyPrintSheetWearCosts);
                            PrintSheetReplacementCosts = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Filament_PrintSheetReplacementCosts, 40);
                            PrintSheetWearFactorPerPrintJob = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Filament_PrintSheetWearFactorPerPrintJob, 1);

                            ApplyMultiMaterialCosts = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_Filament_ApplyMultiMaterialCosts, false);
                            MultiMaterialChangeCosts = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Filament_MultiMaterialChangeCosts, 1);
                            MultiMaterialChangesPerPrint = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Filament_MultiMaterialChangesPerPrint, 0);
                            MultiMaterialAllSelectetMaterialsAreUsed = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_Filament_MultiMaterialAllSelectetMaterialsAreUsed, true);

                            ApplyFilamentDryingCosts = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_Filament_ApplyFilamentDryingCosts, false);
                            FilamentDryerReplacementCosts = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Filament_FilamentDryerReplacementCosts, 0);
                            FilamentDryerWearFactorPerPrintJob = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Filament_FilamentDryerWearFactorPerPrintJob, 1);
                            FilamentDryerEnergyCosts = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Filament_FilamentDryerEnergyCosts, 0);
                            FilamentDryerDuration = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Filament_FilamentDryerDuration, 1);
                            FilamentDryerEnergyConsumption = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Calculation_Filament_FilamentDryerEnergyConsumption, 0);

                            ApplyCustomAdditions = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ApplyCustomAdditions, false);
                            //CustomAdditions = DatabaseHandler.GetSettingsObject<ObservableCollection<CustomAddition>>(settings, ApplicationSettingsKey.Calculation_CustomAdditions, new());
                            CustomAdditions.CollectionChanged += CustomAdditions_CollectionChanged;

                            // OctoPrint
                            ShowOctoPrintFunctions = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_ShowFunctions, true);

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
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        //new public ICommand LoadPrintersCommand => new RelayCommand(async (p) => await LoadPrintersView());
        [RelayCommand]
        async Task LoadPrintersView()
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
                        Printers = new ObservableCollection<Printer3d>(printers) ?? [];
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
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        //new public ICommand LoadMaterialsCommand => new RelayCommand(async (p) => await LoadMaterialsView());
        [RelayCommand]
        async Task LoadMaterialsView()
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
                        Materials = new ObservableCollection<Material3d>(materials) ?? [];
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
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        //new public ICommand LoadCustomersCommand => new RelayCommand(async (p) => await LoadCustomersView());
        [RelayCommand]
        async Task LoadCustomersView()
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
                        Customers = new ObservableCollection<Customer3d>(customers) ?? [];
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
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        //public new ICommand LoadCustomAdditionsCommand => new RelayCommand(async (p) => await LoadCustomAdditionsAction());
        [RelayCommand]
        async Task LoadCustomAdditionsView()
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
                        CustomAdditions = new ObservableCollection<CustomAddition>(customAdditions) ?? [];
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
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        //new public ICommand LoadWorkstepsCommand => new RelayCommand(async (p) => await LoadWorkstepsAction());
        [RelayCommand]
        async Task LoadWorkstepsView()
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
                        Worksteps = new ObservableCollection<Workstep>(worksteps) ?? [];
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
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        //public new ICommand LoadCalculationsCommand => new RelayCommand(async (p) => await LoadCalculationsAction());
        [RelayCommand]
        async Task LoadCalculationsView()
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
                        Calculations = new ObservableCollection<Calculation3d>(calculations) ?? [];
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
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        //public new ICommand LoadCalculationProfilesCommand => new RelayCommand(async (p) => await LoadCalculationProfilesAction());
        [RelayCommand]
        async Task LoadCalculationProfilesView()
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
                        CalculationProfiles = new ObservableCollection<Calculation3dProfile>(profiles) ?? [];
                        CalculationProfile ??= CalculationProfiles?.FirstOrDefault();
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
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        //public ICommand SaveAsCalculationProfileCommand => new RelayCommand(async (p) => await SaveAsCalculationProfileAction(p));
        [RelayCommand]
        async Task SaveAsCalculationProfile(object parameter)
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                Calculation3dProfile? newProfile = null;
                if (parameter is Calculation3dProfile profile)
                {
                    MessageDialogResult overwrite = await DialogCoordinator.ShowMessageAsync(this,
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
                        newProfile.TaxRate = TaxRate;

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
                    string name = await DialogCoordinator.ShowInputAsync(this,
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
                            nameof(SaveAsCalculationProfile),
                            string.Format(Strings.EventEnteredValueWasInvalidFormated), name));
                        EventManager.Instance.LogError(new Exception(string.Format(
                            Strings.EventExceptionOccurredFormated,
                            nameof(SaveAsCalculationProfile),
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
                        TaxRate = TaxRate,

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
                    if (SelectedCustomer is not null)
                    {
                        newProfile.Customers = [SelectedCustomer];
                    }
                }
                await DatabaseHandler.Instance.SetCalculationProfileWithChildrenAsync(newProfile);
                await LoadCalculationProfilesView();
                await DispatchManager.UpdateUIThreadSaveAsync(() => CalculationProfile = CalculationProfiles?.FirstOrDefault(profile => profile?.Id == newProfile?.Id) ?? new());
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

        //public ICommand DeleteCalculationProfileCommand => new RelayCommand(async (p) => await DeleteCalculationProfileAction(p));
        [RelayCommand]
        async Task DeleteCalculationProfile(object parameter)
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (parameter is Calculation3dProfile profile)
                {
                    MessageDialogResult delete = await DialogCoordinator.ShowMessageAsync(this,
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
                await LoadCalculationProfilesView();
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

        //public ICommand LoadFromCalculationProfileCommand => new RelayCommand(async (p) => await LoadFromCalculationProfileAction(p), p => LoadFromCalculationProfileCommand_CanExecute());
        bool LoadFromCalculationProfileCommand_CanExecute() => CalculationProfiles?.Count > 0;
        //[RelayCommand(CanExecute = nameof(LoadFromCalculationProfileCommand_CanExecute))]
        [RelayCommand]
        async Task LoadFromCalculationProfile(object parameter)
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (parameter is Calculation3dProfile profile)
                {
                    MessageDialogResult result = await DialogCoordinator.ShowMessageAsync(this,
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
                            TaxRate = profile.TaxRate;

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
                _ = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        //public ICommand EditCalculationProfileCommand => new RelayCommand(async (p) => await EditCalculationProfileAction(p), p => EditCalculationProfileCommand_CanExecute());
        bool EditCalculationProfileCommand_CanExecute() => CalculationProfiles?.Count > 0;
        //[RelayCommand(CanExecute = nameof(EditCalculationProfileCommand_CanExecute))]
        [RelayCommand]
        async Task EditCalculationProfile(object parameter)
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (parameter is Calculation3dProfile profile)
                {
                    string name = await DialogCoordinator.ShowInputAsync(this,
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
                        await LoadCalculationProfilesView();
                    }
                }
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

        #region Calculation
        //public ICommand SendGCodeFilesCommand => new RelayCommand((p) => SendGCodeFilesAction(p));
        [RelayCommand]
        void SendGCodeFiles(object parameter)
        {
            try
            {
                List<Gcode> failedGcodes = [];
                string? printServer = parameter as string;
                if (string.IsNullOrEmpty(printServer)) return;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand CalculateCommand => new RelayCommand(async (p) => await CalculateAction());
        [RelayCommand]
        async Task Calculate()
        {
            try
            {
                Calculation3d? calculation = Calculations?.FirstOrDefault(calc => calc.Id == Calculation?.Id);
                if (calculation is null || NewCalculationWhenCalculate)
                {
                    calculation = new()
                    {
                        Id = Guid.NewGuid(),
                    };
                }

                ObservableCollection<Printer3d> printers = SelectedPrintersView is not null ?
                                [.. SelectedPrintersView.OfType<PrinterViewInfo>().ToList().Select(p => p.Printer).ToList()] :
                                [];
                ObservableCollection<Material3d> materials = SelectedMaterialsView is not null ?
                                [.. SelectedMaterialsView.OfType<MaterialViewInfo>().ToList().Select(p => p.Material).ToList()] :
                                [];

                calculation.Name = Name;
                calculation.Customer = SelectedCustomer;
                calculation.FailRate = FailRate;
                calculation.PowerLevel = PowerLevel;
                calculation.EnergyCostsPerkWh = Convert.ToDouble(EnergyCosts);
                calculation.ApplyEnergyCost = ApplyEnergyCosts;
                calculation.Printers = printers?.ToList() ?? [];
                calculation.Materials = materials?.ToList() ?? [];
                calculation.WorkSteps = SelectedWorkstepsView is not null ?
                                [.. SelectedWorkstepsView.OfType<WorkstepViewInfo>().ToList().Select(p => p.Workstep).ToList()] :
                                [];

                calculation.WorkStepDurations = calculation.WorkSteps?.Count > 0 ?
                    [.. calculation?.WorkSteps
                        ?.Where(ws => ws?.CalculationType == CalculationType.PerHour)
                        ?.Select(ws => new WorkstepDuration() { Duration = ws.Duration, WorkstepId = ws.Id })] :
                        [];

                calculation.CustomAdditions = SelectedCustomAdditions is not null && ApplyCustomAdditions ?
                                [.. SelectedCustomAdditions.OfType<CustomAddition>().ToList()] :
                                [];
                calculation.Rates =
                [
                    new() { Attribute = "TaxRate", Type = CalculationAttributeType.Tax, Value = TaxRate, IsPercentageValue = true, SkipForCalculation = !ApplyTaxRate },
                    new() { Attribute = "Margin", Type = CalculationAttributeType.Margin, Value = Margin, IsPercentageValue = true },
                    new()
                    {
                        Attribute = "HandlingFee",
                        Type = CalculationAttributeType.FixCost,
                        Value = HandlingFee,
                        SkipForMargin = ExcludeHandlingFeeFromMarginCalculation,
                        ApplyPerFile = ApplyHandlingFeePerFile,
                    },
                ];
                calculation.Files = Files?.ToList() ?? [];

                calculation.ProcedureAttributes = [];
                calculation.ApplyProcedureSpecificAdditions = ApplyProcedureSpecificAdditions;
                if (calculation.ApplyProcedureSpecificAdditions)
                {
                    calculation.Procedure = Procedure;
                    List<CalculationProcedureParameter> parameters = [];
                    List<CalculationProcedureParameterAddition> additionalInfo = [];
                    //case Material3dFamily.Filament:
                    if (ApplyNozzleWearCosts)
                    {
                        if (NozzleWearFactorPerPrintJob > 0 && NozzleReplacementCosts > 0)
                        {
                            // Needed if the calculation is reloaded later
                            additionalInfo = [
                                new("replacementcosts", NozzleReplacementCosts),
                                new("wearfactor", NozzleWearFactorPerPrintJob)
                            ];

                            parameters =
                            [
                                new()
                                {
                                    Type = ProcedureParameter.NozzleWearCosts,
                                    Value = NozzleWearCostsPerPrintJob,
                                    Additions = additionalInfo,
                                }
                            ];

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
                            additionalInfo =
                            [
                                new("replacementcosts", PrintSheetReplacementCosts),
                                new("wearfactor", PrintSheetWearFactorPerPrintJob),
                            ];

                            parameters =
                            [
                                new()
                                {
                                    Type = ProcedureParameter.PrintSheetWearCosts,
                                    Value = PrintSheetWearCostsPerPrintJob,
                                    Additions = additionalInfo,
                                }
                            ];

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
                    if (ApplyFilamentDryingCosts)
                    {
                        if (FilamentDryerWearFactorPerPrintJob > 0 && FilamentDryerReplacementCosts > 0)
                        {
                            // Needed if the calculation is reloaded later
                            // Wear factor
                            additionalInfo =
                            [
                                new("replacementcosts", FilamentDryerReplacementCosts),
                                new("wearfactor", FilamentDryerWearFactorPerPrintJob),
                            ];

                            parameters =
                            [
                                new()
                                {
                                    Type = ProcedureParameter.PlainCosts,
                                    Value = FilamentDryerWearCostsPerPrintJob,
                                    Additions = additionalInfo,
                                }
                            ];

                            calculation.ProcedureAttributes.Add(
                                new CalculationProcedureAttribute()
                                {
                                    Attribute = ProcedureAttribute.Custom,
                                    Family = Material3dFamily.Filament,
                                    Parameters = parameters,
                                    Level = CalculationLevel.Printer,
                                    PerFile = false,
                                    PerPiece = false,
                                });

                            additionalInfo =
                            [
                                new("powerconsumption", FilamentDryerEnergyConsumption),
                                new("energyprice", FilamentDryerEnergyCosts),
                                new("duration", FilamentDryerDuration),
                            ];

                            parameters =
                            [
                                new()
                                {
                                    Type = ProcedureParameter.PlainCosts,
                                    Value = FilamentDryerEnergyCostsPerPrintJob ,
                                    Additions = additionalInfo,
                                }
                            ];

                            calculation.ProcedureAttributes.Add(
                                new CalculationProcedureAttribute()
                                {
                                    Attribute = ProcedureAttribute.Custom,
                                    Family = Material3dFamily.Filament,
                                    Parameters = parameters,
                                    Level = CalculationLevel.Printer,
                                    PerFile = false,
                                    PerPiece = false,
                                });
                        }
                    }
                    if (ApplyMultiMaterialCosts)
                    {
                        if (MultiMaterialChangesPerPrint > 0 && MultiMaterialChangeCosts > 0)
                        {
                            // Needed if the calculation is reloaded later
                            additionalInfo =
                            [
                                new("materialchanges", MultiMaterialChangesPerPrint),
                                new("materialchangecosts", MultiMaterialChangeCosts),
                            ];

                            //List<CalculationProcedureParameter> paramters = new List<CalculationProcedureParameter>();
                            parameters =
                            [
                                new()
                                {
                                    Type = ProcedureParameter.MultiMaterialChangeCosts,
                                    Value = MultiMaterialChangeCosts * MultiMaterialChangesPerPrint,
                                    Additions = additionalInfo,
                                }
                            ];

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

                        parameters =
                        [
                            new()
                            {
                                Type = ProcedureParameter.MultiMaterialCalculation,
                                Value = MultiMaterialAllSelectetMaterialsAreUsed ? 1 : 0,
                                Additions = [],
                            }
                        ];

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
                            additionalInfo =
                            [
                                new("amount", GlovesInPackage),
                                new("price", GlovesPackagePrice),
                                new("perjob", GlovesPerPrintJob),
                            ];

                            parameters =
                            [
                                new()
                                {
                                    Type = ProcedureParameter.GloveCosts,
                                    Value = GlovesPerPrintJob * CostPerGlove,
                                    Additions = additionalInfo,
                                }
                            ];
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
                            additionalInfo =
                            [
                                new("amount", IsopropanolContainerContent),
                                new("price", IsopropanolContainerPrice),
                                new("perjob", IsopropanolPerPrintJob),
                            ];

                            parameters =
                            [
                                new()
                                {
                                    Type = ProcedureParameter.WashingCosts,
                                    Value = CostPerLiterIsopropanol * IsopropanolPerPrintJob,
                                    Additions = additionalInfo,
                                }
                            ];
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
                            additionalInfo =
                            [
                                new("amount", FiltersInPackage),
                                new("price", FiltersPackagePrice),
                                new("perjob", FiltersPerPrintJob),
                            ];

                            parameters =
                            [
                                new()
                                {
                                    Type = ProcedureParameter.FilterCosts,
                                    Value = CostPerFilter * FiltersPerPrintJob,
                                    Additions = additionalInfo,
                                }
                            ];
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
                            additionalInfo = [
                                new("replacementcosts", ResinTankReplacementCosts),
                                new("wearfactor", ResinTankWearFactorPerPrintJob)
                            ];
                            parameters =
                            [
                                new()
                                {
                                    Type = ProcedureParameter.ResinTankWearCosts,
                                    Value = ResinTankWearCostsPerPrintJob,
                                    Additions = additionalInfo,
                                }
                            ];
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
                            additionalInfo = [];

                            parameters =
                            [
                                new CalculationProcedureParameter()
                                {
                                    Type = ProcedureParameter.MinPowderNeeded,
                                    Value = PowderInBuildArea,
                                    Additions = additionalInfo,
                                }
                            ];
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
                        SharedCalculatorInstance.SharedCalculations = Calculations ?? [];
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

        //public ICommand NewCalculationCommand => new RelayCommand((p) => NewCalculationAction());
        [RelayCommand]
        void NewCalculation()
        {
            try
            {
                DispatchManager.UpdateUIThreadSave(() =>
                {
                    Calculation = null;
                    ClearForm();
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand SelectedCalculationChangedCommand => new RelayCommand(async (p) => await SelectedCalculationChangedAction(p));
        [RelayCommand]
        async Task SelectedCalculationChanged(object? p)
        {
            try
            {
                if (p is Calculation3d calc)
                {

                }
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

        //public ICommand ShowCalculationCommand => new RelayCommand(async (p) => await ShowCalculationResult(p as Calculation3d));
        [RelayCommand]
        async Task ShowCalculationResult(Calculation3d? calc)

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

                    await DialogCoordinator?.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsShowingCalculationResult = false);

                }, instance =>
                {
                    DialogCoordinator?.HideMetroDialogAsync(this, _dialog);
                    DispatchManager.UpdateUIThreadSave(() => IsShowingCalculationResult = false);
                }
                , calc
                , DialogCoordinator
                );

                _dialog.Content = new CalculationResultDialogView()
                {
                    DataContext = calcResultViewModel
                };
                calcResultViewModel.chart = (_dialog.Content as CalculationResultDialogView)?.costbreakdownChart;
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #endregion

        #region File Commands
        //public ICommand SaveCalculationCommand => new RelayCommand(async (p) => await SaveCalculationAction());
        [RelayCommand]
        async Task SaveCalculation()
        {
            try
            {
                if (Calculation is not null)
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
                                MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
                                    string.Format(Strings.DialogExportToFileSucceededForamtedContent, saveFileDialog.FileName),
                                    MessageDialogStyle.AffirmativeAndNegative, new MetroDialogSettings()
                                    {
                                        AffirmativeButtonText = Strings.OpenFolder,
                                        NegativeButtonText = Strings.Close
                                    });
                                if (res == MessageDialogResult.Affirmative)
                                {
                                    string? folder = Path.GetDirectoryName(saveFileDialog.FileName);
                                    FileManager.OpenFileOrParentFolder(folder, openFolder: true);
                                }
                            }
                        }
                        catch (Exception exc)
                        {
                            _ = await DialogCoordinator.ShowMessageAsync(this,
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
                    _ = await DialogCoordinator.ShowMessageAsync(this,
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

        //public ICommand LoadCalculationCommand => new RelayCommand(async (p) => await LoadCalculationAction());
        [RelayCommand]
        async Task LoadCalculation()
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
                        _ = await DialogCoordinator.ShowMessageAsync(this,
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

        //public ICommand SelectedGcodeChangedCommand => new RelayCommand((p) => SelectedGcodeChangedAction(p));
        [RelayCommand]
        void SelectedGcodeChanged(object p)
        {
            try
            {
                Gcode? gcode = Gcode;
                // Update 2D/3D viewers
                WeakReferenceMessenger.Default.Send(new GcodesChangedMessage() { Gcode = gcode, Action = MessagingAction.SetSelected });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand AddCustomAdditionCommand => new RelayCommand(async (p) => await AddCustomAdditionAction());
        [RelayCommand]
        async Task AddCustomAddition()
        {
            try
            {
                CustomDialog _dialog = new()
                {
                    Title = Strings.NewCustomAddition
                };
                NewCustomAdditionDialogViewModel newViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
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
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    DialogCoordinator
                );
                _dialog.Content = new NewCustomAdditionDialogView()
                {
                    DataContext = newViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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
        }

        //public ICommand SliceSelectedStlFilesCommand => new RelayCommand(async (p) => await SliceSelectedStlFilesAction());
        [RelayCommand]
        async Task SliceSelectedStlFiles()
        {
            try
            {
                ObservableCollection<Stl> _files = [.. SelectedStlFiles.Cast<Stl>().ToList()];
                CustomDialog _dialog = new() { Title = Strings.PrepareSlicing };
                _dialog.Style = Application.Current.FindResource("FullWidthDialogStyle") as Style;

                SliceStlDialogViewModel newSlicerDialogViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    if (instance.SlicerName.ExecutionType == SlicerExecutionType.CLI)
                    {
                        ObservableCollection<string> files = instance.FilesForImport;
                        if (files.Count > 0)
                        {
                            MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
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
                        MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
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
                    DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                DialogCoordinator,
                _files
                );

                _dialog.Content = new SliceStlFilesDialog()
                {
                    DataContext = newSlicerDialogViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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
        }

        //public ICommand SliceSelectedStlFilesChildWindowCommand => new RelayCommand(async (p) => await SliceSelectedStlFilesChildWindowAction());
        [RelayCommand]
        async Task SliceSelectedStlFilesChildWindow()
        {
            try
            {
                ObservableCollection<Stl> _files = [.. SelectedStlFiles.Cast<Stl>().ToList()];

                ChildWindow _childWindow = new()
                {
                    Title = Strings.PrepareSlicing,
                    AllowMove = true,
                    ShowTitleBarCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                SliceStlDialogViewModel newSlicerDialogViewModel = new(async instance =>
                {
                    _childWindow.Close();
                    if (instance.SlicerName.ExecutionType == SlicerExecutionType.CLI)
                    {
                        ObservableCollection<string> files = instance.FilesForImport;
                        if (files?.Count > 0)
                        {
                            MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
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
                        MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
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
                    _childWindow.Close();
                },
                    DialogCoordinator,
                    _files
                );

                _childWindow.Content = new SliceStlFilesDialog()
                {
                    DataContext = newSlicerDialogViewModel,
                    Width = Application.Current.MainWindow.ActualWidth * 0.8,
                    Height = Application.Current.MainWindow.ActualHeight * 0.8,
                };
                await ChildWindowManager.ShowChildWindowAsync((MetroWindow)Application.Current.MainWindow, _childWindow);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        //public ICommand OpenStlFileLocationCommand => new RelayCommand(async (p) => await OpenStlFileLocationAction());
        [RelayCommand]
        async Task OpenStlFileLocation()
        {
            try
            {
                if (SelectedStlFiles?.Count == 0)
                {
                    return;
                }
                else if (SelectedStlFiles?.Count == 1)
                {
                    string? path = Path.GetDirectoryName(StlFile?.StlFilePath);
                    FileManager.OpenFileOrParentFolder(path);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventOpenFolderFormated, path));
                }
                else
                {
                    MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOpenMultipleFileLocationsHeadline,
                        Strings.DialogOpenMultipleFileLocationsContent
                        );
                    if (res == MessageDialogResult.Affirmative && SelectedStlFiles is not null)
                    {
                        foreach (Stl file in SelectedStlFiles)
                        {
                            string? path = Path.GetDirectoryName(file.StlFilePath);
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

        //public ICommand DeleteSelectedStlFilesCommand => new RelayCommand(async (p) => await DeleteSelectedStlFilesAction());
        [RelayCommand]
        async Task DeleteSelectedStlFiles()
        {
            try
            {
                MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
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

        //public ICommand OpenGCodeFileLocationCommand => new RelayCommand(async (p) => await OpenGCodeFileLocationAction());
        [RelayCommand]
        async Task OpenGCodeFileLocation()
        {
            try
            {
                if (SelectedGcodeFiles?.Count == 0)
                {
                    return;
                }
                else if (SelectedGcodeFiles?.Count == 1)
                {
                    string? path = Path.GetDirectoryName(Gcode?.FilePath);
                    FileManager.OpenFileOrParentFolder(path);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventOpenFolderFormated, path));
                }
                else
                {
                    MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOpenMultipleFileLocationsHeadline,
                        Strings.DialogOpenMultipleFileLocationsContent
                        );
                    if (res == MessageDialogResult.Affirmative && SelectedGcodeFiles is not null)
                    {
                        foreach (Gcode file in SelectedGcodeFiles)
                        {
                            string? path = Path.GetDirectoryName(file.FilePath);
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

        //public ICommand OpenGCodeViewerCommand => new RelayCommand(async (p) => await OpenGCodeViewerAction());
        [RelayCommand]
        async Task OpenGCodeViewer()
        {
            try
            {
                ChildWindow _childWindow = new()
                {
                    Title = Strings.GCodeInfo,
                    AllowMove = true,
                    ShowTitleBarCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (System.Windows.Media.Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                GcodeEditorDialogViewModel newGcodeViewDialogViewModel = new(instance =>
                {
                    _childWindow.Close();

                }, instance =>
                {
                    _childWindow.Close();
                },
                    DialogCoordinator,
                    Gcode
                );

                _childWindow.Content = new GcodeEditorDialogView()
                {
                    DataContext = newGcodeViewDialogViewModel
                };
                await ChildWindowManager.ShowChildWindowAsync((MetroWindow)Application.Current.MainWindow, _childWindow);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand OpenGCodeViewerNewWindowCommand => new RelayCommand((p) => OpenGCodeViewerNewWindowAction());
        [RelayCommand]
        void OpenGCodeViewerNewWindow()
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

        //public ICommand DeleteSelectedGCodeFilesCommand => new RelayCommand(async (p) => await DeleteSelectedGCodeFilesAction(), p => DeleteSelectedGCodeFilesCommand_CanExecute());
        bool DeleteSelectedGCodeFilesCommand_CanExecute() => SelectedGcodeFiles?.Count > 0;

        [RelayCommand(CanExecute = nameof(DeleteSelectedGCodeFilesCommand_CanExecute))]
        async Task DeleteSelectedGCodeFiles()
        {
            try
            {
                MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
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

        //public ICommand DeleteSelectedFilesCommand => new RelayCommand(async (p) => await DeleteSelectedFilesAction(), p => DeleteSelectedFilesCommand_CanExecute());
        bool DeleteSelectedFilesCommand_CanExecute() => SelectedFiles?.Count > 0;
        [RelayCommand(CanExecute = nameof(DeleteSelectedFilesCommand_CanExecute))]
        async Task DeleteSelectedFiles()
        {
            try
            {
                MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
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

        //public ICommand DeleteSelectedFileCommand => new RelayCommand(async (p) => await DeleteSelectedFileAction(p));
        [RelayCommand]
        async Task DeleteSelectedFile(object parameter)
        {
            try
            {
                if (parameter is File3d file)
                {
                    MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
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

        //public ICommand EditSelectedFileCommand => new RelayCommand(async (p) => await EditSelectedFileAction(p));
        [RelayCommand]
        async Task EditSelectedFile(object parameter)
        {
            try
            {
                if (parameter is File3d file)
                {
                    CustomDialog _dialog = new() { Title = Strings.ManualPrintJobInformation };
                    NewManualPrintJobInfoDialogViewModel newViewModel = new(async instance =>
                    {
                        await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                        // Either use the volume or the weight
                        double volume = -1;
                        ModelWeight? weight = null;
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
                        file.Weight = weight ?? new();
                        file.Quantity = instance.Quantity;
                        // Save changes back to the database
                        await DatabaseHandler.Instance.SetFileWithChildrenAsync(file);
                        if (Calculation is not null)
                            await DatabaseHandler.Instance.SetCalculationWithChildrenAsync(Calculation);
                    }, instance =>
                    {
                        _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    }
                    , DialogCoordinator
                    , file
                    );
                    _dialog.Content = new NewManualPrintJobInfoDialog()
                    {
                        DataContext = newViewModel
                    };
                    await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand ExportCalculationsCommand => new RelayCommand(async (p) => await ExportCalculationsAction());
        [RelayCommand]
        async Task ExportCalculations()
        {
            try
            {
                ObservableCollection<Calculation3d> calculations = SelectedCalculationsView is not null ?
                    [.. SelectedCalculationsView.OfType<CalculationViewInfo>().ToList().Select(i => i.Calculation).ToList()] :
                    [];
                if (calculations.Count == 0) return;

                //If write to template is set
                //if (SettingsManager.Current.ExporterExcel_WriteToTemplate)
                if (DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.ExporterExcel_WriteToTemplate, false))
                {
                    CustomDialog _dialog = new() { Title = Strings.Export };
                    ExportCalculationDialogViewModel exportCalculationsViewModel = new(async instance =>
                    {
                        await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                        bool result = false;
                        foreach (ExporterTemplate template in instance.Templates)
                        {
                            ExcelHandler.WriteCalculationsToExporterTemplate(calculations, instance.ExportPath, template, CultureInfo.CurrentCulture, instance.ExportAsPdf);
                            if (!result)
                                break;
                        }
                        if (result)
                        {
                            MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
                                    string.Format(Strings.DialogExportToFileSucceededForamtedContent, instance.ExportPath),
                                    MessageDialogStyle.AffirmativeAndNegative, new MetroDialogSettings()
                                    {
                                        AffirmativeButtonText = Strings.OpenFolder,
                                        NegativeButtonText = Strings.Close
                                    });
                            if (res == MessageDialogResult.Affirmative)
                            {
                                string? folder = Path.GetDirectoryName(instance.ExportPath);
                                FileManager.OpenFileOrParentFolder(folder, openFolder: true);
                            }
                        }
                    }, instance =>
                    {
                        DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    }
                    , Calculations
                    , ExporterTarget.List
                    , DialogCoordinator
                    );

                    _dialog.Content = new ExportCalculationsDialogView()
                    {
                        DataContext = exportCalculationsViewModel
                    };
                    await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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
                                MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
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
                                    string? folder = Path.GetDirectoryName(filePath);
                                    FileManager.OpenFileOrParentFolder(folder, openFolder: true);
                                }
                            }
                        }
                        catch (Exception exc)
                        {
                            _ = await DialogCoordinator.ShowMessageAsync(this,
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

        //public ICommand ExportCalculationCommand => new RelayCommand(async (p) => await ExportCalculationAction(p));
        [RelayCommand]
        async Task ExportCalculation(object calc)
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
                        await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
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
                            MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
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
                        _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    }
                    , Calculations
                    , ExporterTarget.Single
                    , DialogCoordinator
                    );

                    _dialog.Content = new ExportCalculationsDialogView()
                    {
                        DataContext = exportCalculationsViewModel
                    };
                    await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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
                            ObservableCollection<Calculation3d> calculations = [currentCalculation];
                            bool result = ExcelHandler.ExportCaclulations(calculations, filePath, CultureInfo.CurrentCulture, false);
                            if (result)
                            {
                                MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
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
                                    string? folder = Path.GetDirectoryName(filePath);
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

        //public ICommand SaveCalculationFromTemplateCommand => new RelayCommand(async (p) => await SaveCalculationFromTemplateAction(p));
        [RelayCommand]
        async Task SaveCalculationFromTemplate(object calc)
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
                            MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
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
                                string? folder = Path.GetDirectoryName(filePath);
                                FileManager.OpenFileOrParentFolder(folder, openFolder: true);
                            }
                        }
                    }
                    catch (Exception exc)
                    {
                        _ = await DialogCoordinator.ShowMessageAsync(this,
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

        //public ICommand LoadCalculationIntoCalculatorFromTemplateCommand => new RelayCommand((p) => LoadCalculationIntoCalculatorFromTemplateAction(p));
        [RelayCommand]
        void LoadCalculationIntoCalculatorFromTemplate(object calc)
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

        //public ICommand ExportCalculationToExcelCommand => new RelayCommand(async (p) => await ExportCalculationToExcelAction());
        [RelayCommand]
        async Task ExportCalculationToExcel()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.Export };
                ExportCalculationDialogViewModel exportCalculationsViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    foreach (ExporterTemplate template in instance.SelectedTemplates)
                    {
                        _ = ExcelHandler.WriteCalculationToExporterTemplate(SelectedCalculationView.Calculation, instance.ExportPath, template, CultureInfo.CurrentCulture, instance.ExportAsPdf);
                    }
                }, instance =>
                {
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , Calculations
                , ExporterTarget.Single
                , DialogCoordinator
                );

                _dialog.Content = new ExportCalculationsDialogView()
                {
                    DataContext = exportCalculationsViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #endregion

        #region Gcode
        //public ICommand SendGCodeFileCommand => new RelayCommand(async (p) => await SendGCodeFileAction(p));
        [RelayCommand]
        async Task SendGCodeFile(object parameter)
        {
            try
            {
                if (Gcode == null)
                {
                    _ = await DialogCoordinator.ShowMessageAsync(this,
                                    Strings.DialogNoFileSelectedHeadline,
                                    Strings.DialogNoFileSelectedContent,
                                    MessageDialogStyle.Affirmative);
                    return;
                }

                if (Gcode.IsOctoPrintGcodeAnalysis)
                {
                    _ = await DialogCoordinator.ShowMessageAsync(this,
                                    Strings.DialogGcodeCannotBeSentHeadline,
                                    string.Format(Strings.DialogGcodeCannotBeSentFormatContent, Gcode.FileName)
                                    , MessageDialogStyle.Affirmative);
                    return;
                }

                string? printServer = parameter as string;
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

        //public ICommand DeleteSelectedGcodeFileCommand => new RelayCommand((p) => DeleteSelectedGcodeFileAction(p));
        [RelayCommand]
        void DeleteSelectedGcodeFile(object p)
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

        //public ICommand AddPrintInformationManuallyCommand => new RelayCommand(async (p) => await AddPrintInformationManuallyAction());
        [RelayCommand]
        async Task AddPrintInformationManually()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.ManualPrintJobInformation };
                NewManualPrintJobInfoDialogViewModel newViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    // Either use the volume or the weight
                    double volume = -1;
                    ModelWeight? weight = null;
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
                        Weight = weight ?? new(),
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
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , DialogCoordinator
                );

                _dialog.Content = new NewManualPrintJobInfoDialog()
                {
                    DataContext = newViewModel
                };

                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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
        }

        //public ICommand FileInfoDropDownCommand => new RelayCommand(async (p) => await FileInfoDropDownAction(p));
        [RelayCommand]
        async Task FileInfoDropDown(object parameter)
        {
            try
            {
                if (parameter is string target)
                {
                    if (target == Strings.BulkFileInput)
                    {
                        await AddBulkPrintInformation();
                    }
                    else if (target == Strings.ManualPrintJobInformation)
                    {
                        await AddPrintInformationManually();
                    }
                    else if (target == Strings.SelectFromList)
                    {
                        await SelectGcodeFromList();
                    }
                }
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
        }

        //public ICommand AddBulkPrintInformationCommand => new RelayCommand(async (p) => await AddBulkPrintInformationAction());
        [RelayCommand]
        async Task AddBulkPrintInformation()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.BulkFileInput };
                BulkFileInfoInputDialogViewModel newViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        if (instance?.Files is not null)
                        {
                            foreach (File3d? file in instance?.Files)
                            {
                                Files.Add(file);
                            }
                        }
                    });
                }, instance =>
                {
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , DialogCoordinator
                );
                _dialog.Content = new BulkFileInfoInputDialogView()
                {
                    DataContext = newViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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
        }

        //public ICommand SelectGcodeFromListCommand => new RelayCommand(async (p) => await SelectGcodeFromListAction());
        [RelayCommand]
        async Task SelectGcodeFromList()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.SelectFiles };
                SelectGcodesDialogViewModel newViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    foreach (Gcode file in instance.SelectedGcodeFiles)
                    {
                        try
                        {
                            File3d? existingFile = Files?.FirstOrDefault(f => f?.Id == file?.Id);
                            if (existingFile is not null)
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
                            File3d? existingFile = Files?.FirstOrDefault(f => f?.Id == file?.Id);
                            if (existingFile is not null)
                            {
                                existingFile.Quantity += 1;
                            }
                            else
                            {
                                do
                                {
                                    printTime = await DialogCoordinator.ShowInputAsync(this,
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
                                            Files?.Add(new File3d()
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
                                while (retry && printTime is not null);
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
                            File3d? existingFile = Files?.FirstOrDefault(f => f?.Id == file?.Id);
                            if (existingFile is not null)
                            {
                                existingFile.Quantity += 1;
                            }
                            else
                            {
                                // It's needed to copy the file here, otherwise it will be unlinked from the previous calculation
                                File3d? newFile = file.Clone() as File3d;
                                if (newFile is not null)
                                {
                                    newFile.Id = Guid.NewGuid();
                                    newFile.CalculationId = Guid.Empty;
                                    newFile.Quantity = 1;
                                    await DispatchManager.UpdateUIThreadSaveAsync(() => Files?.Add(newFile));
                                }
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
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    DialogCoordinator
                );
                _dialog.Content = new SelectGcodesDialogView()
                {
                    DataContext = newViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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
        }

        #endregion

        #region Template Commands

        #region Printer
        //public ICommand EditPrinterCommand => new RelayCommand(async (p) => await EditPrinterAction(p));
        [RelayCommand]
        async Task EditPrinter(object parameter)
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
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);

                    Printer3d printer = InstanceConverter.GetPrinterFromInstance(instance);
                    await DatabaseHandler.Instance.SetPrinterWithChildrenAsync(printer);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, SelectedPrinterView?.Printer?.Name, printer?.Name));

                    // Refresh
                    await Task.Run(async () => await LoadPrintersView());
                }, instance =>
                {
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                DialogCoordinator,
                selectedPrinter
                );

                _dialog.Content = new NewPrinterDialog()
                {
                    DataContext = newPrinterViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DeletePrinterCommand => new RelayCommand(async (p) => await DeletePrinterAction(p));
        [RelayCommand]
        async Task DeletePrinter(object parameter)
        {
            try
            {
                if (parameter is Printer3d printer)
                {
                    MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeletePrinterHeadline, Strings.DialogDeletePrinterContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        await DatabaseHandler.Instance.DeletePrinterAsync(printer);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, printer.Name));

                        // Refresh
                        await Task.Run(LoadPrintersView);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DuplicatePrinterCommand => new RelayCommand(async (p) => await DuplicatePrinterAction(p));
        [RelayCommand]
        async Task DuplicatePrinter(object parameter)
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
                    await Task.Run(LoadPrintersView);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand MaintainPrinterCommand => new RelayCommand(async (p) => await MaintainPrinterAction(p));
        [RelayCommand]
        async Task MaintainPrinter(object parameter)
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
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Maintenance3d maintenanceRecord = InstanceConverter.GetPrinterMaintenanceFromInstance(instance);
                    if (maintenanceRecord is not null)
                    {
                        selectedPrinter.Maintenances.Add(maintenanceRecord);
                        await DatabaseHandler.Instance.SetPrinterWithChildrenAsync(selectedPrinter);
                    }
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, maintenanceRecord?.Description));
                }, instance =>
                {
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                DialogCoordinator,
                selectedPrinter
                );

                _dialog.Content = new MaintainPrinterDialogView()
                {
                    DataContext = newViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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
        }
        #endregion

        #region Material
        //public ICommand DuplicateMaterialCommand => new RelayCommand(async (p) => await DuplicateMaterialAction(p));
        [RelayCommand]
        async Task DuplicateMaterial(object parameter)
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
                    await Task.Run(LoadMaterialsView);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand EditMaterialCommand => new RelayCommand(async (p) => await EditMaterialAction(p));
        [RelayCommand]
        async Task EditMaterial(object parameter)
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
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Material3d material = InstanceConverter.GetMaterialFromInstance(instance);

                    await DatabaseHandler.Instance.SetMaterialWithChildrenAsync(material);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, selectedMaterial?.Name, material?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadMaterialsView());
                }, instance =>
                {
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    DialogCoordinator,
                    selectedMaterial
                );

                _dialog.Content = new NewMaterialDialog()
                {
                    DataContext = newMaterialViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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
        }

        //public ICommand DeleteMaterialCommand => new RelayCommand(async (p) => await DeleteMaterialAction(p));
        [RelayCommand]
        async Task DeleteMaterial(object parameter)
        {
            try
            {
                if (parameter is Material3d material)
                {
                    MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteMaterialHeadline, Strings.DialogDeleteMaterialContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        await DatabaseHandler.Instance.DeleteMaterialAsync(material);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, material.Name));

                        // Refresh list
                        await Task.Run(LoadMaterialsView);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand ReorderMaterialCommand => new RelayCommand(async (p) => await ReorderMaterialAction(p));
        [RelayCommand]
        async Task ReorderMaterial(object parameter)
        {
            try
            {
                string? uri = parameter as string;
                await ConfirmExternalUriHelper.OpenExternalUriAsync(uri, this, DialogCoordinator);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #region Calculation
        //public ICommand DeleteCalculationFromTemplateCommand => new RelayCommand(async (p) => await DeleteCalculationFromTemplateAction(p));
        [RelayCommand]
        async Task DeleteCalculationFromTemplate(object p)
        {
            try
            {
                if (p is Calculation3d calc)
                {
                    MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteCalculationHeadline,
                        Strings.DialogDeleteCalculationContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        // Clear also the form if it is the selected calculation
                        if (calc.Equals(Calculation))
                        {
                            ClearForm();
                        }

                        await DatabaseHandler.Instance.DeleteCalculationAsync(calc);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, calc.Name));

                        // Refresh list
                        await Task.Run(LoadCalculationsView);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand SelectAllCalculationsCommand => new RelayCommand((p) => SelectAllCalculationsAction());
        [RelayCommand]
        void SelectAllCalculations()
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

        //public ICommand DeleteSelectedCalculationsCommand => new RelayCommand(async (p) => await DeleteSelectedCalculationsAction(), p => DeleteSelectedCalculationsCommand_CanExecute());
        bool DeleteSelectedCalculationsCommand_CanExecute() => SelectedCalculationsView is not null;
        [RelayCommand(CanExecute = nameof(DeleteSelectedCalculationsCommand_CanExecute))]
        async Task DeleteSelectedCalculations()
        {
            try
            {
                MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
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
                    await Task.Run(LoadCalculationsView);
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
        //public ICommand EditWorkstepCommand => new RelayCommand(async (p) => await EditWorkstepAction(p));
        [RelayCommand]
        async Task EditWorkstep(object workstep)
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
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Workstep workstep = InstanceConverter.GetWorkstepFromInstance(instance);

                    await DatabaseHandler.Instance.SetWorkstepWithChildrenAsync(workstep);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, selectedWorkstep?.Name, workstep?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadWorkstepsView());
                }, instance =>
                {
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                DialogCoordinator,
                selectedWorkstep
                );

                _dialog.Content = new NewWorkstepDialog()
                {
                    DataContext = newWorkstepViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DeleteWorkstepCommand => new RelayCommand(async (p) => await DeleteWorkstepAction(p));
        [RelayCommand]
        async Task DeleteWorkstep(object p)
        {
            if (p is Workstep workstep)
            {
                MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogDeleteWorkstepHeadline, Strings.DialogDeleteWorkstepContent,
                    MessageDialogStyle.AffirmativeAndNegative
                    );
                if (res == MessageDialogResult.Affirmative)
                {
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, workstep.Name));
                    await DatabaseHandler.Instance.DeleteWorkstepAsync(workstep);

                    // Refresh list
                    await Task.Run(LoadWorkstepsView);
                }
            }
        }

        //public ICommand DuplicateWorkstepCommand => new RelayCommand(async (p) => await DuplicateWorkstepAction(p));
        [RelayCommand]
        async Task DuplicateWorkstep(object p)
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
                    await Task.Run(LoadWorkstepsView);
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
