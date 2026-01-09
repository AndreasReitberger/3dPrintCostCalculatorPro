using AndreasReitberger.Print3d.SQLite.MaintenanceAdditions;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class MaintainPrinterDialogViewModel : ViewModelBase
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
        public partial Printer3d Printer { get; set; }

        [ObservableProperty]
        public partial string Category { get; set; } = string.Empty;

        [ObservableProperty]
        public partial string Description { get; set; } = string.Empty;

        [ObservableProperty]
        public partial DateTimeOffset DateTime { get; set; } = DateTimeOffset.Now;

        [ObservableProperty]
        public partial double Duration { get; set; } = 0;

        [ObservableProperty]
        public partial double AdditionalCosts { get; set; } = 0;

        #endregion

        #region Spareparts

        [ObservableProperty]
        public partial ObservableCollection<Sparepart> Spareparts { get; set; } = [];

        #endregion

        #region Constructor, LoadSettings
        public MaintainPrinterDialogViewModel(
            Action<MaintainPrinterDialogViewModel> saveCommand,
            Action<MaintainPrinterDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            Printer3d printer,
            Maintenance3d? maintenance = null
            )
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));

            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            Printer = printer;
            IsEdit = maintenance is not null;
            try
            {
                Id = maintenance?.Id ?? Guid.NewGuid();
                //LoadItem(customer ?? new Printer3d());
                if (IsEdit)
                {
                    LoadItem(maintenance);
                }
                Task.Run(OnDialogVisibleAsync);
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

        #region ICommands & Actions
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion

        #region Methods
        void LoadItem(Maintenance3d maintenance)
        {
            // Load Id if material is not null
            Description = maintenance.Description;
            Category = maintenance.Category;
            Duration = maintenance.Duration;
            DateTime = maintenance.Date;
            AdditionalCosts = maintenance.AdditionalCosts;
            Spareparts = new(maintenance.Spareparts ?? []);
        }
        #endregion

        #region LifeCycle
        async Task OnDialogVisibleAsync()
        {
            List<Printer3d> printers = await DatabaseHandler.Instance.GetPrintersWithChildrenAsync();
            await DispatchManager.UpdateUIThreadSaveAsync(() =>
            {
                Printers = [.. printers];
                //LoadItem(printer);
            });
        }
        #endregion
    }
}
