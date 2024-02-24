using AndreasReitberger.Print3d.Utilities;
using CommunityToolkit.Mvvm.Messaging;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Events;
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Models.Syncfusion;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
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
    public class CalculationResultsDialogViewModel : ViewModelBase
    {

        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Fields
        public SfChart? chart;
        #endregion

        #region Properties
        string _name = string.Empty;
        public string Name
        {
            get => _name;
            set
            {
                if (_name == value) return;
                _name = value;
                OnPropertyChanged();
            }
        }

        Calculation3d _selectedCalculation;
        public Calculation3d SelectedCalculation
        {
            get => _selectedCalculation;
            set
            {
                if (_selectedCalculation == value) return;
                _selectedCalculation = value;
                OnPropertyChanged();
            }
        }

        bool _hasWorksteps = false;
        public bool HasWorksteps
        {
            get => _hasWorksteps;
            set
            {
                if (_hasWorksteps == value) return;
                _hasWorksteps = value;
                OnPropertyChanged();
            }
        }

        bool _materialCostsCombined = false;
        public bool MaterialCostsCombined
        {
            get => _materialCostsCombined;
            set
            {
                if (_materialCostsCombined == value) return;
                _materialCostsCombined = value;
                OnPropertyChanged();
            }
        }

        double _price = 0;
        public double Price
        {
            get => _price;
            set
            {
                if (_price == value) return;
                _price = value;
                OnPropertyChanged();
            }
        }

        double _totalMachineCosts = 0;
        public double TotalMachineCosts
        {
            get => _totalMachineCosts;
            set
            {
                if (_totalMachineCosts == value) return;
                _totalMachineCosts = value;
                OnPropertyChanged();
            }
        }

        double _totalMaterialCosts = 0;
        public double TotalMaterialCosts
        {
            get => _totalMaterialCosts;
            set
            {
                if (_totalMaterialCosts == value) return;
                _totalMaterialCosts = value;
                OnPropertyChanged();
            }
        }

        double _totalWorkstepCosts = 0;
        public double TotalWorkstepCosts
        {
            get => _totalWorkstepCosts;
            set
            {
                if (_totalWorkstepCosts == value) return;
                _totalWorkstepCosts = value;
                OnPropertyChanged();
            }
        }

        double _totalCustomAdditionsCosts = 0;
        public double TotalCustomAdditionsCosts
        {
            get => _totalCustomAdditionsCosts;
            set
            {
                if (_totalCustomAdditionsCosts == value) return;
                _totalCustomAdditionsCosts = value;
                OnPropertyChanged();
            }
        }

        double _totalRatesCosts = 0;
        public double TotalRatesCosts
        {
            get => _totalRatesCosts;
            set
            {
                if (_totalRatesCosts == value) return;
                _totalRatesCosts = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<Calculation3d> _calculations = new();
        public ObservableCollection<Calculation3d> Calculations
        {
            get => _calculations;
            set
            {
                if (_calculations == value) return;
                _calculations = value;
                OnPropertyChanged();
            }
        }

        DateTime _date = DateTime.Now;
        public DateTime Date
        {
            get => _date;
            set
            {
                if (value == _date)
                    return;
                _date = value;
                OnPropertyChanged();
            }
        }

        #region CompanyInfos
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

        byte[] _companyLogo = Array.Empty<byte>();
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

        int _companyLogoWidth = 250;
        public int CompanyLogoWidth
        {
            get => _companyLogoWidth;
            set
            {
                if (value == _companyLogoWidth)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Company_LogoWidth, value);
                }
                _companyLogoWidth = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Expander

        bool _expandProfileView;
        public bool ExpandProfileView
        {
            get => _expandProfileView;
            set
            {
                if (value == _expandProfileView)
                    return;
                _expandProfileView = value;
                if (_canProfileWidthChange)
                {
                    ResizeProfile(false);
                }
                OnPropertyChanged();
                //ShowLegend = !ExpandProfileView;
            }
        }

        bool _canProfileWidthChange = true;
        double _tempProfileWidth;

        GridLength _profileWidth = new(1, GridUnitType.Star);
        public GridLength ProfileWidth
        {
            get => _profileWidth;
            set
            {
                if (value == _profileWidth)
                    return;
                _profileWidth = value;
                if (_canProfileWidthChange)
                    ResizeProfile(true);
                OnPropertyChanged();
            }
        }
        #endregion

        #region Visual

        bool _showLegend = false;
        public bool ShowLegend
        {
            get => _showLegend;
            set
            {
                if (_showLegend == value) return;
                _showLegend = value;
                OnPropertyChanged();
            }
        }

        bool _showFileNames = true;
        public bool ShowFileNames
        {
            get => _showFileNames;
            set
            {
                if (_showFileNames == value) return;
                _showFileNames = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #endregion

        #region Settings
        bool _addCompanyInfo = false;
        public bool AddCompanyInfo
        {
            get => _addCompanyInfo;
            set
            {
                if (_addCompanyInfo == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddCompanyInfo, value);
                }
                _addCompanyInfo = value;
                OnPropertyChanged();
            }
        }

        bool _addLogo = false;
        public bool AddLogo
        {
            get => _addLogo;
            set
            {
                if (_addLogo == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddLogo, value);
                }
                _addLogo = value;
                OnPropertyChanged();
            }
        }

        bool _addVatId = false;
        public bool AddVatId
        {
            get => _addVatId;
            set
            {
                if (_addVatId == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddVatId, value);
                }
                _addVatId = value;
                OnPropertyChanged();
            }
        }

        bool _addPhoneNumber = false;
        public bool AddPhoneNumber
        {
            get => _addPhoneNumber;
            set
            {
                if (_addPhoneNumber == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddPhoneNumber, value);
                }
                _addPhoneNumber = value;
                OnPropertyChanged();
            }
        }

        bool _addFaxNumber = false;
        public bool AddFaxNumber
        {
            get => _addFaxNumber;
            set
            {
                if (_addFaxNumber == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddFaxNumber, value);
                }
                _addFaxNumber = value;
                OnPropertyChanged();
            }
        }

        bool _addEmail = false;
        public bool AddEmail
        {
            get => _addEmail;
            set
            {
                if (_addEmail == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddEmail, value);
                }
                _addEmail = value;
                OnPropertyChanged();
            }
        }

        bool _addWebsite = false;
        public bool AddWebsite
        {
            get => _addWebsite;
            set
            {
                if (_addWebsite == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddWebsite, value);
                }
                _addWebsite = value;
                OnPropertyChanged();
            }
        }

        bool _addCustomer = false;
        public bool AddCustomer
        {
            get => _addCustomer;
            set
            {
                if (_addCustomer == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddCustomer, value);
                }
                _addCustomer = value;
                OnPropertyChanged();
            }
        }

        bool _addDate = false;
        public bool AddDate
        {
            get => _addDate;
            set
            {
                if (_addDate == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddDate, value);
                }
                _addDate = value;
                OnPropertyChanged();
            }
        }

        bool _addDetailedCostBreakdown = false;
        public bool AddDetailedCostBreakdown
        {
            get => _addDetailedCostBreakdown;
            set
            {
                if (_addDetailedCostBreakdown == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddDetailedCostBreakdown, value);
                }
                _addDetailedCostBreakdown = value;
                OnPropertyChanged();
            }
        }

        bool _addFileList = false;
        public bool AddFileList
        {
            get => _addFileList;
            set
            {
                if (_addFileList == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddFileList, value);
                }
                _addFileList = value;
                OnPropertyChanged();
            }
        }

        bool _addAttributionLineToExportedFile = true;
        public bool AddAttributionLineToExportedFile
        {
            get => _addAttributionLineToExportedFile;
            set
            {
                if (_addAttributionLineToExportedFile == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddAttributionLine, value);
                }
                _addAttributionLineToExportedFile = value;
                OnPropertyChanged();
            }
        }

        bool _showMarginOnCustomerExports = false;
        public bool ShowMarginOnCustomerExports
        {
            get => _showMarginOnCustomerExports;
            set
            {
                if (_showMarginOnCustomerExports == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_ShowMarginOnCustomerExports, value);
                }
                _showMarginOnCustomerExports = value;
                OnPropertyChanged();
            }
        }

        bool _addChart = false;
        public bool AddChart
        {
            get => _addChart;
            set
            {
                if (_addChart == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddChart, value);
                }
                _addChart = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Chart
        ObservableCollection<Calculation3dChartItem> _costs = new();
        public ObservableCollection<Calculation3dChartItem> Costs
        {
            get => _costs;
            set
            {
                if (_costs == value) return;
                _costs = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<Calculation3dChartItem> _machineCosts = new();
        public ObservableCollection<Calculation3dChartItem> MachineCosts
        {
            get => _machineCosts;
            set
            {
                if (_machineCosts == value) return;
                _machineCosts = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<Calculation3dChartItem> _materialUsage = new();
        public ObservableCollection<Calculation3dChartItem> MaterialUsage
        {
            get => _materialUsage;
            set
            {
                if (_materialUsage == value) return;
                _materialUsage = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<Calculation3dChartItem> _materialCosts = new();
        public ObservableCollection<Calculation3dChartItem> MaterialCosts
        {
            get => _materialCosts;
            set
            {
                if (_materialCosts == value) return;
                _materialCosts = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<Calculation3dChartItem> _workstepCosts = new();
        public ObservableCollection<Calculation3dChartItem> WorkstepCosts
        {
            get => _workstepCosts;
            set
            {
                if (_workstepCosts == value) return;
                _workstepCosts = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<Calculation3dChartItem> _customAdditionsCosts = new();
        public ObservableCollection<Calculation3dChartItem> CustomAdditionsCosts
        {
            get => _customAdditionsCosts;
            set
            {
                if (_customAdditionsCosts == value) return;
                _customAdditionsCosts = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<Calculation3dChartItem> _ratesCosts = new();
        public ObservableCollection<Calculation3dChartItem> RatesCosts
        {
            get => _ratesCosts;
            set
            {
                if (_ratesCosts == value) return;
                _ratesCosts = value;
                OnPropertyChanged();
            }
        }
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
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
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

                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            AddCompanyInfo = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddCompanyInfo, false);
                            AddLogo = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddLogo, false);
                            AddVatId = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddVatId, false);
                            AddPhoneNumber = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddPhoneNumber, false);
                            AddFaxNumber = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddFaxNumber, false);
                            AddEmail = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddEmail, false);
                            AddWebsite = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddWebsite, false);
                            AddCustomer = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddCustomer, false);
                            AddDate = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddDate, false);
                            AddDetailedCostBreakdown = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddDetailedCostBreakdown, true);
                            AddFileList = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddFileList, true);
                            AddAttributionLineToExportedFile = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddAttributionLine, true);
                            ShowMarginOnCustomerExports = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_ShowMarginOnCustomerExports, false);
                            AddChart = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddChart, true);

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
                            CompanyLogoWidth = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Company_LogoWidth, 250);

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
                    if (SelectedCalculation?.Customer != null)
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
                                    ObservableCollection<Calculation3d> calculations = new()
                                    {
                                        SelectedCalculation
                                    };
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
                if (SelectedCalculation?.Printer != null)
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
                if (SelectedCalculation?.Material != null)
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
