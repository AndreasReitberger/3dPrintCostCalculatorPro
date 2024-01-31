using AndreasReitberger.Core.Utilities;
using CommunityToolkit.Mvvm.Input;
using Firebase.Auth;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Documentation;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Models.Firebase;
using PrintCostCalculator3d.Models.Singleton;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.ViewModels.Firebase;
using PrintCostCalculator3d.Views.Firebase;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsFirebaseSyncDataViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        bool allowSync = false;
        public bool AllowSync
        {
            get => allowSync;
            set
            {
                if (value == allowSync)
                    return;
                allowSync = value;
                OnPropertyChanged();
            }
        }

        bool loggedIn = false;
        public bool LoggedIn
        {
            get => loggedIn;
            set
            {
                if (value == loggedIn)
                    return;
                loggedIn = value;
                OnPropertyChanged();
            }
        }

        string console = string.Empty;
        public string Console
        {
            get => console;
            set
            {
                if (value == console)
                    return;
                console = value;
                OnPropertyChanged();
            }
        }

        bool _minimizeInsteadOfTerminating;
        public bool MinimizeInsteadOfTerminating
        {
            get => _minimizeInsteadOfTerminating;
            set
            {
                if (value == _minimizeInsteadOfTerminating)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Window_MinimizeInsteadOfTerminating, value);
                }
                _minimizeInsteadOfTerminating = value;
                OnPropertyChanged();
            }
        }

        bool _minimizeToTrayInsteadOfTaskbar;
        public bool MinimizeToTrayInsteadOfTaskbar
        {
            get => _minimizeToTrayInsteadOfTaskbar;
            set
            {
                if (value == _minimizeToTrayInsteadOfTaskbar)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Window_MinimizeToTrayInsteadOfTaskbar, value);
                }
                _minimizeToTrayInsteadOfTaskbar = value;
                OnPropertyChanged();
            }
        }

        bool _confirmClose;
        public bool ConfirmClose
        {
            get => _confirmClose;
            set
            {
                if (value == _confirmClose)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Window_ConfirmClose, value);
                }
                OnPropertyChanged();
                _confirmClose = value;
            }
        }

        bool _multipleInstances = GlobalStaticConfiguration.Window_AllowMultipleInstances;
        public bool MultipleInstances
        {
            get => _multipleInstances;
            set
            {
                if (value == _multipleInstances)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Window_MultipleInstances, value);
                }
                OnPropertyChanged();
                _multipleInstances = value;
            }
        }

        bool _alwaysShowIconInTray;
        public bool AlwaysShowIconInTray
        {
            get => _alwaysShowIconInTray;
            set
            {
                if (value == _alwaysShowIconInTray)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.TrayIcon_AlwaysShowIcon, value);
                }
                _alwaysShowIconInTray = value;
                OnPropertyChanged();
            }
        }

        string username;
        public string Username
        {
            get => username;
            set
            {
                if (value == username)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Firebase_Username, value);
                }
                username = value;
                OnPropertyChanged();
            }
        }

        string password;
        public string Password
        {
            get => password;
            set
            {
                if (value == password)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Firebase_Password, value);
                }
                password = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor, LoadSettings
        public SettingsFirebaseSyncDataViewModel(IDialogCoordinator dialogCoordinator)
        {
            _dialogCoordinator = dialogCoordinator;
        }
        #endregion

        #region Commands

        #region Database
        //public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        [RelayCommand]
        async Task LoadDatabaseSettings()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.Window_MinimizeInsteadOfTerminating,
                        ApplicationSettingsKey.Window_MinimizeToTrayInsteadOfTaskbar,
                        ApplicationSettingsKey.Window_ConfirmClose,
                        ApplicationSettingsKey.Window_MultipleInstances,

                        ApplicationSettingsKey.TrayIcon_AlwaysShowIcon,

                        ApplicationSettingsKey.Firebase_Username,
                        ApplicationSettingsKey.Firebase_Password,

                    });
                    FirebaseRemoteConfig config = await FirebaseHandler.Instance.GetRemoteConfigAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            RemoteConfig = config;
                            AllowSync = RemoteConfig?.AllowMauiMigration ?? false;

                            MinimizeInsteadOfTerminating = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_MinimizeInsteadOfTerminating, false);
                            MinimizeToTrayInsteadOfTaskbar = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_MinimizeToTrayInsteadOfTaskbar);
                            ConfirmClose = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_ConfirmClose);
                            MultipleInstances = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_MultipleInstances);

                            AlwaysShowIconInTray = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.TrayIcon_AlwaysShowIcon);

                            Username = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Firebase_Username);
                            Password = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Firebase_Password);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsWindowViewModel));
                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                            EventManager.Instance.LogError(exc);
                        }
                    });
                    if (!string.IsNullOrEmpty(Username) && !string.IsNullOrEmpty(Password))
                    {
                        UserCredential userInfo = await LoginFirebaseWithCredentialsAsync(Username, Password,
                                onSuccess: OnLoginSuccessAsync,
                                onFail: async () => await LoginFirebaseAnonymouslyAsync(onSuccess: OnLoginSuccessAsync, onFail: OnLoginFailedAsync));
                        if (userInfo is null) await OnLoginFailedAsync();
                    }
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        #endregion

        #region Firebase

        [RelayCommand]
        async Task Login()
        {
            try
            {
                LoginDialogData loginData = await _dialogCoordinator.ShowLoginAsync(this,
                    Strings.Login,
                    Strings.LoginToYourAccount,
                    new LoginDialogSettings()
                    {
                        AffirmativeButtonText = Strings.Login,
                        NegativeButtonVisibility = System.Windows.Visibility.Visible,
                        NegativeButtonText = Strings.Cancel,
                    });
                if (loginData is not null)
                {
                    string user, password = string.Empty;
                    user = loginData.Username;
                    password = loginData.Password;
                    if (!string.IsNullOrEmpty(user) && !string.IsNullOrEmpty(password))
                    {
                        UserCredential userInfo = await LoginFirebaseWithCredentialsAsync(user, password,
                                onSuccess: OnLoginSuccessAsync,
                                onFail: OnLoginFailedAsync);
                        //onFail: async () => await LoginFirebaseAnonymouslyAsync(onSuccess: OnLoginSuccessAsync, onFail: OnLoginFailedAsync));
                        if (userInfo is null) await OnLoginFailedAsync();
                        else
                        {
                            await DispatchManager.UpdateUIThreadSaveAsync(() =>
                            {
                                Username = user;
                                Password = password;
                                LogToConsole($"Login to the account `{user}` was successfully. Id received: {CurrentUser?.User?.Uid}");
                            });
                        }
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        [RelayCommand]
        async Task Logout()
        {
            try
            {
                if (CurrentUser is not null)
                {
                    await LogoutFirebase();
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoggedIn = LoggedIn = false);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        [RelayCommand]
        async Task Register()
        {
            try
            {
                CustomDialog _dialog = new()
                {
                    Title = Strings.Register,
                };
                FirebaseRegisterDialogViewModel viewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    UserCredential userInfo = await FirebaseHandler.Instance.RegisterWithEmailAndPasswordAsync(
                        username: instance.Email,
                        displayName: instance.Name,
                        password: SecureStringHelper.ConvertToString(instance.Password)
                        );
                    if (userInfo is null)
                    {
                        await OnLoginFailedAsync();
                    }
                    else
                    {
                        await OnLoginSuccessAsync();
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            Username = instance.Email;
                            Password = SecureStringHelper.ConvertToString(instance.Password);
                            LogToConsole($"Register and login to the account `{instance.Email}` was successfully. Id received: {CurrentUser?.User?.Uid}");
                        });
                    }

                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , _dialogCoordinator
                );

                _dialog.Content = new FirebaseRegisterDialogView()
                {
                    DataContext = viewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        [RelayCommand]
        async Task SyncData(object parameter)
        {
            try
            {
                IsSyncing = true;
                if (parameter is string target)
                {
                    LogToConsole($"Data sync started. Target is `{target}`.");
                    switch (target)
                    {
                        case "cloud":
                            var manufacturers = await DatabaseHandler.Instance.GetManufacturersWithChildrenAsync();
                            await FirebaseHandler.Instance.AddOrUpdateManufacturersAsync(manufacturers);
                            LogToConsole($"Synced manufacturers. Count `{manufacturers.Count}`.");

                            var hourlyMachineRates = await DatabaseHandler.Instance.GetHourlyMachineRatesWithChildrenAsync();
                            await FirebaseHandler.Instance.AddOrUpdateHourlyMachineRatesAsync(hourlyMachineRates);
                            LogToConsole($"Synced hourly machine rates. Count `{hourlyMachineRates.Count}`.");

                            var materialTypes = await DatabaseHandler.Instance.GetMaterialTypesWithChildrenAsync();
                            await FirebaseHandler.Instance.AddOrUpdateMaterialTypesAsync(materialTypes);
                            LogToConsole($"Synced material types. Count `{materialTypes.Count}`.");

                            var materials = await DatabaseHandler.Instance.GetMaterialsWithChildrenAsync();
                            await FirebaseHandler.Instance.AddOrUpdateMaterialsAsync(materials);
                            LogToConsole($"Synced materials. Count `{materials.Count}`.");

                            var printers = await DatabaseHandler.Instance.GetPrintersWithChildrenAsync();
                            await FirebaseHandler.Instance.AddOrUpdatePrintersAsync(printers);
                            LogToConsole($"Synced printers. Count `{printers.Count}`.");

                            var files = await DatabaseHandler.Instance.GetFilesWithChildrenAsync();
                            await FirebaseHandler.Instance.AddOrUpdateFilesAsync(files);
                            LogToConsole($"Synced files. Count `{files.Count}`.");

                            var customers = await DatabaseHandler.Instance.GetCustomersWithChildrenAsync();
                            await FirebaseHandler.Instance.AddOrUpdateCustomersAsync(customers);
                            LogToConsole($"Synced customers. Count `{customers.Count}`.");

                            var calculations = await DatabaseHandler.Instance.GetCalculationsWithChildrenAsync();
                            await FirebaseHandler.Instance.AddOrUpdateCalculationsAsync(calculations);
                            LogToConsole($"Synced calculations. Count `{calculations.Count}`.");

                            var calculationProfiles = await DatabaseHandler.Instance.GetCalculationProfilesWithChildrenAsync();
                            await FirebaseHandler.Instance.AddOrUpdateCalculationProfilesAsync(calculationProfiles);
                            LogToConsole($"Synced calculation profiles. Count `{calculationProfiles.Count}`.");

                            break;
                        case "local":
                            var settings = await FirebaseHandler.Instance.GetAppSettingsDictionaryAsync();
                            FirebaseUserData userData = await FirebaseHandler.Instance.GetUserDataAsync<FirebaseUserData>();
                            if (userData is not null)
                            {
                                //var res = await _dialogCoordinator.ShowMessageAsync(this, Strings.)
                                if (userData.Manufacturers?.Count > 0) await DatabaseHandler.Instance.SetManufacturersWithChildrenAsync(userData.Manufacturers);
                                if (userData.Hourlymachinerates?.Count > 0) await DatabaseHandler.Instance.SetHourlyMachineRatesWithChildrenAsync(userData.Hourlymachinerates);
                                if (userData.Materialtypes?.Count > 0) await DatabaseHandler.Instance.SetMaterialTypesWithChildrenAsync(userData.Materialtypes);
                                if (userData.Materials?.Count > 0) await DatabaseHandler.Instance.SetMaterialsWithChildrenAsync(userData.Materials);
                                if (userData.Printers?.Count > 0) await DatabaseHandler.Instance.SetPrintersWithChildrenAsync(userData.Printers);
                                if (userData.Files?.Count > 0) await DatabaseHandler.Instance.SetFilesWithChildrenAsync(userData.Files);
                                if (userData.Customers?.Count > 0) await DatabaseHandler.Instance.SetCustomersWithChildrenAsync(userData.Customers);
                                if (userData.Calculations?.Count > 0) await DatabaseHandler.Instance.SetCalculationsWithChildrenAsync(userData.Calculations);
                            }
                            break;
                        default:
                            break;
                    }
                    LogToConsole($"Sync done.");
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                LogToConsole($"Exception while syncing data `{exc.Message}`.");
            }
            IsSyncing = false;
        }

        #endregion

        #region Backup

        [RelayCommand]
        async Task BackupDatabase()
        {
            try
            {
                var path = FileManager.SaveFile("Database file|*.db", DatabaseHandler.GetDatabaseFileName(kind: DatabaseKind.Data));
                if (!string.IsNullOrEmpty(path))
                {
                    File.Copy(DatabaseHandler.GetDatabaseFilePath(kind: DatabaseKind.Data), path, true);
                    var info = new FileInfo(path);
                    LogToConsole($"Database successfully saved to `{info.DirectoryName}");
                    await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogBackupSucceededHeadline,
                        string.Format(Strings.DialogBackupSucceededFormatContent, info.DirectoryName)
                        );
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogBackupFailedHeadline,
                    string.Format(Strings.DialogBackupFailedFormatContent, Strings.Database)
                    );
                LogToConsole($"Database failed to be saved... Error: `{exc.Message}");
            }
        }
        #endregion

        #region Documentation

        [RelayCommand]
        void OpenDocumentation() => DocumentationManager.OpenDocumentation(DocumentationIdentifier.FirebaseSync);
        #endregion

        #endregion

        #region Methods

        void LogToConsole(string text)
        {
            Console += $"{DateTime.Now}: {text}{Environment.NewLine}";
        }

        async Task OnLoginSuccessAsync()
        {
            Instance_UserDataChanged(null, new UserDataChangedEventArgs());
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoggedIn = LoggedIn = CurrentUser is not null);
        }

        async Task OnLoginFailedAsync()
        {
            if (AppData.MaterialTypes?.Count == 0)
            {
                AppData.MaterialTypes = GlobalStaticConfiguration.DefaultMaterialTypes;
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() =>
            {
                IsLoggedIn = LoggedIn = false;
                LogToConsole($"Login failed. Please try again.");
            });
            await _dialogCoordinator.ShowMessageAsync(this,
                Strings.DialogLoginFailedHeadline,
                Strings.DialogLoginFailedContent
                );
        }

        #endregion

        #region Lifecycle
        public async Task OnViewVisibleAsync()
        {
            await Task.Run(async () =>
            {
                await LoadDatabaseSettings();
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    OnPropertyChanged(nameof(IsLicenseValid));
                });
            });
        }

        public void OnViewHide()
        {

        }
        #endregion
    }
}
