using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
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
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Printing3d
{
    public partial class CalculationViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        [ObservableProperty]
        public partial ICollectionView? CalculationViews { get; set; }

        [ObservableProperty]
        public partial Calculation3d? SelectedCalculation { get; set; }

        [ObservableProperty]
        public partial IList SelectedCalculations { get; set; } = new ArrayList();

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
        public partial bool WriteToTemplate { get; set; }

        partial void OnWriteToTemplateChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.ExporterExcel_WriteToTemplate, value);
            }
        }
        #endregion

        #region Search

        [ObservableProperty]
        public partial string SearchText { get; set; } = string.Empty;

        partial void OnSearchTextChanged(string value) => UpdateSearchFilter();

        #endregion

        #region Constructor, LoadSettings
        public CalculationViewModel(IDialogCoordinator dialog)
        {
            _dialogCoordinator = dialog;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region ICommand & Actions

        #region Database
        //public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettings());
        [RelayCommand]
        async Task LoadDatabaseSettings()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                List<Task> tasks =
                [
                    LoadCalculationsViews(),
                ];
                await Task.WhenAll(tasks);

                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
                    [
                        ApplicationSettingsKey.Calculation_ListViewItemTemplate,
                        ApplicationSettingsKey.ExporterExcel_WriteToTemplate,
                    ]);

                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            ListViewItemTemplate = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ListViewItemTemplate, true);
                            // Exporter
                            WriteToTemplate = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.ExporterExcel_WriteToTemplate, false);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(CalculationViewModel));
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

        //new public ICommand LoadCalculationsCommand => new RelayCommand(async (p) => await LoadCalculationsViews());
        [RelayCommand]
        async Task LoadCalculationsViews()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingCalculations)
                    return;
                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingCalculations = true);
                    List<Calculation3d> calculations = await DatabaseHandler.Instance.GetCalculationsWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Calculations = new ObservableCollection<Calculation3d>(calculations) ?? [];
                        CreateViewInfos();
                        IsLoadingCalculations = false;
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

        //public ICommand ShowCalculationCommand => new RelayCommand(async (p) => await ShowCalculationResult(p));
        [RelayCommand]
        async Task ShowCalculationResult(object parameter)
        {
            try
            {
                if (parameter is not Calculation3d calc)
                    return;
                EventSystem.RedirectToApplication(ApplicationName.Dashboard, "");
                await Task.Delay(50);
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

        //public ICommand ExportAllCalculationsCommand => new RelayCommand(async (p) => await ExportAllCalculationsAction(p));
        [RelayCommand]
        async Task ExportAllCalculations(object parameter)
        {
            try
            {
                string targetFile = Strings.ExcelFile;
                bool asPdf = false;
                if (parameter is string target)
                {
                    switch (target)
                    {
                        case "excel":
                            targetFile = Strings.ExcelFile;
                            asPdf = false;
                            break;
                        case "pdf":
                            targetFile = Strings.PdfFile;
                            asPdf = true;
                            break;
                        default:
                            break;
                    }
                }
                MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExportCustomersHeadline,
                    string.Format(Strings.DialogExportToFileSucceededForamtedContent, targetFile),
                    MessageDialogStyle.AffirmativeAndNegative,
                    new MetroDialogSettings()
                    {
                        AffirmativeButtonText = Strings.Export,
                        NegativeButtonText = Strings.Cancel,
                    });
                if (result == MessageDialogResult.Affirmative)
                {
                    string path = FileManager.SaveFile(StaticStrings.FilterExcelFile, file: Strings.Calculations);
                    if (!string.IsNullOrEmpty(path))
                    {
                        bool completed = ExcelHandler.ExportCaclulations(Calculations, path, CultureInfo.CurrentCulture, asPdf);
                        if (completed)
                        {
                            MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                                Strings.DialogExportToFileSucceededHeadline,
                                string.Format(Strings.DialogExportToFileSucceededForamtedContent, path),
                                MessageDialogStyle.AffirmativeAndNegativeAndSingleAuxiliary,
                                new MetroDialogSettings()
                                {
                                    AffirmativeButtonText = Strings.OpenFile,
                                    FirstAuxiliaryButtonText = Strings.OpenFolder,
                                    NegativeButtonText = Strings.Close
                                });
                            if (res == MessageDialogResult.Affirmative)
                            {
                                FileManager.OpenFileOrParentFolder(path);
                            }
                            else if (res == MessageDialogResult.FirstAuxiliary)
                            {
                                FileManager.OpenFileOrParentFolder(path, true);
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

        //public ICommand DeleteCalculationCommand => new RelayCommand(async (p) => await DeleteCalculationAction(p));
        [RelayCommand]
        async Task DeleteCalculation(object parameter)
        {
            try
            {
                if (parameter is Calculation3d calculation)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteHeadline,
                        string.Format(Strings.DialogDeleteSelectionFormatedContent, calculation),
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        await DatabaseHandler.Instance.DeleteCalculationAsync(calculation);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, calculation.Name));
                        // Refresh customers
                        await Task.Run(LoadCalculationsViews);
                    }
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
                ObservableCollection<Calculation3d> calculations = SelectedCalculation is not null ?
                    [SelectedCalculation] :
                    [];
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
                    string filePath = FileManager.SaveFile(StaticStrings.FilterExcelFile, Strings.Calculations);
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

        //public ICommand ExportCalculationCommand => new RelayCommand(async (p) => await ExportCalculationAction(p));
        [RelayCommand]
        async Task ExportCalculation(object calc)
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
                //
                else
                {
                    string filePath = FileManager.SaveFile(StaticStrings.FilterExcelFile, file: Strings.Calculations);
                    if (!string.IsNullOrEmpty(filePath))
                    {
                        try
                        {
                            ObservableCollection<Calculation3d> calculations =
                            [
                                currentCalculation
                            ];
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
                            //LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventCalculationSavedFormated, Calculation.Name, saveFileDialog.FileName));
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

        //public ICommand SaveCalculationFromTemplateCommand => new RelayCommand((p) => SaveCalculationFromTemplateAction(p));
        [RelayCommand]
        void SaveCalculationFromTemplate(object calc)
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

        //public ICommand LoadCalculationIntoCalculatorFromTemplateCommand => new RelayCommand(async (p) => await LoadCalculationIntoCalculatorFromTemplateAction(p));
        [RelayCommand]
        async Task LoadCalculationIntoCalculatorFromTemplate(object parameter)
        {
            try
            {
                if (parameter is not Calculation3d calc) return;
                EventSystem.RedirectToApplication(ApplicationName.Dashboard, "");
                await Task.Delay(50);
                WeakReferenceMessenger.Default.Send(new CalculationActionMessage()
                {
                    CalculationId = calc.Id,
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
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    foreach (ExporterTemplate template in instance.SelectedTemplates)
                    {
                        _ = ExcelHandler.WriteCalculationToExporterTemplate(SelectedCalculation, instance.ExportPath, template, CultureInfo.CurrentCulture, instance.ExportAsPdf);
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

        #region Methods

        void UpdateSearchFilter()
        {
            try
            {
                if (CalculationViews == null) return;
                CalculationViews.Refresh();

                ICollectionView view = CollectionViewSource.GetDefaultView(CalculationViews);
                IEqualityComparer<string> comparer = StringComparer.InvariantCultureIgnoreCase;
                view.Filter = o =>
                {
                    Calculation3d? current = o as Calculation3d;
                    List<bool> matches = [];
                    if (!string.IsNullOrEmpty(SearchText))
                    {
                        string[] patterns = SearchText.ToLower().Split([";"], StringSplitOptions.RemoveEmptyEntries);
                        if (patterns.Length == 1 || patterns.Length == 0)
                        {
                            string cleanedSearchText = patterns.FirstOrDefault() ?? SearchText;
                            matches.Add(current.Id.ToString().ToLower().Contains(cleanedSearchText.ToLower())
                                || current.Name.ToLower().Contains(cleanedSearchText.ToLower())
                                || current.Printers.Any(item => item.Name.ToLower().Contains(cleanedSearchText.ToLower()))
                                || current.Materials.Any(item => item.Name.ToLower().Contains(cleanedSearchText.ToLower()))
                                || current.Customer.FullName.ToLower().Contains(cleanedSearchText.ToLower())
                                );
                        }
                        else
                        {
                            matches.Add(patterns.Any(current.Id.ToString().ToLower().Contains)
                                || patterns.Any(current.Name.ToLower().Contains)
                                //|| patterns.Any(current.LastName.ToLower().Contains)
                                //|| patterns.Any(current.Materials.Any(item => item.Name.ToLower().Contains)
                                || patterns.Any(current.Customer.FullName.ToLower().Contains)
                                );
                        }
                    }
                    // If no filter is applied, all results are true
                    if (matches.Count == 0) return true;
                    // Return true if all cases are matching
                    return matches.All(match => match is true);
                };
                //FilteredCount = view.Cast<object>().Count();
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        void CreateViewInfos()
        {
            DispatchManager.UpdateUIThreadSave(() =>
            {
                CalculationViews = new CollectionViewSource
                {
                    Source = Calculations.ToList()
                }.View;
                CalculationViews.SortDescriptions.Add(new SortDescription(nameof(Calculation3d.Id), ListSortDirection.Ascending));
            });
        }

        public async Task OnViewVisibleAsync()
        {
            await Task.Run(async () =>
            {
                await LoadDatabaseSettings();
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    OnPropertyChanged(nameof(IsLicenseValid));
                });
            });
        }

        public void OnViewHide()
        {

        }
        #endregion
    }
}
