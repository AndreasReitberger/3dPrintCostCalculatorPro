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
    }
}
