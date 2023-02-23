using log4net;
using PrintCostCalculator3d.Models.Settings;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PrintCostCalculator3d.Utilities
{
    public abstract class ViewModelBase : INotifyPropertyChanged
    {
        #region OnPropertyChanged

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetValue<T>(ref T backingField, T value, [CallerMemberName] string propertyName = "")
        {
            if (object.Equals(backingField, value))
            {
                return false;
            }

            backingField = value;
            this.OnPropertyChanged(propertyName);
            return true;
        }
        #endregion

        #region Logger
        public static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        #endregion

        #region GlobalProperties
        public SharedLicenseManager LicenseManager = SharedLicenseManager.Instance;

        bool _isLicenseValid = false;
        public bool IsLicenseValid
        {
            get => _isLicenseValid;
            set => SetValue(ref _isLicenseValid, value);
        }

        bool _isBeta = true;
        public bool IsBeta
        {
            get => _isBeta;
            set => SetValue(ref _isBeta, value);
        }

        bool _isInitialVisit = true;
        public bool IsInitialVisit
        {
            get => _isInitialVisit;
            set => SetValue(ref _isInitialVisit, value);
        }

        bool _isBusy = false;
        public bool IsBusy
        {
            get => _isBusy;
            set => SetValue(ref _isBusy, value);
        }

        bool _isLoading = false;
        public bool IsLoading
        {
            get => _isLoading;
            set => SetValue(ref _isLoading, value);
        }

        bool _isSyncing = false;
        public bool IsSyncing
        {
            get => _isSyncing;
            set => SetValue(ref _isSyncing, value);
        }

        bool _isLoadingCalculations = false;
        public bool IsLoadingCalculations
        {
            get => _isLoadingCalculations;
            set => SetValue(ref _isLoadingCalculations, value);
        }

        bool _isLoadingPrinters = false;
        public bool IsLoadingPrinters
        {
            get => _isLoadingPrinters;
            set => SetValue(ref _isLoadingPrinters, value);
        }

        bool _isLoadingMaterials = false;
        public bool IsLoadingMaterials
        {
            get => _isLoadingMaterials;
            set => SetValue(ref _isLoadingMaterials, value);
        }

        bool _isLoadingMaterialTypes = false;
        public bool IsLoadingMaterialTypes
        {
            get => _isLoadingMaterialTypes;
            set => SetValue(ref _isLoadingMaterialTypes, value);
        }

        bool _isLoadingManufacturers = false;
        public bool IsLoadingManufacturers
        {
            get => _isLoadingManufacturers;
            set => SetValue(ref _isLoadingManufacturers, value);
        }

        bool _isLoadingWorksteps = false;
        public bool IsLoadingWorksteps
        {
            get => _isLoadingWorksteps;
            set => SetValue(ref _isLoadingWorksteps, value);
        }

        bool _isRefreshing = false;
        public bool IsRefreshing
        {
            get => _isRefreshing;
            set => SetValue(ref _isRefreshing, value);
        }

        bool _isLocked = false;
        public bool IsLocked
        {
            get => _isLocked;
            set => SetValue(ref _isLocked, value);
        }


        #endregion
    }
}
