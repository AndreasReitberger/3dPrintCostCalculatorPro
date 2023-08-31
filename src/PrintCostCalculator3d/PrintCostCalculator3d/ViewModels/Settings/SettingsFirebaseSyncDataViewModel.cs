using CommunityToolkit.Mvvm.Input;
using Firebase.Auth;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Firebase;
using PrintCostCalculator3d.Models.Singleton;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.ViewModels.Firebase;
using PrintCostCalculator3d.Views.Firebase;
using System.Collections.Generic;
using System.Threading.Tasks;
using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using System.CodeDom;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsFirebaseSyncDataViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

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
                IsBusy = true;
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

                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            MinimizeInsteadOfTerminating = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_MinimizeInsteadOfTerminating, false);
                            MinimizeToTrayInsteadOfTaskbar = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_MinimizeToTrayInsteadOfTaskbar);
                            ConfirmClose = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_ConfirmClose);
                            MultipleInstances = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_MultipleInstances);

                            AlwaysShowIconInTray = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.TrayIcon_AlwaysShowIcon);
                            
                            Username = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Firebase_Username);
                            Password = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Firebase_Password);

                            IsLoading = false;
                            logger.InfoFormat(Strings.EventPageRefreshedFormated, nameof(SettingsWindowViewModel));
                        }
                        catch (Exception exc)
                        {
                            logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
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
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            IsBusy = false;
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
                if(loginData is not null)
                {
                    string user, password = string.Empty;
                    user = loginData.Username;
                    password = loginData.Password;
                    if (!string.IsNullOrEmpty(user) && !string.IsNullOrEmpty(password))
                    {
                        UserCredential userInfo = await LoginFirebaseWithCredentialsAsync(user, password,
                                onSuccess: OnLoginSuccessAsync,
                                onFail: async () => await LoginFirebaseAnonymouslyAsync(onSuccess: OnLoginSuccessAsync, onFail: OnLoginFailedAsync));
                        if (userInfo is null) await OnLoginFailedAsync();
                        else
                        {
                            await DispatchManager.UpdateUIThreadSaveAsync(() =>
                            {
                                Username = user;
                                Password = password;
                            });
                        }
                    }
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        [RelayCommand]
        async Task Logout()
        {
            try
            {
                if(CurrentUser is not null)
                {
                    await LogoutFirebase();
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoggedIn = LoggedIn = false);
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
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
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        [RelayCommand]
        async Task SyncData(object parameter)
        {
            try
            {
                if (parameter is string target)
                {
                    switch (target)
                    {
                        case "cloud":

                            break;
                        case "local":
                            var settings = await FirebaseHandler.Instance.GetAppSettingsDictionaryAsync();
                            FirebaseUserData userData = await FirebaseHandler.Instance.GetUserDataAsync<FirebaseUserData>();
                            if(userData is not null)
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
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        #endregion

        #endregion

        #region Methods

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
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoggedIn = LoggedIn = false);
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
