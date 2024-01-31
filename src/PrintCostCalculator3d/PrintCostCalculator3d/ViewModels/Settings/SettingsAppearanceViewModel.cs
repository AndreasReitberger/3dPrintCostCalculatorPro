using ControlzEx.Theming;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public class SettingsAppearanceViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        bool _darkThemes = false;
        public bool DarkThemes
        {
            get => _darkThemes;
            set
            {
                if (_darkThemes == value) return;
                _darkThemes = value;
                UpdateTheme();
                OnPropertyChanged();
            }
        }

        ObservableCollection<Theme> _themes = new();
        public ObservableCollection<Theme> Themes
        {
            get => _themes;
            set
            {
                if (_themes.Equals(value)) return;
                _themes = value;
                OnPropertyChanged();
            }
        }

        Theme _appThemeSelectedItem;
        public Theme AppThemeSelectedItem
        {
            get => _appThemeSelectedItem;
            set
            {
                if (value == _appThemeSelectedItem)
                    return;

                if (!IsLoading && value != null)
                {
                    AppearanceManager.ChangeAppTheme(value.Name);
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Appearance_AppTheme, value.Name);
                }
                _appThemeSelectedItem = value;
                OnPropertyChanged();
            }
        }

        bool _enableTransparency;
        public bool EnableTransparency
        {
            get => _enableTransparency;
            set
            {
                if (value == _enableTransparency)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Appearance_EnableTransparency, value);
                }
                _enableTransparency = value;
                OnPropertyChanged();
            }
        }

        int _opacity;
        public int Opacity
        {
            get => _opacity;
            set
            {
                if (value == _opacity)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Appearance_Opacity, (double)value / 100);
                }
                _opacity = value;
                OnPropertyChanged();
            }
        }
        #endregion        

        #region Constructor, LoadSettings
        public SettingsAppearanceViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;

            IsLoading = true;
            LoadThemes();
            IsLoading = false;

            // Load themes
            Themes = new ObservableCollection<Theme>(ThemeManager.Current.Themes.Where(theme => theme.BaseColorScheme == (DarkThemes ? "Dark" : "Light")));
        }

        void LoadThemes()
        {
            AppThemeSelectedItem = ThemeManager.Current.DetectTheme();
            if (AppThemeSelectedItem != null)
            {
                DarkThemes = AppThemeSelectedItem.BaseColorScheme == "Dark";
            }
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
                        ApplicationSettingsKey.Appearance_EnableTransparency,
                        ApplicationSettingsKey.Appearance_Opacity,

                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            EnableTransparency = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Appearance_EnableTransparency);
                            Opacity = (int)(DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.Appearance_Opacity, 1.0) * 100);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(SettingsAppearanceViewModel));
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

        #region Methods
        void UpdateTheme()
        {
            Theme current = AppThemeSelectedItem;
            Themes = new ObservableCollection<Theme>(ThemeManager.Current.Themes.Where(theme => theme.BaseColorScheme == (_darkThemes ? "Dark" : "Light")));
            // Set theme
            AppThemeSelectedItem = Themes.FirstOrDefault(th => th.ColorScheme == current.ColorScheme);
        }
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
