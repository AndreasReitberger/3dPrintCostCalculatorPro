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
    public partial class DashboardCalculatorViewModel
    {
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
    }
}
