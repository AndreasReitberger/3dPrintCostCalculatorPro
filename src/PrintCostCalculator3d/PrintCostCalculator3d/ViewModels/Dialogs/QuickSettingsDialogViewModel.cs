using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public class QuickSettingsDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Module
        int _selectedTabIndex = 0;
        public int SelectedTabIndex
        {
            get => _selectedTabIndex;
            set
            {
                if (_selectedTabIndex == value) return;
                _selectedTabIndex = value;
                OnPropertyChanged();
            }
        }

        bool _settingsChanged = false;
        public bool SettingsChanged
        {
            get => _settingsChanged;
            set
            {
                if (_settingsChanged == value) return;
                _settingsChanged = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Properties

        #region General

        bool _newCalculationWhenCalculate = false;
        public bool NewCalculationWhenCalculate
        {
            get => _newCalculationWhenCalculate;
            set
            {
                if (_newCalculationWhenCalculate == value) return;
                _newCalculationWhenCalculate = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_NewCalculationWhenCalculate, value);
                }
                SettingsChanged = true;
                OnPropertyChanged();
            }
        }

        bool _showCalculationResultPopup = true;
        public bool ShowCalculationResultPopup
        {
            get => _showCalculationResultPopup;
            set
            {
                if (_showCalculationResultPopup == value) return;
                _showCalculationResultPopup = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_OpenCalculationResultView, value);
                }
                SettingsChanged = true;
                OnPropertyChanged();
            }
        }

        bool _setLoadedCalculationAsSelected = true;
        public bool SetLoadedCalculationAsSelected
        {
            get => _setLoadedCalculationAsSelected;
            set
            {
                if (_setLoadedCalculationAsSelected == value) return;
                _setLoadedCalculationAsSelected = value;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_SetLoadedCalculationAsSelected, value);
                }
                SettingsChanged = true;
                OnPropertyChanged();
            }
        }
        #endregion

        #region ModelViewers
        bool _showCameraInfo = false;
        public bool ShowCameraInfo
        {
            get => _showCameraInfo;
            set
            {
                if (_showCameraInfo == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Helix_ShowCameraInfo, value);
                }
                _showCameraInfo = value;
                SettingsChanged = true;
                OnPropertyChanged();
            }
        }

        bool _viewerRotateAroundMouseDownPoint = true;
        public bool ViewerRotateAroundMouseDownPoint
        {
            get => _viewerRotateAroundMouseDownPoint;
            set
            {
                if (_viewerRotateAroundMouseDownPoint == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Helix_RotateAroundMouseDownPoint, value);
                }
                _viewerRotateAroundMouseDownPoint = value;
                SettingsChanged = true;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Pdf Exporter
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
                SettingsChanged = true;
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
                SettingsChanged = true;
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
                SettingsChanged = true;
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
                SettingsChanged = true;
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
                SettingsChanged = true;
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
                SettingsChanged = true;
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
                SettingsChanged = true;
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
                SettingsChanged = true;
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
                SettingsChanged = true;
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
                SettingsChanged = true;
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
                SettingsChanged = true;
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

        bool _showMarginOnCustomerExports = true;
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

        #endregion

        #region Constructor, LoadSettings
        public QuickSettingsDialogViewModel(
            Action<QuickSettingsDialogViewModel> saveCommand,
            Action<QuickSettingsDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            int selectedTabIndex = 0
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            SelectedTabIndex = selectedTabIndex;

            Task.Run(async () => await OnViewVisibleAsync());
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region Commands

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
                        ApplicationSettingsKey.General_NewCalculationWhenCalculate,
                        ApplicationSettingsKey.General_OpenCalculationResultView,
                        ApplicationSettingsKey.General_SetLoadedCalculationAsSelected,

                        ApplicationSettingsKey.Helix_ShowCameraInfo,
                        ApplicationSettingsKey.Helix_RotateAroundMouseDownPoint,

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
                        ApplicationSettingsKey.Exporter_AddFileList,
                        ApplicationSettingsKey.Exporter_AddAttributionLine,
                        ApplicationSettingsKey.Exporter_ShowMarginOnCustomerExports,
                        ApplicationSettingsKey.Exporter_AddChart,

                    });

                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            NewCalculationWhenCalculate = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.General_NewCalculationWhenCalculate, true);
                            ShowCalculationResultPopup = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.General_OpenCalculationResultView, false);
                            SetLoadedCalculationAsSelected = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.General_SetLoadedCalculationAsSelected, false);

                            ShowCameraInfo = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Helix_ShowCameraInfo, false);
                            ViewerRotateAroundMouseDownPoint = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Helix_RotateAroundMouseDownPoint, true);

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

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(QuickSettingsDialogViewModel));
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

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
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
    }
}
