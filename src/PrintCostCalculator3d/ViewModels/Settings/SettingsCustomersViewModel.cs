using AndreasReitberger.API.LexOffice;
using AndreasReitberger.API.LexOffice.Enum;
using AndreasReitberger.Core.Utilities;
using AndreasReitberger.Print3d.SQLite.CustomerAdditions;
using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsCustomersViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        #region Module
        [ObservableProperty]
        public partial bool HasToken { get; set; } = false;

        [ObservableProperty]
        public partial int Progress { get; set; } = 0;

        #endregion

        #region LexOffice
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SyncCustomersCommand))]
        [NotifyCanExecuteChangedFor(nameof(GetAccessTokenCommand))]
        public partial bool EnableLexOfficeSync { get; set; } = false;
        partial void OnEnableLexOfficeSyncChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.LexOffice_EnableSync, value);
            }
        }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SyncCustomersCommand))]
        public partial string LexOfficeToken { get; set; } = string.Empty;
        partial void OnLexOfficeTokenChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.LexOffice_AccessToken, value);
            }
            HasToken = !string.IsNullOrEmpty(value);
        }

        [ObservableProperty]
        public partial bool EnableSevDeskSync { get; set; } = false;
        partial void OnEnableSevDeskSyncChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.SevDesk_EnableSync, value);
            }
        }

        [ObservableProperty]
        public partial string SevDeskToken { get; set; } = string.Empty;
        partial void OnSevDeskTokenChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.SevDesk_EnableSync, value);
            }
        }

        #endregion

        #endregion   

        #region Constructor, LoadSettings
        public SettingsCustomersViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            //LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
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
                        ApplicationSettingsKey.LexOffice_EnableSync,
                        ApplicationSettingsKey.LexOffice_EnableSyncOnStartup,
                        ApplicationSettingsKey.LexOffice_AccessToken,

                        ApplicationSettingsKey.LexOffice_EnableSync,
                        ApplicationSettingsKey.LexOffice_EnableSyncOnStartup,
                        ApplicationSettingsKey.LexOffice_AccessToken,
                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            EnableLexOfficeSync = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.LexOffice_EnableSync);
                            //EnableLexOfficeSyncOnStartup = JsonConvert.DeserializeObject<bool>(enableSyncOnStartup?.JsonValue ?? "\"false\"");
                            LexOfficeToken = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.LexOffice_AccessToken);

                            EnableSevDeskSync = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.LexOffice_EnableSync);
                            //EnableLexOfficeSyncOnStartup = JsonConvert.DeserializeObject<bool>(enableSyncOnStartup?.JsonValue ?? "\"false\"");
                            SevDeskToken = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.LexOffice_AccessToken);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsCustomersViewModel));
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

        #region Sync

        //public ICommand SyncCustomersCommand => new RelayCommand(async (p) => await SyncCustomersAction(p), p => SyncCustomersCommand_CanExecute());
        bool SyncCustomersCommand_CanExecute() => EnableLexOfficeSync && !string.IsNullOrEmpty(LexOfficeToken);// && !IsSyncing && !IsBusy;
        [RelayCommand(CanExecute = nameof(SyncCustomersCommand_CanExecute))]
        async Task SyncCustomers(object parameter)
        {
            try
            {
                if (parameter is string target)
                {
                    if (IsSyncing) return;
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                    Progress<int> progress = new(OnProgressUpdateAction);
                    IProgress<int> report = progress;
                    switch (target)
                    {
                        case "lexoffice":
                            await Task.Run(async () =>
                            {
                                try
                                {
                                    LexOfficeClient handler = new(LexOfficeToken);
                                    List<LexContact> customers = await handler.GetContactsAsync(LexContactType.Customer);
                                    List<Customer3d>? parsedCustomers =
                                        customers?.Select(customer => new Customer3d()
                                        {
                                            Id = customer.Id,
                                            Handler = LexOfficeClient.HandlerName,
                                            IsCompany = customer.Company is not null,
                                            Name = customer.Company is not null ? customer.Company.Name : customer.Person.FirstName,
                                            LastName = customer.Person is not null ? customer.Person.LastName : "",
                                            EmailAddresses = customer.EmailAddresses?
                                                .SelectMany(emailList => emailList.Value.Select(email => new Email()
                                                {
                                                    Id = Guid.NewGuid(),
                                                    EmailAddress = email
                                                })).ToList(),
                                            Addresses = customer.Addresses?
                                                .SelectMany(addressList => addressList.Value.Select(address => new Address()
                                                {
                                                    Id = Guid.NewGuid(),
                                                    Street = address.Street,
                                                    City = address.City,
                                                    Zip = address.Zip,
                                                    CountryCode = address.CountryCode,
                                                    CustomerId = customer.Id,
                                                    Supplement = address.Supplement,
                                                })).ToList(),
                                            PhoneNumbers = customer.PhoneNumbers?
                                                .SelectMany(numberList => numberList.Value.Select(number => new PhoneNumber()
                                                {
                                                    Id = Guid.NewGuid(),
                                                    Phone = number
                                                })).ToList(),
                                        }).ToList();
                                    int count = parsedCustomers?.Count ?? 0;
                                    //DispatchManager.UpdateUIThreadSave(() => { IsSyncing = true; });
                                    int lastProgress = -1;
                                    for (int i = 0; i < count; i++)
                                    {
                                        Customer3d customer = parsedCustomers[i];
                                        await DatabaseHandler.Instance.SetCustomerWithChildrenAsync(customer);

                                        double currentProgress = i / (double)count * 100f;
                                        int roundedProgress = Convert.ToInt32(currentProgress);
                                        if (roundedProgress > lastProgress)
                                        {
                                            lastProgress = roundedProgress;
                                            report.Report(lastProgress);
                                        }
                                    }
                                    await DispatchManager.UpdateUIThreadSaveAsync(async () =>
                                    {
                                        await _dialogCoordinator.ShowMessageAsync(this,
                                            Strings.DialogSyncCompletedHeadline,
                                            string.Format(Strings.DialogSyncCompletedFormatContent,
                                            Strings.Customers, count),
                                            MessageDialogStyle.Affirmative,
                                            new MetroDialogSettings()
                                            {
                                                AffirmativeButtonText = Strings.OK,
                                            });
                                    });
                                }
                                catch (Exception exc)
                                {
                                    LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                                    EventManager.Instance.LogError(exc);
                                }
                            });
                            break;
                        default:
                            break;
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }

        //public ICommand GetAccessTokenCommand => new RelayCommand(async (p) => await GetAccessTokenAction(p), p => GetAccessTokenCommand_CanExecute());
        bool GetAccessTokenCommand_CanExecute() => EnableLexOfficeSync;// && !IsSyncing && !IsBusy;
        [RelayCommand(CanExecute = nameof(GetAccessTokenCommand_CanExecute))]
        async Task GetAccessToken(object parameter)
        {
            try
            {
                if (IsSyncing) return;
                if (parameter is string target)
                {
                    // https://app.lexoffice.de/settings/#/public-api
                    //await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++ );
                    switch (target)
                    {
                        case "lexoffice":
                            await ConfirmExternalUriHelper.OpenExternalUriAsync("https://app.lexoffice.de/settings/#/public-api", this, _dialogCoordinator);
                            break;
                        default:
                            break;
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand AddAccessTokenCommand => new RelayCommand(async (p) => await AddAccessTokenAction(p), p => GetAccessTokenCommand_CanExecute());
        [RelayCommand]
        async Task AddAccessToken(object parameter)
        {
            try
            {
                if (parameter is string target)
                {
                    // https://app.lexoffice.de/settings/#/public-api
                    //await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++ );
                    switch (target)
                    {
                        case "lexoffice":
                            LoginDialogData input = await _dialogCoordinator.ShowLoginAsync(this,
                                Strings.DialogAddAccessTokenHeadline,
                                string.Format(Strings.DialogAddAccessTokenFormatContent, Strings.LexOffice),
                                new LoginDialogSettings()
                                {
                                    ShouldHideUsername = true,
                                    AffirmativeButtonText = HasToken ? Strings.Save : Strings.Add,
                                    PasswordWatermark = $"{Strings.AccessToken}...",
                                    EnablePasswordPreview = true,
                                    InitialPassword = LexOfficeToken,
                                });

                            if (input is not null)
                            {
                                await DispatchManager.UpdateUIThreadSaveAsync(() => LexOfficeToken = input.Password);
                            }
                            break;
                        default:
                            break;
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand CreateNewAccountCommand => new RelayCommand(async (p) => await CreateNewAccountAction(p));
        [RelayCommand]
        async Task CreateNewAccount(object parameter)
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (parameter is string target)
                {
                    string uri = string.Empty;
                    uri = target switch
                    {
                        "lexoffice" => GlobalStaticConfiguration.LexOffice_RefUri,
                        "sevdesk" => GlobalStaticConfiguration.SevDesk_RefUri,
                        _ => string.Empty,
                    };
                    if (!string.IsNullOrEmpty(uri))
                    {
                        await ConfirmExternalUriHelper.OpenExternalUriAsync(uri, this, _dialogCoordinator);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }
        #endregion

        #endregion

        #region Methods

        #region ProgressUpdate
        void OnProgressUpdateAction(int progress)
        {
            Progress = progress;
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

        #endregion
    }

}
