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
                if (p is Calculation3dEnhanced calc)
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
    }
}
