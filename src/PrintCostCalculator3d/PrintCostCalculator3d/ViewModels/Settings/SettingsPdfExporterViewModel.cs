using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    class SettingsPdfExporterViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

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
