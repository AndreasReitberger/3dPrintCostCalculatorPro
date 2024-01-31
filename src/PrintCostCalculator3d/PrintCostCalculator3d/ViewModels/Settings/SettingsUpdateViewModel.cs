using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public class SettingsUpdateViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        bool _checkForUpdatesAtStartup;
        public bool CheckForUpdatesAtStartup
        {
            get => _checkForUpdatesAtStartup;
            set
            {
                if (value == _checkForUpdatesAtStartup)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Update_CheckForUpdatesAtStartup, value);
                }
                _checkForUpdatesAtStartup = value;
                OnPropertyChanged();
            }
        }

        bool _useNewUpdater = true;
        public bool UseNewUpdater
        {
            get => _useNewUpdater;
            set
            {
                if (value == _useNewUpdater)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Update_UseNewUpdater, value);
                }
                _useNewUpdater = value;
                OnPropertyChanged();
            }
        }

        bool _includeAlphaVersions = false;
        public bool IncludeAlphaVersions
        {
            get => _includeAlphaVersions;
            set
            {
                if (value == _includeAlphaVersions)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Update_IncludeBetaVersions, value);
                }
                _includeAlphaVersions = value;
                OnPropertyChanged();
            }
        }

        bool _includeBetaVersions = true;
        public bool IncludeBetaVersions
        {
            get => _includeBetaVersions;
            set
            {
                if (value == _includeBetaVersions)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Update_IncludeBetaVersions, value);
                }
                _includeBetaVersions = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor, LoadSettings
        public SettingsUpdateViewModel(IDialogCoordinator dialogCoordinator)
        {
            _dialogCoordinator = dialogCoordinator;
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
                        ApplicationSettingsKey.Update_CheckForUpdatesAtStartup,
                        ApplicationSettingsKey.Update_UseNewUpdater,
                        ApplicationSettingsKey.Update_IncludeAlphaVersions,
                        ApplicationSettingsKey.Update_IncludeBetaVersions,
                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            CheckForUpdatesAtStartup = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_MinimizeInsteadOfTerminating, true);
                            UseNewUpdater = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_MinimizeToTrayInsteadOfTaskbar);
                            IncludeAlphaVersions = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_ConfirmClose);
                            IncludeBetaVersions = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_MultipleInstances);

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
