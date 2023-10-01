using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Models.Syncfusion;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.Views.Dialogs;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    class NewExcelTemplateDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        bool _isEdit;
        public bool IsEdit
        {
            get => _isEdit;
            set
            {
                if (value == _isEdit)
                    return;

                _isEdit = value;
                OnPropertyChanged();
            }
        }

        Guid _id = Guid.NewGuid();
        public Guid Id
        {
            get => _id;
            set
            {
                if (_id != value)
                {
                    _id = value;
                    OnPropertyChanged();
                }
            }
        }

        string _Name;
        public string Name
        {
            get => _Name;
            set
            {
                if (_Name != value)
                {
                    _Name = value;
                    OnPropertyChanged();
                }
            }
        }

        string _templatePath;
        public string TemplatePath
        {
            get => _templatePath;
            set
            {
                if (_templatePath != value)
                {
                    _templatePath = value;
                    OnPropertyChanged();
                }
            }
        }

        string _row;
        public string Row
        {
            get => _row;
            set
            {
                if (_row != value)
                {
                    _row = value;
                    OnPropertyChanged();
                }
            }
        }

        string _worksheet;
        public string Worksheet
        {
            get => _worksheet;
            set
            {
                if (_worksheet != value)
                {
                    _worksheet = value;
                    OnPropertyChanged();
                }
            }
        }

        ExporterTarget _target;
        public ExporterTarget Target
        {
            get => _target;
            set
            {
                if (_target != value)
                {
                    _target = value;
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
                if (_selectedSetting != value)
                {
                    _selectedSetting = value;
                    OnPropertyChanged();
                }
            }
        }
        IList _selectedSettings = new ArrayList();
        public IList SelectedSettings
        {
            get => _selectedSettings;
            set
            {
                if (value == _selectedSettings)
                    return;

                _selectedSettings = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<ExporterSettings> _settings = new ObservableCollection<ExporterSettings>();
        public ObservableCollection<ExporterSettings> Settings
        {
            get => _settings;
            set
            {
                if (_settings != value)
                {
                    _settings = value;
                    OnPropertyChanged();
                }
            }
        }

        List<string> _excelSheets = new List<string>();
        public List<string> ExcelSheets
        {
            get => _excelSheets;
            set
            {
                if (_excelSheets != value)
                {
                    _excelSheets = value;
                    OnPropertyChanged();
                }
            }
        }

        ExporterTemplate _template;
        public ExporterTemplate Template
        {
            get => _template;
            set
            {
                if (_template != value)
                {
                    _template = value;
                    OnPropertyChanged();
                }
            }
        }


        #endregion

        #region EnumsCollection

        ObservableCollection<ExporterTarget> _exporterTargets = new(
            Enum.GetValues(typeof(ExporterTarget)).Cast<ExporterTarget>().ToList()
            );
        public ObservableCollection<ExporterTarget> ExporterTargets
        {
            get => _exporterTargets;
            set
            {
                if (_exporterTargets == value) return;

                _exporterTargets = value;
                OnPropertyChanged();

            }
        }
        #endregion

        #region Constructor
        public NewExcelTemplateDialogViewModel(Action<NewExcelTemplateDialogViewModel> saveCommand, Action<NewExcelTemplateDialogViewModel> cancelHandler,
            ExporterTemplate template = null)
        {

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            IsEdit = template != null;
            try
            {
                var temp = template ?? new ExporterTemplate();
                if (temp != null & IsEdit)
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

            IsEdit = template != null;
            try
            {
                var temp = template ?? new ExporterTemplate();
                if (temp != null && IsEdit)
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
            }
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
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
                    Settings.Add(new ExporterSettings()
                    {
                        Id = instance.Id,
                        WorkSheetName = instance.Worksheet,
                        Attribute = instance.Property,
                        Coordinates = new ExcelCoordinates() { Column = instance.Column, Row = Convert.ToInt32(instance.Row) },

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
                    _ = Settings.Remove(SelectedSetting);
                    Settings.Add(new ExporterSettings()
                    {
                        Id = instance.Id,
                        WorkSheetName = instance.Worksheet,
                        Attribute = instance.Property,
                        Coordinates = new ExcelCoordinates() { Column = instance.Column, Row = Convert.ToInt32(instance.Row) },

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
                            _ = Settings.Remove(setting);
                        }
                    }
                    catch (Exception exc)
                    {
                        LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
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
            }
            /*
            System.Windows.Forms.FolderBrowserDialog dialog = new();
            if (File.Exists(TemplatePath))
            {
                dialog.SelectedPath = TemplatePath;
            }

            System.Windows.Forms.DialogResult dialogResult = dialog.ShowDialog();
            if (dialogResult == System.Windows.Forms.DialogResult.OK)
            {
                TemplatePath = dialog.SelectedPath;
                ExcelSheets = ExcelHandler.GetWorksheetsFromFile(TemplatePath);
            }
            */
        }

        public ICommand BrowseFileCommand => new RelayCommand(p => BrowseFileAction());
        void BrowseFileAction()
        {
            string templatePath = FileManager.BrowseFile(StaticStrings.FilterExcelFile, TemplatePath);
            if (!string.IsNullOrEmpty(templatePath))
            {
                TemplatePath = templatePath;
                ExcelSheets = ExcelHandler.GetWorksheetsFromFile(TemplatePath);
            }
            /*
            System.Windows.Forms.OpenFileDialog dialog = new System.Windows.Forms.OpenFileDialog();

            if (File.Exists(TemplatePath))
            {
                dialog.FileName = TemplatePath;
            }

            dialog.Filter = "*.xlsx|*.xlsx";
            System.Windows.Forms.DialogResult dialogResult = dialog.ShowDialog();

            if (dialogResult == System.Windows.Forms.DialogResult.OK)
            {
                TemplatePath = dialog.FileName;
                ExcelSheets = ExcelHandler.GetWorksheetsFromFile(TemplatePath);
            }
            */
        }

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion
    }
}
