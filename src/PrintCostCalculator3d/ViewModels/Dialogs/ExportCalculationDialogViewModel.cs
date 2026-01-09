using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{

    public partial class ExportCalculationDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        [ObservableProperty]
        public partial ExporterTarget Target { get; set; }

        [ObservableProperty]
        public partial ObservableCollection<ExporterTemplate> Templates { get; set; } = [];

        [ObservableProperty]
        public partial ExporterTemplate SelectedTemplate { get; set; }

        [ObservableProperty]
        public partial IList SelectedTemplates { get; set; } = new ArrayList();

        [ObservableProperty]
        public partial string ExportPath { get; set; }
        partial void OnExportPathChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.ExporterExcel_LastExportPath, value);
            }
        }

        [ObservableProperty]
        public partial bool ExportAsPdf { get; set; } = false;
        partial void OnExportAsPdfChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.ExporterExcel_LastExportAsPdf, value);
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

            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));

            Target = target;
            Calculations = calculations;

            Task.Run(OnViewVisibleAsync);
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
                        ApplicationSettingsKey.ExporterExcel_LastExportPath,
                        ApplicationSettingsKey.ExporterExcel_LastExportAsPdf,

                        ApplicationSettingsKey.ExporterExcel_Templates,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            ExportPath = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.ExporterExcel_LastExportPath);
                            ExportAsPdf = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.ExporterExcel_LastExportAsPdf, false);

                            ObservableCollection<ExporterTemplate> templates = DatabaseHandler.GetSettingsObject<ObservableCollection<ExporterTemplate>>(settings, ApplicationSettingsKey.ExporterExcel_Templates, []);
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

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }

        //public ICommand BrowseFileCommand => new RelayCommand(p => BrowseFileAction());
        [RelayCommand]
        void BrowseFile() => ExportPath = FileManager.SaveFile(StaticStrings.FilterExcelFile, ExportPath);

        //public ICommand BrowseFolderCommand => new RelayCommand(p => BrowseFolderAction());
        [RelayCommand]
        void BrowseFolder() => ExportPath = FileManager.BrowseFolder(ExportPath);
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
