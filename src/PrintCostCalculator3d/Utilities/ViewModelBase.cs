#define FirebaseAuth
using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using CommunityToolkit.Mvvm.Input;
using Firebase.Auth;
using log4net;
using MahApps.Metro.Controls.Dialogs;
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

        #region Accounts

        [ObservableProperty]
        public partial bool IsLoggedIn { get; set; } = false;
        #endregion

        #region Firebase
        [ObservableProperty]
        public partial FirebaseRemoteConfig? RemoteConfig { get; set; }

        partial void OnRemoteConfigChanged(FirebaseRemoteConfig? value)
        {
            if (value is not null && !string.IsNullOrEmpty(value.LicenseServerUri))
            {
#if !OpenSource
                //SharedLicenseManager.Instance = new(value.LicenseServerUri);
#endif
            }
        }

        [ObservableProperty]
        public partial bool IsLoadingFirebase { get; set; } = false;

        [ObservableProperty]
        public partial bool IsLoadingData { get; set; } = false;

        [ObservableProperty]
        public partial UserCredential? CurrentUser { get; set; }

        partial void OnCurrentUserChanged(UserCredential? value)
        {
            IsLoggedIn = value?.OperationType == OperationType.SignIn && value?.User is not null;
        }
        #endregion

        #region Collections

        [ObservableProperty]
        public partial ObservableCollection<Calculation3dEnhanced> Calculations { get; set; } = [];
        partial void OnCalculationsChanged(ObservableCollection<Calculation3dEnhanced> value)
        {
#if FirebaseAuth
            //if(!IsDataSyncing() && (!newValue?.Equals(oldValue) ?? true))
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateCalculationsAsync(value.ToList());
#endif
        }

        [ObservableProperty]
        public partial ObservableCollection<Customer3d> Customers { get; set; } = [];

        partial void OnCustomersChanged(ObservableCollection<Customer3d> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateCustomersAsync(value.ToList());
#endif
        }

        [ObservableProperty]
        public partial ObservableCollection<Manufacturer> Manufacturers { get; set; } = [];

        partial void OnManufacturersChanged(ObservableCollection<Manufacturer> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateManufacturersAsync(value.ToList());
#endif
        }

        [ObservableProperty]
        public partial ObservableCollection<Printer3d> Printers { get; set; } = [];

        partial void OnPrintersChanged(ObservableCollection<Printer3d> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdatePrintersAsync(value.ToList());
#endif
        }

        [ObservableProperty]
        public partial ObservableCollection<Material3d> Materials { get; set; } = [];

        partial void OnMaterialsChanged(ObservableCollection<Material3d> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateMaterialsAsync(value.ToList());
#endif
        }

        [ObservableProperty]
        public partial ObservableCollection<Material3dType> MaterialTypes { get; set; } = [];

        partial void OnMaterialTypesChanged(ObservableCollection<Material3dType> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateMaterialTypesAsync(value.ToList());
#endif
        }

        [ObservableProperty]
        public partial ObservableCollection<Workstep> Worksteps { get; set; } = [];

        partial void OnWorkstepsChanged(ObservableCollection<Workstep> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateWorkstepsAsync(value.ToList());
#endif
        }

        [ObservableProperty]
        public partial ObservableCollection<WorkstepCategory> WorkstepCategories { get; set; } = [];

        partial void OnWorkstepCategoriesChanged(ObservableCollection<WorkstepCategory> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateWorkstepCategoriesAsync(value.ToList());
#endif
        }

        [ObservableProperty]
        public partial ObservableCollection<HourlyMachineRate> HourlyMachineRates { get; set; } = [];

        partial void OnHourlyMachineRatesChanged(ObservableCollection<HourlyMachineRate> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateHourlyMachineRatesAsync(value.ToList());
#endif
        }

        [ObservableProperty]
        public partial ObservableCollection<File3d> Files { get; set; } = [];

        partial void OnFilesChanged(ObservableCollection<File3d> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateFilesAsync(value.ToList());
#endif
        }

        [ObservableProperty]
        public partial ObservableCollection<Calculation3dProfile> CalculationProfiles { get; set; } = [];

        partial void OnCalculationProfilesChanged(ObservableCollection<Calculation3dProfile> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateCalculationProfilesAsync(value.ToList());
#endif
        }

        [ObservableProperty]
        public partial ObservableCollection<Item3d> Items { get; set; } = [];

        partial void OnItemsChanged(ObservableCollection<Item3d> value)
        {
#if FirebaseAuth
            if (!IsDataSyncing())
                FirebaseHandler.Instance.AddOrUpdateItemsAsync(value.ToList());
#endif
        }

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
            InitializeFirebase();
        }
        public ViewModelBase(IDialogCoordinator dialogCoordinator) : this()
        {
            DialogCoordinator = dialogCoordinator;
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

        #region Firebase

        [RelayCommand]
        protected Task LoadDataFromFirebase() => DispatchManager.UpdateUIThreadSaveAsync(async () =>
        {
            if (IsLoadingFirebase)
                return;

            try
            {
                IsLoadingFirebase = true;
                IsBusyCounter++;
                await OnLoadDataFromFirebaseAsync();
            }
            finally
            {
                IsLoadingFirebase = false;
                IsBusyCounter--;
            }
        });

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

        protected bool IsDataSyncing() => IsLoading || IsLoadingData || IsLoadingFirebase;

        private async Task OnLoadDataFromFirebaseAsync()
        {
            try
            {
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
        /// Updates the needed information from the RepetierClient.Instance.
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
                    if (onSuccess is not null) await onSuccess.Invoke();
                }
                else
                {
                    if (onFail is not null) await onFail.Invoke();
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
