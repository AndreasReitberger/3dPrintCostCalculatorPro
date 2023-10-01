using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{

    class ExportCalculationDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        ObservableCollection<Calculation3d> _calculations = new();
        public ObservableCollection<Calculation3d> Calculations
        {
            get => _calculations;
            set
            {
                if (_calculations == value)
                    return;
                _calculations = value;
                OnPropertyChanged();
            }
        }

        ExporterTarget _target;
        public ExporterTarget Target
        {
            get => _target;
            set
            {
                if (_target == value)
                    return;
                _target = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<ExporterTemplate> _templates = new();
        public ObservableCollection<ExporterTemplate> Templates
        {
            get => _templates;
            set
            {
                if (_templates == value)
                    return;
                _templates = value;
                OnPropertyChanged();
            }
        }

        ExporterTemplate _selectedTemplate;
        public ExporterTemplate SelectedTemplate
        {
            get => _selectedTemplate;
            set
            {
                if (_selectedTemplate == value)
                    return;
                _selectedTemplate = value;
                OnPropertyChanged();
            }
        }

        IList _selectedTemplates = new ArrayList();
        public IList SelectedTemplates
        {
            get => _selectedTemplates;
            set
            {
                if (_selectedTemplates == value)
                    return;
                _selectedTemplates = value;
                OnPropertyChanged();
            }
        }

        string _exportPath;
        public string ExportPath
        {
            get => _exportPath;
            set
            {
                if (_exportPath == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.ExporterExcel_LastExportPath, value);
                }
                _exportPath = value;
                OnPropertyChanged();
            }
        }

        bool _exportAsPdf = false;
        public bool ExportAsPdf
        {
            get => _exportAsPdf;
            set
            {
                if (_exportAsPdf == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.ExporterExcel_LastExportAsPdf, value);
                }
                _exportAsPdf = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #region Constructor
        public ExportCalculationDialogViewModel(
            Action<ExportCalculationDialogViewModel> saveCommand,
            Action<ExportCalculationDialogViewModel> cancelHandler,
            ObservableCollection<Calculation3d> calculations,
            ExporterTarget target,
            IDialogCoordinator dialogCoordinator
            )
        {
            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            Target = target;
            Calculations = calculations;

            Task.Run(async () => await OnViewVisibleAsync());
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

        #region Database
        public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        async Task LoadDatabaseSettingsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++ );
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.ExporterExcel_LastExportPath,
                        ApplicationSettingsKey.ExporterExcel_LastExportAsPdf,

                        ApplicationSettingsKey.ExporterExcel_Templates,

                    });

                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            ExportPath = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.ExporterExcel_LastExportPath);
                            ExportAsPdf = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.ExporterExcel_LastExportAsPdf, false);

                            ObservableCollection<ExporterTemplate> templates = DatabaseHandler.Instance.GetSettingsObject<ObservableCollection<ExporterTemplate>>(settings, ApplicationSettingsKey.ExporterExcel_Templates, new());
                            Templates = new ObservableCollection<ExporterTemplate>(templates
                                .Where(template => template.ExporterTarget == Target)
                                .ToList()
                                );

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(ExportCalculationDialogViewModel));
                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                        }
                    });
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter-- );
        }

        #endregion

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }

        public ICommand BrowseFileCommand => new RelayCommand(p => BrowseFileAction());
        void BrowseFileAction()
        {
            ExportPath = FileManager.SaveFile(StaticStrings.FilterExcelFile, ExportPath);
            /*
            System.Windows.Forms.SaveFileDialog dialog = new();
            if (File.Exists(ExportPath))
            {
                dialog.FileName = ExportPath;
            }
            dialog.Filter = "*.xlsx|*.xlsx";
            System.Windows.Forms.DialogResult dialogResult = dialog.ShowDialog();
            if (dialogResult == System.Windows.Forms.DialogResult.OK)
            {
                ExportPath = dialog.FileName;
            }
            */
        }

        public ICommand BrowseFolderCommand => new RelayCommand(p => BrowseFolderAction());
        void BrowseFolderAction()
        {
            ExportPath = FileManager.BrowseFolder(ExportPath);
            /*
            System.Windows.Forms.FolderBrowserDialog dialog = new System.Windows.Forms.FolderBrowserDialog();

            if (Directory.Exists(ExportPath))
            {
                dialog.SelectedPath = ExportPath;
            }

            System.Windows.Forms.DialogResult dialogResult = dialog.ShowDialog();
            if (dialogResult == System.Windows.Forms.DialogResult.OK)
            {
                ExportPath = dialog.SelectedPath;
            }
            */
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
