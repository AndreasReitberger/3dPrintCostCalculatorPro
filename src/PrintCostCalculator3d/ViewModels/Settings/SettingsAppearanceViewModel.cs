using CommunityToolkit.Mvvm.Input;
using ControlzEx.Theming;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsAppearanceViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        [ObservableProperty]
        public partial bool DarkThemes { get; set; } = false;

        partial void OnDarkThemesChanged(bool value) => UpdateTheme();

        [ObservableProperty]
        public partial ObservableCollection<Theme> Themes { get; set; } = [];

        [ObservableProperty]
        public partial Theme? AppThemeSelectedItem { get; set; }

        partial void OnAppThemeSelectedItemChanged(Theme? value)
        {
            if (!IsLoading && value is not null)
            {
                AppearanceManager.ChangeAppTheme(value.Name);
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Appearance_AppTheme, value.Name);
            }
        }

        [ObservableProperty]
        public partial bool EnableTransparency { get; set; }

        partial void OnEnableTransparencyChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Appearance_EnableTransparency, value);
            }
        }

        [ObservableProperty]
        public partial int Opacity { get; set; }

        partial void OnOpacityChanged(int value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Appearance_Opacity, (double)value / 100);
            }
        }

        #endregion        

        #region Constructor, LoadSettings
        public SettingsAppearanceViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            LoadThemes();
        }

        void LoadThemes()
        {
            IsLoading = true;
            // Load themes
            Themes = new ObservableCollection<Theme>(ThemeManager.Current.Themes.Where(theme => theme.BaseColorScheme == (DarkThemes ? "Dark" : "Light")));
            AppThemeSelectedItem = ThemeManager.Current.DetectTheme();
            if (AppThemeSelectedItem is not null)
            {
                DarkThemes = AppThemeSelectedItem.BaseColorScheme == "Dark";
            }
            IsLoading = false;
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
                        ApplicationSettingsKey.Appearance_EnableTransparency,
                        ApplicationSettingsKey.Appearance_Opacity,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            EnableTransparency = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Appearance_EnableTransparency);
                            Opacity = (int)(DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.Appearance_Opacity, 1.0) * 100);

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
            Theme? current = AppThemeSelectedItem;
            Themes = new ObservableCollection<Theme>(ThemeManager.Current.Themes.Where(theme => theme.BaseColorScheme == (DarkThemes ? "Dark" : "Light")));
            // Set theme
            AppThemeSelectedItem = Themes.FirstOrDefault(th => th?.ColorScheme == current?.ColorScheme);
        }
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
