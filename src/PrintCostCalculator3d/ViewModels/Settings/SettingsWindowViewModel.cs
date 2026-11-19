using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsWindowViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        [ObservableProperty]
        public partial bool MinimizeInsteadOfTerminating { get; set; }

        partial void OnMinimizeInsteadOfTerminatingChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Window_MinimizeInsteadOfTerminating, value);
            }
        }

        [ObservableProperty]
        public partial bool MinimizeToTrayInsteadOfTaskbar { get; set; }

        partial void OnMinimizeToTrayInsteadOfTaskbarChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Window_MinimizeToTrayInsteadOfTaskbar, value);
            }
        }

        [ObservableProperty]
        public partial bool ConfirmClose { get; set; }

        partial void OnConfirmCloseChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Window_ConfirmClose, value);
            }
        }

        [ObservableProperty]
        public partial bool MultipleInstances { get; set; } = GlobalStaticConfiguration.Window_AllowMultipleInstances;

        partial void OnMultipleInstancesChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Window_MultipleInstances, value);
            }
        }

        [ObservableProperty]
        public partial bool AlwaysShowIconInTray { get; set; }

        partial void OnAlwaysShowIconInTrayChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.TrayIcon_AlwaysShowIcon, value);
            }
        }

        #endregion

        #region Constructor, LoadSettings
        public SettingsWindowViewModel(IDialogCoordinator dialogCoordinator)
        {
            _dialogCoordinator = dialogCoordinator;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            //LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
        }
        #endregion

        #region Commands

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
                        ApplicationSettingsKey.Window_MinimizeInsteadOfTerminating,
                        ApplicationSettingsKey.Window_MinimizeToTrayInsteadOfTaskbar,
                        ApplicationSettingsKey.Window_ConfirmClose,
                        ApplicationSettingsKey.Window_MultipleInstances,

                        ApplicationSettingsKey.TrayIcon_AlwaysShowIcon,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            MinimizeInsteadOfTerminating = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_MinimizeInsteadOfTerminating, false);
                            MinimizeToTrayInsteadOfTaskbar = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_MinimizeToTrayInsteadOfTaskbar);
                            ConfirmClose = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_ConfirmClose);
                            MultipleInstances = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_MultipleInstances);

                            AlwaysShowIconInTray = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.TrayIcon_AlwaysShowIcon);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsWindowViewModel));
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
    }
}
