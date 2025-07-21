using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Exporter;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class SelectExcelExportTemplateDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator? _dialogCoordinator;
        #endregion

        #region Properties

        [ObservableProperty]
        ObservableCollection<ExporterTemplate> templates = [];

        [ObservableProperty]
        ExporterTemplate? selectedTemplate;

        [ObservableProperty]
        IList selectedTemplates = new ArrayList();

        #endregion

        #region Constructor, LoadSettings
        public SelectExcelExportTemplateDialogViewModel(
            Action<SelectExcelExportTemplateDialogViewModel> saveCommand,
            Action<SelectExcelExportTemplateDialogViewModel> cancelHandler
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            Task.Run(OnDialogVisibleAsync);
        }
        public SelectExcelExportTemplateDialogViewModel(
            Action<SelectExcelExportTemplateDialogViewModel> saveCommand,
            Action<SelectExcelExportTemplateDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            Task.Run(OnDialogVisibleAsync);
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
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion

        #region LifeCycle
        async Task OnDialogVisibleAsync()
        {
            Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
            [
                ApplicationSettingsKey.ExporterExcel_TemplatePath,
                ApplicationSettingsKey.ExporterExcel_WriteToTemplate,
                ApplicationSettingsKey.ExporterExcel_Templates,
            ]);
            List<ExporterTemplate>? templates = DatabaseHandler.GetSettingsObject<List<ExporterTemplate>>(settings, ApplicationSettingsKey.ExporterExcel_Templates, []);
            await DispatchManager.UpdateUIThreadSaveAsync(() =>
            {
                Templates = templates is null ? [] : [.. templates];
            });
        }
        #endregion
    }
}
