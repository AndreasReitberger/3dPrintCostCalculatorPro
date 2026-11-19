using AndreasReitberger.Print3d.SQLite.PrinterAdditions;
using MahApps.Metro.Controls.Dialogs;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class SelectSlicerConfigViewModel : ViewModelBase
    {

        #region Properties
        [ObservableProperty]
        public partial ObservableCollection<Printer3dSlicerConfig> Configs { get; set; } = [];

        [ObservableProperty]
        public partial Printer3dSlicerConfig? SelectedConfig { get; set; }

        [ObservableProperty]
        public partial IList SelectedConfigs { get; set; } = new ArrayList();

        #endregion

        #region Constructor, LoadSettings
        public SelectSlicerConfigViewModel(
            Action<SelectSlicerConfigViewModel> saveCommand,
            Action<SelectSlicerConfigViewModel> cancelHandler
            )
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            Task.Run(OnDialogVisibleAsync);
        }
        public SelectSlicerConfigViewModel(
            Action<SelectSlicerConfigViewModel> saveCommand,
            Action<SelectSlicerConfigViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator
            ) : base(dialogCoordinator)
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
        public RelayCommand SaveCommand { get; }

        public RelayCommand CancelCommand { get; }
        #endregion

        #region LifeCycle
        async Task OnDialogVisibleAsync()
        {
            List<Printer3dSlicerConfig> configs = await DatabaseHandler.Instance.GetSlicerConfigsWithChildrenAsync();
            await DispatchManager.UpdateUIThreadSaveAsync((Action)(() =>
            {
                Configs = new(configs ?? []);
            }));
        }
        #endregion
    }
}
