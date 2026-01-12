using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class NewExcelExporterSettingDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        [ObservableProperty]
        public partial bool IsEdit { get; set; }

        [ObservableProperty]
        public partial Guid Id { get; set; } = Guid.NewGuid();

        [ObservableProperty]
        public partial string Column { get; set; } = string.Empty;

        partial void OnColumnChanged(string value)
        {
            Column = value.ToUpper();
        }

        [ObservableProperty]
        public partial int Row { get; set; } = 0;

        [ObservableProperty]
        public partial string Worksheet { get; set; } = string.Empty;

        [ObservableProperty]
        public partial ExporterAttribute? Property { get; set; }

        [ObservableProperty]
        public partial List<ExporterAttribute> Attributes { get; set; } = [];

        [ObservableProperty]
        public partial ExporterSettings? Settings { get; set; }

        [ObservableProperty]
        public partial ExporterTarget Target { get; set; }

        [ObservableProperty]
        public partial List<string> ExcelSheets { get; set; } = [];

        #endregion

        #region Constructor
        public NewExcelExporterSettingDialogViewModel(
            Action<NewExcelExporterSettingDialogViewModel> saveCommand,
            Action<NewExcelExporterSettingDialogViewModel> cancelHandler,
            List<string> excelSheets,
            ExporterTarget target,
            ExporterSettings? settings = null,
            IDialogCoordinator? dialogCoordinator = null
            ) : base(dialogCoordinator)
        {
            _dialogCoordinator = dialogCoordinator ?? MahApps.Metro.Controls.Dialogs.DialogCoordinator.Instance;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));

            ExcelSheets = excelSheets;
            if (ExcelSheets.Count > 0)
            {
                Worksheet = ExcelSheets[0];
            }

            IsEdit = settings is not null;
            try
            {
                Target = target;
                LoadSettings();
                ExporterSettings temp = settings ?? new ExporterSettings()
                {
                    Coordinates = new ExcelCoordinates() { Column = "A", Row = 1 }
                };
                if (temp is not null && IsEdit)
                {
                    Id = temp.Id; //materialInfo.Id;
                }
                Column = temp.Coordinates.Column;
                Row = temp.Coordinates.Row;
                Worksheet = temp.WorkSheetName;
                Property = temp.Attribute;

                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        void LoadSettings()
        {
            Attributes = [.. ExporterAttribute.Attributes.Where(attr => attr.Target == Target)];
            if (!IsEdit && Attributes.Count > 0)
                Property = Attributes[0];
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
    }
}
