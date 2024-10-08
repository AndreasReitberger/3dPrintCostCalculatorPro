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
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class NewExcelTemplateDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator? _dialogCoordinator;
        #endregion

        #region Properties

        [ObservableProperty]
        bool isEdit;

        [ObservableProperty]
        Guid id = Guid.NewGuid();

        [ObservableProperty]
        string name = string.Empty;

        [ObservableProperty]
        string templatePath = string.Empty;

        [ObservableProperty]
        string row = string.Empty;

        [ObservableProperty]
        string worksheet = string.Empty;

        [ObservableProperty]
        ExporterTarget target;

        [ObservableProperty]
        ExporterSettings? selectedSetting;

        [ObservableProperty]
        IList selectedSettings = new ArrayList();

        [ObservableProperty]
        ObservableCollection<ExporterSettings> settings = [];

        [ObservableProperty]
        List<string> excelSheets = [];

        [ObservableProperty]
        ExporterTemplate? template;

        #endregion

        #region EnumsCollection

        [ObservableProperty]
        ObservableCollection<ExporterTarget> exporterTargets = new(
            Enum.GetValues(typeof(ExporterTarget)).Cast<ExporterTarget>().ToList()
            );
        #endregion

        #region Constructor
        public NewExcelTemplateDialogViewModel(Action<NewExcelTemplateDialogViewModel> saveCommand, Action<NewExcelTemplateDialogViewModel> cancelHandler,
            ExporterTemplate? template = null)
        {

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            IsEdit = template is not null;
            try
            {
                var temp = template ?? new ExporterTemplate();
                if (temp is not null & IsEdit)
                    Id = temp.Id; //materialInfo.Id;
                Name = temp.Name;
                TemplatePath = temp.TemplatePath;
                Settings = temp.Settings;
                Target = temp.ExporterTarget;

                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, this.GetType().Name));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public NewExcelTemplateDialogViewModel(Action<NewExcelTemplateDialogViewModel> saveCommand, Action<NewExcelTemplateDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator, ExporterTemplate template = null)
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsEdit = template is not null;
            try
            {
                var temp = template ?? new ExporterTemplate();
                if (temp is not null && IsEdit)
                    Id = temp.Id; //materialInfo.Id;
                Name = temp.Name;
                TemplatePath = temp.TemplatePath;
                Settings = temp.Settings;
                Target = temp.ExporterTarget;

                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, this.GetType().Name));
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
        public ICommand NewExporterSettingCommand => new RelayCommand(async (p) => await NewExporterSettingAction());
        async Task NewExporterSettingAction()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewExcelExporterSettings };
                NewExcelExporterSettingDialogViewModel newExporterSettingsViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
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
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , ExcelSheets
                , Target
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
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , ExcelSheets
                , Target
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
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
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
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogExceptionHeadline,
                        string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                        );
            }
        }

        public ICommand BrowseFolderCommand => new RelayCommand(p => BrowseFolderAction());
        void BrowseFolderAction()
        {
            TemplatePath = FileManager.BrowseFolder(TemplatePath);
            if (!string.IsNullOrEmpty(TemplatePath))
            {
                ExcelSheets = ExcelHandler.GetWorksheetsFromFile(TemplatePath);
                if (ExcelSheets?.Count == 0)
                {
                    _dialogCoordinator?.ShowMessageAsync(this, 
                        Strings.DialogExcelWorksheetsNotFoundHeadline,
                        Strings.DialogExcelWorksheetsNotFoundContent, MessageDialogStyle.Affirmative
                        );
                    TemplatePath = string.Empty;
                }
            }
        }

        public ICommand BrowseFileCommand => new RelayCommand(p => BrowseFileAction());
        void BrowseFileAction()
        {
            FileInfo? info = !string.IsNullOrEmpty(TemplatePath) ? new(TemplatePath) : null;
            string templatePath = FileManager.BrowseFile(StaticStrings.FilterExcelFile, info?.DirectoryName, info?.Name);
            if (!string.IsNullOrEmpty(templatePath))
            {
                TemplatePath = templatePath;
                ExcelSheets = ExcelHandler.GetWorksheetsFromFile(TemplatePath);
                if (ExcelSheets?.Count == 0)
                {
                    _dialogCoordinator?.ShowMessageAsync(this,
                        Strings.DialogExcelWorksheetsNotFoundHeadline,
                        Strings.DialogExcelWorksheetsNotFoundContent, MessageDialogStyle.Affirmative
                        );
                    TemplatePath = string.Empty;
                }
            }
        }

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion
    }
}
