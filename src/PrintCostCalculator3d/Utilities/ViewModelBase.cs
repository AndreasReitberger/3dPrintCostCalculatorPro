using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using CommunityToolkit.Mvvm.Input;
using log4net;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.RemoteConfig;
using PrintCostCalculator3d.Models.Presets;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Models.Singleton;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.Utilities
{
    [SupportedOSPlatform("windows")]
    public partial class ViewModelBase : ObservableObject//, INotifyPropertyChanged
    {
        #region Dialog
        [ObservableProperty]
        public partial IDialogCoordinator? DialogCoordinator { get; set; }

        #endregion

        #region OnPropertyChanged
        /**/
#if !NET6_0_OR_GREATER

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
#endif
        #endregion

        #region Logger
        public static readonly ILog logger = LogManager.GetLogger(typeof(ViewModelBase));
        #endregion

        #region Global Properties
#if !OpenSource
        public SharedLicenseManager LicenseManager = SharedLicenseManager.Instance;
#endif
        [ObservableProperty]
        public partial bool IsLicenseValid { get; set; } = false;

        [ObservableProperty]
        public partial bool IsBeta { get; set; } = true;

        [ObservableProperty]
        public partial bool IsInitialVisit { get; set; } = true;

        [ObservableProperty]
        public partial bool IsBusy { get; set; } = false;

        [ObservableProperty]
        public partial int IsBusyCounter { get; set; } = 0;
        partial void OnIsBusyCounterChanged(int value)
        {
            // Avoid negative values
            if (value < 0) IsBusyCounter = 0;
            IsBusy = value > 0;
        }

        [ObservableProperty]
        public partial bool IsLoading { get; set; } = false;

        [ObservableProperty]
        public partial bool IsSyncing { get; set; } = false;

        [ObservableProperty]
        public partial bool IsLoadingCalculations { get; set; } = false;

        [ObservableProperty]
        public partial bool IsLoadingPrinters { get; set; } = false;

        [ObservableProperty]
        public partial bool IsLoadingMaterials { get; set; } = false;

        [ObservableProperty]
        public partial bool IsLoadingMaterialTypes { get; set; } = false;

        [ObservableProperty]
        public partial bool IsLoadingManufacturers { get; set; } = false;

        [ObservableProperty]
        public partial bool IsLoadingWorksteps { get; set; } = false;

        [ObservableProperty]
        public partial bool IsRefreshing { get; set; } = false;

        [ObservableProperty]
        public partial bool IsLocked { get; set; } = false;

        #endregion

        [ObservableProperty]
        public partial AppRemoteConfig? RemoteConfig { get; set; }

        #region Collections

        [ObservableProperty]
        public partial ObservableCollection<Calculation3dEnhanced> Calculations { get; set; } = [];

        [ObservableProperty]
        public partial ObservableCollection<Customer3d> Customers { get; set; } = [];

        [ObservableProperty]
        public partial ObservableCollection<Manufacturer> Manufacturers { get; set; } = [];

        [ObservableProperty]
        public partial ObservableCollection<Printer3d> Printers { get; set; } = [];

        [ObservableProperty]
        public partial ObservableCollection<Material3d> Materials { get; set; } = [];

        [ObservableProperty]
        public partial ObservableCollection<Material3dType> MaterialTypes { get; set; } = [];

        [ObservableProperty]
        public partial ObservableCollection<Workstep> Worksteps { get; set; } = [];

        [ObservableProperty]
        public partial ObservableCollection<WorkstepCategory> WorkstepCategories { get; set; } = [];

        [ObservableProperty]
        public partial ObservableCollection<HourlyMachineRate> HourlyMachineRates { get; set; } = [];

        [ObservableProperty]
        public partial ObservableCollection<File3d> Files { get; set; } = [];

        [ObservableProperty]
        public partial ObservableCollection<Calculation3dProfile> CalculationProfiles { get; set; } = [];

        [ObservableProperty]
        public partial ObservableCollection<Item3d> Items { get; set; } = [];

        [ObservableProperty]
        public partial ObservableCollection<File3d> CalculationFiles { get; set; } = [];

        [ObservableProperty]
        public partial ObservableCollection<Maintenance3d> Maintenances { get; set; } = [];

        [ObservableProperty]
        public partial ObservableCollection<CustomAddition> CustomAdditions { get; set; } = [];
        #endregion

        #region EnumCollections

        #region CalculationTypes

        [ObservableProperty]
        public partial ObservableCollection<CustomAdditionCalculationType> CustomAdditionCalculationTypes { get; set; } = new(
            Enum.GetValues(typeof(CustomAdditionCalculationType)).Cast<CustomAdditionCalculationType>().ToList()
            );

        #endregion

        #region PrinterTypes

        [ObservableProperty]
        public partial ObservableCollection<Printer3dType> PrinterTypes { get; set; } = new(
            Enum.GetValues(typeof(Printer3dType)).Cast<Printer3dType>().ToList()
            );

        #endregion

        #region MaterialFamilies
        [ObservableProperty]
        public partial ObservableCollection<Material3dFamily> MaterialFamilies { get; set; } = new(
            Enum.GetValues(typeof(Material3dFamily)).Cast<Material3dFamily>().ToList()
            );
        #endregion

        #region WorkstepTypes
        [ObservableProperty]
        public partial ObservableCollection<WorkstepType> WorkstepTypes { get; set; } = new(
            Enum.GetValues(typeof(WorkstepType)).Cast<WorkstepType>().ToList()
            );

        [ObservableProperty]
        public partial ObservableCollection<CalculationType> CalculationTypes { get; set; } = new(
            Enum.GetValues(typeof(CalculationType)).Cast<CalculationType>().ToList()
            );
        #endregion

        #region Procedures

        [ObservableProperty]
        public partial ObservableCollection<Material3dFamily> Procedures { get; set; } = new(
            Enum.GetValues(typeof(Material3dFamily)).Cast<Material3dFamily>().ToList()
            );

        #endregion

        #region Units

        [ObservableProperty]
        public partial ObservableCollection<Unit> Units { get; set; } = new(Enum.GetValues(typeof(Unit)).Cast<Unit>().ToList());

        #endregion

        #endregion

        #region Defaults

        [ObservableProperty]
        public partial ObservableCollection<Material3d> DefaultMaterials { get; set; } = [];

        [ObservableProperty]
        public partial ObservableCollection<Material3dType> DefaultMaterialTypes { get; set; } = [];

        [ObservableProperty]
        public partial ObservableCollection<Printer3d> DefaultPrinters { get; set; } = [];

        [ObservableProperty]
        public partial ObservableCollection<Manufacturer> DefaultManufacturers { get; set; } = [];
        #endregion

        #region Ctor
        public ViewModelBase()
        {
            DialogCoordinator ??= MahApps.Metro.Controls.Dialogs.DialogCoordinator.Instance;
        }
        public ViewModelBase(IDialogCoordinator dialogCoordinator) : this()
        {
            DialogCoordinator = dialogCoordinator;
        }

        #endregion

        #region Commands

        #region Database
        // The dispatcher serializes the loading guard and all binding changes.
        private Task LoadCollectionAsync<T>(Func<Task<List<T>>> read, Action<ObservableCollection<T>> publish,
            Action? afterLoad, bool showError, Func<bool>? isLoading = null, Action<bool>? setLoading = null)
            => DispatchManager.UpdateUIThreadSaveAsync(async () =>
            {
                if (isLoading?.Invoke() == true)
                    return;

                try
                {
                    setLoading?.Invoke(true);
                    IsBusyCounter++;
                    var items = await Task.Run(async () => new ObservableCollection<T>(await read().ConfigureAwait(false)));
                    publish(items);
                    afterLoad?.Invoke();
                }
                catch (Exception exc)
                {
                    LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                    EventManager.Instance.LogError(exc);
                    if (showError && DialogCoordinator != null)
                        await DialogCoordinator.ShowMessageAsync(this, Strings.DialogExceptionHeadline,
                            string.Format(Strings.DialogExceptionFormatedContent, exc.Message));
                }
                finally
                {
                    setLoading?.Invoke(false);
                    IsBusyCounter--;
                }
            });

        [RelayCommand]
        protected Task LoadPrinters() => RefreshPrintersAsync();

        protected Task RefreshPrintersAsync(Action? afterLoad = null, bool showError = false) =>
            LoadCollectionAsync(() => DatabaseHandler.Instance.GetPrintersWithChildrenAsync(),
                items => Printers = items, afterLoad, showError,
                () => IsLoadingPrinters, value => IsLoadingPrinters = value);

        [RelayCommand]
        protected Task LoadMaterials() => RefreshMaterialsAsync();

        protected Task RefreshMaterialsAsync(Action? afterLoad = null, bool showError = false) =>
            LoadCollectionAsync(() => DatabaseHandler.Instance.GetMaterialsWithChildrenAsync(),
                items => Materials = items, afterLoad, showError,
                () => IsLoadingMaterials, value => IsLoadingMaterials = value);

        [RelayCommand]
        protected Task LoadCustomers() => RefreshCustomersAsync();

        protected Task RefreshCustomersAsync(Action? afterLoad = null, bool showError = false) =>
            LoadCollectionAsync(() => DatabaseHandler.Instance.GetCustomersWithChildrenAsync(),
                items => Customers = items, afterLoad, showError);

        [RelayCommand]
        protected Task LoadCustomAdditions() => RefreshCustomAdditionsAsync();

        protected Task RefreshCustomAdditionsAsync(Action? afterLoad = null, bool showError = false) =>
            LoadCollectionAsync(() => DatabaseHandler.Instance.GetCustomAdditionsWithChildrenAsync(),
                items => CustomAdditions = items, afterLoad, showError);

        [RelayCommand]
        protected Task LoadWorksteps() => RefreshWorkstepsAsync();

        protected Task RefreshWorkstepsAsync(Action? afterLoad = null, bool showError = false) =>
            LoadCollectionAsync(() => DatabaseHandler.Instance.GetWorkstepsWithChildrenAsync(),
                items => Worksteps = items, afterLoad, showError,
                () => IsLoadingWorksteps, value => IsLoadingWorksteps = value);

        [RelayCommand]
        protected Task LoadCalculations() => RefreshCalculationsAsync();

        protected Task RefreshCalculationsAsync(Action? afterLoad = null, bool showError = false) =>
            LoadCollectionAsync(() => DatabaseHandler.Instance.GetCalculationsWithChildrenAsync(),
                items => Calculations = items, afterLoad, showError,
                () => IsLoadingCalculations, value => IsLoadingCalculations = value);

        [RelayCommand]
        protected Task LoadCalculationProfiles() => RefreshCalculationProfilesAsync();

        protected Task RefreshCalculationProfilesAsync(Action? afterLoad = null, bool showError = false) =>
            LoadCollectionAsync(() => DatabaseHandler.Instance.GetCalculationProfilesWithChildrenAsync(),
                items => CalculationProfiles = items, afterLoad, showError);
        #endregion

        #region Pro Version
        [RelayCommand]
        protected Task GoPro() => DialogCoordinator?.ShowMessageAsync(this, "", "");
#if OpenSource
#else
        ConfirmExternalUriHelper.OpenExternalUriAsync(GlobalStaticConfiguration.GoProUri, this, DialogCoordinator);
#endif
        #endregion

        #region GoToSettings
        [RelayCommand]
        protected static void OpenSettings() => EventSystem.RedirectToSettings(SettingsViewName.Settings);

        #endregion

        #endregion

        #region Methods

        #region DataLoading

        protected async Task LoadLocalPresetsAsync()
        {
            try
            {
                PresetCatalog catalog = await PresetCatalogService.Instance.LoadLocalAsync();
                AppData.DefaultManufacturers = [.. catalog.Manufacturers];
                AppData.DefaultMaterialTypes = [.. GlobalStaticConfiguration.DefaultMaterialTypes];
                AppData.DefaultPrinters = [.. catalog.Printers];
                AppData.DefaultMaterials = [.. catalog.Materials];

                AppData.LastRefresh = DateTime.Now;
                AppData.DataChanged = false;
                UpdateFromInstanceData();
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        /// <summary>
        /// Refreshes the bound collections from local application data.
        /// Important: This must run on the UIThread!
        /// </summary>
        protected void UpdateFromInstanceData()
        {
            try
            {
                // Check StocksWatchApp for an example here
                IsLoading = true;
                Calculations = new(AppData.Calculations ?? []);
                Manufacturers = new(AppData.Manufacturers ?? []);
                Printers = new(AppData.Printers ?? []);
                Materials = new(AppData.Materials ?? []);
                MaterialTypes = new(AppData.MaterialTypes ?? []);
                Customers = new(AppData.Customers ?? []);
                HourlyMachineRates = new(AppData.HourlyMachineRates ?? []);
                Worksteps = new(AppData.Worksteps ?? []);
                WorkstepCategories = new(AppData.WorkstepCategories ?? []);
                CalculationProfiles = new(AppData.CalculationProfiles ?? []);
                Files = new(AppData.Files ?? []);
                Items = new(AppData.Items ?? []);

                // Defaults
                DefaultManufacturers = AppData.DefaultManufacturers;
                DefaultMaterialTypes = AppData.DefaultMaterialTypes;
                DefaultMaterials = AppData.DefaultMaterials;
                DefaultPrinters = AppData.DefaultPrinters;
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            IsLoading = false;
        }
        #endregion

        #endregion
    }
}
