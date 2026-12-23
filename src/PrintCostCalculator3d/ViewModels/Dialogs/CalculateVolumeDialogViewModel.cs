using AndreasReitberger.Print3d.Core.Utilities;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class CalculateVolumeDialogViewModel : ViewModelBase
    {
        #region Properties
        [ObservableProperty]
        public partial bool IsEdit { get; set; }

        [ObservableProperty]
        public partial Guid Id { get; set; } = Guid.NewGuid();

        [ObservableProperty]
        public partial Material3d Material { get; set; }
        partial void OnMaterialChanged(Material3d value) => CalculateVolume();

        [ObservableProperty]
        public partial Unit Unit { get; set; } = Unit.Gram;
        partial void OnUnitChanged(Unit value) => CalculateVolume();

        [ObservableProperty]
        public partial double Weight { get; set; } = 0;
        partial void OnWeightChanged(double value) => CalculateVolume();

        [ObservableProperty]
        public partial double Volume { get; set; } = 0;

        #endregion

        #region Constructor, LoadSettings
        public CalculateVolumeDialogViewModel(
            Action<CalculateVolumeDialogViewModel> saveCommand,
            Action<CalculateVolumeDialogViewModel> cancelHandler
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
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region ICommands & Actions
        public RelayCommand SaveCommand { get; }

        public RelayCommand CancelCommand { get; }

        #endregion

        #region Methods
        void CalculateVolume()
        {
            if (Material == null)
                Volume = 0;
            else
            {
                Volume = Weight / Material.Density * UnitFactor.GetUnitFactor(Unit);
            }
        }
        #endregion

        #region LifeCycle
        async Task OnDialogVisibleAsync()
        {
            List<Material3d> materials = await DatabaseHandler.Instance.GetMaterialsWithChildrenAsync();
            await DispatchManager.UpdateUIThreadSaveAsync(() =>
            {
                Materials = new(materials ?? []);
                Material = Materials?.FirstOrDefault();
            });
        }
        #endregion
    }
}
