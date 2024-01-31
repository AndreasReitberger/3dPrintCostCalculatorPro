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
    class SettingsWindowViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        bool _minimizeInsteadOfTerminating;
        public bool MinimizeInsteadOfTerminating
        {
            get => _minimizeInsteadOfTerminating;
            set
            {
                if (value == _minimizeInsteadOfTerminating)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Window_MinimizeInsteadOfTerminating, value);
                }
                _minimizeInsteadOfTerminating = value;
                OnPropertyChanged();
            }
        }

        bool _minimizeToTrayInsteadOfTaskbar;
        public bool MinimizeToTrayInsteadOfTaskbar
        {
            get => _minimizeToTrayInsteadOfTaskbar;
            set
            {
                if (value == _minimizeToTrayInsteadOfTaskbar)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Window_MinimizeToTrayInsteadOfTaskbar, value);
                }
                _minimizeToTrayInsteadOfTaskbar = value;
                OnPropertyChanged();
            }
        }

        bool _confirmClose;
        public bool ConfirmClose
        {
            get => _confirmClose;
            set
            {
                if (value == _confirmClose)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Window_ConfirmClose, value);
                }
                OnPropertyChanged();
                _confirmClose = value;
            }
        }

        bool _multipleInstances = GlobalStaticConfiguration.Window_AllowMultipleInstances;
        public bool MultipleInstances
        {
            get => _multipleInstances;
            set
            {
                if (value == _multipleInstances)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Window_MultipleInstances, value);
                }
                OnPropertyChanged();
                _multipleInstances = value;
            }
        }

        bool _alwaysShowIconInTray;
        public bool AlwaysShowIconInTray
        {
            get => _alwaysShowIconInTray;
            set
            {
                if (value == _alwaysShowIconInTray)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.TrayIcon_AlwaysShowIcon, value);
                }
                _alwaysShowIconInTray = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor, LoadSettings
        public SettingsWindowViewModel(IDialogCoordinator dialogCoordinator)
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
                        ApplicationSettingsKey.Window_MinimizeInsteadOfTerminating,
                        ApplicationSettingsKey.Window_MinimizeToTrayInsteadOfTaskbar,
                        ApplicationSettingsKey.Window_ConfirmClose,
                        ApplicationSettingsKey.Window_MultipleInstances,

                        ApplicationSettingsKey.TrayIcon_AlwaysShowIcon,

                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            MinimizeInsteadOfTerminating = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_MinimizeInsteadOfTerminating, false);
                            MinimizeToTrayInsteadOfTaskbar = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_MinimizeToTrayInsteadOfTaskbar);
                            ConfirmClose = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_ConfirmClose);
                            MultipleInstances = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Window_MultipleInstances);

                            AlwaysShowIconInTray = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.TrayIcon_AlwaysShowIcon);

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
