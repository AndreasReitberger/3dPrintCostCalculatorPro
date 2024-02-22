using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsPdfExporterViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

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
        bool addChart = false;
        partial void OnAddChartChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Exporter_AddChart, value);
            }
        }

        #endregion   

        #region Constructor, LoadSettings
        public SettingsPdfExporterViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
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
                        ApplicationSettingsKey.Exporter_AddFileList,
                        ApplicationSettingsKey.Exporter_AddChart,
                        ApplicationSettingsKey.Exporter_AddAttributionLine,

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
                            AddChart = DatabaseHandler.Instance.GetSettingsObject(settings, ApplicationSettingsKey.Exporter_AddChart, true);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsPdfExporterViewModel));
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
