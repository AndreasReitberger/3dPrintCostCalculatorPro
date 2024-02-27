#define FirebaseAuth
using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using CommunityToolkit.Mvvm.Input;
using Firebase.Auth;
using log4net;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Firebase;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Models.Singleton;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Application = System.Windows.Application;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.Utilities
{
#if NET6_0_OR_GREATER
    [SupportedOSPlatform("windows")]
    public partial class ViewModelBase : ObservableObject//, INotifyPropertyChanged
#else
    public partial class ViewModelBase : INotifyPropertyChanged
#endif
    {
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
        public static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        #endregion

        #region Global Properties
        public SharedLicenseManager LicenseManager = SharedLicenseManager.Instance;
#if NET6_0_OR_GREATER
        [ObservableProperty]
        bool isLicenseValid = false;

        [ObservableProperty]
        bool isBeta = true;

        [ObservableProperty]
        bool isInitialVisit = true;

        [ObservableProperty]
        bool isBusy = false;

        [ObservableProperty]
        int isBusyCounter = 0;
        partial void OnIsBusyCounterChanged(int value)
        {
            // Avoid negative values
            if (value < 0) IsBusyCounter = 0;
            IsBusy = value > 0;
        }

        [ObservableProperty]
        bool isLoading = false;

        [ObservableProperty]
        bool isSyncing = false;

        [ObservableProperty]
        bool isLoadingCalculations = false;

        [ObservableProperty]
        bool isLoadingPrinters = false;

        [ObservableProperty]
        bool isLoadingMaterials = false;

        [ObservableProperty]
        bool isLoadingMaterialTypes = false;

        [ObservableProperty]
        bool isLoadingManufacturers = false;

        [ObservableProperty]
        bool isLoadingWorksteps = false;

        [ObservableProperty]
        bool isRefreshing = false;

        [ObservableProperty]
        bool isLocked = false;
#else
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
#endif
        #endregion

        #region Accounts

        [ObservableProperty]
        bool isLoggedIn = false;
        #endregion

        #region Firebase
        [ObservableProperty]
        FirebaseRemoteConfig? remoteConfig;
        partial void OnRemoteConfigChanged(FirebaseRemoteConfig? value)
        {
            if (value is not null && !string.IsNullOrEmpty(value.LicenseServerUri))
            {
                //SharedLicenseManager.Instance = new(value.LicenseServerUri);
            }
        }

        [ObservableProperty]
        bool isLoadingFirebase = false;

        [ObservableProperty]
        bool isLoadingData = false;

        [ObservableProperty]
        UserCredential? currentUser;
        partial void OnCurrentUserChanged(UserCredential? value)
        {
            IsLoggedIn = value?.OperationType == OperationType.SignIn && value?.User is not null;
        }
        #endregion

        #region Collections

        [ObservableProperty]
        protected ObservableCollection<Calculation3d> calculations = [];
        partial void OnCalculationsChanged(ObservableCollection<Calculation3d> value)
        {
#if FirebaseAuth
            //if(!IsDataSyncing() && (!newValue?.Equals(oldValue) ?? true))
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateCalculationsAsync(value?.ToList());
#endif
        }

        [ObservableProperty]
        protected ObservableCollection<Customer3d> customers = [];
        partial void OnCustomersChanged(ObservableCollection<Customer3d> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateCustomersAsync(value?.ToList());
#endif
        }

        [ObservableProperty]
        protected ObservableCollection<Manufacturer> manufacturers = [];
        partial void OnManufacturersChanged(ObservableCollection<Manufacturer> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateManufacturersAsync(value?.ToList());
#endif
        }

        [ObservableProperty]
        protected ObservableCollection<Printer3d> printers = [];
        partial void OnPrintersChanged(ObservableCollection<Printer3d> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdatePrintersAsync(value?.ToList());
#endif
        }

        [ObservableProperty]
        protected ObservableCollection<Material3d> materials = [];
        partial void OnMaterialsChanged(ObservableCollection<Material3d> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateMaterialsAsync(value?.ToList());
#endif
        }

        [ObservableProperty]
        protected ObservableCollection<Material3dType> materialTypes = [];
        partial void OnMaterialTypesChanged(ObservableCollection<Material3dType> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateMaterialTypesAsync(value?.ToList());
#endif
        }

        [ObservableProperty]
        protected ObservableCollection<Workstep> worksteps = [];
        partial void OnWorkstepsChanged(ObservableCollection<Workstep> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateWorkstepsAsync(value?.ToList());
#endif
        }

        [ObservableProperty]
        protected ObservableCollection<WorkstepCategory> workstepCategories = [];
        partial void OnWorkstepCategoriesChanged(ObservableCollection<WorkstepCategory> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateWorkstepCategoriesAsync(value?.ToList());
#endif
        }

        [ObservableProperty]
        protected ObservableCollection<HourlyMachineRate> hourlyMachineRates = [];
        partial void OnHourlyMachineRatesChanged(ObservableCollection<HourlyMachineRate> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateHourlyMachineRatesAsync(value?.ToList());
#endif
        }

        [ObservableProperty]
        protected ObservableCollection<File3d> files = [];
        partial void OnFilesChanged(ObservableCollection<File3d> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateFilesAsync(value?.ToList());
#endif
        }

        [ObservableProperty]
        protected ObservableCollection<Calculation3dProfile> calculationProfiles = [];
        partial void OnCalculationProfilesChanged(ObservableCollection<Calculation3dProfile> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateCalculationProfilesAsync(value?.ToList());
#endif
        }

        [ObservableProperty]
        protected ObservableCollection<Item3d> items = [];
        partial void OnItemsChanged(ObservableCollection<Item3d> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateItemsAsync(value?.ToList());
#endif
        }

        [ObservableProperty]
        protected ObservableCollection<File3d> calculationFiles = [];

        [ObservableProperty]
        protected ObservableCollection<Maintenance3d> maintenances = [];

        [ObservableProperty]
        protected ObservableCollection<CustomAddition> customAdditions = [];
        #endregion

        #region EnumCollections

        #region CalculationTypes

        [ObservableProperty]
        protected ObservableCollection<CustomAdditionCalculationType> calculationTypes = new(
            Enum.GetValues(typeof(CustomAdditionCalculationType)).Cast<CustomAdditionCalculationType>().ToList()
            );

        #endregion

        #region PrinterTypes

        [ObservableProperty]
        protected ObservableCollection<Printer3dType> printerTypes = new(
            Enum.GetValues(typeof(Printer3dType)).Cast<Printer3dType>().ToList()
            );

        #endregion

        #region MaterialFamilies
        [ObservableProperty]
        ObservableCollection<Material3dFamily> materialFamilies = new(
            Enum.GetValues(typeof(Material3dFamily)).Cast<Material3dFamily>().ToList()
            );
        #endregion

        #region WorkstepTypes
        [ObservableProperty]
        ObservableCollection<WorkstepType> workstepTypes = new(
            Enum.GetValues(typeof(WorkstepType)).Cast<WorkstepType>().ToList()
            );

        #endregion

        #region Procedures

        [ObservableProperty]
        protected ObservableCollection<Material3dFamily> procedures = new(
            Enum.GetValues(typeof(Material3dFamily)).Cast<Material3dFamily>().ToList()
            );

        #endregion

        #region Units

        [ObservableProperty]
        protected ObservableCollection<Unit> units = new(Enum.GetValues(typeof(Unit)).Cast<Unit>().ToList());

        #endregion

        #endregion

        #region Defaults

        [ObservableProperty]
        protected ObservableCollection<Material3d> defaultMaterials = [];

        [ObservableProperty]
        protected ObservableCollection<Material3dType> defaultMaterialTypes = [];

        [ObservableProperty]
        protected ObservableCollection<Printer3d> defaultPrinters = [];

        [ObservableProperty]
        protected ObservableCollection<Manufacturer> defaultManufacturers = [];
        #endregion

        #region Ctor
        public ViewModelBase()
        {
            InitializeFirebase();
        }

        protected void InitializeFirebase()
        {
            //FirebaseHandler.Instance = new();
            //FirebaseHandler.Instance ??= new();
            if (FirebaseHandler.Instance?.Config == null)
                FirebaseHandler.Instance?.UseDefaultConfig();

            FirebaseHandler.Instance.CurrentUserChanged += Instance_CurrentUserChanged;
            FirebaseHandler.Instance.UserDataChanged += Instance_UserDataChanged;
            IsLoggedIn = FirebaseHandler.Instance.CurrentUser is not null;
            CurrentUser = FirebaseHandler.Instance.CurrentUser;
        }

        protected void Instance_CurrentUserChanged(object? sender, EventArgs e)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (e is CurrentUserChangedEventArgs args)
                {
                    CurrentUser = args.User;
                    IsLoggedIn = args.LoggedIn;
                }
            });
        }

        protected void Instance_UserDataChanged(object? sender, EventArgs e)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (e is UserDataChangedEventArgs args)
                {
                    /*
                    LoadSettings();
                    */

                    /*
                    // Make sure to update the theme on remote changes
                    ThemeManager.Instance.ApplyTheme(Darkmode ? AppTheme.Dark : AppTheme.Light, Application.Current);
                    if (!string.IsNullOrEmpty(HexCode))
                    {
                        ThemeManager.Instance.UpdatePrimaryThemeColor(ThemeManager.Instance.FindThemeOrDefault(HexCode), Application.Current);
                        ThemeManager.Instance.UpdatePlatformThemeColor(ThemeManager.Instance.FindThemeOrDefault(HexCode));
                    }
                    // Make sure to update the language on remote changes
                    if (!string.IsNullOrEmpty(CultureCode) && CurrentLanguage?.Code != CultureCode)
                    {
                        CurrentLanguage = Languages?.FirstOrDefault(cc => cc.Code == CultureCode) ?? Languages.FirstOrDefault(cc => cc.Code == "en-US");
                        if (CurrentLanguage is not null)
                        {
                            LocalizationManager.Instance.Change(CurrentLanguage);
                            RestartRequired = true;
                        }
                    }
                    */
                }
            });
        }
        #endregion

        #region Destructor

        ~ViewModelBase()
        {
            FirebaseHandler.Instance.CurrentUserChanged -= Instance_CurrentUserChanged;
            FirebaseHandler.Instance.UserDataChanged -= Instance_UserDataChanged;
        }
        #endregion

        #region Commands

        #region Database
        [RelayCommand]
        protected async Task LoadPrinters()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingPrinters)
                    return;
                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateINewTaskAsync(() => IsLoadingPrinters = true);
                    List<Printer3d> printers = await DatabaseHandler.Instance.GetPrintersWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Printers = new ObservableCollection<Printer3d>(printers) ?? new();
                        IsLoadingPrinters = false;
                    });
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        [RelayCommand]
        protected async Task LoadMaterials()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingMaterials)
                    return;
                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateINewTaskAsync(() => IsLoadingMaterials = true);
                    List<Material3d> materials = await DatabaseHandler.Instance.GetMaterialsWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Materials = new ObservableCollection<Material3d>(materials) ?? new();
                        //CreateMaterialViewInfos();
                        IsLoadingMaterials = false;
                    });
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        [RelayCommand]
        protected async Task LoadCustomers()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    List<Customer3d> customers = await DatabaseHandler.Instance.GetCustomersWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Customers = new ObservableCollection<Customer3d>(customers) ?? new();
                        //CreateViewInfos();
                    });
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        [RelayCommand]
        protected async Task LoadCustomAdditions()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    List<CustomAddition> customAdditions = await DatabaseHandler.Instance.GetCustomAdditionsWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        CustomAdditions = new ObservableCollection<CustomAddition>(customAdditions) ?? new();
                        //CustomAdditions.CollectionChanged += CustomAdditions_CollectionChanged;
                    });
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        [RelayCommand]
        protected async Task LoadWorksteps()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingWorksteps)
                    return;
                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateINewTaskAsync(() => IsLoadingWorksteps = true);
                    List<Workstep> worksteps = await DatabaseHandler.Instance.GetWorkstepsWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Worksteps = new ObservableCollection<Workstep>(worksteps) ?? new();
                        //CreateWorkstepViewInfos();
                        IsLoadingWorksteps = false;
                    });
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        [RelayCommand]
        protected async Task LoadCalculations()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingCalculations)
                    return;
                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingCalculations = true);
                    List<Calculation3d> calculations = await DatabaseHandler.Instance.GetCalculationsWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Calculations = new ObservableCollection<Calculation3d>(calculations) ?? new();
                        //CreateCalculationViewInfos();
                        IsLoadingCalculations = false;
                    });
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        [RelayCommand]
        protected async Task LoadCalculationProfiles()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    List<Calculation3dProfile> profiles = await DatabaseHandler.Instance.GetCalculationProfilesWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        CalculationProfiles = new ObservableCollection<Calculation3dProfile>(profiles) ?? new();
                        /*
                        if (CalculationProfile == null)
                        {
                            CalculationProfile = CalculationProfiles?.FirstOrDefault();
                        }
                        */
                    });
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }
        #endregion

        #region Firebase

        [RelayCommand]
        protected async Task LoadDataFromFirebase()
        {
            try
            {
                Application.Current.Dispatcher.Invoke(() => IsBusyCounter++);
                if (IsLoadingFirebase)
                    return;
                await DispatchManager.UpdateINewTaskAsync(() => IsLoadingFirebase = true);
                if (!Application.Current.Dispatcher.Thread.IsBackground)
                {
                    // Only load in a new task if it's the MainThread.
                    await Task.Run(OnLoadDataFromFirebaseAsync);
                }
                else
                {
                    await OnLoadDataFromFirebaseAsync();
                }
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            Application.Current.Dispatcher.Invoke(() =>
            {
                IsLoadingFirebase = false;
                IsBusyCounter--;
            });
        }

        #region FirebaseAuth


        [RelayCommand]
        protected void LogoutFirebase()
        {
            try
            {
                if (IsLoggedIn)
                {
                    FirebaseHandler.Instance.Logout();

                    // Clear saved credentials
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Firebase_Username, string.Empty);
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Firebase_Password, string.Empty);

                    Application.Current.Dispatcher.Invoke(() => IsLoggedIn = false);
                }
            }
            catch (Exception exc)
            {
                //Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #endregion

        #endregion

        #region Methods

        #region DataLoading

        protected bool IsDataSyncing() => IsLoading || IsLoadingData || IsLoadingFirebase;

        protected async Task OnLoadDataFromFirebaseAsync()
        {
            try
            {
                Application.Current.Dispatcher.Invoke(() => IsLoadingFirebase = true);
                //AppData.Calculations = await DatabaseHandler.Instance.GetCalculationsWithChildrenAsync();
                AppData.DefaultManufacturers = await FirebaseHandler.Instance.GetDefaultManufacturersAsync();
                AppData.DefaultMaterialTypes = await FirebaseHandler.Instance.GetDefaultMaterialTypesAsync();
                AppData.DefaultPrinters = await FirebaseHandler.Instance.GetDefaultPrintersAsync();
                AppData.DefaultMaterials = await FirebaseHandler.Instance.GetDefaultMaterialsAsync();

                if (IsLoggedIn && !CurrentUser.User.IsAnonymous)
                {
                    // Sync data if there is a mismatch between local and cloud data
                    if (await FirebaseHandler.Instance.GetPrintersAsync() is var printers && printers?.Count > 0)
                        AppData.Printers = printers;
                    else if (AppData.Printers?.Count > 0)
                        await FirebaseHandler.Instance.AddOrUpdatePrintersAsync(AppData.Printers);

                    if (await FirebaseHandler.Instance.GetMaterialsAsync() is var materials && materials?.Count > 0)
                        AppData.Materials = materials;
                    else if (AppData.Materials?.Count > 0)
                        await FirebaseHandler.Instance.AddOrUpdateMaterialsAsync(AppData.Materials);

                    if (await FirebaseHandler.Instance.GetMaterialTypesAsync() is var materialTypes && materialTypes?.Count > 0)
                        AppData.MaterialTypes = materialTypes;
                    else if (AppData.MaterialTypes?.Count > 0)
                        await FirebaseHandler.Instance.AddOrUpdateMaterialTypesAsync(AppData.MaterialTypes);

                    if (await FirebaseHandler.Instance.GetManufacturersAsync() is var manufacturers && manufacturers?.Count > 0)
                        AppData.Manufacturers = manufacturers;
                    else if (AppData.Manufacturers?.Count > 0)
                        await FirebaseHandler.Instance.AddOrUpdateManufacturersAsync(AppData.Manufacturers);

                    if (await FirebaseHandler.Instance.GetCustomersAsync() is var customers && customers?.Count > 0)
                        AppData.Customers = customers;
                    else if (AppData.Customers?.Count > 0)
                        await FirebaseHandler.Instance.AddOrUpdateCustomersAsync(AppData.Customers);

                    if (await FirebaseHandler.Instance.GetCalculationsAsync() is var calculations && calculations?.Count > 0)
                        AppData.Calculations = calculations;
                    else if (AppData.Calculations?.Count > 0)
                        await FirebaseHandler.Instance.AddOrUpdateCalculationsAsync(AppData.Calculations);

                    if (await FirebaseHandler.Instance.GetWorkstepsAsync() is var worksteps && worksteps?.Count > 0)
                        AppData.Worksteps = worksteps;
                    else if (AppData.Worksteps?.Count > 0)
                        await FirebaseHandler.Instance.AddOrUpdateWorkstepsAsync(AppData.Worksteps);

                    if (await FirebaseHandler.Instance.GetWorkstepCategoriesAsync() is var workstepsCategories && workstepsCategories?.Count > 0)
                        AppData.WorkstepCategories = workstepsCategories;
                    else if (AppData.WorkstepCategories?.Count > 0)
                        await FirebaseHandler.Instance.AddOrUpdateWorkstepCategoriesAsync(AppData.WorkstepCategories);

                    if (await FirebaseHandler.Instance.GetHourlyMachineRatesAsync() is var hourlyMachineRates && hourlyMachineRates?.Count > 0)
                        AppData.HourlyMachineRates = hourlyMachineRates;
                    else if (AppData.HourlyMachineRates?.Count > 0)
                        await FirebaseHandler.Instance.AddOrUpdateHourlyMachineRatesAsync(AppData.HourlyMachineRates);

                    if (await FirebaseHandler.Instance.GetFilesAsync() is var files && files?.Count > 0)
                        AppData.Files = files;
                    else if (AppData.Files?.Count > 0)
                        await FirebaseHandler.Instance.AddOrUpdateFilesAsync(AppData.Files);

                    if (await FirebaseHandler.Instance.GetCalculationProfilesAsync() is var profiles && profiles?.Count > 0)
                        AppData.CalculationProfiles = profiles;
                    else if (AppData.CalculationProfiles?.Count > 0)
                        await FirebaseHandler.Instance.AddOrUpdateCalculationProfilesAsync(AppData.CalculationProfiles);

                    if (await FirebaseHandler.Instance.GetItemsAsync() is var items && items?.Count > 0)
                        AppData.Items = items;
                    else if (AppData.Items?.Count > 0)
                        await FirebaseHandler.Instance.AddOrUpdateItemsAsync(AppData.Items);
                }
                AppData.LastRefresh = DateTime.Now;
                AppData.DataChanged = false;
                try
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        UpdateFromInstanceData();
                        IsLoadingFirebase = false;
                    });
                }
                catch (Exception exc)
                {
                    // Log error
                    LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                    EventManager.Instance.LogError(exc);
                }
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        /// <summary>
        /// Updates the needed information from the RepetierClient.Instance.
        /// Important: This must run on the UIThread!
        /// </summary>
        protected void UpdateFromInstanceData()
        {
            try
            {
                // Check StocksWatchApp for an example here
                IsLoading = true;
                Calculations = new(AppData.Calculations ?? new());
                Manufacturers = new(AppData.Manufacturers ?? new());
                Printers = new(AppData.Printers ?? new());
                Materials = new(AppData.Materials ?? new());
                MaterialTypes = new(AppData.MaterialTypes ?? new());
                Customers = new(AppData.Customers ?? new());
                HourlyMachineRates = new(AppData.HourlyMachineRates ?? new());
                Worksteps = new(AppData.Worksteps ?? new());
                WorkstepCategories = new(AppData.WorkstepCategories ?? new());
                CalculationProfiles = new(AppData.CalculationProfiles ?? new());
                Files = new(AppData.Files ?? new());
                Items = new(AppData.Items ?? new());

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

        #region Firebase

        protected async Task<UserCredential?> LoginFirebaseAnonymouslyAsync(Func<Task>? onSuccess = null, Func<Task>? onFail = null)
        {
            UserCredential? userInfo = null;
            try
            {
                userInfo = await FirebaseHandler.Instance.LoginAnonymouslyAsync();
                await DispatchManager.UpdateUIThreadSaveAsync(() => CurrentUser = userInfo);
                if (userInfo is not null)
                {
                    // Null check with ? throws an exception if onSuccess is null...?!
                    if (onSuccess is not null) await onSuccess?.Invoke();
                }
                else
                {
                    if (onFail is not null) await onFail?.Invoke();
                }
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            return userInfo;
        }
        protected async Task<UserCredential?> LoginFirebaseWithCredentialsAsync(string username, string password, Func<Task>? onSuccess = null, Func<Task>? onFail = null)
        {
            UserCredential? userInfo = null;
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password)) return userInfo;
            try
            {
                userInfo = await FirebaseHandler.Instance.LoginWithEmailAndPasswordAsync(username, password, onDataChanged: null);
                await DispatchManager.UpdateUIThreadSaveAsync(() => CurrentUser = userInfo);
                if (userInfo is not null)
                {
                    // Null check with ? throws an exception if onSuccess is null...?!
                    if (onSuccess is not null) await onSuccess?.Invoke();
                }
                else
                {
                    if (onFail is not null) await onFail?.Invoke();
                }
            }
            catch (FirebaseAuthHttpException fexc)
            {
                if (fexc.Reason == AuthErrorReason.UserNotFound)
                {

                }
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            return userInfo;
        }
        protected async Task<UserCredential?> RegisterFirebaseWithCredentialsAsync(string email, string username, string password, Func<Task>? onSuccess = null, Func<Task>? onFail = null)
        {
            UserCredential? userInfo = null;
            try
            {
                userInfo = await FirebaseHandler.Instance.RegisterWithEmailAndPasswordAsync(email, password, username, onDataChanged: null);
                await DispatchManager.UpdateUIThreadSaveAsync(() => CurrentUser = userInfo);
                if (userInfo is not null)
                {
                    if (onSuccess is not null) await onSuccess?.Invoke();
                }
                else
                {
                    if (onFail is not null) await onFail?.Invoke();
                }
            }
            catch (Exception exc)
            {
                // Log error
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            return userInfo;
        }

        #endregion

        #endregion
    }
}
