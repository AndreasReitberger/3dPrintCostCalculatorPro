using AndreasReitberger.API.OctoPrint;
using AndreasReitberger.API.OctoPrint.Models;
using AndreasReitberger.API.Repetier;
using AndreasReitberger.Parser.Gcode;
using AndreasReitberger.Parser.Gcode.Slicer;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Dragablz;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using MahApps.Metro.Controls;
using PrintCostCalculator3d.Controls;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Events;
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Models.Messaging;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Models.Syncfusion;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.ViewModels.Dialogs;
using PrintCostCalculator3d.Views;
using PrintCostCalculator3d.Views.Dashboard;
using PrintCostCalculator3d.Views.Dialogs;
using PrintCostCalculator3d.Utilities;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class DashboardHostViewModel
    {
        #region Template Commands

        #region Calculation
        //public ICommand ShowCalculationCommand => new RelayCommand((p) => ShowCalculationResult(p as Calculation3dEnhanced));
        [RelayCommand]
        void ShowCalculationResult(Calculation3dEnhanced calc)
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
                        await DatabaseHandler.Instance.DeleteCalculationAsync(calc);
                        await LoadCalculations();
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

        //public ICommand SelectAllCalculationsCommand => new RelayCommand((p) => SelectAllCalculations());
        [RelayCommand]
        void SelectAllCalculations()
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
                        ? []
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

        //public ICommand DeleteSelectedCalculationsCommand => new RelayCommand(async (p) => await DeleteSelectedCalculations());
        [RelayCommand]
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

                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, obj.Name));
                        _ = await DatabaseHandler.Instance.DeleteCalculationAsync(obj.Calculation);
                        //_ = Calculations.Remove(obj.Calculation);
                    }
                    await LoadCalculations();
                    OnPropertyChanged(nameof(Calculations));
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand ExportCalculationsCommand => new RelayCommand(async (p) => await ExportCalculations());
        [RelayCommand]
        async Task ExportCalculations()
        {
            try
            {
                ObservableCollection<Calculation3dEnhanced> calculations = SelectedCalculationsView is not null ?
                    new ObservableCollection<Calculation3dEnhanced>(SelectedCalculationsView?.OfType<CalculationViewInfo>().ToList().Select(i => i.Calculation).ToList()) :
                    [];
                if (calculations.Count == 0) return;

                //If write to template is set
                if (WriteToTemplate)
                {
                    CustomDialog _dialog = new() { Title = Strings.Export };
                    ExportCalculationDialogViewModel exportCalculationsViewModel = new(async instance =>
                    {
                        await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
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
                            MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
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
                        try
                        {
                            bool result = ExcelHandler.ExportCaclulations(calculations, filePath, CultureInfo.CurrentCulture, false);
                            if (result)
                            {
                                MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this, Strings.DialogExportToFileSucceededHeadline,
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
                if (calc is not Calculation3dEnhanced currentCalculation) return;
                if (WriteToTemplate)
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
                                string folder = instance.ExportPath;
                                FileManager.OpenFileOrParentFolder(folder, openFolder: true);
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
                else
                {
                    string fileName = currentCalculation.Name;
                    if (currentCalculation.Customer is not null)
                    {
                        fileName += $"_{currentCalculation.Customer?.FullName}";
                    }
                    string filePath = FileManager.SaveFile(filter: StaticStrings.FilterExcelFile, file: StringHelper.ReplaceInvalidChars(fileName));
                    if (!string.IsNullOrEmpty(filePath))
                    {
                        try
                        {
                            ObservableCollection<Calculation3dEnhanced> calculations =
                            [
                                currentCalculation
                            ];
                            bool result = ExcelHandler.ExportCaclulations(calculations, filePath, CultureInfo.CurrentCulture, false);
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
                                    string folder = Path.GetDirectoryName(filePath);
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

        //public ICommand ExportCalculationAsPdfCommand => new RelayCommand(async (p) => await ExportCalculationAsPdfAction(p));
        [RelayCommand]
        async Task ExportCalculationAsPdf(object paramter)
        {
            try
            {
                if (paramter is not Calculation3dEnhanced currentCalculation) return;

                // Ensure that the settings are loaded
                await LoadDatabaseSettings();

                //string currencyCulture = await DatabaseHandler.Instance.GetSettingsObjectAsync(ApplicationSettingsKey.General_OverwriteCultureCode, "en-US");
                //CultureInfo currentCulture = CultureInfo.CurrentCulture; //new CultureInfo(currencyCulture);

                string filePath = string.Empty;
                string fileName = currentCalculation?.Name;
                if (currentCalculation.Customer is not null)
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
                        MessageDialogResult openFile = await DialogCoordinator.ShowMessageAsync(this,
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

        //public ICommand ExportCalculationAsPdfCustomerCommand => new RelayCommand(async (p) => await ExportCalculationAsPdfCustomerAction(p));
        [RelayCommand]
        async Task ExportCalculationAsPdfCustomer(object paramter)
        {
            try
            {
                if (paramter is not Calculation3dEnhanced currentCalculation) return;

                // Ensure that the settings are loaded
                await LoadDatabaseSettings();

                string? currencyCulture = await DatabaseHandler.Instance.GetSettingsObjectAsync(ApplicationSettingsKey.General_OverwriteCultureCode, "en-US");
                CultureInfo currentCulture = new(currencyCulture);
                string filePath = string.Empty;
                string fileName = currentCalculation?.Name;
                if (currentCalculation.Customer is not null)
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
                        MessageDialogResult openFile = await DialogCoordinator.ShowMessageAsync(this,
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

        //public ICommand SaveCalculationFromTemplateCommand => new RelayCommand((p) => SaveCalculationFromTemplateAction(p));
        [RelayCommand]
        void SaveCalculationFromTemplate(object calc)
        {
            try
            {
                if (calc is not Calculation3dEnhanced currentCalculation) return;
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

        //public ICommand LoadCalculationIntoCalculatorFromTemplateCommand => new RelayCommand((p) => LoadCalculationIntoCalculatorFromTemplateAction(p));
        [RelayCommand]
        void LoadCalculationIntoCalculatorFromTemplate(object calc)
        {
            try
            {
                if (calc is not Calculation3dEnhanced currentCalculation) return;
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

        //public ICommand ExportCalculationToExcelCommand => new RelayCommand(async (p) => await ExportCalculationToExcel());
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

        //public ICommand SelectedCalculationsChangedCommand => new RelayCommand((p) => SelectedCalculationsChangedAction(p));
        [RelayCommand]
        void SelectedCalculationsChanged(object p)
        {
            if (p is CalculationViewInfo calc)
            {
                _ = calc;
            }
        }
        #endregion

        #endregion
    }
}
