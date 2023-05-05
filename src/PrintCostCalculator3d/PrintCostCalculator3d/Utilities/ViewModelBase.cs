using CommunityToolkit.Mvvm.ComponentModel;
using log4net;
using PrintCostCalculator3d.Models.Settings;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PrintCostCalculator3d.Utilities
{
    public partial class ViewModelBase : ObservableObject//, INotifyPropertyChanged
    {
        #region OnPropertyChanged
        /*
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
        */
        #endregion

        #region Logger
        public static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        #endregion

        #region GlobalProperties
        public SharedLicenseManager LicenseManager = SharedLicenseManager.Instance;

        [ObservableProperty]
        bool _isLicenseValid = false;

        [ObservableProperty]
        bool _isBeta = true;

        [ObservableProperty]
        bool _isInitialVisit = true;

        [ObservableProperty]
        bool _isBusy = false;

        [ObservableProperty]
        bool _isLoading = false;

        [ObservableProperty]
        bool _isSyncing = false;

        [ObservableProperty]
        bool _isLoadingCalculations = false;

        [ObservableProperty]
        bool _isLoadingPrinters = false;

        [ObservableProperty]
        bool _isLoadingMaterials = false;

        [ObservableProperty]
        bool _isLoadingMaterialTypes = false;

        [ObservableProperty]
        bool _isLoadingManufacturers = false;

        [ObservableProperty]
        bool _isLoadingWorksteps = false;

        [ObservableProperty]
        bool _isRefreshing = false;

        [ObservableProperty]
        bool _isLocked = false;

        #endregion
    }
}
