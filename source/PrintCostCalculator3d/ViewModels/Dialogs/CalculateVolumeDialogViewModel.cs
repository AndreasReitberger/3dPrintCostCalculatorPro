using AndreasReitberger.Enums;
using AndreasReitberger.Models;
using AndreasReitberger.Utilities;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public class CalculateVolumeDialogViewModel : ViewModelBase
    {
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
                if (_id == value) return;
                _id = value;
                OnPropertyChanged();
            }
        }

        Material3d _material;
        public Material3d Material
        {
            get => _material;
            set
            {
                if (_material == value) return;
                _material = value;
                CalculateVolume();
                OnPropertyChanged();
            }
        }

        Unit _unit = Unit.g;
        public Unit Unit
        {
            get => _unit;
            set
            {
                if (_unit == value) return;
                _unit = value;
                CalculateVolume();
                OnPropertyChanged();
            }
        }

        double _weight = 0;
        public double Weight
        {
            get => _weight;
            set
            {
                if (_weight == value) return;
                _weight = value;
                CalculateVolume();
                OnPropertyChanged();
            }
        }

        double _volume = 0;
        public double Volume
        {
            get => _volume;
            set
            {
                if (_volume == value) return;
                _volume = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #region Materials
        ObservableCollection<Material3d> _materials = new();
        public ObservableCollection<Material3d> Materials 
        {
            get => _materials;
            set
            {
                if (_materials == value) return;
                _materials = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #region EnumCollections

        #region Units
        ObservableCollection<Unit> _units = new(
            Enum.GetValues(typeof(Unit)).Cast<Unit>().ToList()
            );
        public ObservableCollection<Unit> Units
        {
            get => _units;
            set
            {
                if (_units == value) return;
                _units = value;
                OnPropertyChanged();
            }
        }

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
