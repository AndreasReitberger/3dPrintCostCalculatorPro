using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsUpdateViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        [ObservableProperty]
        public partial bool CheckForUpdatesAtStartup { get; set; }

        partial void OnCheckForUpdatesAtStartupChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Update_CheckForUpdatesAtStartup, value);
            }
        }

        [ObservableProperty]
        public partial bool UseNewUpdater { get; set; } = true;

        partial void OnUseNewUpdaterChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Update_UseNewUpdater, value);
            }
        }

        [ObservableProperty]
        public partial bool IncludeAlphaVersions { get; set; } = false;

        partial void OnIncludeAlphaVersionsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Update_IncludeBetaVersions, value);
            }
        }

        [ObservableProperty]
        public partial bool IncludeBetaVersions { get; set; } = true;

        partial void OnIncludeBetaVersionsChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Update_IncludeBetaVersions, value);
            }
        }

        #endregion

        #region Constructor, LoadSettings
        public SettingsUpdateViewModel(IDialogCoordinator dialogCoordinator)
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
                        ApplicationSettingsKey.Update_CheckForUpdatesAtStartup,
                        ApplicationSettingsKey.Update_UseNewUpdater,
                        ApplicationSettingsKey.Update_IncludeAlphaVersions,
                        ApplicationSettingsKey.Update_IncludeBetaVersions,
                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            CheckForUpdatesAtStartup = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_MinimizeInsteadOfTerminating, true);
                            UseNewUpdater = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_MinimizeToTrayInsteadOfTaskbar);
                            IncludeAlphaVersions = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_ConfirmClose);
                            IncludeBetaVersions = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_MultipleInstances);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsUpdateViewModel));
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
