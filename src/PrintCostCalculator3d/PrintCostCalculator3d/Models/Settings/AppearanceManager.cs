using ControlzEx.Theming;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.Theming;
using PrintCostCalculator3d.Enums;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;

namespace PrintCostCalculator3d.Models.Settings
{
    public static class AppearanceManager
    {
        static readonly string ThemesFilePath = Path.Combine(ConfigurationManager.Current.ExecutionPath, "Themes");

        const string CostomThemeFileExtension = @".Theme.xaml";
        const string CostomAccentFileExtension = @".Accent.xaml";

        public static MetroDialogSettings MetroDialog = new();

        /// <summary>
        /// Load Appearance (AppTheme and Accent) from the user settings.
        /// </summary>
        public static void Load()
        {
            // Add custom themes
            foreach (string file in Directory.GetFiles(ThemesFilePath))
            {
                string fileName = Path.GetFileName(file);
                if (fileName.EndsWith(CostomThemeFileExtension))
                {
                    ThemeManager.Current.AddLibraryTheme(
                        new LibraryTheme(new Uri(file), MahAppsLibraryThemeProvider.DefaultInstance));
                }
            }

            // Change the AppTheme if it is not empty and different from the currently loaded
            string appThemeName = DatabaseHandler.Instance.GetSettingsObject(ApplicationSettingsKey.Appearance_AppTheme, string.Empty);
            if (!string.IsNullOrEmpty(appThemeName) && appThemeName != ThemeManager.Current.DetectTheme().Name)
            {
                ChangeAppTheme(appThemeName);
            }

            MetroDialog.CustomResourceDictionary = new ResourceDictionary
            {
#if NET6_0_OR_GREATER
                Source = new Uri("PrintCostCalculator3d;component/Resources/Styles/MetroDialogStyles.xaml", UriKind.RelativeOrAbsolute)
#else
                Source = new Uri("3dPrintCostCalculator2;component/Resources/Styles/MetroDialogStyles.xaml", UriKind.RelativeOrAbsolute)
#endif
            };
        }

        /// <summary>
        /// Change the AppTheme
        /// </summary>
        /// <param name="name">Name of the AppTheme</param>
        public static void ChangeAppTheme(string name)
        {
            Theme theme = ThemeManager.Current.Themes.FirstOrDefault(mahappTheme => mahappTheme.Name == name);
            // If user has renamed / removed a custom theme --> fallback default
            if (theme is not null)
            {
                try
                {
                    ThemeManager.Current.ChangeTheme(Application.Current, name);
                }
                catch (Exception)
                {
                    ReadOnlyObservableCollection<Theme> themes = ThemeManager.Current.Themes;
                    if (themes.Count > 0)
                    {
                        ThemeManager.Current.ChangeTheme(Application.Current, themes[0]);
                    }
                }
            }
        }

    }
}
