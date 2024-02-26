using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class QuickSettingsDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Module
        [ObservableProperty]
        int selectedTabIndex = 0;

        [ObservableProperty]
        bool settingsChanged = false;
        #endregion

        #region Properties

        #region General
        [ObservableProperty]
        bool newCalculationWhenCalculate = false;
        partial void OnNewCalculationWhenCalculateChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_NewCalculationWhenCalculate, value);
            }
            SettingsChanged = true;
        }

        [ObservableProperty]
        bool showCalculationResultPopup = true;
        partial void OnShowCalculationResultPopupChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_OpenCalculationResultView, value);
            }
            SettingsChanged = true;
        }

        [ObservableProperty]
        bool setLoadedCalculationAsSelected = true;
        partial void OnSetLoadedCalculationAsSelectedChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.General_SetLoadedCalculationAsSelected, value);
            }
            SettingsChanged = true;
        }
        #endregion

        #region ModelViewers
        [ObservableProperty]
        bool showCameraInfo = false;
        partial void OnShowCameraInfoChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Helix_ShowCameraInfo, value);
            }
            SettingsChanged = true;
        }

        [ObservableProperty]
        bool viewerRotateAroundMouseDownPoint = true;
        partial void OnViewerRotateAroundMouseDownPointChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Helix_RotateAroundMouseDownPoint, value);
            }
            SettingsChanged = true;
        }

        #endregion

        #region Pdf Exporter

        [ObservableProperty]
        bool addCompanyInfo = false;
        partial void OnAddCompanyInfoChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddCompanyInfo, value);
            }
            SettingsChanged = true;
        }

        [ObservableProperty]
        bool addLogo = false;
        partial void OnAddLogoChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddLogo, value);
            }
            SettingsChanged = true;
        }

        [ObservableProperty]
        bool addVatId = false;
        partial void OnAddVatIdChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddVatId, value);
            }
            SettingsChanged = true;
        }

        [ObservableProperty]
        bool addPhoneNumber = false;
        partial void OnAddPhoneNumberChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddPhoneNumber, value);
            }
            SettingsChanged = true;
        }

        [ObservableProperty]
        bool addFaxNumber = false;
        partial void OnAddFaxNumberChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddFaxNumber, value);
            }
            SettingsChanged = true;
        }

        [ObservableProperty]
        bool addEmail = false;
        partial void OnAddEmailChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddEmail, value);
            }
            SettingsChanged = true;
        }

        [ObservableProperty]
        bool addWebsite = false;
        partial void OnAddWebsiteChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddWebsite, value);
            }
            SettingsChanged = true;
        }

        [ObservableProperty]
        bool addCustomer = false;
        partial void OnAddCustomerChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddCustomer, value);
            }
            SettingsChanged = true;
        }

        [ObservableProperty]
        bool addDate = false;
        partial void OnAddDateChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddDate, value);
            }
            SettingsChanged = true;
        }

        [ObservableProperty]
        bool addDetailedCostBreakdown = false;
        partial void OnAddDetailedCostBreakdownChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddDetailedCostBreakdown, value);
            }
            SettingsChanged = true;
        }

        [ObservableProperty]
        bool addFileList = false;
        partial void OnAddFileListChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddFileList, value);
            }
            SettingsChanged = true;
        }

        [ObservableProperty]
        bool addAttributionLineToExportedFile = true;
        partial void OnAddAttributionLineToExportedFileChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddAttributionLine, value);
            }
            SettingsChanged = true;
        }

        [ObservableProperty]
        bool showMarginOnCustomerExports = true;
        partial void OnShowMarginOnCustomerExportsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_ShowMarginOnCustomerExports, value);
            }
            SettingsChanged = true;
        }

        [ObservableProperty]
        bool addChart = false;
        partial void OnAddChartChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddChart, value);
            }
            SettingsChanged = true;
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

            Task.Run(OnViewVisibleAsync);
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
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
