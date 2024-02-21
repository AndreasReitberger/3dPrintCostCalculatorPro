using AndreasReitberger.Core.Utilities;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.ViewModels.Dialogs;
using PrintCostCalculator3d.Views.Dialogs;
using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    class SettingsLicenseViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        bool _licenseFirstStart = true;
        public bool LicenseFirstStart
        {
            get => _licenseFirstStart;
            set
            {
                if (value == _licenseFirstStart)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.License_IsFirstStart, value);
                }
                _licenseFirstStart = value;
                OnPropertyChanged();
            }
        }

        bool _licensesFileExists;
        public bool LicensesFileExists
        {
            get => _licensesFileExists;
            set
            {
                if (value == _licensesFileExists)
                    return;

                _licensesFileExists = value;
                OnPropertyChanged();
            }
        }

        bool _licensesLoaded;
        public bool LicensesLoaded
        {
            get => _licensesLoaded;
            set
            {
                if (value == _licensesLoaded)
                    return;

                _licensesLoaded = value;
                OnPropertyChanged();
            }
        }

        public bool HasNoLicense
        {
            get
            {
                if (License == null)
                {
                    return true;
                }
                else
                {
                    return !License.IsLicenseActive;
                }
            }

        }

        LicenseInfo _license;
        public LicenseInfo License
        {
            get => _license;
            set
            {
                if (value == _license)
                    return;

                _license = value;
                OnPropertyChanged();
            }
        }

        SecureString _licenseKey;// = new();
        public SecureString LicenseKey
        {
            get => _licenseKey;
            set
            {
                if (value == _licenseKey)
                    return;
                _licenseKey = value;

                ValidateLicenseKey();
                OnPropertyChanged();
            }
        }

        bool _isLicenseKeyEmpty;
        public bool IsLicenseKeyEmpty
        {
            get => _isLicenseKeyEmpty;
            set
            {
                if (value == _isLicenseKeyEmpty)
                    return;

                _isLicenseKeyEmpty = value;
                OnPropertyChanged();
            }
        }

        TimeSpan _timeRemaining;
        public TimeSpan TimeRemaining
        {
            get => _timeRemaining;
            set
            {
                if (value == _timeRemaining)
                    return;

                _timeRemaining = value;
                OnPropertyChanged();
            }
        }
        #endregion   

        #region Constructor, LoadSettings
        public SettingsLicenseViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;

            /**/
            IsLoading = true;
            InitLicenseInfo();
            IsLoading = false;

            //Task.Run(async () => await OnViewVisibleAsync());
        }

        void InitLicenseInfo()
        {
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
            CheckLicensesLoaded();
        }

        void DispatcherTimer_Tick(object sender, EventArgs e)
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
        public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        async Task LoadDatabaseSettingsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.License_IsFirstStart,
                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            LicenseFirstStart = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.License_IsFirstStart, true);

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

        public ICommand SetMasterPasswordCommand => new RelayCommand(async (p) => await SetMasterPasswordAction());
        async Task SetMasterPasswordAction()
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

        public ICommand DecryptAndLoadCommand => new RelayCommand(async (p) => await DecryptAndLoadAction());
        async Task DecryptAndLoadAction()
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

        public ICommand ChangeMasterPasswordCommand => new RelayCommand(async (p) => await ChangeMasterPasswordAction());
        async Task ChangeMasterPasswordAction()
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

        public ICommand AddCommand => new RelayCommand(async (p) => await AddAction());
        async Task AddAction()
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

        public ICommand EditCommand => new RelayCommand(p => EditAction(), Edit_CanExecute);

        bool Edit_CanExecute(object paramter)
        {
            return true;
        }
        void EditAction()
        {
            //Edit();
        }

        public ICommand DeleteCommand => new RelayCommand(async (p) => await DeleteAction());
        async Task DeleteAction()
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

        public ICommand CheckLicenseCommand => new RelayCommand(async (p) => await CheckLicenseAction());
        async Task CheckLicenseAction()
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

        public ICommand GetSupportCommand => new RelayCommand(async (p) => await GetSupportAction());
        async Task GetSupportAction()
        {
            try
            {
                await ConfirmExternalUriHelper
                    .OpenExternalUriAsync(GlobalStaticConfiguration.SupportUri, this, _dialogCoordinator);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand ViewDashboardCommand => new RelayCommand(async (p) => await ViewDashboardAction());
        async Task ViewDashboardAction()
        {
            try
            {
                await ConfirmExternalUriHelper
                    .OpenExternalUriAsync(GlobalStaticConfiguration.AccountUri, this, _dialogCoordinator);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand ViewLicenseCommand => new RelayCommand(async (p) => await ViewLicenseAction());
        async Task ViewLicenseAction()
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

        public ICommand LockUnlockCommand => new RelayCommand(p => LockUnlockAction());

        void LockUnlockAction()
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
                await LoadDatabaseSettingsAction();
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
