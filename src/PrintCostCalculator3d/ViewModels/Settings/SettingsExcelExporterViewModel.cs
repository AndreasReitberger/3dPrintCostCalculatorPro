using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Models.Syncfusion;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.ViewModels.Dialogs;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsExcelExporterViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        [ObservableProperty]
        public partial string LocationExcelTemplatedPath { get; set; } = string.Empty;

        partial void OnLocationExcelTemplatedPathChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.ExporterExcel_TemplatePath, value);
            }
        }

        [ObservableProperty]
        public partial ObservableCollection<ExporterTemplate> Templates { get; set; } = [];

        partial void OnTemplatesChanged(ObservableCollection<ExporterTemplate> value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.ExporterExcel_Templates, value);
            }
        }

        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial List<string> ExcelSheets { get; set; } = [];

        [ObservableProperty]
        public partial bool WriteToTemplate { get; set; } = true;

        partial void OnWriteToTemplateChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.ExporterExcel_WriteToTemplate, value);
            }
        }

        [ObservableProperty]
        public partial bool ShowTemplateParameters { get; set; } = true;

        [ObservableProperty]
        public partial ICollectionView? TemplateViews { get; set; }

        [ObservableProperty]
        public partial ExporterSettings? SelectedSetting { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(AddExcelCoordinateCommand))]
        public partial ExporterTemplate? SelectedTemplateView { get; set; }

        #endregion

        #region Constructor, LoadSettings
        public SettingsExcelExporterViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            //LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
        }

        void Templates_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            CreateTemplateViewSource();
            DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.ExporterExcel_Templates, Templates);
        }
        #endregion

        #region Methods
        void CreateTemplateViewSource()
        {
            TemplateViews = new CollectionViewSource
            {
                Source = Templates,
            }.View;
            TemplateViews.SortDescriptions.Add(new SortDescription(nameof(ExporterTemplate.ExporterTarget), ListSortDirection.Ascending));
            TemplateViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(ExporterTemplate.ExporterTarget)));
        }
        #endregion

        #region ICommands & Actions

        #region Database
        //public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettings());
        [RelayCommand]
        async Task LoadDatabaseSettings()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
                    [
                        ApplicationSettingsKey.ExporterExcel_TemplatePath,
                        ApplicationSettingsKey.ExporterExcel_WriteToTemplate,
                        ApplicationSettingsKey.ExporterExcel_Templates,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            LocationExcelTemplatedPath = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.ExporterExcel_TemplatePath);
                            WriteToTemplate = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.ExporterExcel_WriteToTemplate, false);
                            Templates = DatabaseHandler.GetSettingsObject<ObservableCollection<ExporterTemplate>>(settings, ApplicationSettingsKey.ExporterExcel_Templates, []);
                            Templates.CollectionChanged += Templates_CollectionChanged;

                            IsLoading = false;

                            //Templates.CollectionChanged += Templates_CollectionChanged;
                            CreateTemplateViewSource();
                            if (Templates.Count > 0)
                            {
                                SelectedTemplateView = Templates.FirstOrDefault();
                            }
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsExcelExporterViewModel));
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

        //public ICommand DeleteSelectedTemplateCommand => new RelayCommand(async (p) => await DeleteSelectedTemplate());
        [RelayCommand]
        async Task DeleteSelectedTemplate()
        {
            try
            {
                if (SelectedTemplateView == null)
                    return;
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogDeleteExportTemplateHeadline,
                    string.Format(Strings.DialogDeleteExportTemplateFormatContent, SelectedTemplateView.Name),
                    MessageDialogStyle.AffirmativeAndNegative
                    );
                if (res == MessageDialogResult.Affirmative)
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => _ = Templates.Remove(SelectedTemplateView));
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand AddExcelCoordinateCommand => new RelayCommand(async (p) => await AddExcelCoordinateAction(), p => AddExcelCoordinateCommand_CanExecute());
        bool AddExcelCoordinateCommand_CanExecute() => SelectedTemplateView is not null;
        [RelayCommand(CanExecute = nameof(AddExcelCoordinateCommand_CanExecute))]
        async Task AddExcelCoordinate()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewExcelExporterSettings };
                NewExcelExporterSettingDialogViewModel newExporterSettingsViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        SelectedTemplateView?.Settings?.Add(new ExporterSettings()
                        {
                            Id = instance.Id,
                            WorkSheetName = instance.Worksheet,
                            Attribute = instance.Property,
                            Coordinates = new ExcelCoordinates() { Column = instance.Column, Row = Convert.ToInt32(instance.Row) },

                        });
                    });
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated,
                        SelectedTemplateView?.Settings?[SelectedTemplateView.Settings.Count - 1]?.ToString()));
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , ExcelHandler.GetWorksheetsFromFile(SelectedTemplateView?.TemplatePath)
                , SelectedTemplateView.ExporterTarget
                );

                _dialog.Content = new NewExcelExporterSettingDialogView()
                {
                    DataContext = newExporterSettingsViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand AddExcelTemplateCommand => new RelayCommand(async (p) => await AddExcelTemplate());
        [RelayCommand]
        async Task AddExcelTemplate()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewExcelExporterTemplate };
                NewExcelTemplateDialogViewModel newExporterViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Templates.Add(new ExporterTemplate()
                        {
                            Name = instance.Name,
                            Id = instance.Id,
                            ExporterTarget = instance.Target,
                            TemplatePath = instance.TemplatePath,
                            Settings = instance.Settings,

                        });
                    });
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, Templates[Templates.Count - 1].ToString()));
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , _dialogCoordinator
                );
                _dialog.Content = new NewExcelTemplateDialogView()
                {
                    DataContext = newExporterViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand EditExporterSettingCommand => new RelayCommand(async (p) => await EditExporterSetting());
        [RelayCommand]
        async Task EditExporterSetting()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewExcelExporterSettings };
                NewExcelExporterSettingDialogViewModel newExporterSettingsViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        _ = SelectedTemplateView.Settings.Remove(SelectedSetting);
                        SelectedTemplateView.Settings.Add(new ExporterSettings()
                        {
                            Id = instance.Id,
                            WorkSheetName = instance.Worksheet,
                            Attribute = instance.Property,
                            Coordinates = new ExcelCoordinates() { Column = instance.Column, Row = Convert.ToInt32(instance.Row) },

                        });
                    });
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , ExcelHandler.GetWorksheetsFromFile(SelectedTemplateView.TemplatePath)
                , SelectedTemplateView.ExporterTarget
                , SelectedSetting
                );
                _dialog.Content = new NewExcelExporterSettingDialogView()
                {
                    DataContext = newExporterSettingsViewModel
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

        //public ICommand DeleteExporterSettingsCommand => new RelayCommand(async (p) => await DeleteExporterSettings());
        [RelayCommand]
        async Task DeleteExporterSettings()
        {
            try
            {
                if (SelectedSetting == null)
                {
                    return;
                }
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogDeleteHeadline,
                    Strings.DialogDeleteContent,
                    MessageDialogStyle.AffirmativeAndNegative
                    );
                if (res == MessageDialogResult.Affirmative)
                {
                    try
                    {
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, SelectedSetting.ToString()));
                        await DispatchManager.UpdateUIThreadSaveAsync(() => _ = SelectedTemplateView.Settings.Remove(SelectedSetting));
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
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogExceptionHeadline,
                        string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                        );
            }
        }

        //public ICommand BrowseFolderCommand => new RelayCommand(p => BrowseFolder());
        [RelayCommand]
        void BrowseFolder()
        {
            LocationExcelTemplatedPath = FileManager.BrowseFolder(LocationExcelTemplatedPath);
            if (!string.IsNullOrEmpty(LocationExcelTemplatedPath))
            {

            }
        }

        //public ICommand BrowseFileCommand => new RelayCommand(p => BrowseFile());
        [RelayCommand]
        void BrowseFile()
        {
            string locationExcelTemplatedPath = FileManager.BrowseFile(StaticStrings.FilterExcelFile, LocationExcelTemplatedPath);
            if (!string.IsNullOrEmpty(locationExcelTemplatedPath))
            {
                LocationExcelTemplatedPath = locationExcelTemplatedPath;
                ExcelSheets = ExcelHandler.GetWorksheetsFromFile(SelectedTemplateView?.TemplatePath);
            }
        }
        #endregion

        #region Methods
        public void SetLocationPathFromDragDrop(string path)
        {
            LocationExcelTemplatedPath = path;
            OnPropertyChanged(nameof(LocationExcelTemplatedPath));
        }
        #endregion

        #region Lifecycle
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
