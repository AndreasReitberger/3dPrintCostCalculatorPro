using AndreasReitberger.Core.Utilities;
using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.ViewModels.Dialogs;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections.Generic;
using System.IO;
using System.Security;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsLicenseViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        [ObservableProperty]
        public partial bool LicenseFirstStart { get; set; } = true;

        partial void OnLicenseFirstStartChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.License_IsFirstStart, value);
            }
        }

        [ObservableProperty]
        public partial bool LicensesFileExists { get; set; }

        [ObservableProperty]
        public partial bool LicensesLoaded { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasNoLicense))]
        public partial LicenseInfo? License { get; set; }

        public bool HasNoLicense => License is null ? true : !License.IsLicenseActive;

        [ObservableProperty]
        public partial SecureString? LicenseKey { get; set; }

        partial void OnLicenseKeyChanged(SecureString? value) => ValidateLicenseKey();

        [ObservableProperty]
        public partial bool IsLicenseKeyEmpty { get; set; }

        [ObservableProperty]
        public partial TimeSpan TimeRemaining { get; set; }

        #endregion

        #region Constructor, LoadSettings
        public SettingsLicenseViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
            IsLicenseValid = LicenseManager.LicensesIsValid;

            IsLoading = true;
            InitLicenseInfo();
            IsLoading = false;
        }

        void InitLicenseInfo()
        {
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
            CheckLicensesLoaded();
        }

        void DispatcherTimer_Tick(object? sender, EventArgs e)
        {
            if (TimeRemaining == TimeSpan.Zero)
            {
                TimerLockUiStop();
            }
            TimeRemaining = TimeRemaining.Add(TimeSpan.FromSeconds(-1));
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

        #region Database
        //public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettings());
        [RelayCommand]
        async Task LoadDatabaseSettings()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
                    [
                        ApplicationSettingsKey.License_IsFirstStart,
                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            LicenseFirstStart = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.License_IsFirstStart, true);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsLicenseViewModel));
                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                            EventManager.Instance.LogError(exc);
                        }
                    });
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

        //public ICommand SetMasterPasswordCommand => new RelayCommand(async (p) => await SetMasterPassword());
        [RelayCommand]
        async Task SetMasterPassword()
        {
            CustomDialog customDialog = new()
            {
                Title = Strings.SetMasterPassword
            };
            CredentialsSetMasterPasswordDialogViewModel credentialsSetMasterPasswordViewModel = new(instance =>
            {
                _ = _dialogCoordinator.HideMetroDialogAsync(this, customDialog);
                LicenseManager.SetMasterPassword(instance.Password);
                if (LicenseManager.LoadFromDatabase())
                {
                    LicenseManager.LicensesChanged = true;
                }
                CheckLicensesLoaded();
                TimerLockUiStart();
            }, instance =>
            {
                _ = _dialogCoordinator.HideMetroDialogAsync(this, customDialog);
            });
            customDialog.Content = new LicensesSetMasterPasswordDialog
            {
                DataContext = credentialsSetMasterPasswordViewModel
            };
            await _dialogCoordinator.ShowMetroDialogAsync(this, customDialog);
        }

        //public ICommand DecryptAndLoadCommand => new RelayCommand(async (p) => await DecryptAndLoad());
        [RelayCommand]
        async Task DecryptAndLoad()
        {
            CustomDialog customDialog = new()
            {
                Title = Strings.MasterPassword
            };

            LicensesMasterPasswordDialogViewModel licensesMasterPasswordViewModel = new(async instance =>
            {
                await _dialogCoordinator.HideMetroDialogAsync(this, customDialog);
                LicenseManager.SetMasterPassword(instance.Password);
                if (!LicenseManager.LoadFromDatabase())
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.WrongPassword, Strings.WrongPasswordDecryptionFailedMessage + Environment.NewLine + Environment.NewLine
                        + string.Format(Strings.ResetLicensesMessage, LicenseManager.GetLicensesFilePath()),
                        MessageDialogStyle.Affirmative, AppearanceManager.MetroDialog);
                }
                CheckLicensesLoaded();
                TimerLockUiStart();
            }, instance =>
            {
                _ = _dialogCoordinator.HideMetroDialogAsync(this, customDialog);
            });
            customDialog.Content = new LicensesMasterPasswordDialog
            {
                DataContext = licensesMasterPasswordViewModel
            };
            await _dialogCoordinator.ShowMetroDialogAsync(this, customDialog);
        }

        //public ICommand ChangeMasterPasswordCommand => new RelayCommand(async (p) => await ChangeMasterPassword());
        [RelayCommand]
        async Task ChangeMasterPassword()
        {
            CustomDialog customDialogSetMasterPassword = new()
            {
                Title = Strings.SetMasterPassword
            };
            LicensesSetMasterPasswordDialogViewModel licensesSetMasterPasswordViewModel = new(instance =>
            {
                _ = _dialogCoordinator.HideMetroDialogAsync(this, customDialogSetMasterPassword);
                CredentialManager.SetMasterPassword(instance.Password);
            }, instance =>
            {
                _ = _dialogCoordinator.HideMetroDialogAsync(this, customDialogSetMasterPassword);
            });
            customDialogSetMasterPassword.Content = new LicensesSetMasterPasswordDialog
            {
                DataContext = licensesSetMasterPasswordViewModel
            };
            await _dialogCoordinator.ShowMetroDialogAsync(this, customDialogSetMasterPassword);
        }

        //public ICommand AddCommand => new RelayCommand(async (p) => await Add());
        [RelayCommand]
        async Task Add()
        {
            CustomDialog customDialog = new()
            {
                Title = Strings.AddLicense
            };
            NewLicenseDialogViewModel licenseViewModel = new(async instance =>
            {
                _ = _dialogCoordinator.HideMetroDialogAsync(this, customDialog);
                LicenseInfo licenseInfo = new()
                {
                    ID = Guid.NewGuid(), // instance.Id,
                    License = instance.License,
                    IsLicenseActive = false,
                };
                try
                {
                    bool isEnvato = LicenseManager.FormatCheckEnvato.IsMatch(SecureStringHelper.ConvertToString(licenseInfo.License));
                    if (!isEnvato)
                    {
                        Tuple<bool, string> resultEnvato = await LicenseManager.ActivateLicenseWooSlAsync(licenseInfo);
                        licenseInfo.IsLicenseActive = resultEnvato.Item1;
                    }
                    // Check the license
                    licenseInfo.IsLicenseActive = await LicenseManager.IsLicenseValidAsync(licenseInfo);
                    if (licenseInfo.IsLicenseActive)
                    {
                        licenseInfo.LastLicenseCheck = DateTime.Now;
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            License = licenseInfo;
                            LicenseManager.AddLicense(licenseInfo);
                            LicenseManager.SaveToDatabase();
                            OnPropertyChanged(nameof(HasNoLicense));
                        });
                        await _dialogCoordinator.ShowMessageAsync(
                            this,
                            Strings.DialogLicenseActivationSucceededHeadline,
                            Strings.DialogLicenseActivationSucceededContent)
                        ;
                    }
                    else
                    {
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            for (int i = 0; i < LicenseManager.Licenses.Count; i++)
                            {
                                LicenseManager.RemoveLicense(LicenseManager.Licenses[i]);
                            }
                            if (LicenseManager.LicensesChanged)
                            {
                                LicenseManager.SaveToDatabase();
                            }
                        });
                        _ = _dialogCoordinator.ShowMessageAsync(this, Strings.DialogLicenseActivationFailedHeadline, Strings.DialogLicenseActivationFailedContent);
                    }
                }
                catch (Exception exc)
                {
                    LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                    EventManager.Instance.LogError(exc);
                    _ = _dialogCoordinator.ShowMessageAsync(this, Strings.DialogLicenseFormatInvalidHeadline,
                        string.Format(Strings.DialogLicenseFormatInvalidFormatedContent, GlobalStaticConfiguration.LicenseUri, GlobalStaticConfiguration.LicenseUriEnvato));
                }
            }, instance =>
            {
                DispatchManager.UpdateUIThreadSave(() => LicenseFirstStart = false);
                // Use Personal License
                _ = _dialogCoordinator.HideMetroDialogAsync(this, customDialog);
            });
            customDialog.Content = new NewLicenseDialog
            {
                DataContext = licenseViewModel
            };
            await _dialogCoordinator.ShowMetroDialogAsync(this, customDialog);
        }

        //public ICommand EditCommand => new RelayCommand(p => Edit(), Edit_CanExecute);
        [RelayCommand]
        void Edit()
        {
            //Edit();
        }

        //public ICommand DeleteCommand => new RelayCommand(async (p) => await Delete());
        [RelayCommand]
        async Task Delete()
        {
            MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                Strings.DeleteLicense,
                Strings.DeleteLicenseMessage,
                MessageDialogStyle.AffirmativeAndNegative,
                new MetroDialogSettings()
                {
                    AffirmativeButtonText = Strings.DeleteLicense,
                    NegativeButtonText = Strings.Cancel,
                });
            if (result == MessageDialogResult.Affirmative)
            {
                try
                {
                    Tuple<bool, string> res = await LicenseManager.DeactivateLicenseWooSlAsync(LicenseManager.Licenses[0]);
                    try
                    {
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            for (int i = 0; i < LicenseManager.Licenses.Count; i++)
                            {
                                LicenseManager.RemoveLicense(LicenseManager.Licenses[i]);
                            }
                            License = null;
                            LicenseManager.SaveToDatabase();
                            OnPropertyChanged(nameof(HasNoLicense));
                        });
                    }
                    catch (Exception)
                    {
                        _ = await _dialogCoordinator.ShowMessageAsync(
                            this,
                            Strings.DialogDeleteLicenseFailedHeadline,
                            Strings.DialogDeleteLicenseFailedContent);
                    }
                }
                catch (Exception exc)
                {
                    LogHelper.LogErrorFormatThreadSave(logger, Strings.EventExceptionOccurredFormated, exc.Message, exc.TargetSite);
                }
            }
        }

        //public ICommand CheckLicenseCommand => new RelayCommand(async (p) => await CheckLicenseAction());
        [RelayCommand]
        async Task CheckLicense()
        {
            try
            {
                Tuple<bool, string> check = await LicenseManager.StatusLicenseWooSlAsync(License);
                if (!check.Item1)
                {
                    // Ask to re-activate
                    MessageDialogResult dialogRes = await _dialogCoordinator.ShowMessageAsync(
                        this,
                        Strings.DialogLicenseDeactivatedRemoteHeadline,
                        Strings.DialogLicenseDeactivatedRemoteContent,
                        MessageDialogStyle.AffirmativeAndNegative,
                        new MetroDialogSettings()
                        {
                            AffirmativeButtonText = Strings.DialogLicenseDeactivatedRemoteConfirm,
                            NegativeButtonText = Strings.DialogLicenseDeactivatedRemoteDecline,
                        }
                        );
                    if (dialogRes == MessageDialogResult.Affirmative)
                    {
                        Tuple<bool, string> res = await LicenseManager.ActivateLicenseWooSlAsync(LicenseManager.Licenses[0]);
                        await DispatchManager.UpdateUIThreadSaveAsync(() => License.IsLicenseActive = res.Item1);
                    }
                    else
                    {
                        await DispatchManager.UpdateUIThreadSaveAsync(() => License.IsLicenseActive = false);
                    }
                }
                else
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this, Strings.DialogLicenseCheckSucceededHeadline, Strings.DialogLicenseCheckSucceededContent);
                }
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    License.LastLicenseCheck = DateTime.Now;
                    LicenseManager.SaveToDatabase();
                    OnPropertyChanged(nameof(License));
                    OnPropertyChanged(nameof(HasNoLicense));
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand GetSupportCommand => new RelayCommand(async (p) => await GetSupport());
        [RelayCommand]
        Task GetSupport() => ConfirmExternalUriHelper.OpenExternalUriAsync(GlobalStaticConfiguration.SupportUri, this, _dialogCoordinator);

        //public ICommand ViewDashboardCommand => new RelayCommand(async (p) => await ViewDashboard());
        [RelayCommand]
        Task ViewDashboard() => ConfirmExternalUriHelper.OpenExternalUriAsync(GlobalStaticConfiguration.AccountUri, this, _dialogCoordinator);
 
        //public ICommand ViewLicenseCommand => new RelayCommand(async (p) => await ViewLicense());
        [RelayCommand]
        async Task ViewLicense()
        {
            try
            {
                LoginDialogData input = await _dialogCoordinator.ShowLoginAsync(this,
                    Strings.DialogViewLicenseHeadline,
                    Strings.DialogViewLicenseContent,
                    new LoginDialogSettings()
                    {
                        ShouldHideUsername = true,
                        AffirmativeButtonText = Strings.OK,
                        PasswordWatermark = $"{Strings.License}...",
                        EnablePasswordPreview = true,
                        InitialPassword = SecureStringHelper.ConvertToString(LicenseKey),
                    });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand LockUnlockCommand => new RelayCommand(p => LockUnlock());
        [RelayCommand]
        void LockUnlock()
        {
            //LockUnlock();
        }
        #endregion

        #region Methods
        public void CheckLicensesLoaded()
        {
            if (LicensesLoaded)
            {
                return;
            }

            // If file exists, view to decrypt the file is shown
            LicensesFileExists = File.Exists(LicenseManager.GetLicensesFilePath());

            // IF credentials are loaded, view to add/edit/remove is shown
            LicensesLoaded = LicenseManager.IsLoaded;
            if (LicenseManager.Licenses.Count == 1)
            {
                License = LicenseManager.Licenses[0];
                //LicenseKey = new();
                /*
                var str = SecureStringHelper.ConvertToString(License.License);
                LicenseKey = SecureStringHelper.ConvertToSecureString(str);
               
                for(int i = 0; i < str.Length; i++)
                {
                    LicenseKey.AppendChar(str[i]);
                }
                */
                LicenseKey = License?.License ?? new();
                OnPropertyChanged(nameof(LicenseKey));
            }
        }

        void ValidateLicenseKey()
        {
            IsLicenseKeyEmpty = (LicenseKey == null || LicenseKey.Length == 0);
        }

        void TimerLockUiStart()
        {
            IsLocked = false;

            TimeRemaining = GlobalStaticConfiguration.CredentialsUILockTime;

            //_dispatcherTimer.Start();
        }

        void TimerLockUiStop()
        {
            //_dispatcherTimer.Stop();

            IsLocked = true;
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
                    /*
                    IsLoading = true;
                    InitLicenseInfo();
                    IsLoading = false;
                    */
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
