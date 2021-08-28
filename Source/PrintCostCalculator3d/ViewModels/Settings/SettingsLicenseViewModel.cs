using AndreasReitberger.Utilities;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.Views;
using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    class SettingsLicenseViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        //readonly DispatcherTimer _searchDispatcherTimer = new DispatcherTimer();
        //readonly DispatcherTimer _dispatcherTimer;
        #endregion

        #region Properties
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
                    return !License.isValid;
                }
            }
            
        }

        bool _isLocked = true;
        public bool IsLocked
        {
            get => _isLocked;
            set
            {
                if (value == _isLocked)
                    return;

                _isLocked = value;
                OnPropertyChanged();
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
            IsLoading = true;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
            CheckLicensesLoaded();

            IsLoading = false;
        }

        void LoadSettings()
        {

        }
        void _dispatcherTimer_Tick(object sender, EventArgs e)
        {
            if (TimeRemaining == TimeSpan.Zero)
                TimerLockUiStop();

            TimeRemaining = TimeRemaining.Add(TimeSpan.FromSeconds(-1));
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
        public ICommand SetMasterPasswordCommand
        {
            get { return new RelayCommand(async(p) => await SetMasterPasswordAction()); }
        }

        async Task SetMasterPasswordAction()
        {
            CustomDialog customDialog = new()
            {
                Title = Strings.SetMasterPassword
            };

            CredentialsSetMasterPasswordViewModel credentialsSetMasterPasswordViewModel = new(instance =>
            {
                _ = _dialogCoordinator.HideMetroDialogAsync(this, customDialog);

                if (LicenseManager.Load(instance.Password))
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

        public ICommand DecryptAndLoadCommand
        {
            get { return new RelayCommand(p => DecryptAndLoadAction()); }
        }

        async void DecryptAndLoadAction()
        {
            CustomDialog customDialog = new()
            {
                Title = Strings.MasterPassword
            };

            LicensesMasterPasswordViewModel licensesMasterPasswordViewModel = new(async instance =>
            {
                await _dialogCoordinator.HideMetroDialogAsync(this, customDialog);

                if (!LicenseManager.Load(instance.Password))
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

        public ICommand ChangeMasterPasswordCommand
        {
            get { return new RelayCommand(async(p) => await ChangeMasterPasswordAction()); }
        }

        async Task ChangeMasterPasswordAction()
        {
            CustomDialog customDialogSetMasterPassword = new()
            {
                Title = Strings.SetMasterPassword
            };

            LicensesSetMasterPasswordViewModel licensesSetMasterPasswordViewModel = new(instance =>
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

        public ICommand AddCommand
        {
            get { return new RelayCommand(async(p) => await AddAction()); }
        }

        async Task AddAction()
        {
            CustomDialog customDialog = new()
            {
                Title = Strings.AddLicense
            };

            LicenseViewModel licenseViewModel = new(instance =>
            {
                _dialogCoordinator.HideMetroDialogAsync(this, customDialog);

                LicenseInfo licenseInfo = new()
                {
                    ID = instance.Id,
                    License = instance.License,
                    isValid = false,
                };
                try
                {
                    bool isEnvato = LicenseManager.FormatCheckEnvato.IsMatch(SecureStringHelper.ConvertToString(licenseInfo.License));
                    if (!isEnvato)
                    {
                        licenseInfo.isValid = LicenseManager.ActivateLicenseWooSl(out string mes, licenseInfo);
                    }

                    // Check the license
                    licenseInfo.isValid = LicenseManager.IsLicenseValid(licenseInfo);
                    if (licenseInfo.isValid)
                    {
                        licenseInfo.LastLicenseCheck = DateTime.Now;
                        License = licenseInfo;
                        LicenseManager.AddLicense(licenseInfo);
                        LicenseManager.Save();
                        _dialogCoordinator.ShowMessageAsync(this, Strings.DialogLicenseActivationSucceededHeadline, Strings.DialogLicenseActivationSucceededContent);
                        OnPropertyChanged(nameof(HasNoLicense));
                    }
                    else
                    {
                        for (int i = 0; i < LicenseManager.Licenses.Count; i++)
                        {
                            LicenseManager.RemoveLicense(LicenseManager.Licenses[i]);
                        }
                        if (LicenseManager.LicensesChanged)
                        {
                            LicenseManager.Save();
                        }
                        _ = _dialogCoordinator.ShowMessageAsync(this, Strings.DialogLicenseActivationFailedHeadline, Strings.DialogLicenseActivationFailedContent);
                    }
                }
                catch (Exception exc)
                {
                    logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                    _ = _dialogCoordinator.ShowMessageAsync(this, Strings.DialogLicenseFormatInvalidHeadline,
                        string.Format(Strings.DialogLicenseFormatInvalidFormatedContent, GlobalStaticConfiguration.licenseUri, GlobalStaticConfiguration.licenseUriEnvato));
                }
            }, instance =>
            {
                // Use Personal License
                SettingsManager.Current.License_IsFirstStart = false;
                SettingsManager.Save();
                _ = _dialogCoordinator.HideMetroDialogAsync(this, customDialog);
            });

            customDialog.Content = new LicenseDialog
            {
                DataContext = licenseViewModel
            };

            await _dialogCoordinator.ShowMetroDialogAsync(this, customDialog);
        }

        public ICommand EditCommand
        {
            get { return new RelayCommand(p => EditAction(), Edit_CanExecute); }
        }

        bool Edit_CanExecute(object paramter)
        {
            return true;
        }
        void EditAction()
        {
            //Edit();
        }

        public ICommand DeleteCommand
        {
            get { return new RelayCommand(async(p) => await DeleteAction()); }
        }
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
            if(result == MessageDialogResult.Affirmative)
            {
                try
                {
                    // Try to deactivate the license
                    bool res = LicenseManager.DeactivateLicenseWooSl(out string mes, LicenseManager.Licenses[0]);
                    try
                    {
                        for (int i = 0; i < LicenseManager.Licenses.Count; i++)
                        {
                            LicenseManager.RemoveLicense(LicenseManager.Licenses[i]);
                        }

                        License = null;
                        LicenseManager.Save();

                        OnPropertyChanged(nameof(HasNoLicense));
                    }
                    catch (Exception)
                    {
                        _ = await _dialogCoordinator.ShowMessageAsync(this, Strings.DialogDeleteLicenseFailedHeadline, Strings.DialogDeleteLicenseFailedContent);
                    }
                }
                catch (Exception exc)
                {
                    logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.Message, exc.TargetSite);
                }
            }
        }
        public ICommand CheckLicenseCommand
        {
            get { return new RelayCommand(p => CheckLicenseAction()); }
        }
        async void CheckLicenseAction()
        {
            try 
            {
                string mes;
                var check = LicenseManager.StatusLicenseWooSl(out mes, License);
                if (!check)
                {
                    // Ask to re-activate
                    var dialogRes = await _dialogCoordinator.ShowMessageAsync(this, Strings.DialogLicenseDeactivatedRemoteHeadline,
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
                        var res = LicenseManager.ActivateLicenseWooSl(out mes, LicenseManager.Licenses[0]);
                        if (res)
                        {
                            License.isValid = true;
                        }
                        else
                            License.isValid = false;
                    }
                    else
                    {
                        License.isValid = false;
                    }
                }
                else
                {
                    await _dialogCoordinator.ShowMessageAsync(this, Strings.DialogLicenseCheckSucceededHeadline, Strings.DialogLicenseCheckSucceededContent);
                }
                License.LastLicenseCheck = DateTime.Now;
                LicenseManager.Save();
                OnPropertyChanged(nameof(License));
                OnPropertyChanged(nameof(HasNoLicense));
            }
            catch(Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
            }
        }

        public ICommand LockUnlockCommand
        {
            get { return new RelayCommand(p => LockUnlockAction()); }
        }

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
                License = LicenseManager.Licenses[0];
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

        public void OnViewVisible()
        {

        }

        public void OnViewHide()
        {

        }
        #endregion
    }
}
