using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    class SettingsCompanyInfoViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        #region Module
        int _progress = 0;
        public int Progress
        {
            get => _progress;
            set
            {
                if (value == _progress)
                    return;
                _progress = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region CompanyInfos
        bool _addCompanyInfoToExport = true;
        public bool AddCompanyInfoToExport
        {
            get => _addCompanyInfoToExport;
            set
            {
                if (value == _addCompanyInfoToExport)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddCompanyInfo, value);
                }
                _addCompanyInfoToExport = value;
                OnPropertyChanged();
            }
        }

        bool _enableLexOfficeSync = false;
        public bool EnableLexOfficeSync
        {
            get => _enableLexOfficeSync;
            set
            {
                if (value == _enableLexOfficeSync)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.LexOffice_EnableLexOfficeSync, value);
                }
                _enableLexOfficeSync = value;
                OnPropertyChanged();
            }
        }

        bool _darkBackground = false;
        public bool DarkBackground
        {
            get => _darkBackground;
            set
            {
                if (value == _darkBackground)
                    return;
                _darkBackground = value;
                OnPropertyChanged();
            }
        }

        string _companyName = string.Empty;
        public string CompanyName
        {
            get => _companyName;
            set
            {
                if (value == _companyName)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Name, value);
                }
                _companyName = value;
                OnPropertyChanged();
            }
        }

        string _companyAddress = string.Empty;
        public string CompanyAddress
        {
            get => _companyAddress;
            set
            {
                if (value == _companyAddress)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Address, value);
                }
                _companyAddress = value;
                OnPropertyChanged();
            }
        }

        string _companyCity = string.Empty;
        public string CompanyCity
        {
            get => _companyCity;
            set
            {
                if (value == _companyCity)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_City, value);
                }
                _companyCity = value;
                OnPropertyChanged();
            }
        }

        string _companyZipCode = string.Empty;
        public string CompanyZipCode
        {
            get => _companyZipCode;
            set
            {
                if (value == _companyZipCode)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_ZipCode, value);
                }
                _companyZipCode = value;
                OnPropertyChanged();
            }
        }

        string _companyCountry = string.Empty;
        public string CompanyCountry
        {
            get => _companyCountry;
            set
            {
                if (value == _companyCountry)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Country, value);
                }
                _companyCountry = value;
                OnPropertyChanged();
            }
        }

        string _companyVatId = string.Empty;
        public string CompanyVatId
        {
            get => _companyVatId;
            set
            {
                if (value == _companyVatId)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_VatId, value);
                }
                _companyVatId = value;
                OnPropertyChanged();
            }
        }

        string _companyPhoneNumber = string.Empty;
        public string CompanyPhoneNumber
        {
            get => _companyPhoneNumber;
            set
            {
                if (value == _companyPhoneNumber)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Phone, value);
                }
                _companyPhoneNumber = value;
                OnPropertyChanged();
            }
        }

        string _companyFaxNumber = string.Empty;
        public string CompanyFaxNumber
        {
            get => _companyFaxNumber;
            set
            {
                if (value == _companyFaxNumber)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Fax, value);
                }
                _companyFaxNumber = value;
                OnPropertyChanged();
            }
        }

        string _companyWebsite = string.Empty;
        public string CompanyWebsite
        {
            get => _companyWebsite;
            set
            {
                if (value == _companyWebsite)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Website, value);
                }
                _companyWebsite = value;
                OnPropertyChanged();
            }
        }

        string _companyEmail = string.Empty;
        public string CompanyEmail
        {
            get => _companyEmail;
            set
            {
                if (value == _companyEmail)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Email, value);
                }
                _companyEmail = value;
                OnPropertyChanged();
            }
        }

        string _companyLogoPath = string.Empty;
        public string CompanyLogoPath
        {
            get => _companyLogoPath;
            set
            {
                if (value == _companyLogoPath)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_LogoPath, value);
                }
                _companyLogoPath = value;
                OnPropertyChanged();
            }
        }

        byte[] _companyLogo = new byte[0];
        public byte[] CompanyLogo
        {
            get => _companyLogo;
            set
            {
                if (value == _companyLogo)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Logo, value);
                }
                _companyLogo = value;
                OnPropertyChanged();
            }
        }

        int _maxLogoWidth = 250;
        public int MaxLogoWidth
        {
            get => _maxLogoWidth;
            set
            {
                if (value == _maxLogoWidth)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_LogoWidth, value);
                }
                _maxLogoWidth = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #endregion   

        #region Constructor, LoadSettings
        public SettingsCompanyInfoViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;

            //Task.Run(async () => await OnViewVisibleAsync());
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
                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            AddCompanyInfoToExport = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Exporter_AddCompanyInfo);
                            CompanyName = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Name);
                            CompanyAddress = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Address);
                            CompanyCity = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_City);
                            CompanyZipCode = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_ZipCode);
                            CompanyCountry = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Country);
                            CompanyVatId = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_VatId);
                            CompanyPhoneNumber = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Phone);
                            CompanyFaxNumber = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Fax);
                            CompanyWebsite = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Website);
                            CompanyEmail = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_Email);
                            CompanyLogoPath = DatabaseHandler.Instance.GetSettingsObject<string>(settings, ApplicationSettingsKey.Company_LogoPath);
                            CompanyLogo = DatabaseHandler.Instance.GetSettingsObject<byte[]>(settings, ApplicationSettingsKey.Company_Logo, new byte[0]);
                            MaxLogoWidth = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Company_LogoWidth, 250);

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
        public ICommand SelectLogoCommand => new RelayCommand(async (p) => await SelectLogoAction());
        async Task SelectLogoAction()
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
                await LoadDatabaseSettingsAction();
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
