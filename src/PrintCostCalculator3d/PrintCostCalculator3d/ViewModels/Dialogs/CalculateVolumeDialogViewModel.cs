using AndreasReitberger.Print3d.Enums;
using AndreasReitberger.Print3d.SQLite;
using AndreasReitberger.Print3d.Utilities;
using CommunityToolkit.Mvvm.ComponentModel;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class CalculateVolumeDialogViewModel : ViewModelBase
    {
        #region Properties
        [ObservableProperty]
        bool isEdit;

        [ObservableProperty]
        Guid id = Guid.NewGuid();

        [ObservableProperty]
        Material3d material;
        partial void OnMaterialChanged(Material3d value) => CalculateVolume();

        [ObservableProperty]
        Unit unit = Unit.Gram;
        partial void OnUnitChanged(Unit value) => CalculateVolume();

        [ObservableProperty]
        double weight = 0;
        partial void OnWeightChanged(double value) => CalculateVolume();

        [ObservableProperty]
        double volume = 0;

        #endregion

        #region EnumCollections

        #region Units

        [ObservableProperty]
        ObservableCollection<Unit> units = new(
            Enum.GetValues(typeof(Unit)).Cast<Unit>().ToList()
            );

        #endregion

        #endregion

        #region Constructor, LoadSettings
        public CalculateVolumeDialogViewModel(
            Action<CalculateVolumeDialogViewModel> saveCommand,
            Action<CalculateVolumeDialogViewModel> cancelHandler
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsLoading = true;
            LoadSettings();
            IsLoading = false;

            Task.Run(async () => await OnDialogVisibleAsync());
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
                Materials = new(materials ?? new());
                Material = Materials?.FirstOrDefault();
            });
        }
        #endregion
    }
}
