using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Models.Syncfusion;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.ViewModels.Dialogs;
using PrintCostCalculator3d.Views.Dialogs;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    class SettingsExcelExporterViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        string _LocationExcelTemplatedPath;
        public string LocationExcelTemplatedPath
        {
            get => _LocationExcelTemplatedPath;
            set
            {
                if (value == _LocationExcelTemplatedPath)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.ExporterExcel_TemplatePath, value);
                }

                _LocationExcelTemplatedPath = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<ExporterTemplate> _templates = new();
        public ObservableCollection<ExporterTemplate> Templates
        {
            get => _templates;
            set
            {
                if (value == _templates)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.ExporterExcel_Templates, value);
                }
                _templates = value;
                OnPropertyChanged();
            }
        }

        string _Name;
        public string Name
        {
            get => _Name;
            set
            {
                if (value == _Name)
                    return;

                _Name = value;
                OnPropertyChanged();
            }
        }
        List<string> _excelSheets = new();
        public List<string> ExcelSheets
        {
            get => _excelSheets;
            set
            {
                if (value == _excelSheets)
                    return;

                _excelSheets = value;
                OnPropertyChanged();
            }
        }

        bool _writeToTemplate = true;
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

        bool _showTemplateParameters = true;
        public bool ShowTemplateParameters
        {
            get => _showTemplateParameters;
            set
            {
                if (value == _showTemplateParameters)
                    return;

                _showTemplateParameters = value;
                OnPropertyChanged();
            }
        }

        ICollectionView _templateViews;
        public ICollectionView TemplateViews
        {
            get => _templateViews;
            set
            {
                if (_templateViews != value)
                {
                    _templateViews = value;
                    OnPropertyChanged();
                }
            }
        }

        ExporterSettings _selectedSetting;
        public ExporterSettings SelectedSetting
        {
            get => _selectedSetting;
            set
            {
                if (_selectedSetting == value) return;
                _selectedSetting = value;
                OnPropertyChanged();
            }
        }

        ExporterTemplate _selectedTemplateView;
        public ExporterTemplate SelectedTemplateView
        {
            get => _selectedTemplateView;
            set
            {
                if (_selectedTemplateView != value)
                {
                    _selectedTemplateView = value;
                    OnPropertyChanged();
                }
            }
        }
        #endregion   

        #region Constructor, LoadSettings
        public SettingsExcelExporterViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
        }

        void Templates_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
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
        public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        async Task LoadDatabaseSettingsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.ExporterExcel_TemplatePath,
                        ApplicationSettingsKey.ExporterExcel_WriteToTemplate,
                        ApplicationSettingsKey.ExporterExcel_Templates,

                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            LocationExcelTemplatedPath = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.ExporterExcel_TemplatePath);
                            WriteToTemplate = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.ExporterExcel_WriteToTemplate, false);
                            Templates = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<ExporterTemplate>>(settings, ApplicationSettingsKey.ExporterExcel_Templates, new());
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

        public ICommand DeleteSelectedTemplateCommand => new RelayCommand(async (p) => await DeleteSelectedTemplateAction());
        async Task DeleteSelectedTemplateAction()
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

        public ICommand AddExcelCoordinateCommand => new RelayCommand(async (p) => await AddExcelCoordinateAction());
        async Task AddExcelCoordinateAction()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewExcelExporterSettings };
                NewExcelExporterSettingDialogViewModel newExporterSettingsViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        SelectedTemplateView.Settings.Add(new ExporterSettings()
                        {
                            Id = instance.Id,
                            WorkSheetName = instance.Worksheet,
                            Attribute = instance.Property,
                            Coordinates = new ExcelCoordinates() { Column = instance.Column, Row = Convert.ToInt32(instance.Row) },

                        });
                    });
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated,
                        SelectedTemplateView.Settings[SelectedTemplateView.Settings.Count - 1].ToString()));
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , ExcelHandler.GetWorksheetsFromFile(SelectedTemplateView.TemplatePath)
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

        public ICommand AddExcelTemplateCommand => new RelayCommand(async (p) => await AddExcelTemplateAction());
        async Task AddExcelTemplateAction()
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

        public ICommand EditExporterSettingCommand => new RelayCommand(async (p) => await EditExporterSettingAction());
        async Task EditExporterSettingAction()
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

        public ICommand DeleteExporterSettingsCommand => new RelayCommand(async (p) => await DeleteExporterSettingsAction());
        async Task DeleteExporterSettingsAction()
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

        public ICommand BrowseFolderCommand => new RelayCommand(p => BrowseFolderAction());
        void BrowseFolderAction()
        {
            LocationExcelTemplatedPath = FileManager.BrowseFolder(LocationExcelTemplatedPath);
            if (!string.IsNullOrEmpty(LocationExcelTemplatedPath))
            {

            }
        }

        public ICommand BrowseFileCommand => new RelayCommand(p => BrowseFileAction());
        void BrowseFileAction()
        {
            string locationExcelTemplatedPath = FileManager.BrowseFile(StaticStrings.FilterExcelFile, LocationExcelTemplatedPath);
            if (!string.IsNullOrEmpty(locationExcelTemplatedPath))
            {
                LocationExcelTemplatedPath = locationExcelTemplatedPath;
                ExcelSheets = ExcelHandler.GetWorksheetsFromFile(SelectedTemplateView.TemplatePath);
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
                await LoadDatabaseSettingsAction();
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
