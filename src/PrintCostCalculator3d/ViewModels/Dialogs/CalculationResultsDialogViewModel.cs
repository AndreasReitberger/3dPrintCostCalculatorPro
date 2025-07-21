using AndreasReitberger.Print3d.Utilities;
using CommunityToolkit.Mvvm.Messaging;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Events;
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Models.Syncfusion;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Views.Dialogs;
using Syncfusion.UI.Xaml.Charts;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class CalculationResultsDialogViewModel : ViewModelBase
    {

        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Fields
        public SfChart? chart;
        #endregion

        #region Properties

        [ObservableProperty]
        string name = string.Empty;

        [ObservableProperty]
        Calculation3d selectedCalculation;

        [ObservableProperty]
        bool hasWorksteps = false;

        [ObservableProperty]
        bool materialCostsCombined = false;

        [ObservableProperty]
        double price = 0;

        [ObservableProperty]
        double totalMachineCosts = 0;

        [ObservableProperty]
        double totalMaterialCosts = 0;

        [ObservableProperty]
        double totalWorkstepCosts = 0;

        [ObservableProperty]
        double totalCustomAdditionsCosts = 0;

        [ObservableProperty]
        double totalRatesCosts = 0;

        [ObservableProperty]
        DateTime date = DateTime.Now;

        #region CompanyInfos

        [ObservableProperty]
        string companyName = string.Empty;
        partial void OnCompanyNameChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Name, value);
            }
        }

        [ObservableProperty]
        string companyAddress = string.Empty;
        partial void OnCompanyAddressChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Address, value);
            }
        }

        [ObservableProperty]
        string companyCity = string.Empty;
        partial void OnCompanyCityChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_City, value);
            }
        }

        [ObservableProperty]
        string companyZipCode = string.Empty;
        partial void OnCompanyZipCodeChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_ZipCode, value);
            }
        }

        [ObservableProperty]
        string companyCountry = string.Empty;
        partial void OnCompanyCountryChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Country, value);
            }
        }

        [ObservableProperty]
        string companyVatId = string.Empty;
        partial void OnCompanyVatIdChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_VatId, value);
            }
        }

        [ObservableProperty]
        string companyPhoneNumber = string.Empty;
        partial void OnCompanyPhoneNumberChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Phone, value);
            }
        }

        [ObservableProperty]
        string companyFaxNumber = string.Empty;
        partial void OnCompanyFaxNumberChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Fax, value);
            }
        }

        [ObservableProperty]
        string companyWebsite = string.Empty;
        partial void OnCompanyWebsiteChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Website, value);
            }
        }

        [ObservableProperty]
        string companyEmail = string.Empty;
        partial void OnCompanyEmailChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Email, value);
            }
        }

        [ObservableProperty]
        string companyLogoPath = string.Empty;
        partial void OnCompanyLogoPathChanged(string value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_LogoPath, value);
            }
        }

        [ObservableProperty]
        byte[] companyLogo = [];
        partial void OnCompanyLogoChanged(byte[] value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_Logo, value);
            }
        }

        [ObservableProperty]
        int companyLogoWidth = 250;
        partial void OnCompanyLogoWidthChanged(int value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_LogoWidth, value);
            }
        }
        #endregion

        #region Expander

        [ObservableProperty]
        bool expandProfileView;
        partial void OnExpandProfileViewChanged(bool value)
        {
            if (value)
            {
                ResizeProfile(false);
            }
        }

        bool _canProfileWidthChange = true;
        double _tempProfileWidth;

        [ObservableProperty]
        GridLength profileWidth = new(1, GridUnitType.Star);
        partial void OnProfileWidthChanged(GridLength value)
        {
            if (_canProfileWidthChange)
                ResizeProfile(true);
        }

        #endregion

        #region Visual

        [ObservableProperty]
        bool showLegend = false;

        [ObservableProperty]
        bool showFileNames = true;

        #endregion

        #endregion

        #region Settings
        [ObservableProperty]
        bool addCompanyInfo = false;
        partial void OnAddCompanyInfoChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddCompanyInfo, value);
            }
        }

        [ObservableProperty]
        bool addLogo = false;
        partial void OnAddLogoChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddLogo, value);
            }
        }

        [ObservableProperty]
        bool addVatId = false;
        partial void OnAddVatIdChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddVatId, value);
            }
        }

        [ObservableProperty]
        bool addPhoneNumber = false;
        partial void OnAddPhoneNumberChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddPhoneNumber, value);
            }
        }

        [ObservableProperty]
        bool addFaxNumber = false;
        partial void OnAddFaxNumberChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddFaxNumber, value);
            }
        }

        [ObservableProperty]
        bool addEmail = false;
        partial void OnAddEmailChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddEmail, value);
            }
        }

        [ObservableProperty]
        bool addWebsite = false;
        partial void OnAddWebsiteChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddWebsite, value);
            }
        }

        [ObservableProperty]
        bool addCustomer = false;
        partial void OnAddCustomerChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddCustomer, value);
            }
        }

        [ObservableProperty]
        bool addDate = false;
        partial void OnAddDateChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddDate, value);
            }
        }

        [ObservableProperty]
        bool addDetailedCostBreakdown = false;
        partial void OnAddDetailedCostBreakdownChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddDetailedCostBreakdown, value);
            }
        }

        [ObservableProperty]
        bool addFileList = false;
        partial void OnAddFileListChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddFileList, value);
            }
        }

        [ObservableProperty]
        bool addAttributionLineToExportedFile = true;
        partial void OnAddAttributionLineToExportedFileChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddAttributionLine, value);
            }
        }

        [ObservableProperty]
        bool showMarginOnCustomerExports = false;
        partial void OnShowMarginOnCustomerExportsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_ShowMarginOnCustomerExports, value);
            }
        }

        [ObservableProperty]
        bool addChart = false;
        partial void OnAddChartChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddChart, value);
            }
        }
        #endregion

        #region Chart
        [ObservableProperty]
        ObservableCollection<Calculation3dChartItem> costs = [];

        [ObservableProperty]
        ObservableCollection<Calculation3dChartItem> machineCosts = [];

        [ObservableProperty]
        ObservableCollection<Calculation3dChartItem> materialUsage = [];

        [ObservableProperty]
        ObservableCollection<Calculation3dChartItem> materialCosts = [];

        [ObservableProperty]
        ObservableCollection<Calculation3dChartItem> workstepCosts = [];

        [ObservableProperty]
        ObservableCollection<Calculation3dChartItem> customAdditionsCosts = [];

        [ObservableProperty]
        ObservableCollection<Calculation3dChartItem> ratesCosts = [];

        #endregion

        #region Constructor
        public CalculationResultsDialogViewModel(
            Action<CalculationResultsDialogViewModel> saveCommand,
            Action<CalculationResultsDialogViewModel> cancelHandler,
            Calculation3d Calculation,
            IDialogCoordinator dialogCoordinator
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            _dialogCoordinator = dialogCoordinator;
            SelectedCalculation = Calculation;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            LoadDetails();
            Task.Run(async () => await OnDialogVisibleAsync());
            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, this.GetType().Name));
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
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
                    [
                        ApplicationSettingsKey.Exporter_AddCompanyInfo,
                        ApplicationSettingsKey.Exporter_AddLogo,
                        ApplicationSettingsKey.Exporter_AddVatId,
                        ApplicationSettingsKey.Exporter_AddPhoneNumber,
                        ApplicationSettingsKey.Exporter_AddFaxNumber,
                        ApplicationSettingsKey.Exporter_AddEmail,
                        ApplicationSettingsKey.Exporter_AddWebsite,
                        ApplicationSettingsKey.Exporter_AddCustomer,
                        ApplicationSettingsKey.Exporter_AddDate,
                        ApplicationSettingsKey.Exporter_AddDetailedCostBreakdown,
                        ApplicationSettingsKey.Exporter_ShowMarginOnCustomerExports,
                        ApplicationSettingsKey.Exporter_AddFileList,
                        ApplicationSettingsKey.Exporter_AddAttributionLine,
                        ApplicationSettingsKey.Exporter_AddChart,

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

                            AddCompanyInfo = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddCompanyInfo, false);
                            AddLogo = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddLogo, false);
                            AddVatId = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddVatId, false);
                            AddPhoneNumber = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddPhoneNumber, false);
                            AddFaxNumber = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddFaxNumber, false);
                            AddEmail = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddEmail, false);
                            AddWebsite = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddWebsite, false);
                            AddCustomer = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddCustomer, false);
                            AddDate = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddDate, false);
                            AddDetailedCostBreakdown = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddDetailedCostBreakdown, true);
                            AddFileList = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddFileList, true);
                            AddAttributionLineToExportedFile = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddAttributionLine, true);
                            ShowMarginOnCustomerExports = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_ShowMarginOnCustomerExports, false);
                            AddChart = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddChart, true);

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
                            CompanyLogo = DatabaseHandler.GetSettingsObject<byte[]>(settings, ApplicationSettingsKey.Company_Logo, new byte[0]);
                            CompanyLogoWidth = DatabaseHandler.GetSettingsObject(settings, ApplicationSettingsKey.Company_LogoWidth, 250);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(CalculationResultsDialogViewModel));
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

        #region Settings
        public ICommand ShowQuickSettingsCommand => new RelayCommand(async (p) => await ShowQuickSettingsAction());
        async Task ShowQuickSettingsAction()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.Settings };
                QuickSettingsDialogViewModel viewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    if (instance?.SettingsChanged ?? false)
                    {
                        await Task.Run(async () => await LoadDatabaseSettingsAction());
                        WeakReferenceMessenger.Default.Send(new SettingsChangedEventArgs());
                    }
                    //LoadSettings();
                }, async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    if (instance?.SettingsChanged ?? false)
                    {
                        await Task.Run(async () => await LoadDatabaseSettingsAction());
                        WeakReferenceMessenger.Default.Send(new SettingsChangedEventArgs());
                    }
                },
                _dialogCoordinator,
                2
                );

                _dialog.Content = new QuickSettingsDialogView()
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
        #endregion

        public ICommand SaveCalculationCommand => new RelayCommand(async (p) => await SaveCalculationAction(p));
        async Task SaveCalculationAction(object paramter)
        {
            try
            {
                if (paramter is string target)
                {
                    //string currencyCulture = await DatabaseHandler.Instance.GetSettingsObjectAsync(ApplicationSettingsKey.General_OverwriteCultureCode, "en-US");
                    //CultureInfo currentCulture = CultureInfo.CurrentCulture; //new CultureInfo(currencyCulture);

                    string filePath = string.Empty;
                    string fileName = SelectedCalculation?.Name;
                    if (SelectedCalculation?.Customer is not null)
                    {
                        fileName += $"_{SelectedCalculation.Customer?.FullName}";
                    }
                    switch (target)
                    {
                        case "Pdf":
                            filePath = FileManager.SaveFile(StaticStrings.FilterPdfFile, file: fileName);
                            if (!string.IsNullOrEmpty(filePath))
                            {
                                CalculationExporterSettings settings = new()
                                {
                                    Type = PdfExportType.Default,
                                    AddCompanyInfo = AddCompanyInfo,
                                    AddLogo = AddLogo,
                                    AddVatId = AddVatId,
                                    AddPhoneNumber = AddPhoneNumber,
                                    AddFaxNumber = AddFaxNumber,
                                    AddEmail = AddEmail,
                                    AddWebsite = AddWebsite,
                                    AddCustomer = AddCustomer,
                                    AddDate = AddDate,
                                    AddDetailedCostBreakdown = AddDetailedCostBreakdown,
                                    AddFileList = AddFileList,
                                    AddChart = AddChart,
                                    AddAttribution = AddAttributionLineToExportedFile,
                                    ShowMarginOnCustomerExports = ShowMarginOnCustomerExports,

                                    CompanyName = CompanyName,
                                    CompanyAddress = CompanyAddress,
                                    CompanyZip = CompanyZipCode,
                                    CompanyCity = CompanyCity,
                                    CompanyFax = CompanyFaxNumber,
                                    CompanyPhone = CompanyPhoneNumber,
                                    CompanyMail = CompanyEmail,
                                    CompanyWebsite = CompanyWebsite,
                                    Logo = CompanyLogo,
                                    LogoWidth = CompanyLogoWidth,

                                    Date = Date,
                                };
                                PdfHandler.ExportToPdf(SelectedCalculation, filePath, settings, chart, CultureInfo.CurrentCulture);
                            }
                            break;
                        case "PdfCustomer":
                            filePath = FileManager.SaveFile(StaticStrings.FilterPdfFile, file: $"{Strings.Customer}_{fileName}");
                            if (!string.IsNullOrEmpty(filePath))
                            {
                                CalculationExporterSettings settingsCustomer = new()
                                {
                                    Type = PdfExportType.Customer,
                                    AddCompanyInfo = AddCompanyInfo,
                                    AddLogo = AddLogo,
                                    AddVatId = AddVatId,
                                    AddPhoneNumber = AddPhoneNumber,
                                    AddFaxNumber = AddFaxNumber,
                                    AddEmail = AddEmail,
                                    AddWebsite = AddWebsite,
                                    AddCustomer = AddCustomer,
                                    AddDate = AddDate,
                                    AddDetailedCostBreakdown = AddDetailedCostBreakdown,
                                    AddFileList = AddFileList,
                                    AddChart = AddChart,
                                    AddAttribution = AddAttributionLineToExportedFile,
                                    ShowMarginOnCustomerExports = ShowMarginOnCustomerExports,

                                    CompanyName = CompanyName,
                                    CompanyAddress = CompanyAddress,
                                    CompanyZip = CompanyZipCode,
                                    CompanyCity = CompanyCity,
                                    CompanyFax = CompanyFaxNumber,
                                    CompanyPhone = CompanyPhoneNumber,
                                    CompanyMail = CompanyEmail,
                                    CompanyWebsite = CompanyWebsite,
                                    Logo = CompanyLogo,
                                    LogoWidth = CompanyLogoWidth,

                                    Date = Date,
                                };
                                PdfHandler.ExportToPdf(SelectedCalculation, filePath, settingsCustomer, chart, CultureInfo.CurrentCulture);
                            }
                            break;
                        case "Excel":
                            filePath = FileManager.SaveFile(filter: StaticStrings.FilterExcelFile, file: fileName);
                            if (!string.IsNullOrEmpty(filePath))
                            {
                                try
                                {
                                    ObservableCollection<Calculation3d> calculations =
                                    [
                                        SelectedCalculation
                                    ];
                                    bool result = ExcelHandler.ExportCaclulations(calculations, filePath, CultureInfo.CurrentCulture, false);
                                }
                                catch (Exception exc)
                                {
                                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                                        Strings.DialogSaveCalculationFailedHeadline,
                                        Strings.DialogSaveCalculationFailedContent
                                        );
                                    LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                                    EventManager.Instance.LogError(exc);
                                }
                            }
                            break;
                        case "ExcelTemplate":

                            CustomDialog _dialog = new()
                            {
                                Title = Strings.ExcelExporter,
                            };
                            SelectExcelExportTemplateDialogViewModel dialogViewModel = new(async instance =>
                            {
                                filePath = FileManager.SaveFile(StaticStrings.FilterPdfFile, file: fileName);
                                ExcelHandler.WriteCalculationToExporterTemplate(SelectedCalculation, filePath, instance.SelectedTemplate, CultureInfo.CurrentCulture);
                                await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);

                            }, instance =>
                            {
                                _dialogCoordinator?.HideMetroDialogAsync(this, _dialog);
                            }
                            , _dialogCoordinator
                            );

                            _dialog.Content = new SelectExcelExportTemplateDialog()
                            {
                                DataContext = dialogViewModel
                            };
                            await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
                            break;
                        case "Default":
                        default:
                            filePath = FileManager.SaveFile(StaticStrings.FilterCalculationFileLibrary, SelectedCalculation?.Name);
                            bool res = Calculator3dExporter.EncryptAndSerialize(filePath, SelectedCalculation);
                            if (res)
                            {
                                _ = await _dialogCoordinator.ShowMessageAsync(this,
                                    Strings.DialogCalculationSaveSuccessHeadline,
                                    Strings.DialogCalculationSaveSuccessContent
                                    );
                                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventCalculationSavedFormated, SelectedCalculation.Name, filePath));
                            }
                            break;
                    }
                    if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
                    {
                        MessageDialogResult openFile = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogExportToFileSucceededHeadline,
                            string.Format(Strings.DialogExportToFileSucceededForamtedContent, filePath),
                            MessageDialogStyle.AffirmativeAndNegativeAndSingleAuxiliary, new MetroDialogSettings()
                            {
                                AffirmativeButtonText = Strings.OpenFile,
                                FirstAuxiliaryButtonText = Strings.OpenFolder,
                                NegativeButtonText = Strings.Close,
                            });
                        if (openFile == MessageDialogResult.Affirmative)
                        {
                            FileManager.OpenFileOrParentFolder(filePath);
                        }
                        else if (openFile == MessageDialogResult.FirstAuxiliary)
                        {
                            FileManager.OpenFileOrParentFolder(filePath, true);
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

        public ICommand SelectedPrinterChangedCommand => new RelayCommand((p) => SelectedPrinterChangedAction());
        void SelectedPrinterChangedAction()
        {
            try
            {
                // Reload details
                if (SelectedCalculation?.Printer is not null)
                {
                    LoadDetails();
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand SelectedMaterialChangedCommand => new RelayCommand((p) => SelectedMaterialChangedAction());
        void SelectedMaterialChangedAction()
        {
            try
            {
                // Reload details
                if (SelectedCalculation?.Material is not null)
                {
                    SelectedCalculation.CalculateCosts();
                    LoadDetails();
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion

        #region Methods
        void LoadDetails()
        {
            SelectedCalculation?.CalculateCosts();
            HasWorksteps = SelectedCalculation.WorkSteps.Count > 0;
            MaterialCostsCombined = SelectedCalculation.CombineMaterialCosts;

            Costs = [.. PrintCalculator3d.GetCosts(SelectedCalculation)];

            MaterialCosts = [.. PrintCalculator3d.GetMaterialCosts(SelectedCalculation)];
            TotalMaterialCosts = MaterialCosts.Sum(i => i.Value);
            foreach (var cost in MaterialCosts)
            {
                Costs.Add(cost);
            }

            MachineCosts = [.. PrintCalculator3d.GetMachineCosts(SelectedCalculation)];
            TotalMachineCosts = MachineCosts.Sum(i => i.Value);
            foreach (var cost in MachineCosts)
            {
                Costs.Add(cost);
            }

            Costs = [.. SharedCalculatorInstance.GetLocalizedChartItems(Costs.ToList())];
            WorkstepCosts = [.. SharedCalculatorInstance.GetLocalizedChartItems(PrintCalculator3d.GetWorkstepCosts(SelectedCalculation))];
            TotalWorkstepCosts = WorkstepCosts.Sum(i => i.Value);

            CustomAdditionsCosts = [.. SharedCalculatorInstance.GetLocalizedChartItems(PrintCalculator3d.GetCustomAdditionsCosts(SelectedCalculation))];
            TotalCustomAdditionsCosts = CustomAdditionsCosts.Sum(i => i.Value);

            RatesCosts = [.. SharedCalculatorInstance.GetLocalizedChartItems(PrintCalculator3d.GetRatesCosts(SelectedCalculation))];
            TotalRatesCosts = RatesCosts.Sum(i => i.Value);
        }

        #region Expander
        void ResizeProfile(bool dueToChangedSize)
        {
            _canProfileWidthChange = false;

            if (dueToChangedSize)
            {
                ExpandProfileView = Math.Abs(ProfileWidth.Value - GlobalStaticConfiguration.CalculationView_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix;
            }
            else
            {
                if (ExpandProfileView)
                {
                    ProfileWidth = Math.Abs(_tempProfileWidth - GlobalStaticConfiguration.CalculationView_WidthCollapsed) < GlobalStaticConfiguration.FloatPointFix ?
                        new GridLength(GlobalStaticConfiguration.CalculationView_DefaultWidthExpanded) :
                        new GridLength(_tempProfileWidth);
                }
                else
                {
                    _tempProfileWidth = ProfileWidth.Value;
                    ProfileWidth = new GridLength(GlobalStaticConfiguration.Repetier_WidthCollapsed);
                }
            }

            _canProfileWidthChange = true;
        }
        #endregion

        #endregion

        #region LifeCycle
        async Task OnDialogVisibleAsync()
        {
            await Task.Run(async () =>
            {
                //await LoadPrintersAction();
                await LoadDatabaseSettingsAction();
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    OnPropertyChanged(nameof(IsLicenseValid));
                });
            });
        }
        #endregion
    }
}
