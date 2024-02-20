using AndreasReitberger.Print3d.SQLite.MaintenanceAdditions;
using CommunityToolkit.Mvvm.ComponentModel;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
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
        bool isEdit;

        [ObservableProperty]
        Guid id = Guid.NewGuid();

        [ObservableProperty]
        Printer3d printer;

        [ObservableProperty]
        string category = string.Empty;

        [ObservableProperty]
        string description = string.Empty;

        [ObservableProperty]
        DateTimeOffset dateTime = DateTimeOffset.Now;

        [ObservableProperty]
        double duration = 0;

        [ObservableProperty]
        double additionalCosts = 0;

        #endregion

        #region Spareparts

        [ObservableProperty]
        ObservableCollection<Sparepart> spareparts = [];

        #endregion

        #region Constructor, LoadSettings
        public MaintainPrinterDialogViewModel(
            Action<MaintainPrinterDialogViewModel> saveCommand,
            Action<MaintainPrinterDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            Printer3d printer,
            Maintenance3d maintenance = null
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsLoading = true;
            LoadSettings();
            IsLoading = false;

            Printer = printer;
            IsEdit = maintenance != null;
            try
            {
                Id = maintenance?.Id ?? Guid.NewGuid();
                //LoadItem(customer ?? new Printer3d());
                if (IsEdit)
                {
                    LoadItem(maintenance);
                }
                Task.Run(async () => await OnDialogVisibleAsync());
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, this.GetType().Name));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        void LoadSettings()
        {

        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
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
            Spareparts = new(maintenance.Spareparts ?? new());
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
