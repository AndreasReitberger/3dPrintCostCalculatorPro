using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsCompanyInfoViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        #region Module
        [ObservableProperty]
        public partial int Progress { get; set; } = 0;

        #endregion

        #region CompanyInfos
        [ObservableProperty]
        public partial bool AddCompanyInfoToExport { get; set; } = true;

        partial void OnAddCompanyInfoToExportChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddCompanyInfo, value);
            }
        }

        [ObservableProperty]
        public partial bool EnableLexOfficeSync { get; set; } = false;

        partial void OnEnableLexOfficeSyncChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.LexOffice_EnableLexOfficeSync, value);
            }
        }

        [ObservableProperty]
        public partial bool DarkBackground { get; set; } = false;

        [ObservableProperty]
        public partial string CompanyName { get; set; } = string.Empty;

        partial void OnCompanyNameChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Name, value);
            }
        }

        [ObservableProperty]
        public partial string CompanyAddress { get; set; } = string.Empty;

        partial void OnCompanyAddressChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Address, value);
            }
        }

        [ObservableProperty]
        public partial string CompanyCity { get; set; } = string.Empty;

        partial void OnCompanyCityChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_City, value);
            }
        }

        [ObservableProperty]
        public partial string CompanyZipCode { get; set; } = string.Empty;

        partial void OnCompanyZipCodeChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_ZipCode, value);
            }
        }

        [ObservableProperty]
        public partial string CompanyCountry { get; set; } = string.Empty;

        partial void OnCompanyCountryChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Country, value);
            }
        }

        [ObservableProperty]
        public partial string CompanyVatId { get; set; } = string.Empty;

        partial void OnCompanyVatIdChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_VatId, value);
            }
        }

        [ObservableProperty]
        public partial string CompanyPhoneNumber { get; set; } = string.Empty;

        partial void OnCompanyPhoneNumberChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Phone, value);
            }
        }

        [ObservableProperty]
        public partial string CompanyFaxNumber { get; set; } = string.Empty;

        partial void OnCompanyFaxNumberChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Fax, value);
            }
        }

        [ObservableProperty]
        public partial string CompanyWebsite { get; set; } = string.Empty;

        partial void OnCompanyWebsiteChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Website, value);
            }
        }

        [ObservableProperty]
        public partial string CompanyEmail { get; set; } = string.Empty;

        partial void OnCompanyEmailChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Email, value);
            }
        }

        [ObservableProperty]
        public partial string CompanyLogoPath { get; set; } = string.Empty;

        partial void OnCompanyLogoPathChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_LogoPath, value);
            }
        }

        [ObservableProperty]
        public partial byte[] CompanyLogo { get; set; } = [];

        partial void OnCompanyLogoChanged(byte[] value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Logo, value);
            }
        }

        [ObservableProperty]
        public partial int MaxLogoWidth { get; set; } = 250;

        partial void OnMaxLogoWidthChanged(int value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_LogoWidth, value);
            }
        }

        #endregion

        #endregion   

        #region Constructor, LoadSettings
        public SettingsCompanyInfoViewModel(IDialogCoordinator instance)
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
                        ApplicationSettingsKey.Exporter_AddCompanyInfo,
                        ApplicationSettingsKey.Company_Name,
                        ApplicationSettingsKey.Company_Address,
                        ApplicationSettingsKey.Company_City,
                        ApplicationSettingsKey.Company_ZipCode,
                        ApplicationSettingsKey.Company_Country,
                        ApplicationSettingsKey.Company_VatId,
                        ApplicationSettingsKey.Company_Phone,
                        ApplicationSettingsKey.Company_Fax,
                        ApplicationSettingsKey.Company_Website,
                        ApplicationSettingsKey.Company_Email,
                        ApplicationSettingsKey.Company_LogoPath,
                        ApplicationSettingsKey.Company_Logo,
                        ApplicationSettingsKey.Company_LogoWidth,
                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            AddCompanyInfoToExport = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Exporter_AddCompanyInfo);
                            CompanyName = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Name);
                            CompanyAddress = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Address);
                            CompanyCity = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_City);
                            CompanyZipCode = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_ZipCode);
                            CompanyCountry = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Country);
                            CompanyVatId = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_VatId);
                            CompanyPhoneNumber = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Phone);
                            CompanyFaxNumber = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Fax);
                            CompanyWebsite = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Website);
                            CompanyEmail = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Email);
                            CompanyLogoPath = DatabaseHandler.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_LogoPath);
                            CompanyLogo = DatabaseHandler.GetSettingsObject<byte[]>(settings, ApplicationSettingsKey.Company_Logo, []);
                            MaxLogoWidth = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Company_LogoWidth, 250);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsCompanyInfoViewModel));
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

        #region Logo
        //public ICommand SelectLogoCommand => new RelayCommand(async (p) => await SelectLogo());
        [RelayCommand]
        async Task SelectLogo()
        {
            try
            {
                string imagePath = FileManager.BrowseFile(Strings.FilterImageFile);
                if (!string.IsNullOrEmpty(imagePath))
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        CompanyLogoPath = imagePath;
                        CompanyLogo = ImageHelper.GetBytesFromImage(imagePath);
                    });
                }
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
