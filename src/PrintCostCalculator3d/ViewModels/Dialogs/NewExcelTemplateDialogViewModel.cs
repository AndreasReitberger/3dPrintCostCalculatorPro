using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Models.Syncfusion;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class NewExcelTemplateDialogViewModel : ViewModelBase
    {

        #region Properties

        [ObservableProperty]
        public partial bool IsEdit { get; set; }

        [ObservableProperty]
        public partial Guid Id { get; set; } = Guid.NewGuid();

        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string TemplatePath { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string Row { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string Worksheet { get; set; } = string.Empty;

        [ObservableProperty]
        public partial ExporterTarget Target { get; set; }

        [ObservableProperty]
        public partial ExporterSettings? SelectedSetting { get; set; }

        [ObservableProperty]
        public partial IList SelectedSettings { get; set; } = new ArrayList();

        [ObservableProperty]
        public partial ObservableCollection<ExporterSettings> Settings { get; set; } = [];

        [ObservableProperty]
        public partial List<string> ExcelSheets { get; set; } = [];

        [ObservableProperty]
        public partial ExporterTemplate? Template { get; set; }

        #endregion

        #region EnumsCollection

        [ObservableProperty]
        public partial ObservableCollection<ExporterTarget> ExporterTargets { get; set; } = new(
            Enum.GetValues(typeof(ExporterTarget)).Cast<ExporterTarget>().ToList()
            );
        #endregion

        #region Constructor
        public NewExcelTemplateDialogViewModel(Action<NewExcelTemplateDialogViewModel> saveCommand, Action<NewExcelTemplateDialogViewModel> cancelHandler,
            ExporterTemplate? template = null)
        {
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));

            IsEdit = template is not null;
            try
            {
                ExporterTemplate? temp = template ?? new ExporterTemplate();
                if (temp is not null & IsEdit)
                    Id = temp.Id; //materialInfo.Id;
                Name = temp.Name;
                TemplatePath = temp.TemplatePath;
                Settings = temp.Settings;
                Target = temp.ExporterTarget;

                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public NewExcelTemplateDialogViewModel(Action<NewExcelTemplateDialogViewModel> saveCommand, Action<NewExcelTemplateDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator, ExporterTemplate? template = null) : base(dialogCoordinator)
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));
            DialogCoordinator = dialogCoordinator;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            IsEdit = template is not null;
            try
            {
                ExporterTemplate? temp = template ?? new ExporterTemplate();
                if (temp is not null && IsEdit)
                    Id = temp.Id; //materialInfo.Id;
                Name = temp.Name;
                TemplatePath = temp.TemplatePath;
                Settings = temp.Settings;
                Target = temp.ExporterTarget;

                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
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
        #endregion

        #region Commands & Actions
        //public ICommand NewExporterSettingCommand => new RelayCommand(async (p) => await NewExporterSetting());
        [RelayCommand]
        async Task NewExporterSetting()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewExcelExporterSettings };
                NewExcelExporterSettingDialogViewModel newExporterSettingsViewModel = new(async instance =>
                {
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Settings.Add(new ExporterSettings()
                        {
                            Id = instance.Id,
                            WorkSheetName = instance.Worksheet,
                            Attribute = instance.Property,
                            Coordinates = new ExcelCoordinates() { Column = instance.Column, Row = Convert.ToInt32(instance.Row) },

                        });
                    });
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, Settings[Settings.Count - 1].ToString()));
                }, instance =>
                {
                    DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , ExcelSheets
                , Target
                );

                _dialog.Content = new NewExcelExporterSettingDialogView()
                {
                    DataContext = newExporterSettingsViewModel
                };
                await DialogCoordinator.ShowMetroDialogAsync(this, _dialog);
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
                    await DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        _ = Settings.Remove(SelectedSetting);
                        Settings.Add(new ExporterSettings()
                        {
                            Id = instance.Id,
                            WorkSheetName = instance.Worksheet,
                            Attribute = instance.Property,
                            Coordinates = new ExcelCoordinates() { Column = instance.Column, Row = Convert.ToInt32(instance.Row) },

                        });
                    });
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, Settings[Settings.Count - 1].ToString()));
                }, instance =>
                {
                    _ = DialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , ExcelSheets
                , Target
                , SelectedSetting
                );
                _dialog.Content = new NewExcelExporterSettingDialogView()
                {
                    DataContext = newExporterSettingsViewModel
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

        //public ICommand DeleteExporterSettingsCommand => new RelayCommand(async (p) => await DeleteExporterSettings());
        [RelayCommand]
        async Task DeleteExporterSettings()
        {
            try
            {
                MessageDialogResult res = await DialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogDeleteHeadline,
                    Strings.DialogDeleteContent,
                    MessageDialogStyle.AffirmativeAndNegative
                    );
                if (res == MessageDialogResult.Affirmative)
                {
                    try
                    {
                        IList collection = new ArrayList(SelectedSettings);
                        for (int i = 0; i < collection.Count; i++)
                        {
                            if (collection[i] is not ExporterSettings setting)
                            {
                                continue;
                            }
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, setting.ToString()));
                            await DispatchManager.UpdateUIThreadSaveAsync(() => _ = Settings.Remove(setting));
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
                _ = await DialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogExceptionHeadline,
                        string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                        );
            }
        }

        //public ICommand BrowseFolderCommand => new RelayCommand(p => BrowseFolder());
        [RelayCommand]
        void BrowseFolder()
        {
            TemplatePath = FileManager.BrowseFolder(TemplatePath);
            if (!string.IsNullOrEmpty(TemplatePath))
            {
                ExcelSheets = ExcelHandler.GetWorksheetsFromFile(TemplatePath);
                if (ExcelSheets?.Count == 0)
                {
                    DialogCoordinator?.ShowMessageAsync(this,
                        Strings.DialogExcelWorksheetsNotFoundHeadline,
                        Strings.DialogExcelWorksheetsNotFoundContent, MessageDialogStyle.Affirmative
                        );
                    TemplatePath = string.Empty;
                }
            }
        }

        //public ICommand BrowseFileCommand => new RelayCommand(p => BrowseFile());
        [RelayCommand]
        void BrowseFile()
        {
            FileInfo? info = !string.IsNullOrEmpty(TemplatePath) ? new(TemplatePath) : null;
            string templatePath = FileManager.BrowseFile(StaticStrings.FilterExcelFile, info?.DirectoryName, info?.Name);
            if (!string.IsNullOrEmpty(templatePath))
            {
                TemplatePath = templatePath;
                ExcelSheets = ExcelHandler.GetWorksheetsFromFile(TemplatePath);
                if (ExcelSheets?.Count == 0)
                {
                    DialogCoordinator?.ShowMessageAsync(this,
                        Strings.DialogExcelWorksheetsNotFoundHeadline,
                        Strings.DialogExcelWorksheetsNotFoundContent, MessageDialogStyle.Affirmative
                        );
                    TemplatePath = string.Empty;
                }
            }
        }

        public RelayCommand SaveCommand { get; }

        public RelayCommand CancelCommand { get; }
        #endregion
    }
}
